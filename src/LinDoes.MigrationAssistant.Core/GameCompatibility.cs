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

public enum GameCompatibilityEvidenceScope
{
    General,
    SinglePlayer,
    Multiplayer,
    AntiCheat,
}

public enum GameCompatibilityConfidence
{
    Low,
    Medium,
    High,
}

public enum GameCompatibilityProviderOutcome
{
    SuccessWithEvidence,
    SuccessNoEvidence,
    ProviderUnavailable,
    MalformedResponse,
    RateLimited,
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
    string? SourceReference,
    DateTimeOffset? RetrievedAt,
    DateTimeOffset? SourceLastUpdatedAt,
    string? DatasetVersion,
    GameCompatibilityConfidence Confidence,
    string MatchedIdentifier);

public sealed record GameCompatibilityEvidence(
    GameCompatibilityStatus Status,
    GameCompatibilityEvidenceScope Scope,
    GameCompatibilityProvenance Provenance,
    string? Summary,
    string? RawStatus,
    string? RawEvidence,
    bool IsStale);

public sealed record GameCompatibilityProviderResult(
    string Provider,
    GameCompatibilityProviderOutcome Outcome,
    IReadOnlyList<GameCompatibilityEvidence> Evidence,
    string? Detail)
{
    public static GameCompatibilityProviderResult Success(string provider, IReadOnlyList<GameCompatibilityEvidence> evidence)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentNullException.ThrowIfNull(evidence);
        return new GameCompatibilityProviderResult(
            provider,
            evidence.Count == 0 ? GameCompatibilityProviderOutcome.SuccessNoEvidence : GameCompatibilityProviderOutcome.SuccessWithEvidence,
            evidence,
            null);
    }

    public static GameCompatibilityProviderResult Failed(string provider, GameCompatibilityProviderOutcome outcome, string? detail)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        if (outcome is GameCompatibilityProviderOutcome.SuccessWithEvidence or GameCompatibilityProviderOutcome.SuccessNoEvidence)
        {
            throw new ArgumentException($"Provider failure outcome must be a failure value, but was '{outcome}'.", nameof(outcome));
        }

        return new GameCompatibilityProviderResult(provider, outcome, Array.Empty<GameCompatibilityEvidence>(), detail);
    }
}

public sealed record GameCompatibilityResult(
    uint SteamAppId,
    GameCompatibilityStatus Status,
    IReadOnlyList<GameCompatibilityEvidence> Evidence,
    IReadOnlyList<GameCompatibilityProviderResult> ProviderOutcomes,
    IReadOnlyList<string> Warnings);

public interface IGameCompatibilityProvider
{
    string Name { get; }

    GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request);
}

public static class GameCompatibilityWarnings
{
    public const string ProviderUnavailable = "game_compat.provider_unavailable";
    public const string MalformedResponse = "game_compat.provider_malformed_response";
    public const string RateLimited = "game_compat.provider_rate_limited";
    public const string AppUnknownToProvider = "game_compat.app_unknown_to_provider";
    public const string ConflictingEvidence = "game_compat.conflicting_evidence";
    public const string StaleCachedData = "game_compat.stale_cached_data";
    public const string AllProvidersUnavailable = "game_compat.all_providers_unavailable";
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
            .Where(static result => result.Outcome == GameCompatibilityProviderOutcome.SuccessWithEvidence)
            .SelectMany(static result => result.Evidence)
            .OrderBy(static item => item.Provenance.Provider, StringComparer.Ordinal)
            .ThenBy(static item => item.Provenance.Source, StringComparer.Ordinal)
            .ThenBy(static item => item.Provenance.MatchedIdentifier, StringComparer.Ordinal)
            .ThenBy(static item => item.Scope)
            .ThenBy(static item => item.RawStatus, StringComparer.Ordinal)
            .ToList();

        GameCompatibilityStatus status = ResolveStatus(evidence);
        string[] warnings = BuildWarnings(orderedResults, evidence, status);

        return new GameCompatibilityResult(steamAppId, status, evidence, orderedResults, warnings);
    }

    private static GameCompatibilityStatus ResolveStatus(IReadOnlyCollection<GameCompatibilityEvidence> evidence)
    {
        if (evidence.Count == 0)
        {
            return GameCompatibilityStatus.Unknown;
        }

        if (HasSameScopeConflict(evidence))
        {
            return GameCompatibilityStatus.ConflictingEvidence;
        }

        bool hasGeneralIncompatible = evidence.Any(static item => item.Scope == GameCompatibilityEvidenceScope.General && item.Status == GameCompatibilityStatus.Incompatible);
        if (hasGeneralIncompatible)
        {
            return GameCompatibilityStatus.Incompatible;
        }

        bool hasPositiveGeneral = evidence.Any(static item => item.Scope == GameCompatibilityEvidenceScope.General && item.Status == GameCompatibilityStatus.BroadlyCompatible);
        bool hasLimitation = evidence.Any(static item => item.Status == GameCompatibilityStatus.CompatibleWithLimitations || item.Status == GameCompatibilityStatus.MultiplayerBlocked);
        if (hasPositiveGeneral && hasLimitation)
        {
            return GameCompatibilityStatus.CompatibleWithLimitations;
        }

        HashSet<GameCompatibilityStatus> statuses = evidence.Select(static item => item.Status).ToHashSet();
        statuses.Remove(GameCompatibilityStatus.Unknown);

        if (statuses.Count == 0)
        {
            return GameCompatibilityStatus.Unknown;
        }

        if (statuses.Count > 1)
        {
            return GameCompatibilityStatus.ConflictingEvidence;
        }

        return statuses.Single();
    }

    private static bool HasSameScopeConflict(IEnumerable<GameCompatibilityEvidence> evidence) => evidence
        .Where(static item => item.Status != GameCompatibilityStatus.Unknown)
        .GroupBy(static item => item.Scope)
        .Any(static group =>
        {
            HashSet<GameCompatibilityStatus> scopedStatuses = group.Select(static item => item.Status).ToHashSet();
            return scopedStatuses.Contains(GameCompatibilityStatus.ConflictingEvidence)
                || (scopedStatuses.Contains(GameCompatibilityStatus.Incompatible)
                    && (scopedStatuses.Contains(GameCompatibilityStatus.BroadlyCompatible)
                        || scopedStatuses.Contains(GameCompatibilityStatus.CompatibleWithLimitations)));
        });

    private static string[] BuildWarnings(
        IReadOnlyCollection<GameCompatibilityProviderResult> providerResults,
        IReadOnlyCollection<GameCompatibilityEvidence> evidence,
        GameCompatibilityStatus status)
    {
        SortedSet<string> warnings = new(StringComparer.Ordinal);

        foreach (GameCompatibilityProviderResult providerResult in providerResults)
        {
            switch (providerResult.Outcome)
            {
                case GameCompatibilityProviderOutcome.SuccessNoEvidence:
                    warnings.Add(GameCompatibilityWarnings.AppUnknownToProvider);
                    break;
                case GameCompatibilityProviderOutcome.ProviderUnavailable:
                    warnings.Add(GameCompatibilityWarnings.ProviderUnavailable);
                    break;
                case GameCompatibilityProviderOutcome.MalformedResponse:
                    warnings.Add(GameCompatibilityWarnings.MalformedResponse);
                    break;
                case GameCompatibilityProviderOutcome.RateLimited:
                    warnings.Add(GameCompatibilityWarnings.RateLimited);
                    break;
            }
        }

        if (providerResults.Count > 0 && providerResults.All(static result => result.Outcome == GameCompatibilityProviderOutcome.ProviderUnavailable))
        {
            warnings.Add(GameCompatibilityWarnings.AllProvidersUnavailable);
        }

        if (evidence.Any(static item => item.IsStale))
        {
            warnings.Add(GameCompatibilityWarnings.StaleCachedData);
        }

        if (status == GameCompatibilityStatus.ConflictingEvidence)
        {
            warnings.Add(GameCompatibilityWarnings.ConflictingEvidence);
        }

        return warnings.ToArray();
    }
}
