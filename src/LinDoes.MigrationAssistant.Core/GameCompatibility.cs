namespace LinDoes.MigrationAssistant.Core;

public enum GameCompatibilityStatus
{
    BroadlyCompatible,
    CompatibleWithLimitations,
    Unknown,
    Incompatible,
    MultiplayerBlocked,
    ConflictingEvidence,
}

public enum GameCompatibilityConfidence
{
    Low,
    Medium,
    High,
}

public sealed record GameCompatibilityRequest(uint SteamAppId)
{
    public static GameCompatibilityRequest FromSteamApp(SteamAppInventory app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return new GameCompatibilityRequest(app.AppId);
    }
}

public sealed record GameCompatibilityProvenance(
    string Provider,
    string Source,
    DateOnly LastVerified,
    GameCompatibilityConfidence Confidence,
    string MatchedIdentifier);

public sealed record GameCompatibilityEvidence(
    GameCompatibilityStatus Status,
    GameCompatibilityProvenance Provenance,
    string? Summary,
    string? RawStatus,
    string? RawEvidence);

public sealed record GameCompatibilityProviderResult(
    string Provider,
    bool Available,
    IReadOnlyList<GameCompatibilityEvidence> Evidence,
    string? FailureReason)
{
    public static GameCompatibilityProviderResult AvailableResult(string provider, IReadOnlyList<GameCompatibilityEvidence> evidence)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentNullException.ThrowIfNull(evidence);
        return new GameCompatibilityProviderResult(provider, true, evidence, null);
    }

    public static GameCompatibilityProviderResult Unavailable(string provider, string failureReason)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(failureReason);
        return new GameCompatibilityProviderResult(provider, false, Array.Empty<GameCompatibilityEvidence>(), failureReason);
    }
}

public sealed record GameCompatibilityResult(
    uint SteamAppId,
    GameCompatibilityStatus Status,
    IReadOnlyList<GameCompatibilityEvidence> Evidence,
    IReadOnlyList<string> UnavailableProviders);

public interface IGameCompatibilityProvider
{
    string Name { get; }

    GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request);
}

public static class GameCompatibilityCombiner
{
    public static GameCompatibilityResult Combine(uint steamAppId, IEnumerable<GameCompatibilityProviderResult> providerResults)
    {
        ArgumentNullException.ThrowIfNull(providerResults);

        GameCompatibilityProviderResult[] orderedResults = providerResults
            .OrderBy(static result => result.Provider, StringComparer.Ordinal)
            .ToArray();

        List<GameCompatibilityEvidence> evidence = orderedResults
            .Where(static result => result.Available)
            .SelectMany(static result => result.Evidence)
            .OrderBy(static item => item.Provenance.Provider, StringComparer.Ordinal)
            .ThenBy(static item => item.Provenance.Source, StringComparer.Ordinal)
            .ThenBy(static item => item.Provenance.MatchedIdentifier, StringComparer.Ordinal)
            .ThenBy(static item => item.RawStatus, StringComparer.Ordinal)
            .ToList();

        string[] unavailableProviders = orderedResults
            .Where(static result => !result.Available)
            .Select(static result => result.Provider)
            .ToArray();

        return new GameCompatibilityResult(steamAppId, ResolveStatus(evidence), evidence, unavailableProviders);
    }

    private static GameCompatibilityStatus ResolveStatus(IReadOnlyCollection<GameCompatibilityEvidence> evidence)
    {
        if (evidence.Count == 0)
        {
            return GameCompatibilityStatus.Unknown;
        }

        HashSet<GameCompatibilityStatus> statuses = evidence.Select(static item => item.Status).ToHashSet();
        statuses.Remove(GameCompatibilityStatus.Unknown);

        if (statuses.Count == 0)
        {
            return GameCompatibilityStatus.Unknown;
        }

        if (statuses.Contains(GameCompatibilityStatus.MultiplayerBlocked))
        {
            return statuses.Count == 1 ? GameCompatibilityStatus.MultiplayerBlocked : GameCompatibilityStatus.ConflictingEvidence;
        }

        if (statuses.Contains(GameCompatibilityStatus.Incompatible))
        {
            return statuses.Count == 1 ? GameCompatibilityStatus.Incompatible : GameCompatibilityStatus.ConflictingEvidence;
        }

        if (statuses.Count > 1)
        {
            return GameCompatibilityStatus.ConflictingEvidence;
        }

        return statuses.Single();
    }
}
