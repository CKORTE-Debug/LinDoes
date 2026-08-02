using Xunit;
using System.Reflection;
using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Application.Tests;

public sealed class GameCompatibilityReportSessionTests
{
    [Fact]
    public void Session_ScansOnce_QueriesUniqueNonzeroIdsOnce_AndStartsWithoutActivityOrImportance()
    {
        CountingSteamProvider steam = new(Inventory(new SteamAppInventory(0, "invalid", null, null), new SteamAppInventory(20, "Twenty", null, true), new SteamAppInventory(10, "Ten", null, true), new SteamAppInventory(20, "duplicate", null, false)));
        CountingCompatibilityProvider provider = new(_ => GameCompatibilityProviderResult.Success("fixture", []));

        GameCompatibilityReportSession session = new GameCompatibilityReportService(steam, [provider]).StartSession();

        Assert.Equal(1, steam.Count);
        Assert.Equal([10u, 20u], provider.Requests);
        Assert.All(session.Current.Report.Games, game =>
        {
            Assert.Equal(GameImportance.Unspecified, game.UserImportance);
            Assert.Null(game.ActivityRank);
            Assert.Null(game.ReliablePlaytimeMinutes);
            Assert.Equal(GameCompatibilityStatus.Unknown, game.CompatibilityStatus);
            Assert.Equal(GameCompatibilityProviderOutcome.SuccessNoEvidence, Assert.Single(game.ProviderOutcomes).Outcome);
        });
    }

    [Fact]
    public void ImportanceChanges_RecomposeOrderAndHighlights_WithoutScanningOrProviderCalls()
    {
        CountingSteamProvider steam = new(Inventory(new SteamAppInventory(10, "Compatible", null, true), new SteamAppInventory(20, "Blocked", null, true)));
        CountingCompatibilityProvider provider = new(request => GameCompatibilityProviderResult.Success("fixture", request.SteamAppId == 20 ? [Evidence(20, GameCompatibilityStatus.Incompatible)] : [Evidence(10, GameCompatibilityStatus.BroadlyCompatible)]));
        GameCompatibilityReportSession session = new GameCompatibilityReportService(steam, [provider]).StartSession();

        session.SetImportance(20, GameImportance.Important);
        Assert.Equal(20u, session.Current.Report.Games[0].SteamAppId);
        Assert.Equal(GameCompatibilityHighlightKind.KnownBlocker, Assert.Single(session.Current.Report.Highlights).Kind);
        Assert.Contains(GamePriorityReasons.UserImportant, session.Current.Report.Games[0].PriorityReasons);

        session.SetImportance(20, GameImportance.Critical);
        Assert.Equal(GameImportance.Critical, session.Current.Report.Games[0].UserImportance);
        Assert.Contains(GamePriorityReasons.UserCritical, session.Current.Report.Games[0].PriorityReasons);

        session.SetImportance(20, GameImportance.Unspecified);
        Assert.Equal([10u, 20u], session.Current.Report.Games.Select(static game => game.SteamAppId));
        Assert.Empty(session.Current.Report.Highlights);
        Assert.Equal(1, steam.Count);
        Assert.Equal([10u, 20u], provider.Requests);
    }

    [Fact]
    public void BroadlyCompatibleImportantGame_IsNotTurnedIntoWarningHighlight()
    {
        GameCompatibilityReportSession session = new GameCompatibilityReportService(
            new CountingSteamProvider(Inventory(new SteamAppInventory(10, "Compatible", null, true))),
            [new CountingCompatibilityProvider(_ => GameCompatibilityProviderResult.Success("fixture", [Evidence(10, GameCompatibilityStatus.BroadlyCompatible)]))]).StartSession();

        session.SetImportance(10, GameImportance.Critical);

        Assert.Empty(session.Current.Report.Highlights);
        Assert.Equal(GameCompatibilityStatus.BroadlyCompatible, Assert.Single(session.Current.Report.Games).CompatibilityStatus);
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(999u)]
    public void SetImportance_RejectsAbsentAppId(uint appId)
    {
        GameCompatibilityReportSession session = new GameCompatibilityReportService(new CountingSteamProvider(Inventory(new SteamAppInventory(10, "Ten", null, true))), [new CountingCompatibilityProvider(_ => GameCompatibilityProviderResult.Success("fixture", []))]).StartSession();
        Assert.Throws<ArgumentException>(() => session.SetImportance(appId, GameImportance.Important));
    }


    [Fact]
    public void TransferImportance_RecomposesOnceForSurvivingIds_AndDiscardsRemovedIds()
    {
        CountingSteamProvider firstSteam = new(Inventory(new SteamAppInventory(10, "Survives", null, true), new SteamAppInventory(20, "Removed", null, true)));
        CountingCompatibilityProvider firstProvider = new(_ => GameCompatibilityProviderResult.Success("fixture", []));
        GameCompatibilityReportSession first = new GameCompatibilityReportService(firstSteam, [firstProvider]).StartSession();
        first.SetImportance(10, GameImportance.Critical);
        first.SetImportance(20, GameImportance.Important);

        CountingSteamProvider replacementSteam = new(Inventory(new SteamAppInventory(10, "Survives", null, true), new SteamAppInventory(30, "New", null, true)));
        CountingCompatibilityProvider replacementProvider = new(_ => GameCompatibilityProviderResult.Success("fixture", []));
        GameCompatibilityReportSession replacement = new GameCompatibilityReportService(replacementSteam, [replacementProvider]).StartSession();

        replacement.TransferImportanceFrom(first);

        Assert.Equal(GameImportance.Critical, replacement.Current.Report.Games.Single(game => game.SteamAppId == 10).UserImportance);
        Assert.Equal(GameImportance.Unspecified, replacement.Current.Report.Games.Single(game => game.SteamAppId == 30).UserImportance);
        Assert.DoesNotContain(replacement.Current.Report.Games, game => game.SteamAppId == 20);
        Assert.Equal(1, firstSteam.Count);
        Assert.Equal(1, replacementSteam.Count);
        Assert.Equal([10u, 20u], firstProvider.Requests);
        Assert.Equal([10u, 30u], replacementProvider.Requests);
    }

    [Fact]
    public void ProviderFailures_RetainCoreUnknownAndDistinctKnowledgeSemantics()
    {
        GameCompatibilityProviderOutcome[] outcomes = [GameCompatibilityProviderOutcome.ProviderUnavailable, GameCompatibilityProviderOutcome.MalformedResponse, GameCompatibilityProviderOutcome.RateLimited];
        foreach (GameCompatibilityProviderOutcome outcome in outcomes)
        {
            GameCompatibilityReportSession session = new GameCompatibilityReportService(new CountingSteamProvider(Inventory(new SteamAppInventory(10, "Ten", null, true))), [new CountingCompatibilityProvider(_ => GameCompatibilityProviderResult.Failed("fixture", outcome, "C:\\Users\\Alice token=secret"))]).StartSession();
            Assert.Equal(GameCompatibilityStatus.Unknown, Assert.Single(session.Current.Report.Games).CompatibilityStatus);
            Assert.Equal(GameCompatibilityKnowledgeState.SourcesUnavailable, Assert.Single(session.Current.Presentation.Games).KnowledgeState);
        }
    }

    private static SteamInventory Inventory(params SteamAppInventory[] apps) => new(WindowsSteamInventoryProvider.StableSource, new SteamClientInventory(true, null), [new(0, true, null, apps)], []);
    private static GameCompatibilityEvidence Evidence(uint appId, GameCompatibilityStatus status) => new(status, GameCompatibilityEvidenceScope.General, new GameCompatibilityProvenance("fixture", "synthetic", "unsafe://secret", null, null, "v1", GameCompatibilityConfidence.High, $"steam_app:{appId}"), "secret summary", "secret raw status", "secret raw evidence", false);

    private sealed class CountingSteamProvider(SteamInventory inventory) : ISteamInventoryProvider
    {
        public int Count { get; private set; }
        public SteamInventory Collect() { Count++; return inventory; }
    }

    private sealed class CountingCompatibilityProvider(Func<GameCompatibilityRequest, GameCompatibilityProviderResult> result) : IGameCompatibilityProvider
    {
        public string Name => "fixture";
        public List<uint> Requests { get; } = [];
        public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) { Requests.Add(request.SteamAppId); return result(request); }
    }
}
