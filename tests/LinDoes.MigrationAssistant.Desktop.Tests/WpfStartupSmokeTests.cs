using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;
using LinDoes.MigrationAssistant.Desktop;
using Xunit;

namespace LinDoes.MigrationAssistant.Desktop.Tests;

public sealed class WpfStartupSmokeTests
{
    [Fact]
    public void ActualStartupLifecycle_ShowsShellBeforeAutomaticSyntheticScan_ThenPublishesAndRestoresVirtualizedFocus()
    {
        Exception? failure = null;
        bool shellVisibleBeforeScanWasReleased = false;
        HashSet<string> liveRegionNotifications = [];
        bool subscribedToLiveRegions = false;
        Thread thread = new(() =>
        {
            SyntheticReportService service = new();
            try
            {
                SyntheticHardwareService hardwareService = new();
                App app = new(() => service, () => hardwareService);
                app.InitializeComponent();
                app.Activated += (_, _) =>
                {
                    if (subscribedToLiveRegions || app.MainWindow is not MainWindow window) return;
                    window.LiveRegionNotifier.NotificationRaised += element =>
                        liveRegionNotifications.Add(System.Windows.Automation.AutomationProperties.GetName(element));
                    subscribedToLiveRegions = true;
                };
                DispatcherTimer monitor = new(DispatcherPriority.Background, app.Dispatcher)
                {
                    Interval = TimeSpan.FromMilliseconds(10)
                };
                monitor.Tick += async (_, _) =>
                {
                    try
                    {
                        if (app.MainWindow is not MainWindow window) return;
                        if (!service.Started.IsSet) return;

                        if (!service.ScanReleased)
                        {
                            shellVisibleBeforeScanWasReleased = window.IsVisible;
                            service.ReleaseScan();
                            return;
                        }

                        GamesPageViewModel viewModel = (GamesPageViewModel)window.DataContext;
                        if (!viewModel.HasCompletedReport) return;

                        monitor.Stop();
                        Assert.Equal(200, viewModel.Games.Count);
                        Assert.Equal(200u, viewModel.Games[^1].SteamAppId);
                        viewModel.SetImportance(200, GameImportance.Critical);
                        Assert.Equal(200u, viewModel.Games[0].SteamAppId);
                        Assert.True(await window.RestoreImportanceFocusAsync(200));
                        ComboBox focused = Assert.IsType<ComboBox>(Keyboard.FocusedElement);
                        Assert.Equal(200u, focused.Tag);
                        Assert.Equal("Importance for Synthetic game 200, Steam App ID 200", AutomationName(focused));
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Contains("Scan status updates", liveRegionNotifications);
                        Assert.Contains("Importance update summary", liveRegionNotifications);
                        Assert.Equal(Visibility.Collapsed, window.ScanFailureBorder.Visibility);
                        Assert.Equal(2, window.PageNavigation.Items.Count);
                        Assert.Equal("Games", Assert.IsType<TabItem>(window.PageNavigation.Items[0]).Header);
                        Assert.Equal("Hardware", Assert.IsType<TabItem>(window.PageNavigation.Items[1]).Header);
                        window.HardwareTab.IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        for (int attempt = 0; attempt < 20 && !window.HardwareViewModel.HasCompletedReport; attempt++)
                        {
                            await Task.Delay(10);
                            await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        }
                        Assert.True(window.HardwareViewModel.HasCompletedReport);
                        Assert.Equal(1, hardwareService.Count);
                        Assert.Equal(1, service.Count);
                        Assert.Equal(2, window.HardwareViewModel.Devices.Count);
                        Assert.True(VirtualizingPanel.GetIsVirtualizing(window.HardwareList));
                        Assert.Equal(VirtualizationMode.Recycling, VirtualizingPanel.GetVirtualizationMode(window.HardwareList));
                        Assert.IsType<HardwareDeviceViewModel>(window.HardwareList.Items[0]);
                        Assert.IsType<HardwareDeviceViewModel>(window.HardwareList.Items[1]);
                        Assert.IsType<TabItem>(window.PageNavigation.Items[0]).IsSelected = true;
                        window.HardwareTab.IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Equal(1, hardwareService.Count);
                        Assert.Equal(1, service.Count);
                        NullOrEmptyToVisibilityConverter converter = Assert.IsType<NullOrEmptyToVisibilityConverter>(window.FindResource("NullOrEmptyToVisibilityConverter"));
                        Assert.Equal(Visibility.Collapsed, converter.Convert(null, typeof(Visibility), null, System.Globalization.CultureInfo.InvariantCulture));
                        Assert.Equal(Visibility.Collapsed, converter.Convert(string.Empty, typeof(Visibility), null, System.Globalization.CultureInfo.InvariantCulture));
                        Assert.Equal(Visibility.Visible, converter.Convert("A safe failure", typeof(Visibility), null, System.Globalization.CultureInfo.InvariantCulture));
                        Assert.NotNull(window.FindResource("BooleanToVisibilityConverter"));
                        window.Close();
                        app.Shutdown();
                    }
                    catch (Exception exception)
                    {
                        failure = exception;
                        monitor.Stop();
                        app.Shutdown(-1);
                    }
                };
                monitor.Start();

                int exitCode = app.Run();
                Assert.Equal(0, exitCode);
                Assert.True(service.Started.IsSet);
                Assert.True(shellVisibleBeforeScanWasReleased);
                Assert.True(service.ReturnedReport);
            }
            catch (Exception exception)
            {
                failure ??= exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "WPF startup smoke did not tear down within 30 seconds.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private static string AutomationName(DependencyObject element) => System.Windows.Automation.AutomationProperties.GetName(element);

    private sealed class SyntheticReportService : IGameCompatibilityReportService
    {
        private readonly ManualResetEventSlim release = new(false);
        public ManualResetEventSlim Started { get; } = new(false);
        public bool ScanReleased { get; private set; }
        public bool ReturnedReport { get; private set; }
        public int Count { get; private set; }

        public void ReleaseScan()
        {
            ScanReleased = true;
            release.Set();
        }

        public GameCompatibilityReportSession StartSession()
        {
            Count++;
            Started.Set();
            release.Wait(TimeSpan.FromSeconds(10));
            if (!ScanReleased) throw new TimeoutException("Synthetic scan was not released after the visible-shell assertion.");

            SteamAppInventory[] apps = Enumerable.Range(1, 200)
                .Select(index => new SteamAppInventory((uint)index, $"Synthetic game {index}", null, true))
                .ToArray();
            SteamInventory inventory = new(
                WindowsSteamInventoryProvider.StableSource,
                new(true, null),
                [new(0, true, null, apps)],
                []);
            ReturnedReport = true;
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
            GameCompatibilityStatus.Unknown,
            GameCompatibilityEvidenceScope.General,
            new(Name, "synthetic dataset", null, null, null, "1", GameCompatibilityConfidence.High, $"steam_app:{request.SteamAppId}"),
            null, null, null, false)]);
    }

    private sealed class SyntheticHardwareService : IHardwareCompatibilityReportService
    {
        public int Count { get; private set; }
        public HardwareCompatibilityReportSnapshot Scan()
        {
            Count++;
            HardwareProvenancePresentation provenance = new("synthetic-catalog", "high", "PCI 1234:5678", "2026-01-01", "Synthetic safe note", "test-v1");
            return new([
                new("Synthetic matched device", "PCI 1234:5678", "Matched", [new("graphics", "full", "Provenance available", provenance)]),
                new("Synthetic unmatched device", "USB FFFF:FFFF", "No matching compatibility record.", [])
            ]);
        }
    }
}
