using System.Text.RegularExpressions;

namespace LinDoes.MigrationAssistant.Core;

public sealed record HardwareIdentifier(
    string Bus,
    string VendorId,
    string ProductId,
    string? SubsystemVendorId,
    string? SubsystemDeviceId,
    string SourceId);

public static partial class HardwareIdNormalizer
{
    public static HardwareIdentifier? Normalize(string? hardwareId)
    {
        if (string.IsNullOrWhiteSpace(hardwareId))
        {
            return null;
        }

        Match pci = PciRegex().Match(hardwareId);
        if (pci.Success)
        {
            return new HardwareIdentifier(
                "pci",
                pci.Groups["vendor"].Value.ToUpperInvariant(),
                pci.Groups["device"].Value.ToUpperInvariant(),
                ToUpperOrNull(pci.Groups["subsystemVendor"]),
                ToUpperOrNull(pci.Groups["subsystemDevice"]),
                hardwareId);
        }

        Match usb = UsbRegex().Match(hardwareId);
        if (usb.Success)
        {
            return new HardwareIdentifier(
                "usb",
                usb.Groups["vendor"].Value.ToUpperInvariant(),
                usb.Groups["product"].Value.ToUpperInvariant(),
                null,
                null,
                hardwareId);
        }

        return null;
    }

    private static string? ToUpperOrNull(Group group) => group.Success ? group.Value.ToUpperInvariant() : null;

    [GeneratedRegex(@"(?:^|\\)PCI\\VEN_(?<vendor>[0-9A-Fa-f]{4})&DEV_(?<device>[0-9A-Fa-f]{4})(?:&SUBSYS_(?<subsystemDevice>[0-9A-Fa-f]{4})(?<subsystemVendor>[0-9A-Fa-f]{4}))?(?:&|$)")]
    private static partial Regex PciRegex();

    [GeneratedRegex(@"(?:^|\\)USB\\VID_(?<vendor>[0-9A-Fa-f]{4})&PID_(?<product>[0-9A-Fa-f]{4})(?:&|$)")]
    private static partial Regex UsbRegex();
}
