using System.Text.Json;
using System.Text.RegularExpressions;

namespace LinDoes.MigrationProfile.Reference;

// PROPOSED reference for M1.5/M4.6/M4.7. No installer or privileged executor.
// Reuse existing Core importance types when integrating into the actual repository.
public sealed record ImportantGame(uint SteamAppId, string Importance);
public sealed record MigrationProfile(
    int SchemaVersion,
    string Locale,
    string KeyboardLayout,
    string TimeZone,
    IReadOnlyList<ImportantGame> ImportantGames,
    IReadOnlyList<string> AppSelections,
    IReadOnlyList<string> HardwareHints);

public sealed class InvalidProfileException(string message) : Exception(message);

public static partial class ProfileReader
{
    public const int MaximumBytes = 1024 * 1024;
    private const int MaximumGames = 512;
    private const int MaximumSelections = 256;

    // Read incrementally; reject oversized files before accumulating an unbounded payload.
    public static MigrationProfile Read(Stream input)
    {
        ArgumentNullException.ThrowIfNull(input);
        using MemoryStream bytes = new();
        byte[] buffer = new byte[8192];
        while (true)
        {
            int count = input.Read(buffer, 0, Math.Min(buffer.Length, MaximumBytes + 1 - (int)bytes.Length));
            if (count == 0) break;
            bytes.Write(buffer, 0, count);
            if (bytes.Length > MaximumBytes) throw Invalid();
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(bytes.ToArray(), new JsonDocumentOptions
            {
                MaxDepth = 12,
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow
            });
            JsonElement root = document.RootElement;
            ObjectWithExactly(root, "schemaVersion", "locale", "keyboardLayout", "timeZone",
                "importantGames", "appSelections", "hardwareHints");
            if (!root.GetProperty("schemaVersion").TryGetInt32(out int version) || version != 1)
                throw Invalid();

            string locale = Text(root.GetProperty("locale"), 64);
            string keyboard = Text(root.GetProperty("keyboardLayout"), 64);
            string timeZone = Text(root.GetProperty("timeZone"), 128);
            if (!LocaleToken().IsMatch(locale) || !KeyboardToken().IsMatch(keyboard)
                || !TimeZoneToken().IsMatch(timeZone)) throw Invalid();

            List<ImportantGame> games = [];
            HashSet<uint> gameIds = [];
            foreach (JsonElement item in Array(root, "importantGames", MaximumGames))
            {
                ObjectWithExactly(item, "steamAppId", "importance");
                if (!item.GetProperty("steamAppId").TryGetUInt32(out uint id) || id == 0
                    || !gameIds.Add(id)) throw Invalid();
                string importance = Text(item.GetProperty("importance"), 16);
                if (importance is not ("Important" or "Critical")) throw Invalid();
                games.Add(new ImportantGame(id, importance));
            }

            string[] selections = ReadTokens(root, "appSelections", SelectionToken());
            string[] hardware = ReadTokens(root, "hardwareHints", HardwareToken());
            return new MigrationProfile(1, locale, keyboard, timeZone, games.AsReadOnly(),
                System.Array.AsReadOnly(selections), System.Array.AsReadOnly(hardware));
        }
        catch (JsonException) { throw Invalid(); }
        catch (InvalidOperationException) { throw Invalid(); }
        catch (FormatException) { throw Invalid(); }
        catch (OverflowException) { throw Invalid(); }
    }

    private static IEnumerable<JsonElement> Array(JsonElement parent, string name, int limit)
    {
        JsonElement values = parent.GetProperty(name);
        if (values.ValueKind != JsonValueKind.Array || values.GetArrayLength() > limit) throw Invalid();
        return values.EnumerateArray();
    }

    private static string[] ReadTokens(JsonElement parent, string name, Regex pattern)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        List<string> result = [];
        foreach (JsonElement value in Array(parent, name, MaximumSelections))
        {
            string token = Text(value, 128);
            if (!pattern.IsMatch(token) || !seen.Add(token)) throw Invalid();
            result.Add(token);
        }
        return result.ToArray();
    }

    private static void ObjectWithExactly(JsonElement element, params string[] fields)
    {
        if (element.ValueKind != JsonValueKind.Object) throw Invalid();
        HashSet<string> remaining = new(fields, StringComparer.Ordinal);
        foreach (JsonProperty property in element.EnumerateObject())
            if (!remaining.Remove(property.Name)) throw Invalid(); // duplicate or unrecognised property
        if (remaining.Count != 0) throw Invalid();
    }

    private static string Text(JsonElement value, int maximum)
    {
        if (value.ValueKind != JsonValueKind.String) throw Invalid();
        string? text = value.GetString();
        if (string.IsNullOrWhiteSpace(text) || text.Length > maximum || text.Any(char.IsControl))
            throw Invalid();
        return text;
    }

    private static InvalidProfileException Invalid() => new(
        "The profile is invalid, unsupported, or too large. Export a new version-1 migration profile.");

    [GeneratedRegex(@"\A[A-Za-z]{2,8}(?:-[A-Za-z0-9]{1,8})*\z", RegexOptions.CultureInvariant)]
    private static partial Regex LocaleToken();
    [GeneratedRegex(@"\A[a-z][a-z0-9_-]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex KeyboardToken();
    [GeneratedRegex(@"\A(?:UTC|[A-Za-z][A-Za-z0-9_+.-]*(?:/[A-Za-z][A-Za-z0-9_+.-]*)+)\z", RegexOptions.CultureInvariant)]
    private static partial Regex TimeZoneToken();
    [GeneratedRegex(@"\A[a-z][a-z0-9-]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex SelectionToken();
    [GeneratedRegex(@"\A(?:pci|usb):[0-9A-F]{4}:[0-9A-F]{4}\z", RegexOptions.CultureInvariant)]
    private static partial Regex HardwareToken();
}

public sealed record ProfileEnvironment(
    IReadOnlySet<string> Locales,
    IReadOnlySet<string> KeyboardLayouts,
    IReadOnlySet<string> TimeZones,
    IReadOnlyDictionary<string, string> AppCatalog);

public sealed record PlannedPreference(string Kind, string Value);
public sealed record ReviewPlan(
    IReadOnlyList<PlannedPreference> Preferences,
    IReadOnlyList<string> SuggestedFlatpakIds,
    IReadOnlyList<ImportantGame> ImportantGames,
    bool RequiresUserReview,
    IReadOnlyList<string> Notes);

public static class ProfilePlanner
{
    // This function returns data only. Imported profiles cannot supply commands, image
    // references, registry URLs, target disks, credentials, or executable package scripts.
    public static ReviewPlan Create(MigrationProfile profile, ProfileEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(environment);
        if (profile.SchemaVersion != 1 || !environment.Locales.Contains(profile.Locale)
            || !environment.KeyboardLayouts.Contains(profile.KeyboardLayout)
            || !environment.TimeZones.Contains(profile.TimeZone))
            throw new InvalidProfileException("Some preferences are unavailable on this installation. Review them first.");

        List<string> flatpaks = [];
        foreach (string selection in profile.AppSelections)
        {
            if (!environment.AppCatalog.TryGetValue(selection, out string? flatpakId))
                throw new InvalidProfileException("A selected app is not in this installation's reviewed catalog.");
            flatpaks.Add(flatpakId);
        }

        return new ReviewPlan(
            [new("locale", profile.Locale), new("keyboard", profile.KeyboardLayout), new("time-zone", profile.TimeZone)],
            flatpaks.Distinct(StringComparer.Ordinal).ToArray(), profile.ImportantGames, true,
            ["Review this plan before applying preferences or installing applications.",
             "Hardware hints are identifiers only; live Linux observations determine hardware choices.",
             "The profile contains no account, disk, boot, encryption, or filesystem instructions."]);
    }
}
