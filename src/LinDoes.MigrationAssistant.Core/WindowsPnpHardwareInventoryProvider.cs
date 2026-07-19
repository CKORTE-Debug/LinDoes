using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace LinDoes.MigrationAssistant.Core;

public sealed class WindowsPnpHardwareInventoryProvider : IHardwareInventoryProvider
{
    private const int DigcfPresent = 0x00000002;
    private const int ErrorInvalidData = 13;
    private const int ErrorInsufficientBuffer = 122;
    private const int ErrorNoMoreItems = 259;
    private const int SpdrpDevicedesc = 0x00000000;
    private const int SpdrpHardwareid = 0x00000001;
    private static readonly IntPtr InvalidHandleValue = new(-1);

    public HardwareInventory Collect()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows Plug-and-Play inventory requires Windows SetupAPI.");
        }

        IntPtr deviceInfoSet = SetupDiGetClassDevsW(IntPtr.Zero, null, IntPtr.Zero, DigcfPresent);
        if (deviceInfoSet == InvalidHandleValue)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Failed to open the present Plug-and-Play device set.");
        }

        try
        {
            List<HardwareDevice> devices = [];
            for (uint index = 0; ; index++)
            {
                SP_DEVINFO_DATA deviceInfoData = SP_DEVINFO_DATA.Create();
                if (!SetupDiEnumDeviceInfo(deviceInfoSet, index, ref deviceInfoData))
                {
                    int error = Marshal.GetLastWin32Error();
                    if (error == ErrorNoMoreItems)
                    {
                        break;
                    }

                    throw new Win32Exception(error, $"Failed to enumerate Plug-and-Play device at index {index}.");
                }

                string instanceId = GetDeviceInstanceId(deviceInfoSet, deviceInfoData, index);
                string? description = GetStringProperty(deviceInfoSet, deviceInfoData, SpdrpDevicedesc);
                IReadOnlyList<string> hardwareIds = GetMultiStringProperty(deviceInfoSet, deviceInfoData, SpdrpHardwareid);
                HardwareIdentifier[] normalizedIds = hardwareIds
                    .Select(HardwareIdNormalizer.Normalize)
                    .OfType<HardwareIdentifier>()
                    .OrderBy(id => id.Bus, StringComparer.Ordinal)
                    .ThenBy(id => id.VendorId, StringComparer.Ordinal)
                    .ThenBy(id => id.ProductId, StringComparer.Ordinal)
                    .ThenBy(id => id.SourceId, StringComparer.Ordinal)
                    .ToArray();

                devices.Add(new HardwareDevice(instanceId, description, hardwareIds, normalizedIds));
            }

            return new HardwareInventory(
                DateTimeOffset.UtcNow,
                "windows-setupapi-present-pnp",
                devices.OrderBy(device => device.InstanceId, StringComparer.Ordinal).ToArray());
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(deviceInfoSet);
        }
    }

    private static string GetDeviceInstanceId(IntPtr deviceInfoSet, SP_DEVINFO_DATA deviceInfoData, uint index)
    {
        StringBuilder buffer = new(256);
        if (SetupDiGetDeviceInstanceIdW(deviceInfoSet, ref deviceInfoData, buffer, buffer.Capacity, out int requiredSize))
        {
            return buffer.ToString();
        }

        int error = Marshal.GetLastWin32Error();
        if (error == ErrorInsufficientBuffer && requiredSize > buffer.Capacity)
        {
            buffer.EnsureCapacity(requiredSize);
            if (SetupDiGetDeviceInstanceIdW(deviceInfoSet, ref deviceInfoData, buffer, buffer.Capacity, out _))
            {
                return buffer.ToString();
            }

            error = Marshal.GetLastWin32Error();
        }

        throw new Win32Exception(error, $"Failed to read Plug-and-Play instance ID at index {index}.");
    }

    private static string? GetStringProperty(IntPtr deviceInfoSet, SP_DEVINFO_DATA deviceInfoData, uint property)
    {
        byte[]? buffer = GetPropertyBytes(deviceInfoSet, deviceInfoData, property);
        return buffer is null ? null : Encoding.Unicode.GetString(buffer).TrimEnd('\0');
    }

    private static IReadOnlyList<string> GetMultiStringProperty(IntPtr deviceInfoSet, SP_DEVINFO_DATA deviceInfoData, uint property)
    {
        byte[]? buffer = GetPropertyBytes(deviceInfoSet, deviceInfoData, property);
        if (buffer is null)
        {
            return [];
        }

        string raw = Encoding.Unicode.GetString(buffer);
        return raw.Split('\0', StringSplitOptions.RemoveEmptyEntries);
    }

    private static byte[]? GetPropertyBytes(IntPtr deviceInfoSet, SP_DEVINFO_DATA deviceInfoData, uint property)
    {
        byte[] buffer = [];
        if (SetupDiGetDeviceRegistryPropertyW(deviceInfoSet, ref deviceInfoData, property, out _, buffer, 0, out uint requiredSize))
        {
            return buffer;
        }

        int error = Marshal.GetLastWin32Error();
        if (error == ErrorInvalidData)
        {
            return null;
        }

        if (error != ErrorInsufficientBuffer || requiredSize == 0)
        {
            throw new Win32Exception(error, $"Failed to read device property {property} size.");
        }

        buffer = new byte[requiredSize];
        if (SetupDiGetDeviceRegistryPropertyW(deviceInfoSet, ref deviceInfoData, property, out _, buffer, requiredSize, out _))
        {
            return buffer;
        }

        throw new Win32Exception(Marshal.GetLastWin32Error(), $"Failed to read device property {property} data.");
    }

    [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr SetupDiGetClassDevsW(IntPtr classGuid, string? enumerator, IntPtr hwndParent, int flags);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInfo(IntPtr deviceInfoSet, uint memberIndex, ref SP_DEVINFO_DATA deviceInfoData);

    [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool SetupDiGetDeviceInstanceIdW(IntPtr deviceInfoSet, ref SP_DEVINFO_DATA deviceInfoData, StringBuilder deviceInstanceId, int deviceInstanceIdSize, out int requiredSize);

    [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool SetupDiGetDeviceRegistryPropertyW(IntPtr deviceInfoSet, ref SP_DEVINFO_DATA deviceInfoData, uint property, out uint propertyRegDataType, byte[] propertyBuffer, uint propertyBufferSize, out uint requiredSize);

    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVINFO_DATA
    {
        public uint CbSize;
        public Guid ClassGuid;
        public uint DevInst;
        public IntPtr Reserved;

        public static SP_DEVINFO_DATA Create() => new() { CbSize = (uint)Marshal.SizeOf<SP_DEVINFO_DATA>() };
    }
}
