using System.Globalization;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Application;

public enum OverviewSection
{
    Overview,
    Games,
    Hardware,
    Readiness
}

public enum OverviewHeadingState
{
    NotYetAvailable,
    NeedsAttention,
    SomeInformationUnknown,
    NoKnownBlockersInAvailableData
}

public sealed record OverviewSectionState(bool HasCompletedReport, bool IsScanning, bool LastScanFailed);

public sealed record OverviewGamesInput(
    OverviewSectionState State,
    IReadOnlyList<GameViewModel> Games,
    IReadOnlyList<HighlightViewModel> Highlights,
    IReadOnlyList<NoticeViewModel> Notices);

public sealed record OverviewHardwareInput(OverviewSectionState State, IReadOnlyList<HardwareDeviceViewModel> Devices);

public sealed record OverviewReadinessInput(OverviewSectionState State, WindowsReadinessReportSnapshot? Report);

public sealed record OverviewInputs(OverviewGamesInput Games, OverviewHardwareInput Hardware, OverviewReadinessInput Readiness);

public sealed record OverviewAttentionItem(OverviewSection Target, string Text)
{
    public string AutomationName => $"Attention: {Text}. Opens the {OverviewText.SectionName(Target)} page.";
}

public sealed record OverviewCoverageItem(OverviewSection Section, string Text)
{
    public string AutomationName => $"Coverage, {OverviewText.SectionName(Section)}: {Text}";
}

public sealed record OverviewSummaryCard(OverviewSection Target, string Title, IReadOnlyList<string> Lines)
{
    public string Text => string.Join(Environment.NewLine, Lines);

    public string AutomationName => Target == OverviewSection.Overview
        ? $"{Title} summary: {string.Join("; ", Lines)}. Moves to the coverage list."
        : $"{Title} summary: {string.Join("; ", Lines)}. Opens the {OverviewText.SectionName(Target)} page.";
}

public sealed record OverviewSnapshot(
    OverviewHeadingState HeadingState,
    string HeadingText,
    IReadOnlyList<OverviewAttentionItem> AttentionItems,
    string AttentionSummaryText,
    IReadOnlyList<OverviewCoverageItem> CoverageItems,
    string CoverageSummaryText,
    IReadOnlyList<OverviewSummaryCard> Cards);

public static class OverviewText
{
    public static string SectionName(OverviewSection section) => section switch
    {
        OverviewSection.Overview => "Overview",
        OverviewSection.Games => "Games",
        OverviewSection.Hardware => "Hardware",
        OverviewSection.Readiness => "Windows Readiness",
        _ => "Unknown section"
    };
}

/// <summary>
/// Pure composition of the Overview / migration summary from the published typed state of the
/// Games, Hardware, and Windows Readiness pages. It never scans, ranks, scores, or reinterprets.
/// Attention items are exactly Core game highlights (Core order) followed by capabilities whose
/// canonical hardware status is <c>unsupported</c>. Everything else that limits certainty is coverage.
/// </summary>
public static class OverviewComposer
{
    public const string WaitingHeading = "Waiting for scan results";
    public const string NeedsAttentionHeading = "Needs attention";
    public const string SomeUnknownHeading = "Some information is unknown";
    public const string NoKnownBlockersHeading = "No known blockers in the available data";
    public const string NoAttentionText = "No known attention items in the available data.";
    public const string NoCoverageLimitationsText = "No coverage limitations were reported in the available data.";

    private static readonly GameCompatibilityStatus[] GameStatusOrder =
    [
        GameCompatibilityStatus.BroadlyCompatible,
        GameCompatibilityStatus.CompatibleWithLimitations,
        GameCompatibilityStatus.Unknown,
        GameCompatibilityStatus.Incompatible,
        GameCompatibilityStatus.MultiplayerBlocked,
        GameCompatibilityStatus.ConflictingEvidence
    ];

    private static readonly (string Status, string Label)[] HardwareStatusOrder =
    [
        ("full", "Full"),
        ("partial", "Partial"),
        ("alternative_available", "Alternative available"),
        ("experimental", "Experimental"),
        ("unknown", "Unknown"),
        ("unsupported", "Unsupported")
    ];

    public static OverviewSnapshot Compose(OverviewInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        List<OverviewAttentionItem> attention = [];
        List<OverviewCoverageItem> coverage = [];
        List<OverviewSummaryCard> cards = [];

        ComposeGames(inputs.Games, attention, coverage, cards);
        ComposeHardware(inputs.Hardware, attention, coverage, cards);
        ComposeReadiness(inputs.Readiness, coverage, cards);
        cards.Add(new OverviewSummaryCard(
            OverviewSection.Overview,
            "Data coverage",
            [$"{Count(coverage.Count, "coverage limitation", "coverage limitations")} reported"]));

        bool anyCompleted = inputs.Games.State.HasCompletedReport
            || inputs.Hardware.State.HasCompletedReport
            || inputs.Readiness.State.HasCompletedReport;
        OverviewHeadingState state = !anyCompleted
            ? OverviewHeadingState.NotYetAvailable
            : attention.Count > 0
                ? OverviewHeadingState.NeedsAttention
                : coverage.Count > 0
                    ? OverviewHeadingState.SomeInformationUnknown
                    : OverviewHeadingState.NoKnownBlockersInAvailableData;

        return new OverviewSnapshot(
            state,
            HeadingText(state),
            attention,
            attention.Count == 0 ? NoAttentionText : $"{Count(attention.Count, "attention item", "attention items")}.",
            coverage,
            coverage.Count == 0 ? NoCoverageLimitationsText : $"{Count(coverage.Count, "coverage limitation", "coverage limitations")}.",
            cards);
    }

    public static string HeadingText(OverviewHeadingState state) => state switch
    {
        OverviewHeadingState.NotYetAvailable => WaitingHeading,
        OverviewHeadingState.NeedsAttention => NeedsAttentionHeading,
        OverviewHeadingState.SomeInformationUnknown => SomeUnknownHeading,
        OverviewHeadingState.NoKnownBlockersInAvailableData => NoKnownBlockersHeading,
        _ => WaitingHeading
    };

    private static void ComposeGames(OverviewGamesInput input, List<OverviewAttentionItem> attention, List<OverviewCoverageItem> coverage, List<OverviewSummaryCard> cards)
    {
        AddLifecycleCoverage(OverviewSection.Games, input.State, coverage);
        if (!input.State.HasCompletedReport)
        {
            cards.Add(new OverviewSummaryCard(OverviewSection.Games, "Games", [NotAvailableLine(input.State)]));
            return;
        }

        foreach (HighlightViewModel highlight in input.Highlights)
        {
            attention.Add(new OverviewAttentionItem(
                OverviewSection.Games,
                $"{highlight.Importance} game — {highlight.Kind}: {highlight.Name} (compatibility: {highlight.Compatibility})"));
        }

        string unknownLabel = UiText.Compatibility(GameCompatibilityStatus.Unknown);
        int unknownGames = input.Games.Count(game => string.Equals(game.CompatibilityText, unknownLabel, StringComparison.Ordinal));
        if (unknownGames > 0)
        {
            coverage.Add(new OverviewCoverageItem(
                OverviewSection.Games,
                $"{Count(unknownGames, "game has", "games have")} unknown compatibility. Unknown is not an incompatibility claim."));
        }

        foreach (string message in input.Notices.Select(static notice => notice.Message).Distinct(StringComparer.Ordinal))
        {
            coverage.Add(new OverviewCoverageItem(OverviewSection.Games, message));
        }

        List<string> lines = [$"{Count(input.Games.Count, "game", "games")} reported"];
        foreach (GameCompatibilityStatus status in GameStatusOrder)
        {
            string label = UiText.Compatibility(status);
            int count = input.Games.Count(game => string.Equals(game.CompatibilityText, label, StringComparison.Ordinal));
            if (count > 0)
            {
                lines.Add(string.Create(CultureInfo.InvariantCulture, $"{label}: {count}"));
            }
        }

        lines.Add(string.Create(CultureInfo.InvariantCulture, $"Attention items: {input.Highlights.Count}"));
        cards.Add(new OverviewSummaryCard(OverviewSection.Games, "Games", lines));
    }

    private static void ComposeHardware(OverviewHardwareInput input, List<OverviewAttentionItem> attention, List<OverviewCoverageItem> coverage, List<OverviewSummaryCard> cards)
    {
        AddLifecycleCoverage(OverviewSection.Hardware, input.State, coverage);
        if (!input.State.HasCompletedReport)
        {
            cards.Add(new OverviewSummaryCard(OverviewSection.Hardware, "Hardware", [NotAvailableLine(input.State)]));
            return;
        }

        foreach (HardwareDeviceViewModel device in input.Devices)
        {
            foreach (HardwareCapabilityViewModel capability in device.AllCapabilities)
            {
                if (string.Equals(capability.Status, "unsupported", StringComparison.Ordinal))
                {
                    attention.Add(new OverviewAttentionItem(
                        OverviewSection.Hardware,
                        $"Unsupported hardware capability — {device.DisplayName}: {capability.Capability}"));
                }
            }
        }

        int unmatched = input.Devices.Count(static device => !string.Equals(device.MatchState, "Matched", StringComparison.Ordinal));
        if (unmatched > 0)
        {
            coverage.Add(new OverviewCoverageItem(
                OverviewSection.Hardware,
                $"{Count(unmatched, "device has", "devices have")} no matching compatibility record."));
        }

        HardwareCapabilityViewModel[] capabilities = input.Devices.SelectMany(static device => device.AllCapabilities).ToArray();
        int unknownCapabilities = capabilities.Count(static capability => string.Equals(capability.Status, "unknown", StringComparison.Ordinal));
        if (unknownCapabilities > 0)
        {
            coverage.Add(new OverviewCoverageItem(
                OverviewSection.Hardware,
                $"{Count(unknownCapabilities, "hardware capability has", "hardware capabilities have")} unknown compatibility. Unknown is neither supported nor unsupported."));
        }

        List<string> lines =
        [
            $"{Count(input.Devices.Count, "device", "devices")} detected",
            string.Create(CultureInfo.InvariantCulture, $"Matched: {input.Devices.Count - unmatched}; no matching record: {unmatched}")
        ];
        foreach ((string status, string label) in HardwareStatusOrder)
        {
            int count = capabilities.Count(capability => string.Equals(capability.Status, status, StringComparison.Ordinal));
            if (count > 0)
            {
                lines.Add(string.Create(CultureInfo.InvariantCulture, $"{label} capabilities: {count}"));
            }
        }

        cards.Add(new OverviewSummaryCard(OverviewSection.Hardware, "Hardware", lines));
    }

    private static void ComposeReadiness(OverviewReadinessInput input, List<OverviewCoverageItem> coverage, List<OverviewSummaryCard> cards)
    {
        AddLifecycleCoverage(OverviewSection.Readiness, input.State, coverage);
        if (!input.State.HasCompletedReport || input.Report is null)
        {
            cards.Add(new OverviewSummaryCard(OverviewSection.Readiness, "Windows Readiness", [NotAvailableLine(input.State)]));
            return;
        }

        WindowsReadinessReportSnapshot report = input.Report;
        foreach (ReadinessWarningPresentation warning in report.Warnings)
        {
            coverage.Add(new OverviewCoverageItem(OverviewSection.Readiness, $"{warning.Section}: {warning.Message}"));
        }

        cards.Add(new OverviewSummaryCard(
            OverviewSection.Readiness,
            "Windows Readiness",
            [
                $"Boot mode: {report.Firmware.BootModeText}",
                $"Secure Boot: {report.Firmware.SecureBootText}",
                $"{Count(report.Disks.Count, "disk", "disks")} reported",
                $"{Count(report.BitLockerVolumes.Count, "BitLocker volume", "BitLocker volumes")} reported",
                Count(report.Warnings.Count, "readiness warning", "readiness warnings")
            ]));
    }

    private static void AddLifecycleCoverage(OverviewSection section, OverviewSectionState state, List<OverviewCoverageItem> coverage)
    {
        string name = OverviewText.SectionName(section);
        if (!state.HasCompletedReport)
        {
            string text = state.LastScanFailed
                ? $"The {name} scan could not be completed. No {name} data is available."
                : state.IsScanning
                    ? $"The {name} scan is in progress. No {name} data is available yet."
                    : $"{name} has not been scanned yet.";
            coverage.Add(new OverviewCoverageItem(section, text));
        }
        else if (state.LastScanFailed)
        {
            coverage.Add(new OverviewCoverageItem(section, $"The latest {name} refresh could not be completed. The previous {name} scan is shown."));
        }
    }

    private static string NotAvailableLine(OverviewSectionState state) => state.LastScanFailed
        ? "Scan could not be completed"
        : state.IsScanning ? "Scan in progress" : "Not scanned yet";

    private static string Count(int count, string singular, string plural) => count == 1
        ? $"1 {singular}"
        : string.Create(CultureInfo.InvariantCulture, $"{count} {plural}");
}
