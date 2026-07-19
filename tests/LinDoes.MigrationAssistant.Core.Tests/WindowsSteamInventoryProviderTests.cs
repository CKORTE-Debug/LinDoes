using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class WindowsSteamInventoryProviderTests
{
    [Fact]
    public void Constructor_ThrowsPlatformNotSupportedExceptionOnNonWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        PlatformNotSupportedException exception = Assert.Throws<PlatformNotSupportedException>(() => new WindowsSteamInventoryProvider());

        Assert.Contains("Windows Steam inventory requires Windows", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Collect_ReturnsClientNotFoundWhenSteamIsAbsent()
    {
        WindowsSteamInventoryProvider provider = new(new FakeSteamInstallationSource(null));

        SteamInventory inventory = provider.Collect();

        Assert.Equal(WindowsSteamInventoryProvider.StableSource, inventory.Source);
        Assert.False(inventory.Client.Detected);
        Assert.Empty(inventory.Libraries);
        Assert.Equal(["steam.client_not_found"], inventory.Warnings);
    }

    [Fact]
    public void Collect_DetectsPrimaryAndAlternateLibrariesWithSortedPathFreeIndexesAndApps()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        string alternate = fixture.CreateLibrary("alternate");
        fixture.WriteLibraryFolders(primary, alternate, primary);
        fixture.WriteManifest(primary, 20, "Second", 200);
        fixture.WriteManifest(alternate, 10, "First", 100);
        fixture.WriteManifest(alternate, 20, "Duplicate", 300);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.True(inventory.Client.Detected);
        Assert.Equal(2, inventory.Libraries.Count);
        Assert.All(inventory.Libraries, library => Assert.True(library.LibraryIndex is 0 or 1));
        Assert.DoesNotContain(inventory.Warnings, warning => warning.Contains("incomplete", StringComparison.Ordinal));
        Assert.Equal([10u, 20u], inventory.Libraries.SelectMany(library => library.Apps).Select(app => app.AppId).Distinct().Order());
        Assert.Equal(3, inventory.Libraries.SelectMany(library => library.Apps).Count());
        Assert.All(inventory.Libraries.SelectMany(library => library.Apps), app => Assert.True(app.ContentPresent));
    }

    [Fact]
    public void Collect_PreservesPrimaryLibraryWhenAlternateLibraryMetadataIsMalformed()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        File.WriteAllText(Path.Combine(primary, "steamapps", "libraryfolders.vdf"), "\"libraryfolders\" { \"1\" {");
        fixture.WriteManifest(primary, 30, "Primary", 0);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        SteamLibraryInventory library = Assert.Single(inventory.Libraries);
        Assert.True(library.Primary);
        Assert.Equal(30u, Assert.Single(library.Apps).AppId);
        Assert.Contains("steam.library_metadata_incomplete", inventory.Warnings);
    }

    [Fact]
    public void Collect_PreservesSuccessfulLibrariesWhenOneLibraryIsUnavailable()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        string missing = Path.Combine(fixture.Root, "missing");
        fixture.WriteLibraryFolders(primary, missing);
        fixture.WriteManifest(primary, 40, "Primary", 1);

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Contains(inventory.Libraries, library => library.Primary && library.Apps.Any(app => app.AppId == 40));
        Assert.Contains("steam.library_scan_incomplete", inventory.Warnings);
    }

    [Fact]
    public void Collect_HandlesMalformedManifestsLocallyAndEmitsOneWarning()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");
        fixture.WriteManifest(primary, 50, "Good", 5);
        File.WriteAllText(Path.Combine(primary, "steamapps", "appmanifest_60.acf"), "\"AppState\" { \"appid\"");
        File.WriteAllText(Path.Combine(primary, "steamapps", "appmanifest_bad.acf"), "\"AppState\" { \"name\" \"Bad\" }");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        SteamLibraryInventory library = Assert.Single(inventory.Libraries);
        Assert.Equal([50u, 60u], library.Apps.Select(app => app.AppId).Order());
        Assert.Equal(1, inventory.Warnings.Count(warning => warning == "steam.manifest_scan_incomplete"));
    }

    [Fact]
    public void Collect_ReportsNoAppsWithoutInferringOwnership()
    {
        using TempSteamFixture fixture = TempSteamFixture.Create();
        string primary = fixture.CreateLibrary("primary");

        SteamInventory inventory = new WindowsSteamInventoryProvider(new FakeSteamInstallationSource(primary)).Collect();

        Assert.Empty(Assert.Single(inventory.Libraries).Apps);
        Assert.Contains("steam.no_apps_reported", inventory.Warnings);
    }

    private sealed class FakeSteamInstallationSource(string? installPath) : ISteamInstallationSource
    {
        public string? GetInstallPath() => installPath;
    }

    private sealed class TempSteamFixture : IDisposable
    {
        public string Root { get; }

        private TempSteamFixture(string root) => Root = root;

        public static TempSteamFixture Create() => new(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));

        public string CreateLibrary(string name)
        {
            string path = Path.Combine(Root, name);
            Directory.CreateDirectory(Path.Combine(path, "steamapps"));
            return path;
        }

        public void WriteLibraryFolders(string primary, params string[] libraryPaths)
        {
            string body = string.Join(Environment.NewLine, libraryPaths.Select((path, index) => $"\t\"{index}\"\n\t{{\n\t\t\"path\"\t\"{path.Replace("\\", "\\\\")}\"\n\t}}"));
            File.WriteAllText(Path.Combine(primary, "steamapps", "libraryfolders.vdf"), $"\"libraryfolders\"\n{{\n{body}\n}}");
        }

        public void WriteManifest(string libraryPath, uint appId, string name, ulong size)
        {
            File.WriteAllText(Path.Combine(libraryPath, "steamapps", $"appmanifest_{appId}.acf"), $"\"AppState\"\n{{\n\t\"appid\"\t\"{appId}\"\n\t\"name\"\t\"{name}\"\n\t\"SizeOnDisk\"\t\"{size}\"\n}}");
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
