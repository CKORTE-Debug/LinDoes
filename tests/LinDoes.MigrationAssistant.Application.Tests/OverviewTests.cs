using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Application.Tests;

public sealed class OverviewComposerTests
{
    private const string UnknownGame = "Unknown — not an incompatibility claim";
    private static readonly OverviewSectionState Done = new(true, false, false);
    private static readonly OverviewSectionState NotScanned = new(false, false, false);

    [Fact]
    public void NoCompletedSectionIsNotYetAvailableAndListsEverySectionAsNotScanned()
    {
        OverviewSnapshot snapshot = OverviewComposer.Compose(Inputs(NotScanned, NotScanned, NotScanned));

        Assert.Equal(OverviewHeadingState.NotYetAvailable, snapshot.HeadingState);
        Assert.Equal("Waiting for scan results", snapshot.HeadingText);
        Assert.Empty(snapshot.AttentionItems);
        Assert.Equal("No known attention items in the available data.", snapshot.AttentionSummaryText);
        Assert.Equal(3, snapshot.CoverageItems.Count(item => item.Text.EndsWith("has not been scanned yet.", StringComparison.Ordinal)));
        Assert.Equal(4, snapshot.Cards.Count);
    }

    [Fact]
    public void AttentionIsGameHighlightsInCoreOrderThenUnsupportedHardwareInReportOrder()
    {
        OverviewInputs inputs = Inputs(
            Done, Done, Done,
            games: [Game(1, "Incompatible"), Game(2, UnknownGame)],
            highlights: [new HighlightViewModel(2, "Second", "Critical", "Unknown or insufficient evidence", UnknownGame), new HighlightViewModel(1, "First", "Important", "Known blocker", "Incompatible")],
            devices: [Device("Device A", "Matched", ("audio", "unsupported"), ("video", "full")), Device("Device B", "Matched", ("rgb", "unsupported"))]);

        OverviewSnapshot snapshot = OverviewComposer.Compose(inputs);

        Assert.Equal(OverviewHeadingState.NeedsAttention, snapshot.HeadingState);
        Assert.Equal("Needs attention", snapshot.HeadingText);
        OverviewSection[] targets = snapshot.AttentionItems.Select(item => item.Target).ToArray();
        Assert.Equal(new[] { OverviewSection.Games, OverviewSection.Games, OverviewSection.Hardware, OverviewSection.Hardware }, targets);
        Assert.Contains("Critical game", snapshot.AttentionItems[0].Text, StringComparison.Ordinal);
        Assert.Contains("Second", snapshot.AttentionItems[0].Text, StringComparison.Ordinal);
        Assert.Contains("First", snapshot.AttentionItems[1].Text, StringComparison.Ordinal);
        Assert.Equal("Unsupported hardware capability — Device A: audio", snapshot.AttentionItems[2].Text);
        Assert.Equal("Unsupported hardware capability — Device B: rgb", snapshot.AttentionItems[3].Text);
        Assert.StartsWith("Attention: ", snapshot.AttentionItems[2].AutomationName, StringComparison.Ordinal);
        Assert.Contains("Opens the Hardware page", snapshot.AttentionItems[2].AutomationName, StringComparison.Ordinal);
        Assert.Equal("4 attention items.", snapshot.AttentionSummaryText);
    }

    [Fact]
    public void ReadinessWarningsAreCoverageOnlyAndNeverNeedsAttention()
    {
        OverviewInputs inputs = Inputs(
            Done, Done, Done,
            games: [Game(1, "Broadly compatible")],
            devices: [Device("Device A", "Matched", ("video", "full"))],
            readinessWarnings: ["storage.layout_incomplete", "bitlocker.status_unavailable", "future.safe_code"]);

        OverviewSnapshot snapshot = OverviewComposer.Compose(inputs);

        Assert.Empty(snapshot.AttentionItems);
        Assert.Equal(OverviewHeadingState.SomeInformationUnknown, snapshot.HeadingState);
        Assert.Equal(3, snapshot.CoverageItems.Count(item => item.Section == OverviewSection.Readiness));
        Assert.Contains(snapshot.CoverageItems, item => item.Text == "Storage: Some storage layout observations could not be read.");
        Assert.Contains(snapshot.CoverageItems, item => item.Text == "Other: Additional readiness warning.");
    }

    [Fact]
    public void UnknownAndUnmatchedHardwareAreCoverageNeverAttentionOrUnsupported()
    {
        OverviewInputs inputs = Inputs(
            Done, Done, Done,
            games: [Game(1, "Broadly compatible")],
            devices: [Device("Known", "Matched", ("video", "unknown"), ("audio", "unknown")), Device("Mystery", "No matching compatibility record.")]);

        OverviewSnapshot snapshot = OverviewComposer.Compose(inputs);

        Assert.Empty(snapshot.AttentionItems);
        Assert.Equal(OverviewHeadingState.SomeInformationUnknown, snapshot.HeadingState);
        Assert.Contains(snapshot.CoverageItems, item => item.Text == "1 device has no matching compatibility record.");
        Assert.Contains(snapshot.CoverageItems, item => item.Text.StartsWith("2 hardware capabilities have unknown compatibility.", StringComparison.Ordinal));
        OverviewSummaryCard hardware = Assert.Single(snapshot.Cards, card => card.Target == OverviewSection.Hardware);
        Assert.DoesNotContain(hardware.Lines, line => line.StartsWith("Unsupported", StringComparison.Ordinal));
        Assert.Contains("Unknown capabilities: 2", hardware.Lines);
        Assert.Contains("Matched: 1; no matching record: 1", hardware.Lines);
    }

    [Fact]
    public void UnknownGamesAreCoverageNeverIncompatible()
    {
        OverviewInputs inputs = Inputs(
            Done, Done, Done,
            games: [Game(1, UnknownGame), Game(2, UnknownGame), Game(3, "Broadly compatible")],
            notices: [new NoticeViewModel("no_compatibility_evidence", "Info", "No compatibility evidence was found.")]);

        OverviewSnapshot snapshot = OverviewComposer.Compose(inputs);

        Assert.Empty(snapshot.AttentionItems);
        Assert.Contains(snapshot.CoverageItems, item => item.Text.StartsWith("2 games have unknown compatibility.", StringComparison.Ordinal));
        Assert.Contains(snapshot.CoverageItems, item => item.Text == "No compatibility evidence was found.");
        OverviewSummaryCard games = Assert.Single(snapshot.Cards, card => card.Target == OverviewSection.Games);
        Assert.Contains("3 games reported", games.Lines);
        Assert.Contains(UnknownGame + ": 2", games.Lines);
        Assert.DoesNotContain(games.Lines, line => line.StartsWith("Incompatible", StringComparison.Ordinal));
    }

    [Fact]
    public void CleanCompletedDataHasNoKnownBlockersWithoutOverclaiming()
    {
        OverviewInputs inputs = Inputs(
            Done, Done, Done,
            games: [Game(1, "Broadly compatible")],
            devices: [Device("Device A", "Matched", ("video", "full"))]);

        OverviewSnapshot snapshot = OverviewComposer.Compose(inputs);

        Assert.Equal(OverviewHeadingState.NoKnownBlockersInAvailableData, snapshot.HeadingState);
        Assert.Equal("No known blockers in the available data", snapshot.HeadingText);
        Assert.Empty(snapshot.CoverageItems);
        Assert.Equal("No coverage limitations were reported in the available data.", snapshot.CoverageSummaryText);
        Assert.Equal("No known attention items in the available data.", snapshot.AttentionSummaryText);
    }

    [Fact]
    public void FailedSectionsAreExplicitCoverageAndNeverFabricateData()
    {
        OverviewInputs inputs = Inputs(
            new OverviewSectionState(false, false, true),
            new OverviewSectionState(true, false, true),
            new OverviewSectionState(false, true, false),
            devices: [Device("Device A", "Matched", ("video", "full"))]);

        OverviewSnapshot snapshot = OverviewComposer.Compose(inputs);

        Assert.Contains(snapshot.CoverageItems, item => item.Text == "The Games scan could not be completed. No Games data is available.");
        Assert.Contains(snapshot.CoverageItems, item => item.Text == "The latest Hardware refresh could not be completed. The previous Hardware scan is shown.");
        Assert.Contains(snapshot.CoverageItems, item => item.Text == "The Windows Readiness scan is in progress. No Windows Readiness data is available yet.");
        Assert.Equal("Scan could not be completed", Assert.Single(Assert.Single(snapshot.Cards, card => card.Target == OverviewSection.Games).Lines));
        Assert.Equal("Scan in progress", Assert.Single(Assert.Single(snapshot.Cards, card => card.Target == OverviewSection.Readiness).Lines));
        Assert.Equal(OverviewHeadingState.SomeInformationUnknown, snapshot.HeadingState);
    }

    [Fact]
    public void SnapshotNeverContainsPercentagesOrOverclaimingText()
    {
        OverviewInputs inputs = Inputs(
            Done, Done, Done,
            games: [Game(1, "Broadly compatible"), Game(2, UnknownGame)],
            highlights: [new HighlightViewModel(2, "Two", "Critical", "Unknown or insufficient evidence", UnknownGame)],
            devices: [Device("Device A", "Matched", ("video", "full"), ("rgb", "unsupported"))],
            readinessWarnings: ["storage.layout_incomplete"]);

        OverviewSnapshot snapshot = OverviewComposer.Compose(inputs);
        IEnumerable<string> texts = new[] { snapshot.HeadingText, snapshot.AttentionSummaryText, snapshot.CoverageSummaryText }
            .Concat(snapshot.AttentionItems.Select(item => item.AutomationName))
            .Concat(snapshot.CoverageItems.Select(item => item.AutomationName))
            .Concat(snapshot.Cards.Select(card => card.AutomationName));

        foreach (string text in texts)
        {
            Assert.DoesNotContain("%", text, StringComparison.Ordinal);
            Assert.DoesNotContain("percent", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("everything will work", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("install ready", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("safe to migrate", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void SectionFailureTextNeverIncludesRawFailureDetails()
    {
        OverviewSnapshot snapshot = OverviewComposer.Compose(Inputs(
            new OverviewSectionState(false, false, true),
            new OverviewSectionState(false, false, true),
            new OverviewSectionState(false, false, true)));

        foreach (OverviewCoverageItem item in snapshot.CoverageItems)
        {
            Assert.DoesNotContain("\\", item.Text, StringComparison.Ordinal);
            Assert.DoesNotContain("exception", item.Text, StringComparison.OrdinalIgnoreCase);
        }
    }

    internal static GameViewModel Game(uint id, string compatibilityText) => new(
        id, $"Game {id}", GameImportance.Unspecified, (int)id, compatibilityText, "No evidence", null,
        $"Importance for Game {id}", $"Details for Game {id}", [], [], []);

    internal static HardwareDeviceViewModel Device(string name, string matchState, params (string Capability, string Status)[] capabilities)
    {
        HardwareCapabilityViewModel[] items = capabilities
            .Select(capability => HardwareCapabilityViewModel.Create(new HardwareCapabilityPresentation(capability.Capability, capability.Status, "No provenance available", null)))
            .ToArray();
        return new HardwareDeviceViewModel(name, "PCI 1234:5678", matchState, items, items);
    }

    internal static WindowsReadinessReportSnapshot Readiness(IReadOnlyList<string> warnings) => WindowsReadinessReportService.Project(
        new ReadinessInventory("synthetic", new FirmwareReadiness("uefi", "enabled"), [], new BitLockerReadiness([]), warnings));

    private static OverviewInputs Inputs(
        OverviewSectionState gamesState,
        OverviewSectionState hardwareState,
        OverviewSectionState readinessState,
        IReadOnlyList<GameViewModel>? games = null,
        IReadOnlyList<HighlightViewModel>? highlights = null,
        IReadOnlyList<NoticeViewModel>? notices = null,
        IReadOnlyList<HardwareDeviceViewModel>? devices = null,
        IReadOnlyList<string>? readinessWarnings = null) => new(
            new OverviewGamesInput(gamesState, games ?? [], highlights ?? [], notices ?? []),
            new OverviewHardwareInput(hardwareState, devices ?? []),
            new OverviewReadinessInput(readinessState, readinessState.HasCompletedReport ? Readiness(readinessWarnings ?? []) : null));
}

public sealed class OverviewPageViewModelTests
{
    [Fact]
    public async Task EnsureScannedRequestsEachMissingScanOnceAndNeverDuplicates()
    {
        Harness harness = new();
        Assert.Equal(OverviewHeadingState.NotYetAvailable, harness.Overview.HeadingState);

        await harness.Overview.EnsureScannedAsync();
        await harness.Overview.EnsureScannedAsync();

        Assert.Equal(1, harness.GamesService.Count);
        Assert.Equal(1, harness.HardwareService.Count);
        Assert.Equal(1, harness.ReadinessService.Count);
        Assert.NotEqual(OverviewHeadingState.NotYetAvailable, harness.Overview.HeadingState);
        Assert.True(harness.Overview.CanScanAll);
    }

    [Fact]
    public async Task ScanAllRefreshesEverySectionThroughExistingViewModels()
    {
        Harness harness = new();
        await harness.Overview.EnsureScannedAsync();

        Assert.True(await harness.Overview.ScanAllAsync());

        Assert.Equal(2, harness.GamesService.Count);
        Assert.Equal(2, harness.HardwareService.Count);
        Assert.Equal(2, harness.ReadinessService.Count);
    }

    [Fact]
    public async Task ReadinessWarningsAloneDoNotCreateAttention()
    {
        Harness harness = new(readinessWarnings: ["storage.layout_incomplete"]);

        await harness.Overview.EnsureScannedAsync();

        Assert.DoesNotContain(harness.Overview.AttentionItems, item => item.Target == OverviewSection.Readiness);
        Assert.Equal(harness.Games.Highlights.Count, harness.Overview.AttentionItems.Count);
        OverviewHeadingState expected = harness.Games.Highlights.Count > 0
            ? OverviewHeadingState.NeedsAttention
            : OverviewHeadingState.SomeInformationUnknown;
        Assert.Equal(expected, harness.Overview.HeadingState);
        Assert.Contains(harness.Overview.CoverageItems, item => item.Section == OverviewSection.Readiness);
    }

    [Fact]
    public async Task UnsupportedHardwareProducesHardwareAttention()
    {
        Harness harness = new(hardwareStatus: "unsupported");

        await harness.Overview.EnsureScannedAsync();

        OverviewAttentionItem item = Assert.Single(harness.Overview.AttentionItems, attention => attention.Target == OverviewSection.Hardware);
        Assert.Equal("Unsupported hardware capability — Synthetic device: capability", item.Text);
        Assert.Equal(OverviewHeadingState.NeedsAttention, harness.Overview.HeadingState);
    }

    [Fact]
    public async Task ImportanceChangeRecomposesAttentionFromCoreHighlights()
    {
        Harness harness = new();
        await harness.Overview.EnsureScannedAsync();
        List<string> changed = [];
        harness.Overview.PropertyChanged += (_, args) => changed.Add(args.PropertyName ?? string.Empty);

        harness.Games.SetImportance(1, GameImportance.Critical);

        Assert.Contains(nameof(OverviewPageViewModel.AttentionItems), changed);
        Assert.Equal(harness.Games.Highlights.Count, harness.Overview.AttentionItems.Count(item => item.Target == OverviewSection.Games));
    }

    [Fact]
    public async Task FailedHardwareScanIsCoverageWithoutRawText()
    {
        Harness harness = new(hardwareThrows: true);

        await harness.Overview.EnsureScannedAsync();

        OverviewCoverageItem item = Assert.Single(harness.Overview.CoverageItems, coverage => coverage.Section == OverviewSection.Hardware);
        Assert.Equal("The Hardware scan could not be completed. No Hardware data is available.", item.Text);
        Assert.DoesNotContain(harness.Overview.CoverageItems, coverage => coverage.Text.Contains("Alice", StringComparison.OrdinalIgnoreCase));
        Assert.Equal("Scan could not be completed", Assert.Single(Assert.Single(harness.Overview.Cards, card => card.Target == OverviewSection.Hardware).Lines));
    }

    [Fact]
    public async Task HeadingChangeIsRaisedAndNavigationRequestsAreForwarded()
    {
        Harness harness = new();
        int headingChanges = 0;
        harness.Overview.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(OverviewPageViewModel.HeadingText)) Interlocked.Increment(ref headingChanges);
        };
        List<OverviewSection> requested = [];
        harness.Overview.NavigationRequested += section => requested.Add(section);

        await harness.Overview.EnsureScannedAsync();
        harness.Overview.RequestNavigation(OverviewSection.Readiness);

        Assert.True(Volatile.Read(ref headingChanges) >= 1);
        Assert.Equal(OverviewSection.Readiness, Assert.Single(requested));
    }

    private sealed class Harness
    {
        public Harness(string hardwareStatus = "full", bool hardwareThrows = false, IReadOnlyList<string>? readinessWarnings = null)
        {
            ReportScanCoordinator coordinator = new();
            GamesService = new CountingGamesService();
            HardwareService = new CountingHardwareService(hardwareStatus);
            ReadinessService = new CountingReadinessService(readinessWarnings ?? []);
            CountingHardwareService hardwareService = HardwareService;
            Games = new GamesPageViewModel(GamesService, coordinator);
            Hardware = new HardwarePageViewModel(() => hardwareThrows
                ? throw new InvalidOperationException(@"C:\Users\Alice\catalog.json token=secret")
                : (IHardwareCompatibilityReportService)hardwareService, coordinator);
            Readiness = new WindowsReadinessPageViewModel(ReadinessService, coordinator);
            Overview = new OverviewPageViewModel(Games, Hardware, Readiness);
        }

        public CountingGamesService GamesService { get; }
        public CountingHardwareService HardwareService { get; }
        public CountingReadinessService ReadinessService { get; }
        public GamesPageViewModel Games { get; }
        public HardwarePageViewModel Hardware { get; }
        public WindowsReadinessPageViewModel Readiness { get; }
        public OverviewPageViewModel Overview { get; }
    }

    private sealed class CountingGamesService : IGameCompatibilityReportService
    {
        private int count;
        public int Count => Volatile.Read(ref count);

        public GameCompatibilityReportSession StartSession()
        {
            Interlocked.Increment(ref count);
            SteamAppInventory[] apps = Enumerable.Range(1, 3)
                .Select(index => new SteamAppInventory((uint)index, $"Synthetic game {index}", null, true))
                .ToArray();
            SteamInventory inventory = new(
                WindowsSteamInventoryProvider.StableSource,
                new(true, null),
                [new(0, true, null, apps)],
                []);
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

    private sealed class CountingHardwareService(string status) : IHardwareCompatibilityReportService
    {
        private int count;
        public int Count => Volatile.Read(ref count);

        public HardwareCompatibilityReportSnapshot Scan()
        {
            Interlocked.Increment(ref count);
            return new HardwareCompatibilityReportSnapshot(
            [
                new HardwareDevicePresentation("Synthetic device", "PCI 1234:5678", "Matched", [new HardwareCapabilityPresentation("capability", status, "No provenance available", null)])
            ]);
        }
    }

    private sealed class CountingReadinessService(IReadOnlyList<string> warnings) : IWindowsReadinessReportService
    {
        private int count;
        public int Count => Volatile.Read(ref count);

        public WindowsReadinessReportSnapshot Scan()
        {
            Interlocked.Increment(ref count);
            return OverviewComposerTests.Readiness(warnings);
        }
    }
}
