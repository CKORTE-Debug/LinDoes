using System.Text.Json;
using LinDoes.MigrationAssistant.Cli;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Cli.Tests;

public sealed class GameReportCliTests
{
    [Fact]
    public void BuildReport_UsesSafeDeterministicContractAndDoesNotInferPriorityOrActivity()
    {
        SteamInventory inventory = Inventory(new SteamAppInventory(20, "Beta", 10, true), new SteamAppInventory(10, "Alpha", 5, null));
        GameReportCliOutput output = GameReportCli.BuildReport(inventory, [new EmptyProvider()]);

        Assert.Equal(1, output.SchemaVersion);
        Assert.Equal("windows-game-compatibility-report", output.Source);
        Assert.Equal(GameCompatibilityReportComposer.SourceIdentifier, output.ReportSourceIdentifier);
        Assert.Equal(GameCompatibilityReportPresentationBuilder.SourceIdentifier, output.PresentationSourceIdentifier);
        Assert.Equal(GameCompatibilityInventoryState.Available, output.InventoryState);
        Assert.Equal(GameCompatibilityCoverage.None, output.Coverage);
        Assert.Equal([10u, 20u], output.Games.Select(static game => game.SteamAppId).ToArray());
        Assert.All(output.Games, game =>
        {
            Assert.Equal(GameImportance.Unspecified, game.UserImportance);
            Assert.Null(game.ActivityRank);
            Assert.Null(game.ReliablePlaytimeMinutes);
            Assert.Empty(game.PriorityReasons);
            Assert.Equal(GameCompatibilityStatus.Unknown, game.CompatibilityStatus);
            Assert.Equal(GameCompatibilityKnowledgeState.NoEvidence, game.KnowledgeState);
            Assert.Equal("lindoes-curated-offline", Assert.Single(game.ProviderOutcomes).Provider);
            Assert.Equal(GameCompatibilityProviderOutcome.SuccessNoEvidence, Assert.Single(game.ProviderOutcomes).Outcome);
            Assert.Empty(game.Evidence);
            Assert.Contains(game.Notices, notice => notice.Code == GameCompatibilityPresentationNoticeCodes.NoCompatibilityEvidence);
        });
        Assert.Contains(output.Notices, notice => notice.Code == GameCompatibilityPresentationNoticeCodes.NoCompatibilityEvidence);
    }

    [Fact]
    public void BuildReport_ProviderFailureRemainsUnknownAndPresentationNoticeIsProjected()
    {
        GameReportCliOutput output = GameReportCli.BuildReport(Inventory(new SteamAppInventory(30, "Gamma", null, false)), [new FailureProvider(GameCompatibilityProviderOutcome.ProviderUnavailable)]);
        GameReportCliGame game = Assert.Single(output.Games);

        Assert.Equal(GameCompatibilityStatus.Unknown, game.CompatibilityStatus);
        Assert.Equal(GameCompatibilityKnowledgeState.SourcesUnavailable, game.KnowledgeState);
        Assert.Equal(GameCompatibilityProviderOutcome.ProviderUnavailable, Assert.Single(game.ProviderOutcomes).Outcome);
        Assert.Contains(game.Notices, notice => notice.Code == GameCompatibilityPresentationNoticeCodes.ProviderUnavailable);
        Assert.Contains(output.Notices, notice => notice.Code == GameCompatibilityPresentationNoticeCodes.SourcesUnavailable);
    }

    [Fact]
    public void Project_RetainsSafeProvenanceAndRedactsRawProviderAndEvidenceFields()
    {
        DateTimeOffset updated = new(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);
        GameCompatibilityEvidence evidence = new(
            GameCompatibilityStatus.CompatibleWithLimitations,
            GameCompatibilityEvidenceScope.AntiCheat,
            new GameCompatibilityProvenance("lindoes-curated-offline", "fixture", "https://example.test/raw", null, updated, "test-data", GameCompatibilityConfidence.High, "steam_app:40"),
            "summary secret",
            "raw status secret",
            "raw evidence secret",
            true);

        GameReportCliOutput output = GameReportCli.BuildReport(Inventory(new SteamAppInventory(40, "Delta", null, true)), [new EvidenceProvider(evidence)]);
        string json = JsonSerializer.Serialize(output, GameReportCli.JsonOptions);
        GameReportCliGame game = Assert.Single(output.Games);
        GameReportCliEvidence projectedEvidence = Assert.Single(game.Evidence);

        Assert.Equal(GameCompatibilityStatus.CompatibleWithLimitations, projectedEvidence.Status);
        Assert.Equal(GameCompatibilityEvidenceScope.AntiCheat, projectedEvidence.Scope);
        Assert.Equal("lindoes-curated-offline", projectedEvidence.Provider);
        Assert.Equal("fixture", projectedEvidence.Source);
        Assert.Equal(updated, projectedEvidence.SourceLastUpdatedAt);
        Assert.Equal("test-data", projectedEvidence.DatasetVersion);
        Assert.Equal(GameCompatibilityConfidence.High, projectedEvidence.Confidence);
        Assert.Equal("steam_app:40", projectedEvidence.MatchedIdentifier);
        Assert.True(projectedEvidence.IsStale);
        Assert.True(game.HasStaleEvidence);
        Assert.Contains(game.CompatibilityWarnings, warning => warning == GameCompatibilityWarnings.StaleCachedData);
        Assert.DoesNotContain("Detail", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("summary secret", json, StringComparison.Ordinal);
        Assert.DoesNotContain("raw status secret", json, StringComparison.Ordinal);
        Assert.DoesNotContain("raw evidence secret", json, StringComparison.Ordinal);
        Assert.DoesNotContain("sourceReference", json, StringComparison.Ordinal);
        Assert.DoesNotContain("sizeOnDisk", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Json_UsesCanonicalSnakeCaseEnumStringsAndStableOutput()
    {
        GameReportCliOutput output = GameReportCli.BuildReport(Inventory(new SteamAppInventory(50, "Echo", null, true)), [new FailureProvider(GameCompatibilityProviderOutcome.MalformedResponse)]);
        string first = JsonSerializer.Serialize(output, GameReportCli.JsonOptions);
        string second = JsonSerializer.Serialize(output, GameReportCli.JsonOptions);

        Assert.Equal(first, second);
        Assert.Contains("\"userImportance\": \"unspecified\"", first, StringComparison.Ordinal);
        Assert.Contains("\"compatibilityStatus\": \"unknown\"", first, StringComparison.Ordinal);
        Assert.Contains("\"knowledgeState\": \"sources_unavailable\"", first, StringComparison.Ordinal);
        Assert.Contains("\"outcome\": \"malformed_response\"", first, StringComparison.Ordinal);
        Assert.DoesNotContain("\"userImportance\": 0", first, StringComparison.Ordinal);
    }

    [Fact]
    public void Project_UsesReportHighlightsWithoutRecalculatingThem()
    {
        GameCompatibilityReport report = new(
            GameCompatibilityReportComposer.SourceIdentifier,
            [Row(60, GameImportance.Unspecified, GameCompatibilityStatus.BroadlyCompatible)],
            [new GameCompatibilityHighlight(60, "Foxtrot", GameImportance.Unspecified, GameCompatibilityHighlightKind.ConflictingEvidence, GameCompatibilityStatus.ConflictingEvidence)],
            []);
        GameCompatibilityReportPresentation presentation = GameCompatibilityReportPresentationBuilder.Build(report);

        GameReportCliOutput output = GameReportCli.Project(report, presentation);
        GameReportCliHighlight highlight = Assert.Single(output.Highlights);

        Assert.Equal(GameCompatibilityHighlightKind.ConflictingEvidence, highlight.Kind);
        Assert.Equal(GameCompatibilityStatus.ConflictingEvidence, highlight.CompatibilityStatus);
    }

    private static SteamInventory Inventory(params SteamAppInventory[] apps) => new(
        WindowsSteamInventoryProvider.StableSource,
        new SteamClientInventory(true, null),
        [new SteamLibraryInventory(0, true, null, apps)],
        []);

    private static GameCompatibilityReportRow Row(uint appId, GameImportance importance, GameCompatibilityStatus status) => new(
        appId,
        "Foxtrot",
        null,
        null,
        importance,
        1,
        null,
        null,
        [],
        status,
        [],
        [GameCompatibilityProviderResult.Success("lindoes-curated-offline", [])],
        []);

    private sealed class EmptyProvider : IGameCompatibilityProvider
    {
        public string Name => "lindoes-curated-offline";
        public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Success(Name, []);
    }

    private sealed class FailureProvider(GameCompatibilityProviderOutcome outcome) : IGameCompatibilityProvider
    {
        public string Name => "lindoes-curated-offline";
        public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Failed(Name, outcome, "secret detail");
    }

    private sealed class EvidenceProvider(GameCompatibilityEvidence evidence) : IGameCompatibilityProvider
    {
        public string Name => "lindoes-curated-offline";
        public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Success(Name, [evidence]);
    }
}
