namespace LinDoes.MigrationAssistant.Core;

public sealed record HardwareDevice(
    string InstanceId,
    string? Description,
    string? ClassName,
    string? ClassGuid,
    string? Manufacturer,
    string? Service,
    string? DriverKey,
    IReadOnlyList<string> HardwareIds,
    IReadOnlyList<string> CompatibleIds,
    IReadOnlyList<HardwareIdentifier> NormalizedIds);

public sealed record HardwareInventory(
    string Source,
    IReadOnlyList<HardwareDevice> Devices);

public interface IHardwareInventoryProvider
{
    HardwareInventory Collect();
}
