using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Application.Tests;

public sealed class ReportExportComposerTests
{
    private static readonly OverviewSectionState Done = new(true, false, false);
    private static readonly OverviewSectionState NotScanned = new(false, false, false);
    private static readonly OverviewSectionState Failed = new(false, false, true);
    private static readonly DateTimeOffset ExportedAt = new(2026, 11, 30, 13, 5, 0, TimeSpan.FromHours(9));

    [Fact]
    public void HeaderDisclaimerAndSectionOrderAreFixed()
    {
        string md = Export(Inputs(Done, Done, Done, games: [OverviewComposerTests.Game(1, "Broadly compatible")], devices: [OverviewComposerTests.Device("Device A", "Matched", ("video", "full"))]));

        Assert.StartsWith("# LinDoes migration report\n", md, StringComparison.Ordinal);
        Assert.Contains("Exported: 2026-11-30 13:05 +09:00", md, StringComparison.Ordinal);
        Assert.Contains("nothing was uploaded", md, StringComparison.Ordinal);
        Assert.Contains("not a migration verdict", md, StringComparison.Ordinal);
        int overview = md.IndexOf("## Overview", StringComparison.Ordinal);
        int games = md.IndexOf("## Games", StringComparison.Ordinal);
        int hardware = md.IndexOf("## Hardware", StringComparison.Ordinal);
        int readiness = md.IndexOf("## Windows Readiness", StringComparison.Ordinal);
        Assert.True(overview > 0 && overview < games && games < hardware && hardware < readiness);
        Assert.DoesNotContain("\r", md, StringComparison.Ordinal);
        Assert.Contains("| Game 1 | 1 | Unspecified | Broadly compatible | No evidence |", md, StringComparison.Ordinal);
        Assert.Contains("| Device A | PCI 1234:5678 | Matched | video: Full |", md, StringComparison.Ordinal);
    }

    [Fact]
    public void UnscannedAndFailedSectionsAreExplicitAndFabricateNothing()
    {
        string md = Export(Inputs(Done, NotScanned, Failed));

        Assert.Contains("Hardware was not scanned. No Hardware data is included.", md, StringComparison.Ordinal);
        Assert.Contains("The Windows Readiness scan could not be completed. No Windows Readiness data is included.", md, StringComparison.Ordinal);
        Assert.DoesNotContain("| Device |", md, StringComparison.Ordinal);
        Assert.DoesNotContain("Boot mode:", md, StringComparison.Ordinal);
        Assert.Contains("No games were reported.", md, StringComparison.Ordinal);
    }

    [Fact]
    public void MarkdownControlCharactersInNamesAreEscaped()
    {
        GameViewModel hostile = OverviewComposerTests.Game(7, "Broadly compatible") with { Name = "*Evil* | [x](y) # <b>_\nnext" };
        string md = Export(Inputs(Done, NotScanned, NotScanned, games: [hostile]));

        Assert.Contains(@"\*Evil\* \| \[x\](y) \# \<b\>\_ next", md, StringComparison.Ordinal);
        Assert.DoesNotContain("| [x]", md, StringComparison.Ordinal);
        Assert.DoesNotContain("<b>", md, StringComparison.Ordinal);
        Assert.Equal(@"a\\b", ReportExportComposer.Escape(@"a\b"));
        Assert.Equal(string.Empty, ReportExportComposer.Escape(null));
    }

    [Fact]
    public void ReadinessFactsNoticesAndWarningsAreIncluded()
    {
        WindowsReadinessReportSnapshot readiness = WindowsReadinessReportService.Project(
            WindowsReadinessReportServiceTests.Inventory(warnings: ["storage.layout_incomplete"]));
        OverviewInputs inputs = new(
            new OverviewGamesInput(NotScanned, [], [], []),
            new OverviewHardwareInput(NotScanned, []),
            new OverviewReadinessInput(Done, readiness));

        string md = Export(inputs);

        Assert.Contains("- Boot mode: UEFI", md, StringComparison.Ordinal);
        Assert.Contains("- Secure Boot: Enabled", md, StringComparison.Ordinal);
        Assert.Contains("- Disk 0: Size: 1 GiB (1,073,741,824 bytes); Partition style: GPT;", md, StringComparison.Ordinal);
        Assert.Contains("  - Partition 1; ", md, StringComparison.Ordinal);
        Assert.Contains("- BitLocker volume, drive letter: C; ", md, StringComparison.Ordinal);
        Assert.Contains("Some storage layout observations could not be read. The disks listed are the observations that were collected.", md, StringComparison.Ordinal);
        Assert.Contains("- Storage: Some storage layout observations could not be read. (code storage.layout\\_incomplete)", md, StringComparison.Ordinal);
    }

    [Fact]
    public void ReportNeverContainsPercentagesOrOverclaims()
    {
        string md = Export(Inputs(
            Done, Done, Done,
            games: [OverviewComposerTests.Game(1, "Unknown — not an incompatibility claim")],
            devices: [OverviewComposerTests.Device("Device A", "Matched", ("rgb", "unsupported"))],
            warnings: ["bitlocker.status_unavailable"]));

        Assert.DoesNotContain("%", md, StringComparison.Ordinal);
        Assert.DoesNotContain("everything will work", md, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("install ready", md, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("**Needs attention**", md, StringComparison.Ordinal);
    }

    [Fact]
    public void SuggestedFileNameContainsOnlyTheDate()
    {
        Assert.Equal("LinDoes-report-2026-11-30.md", ReportExportComposer.SuggestedFileName(ExportedAt));
    }

    private static string Export(OverviewInputs inputs) => ReportExportComposer.Compose(inputs, OverviewComposer.Compose(inputs), ExportedAt);

    private static OverviewInputs Inputs(
        OverviewSectionState games,
        OverviewSectionState hardware,
        OverviewSectionState readiness,
        IReadOnlyList<GameViewModel>? games2 = null,
        IReadOnlyList<HardwareDeviceViewModel>? devices = null,
        IReadOnlyList<string>? warnings = null) => throw new NotSupportedException();
}
