namespace LinDoes.MigrationAssistant.Core;

public sealed record GameCompatibilityReportPresentation(
    string SourceIdentifier,
    GameCompatibilityInventoryState InventoryState,
    GameCompatibilityCoverage Coverage,
    GameCompatibilityPresentationSummary Summary,
    IReadOnlyList<GameCompatibilityPresentationGame> Games,
    IReadOnlyList<GameCompatibilityPresentationNotice> Notices);

public sealed record GameCompatibilityPresentationGame(
    uint SteamAppId,
    string? Name,
    int OverallRank,
    GameCompatibilityStatus CompatibilityStatus,
    GameCompatibilityKnowledgeState KnowledgeState,
    bool HasStaleEvidence,
    IReadOnlyList<GameCompatibilityPresentationNotice> Notices);

public sealed record GameCompatibilityPresentationSummary(
    int TotalGames,
    int KnownCompatibilityGames,
    int UnknownCompatibilityGames,
    int ImportantAttentionItems,
    int GamesWithStaleEvidence,
    int GamesWithUnavailableSources,
    int GamesWithDegradedSources);

public sealed record GameCompatibilityPresentationNotice(
    string Code,
    GameCompatibilityNoticeSeverity Severity,
    GameCompatibilityNoticeScope Scope,
    uint? SteamAppId,
    IReadOnlyList<string> ProviderIds,
    IReadOnlyList<string> SourceWarningCodes);

public enum GameCompatibilityInventoryState
{
    Available,
    SteamNotDetected,
    NoGamesReported,
    Incomplete,
}

public enum GameCompatibilityCoverage
{
    NotApplicable,
    None,
    Partial,
    Complete,
}

public enum GameCompatibilityKnowledgeState
{
    Known,
    InconclusiveEvidence,
    NoEvidence,
    NotEvaluated,
    SourcesUnavailable,
    SourcesDegraded,
}

public enum GameCompatibilityNoticeSeverity
{
    Info,
    Warning,
    Error,
}

public enum GameCompatibilityNoticeScope
{
    Report,
    Inventory,
    Game,
    Provider,
}

public static class GameCompatibilityPresentationNoticeCodes
{
    public const string SteamNotDetected = "steam-not-detected";
    public const string NoGamesReported = "no-games-reported";
    public const string InventoryIncomplete = "inventory-incomplete";
    public const string CompatibilityNotEvaluated = "compatibility-not-evaluated";
    public const string NoCompatibilityEvidence = "no-compatibility-evidence";
    public const string SourcesDegraded = "sources-degraded";
    public const string SourcesUnavailable = "sources-unavailable";
    public const string ProviderUnavailable = "provider-unavailable";
    public const string MalformedResponse = "malformed-response";
    public const string RateLimited = "rate-limited";
    public const string StaleEvidence = "stale-evidence";
    public const string UnknownSourceWarning = "unknown-source-warning";
}

public static class GameCompatibilityReportPresentationBuilder
{
    public const string SourceIdentifier = "lindoes-game-compatibility-presentation";

    private static readonly string[] IncompleteSteamWarnings =
    [
        "steam.library_metadata_incomplete",
        "steam.library_scan_incomplete",
        "steam.manifest_scan_incomplete",
    ];

    private static readonly string[] KnownSteamWarnings =
    [
        "steam.client_not_found",
        "steam.no_apps_reported",
        "steam.library_metadata_incomplete",
        "steam.library_scan_incomplete",
        "steam.manifest_scan_incomplete",
    ];

    private static readonly string[] KnownCompatibilityWarnings =
    [
        GameCompatibilityWarnings.ProviderUnavailable,
        GameCompatibilityWarnings.MalformedResponse,
        GameCompatibilityWarnings.RateLimited,
        GameCompatibilityWarnings.AppUnknownToProvider,
        GameCompatibilityWarnings.ConflictingEvidence,
        GameCompatibilityWarnings.StaleCachedData,
        GameCompatibilityWarnings.AllProvidersUnavailable,
    ];

    public static GameCompatibilityReportPresentation Build(GameCompatibilityReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        GameCompatibilityReportRow[] rows = report.Games.ToArray();
        ValidateReportShape(rows, report.Highlights);

        string[] steamWarnings = report.SteamInventoryWarnings.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        GameCompatibilityPresentationGame[] games = rows
            .OrderBy(static row => row.OverallRank)
            .ThenBy(static row => row.SteamAppId)
            .Select(BuildGame)
            .ToArray();

        GameCompatibilityPresentationNotice[] notices = BuildReportNotices(steamWarnings, games, rows.Length).ToArray();
        return new GameCompatibilityReportPresentation(
            SourceIdentifier,
            ResolveInventoryState(rows.Length, steamWarnings),
            ResolveCoverage(rows),
            BuildSummary(rows, report.Highlights, games),
            games,
            notices);
    }

    private static void ValidateReportShape(IReadOnlyList<GameCompatibilityReportRow> rows, IReadOnlyList<GameCompatibilityHighlight> highlights)
    {
        uint? duplicateAppId = rows.GroupBy(static row => row.SteamAppId).Where(static group => group.Count() > 1).Select(static group => (uint?)group.Key).FirstOrDefault();
        if (duplicateAppId is not null)
        {
            throw new InvalidOperationException($"Duplicate game compatibility report row for Steam App ID '{duplicateAppId}'.");
        }

        HashSet<uint> appIds = rows.Select(static row => row.SteamAppId).ToHashSet();
        uint? missingHighlightAppId = highlights.Select(static highlight => highlight.SteamAppId).Where(appId => !appIds.Contains(appId)).Order().Select(static appId => (uint?)appId).FirstOrDefault();
        if (missingHighlightAppId is not null)
        {
            throw new InvalidOperationException($"Game compatibility report highlight references Steam App ID '{missingHighlightAppId}' absent from report games.");
        }
    }

    private static GameCompatibilityInventoryState ResolveInventoryState(int gameCount, IReadOnlyCollection<string> steamWarnings)
    {
        if (steamWarnings.Any(IncompleteSteamWarnings.Contains)) return GameCompatibilityInventoryState.Incomplete;
        if (steamWarnings.Contains("steam.client_not_found")) return GameCompatibilityInventoryState.SteamNotDetected;
        if (gameCount == 0 && steamWarnings.Contains("steam.no_apps_reported")) return GameCompatibilityInventoryState.NoGamesReported;
        return GameCompatibilityInventoryState.Available;
    }

    private static GameCompatibilityCoverage ResolveCoverage(IReadOnlyCollection<GameCompatibilityReportRow> rows)
    {
        if (rows.Count == 0) return GameCompatibilityCoverage.NotApplicable;
        int known = rows.Count(static row => row.CompatibilityStatus != GameCompatibilityStatus.Unknown);
        if (known == 0) return GameCompatibilityCoverage.None;
        return known == rows.Count ? GameCompatibilityCoverage.Complete : GameCompatibilityCoverage.Partial;
    }

    private static GameCompatibilityPresentationGame BuildGame(GameCompatibilityReportRow row)
    {
        GameCompatibilityKnowledgeState state = ResolveKnowledgeState(row);
        return new GameCompatibilityPresentationGame(
            row.SteamAppId,
            row.Name,
            row.OverallRank,
            row.CompatibilityStatus,
            state,
            row.Evidence.Any(static evidence => evidence.IsStale),
            BuildGameNotices(row, state).ToArray());
    }

    private static GameCompatibilityKnowledgeState ResolveKnowledgeState(GameCompatibilityReportRow row)
    {
        if (row.CompatibilityStatus != GameCompatibilityStatus.Unknown) return GameCompatibilityKnowledgeState.Known;
        if (row.Evidence.Count > 0) return GameCompatibilityKnowledgeState.InconclusiveEvidence;
        if (row.ProviderOutcomes.Count == 0) return GameCompatibilityKnowledgeState.NotEvaluated;
        bool hasNoEvidence = row.ProviderOutcomes.Any(static outcome => outcome.Outcome == GameCompatibilityProviderOutcome.SuccessNoEvidence);
        bool hasTechnicalFailure = row.ProviderOutcomes.Any(static outcome => IsTechnicalFailure(outcome.Outcome));
        if (hasNoEvidence && hasTechnicalFailure) return GameCompatibilityKnowledgeState.SourcesDegraded;
        if (hasTechnicalFailure && row.ProviderOutcomes.All(static outcome => IsTechnicalFailure(outcome.Outcome))) return GameCompatibilityKnowledgeState.SourcesUnavailable;
        if (hasNoEvidence && row.ProviderOutcomes.All(static outcome => outcome.Outcome == GameCompatibilityProviderOutcome.SuccessNoEvidence)) return GameCompatibilityKnowledgeState.NoEvidence;
        return GameCompatibilityKnowledgeState.NotEvaluated;
    }

    private static IEnumerable<GameCompatibilityPresentationNotice> BuildGameNotices(GameCompatibilityReportRow row, GameCompatibilityKnowledgeState state)
    {
        List<GameCompatibilityPresentationNotice> notices = [];
        if (state == GameCompatibilityKnowledgeState.NotEvaluated) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.CompatibilityNotEvaluated, GameCompatibilityNoticeSeverity.Info, GameCompatibilityNoticeScope.Game, row.SteamAppId));
        if (state == GameCompatibilityKnowledgeState.NoEvidence) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.NoCompatibilityEvidence, GameCompatibilityNoticeSeverity.Info, GameCompatibilityNoticeScope.Game, row.SteamAppId));
        if (state == GameCompatibilityKnowledgeState.SourcesUnavailable) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.SourcesUnavailable, GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Game, row.SteamAppId, TechnicalProviderIds(row), TechnicalWarningCodes(row)));
        if (HasDegradedSources(row, state)) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.SourcesDegraded, GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Game, row.SteamAppId, TechnicalProviderIds(row), TechnicalWarningCodes(row)));
        foreach (GameCompatibilityProviderOutcome outcome in row.ProviderOutcomes.Select(static item => item.Outcome).Where(IsTechnicalFailure).Distinct().Order())
        {
            notices.Add(Notice(ProviderNoticeCode(outcome), GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Provider, row.SteamAppId, TechnicalProviderIds(row, outcome), [ProviderWarningCode(outcome)]));
        }
        if (row.Evidence.Any(static evidence => evidence.IsStale)) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.StaleEvidence, GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Game, row.SteamAppId, row.Evidence.Where(static evidence => evidence.IsStale).Select(static evidence => evidence.Provenance.Provider), [GameCompatibilityWarnings.StaleCachedData]));
        foreach (string unknown in UnknownWarnings(row.CompatibilityWarnings, KnownCompatibilityWarnings)) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.UnknownSourceWarning, GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Game, row.SteamAppId, [], [unknown]));
        return notices.OrderByNotice();
    }

    private static IEnumerable<GameCompatibilityPresentationNotice> BuildReportNotices(IReadOnlyCollection<string> steamWarnings, IReadOnlyList<GameCompatibilityPresentationGame> games, int gameCount)
    {
        List<GameCompatibilityPresentationNotice> notices = [];
        GameCompatibilityInventoryState inventoryState = ResolveInventoryState(gameCount, steamWarnings);
        if (inventoryState == GameCompatibilityInventoryState.SteamNotDetected) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.SteamNotDetected, GameCompatibilityNoticeSeverity.Info, GameCompatibilityNoticeScope.Inventory, null, [], ["steam.client_not_found"]));
        if (inventoryState == GameCompatibilityInventoryState.NoGamesReported) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.NoGamesReported, GameCompatibilityNoticeSeverity.Info, GameCompatibilityNoticeScope.Inventory, null, [], ["steam.no_apps_reported"]));
        if (inventoryState == GameCompatibilityInventoryState.Incomplete) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.InventoryIncomplete, GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Inventory, null, [], steamWarnings.Where(IncompleteSteamWarnings.Contains)));
        foreach (string unknown in UnknownWarnings(steamWarnings, KnownSteamWarnings)) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.UnknownSourceWarning, GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Inventory, null, [], [unknown]));
        if (games.Count > 0 && games.All(static game => game.KnowledgeState == GameCompatibilityKnowledgeState.SourcesUnavailable)) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.SourcesUnavailable, GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Report));
        else if (games.Any(HasDegradedOrUnavailableSources)) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.SourcesDegraded, GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Report));
        if (games.Any(static game => game.Notices.Any(static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.StaleEvidence))) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.StaleEvidence, GameCompatibilityNoticeSeverity.Warning, GameCompatibilityNoticeScope.Report));
        if (games.Count > 0 && games.All(static game => game.KnowledgeState == GameCompatibilityKnowledgeState.NotEvaluated)) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.CompatibilityNotEvaluated, GameCompatibilityNoticeSeverity.Info, GameCompatibilityNoticeScope.Report));
        if (games.Count > 0 && games.All(static game => game.KnowledgeState == GameCompatibilityKnowledgeState.NoEvidence)) notices.Add(Notice(GameCompatibilityPresentationNoticeCodes.NoCompatibilityEvidence, GameCompatibilityNoticeSeverity.Info, GameCompatibilityNoticeScope.Report));
        return notices.OrderByNotice();
    }

    private static GameCompatibilityPresentationSummary BuildSummary(IReadOnlyCollection<GameCompatibilityReportRow> rows, IReadOnlyCollection<GameCompatibilityHighlight> highlights, IReadOnlyCollection<GameCompatibilityPresentationGame> games) => new(
        rows.Count,
        rows.Count(static row => row.CompatibilityStatus != GameCompatibilityStatus.Unknown),
        rows.Count(static row => row.CompatibilityStatus == GameCompatibilityStatus.Unknown),
        highlights.Select(static highlight => highlight.SteamAppId).Distinct().Count(),
        games.Count(static game => game.HasStaleEvidence),
        games.Count(static game => game.KnowledgeState == GameCompatibilityKnowledgeState.SourcesUnavailable),
        games.Count(static game => game.Notices.Any(static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.SourcesDegraded)));

    private static bool HasDegradedOrUnavailableSources(GameCompatibilityPresentationGame game) => game.KnowledgeState is GameCompatibilityKnowledgeState.SourcesUnavailable or GameCompatibilityKnowledgeState.SourcesDegraded || game.Notices.Any(static notice => notice.Code == GameCompatibilityPresentationNoticeCodes.SourcesDegraded);

    private static bool HasDegradedSources(GameCompatibilityReportRow row, GameCompatibilityKnowledgeState state) => row.ProviderOutcomes.Any(static outcome => IsTechnicalFailure(outcome.Outcome))
        && (state == GameCompatibilityKnowledgeState.SourcesDegraded
            || row.CompatibilityStatus != GameCompatibilityStatus.Unknown
            || row.Evidence.Count > 0
            || row.ProviderOutcomes.Any(static outcome => outcome.Outcome is GameCompatibilityProviderOutcome.SuccessWithEvidence or GameCompatibilityProviderOutcome.SuccessNoEvidence));

    private static bool IsTechnicalFailure(GameCompatibilityProviderOutcome outcome) => outcome is GameCompatibilityProviderOutcome.ProviderUnavailable or GameCompatibilityProviderOutcome.MalformedResponse or GameCompatibilityProviderOutcome.RateLimited;
    private static string ProviderNoticeCode(GameCompatibilityProviderOutcome outcome) => outcome switch { GameCompatibilityProviderOutcome.ProviderUnavailable => GameCompatibilityPresentationNoticeCodes.ProviderUnavailable, GameCompatibilityProviderOutcome.MalformedResponse => GameCompatibilityPresentationNoticeCodes.MalformedResponse, GameCompatibilityProviderOutcome.RateLimited => GameCompatibilityPresentationNoticeCodes.RateLimited, _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Provider outcome is not a technical failure.") };
    private static string ProviderWarningCode(GameCompatibilityProviderOutcome outcome) => outcome switch { GameCompatibilityProviderOutcome.ProviderUnavailable => GameCompatibilityWarnings.ProviderUnavailable, GameCompatibilityProviderOutcome.MalformedResponse => GameCompatibilityWarnings.MalformedResponse, GameCompatibilityProviderOutcome.RateLimited => GameCompatibilityWarnings.RateLimited, _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Provider outcome is not a technical failure.") };
    private static string[] TechnicalProviderIds(GameCompatibilityReportRow row) => TechnicalProviderIds(row, null);
    private static string[] TechnicalProviderIds(GameCompatibilityReportRow row, GameCompatibilityProviderOutcome? outcome) => row.ProviderOutcomes.Where(item => outcome is null ? IsTechnicalFailure(item.Outcome) : item.Outcome == outcome).Select(static item => item.Provider).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
    private static string[] TechnicalWarningCodes(GameCompatibilityReportRow row) => row.ProviderOutcomes.Where(static item => IsTechnicalFailure(item.Outcome)).Select(static item => ProviderWarningCode(item.Outcome)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
    private static IEnumerable<string> UnknownWarnings(IEnumerable<string> warnings, IEnumerable<string> knownWarnings) => warnings.Except(knownWarnings, StringComparer.Ordinal).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
    private static GameCompatibilityPresentationNotice Notice(string code, GameCompatibilityNoticeSeverity severity, GameCompatibilityNoticeScope scope, uint? steamAppId = null, IEnumerable<string>? providerIds = null, IEnumerable<string>? sourceWarningCodes = null) => new(code, severity, scope, steamAppId, (providerIds ?? []).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(), (sourceWarningCodes ?? []).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray());
    private static IEnumerable<GameCompatibilityPresentationNotice> OrderByNotice(this IEnumerable<GameCompatibilityPresentationNotice> notices) => notices.Distinct().OrderBy(static notice => notice.Scope).ThenBy(static notice => notice.Severity).ThenBy(static notice => notice.Code, StringComparer.Ordinal).ThenBy(static notice => notice.SteamAppId).ThenBy(static notice => string.Join("|", notice.ProviderIds), StringComparer.Ordinal).ThenBy(static notice => string.Join("|", notice.SourceWarningCodes), StringComparer.Ordinal);
}
