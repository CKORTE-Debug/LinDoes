using System.Text.Json;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Cli;

public static class CliApplication
{
    private const string Usage = "Usage: LinDoes.MigrationAssistant.Cli [--system-info|--readiness|--steam|--game-report]";

    private static readonly JsonSerializerOptions DefaultJsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public static int Run(string[] args, TextWriter stdout, TextWriter stderr)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);

        if (args.Length == 1 && string.Equals(args[0], "--system-info", StringComparison.Ordinal))
        {
            SystemInfoInventory systemInfo = new WindowsSystemInfoInventoryProvider().Collect();
            stdout.WriteLine(JsonSerializer.Serialize(systemInfo, DefaultJsonOptions));
            return 0;
        }

        if (args.Length == 1 && string.Equals(args[0], "--readiness", StringComparison.Ordinal))
        {
            ReadinessInventory readiness = new WindowsReadinessInventoryProvider().Collect();
            stdout.WriteLine(JsonSerializer.Serialize(readiness, DefaultJsonOptions));
            return 0;
        }

        if (args.Length == 1 && string.Equals(args[0], "--steam", StringComparison.Ordinal))
        {
            SteamInventory steam = new WindowsSteamInventoryProvider().Collect();
            stdout.WriteLine(JsonSerializer.Serialize(steam, DefaultJsonOptions));
            return 0;
        }

        if (args.Length == 1 && string.Equals(args[0], "--game-report", StringComparison.Ordinal))
        {
            GameReportCliOutput gameReport = GameReportCli.BuildReport();
            stdout.WriteLine(JsonSerializer.Serialize(gameReport, GameReportCli.JsonOptions));
            return 0;
        }

        if (args.Length > 0)
        {
            stderr.WriteLine(Usage);
            return 2;
        }

        HardwareInventory inventory = new WindowsPnpHardwareInventoryProvider().Collect();
        stdout.WriteLine(JsonSerializer.Serialize(inventory, DefaultJsonOptions));
        return 0;
    }
}
