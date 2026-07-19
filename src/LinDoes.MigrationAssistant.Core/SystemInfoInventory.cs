namespace LinDoes.MigrationAssistant.Core;

public sealed record SystemInfoInventory(
    string Source,
    CpuInfo Cpu,
    MemoryInfo Memory,
    IReadOnlyList<string> Warnings);

public sealed record CpuInfo(
    string Architecture,
    uint LogicalProcessorCount,
    string? DisplayName);

public sealed record MemoryInfo(
    ulong? InstalledPhysicalBytes,
    ulong? TotalPhysicalBytes);

public interface ISystemInfoInventoryProvider
{
    SystemInfoInventory Collect();
}
