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
            .ThenBy(static item => item.Provenance.SourceReference, StringComparer.Ordinal)
            .ThenBy(static item => item.Provenance.RetrievedAt)
            .ThenBy(static item => item.Provenance.SourceLastUpdatedAt)
            .ThenBy(static item => item.Provenance.DatasetVersion, StringComparer.Ordinal)
            .ThenBy(static item => item.Provenance.Confidence)
            .ThenBy(static item => item.Summary, StringComparer.Ordinal)
            .ThenBy(static item => item.RawEvidence, StringComparer.Ordinal)
            .ThenBy(static item => item.IsStale)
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

        if (HasHighConfidenceBlockerOverOnlyLowConfidencePositiveEvidence(evidence))
        {
            return GameCompatibilityStatus.Incompatible;
        }

        if (HasUnresolvedSameScopeConflict(evidence))
        {
            return GameCompatibilityStatus.ConflictingEvidence;
        }

        bool hasGeneralIncompatible = evidence.Any(static item => item.Scope == GameCompatibilityEvidenceScope.General && item.Status == GameCompatibilityStatus.Incompatible);
        if (hasGeneralIncompatible)
        {
            return GameCompatibilityStatus.Incompatible;
        }

        bool hasCompatibleEvidence = evidence.Any(static item => item.Status is GameCompatibilityStatus.BroadlyCompatible or GameCompatibilityStatus.CompatibleWithLimitations);
        bool hasScopedBlocker = evidence.Any(static item => item.Status == GameCompatibilityStatus.MultiplayerBlocked);
        if (hasCompatibleEvidence && hasScopedBlocker)
        {
            return GameCompatibilityStatus.CompatibleWithLimitations;
        }

        if (evidence.Any(static item => item.Status == GameCompatibilityStatus.CompatibleWithLimitations))
        {
            return GameCompatibilityStatus.CompatibleWithLimitations;
        }

        if (evidence.Any(static item => item.Status == GameCompatibilityStatus.Incompatible))
        {
            return GameCompatibilityStatus.Incompatible;
        }

        if (hasScopedBlocker)
        {
            return GameCompatibilityStatus.MultiplayerBlocked;
        }

        if (evidence.Any(static item => item.Status == GameCompatibilityStatus.BroadlyCompatible))
        {
            return GameCompatibilityStatus.BroadlyCompatible;
        }

        return GameCompatibilityStatus.Unknown;
    }

    private static bool HasHighConfidenceBlockerOverOnlyLowConfidencePositiveEvidence(IEnumerable<GameCompatibilityEvidence> evidence) => evidence
        .Where(static item => item.Status != GameCompatibilityStatus.Unknown)
        .GroupBy(static item => item.Scope)
        .Any(static group =>
        {
            bool hasHighConfidenceBlocker = group.Any(static item => item.Status == GameCompatibilityStatus.Incompatible && item.Provenance.Confidence == GameCompatibilityConfidence.High);
            if (!hasHighConfidenceBlocker)
            {
                return false;
            }

            GameCompatibilityEvidence[] positiveEvidence = group
                .Where(static item => item.Status is GameCompatibilityStatus.BroadlyCompatible or GameCompatibilityStatus.CompatibleWithLimitations)
                .ToArray();

            return positiveEvidence.Length > 0 && positiveEvidence.All(static item => item.Provenance.Confidence == GameCompatibilityConfidence.Low);
        });

    private static bool HasUnresolvedSameScopeConflict(IEnumerable<GameCompatibilityEvidence> evidence) => evidence
        .Where(static item => item.Status != GameCompatibilityStatus.Unknown)
        .GroupBy(static item => item.Scope)
        .Any(static group =>
        {
            HashSet<GameCompatibilityStatus> scopedStatuses = group.Select(static item => item.Status).ToHashSet();
            return scopedStatuses.Contains(GameCompatibilityStatus.ConflictingEvidence)
                || (!HasHighConfidenceBlockerOverOnlyLowConfidencePositiveEvidence(group)
                    && scopedStatuses.Contains(GameCompatibilityStatus.Incompatible)
                    && (scopedStatuses.Contains(GameCompatibilityStatus.BroadlyCompatible)
                        || scopedStatuses.Contains(GameCompatibilityStatus.CompatibleWithLimitations)));
        });

    private static bool HasSameScopeContradictoryEvidence(IEnumerable<GameCompatibilityEvidence> evidence) => evidence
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

    private static bool IsTechnicalFailure(GameCompatibilityProviderOutcome outcome) => outcome is
        GameCompatibilityProviderOutcome.ProviderUnavailable or
        GameCompatibilityProviderOutcome.MalformedResponse or
        GameCompatibilityProviderOutcome.RateLimited;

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

        if (providerResults.Count > 0 && providerResults.All(static result => IsTechnicalFailure(result.Outcome)))
        {
            warnings.Add(GameCompatibilityWarnings.AllProvidersUnavailable);
        }

        if (evidence.Any(static item => item.IsStale))
        {
            warnings.Add(GameCompatibilityWarnings.StaleCachedData);
        }

        if (HasSameScopeContradictoryEvidence(evidence))
        {
            warnings.Add(GameCompatibilityWarnings.ConflictingEvidence);
        }

        return warnings.ToArray();
    }
}
