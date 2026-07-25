using System.Text.Json;
using System.Text.Json.Serialization;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Cli;

public static class GameReportCli
{
    public const int SchemaVersion = 1;
    public const string Source = "windows-game-compatibility-report";

    public static JsonSerializerOptions JsonOptions { get; } = CreateJsonOptions();

    public static GameReportCliOutput BuildReport()
    {
        SteamInventory inventory = new WindowsSteamInventoryProvider().Collect();
        IGameCompatibilityProvider provider = CuratedOfflineGameCompatibilityProvider.CreateDefault(new SystemGameCompatibilityClock());
        return BuildReport(inventory, [provider]);
    }

    public static GameReportCliOutput BuildReport(SteamInventory inventory, IReadOnlyList<IGameCompatibilityProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(providers);

        SteamInventory reportInventory = BuildNonzeroAppIdInventoryView(inventory);
        uint[] appIds = reportInventory.Libraries
            .SelectMany(static library => library.Apps)
            .Select(static app => app.AppId)
            .Distinct()
            .Order()
            .ToArray();

        GamePriorityCandidate[] candidates = appIds
            .Select(static appId => new GamePriorityCandidate(appId, GameImportance.Unspecified, null))
            .ToArray();

        IReadOnlyList<GamePriorityResult> priorities = GamePriorityRanker.Rank(candidates, GamePrioritizationOptions.ActivityDisabled);
        GameCompatibilityResult[] compatibilityResults = appIds
            .Select(appId => GameCompatibilityCombiner.Combine(appId, providers.Select(provider => provider.GetCompatibility(new GameCompatibilityRequest(appId)))))
            .ToArray();

        GameCompatibilityReport report = GameCompatibilityReportComposer.Compose(reportInventory, priorities, compatibilityResults);
        GameCompatibilityReportPresentation presentation = GameCompatibilityReportPresentationBuilder.Build(report);
        return Project(report, presentation);
    }

    public static GameReportCliOutput Project(GameCompatibilityReport report, GameCompatibilityReportPresentation presentation)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(presentation);

        Dictionary<uint, GameCompatibilityPresentationGame> presentationGames = presentation.Games.ToDictionary(static game => game.SteamAppId);
        return new GameReportCliOutput(
            SchemaVersion,
            Source,
            report.SourceIdentifier,
            presentation.SourceIdentifier,
            presentation.InventoryState,
            presentation.Coverage,
            presentation.Summary,
            report.Games.OrderBy(static row => row.OverallRank).ThenBy(static row => row.SteamAppId).Select(row => ProjectGame(row, presentationGames[row.SteamAppId])).ToArray(),
            report.Highlights.OrderBy(static highlight => HighlightSortKey(highlight)).ThenBy(static highlight => highlight.SteamAppId).Select(ProjectHighlight).ToArray(),
            presentation.Notices.Select(ProjectNotice).OrderByNotice().ToArray());
    }

    private static SteamInventory BuildNonzeroAppIdInventoryView(SteamInventory inventory) => new(
        inventory.Source,
        inventory.Client,
        inventory.Libraries
            .Select(static library => library with
            {
                Apps = library.Apps
                    .Where(static app => app.AppId != 0)
                    .OrderBy(static app => app.AppId)
                    .ThenBy(static app => app.Name, StringComparer.Ordinal)
                    .ToArray()
            })
            .ToArray(),
        inventory.Warnings);

    private static GameReportCliGame ProjectGame(GameCompatibilityReportRow row, GameCompatibilityPresentationGame presentation) => new(
        row.SteamAppId,
        row.Name,
        row.ContentPresent,
        row.UserImportance,
        row.OverallRank,
        row.ActivityRank,
        row.ReliablePlaytimeMinutes,
        row.PriorityReasons.Order(StringComparer.Ordinal).ToArray(),
        presentation.CompatibilityStatus,
        presentation.KnowledgeState,
        presentation.HasStaleEvidence,
        row.CompatibilityWarnings.Order(StringComparer.Ordinal).ToArray(),
        row.ProviderOutcomes.OrderBy(static outcome => outcome.Provider, StringComparer.Ordinal).ThenBy(static outcome => outcome.Outcome).Select(static outcome => new GameReportCliProviderOutcome(outcome.Provider, outcome.Outcome)).ToArray(),
        row.Evidence.Select(ProjectEvidence).OrderByEvidence().ToArray(),
        presentation.Notices.Select(ProjectNotice).OrderByNotice().ToArray());

    private static GameReportCliEvidence ProjectEvidence(GameCompatibilityEvidence evidence) => new(
        evidence.Status,
        evidence.Scope,
        evidence.Provenance.Provider,
        evidence.Provenance.Source,
        evidence.Provenance.RetrievedAt,
        evidence.Provenance.SourceLastUpdatedAt,
        evidence.Provenance.DatasetVersion,
        evidence.Provenance.Confidence,
        evidence.Provenance.MatchedIdentifier,
        evidence.IsStale);

    private static GameReportCliHighlight ProjectHighlight(GameCompatibilityHighlight highlight) => new(
        highlight.SteamAppId,
        highlight.Name,
        highlight.UserImportance,
        highlight.Kind,
        highlight.CompatibilityStatus);

    private static GameReportCliNotice ProjectNotice(GameCompatibilityPresentationNotice notice) => new(
        notice.Code,
        notice.Severity,
        notice.Scope,
        notice.SteamAppId,
        notice.ProviderIds.Order(StringComparer.Ordinal).ToArray(),
        notice.SourceWarningCodes.Order(StringComparer.Ordinal).ToArray());

    private static int HighlightSortKey(GameCompatibilityHighlight highlight) => highlight.UserImportance == GameImportance.Critical ? 0 : 1;

    private static IEnumerable<GameReportCliEvidence> OrderByEvidence(this IEnumerable<GameReportCliEvidence> evidence) => evidence
        .OrderBy(static item => item.Provider, StringComparer.Ordinal)
        .ThenBy(static item => item.Source, StringComparer.Ordinal)
        .ThenBy(static item => item.MatchedIdentifier, StringComparer.Ordinal)
        .ThenBy(static item => item.Scope)
        .ThenBy(static item => item.RetrievedAt)
        .ThenBy(static item => item.SourceLastUpdatedAt)
        .ThenBy(static item => item.DatasetVersion, StringComparer.Ordinal)
        .ThenBy(static item => item.Confidence)
        .ThenBy(static item => item.Status)
        .ThenBy(static item => item.IsStale);

    private static IEnumerable<GameReportCliNotice> OrderByNotice(this IEnumerable<GameReportCliNotice> notices) => notices
        .OrderBy(static notice => notice.Scope)
        .ThenBy(static notice => notice.Severity)
        .ThenBy(static notice => notice.Code, StringComparer.Ordinal)
        .ThenBy(static notice => notice.SteamAppId)
        .ThenBy(static notice => string.Join("|", notice.ProviderIds), StringComparer.Ordinal)
        .ThenBy(static notice => string.Join("|", notice.SourceWarningCodes), StringComparer.Ordinal);

    private static JsonSerializerOptions CreateJsonOptions()
    {
        JsonSerializerOptions options = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        return options;
    }
}

public sealed record GameReportCliOutput(
    int SchemaVersion,
    string Source,
    string ReportSourceIdentifier,
    string PresentationSourceIdentifier,
    GameCompatibilityInventoryState InventoryState,
    GameCompatibilityCoverage Coverage,
    GameCompatibilityPresentationSummary Summary,
    IReadOnlyList<GameReportCliGame> Games,
    IReadOnlyList<GameReportCliHighlight> Highlights,
    IReadOnlyList<GameReportCliNotice> Notices);

public sealed record GameReportCliGame(
    uint SteamAppId,
    string? Name,
    bool? ContentPresent,
    GameImportance UserImportance,
    int OverallRank,
    int? ActivityRank,
    ulong? ReliablePlaytimeMinutes,
    IReadOnlyList<string> PriorityReasons,
    GameCompatibilityStatus CompatibilityStatus,
    GameCompatibilityKnowledgeState KnowledgeState,
    bool HasStaleEvidence,
    IReadOnlyList<string> CompatibilityWarnings,
    IReadOnlyList<GameReportCliProviderOutcome> ProviderOutcomes,
    IReadOnlyList<GameReportCliEvidence> Evidence,
    IReadOnlyList<GameReportCliNotice> Notices);

public sealed record GameReportCliProviderOutcome(
    string Provider,
    GameCompatibilityProviderOutcome Outcome);

public sealed record GameReportCliEvidence(
    GameCompatibilityStatus Status,
    GameCompatibilityEvidenceScope Scope,
    string Provider,
    string Source,
    DateTimeOffset? RetrievedAt,
    DateTimeOffset? SourceLastUpdatedAt,
    string? DatasetVersion,
    GameCompatibilityConfidence Confidence,
    string MatchedIdentifier,
    bool IsStale);

public sealed record GameReportCliHighlight(
    uint SteamAppId,
    string? Name,
    GameImportance UserImportance,
    GameCompatibilityHighlightKind Kind,
    GameCompatibilityStatus CompatibilityStatus);

public sealed record GameReportCliNotice(
    string Code,
    GameCompatibilityNoticeSeverity Severity,
    GameCompatibilityNoticeScope Scope,
    uint? SteamAppId,
    IReadOnlyList<string> ProviderIds,
    IReadOnlyList<string> SourceWarningCodes);
