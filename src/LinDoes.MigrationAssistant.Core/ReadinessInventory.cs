namespace LinDoes.MigrationAssistant.Core;

public sealed record ReadinessInventory(
    string Source,
    FirmwareReadiness Firmware,
    IReadOnlyList<ReadinessDisk> Disks,
    IReadOnlyList<string> Warnings);

public sealed record FirmwareReadiness(
    string BootMode,
    string SecureBoot);

public sealed record ReadinessDisk(
    uint? DiskNumber,
    ulong? SizeBytes,
    string PartitionStyle,
    bool? IsBoot,
    bool? IsSystem,
    bool? IsOffline,
    bool? IsReadOnly,
    IReadOnlyList<ReadinessPartition> Partitions);

public sealed record ReadinessPartition(
    uint PartitionNumber,
    ulong OffsetBytes,
    ulong SizeBytes,
    string? DriveLetter,
    bool? IsBoot,
    bool? IsSystem,
    string? GptType,
    string? MbrType);

public interface IReadinessInventoryProvider
{
    ReadinessInventory Collect();
}
