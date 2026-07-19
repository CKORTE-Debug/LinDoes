using System.Runtime.InteropServices;

namespace LinDoes.MigrationAssistant.Core;

internal sealed record WindowsGpuAdapter(
    string? Description,
    uint VendorId,
    uint DeviceId,
    uint SubsystemId,
    uint Revision,
    long AdapterLuid,
    bool IsSoftware,
    ulong DedicatedVideoMemoryBytes,
    ulong SharedSystemMemoryBytes);

internal sealed record WindowsGpuAdapterEnumerationResult(
    IReadOnlyList<WindowsGpuAdapter> Adapters,
    bool EnumerationUnavailable,
    bool EnumerationIncomplete)
{
    public static WindowsGpuAdapterEnumerationResult Success(IReadOnlyList<WindowsGpuAdapter> adapters) => new(adapters, false, false);

    public static WindowsGpuAdapterEnumerationResult Unavailable() => new(Array.Empty<WindowsGpuAdapter>(), true, false);

    public static WindowsGpuAdapterEnumerationResult Incomplete(IReadOnlyList<WindowsGpuAdapter> adapters) => new(adapters, false, true);
}

internal interface IWindowsGpuAdapterSource
{
    WindowsGpuAdapterEnumerationResult EnumerateAdapters();
}

internal sealed class EmptyWindowsGpuAdapterSource : IWindowsGpuAdapterSource
{
    public WindowsGpuAdapterEnumerationResult EnumerateAdapters() => WindowsGpuAdapterEnumerationResult.Success(Array.Empty<WindowsGpuAdapter>());
}

internal sealed class DxgiWindowsGpuAdapterSource : IWindowsGpuAdapterSource
{
    private const int SOk = 0;
    private const int DxgiErrorNotFound = unchecked((int)0x887A0002);
    private const uint DxgiAdapterFlagSoftware = 2;

    public WindowsGpuAdapterEnumerationResult EnumerateAdapters()
    {
        if (!OperatingSystem.IsWindows())
        {
            return WindowsGpuAdapterEnumerationResult.Unavailable();
        }

        IDXGIFactory1? factory = null;
        List<WindowsGpuAdapter> adapters = [];
        bool incomplete = false;

        try
        {
            Guid factoryId = typeof(IDXGIFactory1).GUID;
            int hr = CreateDXGIFactory1(ref factoryId, out factory);
            if (hr != SOk || factory is null)
            {
                return WindowsGpuAdapterEnumerationResult.Unavailable();
            }

            for (uint index = 0; ; index++)
            {
                IDXGIAdapter1? adapter = null;
                hr = factory.EnumAdapters1(index, out adapter);
                if (hr == DxgiErrorNotFound)
                {
                    break;
                }

                if (hr != SOk || adapter is null)
                {
                    if (adapter is not null)
                    {
                        Marshal.FinalReleaseComObject(adapter);
                    }

                    return adapters.Count == 0
                        ? WindowsGpuAdapterEnumerationResult.Unavailable()
                        : WindowsGpuAdapterEnumerationResult.Incomplete(adapters);
                }

                try
                {
                    hr = adapter.GetDesc1(out DXGI_ADAPTER_DESC1 description);
                    if (hr != SOk)
                    {
                        incomplete = true;
                        continue;
                    }

                    adapters.Add(new WindowsGpuAdapter(
                        description.Description,
                        description.VendorId,
                        description.DeviceId,
                        description.SubSysId,
                        description.Revision,
                        ((long)description.AdapterLuid.HighPart << 32) | (uint)description.AdapterLuid.LowPart,
                        (description.Flags & DxgiAdapterFlagSoftware) != 0,
                        checked((ulong)description.DedicatedVideoMemory),
                        checked((ulong)description.SharedSystemMemory)));
                }
                finally
                {
                    Marshal.FinalReleaseComObject(adapter);
                }
            }
        }
        catch (COMException)
        {
            return adapters.Count == 0
                ? WindowsGpuAdapterEnumerationResult.Unavailable()
                : WindowsGpuAdapterEnumerationResult.Incomplete(adapters);
        }
        catch (UnauthorizedAccessException)
        {
            return adapters.Count == 0
                ? WindowsGpuAdapterEnumerationResult.Unavailable()
                : WindowsGpuAdapterEnumerationResult.Incomplete(adapters);
        }
        finally
        {
            if (factory is not null)
            {
                Marshal.FinalReleaseComObject(factory);
            }
        }

        return incomplete
            ? WindowsGpuAdapterEnumerationResult.Incomplete(adapters)
            : WindowsGpuAdapterEnumerationResult.Success(adapters);
    }

    [DllImport("dxgi.dll")]
    private static extern int CreateDXGIFactory1(ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IDXGIFactory1? ppFactory);

    [ComImport]
    [Guid("770aae78-f26f-4dba-a829-253c83d1b387")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDXGIFactory1
    {
        [PreserveSig]
        int SetPrivateData();

        [PreserveSig]
        int SetPrivateDataInterface();

        [PreserveSig]
        int GetPrivateData();

        [PreserveSig]
        int GetParent();

        [PreserveSig]
        int EnumAdapters(uint adapter, out IntPtr ppAdapter);

        [PreserveSig]
        int MakeWindowAssociation();

        [PreserveSig]
        int GetWindowAssociation();

        [PreserveSig]
        int CreateSwapChain();

        [PreserveSig]
        int CreateSoftwareAdapter();

        [PreserveSig]
        int EnumAdapters1(uint adapter, [MarshalAs(UnmanagedType.Interface)] out IDXGIAdapter1? ppAdapter);

        [PreserveSig]
        int IsCurrent();
    }

    [ComImport]
    [Guid("29038f61-3839-4626-91fd-086879011a05")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDXGIAdapter1
    {
        [PreserveSig]
        int SetPrivateData();

        [PreserveSig]
        int SetPrivateDataInterface();

        [PreserveSig]
        int GetPrivateData();

        [PreserveSig]
        int GetParent();

        [PreserveSig]
        int EnumOutputs();

        [PreserveSig]
        int GetDesc(out IntPtr pDesc);

        [PreserveSig]
        int CheckInterfaceSupport();

        [PreserveSig]
        int GetDesc1(out DXGI_ADAPTER_DESC1 pDesc);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DXGI_ADAPTER_DESC1
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string Description;
        public uint VendorId;
        public uint DeviceId;
        public uint SubSysId;
        public uint Revision;
        public nuint DedicatedVideoMemory;
        public nuint DedicatedSystemMemory;
        public nuint SharedSystemMemory;
        public LUID AdapterLuid;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID
    {
        public uint LowPart;
        public int HighPart;
    }
}
