using System.Text.Json;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class WindowsSteamInventoryProviderTests
{
    [Fact]
    public void DefaultConstructor_ThrowsPlatformNotSupportedExceptionOnNonWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        PlatformNotSupportedException exception = Assert.Throws<PlatformNotSupportedException>(() => new WindowsSteamInventoryProvider());

        Assert.Contains("Windows Steam inventory requires Windows", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Collect_ReturnsClientNotFoundWhenLocatorReturnsNull()
    {
        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(null)).Collect();

        Assert.False(inventory.Client.Detected);
        Assert.Null(inventory.Client.InstallDriveLetter);
        Assert.Empty(inventory.Libraries);
        Assert.Equal(["steam.client_not_found"], inventory.Warnings);
    }

    [Fact]
    public void Collect_ReturnsClientNotFoundWhenLocatedRootDoesNotExist()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(Path.Combine(fixture.Root, "missing"))).Collect();

        Assert.False(inventory.Client.Detected);
        Assert.Empty(inventory.Libraries);
        Assert.Contains("steam.client_not_found", inventory.Warnings);
    }

    [Fact]
    public void Collect_PreservesPrimaryLibraryWhenMetadataIsMissing()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        SteamLibraryInventory library = Assert.Single(inventory.Libraries);
        Assert.True(library.IsPrimary);
        Assert.Equal(0, library.LibraryIndex);
        Assert.Contains("steam.library_metadata_incomplete", inventory.Warnings);
    }

    [Fact]
    public void Collect_DetectsMultipleAlternateLibraries()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        string alternateOne = fixture.CreateLibrary("alternate-one");
        string alternateTwo = fixture.CreateLibrary("alternate-two");
        fixture.WriteLibraryFolders(primary, alternateOne, alternateTwo);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal(3, inventory.Libraries.Count);
        Assert.Contains(inventory.Libraries, library => library.IsPrimary);
    }

    [Fact]
    public void Collect_DeduplicatesEquivalentRoots()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteLibraryFolders(primary, primary, Path.Combine(primary, "."));

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(Path.Combine(primary, "."))).Collect();

        Assert.Single(inventory.Libraries);
    }

    [Fact]
    public void Collect_AssignsSameDeterministicIndexesForReversedInput()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        string alternateOne = fixture.CreateLibrary("alternate-one");
        string alternateTwo = fixture.CreateLibrary("alternate-two");
        fixture.WriteAppManifest(primary, 100, name: "Primary", size: null, installDir: null);
        fixture.WriteAppManifest(alternateOne, 200, name: "Alternate One", size: null, installDir: null);
        fixture.WriteAppManifest(alternateTwo, 300, name: "Alternate Two", size: null, installDir: null);

        fixture.WriteLibraryFolders(primary, alternateOne, alternateTwo);
        SteamInventory first = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        fixture.WriteLibraryFolders(primary, alternateTwo, alternateOne);
        SteamInventory second = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal(IndexToAppIds(first), IndexToAppIds(second));
    }

    [Theory]
    [InlineData(@"c:\Steam", "C")]
    [InlineData(@"D:/Games/Steam", "D")]
    [InlineData(@"/tmp/steam", null)]
    [InlineData(@"\\server\share\Steam", null)]
    public void ExtractCanonicalDriveLetter_NormalizesWindowsDriveRoots(string path, string? expected)
    {
        Assert.Equal(expected, WindowsSteamInventoryProvider.ExtractCanonicalDriveLetter(path));
    }

    [Fact]
    public void ExtractCanonicalDriveLetter_ReturnsNullForNonDriveRootedLibraryRoot()
    {
        Assert.Null(WindowsSteamInventoryProvider.ExtractCanonicalDriveLetter(@"\\server\share\SteamLibrary"));
    }

    [Fact]
    public void Parser_ReadsValidFocusedVdf()
    {
        VdfObject parsed = FocusedValveDataParser.Parse("\"libraryfolders\" { \"0\" { \"path\" \"C:\\\\Steam\" } }");

        Assert.Equal("C:\\Steam", parsed.Objects["libraryfolders"].Objects["0"].Values["path"]);
    }

    [Fact]
    public void Parser_IgnoresUnknownKeysByLeavingThemUnconsumedButHarmless()
    {
        VdfObject parsed = FocusedValveDataParser.Parse("\"AppState\" { \"appid\" \"1\" \"unknown\" \"ignored\" \"nested\" { \"x\" \"y\" } }");

        Assert.Equal("1", parsed.Objects["AppState"].Values["appid"]);
        Assert.True(parsed.Objects["AppState"].Values.ContainsKey("unknown"));
        Assert.True(parsed.Objects["AppState"].Objects.ContainsKey("nested"));
    }

    [Fact]
    public void Collect_PreservesPrimaryLibraryWhenMetadataIsMalformed()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteLibraryFoldersRaw(primary, "\"libraryfolders\" { \"1\" {");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Single(inventory.Libraries);
        Assert.Contains("steam.library_metadata_incomplete", inventory.Warnings);
    }

    [Fact]
    public void Collect_AcceptsUsableLibraryMetadataWithUnknownKeys()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        string alternate = fixture.CreateLibrary("alternate");
        fixture.WriteLibraryFolders(primary, alternate);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal(2, inventory.Libraries.Count);
        Assert.DoesNotContain("steam.library_metadata_incomplete", inventory.Warnings);
    }

    [Fact]
    public void Collect_TreatsStructurallyUnusableLibraryMetadataAsIncomplete()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteLibraryFoldersRaw(primary, "\"not_libraryfolders\" { \"0\" { \"path\" \"ignored\" } }");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        SteamLibraryInventory library = Assert.Single(inventory.Libraries);
        Assert.True(library.IsPrimary);
        Assert.Contains("steam.library_metadata_incomplete", inventory.Warnings);
    }

    [Fact]
    public void Collect_UsesValidManifestAppId()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteManifest(primary, "appmanifest_999.acf", "\"AppState\" { \"appid\" \"123\" }");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal(123u, Assert.Single(Assert.Single(inventory.Libraries).Apps).AppId);
    }

    [Fact]
    public void Collect_RecoversAppIdFromCanonicalFilenameWhenMetadataAppIdIsMissing()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteManifest(primary, "appmanifest_456.acf", "\"AppState\" { \"name\" \"Filename App\" }");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal(456u, Assert.Single(Assert.Single(inventory.Libraries).Apps).AppId);
        Assert.Contains("steam.manifest_scan_incomplete", inventory.Warnings);
    }

    [Fact]
    public void Collect_OmitsManifestWithoutReliableAppId()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteManifest(primary, "appmanifest_bad.acf", "\"AppState\" { \"name\" \"No ID\" }");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Empty(Assert.Single(inventory.Libraries).Apps);
        Assert.Contains("steam.manifest_scan_incomplete", inventory.Warnings);
        Assert.DoesNotContain("steam.no_apps_reported", inventory.Warnings);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Collect_ReturnsNullNameWhenNameIsMissingOrBlank(string? name)
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteAppManifest(primary, 10, name: name, size: null, installDir: null);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Null(Assert.Single(Assert.Single(inventory.Libraries).Apps).Name);
    }

    [Fact]
    public void Collect_TrimsNameAndPreservesUnicode()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteAppManifest(primary, 11, name: "  Café Δ  ", size: null, installDir: null);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal("Café Δ", Assert.Single(Assert.Single(inventory.Libraries).Apps).Name);
    }

    [Fact]
    public void Collect_PreservesAppWithNullSizeAndWarningWhenSizeIsMalformed()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteManifest(primary, "appmanifest_12.acf", "\"AppState\" { \"appid\" \"12\" \"SizeOnDisk\" \"many\" }");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Null(Assert.Single(Assert.Single(inventory.Libraries).Apps).SizeOnDiskBytes);
        Assert.Contains("steam.manifest_scan_incomplete", inventory.Warnings);
    }

    [Fact]
    public void Collect_PreservesValidSizeOnDisk()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteAppManifest(primary, 120, name: null, size: 12345, installDir: null);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal(12345ul, Assert.Single(Assert.Single(inventory.Libraries).Apps).SizeOnDiskBytes);
    }

    [Fact]
    public void Collect_ContentPresentTrueWhenInstallDirDirectoryExists()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.CreateContentDirectory(primary, "GameDir");
        fixture.WriteAppManifest(primary, 13, name: null, size: 0, installDir: "GameDir");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.True(Assert.Single(Assert.Single(inventory.Libraries).Apps).ContentPresent);
    }

    [Fact]
    public void Collect_ContentPresentFalseWhenUsableInstallDirDirectoryIsAbsent()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteAppManifest(primary, 14, name: null, size: 999, installDir: "MissingGame");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.False(Assert.Single(Assert.Single(inventory.Libraries).Apps).ContentPresent);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("../escape")]
    [InlineData("/rooted")]
    public void Collect_ContentPresentNullWhenInstallDirIsUnavailableOrUnsafe(string? installDir)
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteAppManifest(primary, 15, name: null, size: 1, installDir: installDir);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Null(Assert.Single(Assert.Single(inventory.Libraries).Apps).ContentPresent);
    }

    [Fact]
    public void Collect_SerializedJsonDoesNotContainFullPathsOrPrimaryProperty()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.CreateContentDirectory(primary, "GameDir");
        fixture.WriteAppManifest(primary, 16, name: "Game", size: 1, installDir: "GameDir");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();
        string json = JsonSerializer.Serialize(inventory, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.DoesNotContain(primary, json, StringComparison.Ordinal);
        Assert.DoesNotContain("GameDir", json, StringComparison.Ordinal);
        Assert.Contains("isPrimary", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"primary\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("isInstalled", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Collect_SortsAppsByAppIdThenName()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteAppManifest(primary, 20, name: "Zulu", size: null, installDir: null, fileAppId: 20);
        fixture.WriteAppManifest(primary, 10, name: "Bravo", size: null, installDir: null, fileAppId: 10);
        fixture.WriteManifest(primary, "appmanifest_21.acf", "\"AppState\" { \"appid\" \"20\" \"name\" \"Alpha\" }");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal([10u, 20u, 20u], Assert.Single(inventory.Libraries).Apps.Select(app => app.AppId));
        Assert.Equal(["Bravo", "Alpha", "Zulu"], Assert.Single(inventory.Libraries).Apps.Select(app => app.Name));
    }

    [Fact]
    public void Collect_PreservesSameAppIdInSeparateLibraries()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        string alternate = fixture.CreateLibrary("alternate");
        fixture.WriteLibraryFolders(primary, alternate);
        fixture.WriteAppManifest(primary, 30, name: "One", size: null, installDir: null);
        fixture.WriteAppManifest(alternate, 30, name: "Two", size: null, installDir: null);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal(2, inventory.Libraries.SelectMany(library => library.Apps).Count(app => app.AppId == 30));
    }

    [Fact]
    public void Collect_PreservesUnavailableConfiguredLibraryRecord()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        string unavailableRoot = fixture.CreateRootWithoutSteamApps("unavailable");
        fixture.WriteLibraryFolders(primary, unavailableRoot);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal(2, inventory.Libraries.Count);
        Assert.Contains(inventory.Libraries, library => !library.IsPrimary && library.Apps.Count == 0);
        Assert.Contains("steam.library_scan_incomplete", inventory.Warnings);
        Assert.DoesNotContain("steam.no_apps_reported", inventory.Warnings);
    }

    [Fact]
    public void Collect_OmitsUnrepresentableConfiguredLibraryRootAndPreservesValidLibraries()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        string alternate = fixture.CreateLibrary("alternate");
        fixture.WriteLibraryFolders(primary, alternate, "bad" + '\0' + "root");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal(2, inventory.Libraries.Count);
        Assert.Contains(inventory.Libraries, library => library.IsPrimary);
        Assert.Contains(inventory.Libraries, library => !library.IsPrimary);
        Assert.Contains("steam.library_scan_incomplete", inventory.Warnings);
        Assert.DoesNotContain("steam.no_apps_reported", inventory.Warnings);
    }

    [Fact]
    public void Collect_MalformedManifestPreservesOtherAppsAndEmitsOneWarning()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteAppManifest(primary, 40, name: "Good", size: null, installDir: null);
        fixture.WriteManifest(primary, "appmanifest_41.acf", "\"AppState\" { \"appid\"");
        fixture.WriteManifest(primary, "appmanifest_bad.acf", "\"AppState\" { \"name\" \"Bad\" }");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal([40u, 41u], Assert.Single(inventory.Libraries).Apps.Select(app => app.AppId));
        Assert.Equal(1, inventory.Warnings.Count(warning => warning == "steam.manifest_scan_incomplete"));
    }

    [Fact]
    public void Collect_DoesNotEmitNoAppsWarningWhenAnyLibraryHasRepresentableApp()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        string alternate = fixture.CreateLibrary("alternate");
        fixture.WriteLibraryFolders(primary, alternate);
        fixture.WriteAppManifest(alternate, 50, name: "Game", size: null, installDir: null);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.DoesNotContain("steam.no_apps_reported", inventory.Warnings);
    }

    [Fact]
    public void Collect_EmitsNoAppsWarningWhenAllLibrariesYieldZeroRepresentableApps()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        string alternate = fixture.CreateLibrary("alternate");
        fixture.WriteLibraryFolders(primary, alternate);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Contains("steam.no_apps_reported", inventory.Warnings);
    }

    [Fact]
    public void Collect_ReturnsDeterministicSortedWarnings()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        string unavailableRoot = fixture.CreateRootWithoutSteamApps("unavailable");
        fixture.WriteLibraryFolders(primary, unavailableRoot);
        fixture.WriteManifest(primary, "appmanifest_bad.acf", "\"AppState\" { \"name\" \"Bad\" }");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Equal(inventory.Warnings.Order(StringComparer.Ordinal), inventory.Warnings);
    }

    private static IReadOnlyDictionary<int, IReadOnlyList<uint>> IndexToAppIds(SteamInventory inventory)
    {
        return inventory.Libraries.ToDictionary(
            static library => library.LibraryIndex,
            static library => (IReadOnlyList<uint>)library.Apps.Select(static app => app.AppId).ToArray());
    }

    private sealed class FakeSteamInstallationSource(string? installPath) : ISteamInstallationSource
    {
        public string? GetInstallPath() => installPath;
    }

    private sealed class TempSteamFixture : IDisposable
    {
        public string Root { get; }

        private TempSteamFixture(string root)
        {
            Root = root;
            Directory.CreateDirectory(root);
        }

        public static TempSteamFixture Create() => new(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));

        public string CreateLibrary(string name)
        {
            string path = CreateRootWithoutSteamApps(name);
            Directory.CreateDirectory(Path.Combine(path, "steamapps"));
            return path;
        }

        public string CreateRootWithoutSteamApps(string name)
        {
            string path = Path.Combine(Root, name);
            Directory.CreateDirectory(path);
            return path;
        }

        public void CreateContentDirectory(string libraryPath, string installDir)
        {
            Directory.CreateDirectory(Path.Combine(libraryPath, "steamapps", "common", installDir));
        }

        public void WriteLibraryFolders(string primary, params string[] libraryPaths)
        {
            string body = string.Join(Environment.NewLine, libraryPaths.Select((path, index) => $"\t\"{index}\"\n\t{{\n\t\t\"path\"\t\"{path.Replace("\\", "\\\\")}\"\n\t\t\"ignored\"\t\"value\"\n\t}}"));
            WriteLibraryFoldersRaw(primary, $"\"libraryfolders\"\n{{\n{body}\n}}");
        }

        public void WriteLibraryFoldersRaw(string primary, string content)
        {
            File.WriteAllText(Path.Combine(primary, "steamapps", "libraryfolders.vdf"), content);
        }

        public void WriteAppManifest(string libraryPath, uint appId, string? name, ulong? size, string? installDir, uint? fileAppId = null)
        {
            List<string> fields = [$"\"appid\"\t\"{appId}\""];
            if (name is not null)
            {
                fields.Add($"\"name\"\t\"{name}\"");
            }

            if (size is not null)
            {
                fields.Add($"\"SizeOnDisk\"\t\"{size}\"");
            }

            if (installDir is not null)
            {
                fields.Add($"\"installdir\"\t\"{installDir}\"");
            }

            WriteManifest(libraryPath, $"appmanifest_{fileAppId ?? appId}.acf", $"\"AppState\"\n{{\n\t{string.Join("\n\t", fields)}\n}}");
        }

        public void WriteManifest(string libraryPath, string fileName, string content)
        {
            File.WriteAllText(Path.Combine(libraryPath, "steamapps", fileName), content);
        }

        public void Dispose()
        {
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }
        }
    }
}
