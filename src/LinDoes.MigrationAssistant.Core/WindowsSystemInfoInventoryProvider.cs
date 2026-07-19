using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace LinDoes.MigrationAssistant.Core;

public sealed class WindowsSystemInfoInventoryProvider : ISystemInfoInventoryProvider
{
    public const string StableSource = "windows-system-info";

    private readonly IWindowsSystemInfoSource source;
    private readonly IWindowsGpuAdapterSource gpuAdapterSource;

    public WindowsSystemInfoInventoryProvider()
        : this(CreateNativeSource(), CreateNativeGpuAdapterSource())
    {
    }

    internal WindowsSystemInfoInventoryProvider(IWindowsSystemInfoSource source)
        : this(source, new EmptyWindowsGpuAdapterSource())
    {
    }

    internal WindowsSystemInfoInventoryProvider(IWindowsSystemInfoSource source, IWindowsGpuAdapterSource gpuAdapterSource)
    {
        this.source = source;
        this.gpuAdapterSource = gpuAdapterSource;
    }

    public SystemInfoInventory Collect()
    {
        List<string> warnings = [];

        string architecture = source.TryGetNativeProcessorArchitecture(out ushort nativeArchitecture)
            ? CanonicalizeArchitecture(nativeArchitecture)
            : Warn(warnings, "cpu.architecture_unavailable", "unknown");

        uint logicalProcessorCount = source.TryGetActiveLogicalProcessorCount(out uint activeLogicalProcessorCount)
            ? activeLogicalProcessorCount
            : 0;
        if (logicalProcessorCount == 0)
        {
            warnings.Add("cpu.logical_processor_count_unavailable");
        }

        string? displayName = null;
        if (source.TryGetProcessorDisplayName(out string? processorDisplayName))
        {
            displayName = string.IsNullOrWhiteSpace(processorDisplayName) ? null : processorDisplayName.Trim();
        }
        else
        {
            warnings.Add("cpu.display_name_unavailable");
        }

        ulong? installedPhysicalBytes = null;
        if (source.TryGetPhysicallyInstalledMemoryKilobytes(out ulong installedPhysicalKilobytes))
        {
            installedPhysicalBytes = ConvertKilobytesToBytes(installedPhysicalKilobytes);
            if (installedPhysicalBytes is null)
            {
                warnings.Add("memory.installed_physical_bytes_overflow");
            }
        }
        else
        {
            warnings.Add("memory.installed_physical_bytes_unavailable");
        }

        ulong? totalPhysicalBytes = null;
        if (source.TryGetTotalPhysicalMemoryBytes(out ulong totalPhysicalMemoryBytes))
        {
            totalPhysicalBytes = totalPhysicalMemoryBytes;
        }
        else
        {
            warnings.Add("memory.total_physical_bytes_unavailable");
        }

        IReadOnlyList<GpuInfo> gpus = CollectGpus(warnings);

        return new SystemInfoInventory(
            StableSource,
            new CpuInfo(architecture, logicalProcessorCount, displayName),
            new MemoryInfo(installedPhysicalBytes, totalPhysicalBytes),
            gpus,
            warnings.OrderBy(warning => warning, StringComparer.Ordinal).ToArray());
    }

    public static string CanonicalizeArchitecture(ushort nativeProcessorArchitecture) => nativeProcessorArchitecture switch
    {
        0 => "x86",
        5 => "arm",
        9 => "x64",
        12 => "arm64",
        _ => "unknown"
    };

    internal static IReadOnlyList<GpuInfo> SortGpus(IEnumerable<GpuInfo> gpus) => gpus
        .OrderBy(gpu => gpu.IsSoftware)
        .ThenBy(gpu => gpu.AdapterLuid, StringComparer.Ordinal)
        .ThenBy(gpu => gpu.VendorId, StringComparer.Ordinal)
        .ThenBy(gpu => gpu.DeviceId, StringComparer.Ordinal)
        .ThenBy(gpu => gpu.SubsystemId, StringComparer.Ordinal)
        .ThenBy(gpu => gpu.Revision)
        .ToArray();

    internal static string FormatHex(uint value, int width) => value.ToString($"X{width}", System.Globalization.CultureInfo.InvariantCulture);

    internal static string FormatAdapterLuid(long adapterLuid) => adapterLuid.ToString("X16", System.Globalization.CultureInfo.InvariantCulture);

    internal static GpuInfo CreateGpuInfo(WindowsGpuAdapter adapter) => new(
        string.IsNullOrWhiteSpace(adapter.Description) ? null : adapter.Description.Trim(),
        FormatHex(adapter.VendorId, 4),
        FormatHex(adapter.DeviceId, 4),
        FormatHex(adapter.SubsystemId, 8),
        adapter.Revision,
        FormatAdapterLuid(adapter.AdapterLuid),
        adapter.IsSoftware,
        adapter.DedicatedVideoMemoryBytes,
        adapter.SharedSystemMemoryBytes);

    internal static ulong? ConvertKilobytesToBytes(ulong kilobytes)
    {
        const ulong BytesPerKilobyte = 1024;
        return kilobytes > ulong.MaxValue / BytesPerKilobyte ? null : kilobytes * BytesPerKilobyte;
    }

    private IReadOnlyList<GpuInfo> CollectGpus(List<string> warnings)
    {
        WindowsGpuAdapterEnumerationResult result = gpuAdapterSource.EnumerateAdapters();
        if (result.EnumerationUnavailable)
        {
            warnings.Add("gpu.enumeration_unavailable");
        }
        else if (result.EnumerationIncomplete)
        {
            warnings.Add("gpu.enumeration_incomplete");
        }

        return SortGpus(result.Adapters.Select(CreateGpuInfo));
    }

    private static IWindowsSystemInfoSource CreateNativeSource()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows system-info inventory requires Windows native system APIs.");
        }

        return new NativeWindowsSystemInfoSource();
    }

    private static IWindowsGpuAdapterSource CreateNativeGpuAdapterSource()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows system-info inventory requires Windows native system APIs.");
        }

        return new DxgiWindowsGpuAdapterSource();
    }

    private static string Warn(List<string> warnings, string warning, string fallback)
    {
        warnings.Add(warning);
        return fallback;
    }
}

internal interface IWindowsSystemInfoSource
{
    bool TryGetNativeProcessorArchitecture(out ushort architecture);

    bool TryGetActiveLogicalProcessorCount(out uint count);

    bool TryGetProcessorDisplayName(out string? displayName);

    bool TryGetPhysicallyInstalledMemoryKilobytes(out ulong kilobytes);

    bool TryGetTotalPhysicalMemoryBytes(out ulong bytes);
}

internal sealed class NativeWindowsSystemInfoSource : IWindowsSystemInfoSource
{
    private const uint AllProcessorGroups = 0xFFFF;

    public bool TryGetNativeProcessorArchitecture(out ushort architecture)
    {
        architecture = 0;
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            GetNativeSystemInfo(out SYSTEM_INFO systemInfo);
            architecture = systemInfo.ProcessorArchitecture;
            return true;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    public bool TryGetActiveLogicalProcessorCount(out uint count)
    {
        count = 0;
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        count = GetActiveProcessorCount(AllProcessorGroups);
        return count > 0;
    }

    public bool TryGetProcessorDisplayName(out string? displayName)
    {
        displayName = null;
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0", writable: false);
            displayName = key?.GetValue("ProcessorNameString") as string;
            return displayName is not null;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (System.Security.SecurityException)
        {
            return false;
        }
    }

    public bool TryGetPhysicallyInstalledMemoryKilobytes(out ulong kilobytes)
    {
        kilobytes = 0;
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        return GetPhysicallyInstalledSystemMemory(out kilobytes);
    }

    public bool TryGetTotalPhysicalMemoryBytes(out ulong bytes)
    {
        bytes = 0;
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        MEMORYSTATUSEX status = MEMORYSTATUSEX.Create();
        if (!GlobalMemoryStatusEx(ref status))
        {
            return false;
        }

        bytes = status.TotalPhys;
        return true;
    }

    [DllImport("kernel32.dll")]
    private static extern void GetNativeSystemInfo(out SYSTEM_INFO lpSystemInfo);

    [DllImport("kernel32.dll")]
    private static extern uint GetActiveProcessorCount(uint groupNumber);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetPhysicallyInstalledSystemMemory(out ulong totalMemoryInKilobytes);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct SYSTEM_INFO
    {
        public ushort ProcessorArchitecture;
        public ushort Reserved;
        public uint PageSize;
        public IntPtr MinimumApplicationAddress;
        public IntPtr MaximumApplicationAddress;
        public IntPtr ActiveProcessorMask;
        public uint NumberOfProcessors;
        public uint ProcessorType;
        public uint AllocationGranularity;
        public ushort ProcessorLevel;
        public ushort ProcessorRevision;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MEMORYSTATUSEX
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;

        public static MEMORYSTATUSEX Create() => new() { Length = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
    }
}
