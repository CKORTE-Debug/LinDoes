using System.Reflection;
using System.Text.Json;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class GameCompatibilityReportPresentationBuilderTests
{
    [Fact]
    public void Build_UsesStableSourceIdentifierAndAvailableInventoryForCleanNonEmptyReport()
    {
        GameCompatibilityReportPresentation presentation = Build(Report([Row(10)]));

        Assert.Equal(GameCompatibilityReportPresentationBuilder.SourceIdentifier, presentation.SourceIdentifier);
        Assert.Equal("lindoes-game-compatibility-presentation", presentation.SourceIdentifier);
        Assert.Equal(GameCompatibilityInventoryState.Available, presentation.InventoryState);
    }

    [Theory]
    [InlineData("steam.client_not_found", GameCompatibilityInventoryState.SteamNotDetected, "steam-not-detected")]
    [InlineData("steam.no_apps_reported", GameCompatibilityInventoryState.NoGamesReported, "no-games-reported")]
    [InlineData("steam.library_metadata_incomplete", GameCompatibilityInventoryState.Incomplete, "inventory-incomplete")]
    [InlineData("steam.library_scan_incomplete", GameCompatibilityInventoryState.Incomplete, "inventory-incomplete")]
    [InlineData("steam.manifest_scan_incomplete", GameCompatibilityInventoryState.Incomplete, "inventory-incomplete")]
    public void Build_MapsInventoryStatesAndPreservesNoSteamAndNoGamesAsValidResults(string warning, GameCompatibilityInventoryState state, string noticeCode)
    {
        GameCompatibilityReportPresentation presentation = Build(Report([], [warning]));

        Assert.Equal(state, presentation.InventoryState);
        Assert.Equal(GameCompatibilityCoverage.NotApplicable, presentation.Coverage);
        Assert.Empty(presentation.Games);
        Assert.Contains(presentation.Notices, notice => notice.Code == noticeCode && notice.SourceWarningCodes.Contains(warning));
    }

    [Fact]
    public void Build_IncompleteDiscoveryPrecedesNoGamesReported()
    {
        GameCompatibilityReportPresentation presentation = Build(Report([], ["steam.no_apps_reported", "steam.manifest_scan_incomplete"]));

        Assert.Equal(GameCompatibilityInventoryState.Incomplete, presentation.InventoryState);
        Assert.Contains(presentation.Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.InventoryIncomplete);
        Assert.DoesNotContain(presentation.Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.NoGamesReported);
    }

    [Fact]
    public void Build_MapsCoverageStatesIndependentlyFromProviderHealth()
    {
        Assert.Equal(GameCompatibilityCoverage.NotApplicable, Build(Report([])).Coverage);
        Assert.Equal(GameCompatibilityCoverage.None, Build(Report([Row(10, status: GameCompatibilityStatus.Unknown), Row(20, status: GameCompatibilityStatus.Unknown, providers: [Failed("a", GameCompatibilityProviderOutcome.ProviderUnavailable)])])).Coverage);
        Assert.Equal(GameCompatibilityCoverage.Partial, Build(Report([Row(10), Row(20, status: GameCompatibilityStatus.Unknown)])).Coverage);
        Assert.Equal(GameCompatibilityCoverage.Complete, Build(Report([Row(10), Row(20, status: GameCompatibilityStatus.ConflictingEvidence)])).Coverage);
    }

    [Theory]
    [MemberData(nameof(KnowledgeStateCases))]
    public void Build_MapsPerGameKnowledgeStates(GameCompatibilityReportRow row, GameCompatibilityKnowledgeState expected, string? noticeCode)
    {
        GameCompatibilityPresentationGame game = Assert.Single(Build(Report([row])).Games);

        Assert.Equal(expected, game.KnowledgeState);
        if (noticeCode is not null)
        {
            Assert.Contains(game.Notices, notice => notice.Code == noticeCode);
        }
    }

    public static TheoryData<GameCompatibilityReportRow, GameCompatibilityKnowledgeState, string?> KnowledgeStateCases => new()
    {
        { Row(10, status: GameCompatibilityStatus.Incompatible, providers: [Failed("a", GameCompatibilityProviderOutcome.ProviderUnavailable)]), GameCompatibilityKnowledgeState.Known, GameCompatibilityPresentationNoticeCodes.SourcesDegraded },
        { Row(20, status: GameCompatibilityStatus.Unknown, evidence: [Evidence(20, GameCompatibilityStatus.Unknown)]), GameCompatibilityKnowledgeState.InconclusiveEvidence, null },
        { Row(30, status: GameCompatibilityStatus.Unknown), GameCompatibilityKnowledgeState.NotEvaluated, GameCompatibilityPresentationNoticeCodes.CompatibilityNotEvaluated },
        { Row(40, status: GameCompatibilityStatus.Unknown, providers: [NoEvidence("a"), NoEvidence("b")]), GameCompatibilityKnowledgeState.NoEvidence, GameCompatibilityPresentationNoticeCodes.NoCompatibilityEvidence },
        { Row(50, status: GameCompatibilityStatus.Unknown, providers: [Failed("a", GameCompatibilityProviderOutcome.ProviderUnavailable), Failed("b", GameCompatibilityProviderOutcome.MalformedResponse), Failed("c", GameCompatibilityProviderOutcome.RateLimited)]), GameCompatibilityKnowledgeState.SourcesUnavailable, GameCompatibilityPresentationNoticeCodes.SourcesUnavailable },
        { Row(60, status: GameCompatibilityStatus.Unknown, providers: [NoEvidence("a"), Failed("b", GameCompatibilityProviderOutcome.ProviderUnavailable)]), GameCompatibilityKnowledgeState.SourcesDegraded, GameCompatibilityPresentationNoticeCodes.SourcesDegraded },
    };

    [Fact]
    public void Build_EmitsSeparateTechnicalProviderNoticesWithoutFalseOfflineClaimsOrDetails()
    {
        GameCompatibilityReportPresentation presentation = Build(Report([Row(10, status: GameCompatibilityStatus.Unknown, providers: [
            Failed("unavailable-provider", GameCompatibilityProviderOutcome.ProviderUnavailable, "offline C:/Users/Alice/token secret"),
            Failed("malformed-provider", GameCompatibilityProviderOutcome.MalformedResponse, "raw exception"),
            Failed("limited-provider", GameCompatibilityProviderOutcome.RateLimited, "429"),
        ])]));

        string json = JsonSerializer.Serialize(presentation);
        Assert.Contains("provider-unavailable", json);
        Assert.Contains("malformed-response", json);
        Assert.Contains("rate-limited", json);
        Assert.DoesNotContain("offline", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("internet", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("C:/Users/Alice", json);
        Assert.DoesNotContain("token", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("raw exception", json);
    }

    [Fact]
    public void Build_StaleKnownEvidenceExposesFreshnessSeparatelyAndKeepsStatusAndKnowledge()
    {
        GameCompatibilityReportPresentation presentation = Build(Report([Row(10, status: GameCompatibilityStatus.BroadlyCompatible, evidence: [Evidence(10, GameCompatibilityStatus.BroadlyCompatible, isStale: true)])]));
        GameCompatibilityPresentationGame game = Assert.Single(presentation.Games);

        Assert.Equal(GameCompatibilityStatus.BroadlyCompatible, game.CompatibilityStatus);
        Assert.Equal(GameCompatibilityKnowledgeState.Known, game.KnowledgeState);
        Assert.True(game.HasStaleEvidence);
        Assert.Contains(presentation.Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.StaleEvidence);
        Assert.Contains(game.Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.StaleEvidence);
    }

    [Fact]
    public void Build_StaleInconclusiveEvidenceExposesFreshnessSeparatelyAndKeepsKnowledge()
    {
        GameCompatibilityReportPresentation presentation = Build(Report([Row(20, status: GameCompatibilityStatus.Unknown, evidence: [Evidence(20, GameCompatibilityStatus.Unknown, isStale: true)])]));
        GameCompatibilityPresentationGame game = Assert.Single(presentation.Games);

        Assert.Equal(GameCompatibilityKnowledgeState.InconclusiveEvidence, game.KnowledgeState);
        Assert.True(game.HasStaleEvidence);
        Assert.Contains(presentation.Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.StaleEvidence);
        Assert.Contains(game.Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.StaleEvidence);
    }

    [Fact]
    public void Build_CurrentEvidenceDoesNotEmitStaleNotices()
    {
        GameCompatibilityReportPresentation presentation = Build(Report([Row(30, evidence: [Evidence(30, GameCompatibilityStatus.BroadlyCompatible)])]));
        GameCompatibilityPresentationGame game = Assert.Single(presentation.Games);

        Assert.False(game.HasStaleEvidence);
        Assert.DoesNotContain(presentation.Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.StaleEvidence);
        Assert.DoesNotContain(game.Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.StaleEvidence);
    }

    [Theory]
    [InlineData(GameCompatibilityProviderOutcome.ProviderUnavailable)]
    [InlineData(GameCompatibilityProviderOutcome.MalformedResponse)]
    [InlineData(GameCompatibilityProviderOutcome.RateLimited)]
    public void Build_UnknownWithUsableEvidenceAndTechnicalFailureRemainsInconclusiveButMarksSourcesDegraded(GameCompatibilityProviderOutcome failureOutcome)
    {
        GameCompatibilityEvidence evidence = Evidence(10, GameCompatibilityStatus.Unknown);
        GameCompatibilityReportPresentation presentation = Build(Report([Row(10, status: GameCompatibilityStatus.Unknown, evidence: [evidence], providers: [Success("usable", [evidence]), Failed("failed", failureOutcome)])]));
        GameCompatibilityPresentationGame game = Assert.Single(presentation.Games);

        Assert.Equal(GameCompatibilityKnowledgeState.InconclusiveEvidence, game.KnowledgeState);
        Assert.Contains(game.Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.SourcesDegraded);
        Assert.DoesNotContain(game.Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.SourcesUnavailable);
        Assert.Equal(1, presentation.Summary.GamesWithDegradedSources);
        Assert.Equal(0, presentation.Summary.GamesWithUnavailableSources);
        Assert.Contains(presentation.Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.SourcesDegraded && notice.Scope == GameCompatibilityNoticeScope.Report);
    }

    [Fact]
    public void Build_AggregatesTopLevelUnavailableDegradedNotEvaluatedNoEvidenceAndStaleStates()
    {
        Assert.Contains(Build(Report([Row(10, status: GameCompatibilityStatus.Unknown, providers: [Failed("a", GameCompatibilityProviderOutcome.ProviderUnavailable)]), Row(20, status: GameCompatibilityStatus.Unknown, providers: [Failed("b", GameCompatibilityProviderOutcome.RateLimited)])])).Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.SourcesUnavailable && notice.Scope == GameCompatibilityNoticeScope.Report);
        Assert.Contains(Build(Report([Row(10), Row(20, status: GameCompatibilityStatus.Unknown, providers: [Failed("b", GameCompatibilityProviderOutcome.RateLimited)])])).Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.SourcesDegraded && notice.Scope == GameCompatibilityNoticeScope.Report);
        Assert.Contains(Build(Report([Row(10, status: GameCompatibilityStatus.Unknown), Row(20, status: GameCompatibilityStatus.Unknown)])).Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.CompatibilityNotEvaluated && notice.Scope == GameCompatibilityNoticeScope.Report);
        Assert.Contains(Build(Report([Row(10, status: GameCompatibilityStatus.Unknown, providers: [NoEvidence("a")]), Row(20, status: GameCompatibilityStatus.Unknown, providers: [NoEvidence("b")])])).Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.NoCompatibilityEvidence && notice.Scope == GameCompatibilityNoticeScope.Report);
        Assert.DoesNotContain(Build(Report([])).Notices, static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.SourcesUnavailable || notice.Code == GameCompatibilityPresentationNoticeCodes.SourcesDegraded);
    }

    [Fact]
    public void Build_ProducesDeterministicCountsAndNoSafetyPercentage()
    {
        GameCompatibilityReportPresentation presentation = Build(Report([
            Row(10, importance: GameImportance.Critical, status: GameCompatibilityStatus.Incompatible, evidence: [Evidence(10, GameCompatibilityStatus.Incompatible, isStale: true)]),
            Row(20, status: GameCompatibilityStatus.Unknown, providers: [Failed("a", GameCompatibilityProviderOutcome.ProviderUnavailable)]),
            Row(30, importance: GameImportance.Important, status: GameCompatibilityStatus.Unknown, providers: [NoEvidence("b"), Failed("c", GameCompatibilityProviderOutcome.MalformedResponse)]),
            Row(40),
        ]));

        Assert.Equal(4, presentation.Summary.TotalGames);
        Assert.Equal(2, presentation.Summary.KnownCompatibilityGames);
        Assert.Equal(2, presentation.Summary.UnknownCompatibilityGames);
        Assert.Equal(0, presentation.Summary.ImportantAttentionItems);
        Assert.Equal(1, presentation.Summary.GamesWithStaleEvidence);
        Assert.Equal(1, presentation.Summary.GamesWithUnavailableSources);
        Assert.Equal(1, presentation.Summary.GamesWithDegradedSources);
        Assert.DoesNotContain("Percentage", string.Join('|', typeof(GameCompatibilityPresentationSummary).GetProperties().Select(static property => property.Name)), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_DerivesImportantAttentionItemsFromValidatedHighlights()
    {
        GameCompatibilityHighlight[] highlights =
        [
            new(10, "Game 10", GameImportance.Critical, GameCompatibilityHighlightKind.KnownBlocker, GameCompatibilityStatus.Incompatible),
            new(20, "Game 20", GameImportance.Important, GameCompatibilityHighlightKind.MultiplayerOrAntiCheatBlocker, GameCompatibilityStatus.CompatibleWithLimitations),
        ];

        GameCompatibilityReportPresentation presentation = Build(Report([
            Row(10, importance: GameImportance.Critical, status: GameCompatibilityStatus.Incompatible),
            Row(20, importance: GameImportance.Important, status: GameCompatibilityStatus.CompatibleWithLimitations, evidence: [Evidence(20, GameCompatibilityStatus.MultiplayerBlocked)]),
            Row(30, importance: GameImportance.Important, status: GameCompatibilityStatus.Unknown),
        ], highlights: highlights));

        Assert.Equal(2, presentation.Summary.ImportantAttentionItems);
    }

    [Fact]
    public void Build_ImportantBlockerHighlightDoesNotCreateTechnicalNotices()
    {
        GameCompatibilityReportPresentation presentation = Build(Report(
            [Row(10, importance: GameImportance.Critical, status: GameCompatibilityStatus.Incompatible)],
            highlights: [new GameCompatibilityHighlight(10, "Game 10", GameImportance.Critical, GameCompatibilityHighlightKind.KnownBlocker, GameCompatibilityStatus.Incompatible)]));

        Assert.Equal(1, presentation.Summary.ImportantAttentionItems);
        Assert.DoesNotContain(JsonSerializer.Serialize(presentation), "provider-unavailable");
        Assert.DoesNotContain(JsonSerializer.Serialize(presentation), "malformed-response");
        Assert.DoesNotContain(JsonSerializer.Serialize(presentation), "rate-limited");
    }

    [Fact]
    public void Build_PreservesUnknownFutureWarningsGenericallyAndDoesNotCreateDomainErrorNotices()
    {
        GameCompatibilityReportPresentation presentation = Build(Report([
            Row(10, status: GameCompatibilityStatus.Incompatible, warnings: ["future.z"]),
            Row(20, status: GameCompatibilityStatus.MultiplayerBlocked),
            Row(30, status: GameCompatibilityStatus.CompatibleWithLimitations),
            Row(40, status: GameCompatibilityStatus.ConflictingEvidence),
            Row(50, status: GameCompatibilityStatus.Unknown, evidence: [Evidence(50, GameCompatibilityStatus.Unknown)]),
        ], ["steam.future"]));

        Assert.Contains(presentation.Notices, notice => notice.Code == GameCompatibilityPresentationNoticeCodes.UnknownSourceWarning && notice.SourceWarningCodes.Contains("steam.future"));
        Assert.Contains(presentation.Games.Single(static game => game.SteamAppId == 10).Notices, notice => notice.Code == GameCompatibilityPresentationNoticeCodes.UnknownSourceWarning && notice.SourceWarningCodes.Contains("future.z"));
        Assert.DoesNotContain(JsonSerializer.Serialize(presentation), "provider-unavailable");
        Assert.DoesNotContain(JsonSerializer.Serialize(presentation), "malformed-response");
        Assert.DoesNotContain(JsonSerializer.Serialize(presentation), "rate-limited");
    }

    [Fact]
    public void Build_PresentationModelsExposePrivacySafeShapeAndActivityRemainsRedacted()
    {
        Type[] presentationTypes = [typeof(GameCompatibilityReportPresentation), typeof(GameCompatibilityPresentationGame), typeof(GameCompatibilityPresentationNotice), typeof(GameCompatibilityPresentationSummary)];
        string[] forbidden = ["Path", "Drive", "UserName", "Username", "SteamAccountId", "AccountId", "Credential", "Cookie", "Token", "LibraryIndex", "LibraryLayout", "InstallLocation", "Hardware"];

        foreach (Type type in presentationTypes)
        foreach (string memberName in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(static property => property.Name))
        foreach (string forbiddenPart in forbidden)
        {
            Assert.DoesNotContain(forbiddenPart, memberName, StringComparison.OrdinalIgnoreCase);
        }

        string json = JsonSerializer.Serialize(Build(Report([Row(10, activityRank: null, playtime: null)])));
        Assert.DoesNotContain("ReliablePlaytime", json);
        Assert.DoesNotContain("ActivityRank", json);
    }

    [Fact]
    public void Build_ReversedNestedInputsProduceIdenticalOutputAndDoesNotMutateCallerCollections()
    {
        GameCompatibilityEvidence a = Evidence(10, GameCompatibilityStatus.Unknown, provider: "a", isStale: true);
        GameCompatibilityEvidence z = Evidence(10, GameCompatibilityStatus.Unknown, provider: "z");
        GameCompatibilityProviderResult multiEvidenceProvider = Success("z", [z, a]);
        GameCompatibilityHighlight blockerHighlight = new(20, "Game 20", GameImportance.Critical, GameCompatibilityHighlightKind.KnownBlocker, GameCompatibilityStatus.Incompatible);
        GameCompatibilityHighlight unknownHighlight = new(10, "Game 10", GameImportance.Important, GameCompatibilityHighlightKind.UnknownOrInsufficientEvidence, GameCompatibilityStatus.Unknown);
        List<GameCompatibilityReportRow> rows = [Row(20, rank: 2, importance: GameImportance.Critical, status: GameCompatibilityStatus.Incompatible, warnings: ["z", "a"]), Row(10, rank: 1, importance: GameImportance.Important, status: GameCompatibilityStatus.Unknown, evidence: [z, a], providers: [multiEvidenceProvider, Failed("a", GameCompatibilityProviderOutcome.ProviderUnavailable)])];
        GameCompatibilityReport report = Report(rows, ["steam.future.z", "steam.future.a"], [blockerHighlight, unknownHighlight]);
        GameCompatibilityReport reversed = report with { Games = report.Games.Reverse().Select(static row => row with { Evidence = row.Evidence.Reverse().ToArray(), ProviderOutcomes = row.ProviderOutcomes.Reverse().Select(static provider => provider with { Evidence = provider.Evidence.Reverse().ToArray() }).ToArray(), CompatibilityWarnings = row.CompatibilityWarnings.Reverse().ToArray() }).ToArray(), Highlights = report.Highlights.Reverse().ToArray(), SteamInventoryWarnings = report.SteamInventoryWarnings.Reverse().ToArray() };
        GameCompatibilityReportRow[] originalRows = rows.ToArray();

        string forwardJson = JsonSerializer.Serialize(Build(report));
        string reversedJson = JsonSerializer.Serialize(Build(reversed));

        Assert.Equal(forwardJson, reversedJson);
        Assert.Equal(originalRows, rows);
    }

    [Fact]
    public void Build_RejectsMalformedReportShape()
    {
        Assert.Throws<InvalidOperationException>(() => Build(Report([Row(10), Row(10)])));
        Assert.Throws<InvalidOperationException>(() => Build(Report([Row(10)], highlights: [new GameCompatibilityHighlight(20, "missing", GameImportance.Important, GameCompatibilityHighlightKind.KnownBlocker, GameCompatibilityStatus.Incompatible)])));
    }

    private static GameCompatibilityReportPresentation Build(GameCompatibilityReport report) => GameCompatibilityReportPresentationBuilder.Build(report);
    private static GameCompatibilityReport Report(IReadOnlyList<GameCompatibilityReportRow> rows, IReadOnlyList<string>? warnings = null, IReadOnlyList<GameCompatibilityHighlight>? highlights = null) => new(GameCompatibilityReportComposer.SourceIdentifier, rows, highlights ?? [], warnings ?? []);
    private static GameCompatibilityReportRow Row(uint appId, int rank = 1, GameImportance importance = GameImportance.Unspecified, int? activityRank = null, ulong? playtime = null, GameCompatibilityStatus status = GameCompatibilityStatus.BroadlyCompatible, IReadOnlyList<GameCompatibilityEvidence>? evidence = null, IReadOnlyList<GameCompatibilityProviderResult>? providers = null, IReadOnlyList<string>? warnings = null) => new(appId, $"Game {appId}", null, true, importance, rank, activityRank, playtime, [], status, evidence ?? [], providers ?? [], warnings ?? []);
    private static GameCompatibilityProviderResult Success(string provider, IReadOnlyList<GameCompatibilityEvidence> evidence) => GameCompatibilityProviderResult.Success(provider, evidence);
    private static GameCompatibilityProviderResult NoEvidence(string provider) => GameCompatibilityProviderResult.Success(provider, []);
    private static GameCompatibilityProviderResult Failed(string provider, GameCompatibilityProviderOutcome outcome, string? detail = "technical detail") => GameCompatibilityProviderResult.Failed(provider, outcome, detail);
    private static GameCompatibilityEvidence Evidence(uint appId, GameCompatibilityStatus status, bool isStale = false, string provider = "provider") => new(status, GameCompatibilityEvidenceScope.General, new GameCompatibilityProvenance(provider, "source", "https://example.invalid", null, null, "dataset", GameCompatibilityConfidence.High, $"steam_app:{appId}"), "summary", "raw", "raw evidence", isStale);
}
