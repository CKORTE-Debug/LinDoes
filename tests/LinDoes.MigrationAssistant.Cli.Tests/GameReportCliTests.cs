using System.Diagnostics;
using System.Reflection;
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
    public void BuildReport_AppIdZeroAndValidApp_ComposesOnlyValidAppWithoutException()
    {
        CountingProvider provider = new(GameCompatibilityProviderResult.Success("lindoes-curated-offline", []));
        SteamInventory inventory = Inventory(new SteamAppInventory(0, "Invalid", null, true), new SteamAppInventory(70, "Valid", null, true));

        GameReportCliOutput output = GameReportCli.BuildReport(inventory, [provider]);

        GameReportCliGame game = Assert.Single(output.Games);
        Assert.Equal(70u, game.SteamAppId);
        Assert.DoesNotContain(output.Games, static candidate => candidate.SteamAppId == 0);
        Assert.Equal([70u], provider.RequestedAppIds);
    }

    [Fact]
    public void BuildReport_OnlyAppIdZero_ReturnsZeroGameReportAndDoesNotQueryProvider()
    {
        CountingProvider provider = new(GameCompatibilityProviderResult.Success("lindoes-curated-offline", []));

        GameReportCliOutput output = GameReportCli.BuildReport(Inventory(new SteamAppInventory(0, "Invalid", null, true)), [provider]);

        Assert.Empty(output.Games);
        Assert.Empty(output.Highlights);
        Assert.Equal(GameCompatibilityCoverage.NotApplicable, output.Coverage);
        Assert.Empty(provider.RequestedAppIds);
    }

    [Fact]
    public void BuildReport_DuplicateAppIdAcrossLibraries_ProducesExactlyOneCliGameRow()
    {
        SteamInventory inventory = new(
            WindowsSteamInventoryProvider.StableSource,
            new SteamClientInventory(true, null),
            [
                new SteamLibraryInventory(0, true, null, [new SteamAppInventory(80, "Copy A", null, true)]),
                new SteamLibraryInventory(1, false, null, [new SteamAppInventory(80, "Copy B", null, false)]),
            ],
            []);

        GameReportCliOutput output = GameReportCli.BuildReport(inventory, [new EmptyProvider()]);

        GameReportCliGame game = Assert.Single(output.Games);
        Assert.Equal(80u, game.SteamAppId);
    }

    [Fact]
    public void BuildReport_EmptyInventory_ReturnsValidEmptyReport()
    {
        GameReportCliOutput output = GameReportCli.BuildReport(Inventory(), [new EmptyProvider()]);

        Assert.Equal(1, output.SchemaVersion);
        Assert.Equal("windows-game-compatibility-report", output.Source);
        Assert.Empty(output.Games);
        Assert.Empty(output.Highlights);
        Assert.Equal(GameCompatibilityCoverage.NotApplicable, output.Coverage);
    }

    [Fact]
    public void BuildReport_SteamNotDetectedPresentation_SerializesNormally()
    {
        SteamInventory inventory = new(
            WindowsSteamInventoryProvider.StableSource,
            new SteamClientInventory(false, null),
            [],
            ["steam.client_not_found"]);

        GameReportCliOutput output = GameReportCli.BuildReport(inventory, [new EmptyProvider()]);
        string json = JsonSerializer.Serialize(output, GameReportCli.JsonOptions);

        Assert.Equal(GameCompatibilityInventoryState.SteamNotDetected, output.InventoryState);
        Assert.Contains("\"inventoryState\": \"steam_not_detected\"", json, StringComparison.Ordinal);
        Assert.Empty(output.Games);
        Assert.Contains(output.Notices, notice => notice.Code == GameCompatibilityPresentationNoticeCodes.SteamNotDetected);
    }

    [Fact]
    public void BuildReport_ProviderFailureRemainsTechnicalSourceFailureAndNeverOfflineOrIncompatible()
    {
        GameReportCliOutput output = GameReportCli.BuildReport(Inventory(new SteamAppInventory(30, "Gamma", null, false)), [new FailureProvider(GameCompatibilityProviderOutcome.ProviderUnavailable, "C:\\Users\\Alice\\secret username=Alice token=super-secret")]);
        string json = JsonSerializer.Serialize(output, GameReportCli.JsonOptions);
        GameReportCliGame game = Assert.Single(output.Games);

        Assert.Equal(GameCompatibilityStatus.Unknown, game.CompatibilityStatus);
        Assert.NotEqual(GameCompatibilityStatus.Incompatible, game.CompatibilityStatus);
        Assert.Equal(GameCompatibilityKnowledgeState.SourcesUnavailable, game.KnowledgeState);
        Assert.Equal(GameCompatibilityProviderOutcome.ProviderUnavailable, Assert.Single(game.ProviderOutcomes).Outcome);
        Assert.Contains(game.Notices, notice => notice.Code == GameCompatibilityPresentationNoticeCodes.ProviderUnavailable);
        Assert.Contains(output.Notices, notice => notice.Code == GameCompatibilityPresentationNoticeCodes.SourcesUnavailable);
        Assert.DoesNotContain("offline", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("C:\\Users\\Alice\\secret", json, StringComparison.Ordinal);
        Assert.DoesNotContain("username=Alice", json, StringComparison.Ordinal);
        Assert.DoesNotContain("token=super-secret", json, StringComparison.Ordinal);
        Assert.Contains("Gamma", json, StringComparison.Ordinal);
        Assert.Contains("\"steamAppId\": 30", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Project_RetainsSafeProvenanceAndRedactsRawProviderAndEvidenceFields()
    {
        DateTimeOffset updated = new(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);
        GameCompatibilityEvidence evidence = Evidence(40, GameCompatibilityStatus.CompatibleWithLimitations, GameCompatibilityEvidenceScope.AntiCheat, GameCompatibilityConfidence.High, source: "fixture", updated: updated, stale: true);

        GameReportCliOutput output = GameReportCli.BuildReport(Inventory(new SteamAppInventory(40, "Delta", null, true)), [new EvidenceProvider(evidence)]);
        string json = JsonSerializer.Serialize(output, GameReportCli.JsonOptions);
        GameReportCliGame game = Assert.Single(output.Games);
        GameReportCliEvidence projectedEvidence = Assert.Single(game.Evidence);

        Assert.Equal(GameCompatibilityStatus.CompatibleWithLimitations, game.CompatibilityStatus);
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

    [Fact]
    public void Project_UsesPresentationNoticesWithoutReinterpretingThem()
    {
        GameCompatibilityReport report = new(
            GameCompatibilityReportComposer.SourceIdentifier,
            [Row(90, GameImportance.Unspecified, GameCompatibilityStatus.Unknown, providerOutcomes: [])],
            [],
            []);
        GameCompatibilityReportPresentation presentation = new(
            GameCompatibilityReportPresentationBuilder.SourceIdentifier,
            GameCompatibilityInventoryState.Available,
            GameCompatibilityCoverage.None,
            new GameCompatibilityPresentationSummary(1, 0, 1, 0, 0, 0, 0),
            [new GameCompatibilityPresentationGame(90, "India", 1, GameCompatibilityStatus.Unknown, GameCompatibilityKnowledgeState.NotEvaluated, false, [Notice("custom-game-notice", GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Game, 90)])],
            [Notice("custom-report-notice", GameCompatibilityNoticeSeverity.Info, GameCompatibilityNoticeScope.Report)]);

        GameReportCliOutput output = GameReportCli.Project(report, presentation);

        Assert.Contains(Assert.Single(output.Games).Notices, notice => notice.Code == "custom-game-notice");
        Assert.Contains(output.Notices, notice => notice.Code == "custom-report-notice");
    }

    [Fact]
    public void Project_NormalizesReverseEquivalentInputsToIdenticalJson()
    {
        GameCompatibilityEvidence firstEvidence = Evidence(100, GameCompatibilityStatus.BroadlyCompatible, GameCompatibilityEvidenceScope.General, GameCompatibilityConfidence.High, source: "b-source", stale: false);
        GameCompatibilityEvidence secondEvidence = Evidence(100, GameCompatibilityStatus.CompatibleWithLimitations, GameCompatibilityEvidenceScope.Multiplayer, GameCompatibilityConfidence.Medium, source: "a-source", stale: true);
        GameCompatibilityProviderResult firstOutcome = GameCompatibilityProviderResult.Success("z-provider", [firstEvidence]);
        GameCompatibilityProviderResult secondOutcome = GameCompatibilityProviderResult.Failed("a-provider", GameCompatibilityProviderOutcome.ProviderUnavailable, "secret detail");
        GameCompatibilityReportRow firstRow = Row(100, GameImportance.Important, GameCompatibilityStatus.CompatibleWithLimitations, 2, ["z-warning", "a-warning"], [firstOutcome, secondOutcome], [firstEvidence, secondEvidence]);
        GameCompatibilityReportRow secondRow = Row(50, GameImportance.Critical, GameCompatibilityStatus.Unknown, 1, ["b-warning", "a-warning"], [secondOutcome, firstOutcome], [secondEvidence, firstEvidence]);
        GameCompatibilityHighlight firstHighlight = new(100, "Juliet", GameImportance.Important, GameCompatibilityHighlightKind.CompatibleWithLimitations, GameCompatibilityStatus.CompatibleWithLimitations);
        GameCompatibilityHighlight secondHighlight = new(50, "Kilo", GameImportance.Critical, GameCompatibilityHighlightKind.UnknownOrInsufficientEvidence, GameCompatibilityStatus.Unknown);
        GameCompatibilityPresentationNotice reportNoticeA = Notice("a-report", GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Report, providerIds: ["z", "a"], sourceWarningCodes: ["z-warning", "a-warning"]);
        GameCompatibilityPresentationNotice reportNoticeB = Notice("b-report", GameCompatibilityNoticeSeverity.Info, GameCompatibilityNoticeScope.Inventory);
        GameCompatibilityPresentationNotice gameNoticeA = Notice("a-game", GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Game, 100, ["z", "a"], ["z-warning", "a-warning"]);
        GameCompatibilityPresentationNotice gameNoticeB = Notice("b-game", GameCompatibilityNoticeSeverity.Info, GameCompatibilityNoticeScope.Game, 100);

        string firstJson = JsonSerializer.Serialize(Project([firstRow, secondRow], [firstHighlight, secondHighlight], [reportNoticeA, reportNoticeB], [gameNoticeA, gameNoticeB]), GameReportCli.JsonOptions);
        string secondJson = JsonSerializer.Serialize(Project([secondRow, firstRow], [secondHighlight, firstHighlight], [reportNoticeB, reportNoticeA], [gameNoticeB, gameNoticeA]), GameReportCli.JsonOptions);

        Assert.Equal(firstJson, secondJson);
    }

    [Fact]
    public void DtoPropertyShape_DoesNotExposePrivacySensitiveMembers()
    {
        Type[] dtoTypes =
        [
            typeof(GameReportCliOutput),
            typeof(GameReportCliGame),
            typeof(GameReportCliProviderOutcome),
            typeof(GameReportCliEvidence),
            typeof(GameReportCliHighlight),
            typeof(GameReportCliNotice),
        ];
        string[] forbiddenNeedles =
        [
            "path", "drive", "libraryindex", "librarylayout", "installdirectory", "installlocation", "username",
            "steamaccountid", "accountid", "credential", "cookie", "token", "detail", "rawstatus", "rawevidence",
            "sourcereference", "hardware",
        ];

        foreach (Type dtoType in dtoTypes)
        {
            foreach (PropertyInfo property in dtoType.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                string normalizedName = property.Name.Replace("_", string.Empty, StringComparison.Ordinal).ToLowerInvariant();
                foreach (string forbiddenNeedle in forbiddenNeedles)
                {
                    Assert.DoesNotContain(forbiddenNeedle, normalizedName, StringComparison.Ordinal);
                }

                if (dtoType != typeof(GameReportCliOutput) || property.Name != nameof(GameReportCliOutput.Summary))
                {
                    Assert.DoesNotContain("summary", normalizedName, StringComparison.Ordinal);
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(EnumJsonCases))]
    public void Json_PinsCompleteExposedEnumContract(object value, string expected)
    {
        string json = JsonSerializer.Serialize(value, value.GetType(), GameReportCli.JsonOptions);
        Assert.Equal($"\"{expected}\"", json);
    }

    public static TheoryData<object, string> EnumJsonCases() => new()
    {
        { GameImportance.Unspecified, "unspecified" },
        { GameImportance.Important, "important" },
        { GameImportance.Critical, "critical" },
        { GameCompatibilityStatus.BroadlyCompatible, "broadly_compatible" },
        { GameCompatibilityStatus.CompatibleWithLimitations, "compatible_with_limitations" },
        { GameCompatibilityStatus.Unknown, "unknown" },
        { GameCompatibilityStatus.Incompatible, "incompatible" },
        { GameCompatibilityStatus.MultiplayerBlocked, "multiplayer_blocked" },
        { GameCompatibilityStatus.ConflictingEvidence, "conflicting_evidence" },
        { GameCompatibilityKnowledgeState.Known, "known" },
        { GameCompatibilityKnowledgeState.InconclusiveEvidence, "inconclusive_evidence" },
        { GameCompatibilityKnowledgeState.NoEvidence, "no_evidence" },
        { GameCompatibilityKnowledgeState.NotEvaluated, "not_evaluated" },
        { GameCompatibilityKnowledgeState.SourcesUnavailable, "sources_unavailable" },
        { GameCompatibilityKnowledgeState.SourcesDegraded, "sources_degraded" },
        { GameCompatibilityProviderOutcome.SuccessWithEvidence, "success_with_evidence" },
        { GameCompatibilityProviderOutcome.SuccessNoEvidence, "success_no_evidence" },
        { GameCompatibilityProviderOutcome.ProviderUnavailable, "provider_unavailable" },
        { GameCompatibilityProviderOutcome.MalformedResponse, "malformed_response" },
        { GameCompatibilityProviderOutcome.RateLimited, "rate_limited" },
        { GameCompatibilityEvidenceScope.General, "general" },
        { GameCompatibilityEvidenceScope.SinglePlayer, "single_player" },
        { GameCompatibilityEvidenceScope.Multiplayer, "multiplayer" },
        { GameCompatibilityEvidenceScope.AntiCheat, "anti_cheat" },
        { GameCompatibilityConfidence.Low, "low" },
        { GameCompatibilityConfidence.Medium, "medium" },
        { GameCompatibilityConfidence.High, "high" },
        { GameCompatibilityHighlightKind.KnownBlocker, "known_blocker" },
        { GameCompatibilityHighlightKind.MultiplayerOrAntiCheatBlocker, "multiplayer_or_anti_cheat_blocker" },
        { GameCompatibilityHighlightKind.CompatibleWithLimitations, "compatible_with_limitations" },
        { GameCompatibilityHighlightKind.ConflictingEvidence, "conflicting_evidence" },
        { GameCompatibilityHighlightKind.UnknownOrInsufficientEvidence, "unknown_or_insufficient_evidence" },
        { GameCompatibilityNoticeSeverity.Info, "info" },
        { GameCompatibilityNoticeSeverity.Warning, "warning" },
        { GameCompatibilityNoticeSeverity.Error, "error" },
        { GameCompatibilityNoticeScope.Report, "report" },
        { GameCompatibilityNoticeScope.Inventory, "inventory" },
        { GameCompatibilityNoticeScope.Game, "game" },
        { GameCompatibilityNoticeScope.Provider, "provider" },
        { GameCompatibilityInventoryState.Available, "available" },
        { GameCompatibilityInventoryState.SteamNotDetected, "steam_not_detected" },
        { GameCompatibilityInventoryState.NoGamesReported, "no_games_reported" },
        { GameCompatibilityInventoryState.Incomplete, "incomplete" },
        { GameCompatibilityCoverage.NotApplicable, "not_applicable" },
        { GameCompatibilityCoverage.None, "none" },
        { GameCompatibilityCoverage.Partial, "partial" },
        { GameCompatibilityCoverage.Complete, "complete" },
    };

    [Fact]
    public void UnknownArgument_WritesUsageToStderrAndNoStdoutJson()
    {
        string cliAssemblyPath = typeof(GameReportCli).Assembly.Location;
        using Process process = new()
        {
            StartInfo = new ProcessStartInfo("dotnet", $"\"{cliAssemblyPath}\" --unknown")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            }
        };

        process.Start();
        string stdout = process.StandardOutput.ReadToEnd();
        string stderr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        Assert.Equal(2, process.ExitCode);
        Assert.Equal(string.Empty, stdout);
        Assert.Contains("Usage: LinDoes.MigrationAssistant.Cli", stderr, StringComparison.Ordinal);
    }

    private static GameReportCliOutput Project(IReadOnlyList<GameCompatibilityReportRow> rows, IReadOnlyList<GameCompatibilityHighlight> highlights, IReadOnlyList<GameCompatibilityPresentationNotice> reportNotices, IReadOnlyList<GameCompatibilityPresentationNotice> gameNotices)
    {
        GameCompatibilityReport report = new(GameCompatibilityReportComposer.SourceIdentifier, rows, highlights, []);
        GameCompatibilityReportPresentation presentation = new(
            GameCompatibilityReportPresentationBuilder.SourceIdentifier,
            GameCompatibilityInventoryState.Available,
            GameCompatibilityCoverage.Partial,
            new GameCompatibilityPresentationSummary(rows.Count, 1, 1, highlights.Count, 1, 1, 1),
            rows.Select(row => new GameCompatibilityPresentationGame(row.SteamAppId, row.Name, row.OverallRank, row.CompatibilityStatus, GameCompatibilityKnowledgeState.Known, row.Evidence.Any(static evidence => evidence.IsStale), gameNotices)).Reverse().ToArray(),
            reportNotices);
        return GameReportCli.Project(report, presentation);
    }

    private static SteamInventory Inventory(params SteamAppInventory[] apps) => new(
        WindowsSteamInventoryProvider.StableSource,
        new SteamClientInventory(true, null),
        [new SteamLibraryInventory(0, true, null, apps)],
        []);

    private static GameCompatibilityReportRow Row(
        uint appId,
        GameImportance importance,
        GameCompatibilityStatus status,
        int overallRank = 1,
        IReadOnlyList<string>? warnings = null,
        IReadOnlyList<GameCompatibilityProviderResult>? providerOutcomes = null,
        IReadOnlyList<GameCompatibilityEvidence>? evidence = null) => new(
        appId,
        appId == 50 ? "Kilo" : "Juliet",
        null,
        null,
        importance,
        overallRank,
        null,
        null,
        [],
        status,
        evidence ?? [],
        providerOutcomes ?? [GameCompatibilityProviderResult.Success("lindoes-curated-offline", [])],
        warnings ?? []);

    private static GameCompatibilityEvidence Evidence(uint appId, GameCompatibilityStatus status, GameCompatibilityEvidenceScope scope, GameCompatibilityConfidence confidence, string source = "fixture", DateTimeOffset? updated = null, bool stale = false) => new(
        status,
        scope,
        new GameCompatibilityProvenance("lindoes-curated-offline", source, "https://example.test/raw", null, updated, "test-data", confidence, $"steam_app:{appId}"),
        "summary secret",
        "raw status secret",
        "raw evidence secret",
        stale);

    private static GameCompatibilityPresentationNotice Notice(string code, GameCompatibilityNoticeSeverity severity, GameCompatibilityNoticeScope scope, uint? appId = null, IReadOnlyList<string>? providerIds = null, IReadOnlyList<string>? sourceWarningCodes = null) => new(
        code,
        severity,
        scope,
        appId,
        providerIds ?? [],
        sourceWarningCodes ?? []);

    private sealed class EmptyProvider : IGameCompatibilityProvider
    {
        public string Name => "lindoes-curated-offline";
        public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Success(Name, []);
    }

    private sealed class FailureProvider(GameCompatibilityProviderOutcome outcome, string detail = "secret detail") : IGameCompatibilityProvider
    {
        public string Name => "lindoes-curated-offline";
        public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Failed(Name, outcome, detail);
    }

    private sealed class EvidenceProvider(GameCompatibilityEvidence evidence) : IGameCompatibilityProvider
    {
        public string Name => "lindoes-curated-offline";
        public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Success(Name, [evidence]);
    }

    private sealed class CountingProvider(GameCompatibilityProviderResult result) : IGameCompatibilityProvider
    {
        private readonly List<uint> requestedAppIds = [];

        public string Name => "lindoes-curated-offline";
        public IReadOnlyList<uint> RequestedAppIds => requestedAppIds;

        public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request)
        {
            requestedAppIds.Add(request.SteamAppId);
            return result;
        }
    }
}
