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

        uint[] appIds = inventory.Libraries
            .SelectMany(static library => library.Apps)
            .Select(static app => app.AppId)
            .Where(static appId => appId != 0)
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

        GameCompatibilityReport report = GameCompatibilityReportComposer.Compose(inventory, priorities, compatibilityResults);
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
            report.Games.Select(row => ProjectGame(row, presentationGames[row.SteamAppId])).ToArray(),
            report.Highlights.Select(ProjectHighlight).ToArray(),
            presentation.Notices.Select(ProjectNotice).ToArray());
    }

    private static GameReportCliGame ProjectGame(GameCompatibilityReportRow row, GameCompatibilityPresentationGame presentation) => new(
        row.SteamAppId,
        row.Name,
        row.ContentPresent,
        row.UserImportance,
        row.OverallRank,
        row.ActivityRank,
        row.ReliablePlaytimeMinutes,
        row.PriorityReasons,
        presentation.CompatibilityStatus,
        presentation.KnowledgeState,
        presentation.HasStaleEvidence,
        row.CompatibilityWarnings,
        row.ProviderOutcomes.Select(static outcome => new GameReportCliProviderOutcome(outcome.Provider, outcome.Outcome)).ToArray(),
        row.Evidence.Select(ProjectEvidence).ToArray(),
        presentation.Notices.Select(ProjectNotice).ToArray());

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
        notice.ProviderIds,
        notice.SourceWarningCodes);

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
