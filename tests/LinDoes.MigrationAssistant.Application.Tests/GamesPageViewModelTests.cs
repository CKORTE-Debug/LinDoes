using Xunit;
using System.Reflection;
using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Application.Tests;

public sealed class GamesPageViewModelTests
{
    [Fact]
    public async Task InitialScan_IsBusyWithoutFakeEmptyResult_AndRejectsDuplicateScan()
    {
        BlockingService service = new(CreateSession(Inventory(new SteamAppInventory(10, "Ten", null, true)), new EmptyProvider()));
        GamesPageViewModel viewModel = new(service);

        Task<bool> first = viewModel.ScanAsync();
        Assert.True(viewModel.IsScanning);
        Assert.False(viewModel.CanScan);
        Assert.False(viewModel.HasCompletedReport);
        Assert.Empty(viewModel.Games);
        Assert.False(await viewModel.ScanAsync());
        service.WaitUntilEntered();
        Assert.Equal(1, service.Count);

        service.Release();
        Assert.True(await first);
        Assert.False(viewModel.IsScanning);
        Assert.True(viewModel.HasCompletedReport);
        Assert.Single(viewModel.Games);
    }

    [Fact]
    public async Task Refresh_KeepsPreviousReportUntilAtomicReplacement()
    {
        GameCompatibilityReportSession firstSession = CreateSession(Inventory(new SteamAppInventory(10, "First", null, true)), new EmptyProvider());
        BlockingService second = new(CreateSession(Inventory(new SteamAppInventory(20, "Second", null, true)), new EmptyProvider()));
        SequencedService service = new(firstSession, second);
        GamesPageViewModel viewModel = new(service);
        Assert.True(await viewModel.ScanAsync());
        Assert.Equal("First", Assert.Single(viewModel.Games).Name);

        Task<bool> refresh = viewModel.ScanAsync();
        Assert.True(viewModel.ShowingPreviousReport);
        Assert.Equal("First", Assert.Single(viewModel.Games).Name);
        second.Release();
        Assert.True(await refresh);
        Assert.Equal("Second", Assert.Single(viewModel.Games).Name);
    }

    [Fact]
    public async Task FailedRefresh_RetainsPreviousReportAndOnlySafeFailureMessage()
    {
        GamesPageViewModel viewModel = new(new FirstThenFailService(CreateSession(Inventory(new SteamAppInventory(10, "First", null, true)), new EmptyProvider()), new InvalidOperationException("C:\\Users\\Alice token=secret raw exception")));
        Assert.True(await viewModel.ScanAsync());

        Assert.False(await viewModel.ScanAsync());

        Assert.Equal("First", Assert.Single(viewModel.Games).Name);
        Assert.Equal(GamesPageViewModel.SafeScanFailureMessage, viewModel.ScanFailureMessage);
        Assert.DoesNotContain("Alice", viewModel.ScanFailureMessage);
        Assert.DoesNotContain("token", viewModel.ScanFailureMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ImportanceDelegatesToSessionAndUsesReturnedCoreOrderAndHighlights()
    {
        GameCompatibilityEvidence blocker = new(GameCompatibilityStatus.Incompatible, GameCompatibilityEvidenceScope.General, new GameCompatibilityProvenance("fixture", "dataset", null, null, null, "v1", GameCompatibilityConfidence.High, "steam_app:20"), null, null, null, false);
        GamesPageViewModel viewModel = new(new FixedService(CreateSession(Inventory(new SteamAppInventory(10, "Ten", null, true), new SteamAppInventory(20, "Twenty", null, true)), new SelectiveProvider(blocker))));
        await viewModel.ScanAsync();

        viewModel.SetImportance(20, GameImportance.Critical);

        Assert.Equal(20u, viewModel.Games[0].SteamAppId);
        Assert.Equal("Known blocker", Assert.Single(viewModel.Highlights).Kind);
        Assert.Equal(GameImportance.Critical, viewModel.Games[0].Importance);
    }

    [Theory]
    [InlineData("steam.client_not_found", GameCompatibilityInventoryState.SteamNotDetected)]
    [InlineData("steam.no_apps_reported", GameCompatibilityInventoryState.NoGamesReported)]
    [InlineData("steam.library_scan_incomplete", GameCompatibilityInventoryState.Incomplete)]
    public async Task InventoryStatesRemainDistinct(string warning, GameCompatibilityInventoryState expected)
    {
        SteamInventory inventory = new(WindowsSteamInventoryProvider.StableSource, new SteamClientInventory(warning != "steam.client_not_found", null), [], [warning]);
        GamesPageViewModel viewModel = new(new FixedService(CreateSession(inventory, new EmptyProvider())));
        await viewModel.ScanAsync();
        Assert.Equal(expected, viewModel.InventoryState);
        Assert.Contains(viewModel.Notices, notice => notice.Code != null);
    }

    [Fact]
    public void UnknownFutureNotice_RemainsVisibleWithSafeCode()
    {
        NoticeViewModel notice = NoticeViewModel.Create(new("future-provider-state", GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Provider, null, [], []));
        Assert.Equal("future-provider-state", notice.Code);
        Assert.Contains("Additional data warning", notice.Message);
    }

    [Fact]
    public async Task UiProjection_SeparatesCompatibilityAndHealth_AndExcludesUnsafeData()
    {
        GameCompatibilityProviderResult failure = GameCompatibilityProviderResult.Failed("C:\\Users\\Alice token=secret", GameCompatibilityProviderOutcome.ProviderUnavailable, "C:\\Users\\Alice username=Alice token=secret");
        GamesPageViewModel viewModel = new(new FixedService(CreateSession(Inventory(new SteamAppInventory(10, "Ten", null, true)), new ResultProvider(failure))));
        await viewModel.ScanAsync();
        GameViewModel game = Assert.Single(viewModel.Games);
        string uiText = string.Join("|", game.ToString(), game.ProviderOutcomes.Select(static value => value.ToString()), game.Evidence.Select(static value => value.ToString()), game.Notices.Select(static value => value.ToString()), viewModel.ScanFailureMessage);

        Assert.Contains("Unknown — not an incompatibility claim", game.CompatibilityText);
        Assert.Equal("Sources unavailable", game.SourceHealthText);
        Assert.DoesNotContain("C:\\Users", uiText);
        Assert.DoesNotContain("Alice", uiText);
        Assert.DoesNotContain("token=secret", uiText);
        Assert.Equal(GamesPageViewModel.SessionOnlyExplanation, viewModel.ImportanceExplanation);
    }

    [Fact]
    public void UiContract_HasNoPathOrRawProviderMembers()
    {
        Type[] types = [typeof(GameViewModel), typeof(EvidenceViewModel), typeof(ProviderOutcomeViewModel), typeof(NoticeViewModel), typeof(HighlightViewModel)];
        string[] forbidden = ["path", "username", "account", "token", "detail", "rawstatus", "rawevidence", "sourcereference", "libraryindex", "driveletter"];
        foreach (PropertyInfo property in types.SelectMany(static type => type.GetProperties(BindingFlags.Instance | BindingFlags.Public)))
        foreach (string needle in forbidden)
            Assert.DoesNotContain(needle, property.Name, StringComparison.OrdinalIgnoreCase);
    }

    private static GameCompatibilityReportSession CreateSession(SteamInventory inventory, IGameCompatibilityProvider provider) => new GameCompatibilityReportService(new FixedSteamProvider(inventory), [provider]).StartSession();
    private static SteamInventory Inventory(params SteamAppInventory[] apps) => new(WindowsSteamInventoryProvider.StableSource, new SteamClientInventory(true, null), [new(0, true, null, apps)], []);

    private sealed class FixedSteamProvider(SteamInventory inventory) : ISteamInventoryProvider { public SteamInventory Collect() => inventory; }
    private sealed class EmptyProvider : IGameCompatibilityProvider { public string Name => "fixture"; public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Success(Name, []); }
    private sealed class ResultProvider(GameCompatibilityProviderResult result) : IGameCompatibilityProvider { public string Name => result.Provider; public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => result; }
    private sealed class SelectiveProvider(GameCompatibilityEvidence blocker) : IGameCompatibilityProvider { public string Name => "fixture"; public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Success(Name, request.SteamAppId == 20 ? [blocker] : []); }
    private sealed class FixedService(GameCompatibilityReportSession session) : IGameCompatibilityReportService { public GameCompatibilityReportSession StartSession() => session; }
    private sealed class BlockingService(GameCompatibilityReportSession session, bool blockFirstCall = true) : IGameCompatibilityReportService
    {
        private readonly ManualResetEventSlim gate = new(!blockFirstCall);
        private readonly ManualResetEventSlim entered = new(false);
        public int Count { get; private set; }
        public GameCompatibilityReportSession StartSession() { Count++; entered.Set(); gate.Wait(); return session; }
        public void WaitUntilEntered() => Assert.True(entered.Wait(TimeSpan.FromSeconds(5)), "Report service did not start within five seconds.");
        public void Release() => gate.Set();
    }
    private sealed class SequencedService(GameCompatibilityReportSession first, BlockingService second) : IGameCompatibilityReportService
    {
        private int count;
        public GameCompatibilityReportSession StartSession() => Interlocked.Increment(ref count) == 1 ? first : second.StartSession();
    }
    private sealed class FirstThenFailService(GameCompatibilityReportSession first, Exception failure) : IGameCompatibilityReportService
    {
        private int count;
        public GameCompatibilityReportSession StartSession() { if (Interlocked.Increment(ref count) == 1) return first; throw failure; }
    }
}
