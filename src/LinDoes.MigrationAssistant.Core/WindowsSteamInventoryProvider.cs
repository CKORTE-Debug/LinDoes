using System.Security;
using System.Text.RegularExpressions;

namespace LinDoes.MigrationAssistant.Core;

public sealed partial class WindowsSteamInventoryProvider : ISteamInventoryProvider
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
        string? primaryRoot = TryCanonicalizeRepresentableRoot(installPath);
        if (primaryRoot is null || !Directory.Exists(primaryRoot))
        {
            warnings.Add("steam.client_not_found");
            return new SteamInventory(StableSource, new SteamClientInventory(false, null), Array.Empty<SteamLibraryInventory>(), warnings.ToArray());
        }

        List<string> configuredRoots = [];
        string libraryMetadataPath = Path.Combine(primaryRoot, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(libraryMetadataPath))
        {
            warnings.Add("steam.library_metadata_incomplete");
        }
        else if (!TryReadLibraryMetadata(libraryMetadataPath, out VdfObject? metadata, warnings))
        {
            warnings.Add("steam.library_metadata_incomplete");
        }
        else if (!metadata.Objects.ContainsKey("libraryfolders"))
        {
            warnings.Add("steam.library_metadata_incomplete");
        }
        else
        {
            configuredRoots.AddRange(ReadConfiguredLibraryPaths(metadata));
        }

        List<string> representableRoots = [primaryRoot];
        foreach (string configuredRoot in configuredRoots)
        {
            string? canonicalConfiguredRoot = TryCanonicalizeRepresentableRoot(configuredRoot);
            if (canonicalConfiguredRoot is null)
            {
                warnings.Add("steam.library_scan_incomplete");
            }
            else
            {
                representableRoots.Add(canonicalConfiguredRoot);
            }
        }

        List<string> canonicalRoots = representableRoots
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static root => root, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static root => root, StringComparer.Ordinal)
            .ToList();

        List<SteamLibraryInventory> libraries = [];
        foreach ((string root, int index) in canonicalRoots.Select((root, index) => (root, index)))
        {
            string steamAppsPath = Path.Combine(root, "steamapps");
            List<SteamAppInventory> apps = [];

            if (!Directory.Exists(steamAppsPath))
            {
                warnings.Add("steam.library_scan_incomplete");
            }
            else if (!TryReadLibraryApps(root, steamAppsPath, apps, warnings))
            {
                warnings.Add("steam.library_scan_incomplete");
            }

            libraries.Add(new SteamLibraryInventory(
                index,
                string.Equals(root, primaryRoot, StringComparison.OrdinalIgnoreCase),
                ExtractCanonicalDriveLetter(root),
                apps.OrderBy(static app => app.AppId).ThenBy(static app => app.Name, StringComparer.Ordinal).ToArray()));
        }

        if (libraries.Sum(static library => library.Apps.Count) == 0
            && !warnings.Contains("steam.library_scan_incomplete")
            && !warnings.Contains("steam.manifest_scan_incomplete"))
        {
            warnings.Add("steam.no_apps_reported");
        }

        return new SteamInventory(
            StableSource,
            new SteamClientInventory(true, ExtractCanonicalDriveLetter(primaryRoot)),
            libraries,
            warnings.ToArray());
    }

    private static bool TryReadLibraryMetadata(string libraryMetadataPath, out VdfObject metadata, ISet<string> warnings)
    {
        metadata = new VdfObject();
        try
        {
            metadata = FocusedValveDataParser.Parse(File.ReadAllText(libraryMetadataPath));
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (SecurityException)
        {
            return false;
        }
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

    private static bool TryReadLibraryApps(string libraryRoot, string steamAppsPath, List<SteamAppInventory> apps, ISet<string> warnings)
    {
        try
        {
            foreach (string manifestPath in Directory.EnumerateFiles(steamAppsPath, "appmanifest_*.acf").OrderBy(static path => path, StringComparer.OrdinalIgnoreCase))
            {
                SteamAppInventory? app = ReadManifest(libraryRoot, manifestPath, out bool manifestIncomplete);
                if (manifestIncomplete)
                {
                    warnings.Add("steam.manifest_scan_incomplete");
                }

                if (app is not null)
                {
                    apps.Add(app);
                }
            }

            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (SecurityException)
        {
            return false;
        }
    }

    private static SteamAppInventory? ReadManifest(string libraryRoot, string manifestPath, out bool incomplete)
    {
        incomplete = false;
        uint? filenameAppId = TryReadCanonicalFilenameAppId(manifestPath);
        try
        {
            VdfObject manifest = FocusedValveDataParser.Parse(File.ReadAllText(manifestPath));
            if (!manifest.Objects.TryGetValue("AppState", out VdfObject? appState))
            {
                incomplete = true;
                return filenameAppId is uint fallbackId ? new SteamAppInventory(fallbackId, null, null, null) : null;
            }

            uint? appId = TryReadUInt(appState.Values, "appid", out uint parsedAppId) ? parsedAppId : filenameAppId;
            if (appId is null)
            {
                incomplete = true;
                return null;
            }

            if (!TryReadUInt(appState.Values, "appid", out _))
            {
                incomplete = true;
            }

            string? name = NormalizeName(appState.Values.TryGetValue("name", out string? rawName) ? rawName : null);
            ulong? size = null;
            if (appState.Values.TryGetValue("SizeOnDisk", out string? rawSize))
            {
                if (ulong.TryParse(rawSize, out ulong parsedSize))
                {
                    size = parsedSize;
                }
                else
                {
                    incomplete = true;
                }
            }

            bool? contentPresent = null;
            if (appState.Values.TryGetValue("installdir", out string? installDirectory))
            {
                contentPresent = TryGetContentPresent(libraryRoot, installDirectory);
            }

            return new SteamAppInventory(appId.Value, name, size, contentPresent);
        }
        catch (FormatException)
        {
            incomplete = true;
            return filenameAppId is uint fallbackId ? new SteamAppInventory(fallbackId, null, null, null) : null;
        }
        catch (IOException)
        {
            incomplete = true;
            return filenameAppId is uint fallbackId ? new SteamAppInventory(fallbackId, null, null, null) : null;
        }
        catch (UnauthorizedAccessException)
        {
            incomplete = true;
            return filenameAppId is uint fallbackId ? new SteamAppInventory(fallbackId, null, null, null) : null;
        }
        catch (SecurityException)
        {
            incomplete = true;
            return filenameAppId is uint fallbackId ? new SteamAppInventory(fallbackId, null, null, null) : null;
        }
    }

    private static string? NormalizeName(string? rawName)
    {
        string? trimmed = rawName?.Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }

    private static bool? TryGetContentPresent(string libraryRoot, string installDirectory)
    {
        string trimmed = installDirectory.Trim();
        if (string.IsNullOrWhiteSpace(trimmed) || Path.IsPathRooted(trimmed) || trimmed.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
        {
            return null;
        }

        try
        {
            string contentRoot = Path.GetFullPath(Path.Combine(libraryRoot, "steamapps", "common"));
            string expectedContentDirectory = Path.GetFullPath(Path.Combine(contentRoot, trimmed));
            if (!IsPathUnderRoot(expectedContentDirectory, contentRoot))
            {
                return null;
            }

            return Directory.Exists(expectedContentDirectory);
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
        catch (PathTooLongException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (SecurityException)
        {
            return null;
        }
    }

    private static bool IsPathUnderRoot(string path, string root)
    {
        string normalizedRoot = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string normalizedPath = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return normalizedPath.StartsWith(normalizedRoot, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }

    private static uint? TryReadCanonicalFilenameAppId(string manifestPath)
    {
        string fileName = Path.GetFileName(manifestPath);
        Match match = CanonicalManifestFileNameRegex().Match(fileName);
        return match.Success && uint.TryParse(match.Groups[1].Value, out uint appId) ? appId : null;
    }

    private static bool TryReadUInt(IReadOnlyDictionary<string, string> values, string key, out uint result)
    {
        result = 0;
        return values.TryGetValue(key, out string? value) && uint.TryParse(value, out result);
    }

    private static string? TryCanonicalizeRepresentableRoot(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            return Path.GetFullPath(path.Trim()).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (NotSupportedException)
        {
            return null;
        }
        catch (PathTooLongException)
        {
            return null;
        }
        catch (SecurityException)
        {
            return null;
        }
    }

    public static string? ExtractCanonicalDriveLetter(string path)
    {
        Match match = WindowsDriveRootRegex().Match(path.TrimStart());
        return match.Success ? match.Groups[1].Value.ToUpperInvariant() : null;
    }

    [GeneratedRegex(@"^([A-Za-z]):[\\/]")]
    private static partial Regex WindowsDriveRootRegex();

    [GeneratedRegex(@"^appmanifest_([0-9]+)\.acf$", RegexOptions.IgnoreCase)]
    private static partial Regex CanonicalManifestFileNameRegex();
}
