namespace LinDoes.MigrationAssistant.Core;

public sealed record GameCompatibilityReport(
    string SourceIdentifier,
    IReadOnlyList<GameCompatibilityReportRow> Games,
    IReadOnlyList<GameCompatibilityHighlight> Highlights,
    IReadOnlyList<string> SteamInventoryWarnings);

public sealed record GameCompatibilityReportRow(
    uint SteamAppId,
    string? Name,
    ulong? SizeOnDiskBytes,
    bool? ContentPresent,
    GameImportance UserImportance,
    int OverallRank,
    int? ActivityRank,
    ulong? ReliablePlaytimeMinutes,
    IReadOnlyList<string> PriorityReasons,
    GameCompatibilityStatus CompatibilityStatus,
    IReadOnlyList<GameCompatibilityEvidence> Evidence,
    IReadOnlyList<GameCompatibilityProviderResult> ProviderOutcomes,
    IReadOnlyList<string> CompatibilityWarnings);

public enum GameCompatibilityHighlightKind
{
    KnownBlocker,
    MultiplayerOrAntiCheatBlocker,
    CompatibleWithLimitations,
    ConflictingEvidence,
    UnknownOrInsufficientEvidence,
}

public sealed record GameCompatibilityHighlight(
    uint SteamAppId,
    string? Name,
    GameImportance UserImportance,
    GameCompatibilityHighlightKind Kind,
    GameCompatibilityStatus CompatibilityStatus);

public static class GameCompatibilityReportComposer
{
    public const string SourceIdentifier = "lindoes-game-compatibility-report";

    public static GameCompatibilityReport Compose(
        SteamInventory inventory,
        IEnumerable<GamePriorityResult> priorityResults,
        IEnumerable<GameCompatibilityResult> compatibilityResults)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(priorityResults);
        ArgumentNullException.ThrowIfNull(compatibilityResults);

        InventoryApp[] inventoryApps = MaterializeInventoryApps(inventory);
        uint[] inventoryAppIds = inventoryApps.Select(static app => app.AppId).Distinct().Order().ToArray();
        Dictionary<uint, GamePriorityResult> prioritiesByAppId = ValidateJoin(priorityResults.ToArray(), inventoryAppIds, static result => result.SteamAppId, "priority");
        Dictionary<uint, GameCompatibilityResult> compatibilityByAppId = ValidateJoin(compatibilityResults.ToArray(), inventoryAppIds, static result => result.SteamAppId, "compatibility");

        GameCompatibilityReportRow[] rows = inventoryApps
            .GroupBy(static app => app.AppId)
            .Select(group => BuildRow(group.Key, group, prioritiesByAppId[group.Key], compatibilityByAppId[group.Key]))
            .OrderBy(static row => row.OverallRank)
            .ThenBy(static row => row.SteamAppId)
            .ToArray();

        GameCompatibilityHighlight[] highlights = rows
            .Select(BuildHighlight)
            .Where(static highlight => highlight is not null)
            .Cast<GameCompatibilityHighlight>()
            .OrderBy(static highlight => highlight.OverallSortKey())
            .ThenBy(static highlight => highlight.SteamAppId)
            .ToArray();

        return new GameCompatibilityReport(
            SourceIdentifier,
            rows,
            highlights,
            inventory.Warnings.OrderBy(static warning => warning, StringComparer.Ordinal).ToArray());
    }

    private static InventoryApp[] MaterializeInventoryApps(SteamInventory inventory) => (inventory.Libraries ?? Array.Empty<SteamLibraryInventory>())
        .Where(static library => library?.Apps is not null)
        .SelectMany(static library => library.Apps)
        .Where(static app => app is not null)
        .Select(static app => new InventoryApp(app.AppId, app.Name, app.SizeOnDiskBytes, app.ContentPresent))
        .ToArray();

    private static Dictionary<uint, TResult> ValidateJoin<TResult>(TResult[] results, uint[] inventoryAppIds, Func<TResult, uint> getAppId, string resultKind)
    {
        uint? duplicateAppId = results
            .GroupBy(getAppId)
            .Where(static group => group.Count() > 1)
            .Select(static group => (uint?)group.Key)
            .FirstOrDefault();
        if (duplicateAppId is not null)
        {
            throw new InvalidOperationException($"Duplicate {resultKind} result for Steam App ID '{duplicateAppId}'.");
        }

        HashSet<uint> inventorySet = inventoryAppIds.ToHashSet();
        uint? extraAppId = results.Select(getAppId).Where(appId => !inventorySet.Contains(appId)).Order().Select(static appId => (uint?)appId).FirstOrDefault();
        if (extraAppId is not null)
        {
            throw new InvalidOperationException($"Unexpected {resultKind} result for Steam App ID '{extraAppId}' not represented by the Steam inventory.");
        }

        Dictionary<uint, TResult> byAppId = results.ToDictionary(getAppId);
        uint? missingAppId = inventoryAppIds.Where(appId => !byAppId.ContainsKey(appId)).Select(static appId => (uint?)appId).FirstOrDefault();
        if (missingAppId is not null)
        {
            throw new InvalidOperationException($"Missing {resultKind} result for Steam App ID '{missingAppId}'.");
        }

        return byAppId;
    }

    private static GameCompatibilityReportRow BuildRow(uint appId, IEnumerable<InventoryApp> apps, GamePriorityResult priority, GameCompatibilityResult compatibility)
    {
        InventoryApp[] appCopies = apps.ToArray();
        return new GameCompatibilityReportRow(
            appId,
            appCopies.Select(static app => app.Name?.Trim()).Where(static name => !string.IsNullOrWhiteSpace(name)).OrderBy(static name => name, StringComparer.Ordinal).FirstOrDefault(),
            appCopies.Select(static app => app.SizeOnDiskBytes).Where(static size => size.HasValue).OrderByDescending(static size => size!.Value).FirstOrDefault(),
            CoalesceContentPresent(appCopies),
            priority.UserImportance,
            priority.OverallRank,
            priority.ActivityRank,
            priority.ReliablePlaytimeMinutes,
            priority.Reasons.ToArray(),
            compatibility.Status,
            OrderEvidence(compatibility.Evidence).ToArray(),
            OrderProviderOutcomes(compatibility.ProviderOutcomes).ToArray(),
            compatibility.Warnings.OrderBy(static warning => warning, StringComparer.Ordinal).ToArray());
    }

    private static bool? CoalesceContentPresent(IEnumerable<InventoryApp> apps)
    {
        bool sawFalse = false;
        bool sawUnknown = false;
        foreach (InventoryApp app in apps)
        {
            if (app.ContentPresent == true)
            {
                return true;
            }

            if (app.ContentPresent == false)
            {
                sawFalse = true;
            }
            else
            {
                sawUnknown = true;
            }
        }

        return sawFalse && !sawUnknown ? false : null;
    }

    private static IEnumerable<GameCompatibilityProviderResult> OrderProviderOutcomes(IEnumerable<GameCompatibilityProviderResult> providerOutcomes) => providerOutcomes
        .OrderBy(static outcome => outcome.Provider, StringComparer.Ordinal)
        .ThenBy(static outcome => outcome.Outcome)
        .ThenBy(static outcome => outcome.Detail, StringComparer.Ordinal)
        .Select(static outcome => outcome with { Evidence = OrderEvidence(outcome.Evidence).ToArray() });

    private static IEnumerable<GameCompatibilityEvidence> OrderEvidence(IEnumerable<GameCompatibilityEvidence> evidence) => evidence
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
        .ThenBy(static item => item.IsStale);

    private static GameCompatibilityHighlight? BuildHighlight(GameCompatibilityReportRow row)
    {
        if (row.UserImportance is not (GameImportance.Important or GameImportance.Critical))
        {
            return null;
        }

        return row.CompatibilityStatus switch
        {
            GameCompatibilityStatus.Incompatible => NewHighlight(row, GameCompatibilityHighlightKind.KnownBlocker),
            GameCompatibilityStatus.MultiplayerBlocked => NewHighlight(row, GameCompatibilityHighlightKind.MultiplayerOrAntiCheatBlocker),
            GameCompatibilityStatus.CompatibleWithLimitations when HasScopedMultiplayerOrAntiCheatBlocker(row.Evidence) => NewHighlight(row, GameCompatibilityHighlightKind.MultiplayerOrAntiCheatBlocker),
            GameCompatibilityStatus.CompatibleWithLimitations => NewHighlight(row, GameCompatibilityHighlightKind.CompatibleWithLimitations),
            GameCompatibilityStatus.ConflictingEvidence => NewHighlight(row, GameCompatibilityHighlightKind.ConflictingEvidence),
            GameCompatibilityStatus.Unknown => NewHighlight(row, GameCompatibilityHighlightKind.UnknownOrInsufficientEvidence),
            _ => null,
        };
    }

    private static bool HasScopedMultiplayerOrAntiCheatBlocker(IEnumerable<GameCompatibilityEvidence> evidence) => evidence
        .Any(static item => item.Status == GameCompatibilityStatus.MultiplayerBlocked
            && item.Scope is GameCompatibilityEvidenceScope.Multiplayer or GameCompatibilityEvidenceScope.AntiCheat);

    private static GameCompatibilityHighlight NewHighlight(GameCompatibilityReportRow row, GameCompatibilityHighlightKind kind) => new(row.SteamAppId, row.Name, row.UserImportance, kind, row.CompatibilityStatus);

    private static int OverallSortKey(this GameCompatibilityHighlight highlight) => highlight.UserImportance == GameImportance.Critical ? 0 : 1;

    private sealed record InventoryApp(uint AppId, string? Name, ulong? SizeOnDiskBytes, bool? ContentPresent);
}
