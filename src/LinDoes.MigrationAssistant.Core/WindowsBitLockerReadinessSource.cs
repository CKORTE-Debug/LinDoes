using System.Globalization;
using System.Management;

namespace LinDoes.MigrationAssistant.Core;

internal sealed record WindowsBitLockerReadinessVolume(string? DriveLetter, uint? VolumeType, uint? ProtectionStatus, uint? ConversionStatus, uint? LockStatus);
internal sealed record WindowsBitLockerLockStatusResult(uint? LockStatus, bool ReadIncomplete);
internal sealed record WindowsBitLockerReadinessResult(IReadOnlyList<WindowsBitLockerReadinessVolume> Volumes, bool QueryUnavailable, bool QueryIncomplete)
{
    public static WindowsBitLockerReadinessResult Success(IReadOnlyList<WindowsBitLockerReadinessVolume> volumes) => new(volumes, false, false);
    public static WindowsBitLockerReadinessResult Unavailable() => new(Array.Empty<WindowsBitLockerReadinessVolume>(), true, false);
    public static WindowsBitLockerReadinessResult Incomplete(IReadOnlyList<WindowsBitLockerReadinessVolume> volumes) => new(volumes, false, true);
}

internal interface IWindowsBitLockerReadinessSource
{
    WindowsBitLockerReadinessResult Collect();
}

internal sealed class EmptyWindowsBitLockerReadinessSource : IWindowsBitLockerReadinessSource
{
    public WindowsBitLockerReadinessResult Collect() => WindowsBitLockerReadinessResult.Success([]);
}

internal sealed class WmiWindowsBitLockerReadinessSource : IWindowsBitLockerReadinessSource
{
    public WindowsBitLockerReadinessResult Collect()
    {
        if (!OperatingSystem.IsWindows())
        {
            return WindowsBitLockerReadinessResult.Unavailable();
        }

        List<WindowsBitLockerReadinessVolume> volumes = [];
        bool incomplete = false;

        try
        {
            using ManagementObjectSearcher searcher = new(@"root\CIMV2\Security\MicrosoftVolumeEncryption", "SELECT DriveLetter, VolumeType, ProtectionStatus, ConversionStatus FROM Win32_EncryptableVolume");
            using ManagementObjectCollection objects = searcher.Get();
            foreach (ManagementObject volume in objects.Cast<ManagementObject>())
            {
                try
                {
                    volumes.Add(CreateVolume(
                        propertyName => volume[propertyName],
                        () => TryInvokeGetLockStatus(volume),
                        ref incomplete));
                }
                catch (ManagementException)
                {
                    incomplete = true;
                }
                finally
                {
                    volume.Dispose();
                }
            }
        }
        catch (ManagementException)
        {
            return CreateBitLockerResult(volumes, incomplete: true);
        }
        catch (UnauthorizedAccessException)
        {
            return CreateBitLockerResult(volumes, incomplete: true);
        }

        return CreateBitLockerResult(volumes, incomplete);
    }


    internal static WindowsBitLockerReadinessVolume CreateVolume(Func<string, object?> readProperty, Func<WindowsBitLockerLockStatusResult> readLockStatus, ref bool incomplete)
    {
        string? driveLetter = TryReadDriveLetter(readProperty, ref incomplete);
        uint? volumeType = TryReadNullableUInt32(readProperty, "VolumeType", ref incomplete);
        uint? protectionStatus = TryReadNullableUInt32(readProperty, "ProtectionStatus", ref incomplete);
        uint? conversionStatus = TryReadNullableUInt32(readProperty, "ConversionStatus", ref incomplete);
        WindowsBitLockerLockStatusResult lockStatusResult;
        try
        {
            lockStatusResult = readLockStatus();
        }
        catch (InvalidOperationException)
        {
            lockStatusResult = new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }

        if (lockStatusResult.ReadIncomplete)
        {
            incomplete = true;
        }

        uint? lockStatus = lockStatusResult.LockStatus is 0 or 1 ? lockStatusResult.LockStatus : null;

        return new WindowsBitLockerReadinessVolume(driveLetter, volumeType, protectionStatus, conversionStatus, lockStatus);
    }

    private static string? TryReadDriveLetter(Func<string, object?> readProperty, ref bool incomplete)
    {
        object? value;
        try
        {
            value = readProperty("DriveLetter");
        }
        catch (ManagementException)
        {
            incomplete = true;
            return null;
        }

        string? driveLetter = value?.ToString();
        if (driveLetter is not null && WindowsReadinessInventoryProvider.CanonicalizeDriveLetter(driveLetter) is null)
        {
            incomplete = true;
            return null;
        }

        return driveLetter;
    }

    private static uint? TryReadNullableUInt32(Func<string, object?> readProperty, string propertyName, ref bool incomplete)
    {
        try
        {
            object? value = readProperty(propertyName);
            return value is null ? null : Convert.ToUInt32(value, CultureInfo.InvariantCulture);
        }
        catch (ManagementException)
        {
            incomplete = true;
            return null;
        }
        catch (InvalidCastException)
        {
            incomplete = true;
            return null;
        }
        catch (FormatException)
        {
            incomplete = true;
            return null;
        }
        catch (OverflowException)
        {
            incomplete = true;
            return null;
        }
    }

    private static WindowsBitLockerLockStatusResult TryInvokeGetLockStatus(ManagementObject volume)
    {
        try
        {
            using ManagementBaseObject? result = volume.InvokeMethod("GetLockStatus", null, null);
            uint? returnValue = result is null ? null : ToNullableUInt32(result["ReturnValue"]);
            if (returnValue != 0)
            {
                return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
            }

            return new WindowsBitLockerLockStatusResult(result is null ? null : ToNullableUInt32(result["LockStatus"]), ReadIncomplete: false);
        }
        catch (ManagementException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
        catch (InvalidOperationException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
        catch (InvalidCastException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
        catch (FormatException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
        catch (OverflowException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
    }

    internal static WindowsBitLockerReadinessResult CreateBitLockerResult(IReadOnlyList<WindowsBitLockerReadinessVolume> volumes, bool incomplete)
    {
        if (volumes.Count == 0)
        {
            return incomplete ? WindowsBitLockerReadinessResult.Unavailable() : WindowsBitLockerReadinessResult.Success(volumes);
        }

        return incomplete ? WindowsBitLockerReadinessResult.Incomplete(volumes) : WindowsBitLockerReadinessResult.Success(volumes);
    }

    private static uint? ToNullableUInt32(object? value) => value is null ? null : Convert.ToUInt32(value, CultureInfo.InvariantCulture);
}
