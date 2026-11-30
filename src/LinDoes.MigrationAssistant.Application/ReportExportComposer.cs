using System.Globalization;
using System.Text;

namespace LinDoes.MigrationAssistant.Application;

public enum ReportExportOutcome
{
    Saved,
    Cancelled,
    Failed,
    NotAvailable
}

/// <summary>Destination for an exported report. The desktop implementation shows a save dialog; tests use fakes.</summary>
public interface IReportExportTarget
{
    ReportExportOutcome Save(string suggestedFileName, string content);
}

/// <summary>
/// Pure composition of a single privacy-safe Markdown report from the typed presentation state that the
/// four pages already display. It never reads providers, raw inventories, exception text, or file paths.
/// </summary>
public static class ReportExportComposer
{
    public const string Title = "# LinDoes migration report";

    public const string Disclaimer = "Generated locally by the read-only LinDoes Migration Assistant. Nothing on this PC was changed and nothing was uploaded. This report is not a migration verdict: unknown means evidence is missing, not that something is unsupported.";

    public static string SuggestedFileName(DateTimeOffset exportedAt) =>
        string.Create(CultureInfo.InvariantCulture, $"LinDoes-report-{exportedAt:yyyy-MM-dd}.md");

    public static string Compose(OverviewInputs inputs, OverviewSnapshot overview, DateTimeOffset exportedAt)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(overview);

        StringBuilder md = new();
        md.AppendLine(Title).AppendLine();
        md.AppendLine(string.Create(CultureInfo.InvariantCulture, $"Exported: {exportedAt:yyyy-MM-dd HH:mm zzz}")).AppendLine();
        md.AppendLine(Disclaimer).AppendLine();
        AppendOverview(md, overview);
        AppendGames(md, inputs.Games);
        AppendHardware(md, inputs.Hardware);
        AppendReadiness(md, inputs.Readiness);
        return md.ToString().Replace("\r\n", "\n", StringComparison.Ordinal);
    }

    /// <summary>Escapes Markdown control characters and flattens line breaks so content cannot change report structure.</summary>
    public static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        StringBuilder escaped = new(value.Length + 8);
        foreach (char c in value)
        {
            switch (c)
            {
                case '\r':
                case '\n':
                case '\t':
                    escaped.Append(' ');
                    break;
                case '\\':
                case '`':
                case '*':
                case '_':
                case '[':
                case ']':
                case '<':
                case '>':
                case '|':
                case '#':
                case '!':
                case '~':
                    escaped.Append('\\').Append(c);
                    break;
                default:
                    escaped.Append(c);
                    break;
            }
        }

        return escaped.ToString();
    }

    private static void AppendOverview(StringBuilder md, OverviewSnapshot overview)
    {
        md.AppendLine("## Overview").AppendLine();
        md.Append("**").Append(Escape(overview.HeadingText)).AppendLine("**").AppendLine();
        md.AppendLine("### Important attention").AppendLine();
        AppendList(md, overview.AttentionItems.Select(static item => item.Text), overview.AttentionSummaryText);
        md.AppendLine("### Coverage and source health").AppendLine();
        AppendList(md, overview.CoverageItems.Select(static item => $"{OverviewText.SectionName(item.Section)}: {item.Text}"), overview.CoverageSummaryText);
        md.AppendLine("### Summary").AppendLine();
        foreach (OverviewSummaryCard card in overview.Cards)
        {
            md.Append("- **").Append(Escape(card.Title)).Append(":** ").AppendLine(Escape(string.Join("; ", card.Lines)));
        }

        md.AppendLine();
    }

    private static void AppendGames(StringBuilder md, OverviewGamesInput games)
    {
        md.AppendLine("## Games").AppendLine();
        if (!AppendSectionState(md, "Games", games.State)) return;

        if (games.Games.Count == 0)
        {
            md.AppendLine("No games were reported.").AppendLine();
        }
        else
        {
            md.AppendLine("| Game | Steam App ID | Importance | Compatibility | Source health |");
            md.AppendLine("| --- | --- | --- | --- | --- |");
            foreach (GameViewModel game in games.Games)
            {
                md.AppendLine(Row(
                    game.Name,
                    game.SteamAppId.ToString(CultureInfo.InvariantCulture),
                    game.Importance.ToString(),
                    game.CompatibilityText,
                    game.SourceHealthText));
            }

            md.AppendLine();
        }

        if (games.Notices.Count > 0)
        {
            md.AppendLine("Notices:").AppendLine();
            foreach (string message in games.Notices.Select(static notice => notice.Message).Distinct(StringComparer.Ordinal))
            {
                md.Append("- ").AppendLine(Escape(message));
            }

            md.AppendLine();
        }
    }

    private static void AppendHardware(StringBuilder md, OverviewHardwareInput hardware)
    {
        md.AppendLine("## Hardware").AppendLine();
        if (!AppendSectionState(md, "Hardware", hardware.State)) return;

        if (hardware.Devices.Count == 0)
        {
            md.AppendLine("No devices were reported.").AppendLine();
            return;
        }

        md.AppendLine("| Device | Identifier | Match | Capabilities |");
        md.AppendLine("| --- | --- | --- | --- |");
        foreach (HardwareDeviceViewModel device in hardware.Devices)
        {
            string capabilities = device.AllCapabilities.Count == 0
                ? "None reported"
                : string.Join("; ", device.AllCapabilities.Select(static capability => $"{capability.Capability}: {capability.StatusText}"));
            md.AppendLine(Row(device.DisplayName, device.SafeIdentifier, device.MatchState, capabilities));
        }

        md.AppendLine();
    }

    private static void AppendReadiness(StringBuilder md, OverviewReadinessInput readiness)
    {
        md.AppendLine("## Windows Readiness").AppendLine();
        if (!AppendSectionState(md, "Windows Readiness", readiness.State)) return;
        WindowsReadinessReportSnapshot? report = readiness.Report;
        if (report is null)
        {
            md.AppendLine("No Windows Readiness data is included.").AppendLine();
            return;
        }

        md.Append("- Boot mode: ").AppendLine(Escape(report.Firmware.BootModeText));
        md.Append("- Secure Boot: ").AppendLine(Escape(report.Firmware.SecureBootText));
        md.AppendLine();

        md.AppendLine("### Storage").AppendLine();
        if (report.StorageNotice is not null) md.AppendLine(Escape(report.StorageNotice)).AppendLine();
        if (report.Disks.Count > 0)
        {
            foreach (ReadinessDiskPresentation disk in report.Disks)
            {
                md.Append("- ").AppendLine(Escape($"{disk.DiskLabel}: {disk.SummaryText}; {disk.ObservationText}"));
                foreach (ReadinessPartitionPresentation partition in disk.Partitions)
                {
                    md.Append("  - ").AppendLine(Escape(partition.AutomationName));
                }
            }

            md.AppendLine();
        }

        md.AppendLine("### BitLocker").AppendLine();
        if (report.BitLockerNotice is not null) md.AppendLine(Escape(report.BitLockerNotice)).AppendLine();
        if (report.BitLockerVolumes.Count > 0)
        {
            foreach (BitLockerVolumePresentation volume in report.BitLockerVolumes)
            {
                md.Append("- ").AppendLine(Escape(volume.AutomationName));
            }

            md.AppendLine();
        }

        md.AppendLine("### Readiness warnings").AppendLine();
        AppendList(md, report.Warnings.Select(static warning => $"{warning.Section}: {warning.Message} (code {warning.Code})"), report.WarningSummaryText);
    }

    /// <summary>Writes the section lifecycle state. Returns true when completed section data follows.</summary>
    private static bool AppendSectionState(StringBuilder md, string name, OverviewSectionState state)
    {
        if (!state.HasCompletedReport)
        {
            md.AppendLine(state.LastScanFailed
                ? $"The {name} scan could not be completed. No {name} data is included."
                : state.IsScanning
                    ? $"The {name} scan was still in progress. No {name} data is included."
                    : $"{name} was not scanned. No {name} data is included.");
            md.AppendLine();
            return false;
        }

        if (state.LastScanFailed)
        {
            md.AppendLine($"The latest {name} refresh could not be completed. The previous {name} scan is included.").AppendLine();
        }

        return true;
    }

    private static void AppendList(StringBuilder md, IEnumerable<string> items, string emptyText)
    {
        string[] values = items.ToArray();
        if (values.Length == 0)
        {
            md.AppendLine(Escape(emptyText));
        }
        else
        {
            foreach (string value in values)
            {
                md.Append("- ").AppendLine(Escape(value));
            }
        }

        md.AppendLine();
    }

    private static string Row(params string[] cells) => "| " + string.Join(" | ", cells.Select(Escape)) + " |";
}
