using System.Text.Json;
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

if (args.Length > 0)
{
    Console.Error.WriteLine("Usage: LinDoes.MigrationAssistant.Cli [--system-info]");
    Environment.ExitCode = 2;
    return;
}

HardwareInventory inventory = new WindowsPnpHardwareInventoryProvider().Collect();
Console.WriteLine(JsonSerializer.Serialize(inventory, options));
