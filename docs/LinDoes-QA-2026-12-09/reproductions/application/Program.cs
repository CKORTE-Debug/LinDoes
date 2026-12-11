using System.Text.Json;
using LinDoes.LiveProbe;
using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;

// Independent audit harness. It references the unmodified repository and uses only synthetic input.
List<object> observations = [];
QueueInventory inventory = new(Inventory(10, "First"), Inventory(20, "Second"));
GamesPageViewModel games = new(new GameCompatibilityReportService(inventory, [new EmptyProvider()]));
await games.ScanAsync();
games.SetImportance(10, GameImportance.Critical);
games.PropertyChanged += (_, e) =>
{
    if (e.PropertyName == nameof(GamesPageViewModel.Games))
    {
        observations.Add(new
        {
            Finding = "Games publishes new collection before replacing old highlights and scan state",
            CurrentGames = games.Games.Select(x => x.SteamAppId).ToArray(),
            CurrentHighlights = games.Highlights.Select(x => x.SteamAppId).ToArray(),
            games.IsScanning,
            games.ShowingPreviousReport,
            games.HasCompletedReport
        });
    }
};
await games.ScanAsync();

const string syntheticPrivateName = @"C:\Users\AuditPrivateIdentity\private-note.txt";
GamesPageViewModel privateGame = new(new GameCompatibilityReportService(new QueueInventory(Inventory(1, syntheticPrivateName)), [new EmptyProvider()]));
await privateGame.ScanAsync();
OverviewInputs inputs = new(
    new(new(true, false, false), privateGame.Games, [], []),
    new(new(false, false, false), []),
    new(new(false, false, false), null));
string markdown = ReportExportComposer.Compose(inputs, OverviewComposer.Compose(inputs), DateTimeOffset.UnixEpoch);
observations.Add(new
{
    Finding = "Synthetic private path in game display name is preserved in UI and report",
    UiContainsSyntheticMarker = privateGame.Games[0].Name.Contains("AuditPrivateIdentity", StringComparison.Ordinal),
    ExportContainsSyntheticMarker = markdown.Contains("AuditPrivateIdentity", StringComparison.Ordinal)
});

HardwareInventory windows = new("synthetic", [Device("Adapter A", "1111"), Device("Adapter B", "2222")]);
LiveProbeReport linux = new(1, "synthetic", "synthetic-kernel", "synthetic-linux", "1", "uefi",
    [new("pci", "1234", "5678", "ABCD", "2222", "030000", "synthetic_driver")],
    new(0, 0, 0, 1, ["synthetic_driver"]), []);
LiveComparisonReport comparison = LiveComparer.Compare(windows, linux);
observations.Add(new
{
    Finding = "Two distinct subsystem variants collapse to first Windows name and any Linux bound driver",
    InputWindowsDevices = windows.Devices.Count,
    OutputRows = comparison.Devices.Count,
    FirstWindowsName = comparison.Devices[0].WindowsName,
    comparison.Devices[0].Status,
    comparison.Devices[0].LinuxDriver
});
LiveComparisonReport privateHardware = LiveComparer.Compare(new("synthetic", [Device(syntheticPrivateName, "2222")]), linux);
observations.Add(new
{
    Finding = "Synthetic private path in imported hardware description survives live comparison export",
    ExportContainsSyntheticMarker = LiveComparisonMarkdown.Compose(linux, privateHardware).Contains("AuditPrivateIdentity", StringComparison.Ordinal)
});
int catalogOpens = 0;
CuratedOfflineGameCompatibilityProvider catalog = new(
    () => { catalogOpens++; return new MemoryStream(System.Text.Encoding.UTF8.GetBytes("{\"schemaVersion\":1,\"datasetVersion\":\"synthetic\",\"records\":[]}")); },
    new SystemGameCompatibilityClock());
foreach (uint id in Enumerable.Range(1, 6).Select(x => (uint)x)) catalog.GetCompatibility(new(id));
observations.Add(new { Finding = "Offline catalog is opened and parsed for every app lookup", Games = 6, CatalogOpens = catalogOpens });
Console.WriteLine(JsonSerializer.Serialize(observations, new JsonSerializerOptions { WriteIndented = true }));

static SteamInventory Inventory(uint id, string name) => new("synthetic", new(true, null), [new(0, true, null, [new(id, name, null, true)])], []);
static HardwareDevice Device(string name, string subsystem) => new("synthetic", name, null, null, null, null, null, [], [], [new("pci", "1234", "5678", "ABCD", subsystem, "synthetic")]);
sealed class QueueInventory(params SteamInventory[] inventories) : ISteamInventoryProvider
{
    private readonly Queue<SteamInventory> queue = new(inventories);
    public SteamInventory Collect() => queue.Dequeue();
}
sealed class EmptyProvider : IGameCompatibilityProvider
{
    public string Name => "synthetic";
    public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Success(Name, []);
}
