using System.Text.Json;
using LinDoes.MigrationAssistant.Core;

HardwareInventory inventory = new WindowsPnpHardwareInventoryProvider().Collect();

JsonSerializerOptions options = new(JsonSerializerDefaults.Web)
{
    WriteIndented = true
};

Console.WriteLine(JsonSerializer.Serialize(inventory, options));
