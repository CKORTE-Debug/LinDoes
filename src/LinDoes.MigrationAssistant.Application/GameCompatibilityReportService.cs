using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Application;

public interface IGameCompatibilityReportService
{
    GameCompatibilityReportSession StartSession();
}

public sealed class GameCompatibilityReportService : IGameCompatibilityReportService
{
    private readonly ISteamInventoryProvider steamInventoryProvider;
    private readonly IReadOnlyList<IGameCompatibilityProvider> compatibilityProviders;

    public GameCompatibilityReportService(
        ISteamInventoryProvider steamInventoryProvider,
        IReadOnlyList<IGameCompatibilityProvider> compatibilityProviders)
    {
        this.steamInventoryProvider = steamInventoryProvider ?? throw new ArgumentNullException(nameof(steamInventoryProvider));
        this.compatibilityProviders = compatibilityProviders ?? throw new ArgumentNullException(nameof(compatibilityProviders));
    }

    public static GameCompatibilityReportService CreateDefault() => new(
        new WindowsSteamInventoryProvider(),
        [CuratedOfflineGameCompatibilityProvider.CreateDefault(new SystemGameCompatibilityClock())]);

    public GameCompatibilityReportSession StartSession()
    {
        SteamInventory inventory = BuildNonzeroAppIdInventoryView(steamInventoryProvider.Collect());
        uint[] appIds = inventory.Libraries
            .SelectMany(static library => library.Apps)
            .Select(static app => app.AppId)
            .Distinct()
            .Order()
            .ToArray();

        GameCompatibilityResult[] compatibilityResults = appIds
            .Select(appId => GameCompatibilityCombiner.Combine(
                appId,
                compatibilityProviders.Select(provider => provider.GetCompatibility(new GameCompatibilityRequest(appId)))))
            .ToArray();

        return new GameCompatibilityReportSession(inventory, compatibilityResults);
    }

    internal static SteamInventory BuildNonzeroAppIdInventoryView(SteamInventory inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        return new SteamInventory(
            inventory.Source,
            inventory.Client,
            inventory.Libraries.Select(static library => library with
            {
                Apps = library.Apps
                    .Where(static app => app.AppId != 0)
                    .OrderBy(static app => app.AppId)
                    .ThenBy(static app => app.Name, StringComparer.Ordinal)
                    .ToArray()
            }).ToArray(),
            inventory.Warnings);
    }
}

public sealed class GameCompatibilityReportSession
{
    private readonly SteamInventory inventory;
    private readonly IReadOnlyList<GameCompatibilityResult> compatibilityResults;
    private readonly Dictionary<uint, GameImportance> importanceByAppId;

    internal GameCompatibilityReportSession(
        SteamInventory inventory,
        IReadOnlyList<GameCompatibilityResult> compatibilityResults)
    {
        this.inventory = inventory;
        this.compatibilityResults = compatibilityResults;
        importanceByAppId = compatibilityResults.ToDictionary(static result => result.SteamAppId, static _ => GameImportance.Unspecified);
        Current = Compose();
    }

    public GameCompatibilityReportSnapshot Current { get; private set; }

    public GameCompatibilityReportSnapshot SetImportance(uint steamAppId, GameImportance importance)
    {
        if (!Enum.IsDefined(importance))
        {
            throw new ArgumentOutOfRangeException(nameof(importance), importance, "Importance must be Unspecified, Important, or Critical.");
        }

        if (!importanceByAppId.ContainsKey(steamAppId))
        {
            throw new ArgumentException($"Steam App ID '{steamAppId}' is not part of this report session.", nameof(steamAppId));
        }

        importanceByAppId[steamAppId] = importance;
        Current = Compose();
        return Current;
    }

    public GameCompatibilityReportSnapshot TransferImportanceFrom(GameCompatibilityReportSession previousSession)
    {
        ArgumentNullException.ThrowIfNull(previousSession);
        foreach ((uint appId, GameImportance importance) in previousSession.importanceByAppId)
        {
            if (importanceByAppId.ContainsKey(appId))
            {
                importanceByAppId[appId] = importance;
            }
        }

        Current = Compose();
        return Current;
    }

    private GameCompatibilityReportSnapshot Compose()
    {
        IReadOnlyList<GamePriorityResult> priorities = GamePriorityRanker.Rank(
            importanceByAppId.OrderBy(static pair => pair.Key)
                .Select(static pair => new GamePriorityCandidate(pair.Key, pair.Value, null)),
            GamePrioritizationOptions.ActivityDisabled);
        GameCompatibilityReport report = GameCompatibilityReportComposer.Compose(inventory, priorities, compatibilityResults);
        return new GameCompatibilityReportSnapshot(report, GameCompatibilityReportPresentationBuilder.Build(report));
    }
}

public sealed record GameCompatibilityReportSnapshot(
    GameCompatibilityReport Report,
    GameCompatibilityReportPresentation Presentation);
