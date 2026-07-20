using System.Reflection;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class GamePriorityRankerTests
{
    [Fact]
    public void Rank_ImportantOutranksUnspecified()
    {
        GamePriorityResult[] results = Rank([
            new GamePriorityCandidate(20),
            new GamePriorityCandidate(10, GameImportance.Important),
        ]);

        Assert.Equal([10u, 20u], results.Select(static result => result.SteamAppId).ToArray());
        Assert.Equal([1, 2], results.Select(static result => result.OverallRank).ToArray());
    }

    [Fact]
    public void Rank_CriticalOutranksImportant()
    {
        GamePriorityResult[] results = Rank([
            new GamePriorityCandidate(20, GameImportance.Important),
            new GamePriorityCandidate(10, GameImportance.Critical),
        ]);

        Assert.Equal([10u, 20u], results.Select(static result => result.SteamAppId).ToArray());
    }

    [Fact]
    public void Rank_UserPriorityBeatsMuchLargerPlaytime()
    {
        GamePriorityResult[] results = Rank([
            new GamePriorityCandidate(20, GameImportance.Important, ReliablePlaytimeMinutes: 5000UL * 60UL),
            new GamePriorityCandidate(10, GameImportance.Critical, ReliablePlaytimeMinutes: 10UL * 60UL),
        ], GamePrioritizationOptions.ActivityEnabled);

        Assert.Equal([10u, 20u], results.Select(static result => result.SteamAppId).ToArray());
    }

    [Fact]
    public void Rank_PermittedPlaytimeOrdersWithinSameImportanceTier()
    {
        GamePriorityResult[] results = Rank([
            new GamePriorityCandidate(20, GameImportance.Important, ReliablePlaytimeMinutes: 20UL * 60UL),
            new GamePriorityCandidate(10, GameImportance.Important, ReliablePlaytimeMinutes: 500UL * 60UL),
        ], GamePrioritizationOptions.ActivityEnabled);

        Assert.Equal([10u, 20u], results.Select(static result => result.SteamAppId).ToArray());
        Assert.Equal([1, 2], results.Select(static result => result.ActivityRank).ToArray());
    }

    [Fact]
    public void Rank_ActivityDisabledMeansPlaytimeHasNoInfluence()
    {
        GamePriorityResult[] results = Rank([
            new GamePriorityCandidate(20, GameImportance.Important, ReliablePlaytimeMinutes: 500UL * 60UL),
            new GamePriorityCandidate(10, GameImportance.Important, ReliablePlaytimeMinutes: 20UL * 60UL),
        ], GamePrioritizationOptions.ActivityDisabled);

        Assert.Equal([10u, 20u], results.Select(static result => result.SteamAppId).ToArray());
        Assert.All(results, static result => Assert.Null(result.ActivityRank));
        Assert.All(results, static result => Assert.DoesNotContain(GamePriorityReasons.ActivityPlaytime, result.Reasons));
    }

    [Fact]
    public void Rank_MissingPlaytimeIsDistinctFromKnownZeroPlaytime()
    {
        GamePriorityResult[] results = Rank([
            new GamePriorityCandidate(10, ReliablePlaytimeMinutes: 0),
            new GamePriorityCandidate(20, ReliablePlaytimeMinutes: null),
        ], GamePrioritizationOptions.ActivityEnabled);

        GamePriorityResult zero = Assert.Single(results, static result => result.SteamAppId == 10);
        GamePriorityResult unknown = Assert.Single(results, static result => result.SteamAppId == 20);
        Assert.Equal(0UL, zero.ReliablePlaytimeMinutes);
        Assert.Null(unknown.ReliablePlaytimeMinutes);
        Assert.Equal(1, zero.ActivityRank);
        Assert.Null(unknown.ActivityRank);
        Assert.Contains(GamePriorityReasons.ActivityPlaytime, zero.Reasons);
        Assert.DoesNotContain(GamePriorityReasons.ActivityPlaytime, unknown.Reasons);
    }

    [Fact]
    public void Rank_ReversedInputOrderGivesIdenticalResult()
    {
        GamePriorityCandidate[] candidates = [
            new GamePriorityCandidate(30, GameImportance.Important, 120),
            new GamePriorityCandidate(10, GameImportance.Critical, 30),
            new GamePriorityCandidate(20, GameImportance.Important, 120),
        ];

        GamePriorityResult[] forward = Rank(candidates, GamePrioritizationOptions.ActivityEnabled);
        GamePriorityResult[] reversed = Rank(candidates.Reverse(), GamePrioritizationOptions.ActivityEnabled);

        Assert.Equal(forward, reversed);
    }

    [Fact]
    public void Rank_RejectsDuplicateAppIds()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => Rank([
            new GamePriorityCandidate(10, GameImportance.Important),
            new GamePriorityCandidate(10, GameImportance.Critical),
        ]));

        Assert.Contains("Duplicate Steam App ID '10'", exception.Message);
    }

    [Fact]
    public void CandidateContract_DoesNotContainCompatibilityStatus()
    {
        Type candidateType = typeof(GamePriorityCandidate);

        Assert.DoesNotContain(candidateType.GetProperties(), static property => property.PropertyType == typeof(GameCompatibilityStatus));
        Assert.DoesNotContain(candidateType.GetConstructors().SelectMany(static constructor => constructor.GetParameters()), static parameter => parameter.ParameterType == typeof(GameCompatibilityStatus));
    }

    [Fact]
    public void CandidateAndResultContracts_DoNotContainPrivateSteamOrSystemFields()
    {
        string[] forbiddenFragments = ["path", "user", "account", "library", "index", "credential", "cookie", "token", "hardware", "size"];
        MemberInfo[] members = typeof(GamePriorityCandidate).GetProperties().Cast<MemberInfo>()
            .Concat(typeof(GamePriorityResult).GetProperties())
            .ToArray();

        foreach (string fragment in forbiddenFragments)
        {
            Assert.DoesNotContain(members, member => member.Name.Contains(fragment, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Rank_ReasonsAreInspectableAndCanonical()
    {
        GamePriorityResult[] results = Rank([
            new GamePriorityCandidate(10, GameImportance.Critical, 30),
            new GamePriorityCandidate(20, GameImportance.Important),
            new GamePriorityCandidate(30),
        ], GamePrioritizationOptions.ActivityEnabled);

        Assert.Equal([GamePriorityReasons.UserCritical, GamePriorityReasons.ActivityPlaytime], results[0].Reasons);
        Assert.Equal([GamePriorityReasons.UserImportant], results[1].Reasons);
        Assert.Empty(results[2].Reasons);
    }

    [Fact]
    public void Rank_LargePlaytimeValuesDoNotOverflow()
    {
        GamePriorityResult[] results = Rank([
            new GamePriorityCandidate(20, ReliablePlaytimeMinutes: ulong.MaxValue - 1),
            new GamePriorityCandidate(10, ReliablePlaytimeMinutes: ulong.MaxValue),
        ], GamePrioritizationOptions.ActivityEnabled);

        Assert.Equal([10u, 20u], results.Select(static result => result.SteamAppId).ToArray());
        Assert.Equal([1, 2], results.Select(static result => result.ActivityRank).ToArray());
    }

    [Fact]
    public void Rank_AppIdBreaksTiesForOverallAndActivityOrdering()
    {
        GamePriorityResult[] results = Rank([
            new GamePriorityCandidate(30, GameImportance.Important, 60),
            new GamePriorityCandidate(10, GameImportance.Important, 60),
            new GamePriorityCandidate(20, GameImportance.Important, 60),
        ], GamePrioritizationOptions.ActivityEnabled);

        Assert.Equal([10u, 20u, 30u], results.Select(static result => result.SteamAppId).ToArray());
        Assert.Equal([1, 2, 3], results.Select(static result => result.ActivityRank).ToArray());
    }

    private static GamePriorityResult[] Rank(IEnumerable<GamePriorityCandidate> candidates, GamePrioritizationOptions? options = null) =>
        GamePriorityRanker.Rank(candidates, options ?? GamePrioritizationOptions.ActivityDisabled).ToArray();
}
