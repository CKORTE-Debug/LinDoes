using Xunit;
using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Application.Tests;

// A01 (QA-05): every observer callback must see one coherent Games report.
public sealed class GamesPageCoherenceTests
{
    [Fact]
    public async Task Replacement_EveryNotificationObservesOneCoherentReport()
    {
        GameCompatibilityReportSession first = CreateSession(Inventory(new SteamAppInventory(10, "App 10", null, true)),
            new ListProvider("fixture", [Evidence(10, GameCompatibilityStatus.Incompatible)]));
        GameCompatibilityReportSession second = CreateSession(Inventory(new SteamAppInventory(20, "App 20", null, true)), new ListProvider("fixture", []));
        ScriptedService service = new(() => first, () => second);
        GamesPageViewModel viewModel = new(service);
        Assert.True(await viewModel.ScanAsync());
        viewModel.SetImportance(10, GameImportance.Critical);
        Assert.Contains(viewModel.Highlights, highlight => highlight.SteamAppId == 10);

        List<string> incoherent = [];
        int replacementNotifications = 0;
        viewModel.PropertyChanged += (_, args) =>
        {
            bool showsNew = viewModel.Games.Any(game => game.SteamAppId == 20);
            if (showsNew)
            {
                replacementNotifications++;
                if (viewModel.IsScanning
                    || viewModel.Games.Any(game => game.SteamAppId == 10)
                    || viewModel.Highlights.Any(highlight => highlight.SteamAppId == 10)
                    || viewModel.ScanFailureMessage is not null
                    || !viewModel.ScanStatusText.StartsWith("Scan completed", StringComparison.Ordinal))
                {
                    incoherent.Add(args.PropertyName ?? "(all)");
                }
            }
            else if (!viewModel.IsScanning)
            {
                incoherent.Add(args.PropertyName ?? "(all)");
            }
        };

        Assert.True(await viewModel.ScanAsync());

        Assert.True(replacementNotifications > 0);
        Assert.Empty(incoherent);
        Assert.Equal(2, service.Count);
    }

    [Fact]
    public async Task FailedRefresh_KeepsDataAndOriginalTimestamp_AndPublishesNoReplacement()
    {
        ScriptedService service = new(
            () => CreateSession(Inventory(new SteamAppInventory(10, "First", null, true)), new ListProvider("fixture", [])),
            () => throw new InvalidOperationException("C:\\Users\\Alice raw"));
        GamesPageViewModel viewModel = new(service);
        Assert.True(await viewModel.ScanAsync());
        DateTimeOffset? completed = viewModel.CompletedAt;
        List<string?> names = [];
        viewModel.PropertyChanged += (_, args) => names.Add(args.PropertyName);

        Assert.False(await viewModel.ScanAsync());

        Assert.Equal(completed, viewModel.CompletedAt);
        Assert.True(viewModel.HasCompletedReport);
        Assert.False(viewModel.IsScanning);
        Assert.True(viewModel.CanScan);
        Assert.Equal("First", Assert.Single(viewModel.Games).Name);
        Assert.Equal(GamesPageViewModel.SafeScanFailureMessage, viewModel.ScanStatusText);
        Assert.DoesNotContain(nameof(GamesPageViewModel.Games), names);
        Assert.DoesNotContain(nameof(GamesPageViewModel.Highlights), names);
        Assert.DoesNotContain(nameof(GamesPageViewModel.CompletedAt), names);
        Assert.Contains(nameof(GamesPageViewModel.ScanFailureMessage), names);
        Assert.Contains(nameof(GamesPageViewModel.ScanStatusText), names);
    }

    [Fact]
    public async Task RetryAfterFailure_PublishesReplacementAndClearsFailure()
    {
        ScriptedService service = new(
            () => CreateSession(Inventory(new SteamAppInventory(10, "First", null, true)), new ListProvider("fixture", [])),
            () => throw new InvalidOperationException("boom"),
            () => CreateSession(Inventory(new SteamAppInventory(20, "Third", null, true)), new ListProvider("fixture", [])));
        GamesPageViewModel viewModel = new(service);
        Assert.True(await viewModel.ScanAsync());
        Assert.False(await viewModel.ScanAsync());

        Assert.True(await viewModel.ScanAsync());

        Assert.Null(viewModel.ScanFailureMessage);
        Assert.Equal("Third", Assert.Single(viewModel.Games).Name);
        Assert.StartsWith("Scan completed", viewModel.ScanStatusText, StringComparison.Ordinal);
        Assert.Equal(3, service.Count);
    }

    [Fact]
    public async Task ImportanceChange_IsCoherentInEveryNotification_AndDoesNotRescanOrRetime()
    {
        ScriptedService service = new(() => CreateSession(
            Inventory(new SteamAppInventory(10, "Ten", null, true), new SteamAppInventory(20, "Twenty", null, true)),
            new ListProvider("fixture", [])));
        GamesPageViewModel viewModel = new(service);
        Assert.True(await viewModel.ScanAsync());
        DateTimeOffset? completed = viewModel.CompletedAt;
        List<string> incoherent = [];
        int notifications = 0;
        viewModel.PropertyChanged += (_, args) =>
        {
            notifications++;
            bool gameUpdated = viewModel.Games.Single(game => game.SteamAppId == 20).Importance == GameImportance.Critical;
            bool announced = viewModel.ImportanceAnnouncement.Contains("Twenty, Steam App ID 20: importance Critical", StringComparison.Ordinal);
            if (!(gameUpdated && announced)) incoherent.Add(args.PropertyName ?? "(all)");
        };

        viewModel.SetImportance(20, GameImportance.Critical);

        Assert.True(notifications > 0);
        Assert.Empty(incoherent);
        Assert.Equal(completed, viewModel.CompletedAt);
        Assert.Equal(1, service.Count);
    }

    [Fact]
    public async Task ScanStart_KeepsPreviousReportVisibleWhileBusy()
    {
        ScriptedService service = new(
            () => CreateSession(Inventory(new SteamAppInventory(10, "First", null, true)), new ListProvider("fixture", [])),
            () => CreateSession(Inventory(new SteamAppInventory(20, "Second", null, true)), new ListProvider("fixture", [])));
        GamesPageViewModel viewModel = new(service);
        Assert.True(await viewModel.ScanAsync());
        List<string> violations = [];
        viewModel.PropertyChanged += (_, args) =>
        {
            if (viewModel.IsScanning && !viewModel.Games.Any(game => game.SteamAppId == 10)) violations.Add(args.PropertyName ?? "(all)");
        };

        Assert.True(await viewModel.ScanAsync());

        Assert.Empty(violations);
    }

    private static GameCompatibilityReportSession CreateSession(SteamInventory inventory, params IGameCompatibilityProvider[] providers) =>
        new GameCompatibilityReportService(new FixedSteamProvider(inventory), providers).StartSession();

    private static SteamInventory Inventory(params SteamAppInventory[] apps) =>
        new(WindowsSteamInventoryProvider.StableSource, new SteamClientInventory(true, null), [new(0, true, null, apps)], []);

    private static GameCompatibilityEvidence Evidence(uint appId, GameCompatibilityStatus status) => new(
        status, GameCompatibilityEvidenceScope.General,
        new GameCompatibilityProvenance("fixture", "dataset", null, null, null, "v1", GameCompatibilityConfidence.High, $"steam_app:{appId}"),
        null, null, null, false);

    private sealed class ScriptedService(params Func<GameCompatibilityReportSession>[] steps) : IGameCompatibilityReportService
    {
        private int index;
        public int Count => Volatile.Read(ref index);
        public GameCompatibilityReportSession StartSession()
        {
            int step = Interlocked.Increment(ref index) - 1;
            if (step >= steps.Length) throw new InvalidOperationException("No scripted report session remains.");
            return steps[step]();
        }
    }

    private sealed class ListProvider(string name, IReadOnlyList<GameCompatibilityEvidence> evidence) : IGameCompatibilityProvider
    {
        public string Name => name;
        public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Success(Name, evidence);
    }

    private sealed class FixedSteamProvider(SteamInventory inventory) : ISteamInventoryProvider
    {
        public SteamInventory Collect() => inventory;
    }
}
