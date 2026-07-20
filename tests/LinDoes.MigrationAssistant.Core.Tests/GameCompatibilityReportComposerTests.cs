using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class GameCompatibilityReportComposerTests
{
    [Fact]
    public void Compose_ZeroGamesProducesValidEmptyReportAndPreservesInventoryWarnings()
    {
        GameCompatibilityReport report = GameCompatibilityReportComposer.Compose(Inventory([], ["steam.vdf_missing"]), [], []);

        Assert.Empty(report.Games);
        Assert.Empty(report.Highlights);
        Assert.Equal(["steam.vdf_missing"], report.SteamInventoryWarnings);
    }

    [Fact]
    public void Compose_SameAppInTwoLibrariesCoalescesOnePrivacySafeRowDeterministically()
    {
        SteamInventory forward = Inventory([
            Library([App(20, "Zed", true), App(10, "Beta", false)]),
            Library([App(10, "Alpha", true), App(30, "Gamma", null)]),
        ]);
        SteamInventory reversed = Inventory(forward.Libraries.Reverse().ToArray());
        GamePriorityResult[] priorities = [Priority(30, 3), Priority(10, 1, GameImportance.Important, 42), Priority(20, 2)];
        GameCompatibilityResult[] compatibilities = [Compatibility(20), Compatibility(30, GameCompatibilityStatus.Unknown), Compatibility(10, GameCompatibilityStatus.BroadlyCompatible)];

        GameCompatibilityReport report = GameCompatibilityReportComposer.Compose(forward, priorities, compatibilities);
        GameCompatibilityReport reversedReport = GameCompatibilityReportComposer.Compose(reversed, priorities.Reverse(), compatibilities.Reverse());

        Assert.Equal([10u, 20u, 30u], report.Games.Select(static row => row.SteamAppId).ToArray());
        GameCompatibilityReportRow row = Assert.Single(report.Games, static item => item.SteamAppId == 10);
        Assert.Equal("Alpha", row.Name);
        Assert.True(row.ContentPresent);
        Assert.Equal(GameImportance.Important, row.UserImportance);
        Assert.Equal(1, row.OverallRank);
        Assert.Equal(42UL, row.ReliablePlaytimeMinutes);
        Assert.Equal(report.Games, reversedReport.Games);
        Assert.DoesNotContain(report.Games, static item => item.GetType().GetProperties().Any(property => property.Name.Contains("Path", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("LibraryIndex", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("Install", StringComparison.OrdinalIgnoreCase) || property.Name.Contains("Drive", StringComparison.OrdinalIgnoreCase)));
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
    public void Compose_PreservesCompatibilityEvidenceProviderOutcomesWarningsAndStaleState()
    {
        GameCompatibilityEvidence evidence = Evidence(10, GameCompatibilityStatus.Unknown, isStale: true);
        GameCompatibilityProviderResult outage = GameCompatibilityProviderResult.Failed("offline", GameCompatibilityProviderOutcome.ProviderUnavailable, "offline");
        GameCompatibilityResult compatibility = new(10, GameCompatibilityStatus.Unknown, [evidence], [outage], [GameCompatibilityWarnings.ProviderUnavailable, GameCompatibilityWarnings.StaleCachedData]);

        GameCompatibilityReportRow row = Assert.Single(GameCompatibilityReportComposer.Compose(Inventory([Library([App(10)])]), [Priority(10)], [compatibility]).Games);

        Assert.Equal(GameCompatibilityStatus.Unknown, row.CompatibilityStatus);
        Assert.Same(evidence, Assert.Single(row.Evidence));
        Assert.True(Assert.Single(row.Evidence).IsStale);
        Assert.Same(outage, Assert.Single(row.ProviderOutcomes));
        Assert.Equal([GameCompatibilityWarnings.ProviderUnavailable, GameCompatibilityWarnings.StaleCachedData], row.CompatibilityWarnings);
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
        ];
        GamePriorityResult[] priorities = [
            Priority(10, 7),
            Priority(20, 6, GameImportance.Important),
            Priority(30, 5, GameImportance.Critical),
            Priority(40, 4, GameImportance.Important),
            Priority(50, 3, GameImportance.Important),
            Priority(60, 2, GameImportance.Important),
            Priority(70, 1, GameImportance.Important),
        ];
        SteamInventory inventory = Inventory([Library([App(10), App(20), App(30), App(40), App(50), App(60), App(70)])]);

        GameCompatibilityReport report = GameCompatibilityReportComposer.Compose(inventory, priorities, compatibilities);

        Assert.Equal([70u, 60u, 50u, 40u, 30u, 20u, 10u], report.Games.Select(static row => row.SteamAppId).ToArray());
        Assert.DoesNotContain(report.Highlights, static highlight => highlight.SteamAppId == 10);
        Assert.DoesNotContain(report.Highlights, static highlight => highlight.SteamAppId == 70);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 20 && highlight.Kind == GameCompatibilityHighlightKind.KnownBlocker);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 30 && highlight.Kind == GameCompatibilityHighlightKind.MultiplayerOrAntiCheatBlocker && highlight.CompatibilityStatus == GameCompatibilityStatus.CompatibleWithLimitations);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 40 && highlight.Kind == GameCompatibilityHighlightKind.CompatibleWithLimitations);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 50 && highlight.Kind == GameCompatibilityHighlightKind.ConflictingEvidence);
        Assert.Contains(report.Highlights, static highlight => highlight.SteamAppId == 60 && highlight.Kind == GameCompatibilityHighlightKind.UnknownOrInsufficientEvidence);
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

    private static SteamInventory Inventory(IReadOnlyList<SteamLibraryInventory> libraries, IReadOnlyList<string>? warnings = null) => new("test", new SteamClientInventory(true, null), libraries, warnings ?? []);

    private static SteamLibraryInventory Library(IReadOnlyList<SteamAppInventory> apps) => new(999, false, "C", apps);

    private static SteamAppInventory App(uint appId, string? name = null, bool? contentPresent = true) => new(appId, name, null, contentPresent);

    private static GamePriorityResult Priority(uint appId, int rank = 1, GameImportance importance = GameImportance.Unspecified, ulong? playtime = null) => new(appId, importance, rank, playtime.HasValue ? rank : null, playtime, importance == GameImportance.Critical ? [GamePriorityReasons.UserCritical] : importance == GameImportance.Important ? [GamePriorityReasons.UserImportant] : []);

    private static GameCompatibilityResult Compatibility(uint appId, GameCompatibilityStatus status = GameCompatibilityStatus.BroadlyCompatible, IReadOnlyList<GameCompatibilityEvidence>? evidence = null) => new(appId, status, evidence ?? [], [], []);

    private static GameCompatibilityEvidence Evidence(uint appId, GameCompatibilityStatus status, GameCompatibilityEvidenceScope scope = GameCompatibilityEvidenceScope.General, bool isStale = false) => new(
        status,
        scope,
        new GameCompatibilityProvenance("provider", "source", "https://example.invalid", null, null, "dataset", GameCompatibilityConfidence.High, $"steam_app:{appId}"),
        "summary",
        "raw",
        "evidence",
        isStale);
}
