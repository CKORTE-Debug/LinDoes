namespace LinDoes.MigrationAssistant.Core;

public sealed record SystemInfoInventory(
    string Source,
    CpuInfo Cpu,
    MemoryInfo Memory,
    IReadOnlyList<GpuInfo> Gpus,
    IReadOnlyList<string> Warnings);

public sealed record CpuInfo(
    string Architecture,
    uint LogicalProcessorCount,
    string? DisplayName);

public sealed record MemoryInfo(
    ulong? InstalledPhysicalBytes,
    ulong? TotalPhysicalBytes);

public sealed record GpuInfo(
    string? Description,
    string VendorId,
    string DeviceId,
    string SubsystemId,
    uint Revision,
    string AdapterLuid,
    bool IsSoftware,
    ulong DedicatedVideoMemoryBytes,
    ulong SharedSystemMemoryBytes);

public interface ISystemInfoInventoryProvider
{
    SystemInfoInventory Collect();
}
