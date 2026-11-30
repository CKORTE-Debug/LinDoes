using System.Globalization;
using System.Text;
using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.LiveProbe;

public static class LiveComparisonStatus
{
    public const string DriverBound = "driver_bound";
    public const string PresentNoDriver = "present_no_driver";
    public const string NotDetected = "not_detected";

    public static string Text(string status) => status switch
    {
        DriverBound => "Kernel driver bound",
        PresentNoDriver => "Present, no driver bound",
        NotDetected => "Not detected in this live session",
        _ => "Unrecognized result"
    };
}

public sealed record LiveComparisonEntry(string Bus, string Identifier, string WindowsName, string Status, string? LinuxDriver);

public sealed record LiveComparisonReport(
    int SchemaVersion,
    IReadOnlyList<LiveComparisonEntry> Devices,
    int DriverBound,
    int PresentNoDriver,
    int NotDetected);

/// <summary>Compares the Windows PnP inventory with a Linux live probe by bus, vendor, and product identifier.</summary>
public static class LiveComparer
{
    public static LiveComparisonReport Compare(HardwareInventory windows, LiveProbeReport linux)
    {
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(linux);

        Dictionary<string, LiveProbeDevice[]> linuxByKey = linux.Devices
            .GroupBy(static device => Key(device.Bus, device.VendorId, device.ProductId), StringComparer.Ordinal)
            .ToDictionary(static group => group.Key, static group => group.ToArray(), StringComparer.Ordinal);

        HashSet<string> seen = new(StringComparer.Ordinal);
        List<LiveComparisonEntry> entries = [];
        foreach (HardwareDevice? device in windows.Devices ?? [])
        {
            if (device is null) continue;
            HardwareIdentifier? id = (device.NormalizedIds ?? []).FirstOrDefault(static candidate =>
                candidate is not null
                && candidate.Bus is "pci" or "usb"
                && !string.IsNullOrWhiteSpace(candidate.VendorId)
                && !string.IsNullOrWhiteSpace(candidate.ProductId));
            if (id is null) continue;
            string key = Key(id.Bus, id.VendorId, id.ProductId);
            if (!seen.Add(key)) continue;

            string status = LiveComparisonStatus.NotDetected;
            string? driver = null;
            if (linuxByKey.TryGetValue(key, out LiveProbeDevice[]? matches))
            {
                driver = matches.Select(static match => match.Driver).FirstOrDefault(static candidate => candidate is not null);
                status = driver is null ? LiveComparisonStatus.PresentNoDriver : LiveComparisonStatus.DriverBound;
            }

            entries.Add(new LiveComparisonEntry(
                id.Bus,
                string.Create(CultureInfo.InvariantCulture, $"{id.Bus.ToUpperInvariant()} {id.VendorId.ToUpperInvariant()}:{id.ProductId.ToUpperInvariant()}"),
                string.IsNullOrWhiteSpace(device.Description) ? "Unknown device" : device.Description.Trim(),
                status,
                driver));
        }

        LiveComparisonEntry[] ordered = entries
            .OrderBy(static entry => StatusOrder(entry.Status))
            .ThenBy(static entry => entry.Bus, StringComparer.Ordinal)
            .ThenBy(static entry => entry.Identifier, StringComparer.Ordinal)
            .ToArray();
        return new LiveComparisonReport(
            1,
            ordered,
            ordered.Count(static entry => entry.Status == LiveComparisonStatus.DriverBound),
            ordered.Count(static entry => entry.Status == LiveComparisonStatus.PresentNoDriver),
            ordered.Count(static entry => entry.Status == LiveComparisonStatus.NotDetected));
    }

    private static int StatusOrder(string status) => status switch
    {
        LiveComparisonStatus.NotDetected => 0,
        LiveComparisonStatus.PresentNoDriver => 1,
        _ => 2
    };

    private static string Key(string bus, string vendor, string product) => $"{bus}:{vendor}:{product}".ToUpperInvariant();
}

public static class LiveComparisonMarkdown
{
    public const string Disclaimer = "Read-only comparison from a Linux live session. Nothing was installed or changed. A bound driver means Linux recognised the device; it does not prove every feature works. Not detected can also mean the device was unplugged, disabled in firmware, or exposed differently on Linux.";

    public static string Compose(LiveProbeReport probe, LiveComparisonReport comparison)
    {
        ArgumentNullException.ThrowIfNull(probe);
        ArgumentNullException.ThrowIfNull(comparison);
        StringBuilder md = new();
        md.AppendLine("# LinDoes live USB comparison").AppendLine();
        md.Append("- Kernel: ").AppendLine(ReportExportComposer.Escape(probe.KernelRelease ?? "Unknown"));
        md.Append("- Distribution: ").AppendLine(ReportExportComposer.Escape($"{probe.DistributionName ?? "Unknown"} {probe.DistributionVersion}".Trim()));
        md.Append("- Boot mode: ").AppendLine(probe.BootMode);
        md.AppendLine();
        md.AppendLine(Disclaimer).AppendLine();
        md.AppendLine(string.Create(CultureInfo.InvariantCulture,
            $"Summary: kernel driver bound: {comparison.DriverBound}; present, no driver bound: {comparison.PresentNoDriver}; not detected: {comparison.NotDetected}."));
        md.AppendLine();

        if (comparison.Devices.Count == 0)
        {
            md.AppendLine("The Windows inventory contained no PCI or USB devices to compare.").AppendLine();
        }
        else
        {
            md.AppendLine("| Windows device | Identifier | Linux result | Linux driver |");
            md.AppendLine("| --- | --- | --- | --- |");
            foreach (LiveComparisonEntry entry in comparison.Devices)
            {
                md.Append("| ").Append(ReportExportComposer.Escape(entry.WindowsName))
                    .Append(" | ").Append(ReportExportComposer.Escape(entry.Identifier))
                    .Append(" | ").Append(LiveComparisonStatus.Text(entry.Status))
                    .Append(" | ").Append(ReportExportComposer.Escape(entry.LinuxDriver ?? "None"))
                    .AppendLine(" |");
            }

            md.AppendLine();
        }

        LiveProbeSubsystems subsystems = probe.Subsystems;
        md.AppendLine("## Live session subsystems").AppendLine();
        md.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- Network interfaces: {subsystems.NetworkInterfaces} (with link: {subsystems.NetworkInterfacesWithLink})"));
        md.AppendLine(string.Create(CultureInfo.InvariantCulture, $"- Sound cards: {subsystems.SoundCards}"));
        md.Append(string.Create(CultureInfo.InvariantCulture, $"- Graphics devices: {subsystems.GraphicsDevices}; drivers: "))
            .AppendLine(subsystems.GraphicsDrivers.Count == 0 ? "None" : ReportExportComposer.Escape(string.Join(", ", subsystems.GraphicsDrivers)));
        md.AppendLine();

        if (probe.Warnings.Count > 0)
        {
            md.AppendLine("## Probe warnings").AppendLine();
            foreach (string warning in probe.Warnings)
            {
                md.Append("- ").AppendLine(ReportExportComposer.Escape(warning));
            }

            md.AppendLine();
        }

        return md.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
    }
}
