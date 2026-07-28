using Xunit;
using System.Runtime.ExceptionServices;
using System.Windows;
using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;
using LinDoes.MigrationAssistant.Desktop;

namespace LinDoes.MigrationAssistant.Desktop.Tests;

public sealed class WpfStartupSmokeTests
{
    [Fact]
    public void ShellAndGamesResources_LoadOnStaWithSyntheticData()
    {
        Exception? failure = null;
        Thread thread = new(() =>
        {
            try
            {
                App app = new();
                app.InitializeComponent();
                GamesPageViewModel viewModel = new(new SyntheticReportService());
                Assert.True(viewModel.ScanAsync().GetAwaiter().GetResult());
                MainWindow window = new(viewModel, startInitialScan: false);
                window.Show();
                window.UpdateLayout();

                Assert.Equal("LinDoes Migration Assistant — Games", window.Title);
                Assert.NotNull(window.FindResource("BooleanToVisibilityConverter"));
                Assert.Single(viewModel.Games);
                window.Close();
                app.Shutdown();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "WPF smoke did not tear down within 20 seconds.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private sealed class SyntheticReportService : IGameCompatibilityReportService
    {
        public GameCompatibilityReportSession StartSession()
        {
            SteamInventory inventory = new(
                WindowsSteamInventoryProvider.StableSource,
                new(true, null),
                [new(0, true, null, [new(10, "Synthetic game", null, true)])],
                []);
            return new GameCompatibilityReportService(new SyntheticSteamProvider(inventory), [new SyntheticCompatibilityProvider()]).StartSession();
        }
    }

    private sealed class SyntheticSteamProvider(SteamInventory inventory) : ISteamInventoryProvider
    {
        public SteamInventory Collect() => inventory;
    }

    private sealed class SyntheticCompatibilityProvider : IGameCompatibilityProvider
    {
        public string Name => "synthetic-offline";
        public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request) => GameCompatibilityProviderResult.Success(Name, [new(
            GameCompatibilityStatus.BroadlyCompatible,
            GameCompatibilityEvidenceScope.General,
            new(Name, "synthetic dataset", null, null, null, "1", GameCompatibilityConfidence.High, $"steam_app:{request.SteamAppId}"),
            null, null, null, false)]);
    }
}
