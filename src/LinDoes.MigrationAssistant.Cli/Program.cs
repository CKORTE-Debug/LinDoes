using System.Text.Json;
using LinDoes.MigrationAssistant.Cli;
using LinDoes.MigrationAssistant.Core;

JsonSerializerOptions options = new(JsonSerializerDefaults.Web)
{
    WriteIndented = true
};

if (args.Length == 1 && string.Equals(args[0], "--system-info", StringComparison.Ordinal))
{
    SystemInfoInventory systemInfo = new WindowsSystemInfoInventoryProvider().Collect();
    Console.WriteLine(JsonSerializer.Serialize(systemInfo, options));
    return;
}

if (args.Length == 1 && string.Equals(args[0], "--readiness", StringComparison.Ordinal))
{
    ReadinessInventory readiness = new WindowsReadinessInventoryProvider().Collect();
    Console.WriteLine(JsonSerializer.Serialize(readiness, options));
    return;
}

if (args.Length == 1 && string.Equals(args[0], "--steam", StringComparison.Ordinal))
{
    SteamInventory steam = new WindowsSteamInventoryProvider().Collect();
    Console.WriteLine(JsonSerializer.Serialize(steam, options));
    return;
}

if (args.Length == 1 && string.Equals(args[0], "--game-report", StringComparison.Ordinal))
{
    GameReportCliOutput gameReport = GameReportCli.BuildReport();
    Console.WriteLine(JsonSerializer.Serialize(gameReport, GameReportCli.JsonOptions));
    return;
}

if (args.Length > 0)
{
    Console.Error.WriteLine("Usage: LinDoes.MigrationAssistant.Cli [--system-info|--readiness|--steam|--game-report]");
    Environment.ExitCode = 2;
    return;
}

HardwareInventory inventory = new WindowsPnpHardwareInventoryProvider().Collect();
Console.WriteLine(JsonSerializer.Serialize(inventory, options));
