using System.Reflection;
using System.Text.Json;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class GameCompatibilityReportComposerTests
{
    [Fact]
    public void Compose_ZeroGamesProducesValidEmptyReportAndPreservesSortedInventoryWarningsAndStableSourceIdentifier()
    {
        GameCompatibilityReport report = GameCompatibilityReportComposer.Compose(Inventory([], ["steam.z", "steam.a"]), [], []);

        Assert.Equal(GameCompatibilityReportComposer.SourceIdentifier, report.SourceIdentifier);
        Assert.Equal("lindoes-game-compatibility-report", report.SourceIdentifier);
        Assert.Empty(report.Games);
        Assert.Empty(report.Highlights);
        Assert.Equal(["steam.a", "steam.z"], report.SteamInventoryWarnings);
    }

    [Fact]
    public void Compose_ReversedSemanticInputsProduceStructurallyIdenticalDeterministicReport()
    {
        SteamInventory forward = Inventory([
            Library([App(20, "Zed", true), App(10, "Beta", false)]),
            Library([App(10, "Alpha", true), App(30, "Gamma", null)]),
        ], ["steam.warning.z", "steam.warning.a"]);
        SteamInventory reversed = Inventory(forward.Libraries
            .Reverse()
            .Select(static library => library with { Apps = library.Apps.Reverse().ToArray() })
            .ToArray(), ["steam.warning.a", "steam.warning.z"]);
        GamePriorityResult[] priorities = [Priority(30, 3), Priority(10, 1, GameImportance.Important, 7, 42, ["z", "a"]), Priority(20, 2)];
        GameCompatibilityResult[] compatibilities = [Compatibility(20), CompatibilityWithUnorderedNestedData(10), Compatibility(30, GameCompatibilityStatus.Unknown)];

        GameCompatibilityReport report = GameCompatibilityReportComposer.Compose(forward, priorities, compatibilities);
        GameCompatibilityReport reversedReport = GameCompatibilityReportComposer.Compose(reversed, priorities.Reverse(), compatibilities.Reverse());

        Assert.Equal([10u, 20u, 30u], report.Games.Select(static row => row.SteamAppId).ToArray());
        GameCompatibilityReportRow row = Assert.Single(report.Games, static item => item.SteamAppId == 10);
        Assert.Equal("Alpha", row.Name);
        Assert.True(row.ContentPresent);
        Assert.Equal(GameImportance.Important, row.UserImportance);
        Assert.Equal(1, row.OverallRank);
        Assert.Equal(7, row.ActivityRank);
        Assert.Equal(42UL, row.ReliablePlaytimeMinutes);
        Assert.Equal(["z", "a"], row.PriorityReasons);
        Assert.Equal(JsonSerializer.Serialize(ProjectReport(report)), JsonSerializer.Serialize(ProjectReport(reversedReport)));
    }

    public static TheoryData<bool?[], bool?> ContentPresentCases => new()
    {
        { [true, false], true },
        { [null, true], true },
        { [false, false], false },
        { [false, null], null },
        { [null, null], null },
    };

    [Theory]
    [MemberData(nameof(ContentPresentCases))]
    public void Compose_CoalescesContentPresentConservatively(bool?[] inputs, bool? expected)
    {
        SteamInventory inventory = Inventory([Library(inputs.Select(contentPresent => App(10, contentPresent: contentPresent)).ToArray())]);

        GameCompatibilityReportRow row = Assert.Single(GameCompatibilityReportComposer.Compose(inventory, [Priority(10)], [Compatibility(10)]).Games);

        Assert.Equal(expected, row.ContentPresent);
    }

    [Fact]
    public void Compose_PreservesCompatibilityFactsAndNormalizesNestedOrdering()
    {
        GameCompatibilityEvidence staleEvidence = Evidence(10, GameCompatibilityStatus.Unknown, provider: "z-provider", source: "source-z", matchedIdentifier: "steam_app:10:z", isStale: true);
        GameCompatibilityEvidence currentEvidence = Evidence(10, GameCompatibilityStatus.BroadlyCompatible, provider: "a-provider", source: "source-a", matchedIdentifier: "steam_app:10:a");
        GameCompatibilityProviderResult zProvider = GameCompatibilityProviderResult.Success("z-provider", [staleEvidence, currentEvidence]);
        GameCompatibilityProviderResult aProvider = GameCompatibilityProviderResult.Failed("a-provider", GameCompatibilityProviderOutcome.ProviderUnavailable, "offline");
        GameCompatibilityResult compatibility = new(
            10,
            GameCompatibilityStatus.Unknown,
            [staleEvidence, currentEvidence],
            [zProvider, aProvider],
            [GameCompatibilityWarnings.StaleCachedData, GameCompatibilityWarnings.ProviderUnavailable]);

        GameCompatibilityReportRow row = Assert.Single(GameCompatibilityReportComposer.Compose(Inventory([Library([App(10)])]), [Priority(10)], [compatibility]).Games);

        Assert.Equal(GameCompatibilityStatus.Unknown, row.CompatibilityStatus);
        Assert.Equal(["a-provider", "z-provider"], row.ProviderOutcomes.Select(static outcome => outcome.Provider).ToArray());
        Assert.Equal(["a-provider", "z-provider"], row.Evidence.Select(static evidence => evidence.Provenance.Provider).ToArray());
        Assert.Equal([GameCompatibilityWarnings.ProviderUnavailable, GameCompatibilityWarnings.StaleCachedData], row.CompatibilityWarnings);
        Assert.Contains(row.Evidence, static evidence => evidence.IsStale && evidence.Provenance.Provider == "z-provider");
        Assert.Contains(row.ProviderOutcomes.Single(static outcome => outcome.Provider == "z-provider").Evidence, static evidence => evidence.Provenance.Provider == "a-provider");
    }

    [Theory]
    [InlineData("missing-priority")]
    [InlineData("extra-priority")]
    [InlineData("duplicate-priority")]
    [InlineData("missing-compatibility")]
    [InlineData("extra-compatibility")]
    [InlineData("duplicate-compatibility")]
    public void Compose_RejectsStrictJoinErrors(string scenario)
    {
        SteamInventory inventory = Inventory([Library([App(10)])]);
        GamePriorityResult[] priorities = scenario switch
        {
            "missing-priority" => [],
            "extra-priority" => [Priority(10), Priority(20)],
            "duplicate-priority" => [Priority(10), Priority(10)],
            _ => [Priority(10)],
        };
        GameCompatibilityResult[] compatibilities = scenario switch
        {
            "missing-compatibility" => [],
            "extra-compatibility" => [Compatibility(10), Compatibility(20)],
            "duplicate-compatibility" => [Compatibility(10), Compatibility(10)],
            _ => [Compatibility(10)],
        };

        Assert.Throws<InvalidOperationException>(() => GameCompatibilityReportComposer.Compose(inventory, priorities, compatibilities));
    }

    [Fact]
    public void Compose_HighlightsOnlyExplicitUserImportantGamesAndDoesNotReorderRowsByCompatibility()
    {
        GameCompatibilityResult[] compatibilities = [
            Compatibility(10, GameCompatibilityStatus.Incompatible),
            Compatibility(20, GameCompatibilityStatus.Incompatible),
            Compatibility(30, GameCompatibilityStatus.CompatibleWithLimitations, [Evidence(30, GameCompatibilityStatus.MultiplayerBlocked, GameCompatibilityEvidenceScope.AntiCheat)]),
            Compatibility(40, GameCompatibilityStatus.CompatibleWithLimitations),
            Compatibility(50, GameCompatibilityStatus.ConflictingEvidence),
            Compatibility(60, GameCompatibilityStatus.Unknown),
            Compatibility(70, GameCompatibilityStatus.BroadlyCompatible),
            Compatibility(80, GameCompatibilityStatus.MultiplayerBlocked),
            Compatibility(90, GameCompatibilityStatus.Incompatible, [Evidence(90, GameCompatibilityStatus.MultiplayerBlocked, GameCompatibilityEvidenceScope.Multiplayer)]),
        ];
        GamePriorityResult[] priorities = [
            Priority(10, 9),
            Priority(20, 8, GameImportance.Important),
            Priority(30, 7, GameImportance.Critical),
            Priority(40, 6, GameImportance.Important),
            Priority(50, 5, GameImportance.Important),
            Priority(60, 4, GameImportance.Important),
            Priority(70, 3, GameImportance.Important),
            Priority(80, 2, GameImportance.Important),
            Priority(90, 1, GameImportance.Important),
        ];
        SteamInventory inventory = Inventory([Library([App(10), App(20), App(30), App(40), App(50), App(60), App(70), App(80), App(90)])]);

        GameCompatibilityReport report = GameCompatibilityReportComposer.Compose(inventory, priorities, compatibilities);

        Assert.Equal([90u, 80u, 70u, 60u, 50u, 40u, 30u, 20u, 10u], report.Games.Select(static row => row.SteamAppId).ToArray());
        Assert.DoesNotContain(report.Highlights, static highlight => highlight.SteamAppId == 10);
        Assert.DoesNotContain(report.Highlights, static highlight => highlight.SteamAppId == 70);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 20 && highlight.Kind == GameCompatibilityHighlightKind.KnownBlocker);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 30 && highlight.Kind == GameCompatibilityHighlightKind.MultiplayerOrAntiCheatBlocker && highlight.CompatibilityStatus == GameCompatibilityStatus.CompatibleWithLimitations);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 40 && highlight.Kind == GameCompatibilityHighlightKind.CompatibleWithLimitations);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 50 && highlight.Kind == GameCompatibilityHighlightKind.ConflictingEvidence);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 60 && highlight.Kind == GameCompatibilityHighlightKind.UnknownOrInsufficientEvidence);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 80 && highlight.Kind == GameCompatibilityHighlightKind.MultiplayerOrAntiCheatBlocker);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 90 && highlight.Kind == GameCompatibilityHighlightKind.KnownBlocker);
    }

    [Fact]
    public void Compose_PreservesPriorityFieldsAndDoesNotReconstructRedactedActivityData()
    {
        GamePriorityResult activePriority = Priority(10, 1, GameImportance.Critical, 3, 900, [GamePriorityReasons.UserCritical, GamePriorityReasons.ActivityPlaytime]);
        GamePriorityResult redactedPriority = Priority(20, 2, GameImportance.Important, null, null, [GamePriorityReasons.UserImportant]);

        GameCompatibilityReport report = GameCompatibilityReportComposer.Compose(Inventory([Library([App(10), App(20)])]), [activePriority, redactedPriority], [Compatibility(10), Compatibility(20)]);

        GameCompatibilityReportRow activeRow = Assert.Single(report.Games, static row => row.SteamAppId == 10);
        Assert.Equal(3, activeRow.ActivityRank);
        Assert.Equal(900UL, activeRow.ReliablePlaytimeMinutes);
        Assert.Equal([GamePriorityReasons.UserCritical, GamePriorityReasons.ActivityPlaytime], activeRow.PriorityReasons);

        GameCompatibilityReportRow redactedRow = Assert.Single(report.Games, static row => row.SteamAppId == 20);
        Assert.Null(redactedRow.ActivityRank);
        Assert.Null(redactedRow.ReliablePlaytimeMinutes);
        Assert.Equal([GamePriorityReasons.UserImportant], redactedRow.PriorityReasons);
        Assert.DoesNotContain(GamePriorityReasons.ActivityPlaytime, redactedRow.PriorityReasons);
    }

    [Fact]
    public void Compose_ReportModelsDoNotExposePrivacySensitiveShape()
    {
        string[] forbiddenNameParts = [
            "FileSystem", "Filesystem", "Path", "UserName", "Username", "SteamAccountId", "AccountId",
            "Credential", "Cookie", "Token", "LibraryIndex", "LibraryLayout", "InstallDrive", "DriveLetter",
            "InstallDirectory", "InstallDir", "Hardware", "DeviceId", "Pnp", "Pci", "Usb",
        ];
        Type[] reportTypes = [typeof(GameCompatibilityReport), typeof(GameCompatibilityReportRow), typeof(GameCompatibilityHighlight)];

        foreach (Type reportType in reportTypes)
        {
            IEnumerable<string> memberNames = reportType.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(static property => property.Name)
                .Concat(reportType.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(static field => field.Name));

            foreach (string memberName in memberNames)
            {
                Assert.DoesNotContain(forbiddenNameParts, forbidden => memberName.Contains(forbidden, StringComparison.OrdinalIgnoreCase));
            }
        }
    }

    [Fact]
    public void Compose_DoesNotMutateCallerCollections()
    {
        List<GamePriorityResult> priorities = [Priority(20, 2), Priority(10, 1)];
        List<GameCompatibilityResult> compatibilities = [Compatibility(20), Compatibility(10)];
        GamePriorityResult[] originalPriorities = priorities.ToArray();
        GameCompatibilityResult[] originalCompatibilities = compatibilities.ToArray();

        _ = GameCompatibilityReportComposer.Compose(Inventory([Library([App(10), App(20)])]), priorities, compatibilities);

        Assert.Equal(originalPriorities, priorities);
        Assert.Equal(originalCompatibilities, compatibilities);
    }

    private static object ProjectReport(GameCompatibilityReport report) => new
    {
        report.SourceIdentifier,
        Games = report.Games.Select(static row => new
        {
            row.SteamAppId,
            row.Name,
            row.SizeOnDiskBytes,
            row.ContentPresent,
            row.UserImportance,
            row.OverallRank,
            row.ActivityRank,
            row.ReliablePlaytimeMinutes,
            PriorityReasons = row.PriorityReasons.ToArray(),
            row.CompatibilityStatus,
            CompatibilityWarnings = row.CompatibilityWarnings.ToArray(),
            ProviderOutcomes = row.ProviderOutcomes.Select(ProjectProviderOutcome).ToArray(),
            Evidence = row.Evidence.Select(ProjectEvidence).ToArray(),
        }).ToArray(),
        Highlights = report.Highlights.Select(static highlight => new
        {
            highlight.SteamAppId,
            highlight.Name,
            highlight.UserImportance,
            highlight.Kind,
            highlight.CompatibilityStatus,
        }).ToArray(),
        SteamInventoryWarnings = report.SteamInventoryWarnings.ToArray(),
    };

    private static object ProjectProviderOutcome(GameCompatibilityProviderResult outcome) => new
    {
        outcome.Provider,
        outcome.Outcome,
        Evidence = outcome.Evidence.Select(ProjectEvidence).ToArray(),
        outcome.Detail,
    };

    private static object ProjectEvidence(GameCompatibilityEvidence evidence) => new
    {
        evidence.Status,
        evidence.Scope,
        Provenance = new
        {
            evidence.Provenance.Provider,
            evidence.Provenance.Source,
            evidence.Provenance.SourceReference,
            evidence.Provenance.RetrievedAt,
            evidence.Provenance.SourceLastUpdatedAt,
            evidence.Provenance.DatasetVersion,
            evidence.Provenance.Confidence,
            evidence.Provenance.MatchedIdentifier,
        },
        evidence.Summary,
        evidence.RawStatus,
        evidence.RawEvidence,
        evidence.IsStale,
    };

    private static SteamInventory Inventory(IReadOnlyList<SteamLibraryInventory> libraries, IReadOnlyList<string>? warnings = null) => new("test", new SteamClientInventory(true, null), libraries, warnings ?? []);

    private static SteamLibraryInventory Library(IReadOnlyList<SteamAppInventory> apps) => new(999, false, "C", apps);

    private static SteamAppInventory App(uint appId, string? name = null, bool? contentPresent = true) => new(appId, name, null, contentPresent);

    private static GamePriorityResult Priority(uint appId, int rank = 1, GameImportance importance = GameImportance.Unspecified, int? activityRank = null, ulong? playtime = null, IReadOnlyList<string>? reasons = null) => new(appId, importance, rank, activityRank, playtime, reasons ?? []);

    private static GameCompatibilityResult Compatibility(uint appId, GameCompatibilityStatus status = GameCompatibilityStatus.BroadlyCompatible, IReadOnlyList<GameCompatibilityEvidence>? evidence = null) => new(appId, status, evidence ?? [], [], []);

    private static GameCompatibilityResult CompatibilityWithUnorderedNestedData(uint appId)
    {
        GameCompatibilityEvidence zEvidence = Evidence(appId, GameCompatibilityStatus.CompatibleWithLimitations, provider: "z-provider", source: "z-source", matchedIdentifier: $"steam_app:{appId}:z", rawStatus: "z-raw");
        GameCompatibilityEvidence aEvidence = Evidence(appId, GameCompatibilityStatus.Incompatible, provider: "a-provider", source: "a-source", matchedIdentifier: $"steam_app:{appId}:a", rawStatus: "a-raw");
        return new GameCompatibilityResult(
            appId,
            GameCompatibilityStatus.ConflictingEvidence,
            [zEvidence, aEvidence],
            [GameCompatibilityProviderResult.Success("z-provider", [zEvidence, aEvidence]), GameCompatibilityProviderResult.Success("a-provider", [aEvidence])],
            ["warning.z", "warning.a"]);
    }

    private static GameCompatibilityEvidence Evidence(
        uint appId,
        GameCompatibilityStatus status,
        GameCompatibilityEvidenceScope scope = GameCompatibilityEvidenceScope.General,
        bool isStale = false,
        string provider = "provider",
        string source = "source",
        string? sourceReference = "https://example.invalid",
        string? matchedIdentifier = null,
        string? rawStatus = "raw") => new(
            status,
            scope,
            new GameCompatibilityProvenance(provider, source, sourceReference, null, null, "dataset", GameCompatibilityConfidence.High, matchedIdentifier ?? $"steam_app:{appId}"),
            "summary",
            rawStatus,
            "evidence",
            isStale);
}
