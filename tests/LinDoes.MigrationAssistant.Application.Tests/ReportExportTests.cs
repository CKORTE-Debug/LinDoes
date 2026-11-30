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
        string md = Export(Inputs(
            Done, Done, Done,
            gameRows: [OverviewComposerTests.Game(1, "Broadly compatible")],
            devices: [OverviewComposerTests.Device("Device A", "Matched", ("video", "full"))]));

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
        string md = Export(Inputs(Done, NotScanned, NotScanned, gameRows: [hostile]));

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
        Assert.Contains(@"- Storage: Some storage layout observations could not be read. (code storage.layout\_incomplete)", md, StringComparison.Ordinal);
    }

    [Fact]
    public void ReportNeverContainsPercentagesOrOverclaims()
    {
        string md = Export(Inputs(
            Done, Done, Done,
            gameRows: [OverviewComposerTests.Game(1, "Unknown — not an incompatibility claim")],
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
        OverviewSectionState gamesState,
        OverviewSectionState hardwareState,
        OverviewSectionState readinessState,
        IReadOnlyList<GameViewModel>? gameRows = null,
        IReadOnlyList<HardwareDeviceViewModel>? devices = null,
        IReadOnlyList<string>? warnings = null) => new(
            new OverviewGamesInput(gamesState, gameRows ?? [], [], []),
            new OverviewHardwareInput(hardwareState, devices ?? []),
            new OverviewReadinessInput(readinessState, readinessState.HasCompletedReport ? OverviewComposerTests.Readiness(warnings ?? []) : null));
}

public sealed class OverviewExportViewModelTests
{
    private static readonly DateTimeOffset ExportedAt = new(2026, 11, 30, 13, 5, 0, TimeSpan.FromHours(9));

    [Fact]
    public void ExportIsUnavailableBeforeAnyScanAndCallsNoTarget()
    {
        Harness harness = new();
        CapturingTarget target = new(ReportExportOutcome.Saved);

        Assert.False(harness.Overview.CanExport);
        Assert.Equal(ReportExportOutcome.NotAvailable, harness.Overview.Export(target, ExportedAt));

        Assert.Equal(0, target.Calls);
        Assert.Equal(OverviewPageViewModel.ExportNotAvailableText, harness.Overview.ExportStatusText);
        Assert.Equal(0, harness.HardwareCount);
    }

    [Fact]
    public async Task ExportAfterScansSavesComposedReportWithoutTriggeringScans()
    {
        Harness harness = new();
        await harness.Overview.EnsureScannedAsync();
        Assert.True(harness.Overview.CanExport);
        int hardwareBefore = harness.HardwareCount;
        int readinessBefore = harness.ReadinessCount;
        CapturingTarget target = new(ReportExportOutcome.Saved);

        Assert.Equal(ReportExportOutcome.Saved, harness.Overview.Export(target, ExportedAt));

        Assert.Equal(1, target.Calls);
        Assert.Equal("LinDoes-report-2026-11-30.md", target.FileName);
        Assert.Contains("## Hardware", target.Content, StringComparison.Ordinal);
        Assert.Contains("Synthetic device", target.Content, StringComparison.Ordinal);
        Assert.Contains("Synthetic game 1", target.Content, StringComparison.Ordinal);
        Assert.Equal(OverviewPageViewModel.ExportSavedText, harness.Overview.ExportStatusText);
        Assert.Equal(hardwareBefore, harness.HardwareCount);
        Assert.Equal(readinessBefore, harness.ReadinessCount);
    }

    [Fact]
    public async Task CancelledAndFailedSavesProduceSafeStatus()
    {
        Harness harness = new();
        await harness.Overview.EnsureScannedAsync();

        Assert.Equal(ReportExportOutcome.Cancelled, harness.Overview.Export(new CapturingTarget(ReportExportOutcome.Cancelled), ExportedAt));
        Assert.Equal(OverviewPageViewModel.ExportCancelledText, harness.Overview.ExportStatusText);

        Assert.Equal(ReportExportOutcome.Failed, harness.Overview.Export(new ThrowingTarget(), ExportedAt));
        Assert.Equal(OverviewPageViewModel.ExportFailedText, harness.Overview.ExportStatusText);
        Assert.DoesNotContain("Alice", harness.Overview.ExportStatusText!, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class CapturingTarget(ReportExportOutcome outcome) : IReportExportTarget
    {
        public int Calls { get; private set; }
        public string FileName { get; private set; } = string.Empty;
        public string Content { get; private set; } = string.Empty;

        public ReportExportOutcome Save(string suggestedFileName, string content)
        {
            Calls++;
            FileName = suggestedFileName;
            Content = content;
            return outcome;
        }
    }

    private sealed class ThrowingTarget : IReportExportTarget
    {
        public ReportExportOutcome Save(string suggestedFileName, string content) =>
            throw new IOException(@"C:\Users\Alice\Documents is not writable");
    }

    private sealed class Harness
    {
        private readonly CountingHardwareService hardwareService = new();
        private readonly CountingReadinessService readinessService = new();

        public Harness()
        {
            ReportScanCoordinator coordinator = new();
            GamesPageViewModel games = new(new SyntheticGamesService(), coordinator);
            HardwarePageViewModel hardware = new(hardwareService, coordinator);
            WindowsReadinessPageViewModel readiness = new(readinessService, coordinator);
            Overview = new OverviewPageViewModel(games, hardware, readiness);
        }

        public OverviewPageViewModel Overview { get; }
        public int HardwareCount => hardwareService.Count;
        public int ReadinessCount => readinessService.Count;
    }

    private sealed class SyntheticGamesService : IGameCompatibilityReportService
    {
        public GameCompatibilityReportSession StartSession()
        {
            SteamAppInventory[] apps = [new SteamAppInventory(1, "Synthetic game 1", null, true)];
            SteamInventory inventory = new(WindowsSteamInventoryProvider.StableSource, new(true, null), [new(0, true, null, apps)], []);
            return new GameCompatibilityReportService(new SyntheticSteamProvider(inventory), [new SyntheticCompatibilityProvider()]).StartSession();
        }
    }

    private sealed class SyntheticSteamProvider(SteamInventory inventory) : ISteamInventoryProvider
    {
        public SteamInventory Collect() => inventory;
    }

    private sealed class SyntheticCompatibilityProvider : IGameCompatibilityProvider
    {
        public string Name => "synthetic-offline";
        public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Success(Name, [new(
            GameCompatibilityStatus.Unknown,
            GameCompatibilityEvidenceScope.General,
            new(Name, "synthetic dataset", null, null, null, "1", GameCompatibilityConfidence.High, $"steam_app:{request.SteamAppId}"),
            null, null, null, false)]);
    }

    private sealed class CountingHardwareService : IHardwareCompatibilityReportService
    {
        private int count;
        public int Count => Volatile.Read(ref count);

        public HardwareCompatibilityReportSnapshot Scan()
        {
            Interlocked.Increment(ref count);
            return new HardwareCompatibilityReportSnapshot(
                [new HardwareDevicePresentation("Synthetic device", "PCI 1234:5678", "Matched", [new HardwareCapabilityPresentation("graphics", "full", "No provenance available", null)])]);
        }
    }

    private sealed class CountingReadinessService : IWindowsReadinessReportService
    {
        private int count;
        public int Count => Volatile.Read(ref count);

        public WindowsReadinessReportSnapshot Scan()
        {
            Interlocked.Increment(ref count);
            return OverviewComposerTests.Readiness([]);
        }
    }
}
