namespace LinDoes.MigrationAssistant.Core;

public sealed record HardwareDevice(
    string InstanceId,
    string? Description,
    IReadOnlyList<string> HardwareIds,
    IReadOnlyList<HardwareIdentifier> NormalizedIds);

public sealed record HardwareInventory(
    DateTimeOffset CollectedAt,
    string Source,
    IReadOnlyList<HardwareDevice> Devices);

public interface IHardwareInventoryProvider
{
    HardwareInventory Collect();
}
