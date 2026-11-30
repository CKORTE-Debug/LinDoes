using System.Text.Json;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.LiveProbe;

public static class LiveProbeCli
{
    public const string Usage = "Usage: lindoes-live-probe [--compare <windows-hardware.json>]";
    public const string UnreadableInventoryMessage = "The Windows hardware inventory file could not be read. Create it on Windows with: LinDoes.MigrationAssistant.Cli > windows-hardware.json";

    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static int Run(string[] args, TextWriter stdout, TextWriter stderr, ISysfs fs, Func<string, string>? readFile = null)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(stdout);
        ArgumentNullException.ThrowIfNull(stderr);
        ArgumentNullException.ThrowIfNull(fs);
        readFile ??= File.ReadAllText;

        if (args.Length == 0)
        {
            stdout.WriteLine(JsonSerializer.Serialize(LinuxProbe.Collect(fs), JsonOptions));
            return 0;
        }

        if (args.Length == 2 && string.Equals(args[0], "--compare", StringComparison.Ordinal))
        {
            HardwareInventory? windows;
            try
            {
                windows = JsonSerializer.Deserialize<HardwareInventory>(readFile(args[1]), JsonOptions);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or ArgumentException)
            {
                windows = null;
            }

            if (!IsUsableInventory(windows))
            {
                stderr.WriteLine(UnreadableInventoryMessage);
                return 3;
            }

            LiveProbeReport probe = LinuxProbe.Collect(fs);
            stdout.Write(LiveComparisonMarkdown.Compose(probe, LiveComparer.Compare(windows!, probe)));
            return 0;
        }

        stderr.WriteLine(Usage);
        return 2;
    }

    /// <summary>Rejects structurally malformed inventories (null collections or null entries) so they follow the guidance path.</summary>
    internal static bool IsUsableInventory(HardwareInventory? inventory)
    {
        if (inventory?.Devices is null) return false;
        foreach (HardwareDevice? device in inventory.Devices)
        {
            if (device is null) return false;
            if (device.NormalizedIds is not null && device.NormalizedIds.Any(static id => id is null)) return false;
        }

        return true;
    }
}
