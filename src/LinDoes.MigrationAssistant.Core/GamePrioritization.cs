namespace LinDoes.MigrationAssistant.Core;

public enum GameImportance
{
    Unspecified = 0,
    Important = 1,
    Critical = 2,
}

public sealed record GamePrioritizationOptions(bool UseActivityData)
{
    public static GamePrioritizationOptions ActivityDisabled { get; } = new(false);

    public static GamePrioritizationOptions ActivityEnabled { get; } = new(true);
}

public sealed record GamePriorityCandidate(
    uint SteamAppId,
    GameImportance UserImportance = GameImportance.Unspecified,
    ulong? ReliablePlaytimeMinutes = null);

public sealed record GamePriorityResult(
    uint SteamAppId,
    GameImportance UserImportance,
    int OverallRank,
    int? ActivityRank,
    ulong? ReliablePlaytimeMinutes,
    IReadOnlyList<string> Reasons);

public static class GamePriorityReasons
{
    public const string UserCritical = "user_critical";
    public const string UserImportant = "user_important";
    public const string ActivityPlaytime = "activity_playtime";
}

public static class GamePriorityRanker
{
    // Overall ordering is intentionally tuple-based and deterministic:
    // user importance descending, then permitted reliable playtime descending, then Steam App ID ascending.
    // Activity rank is calculated on a separate axis from known permitted playtime only.
    public static IReadOnlyList<GamePriorityResult> Rank(
        IEnumerable<GamePriorityCandidate> candidates,
        GamePrioritizationOptions options)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(options);

        GamePriorityCandidate[] materializedCandidates = candidates.ToArray();
        ValidateCandidates(materializedCandidates);

        Dictionary<uint, int> activityRanks = options.UseActivityData
            ? BuildActivityRanks(materializedCandidates)
            : [];

        return materializedCandidates
            .OrderByDescending(static candidate => candidate.UserImportance)
            .ThenByDescending(candidate => options.UseActivityData ? candidate.ReliablePlaytimeMinutes : null)
            .ThenBy(static candidate => candidate.SteamAppId)
            .Select((candidate, index) =>
            {
                int? activityRank = activityRanks.TryGetValue(candidate.SteamAppId, out int rank) ? rank : null;
                return new GamePriorityResult(
                    candidate.SteamAppId,
                    candidate.UserImportance,
                    index + 1,
                    activityRank,
                    options.UseActivityData ? candidate.ReliablePlaytimeMinutes : null,
                    BuildReasons(candidate, options));
            })
            .ToArray();
    }

    private static void ValidateCandidates(IEnumerable<GamePriorityCandidate> candidates)
    {
        foreach (GamePriorityCandidate candidate in candidates)
        {
            if (candidate.SteamAppId == 0)
            {
                throw new ArgumentException("Game priority candidates must use nonzero Steam App IDs.", nameof(candidates));
            }

            if (!Enum.IsDefined(candidate.UserImportance))
            {
                throw new ArgumentOutOfRangeException(nameof(candidates), candidate.UserImportance, $"Game priority candidate for Steam App ID '{candidate.SteamAppId}' has unsupported importance value '{candidate.UserImportance}'.");
            }
        }

        uint? duplicateAppId = candidates
            .GroupBy(static candidate => candidate.SteamAppId)
            .Where(static group => group.Count() > 1)
            .Select(static group => (uint?)group.Key)
            .FirstOrDefault();

        if (duplicateAppId is not null)
        {
            throw new InvalidOperationException($"Duplicate Steam App ID '{duplicateAppId}' in game priority candidates; duplicate inputs must be resolved by the caller.");
        }
    }

    private static Dictionary<uint, int> BuildActivityRanks(IEnumerable<GamePriorityCandidate> candidates) => candidates
        .Where(static candidate => candidate.ReliablePlaytimeMinutes.HasValue)
        .OrderByDescending(static candidate => candidate.ReliablePlaytimeMinutes!.Value)
        .ThenBy(static candidate => candidate.SteamAppId)
        .Select((candidate, index) => new { candidate.SteamAppId, Rank = index + 1 })
        .ToDictionary(static item => item.SteamAppId, static item => item.Rank);

    private static IReadOnlyList<string> BuildReasons(GamePriorityCandidate candidate, GamePrioritizationOptions options)
    {
        List<string> reasons = [];

        if (candidate.UserImportance == GameImportance.Critical)
        {
            reasons.Add(GamePriorityReasons.UserCritical);
        }
        else if (candidate.UserImportance == GameImportance.Important)
        {
            reasons.Add(GamePriorityReasons.UserImportant);
        }

        if (options.UseActivityData && candidate.ReliablePlaytimeMinutes.HasValue)
        {
            reasons.Add(GamePriorityReasons.ActivityPlaytime);
        }

        return reasons;
    }
}
