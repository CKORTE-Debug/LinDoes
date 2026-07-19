namespace LinDoes.MigrationAssistant.Core;

public sealed class WindowsSteamInventoryProvider : ISteamInventoryProvider
{
    public const string StableSource = "windows-steam-local";

    private readonly ISteamInstallationSource installationSource;

#pragma warning disable CA1416
    public WindowsSteamInventoryProvider()
        : this(new RegistrySteamInstallationSource())
#pragma warning restore CA1416
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows Steam inventory requires Windows registry and filesystem access.");
        }
    }

    public WindowsSteamInventoryProvider(ISteamInstallationSource installationSource)
    {
        this.installationSource = installationSource;
    }

    public SteamInventory Collect()
    {
        SortedSet<string> warnings = new(StringComparer.Ordinal);
        string? installPath = installationSource.GetInstallPath();
        if (string.IsNullOrWhiteSpace(installPath) || !Directory.Exists(installPath))
        {
            warnings.Add("steam.client_not_found");
            return new SteamInventory(StableSource, new SteamClientInventory(false), Array.Empty<SteamLibraryInventory>(), warnings.ToArray());
        }

        string? primaryRoot = TryCanonicalize(installPath);
        if (primaryRoot is null)
        {
            warnings.Add("steam.client_not_found");
            return new SteamInventory(StableSource, new SteamClientInventory(false), Array.Empty<SteamLibraryInventory>(), warnings.ToArray());
        }

        List<string> roots = [primaryRoot];
        string libraryMetadataPath = Path.Combine(primaryRoot, "steamapps", "libraryfolders.vdf");
        if (File.Exists(libraryMetadataPath))
        {
            try
            {
                VdfObject metadata = FocusedValveDataParser.Parse(File.ReadAllText(libraryMetadataPath));
                roots.AddRange(ReadConfiguredLibraryPaths(metadata));
            }
            catch (Exception)
            {
                warnings.Add("steam.library_metadata_incomplete");
            }
        }

        List<string> canonicalRoots = roots
            .Select(TryCanonicalize)
            .Where(static root => root is not null)
            .Select(static root => root!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static root => root, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static root => root, StringComparer.Ordinal)
            .ToList();

        List<SteamLibraryInventory> libraries = [];
        foreach ((string root, int index) in canonicalRoots.Select((root, index) => (root, index)))
        {
            string steamAppsPath = Path.Combine(root, "steamapps");
            if (!Directory.Exists(steamAppsPath))
            {
                warnings.Add("steam.library_scan_incomplete");
                continue;
            }

            List<SteamAppInventory> apps = [];
            try
            {
                foreach (string manifestPath in Directory.EnumerateFiles(steamAppsPath, "appmanifest_*.acf").OrderBy(static p => p, StringComparer.OrdinalIgnoreCase))
                {
                    SteamAppInventory? app = ReadManifest(manifestPath, out bool manifestIncomplete);
                    if (manifestIncomplete)
                    {
                        warnings.Add("steam.manifest_scan_incomplete");
                    }

                    if (app is not null)
                    {
                        apps.Add(app);
                    }
                }
            }
            catch (Exception)
            {
                warnings.Add("steam.library_scan_incomplete");
            }

            if (apps.Count == 0)
            {
                warnings.Add("steam.no_apps_reported");
            }

            libraries.Add(new SteamLibraryInventory(
                index,
                string.Equals(root, primaryRoot, StringComparison.OrdinalIgnoreCase),
                apps.OrderBy(static app => app.AppId).ToArray()));
        }

        return new SteamInventory(StableSource, new SteamClientInventory(true), libraries, warnings.ToArray());
    }

    private static IEnumerable<string> ReadConfiguredLibraryPaths(VdfObject metadata)
    {
        if (!metadata.Objects.TryGetValue("libraryfolders", out VdfObject? libraryFolders))
        {
            yield break;
        }

        foreach (VdfObject entry in libraryFolders.Objects.Values)
        {
            if (entry.Values.TryGetValue("path", out string? path) && !string.IsNullOrWhiteSpace(path))
            {
                yield return path;
            }
        }
    }

    private static SteamAppInventory? ReadManifest(string manifestPath, out bool incomplete)
    {
        incomplete = false;
        try
        {
            VdfObject manifest = FocusedValveDataParser.Parse(File.ReadAllText(manifestPath));
            if (!manifest.Objects.TryGetValue("AppState", out VdfObject? appState)
                || !TryReadUInt(appState.Values, "appid", out uint appId))
            {
                incomplete = true;
                return null;
            }

            string? name = appState.Values.TryGetValue("name", out string? rawName) && !string.IsNullOrWhiteSpace(rawName) ? rawName.Trim() : null;
            ulong? size = TryReadULong(appState.Values, "SizeOnDisk", out ulong parsedSize) ? parsedSize : null;
            bool contentPresent = size.GetValueOrDefault() > 0;
            return new SteamAppInventory(appId, name, size, contentPresent);
        }
        catch (Exception)
        {
            string fileName = Path.GetFileNameWithoutExtension(manifestPath);
            if (fileName.StartsWith("appmanifest_", StringComparison.Ordinal)
                && uint.TryParse(fileName[12..], out uint appId))
            {
                incomplete = true;
                return new SteamAppInventory(appId, null, null, false);
            }

            incomplete = true;
            return null;
        }
    }

    private static bool TryReadUInt(IReadOnlyDictionary<string, string> values, string key, out uint result)
    {
        result = 0;
        return values.TryGetValue(key, out string? value) && uint.TryParse(value, out result);
    }

    private static bool TryReadULong(IReadOnlyDictionary<string, string> values, string key, out ulong result)
    {
        result = 0;
        return values.TryGetValue(key, out string? value) && ulong.TryParse(value, out result);
    }

    private static string? TryCanonicalize(string path)
    {
        try
        {
            return Path.GetFullPath(path.Trim()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
