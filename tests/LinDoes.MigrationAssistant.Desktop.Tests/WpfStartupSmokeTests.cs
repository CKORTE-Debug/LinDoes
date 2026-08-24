using System.Runtime.ExceptionServices;
using System.IO;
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
                int hardwareFactoryCalls = 0;
                SyntheticReadinessService readinessService = new();
                App app = new(() => service, () =>
                {
                    hardwareFactoryCalls++;
                    return hardwareFactoryCalls == 1
                        ? throw new InvalidDataException(@"C:\Users\Alice\catalog.json token=secret")
                        : hardwareService;
                }, () => readinessService);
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
                            window.HardwareTab.IsSelected = true;
                            await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                            Assert.True(window.HardwareViewModel.IsScanning);
                            Assert.Equal(0, hardwareFactoryCalls);
                            Assert.Equal(0, hardwareService.Count);
                            service.ReleaseScan();
                            return;
                        }

                        GamesPageViewModel viewModel = (GamesPageViewModel)window.DataContext;
                        if (!viewModel.HasCompletedReport) return;
                        if (window.HardwareViewModel.IsScanning) return;

                        monitor.Stop();
                        Assert.True(window.IsVisible);
                        Assert.False(window.HardwareViewModel.HasCompletedReport);
                        Assert.Empty(window.HardwareViewModel.Devices);
                        Assert.Equal(1, hardwareFactoryCalls);
                        Assert.Equal(0, hardwareService.Count);
                        Assert.Equal(HardwarePageViewModel.SafeScanFailureMessage, window.HardwareViewModel.ScanFailureMessage);
                        Assert.DoesNotContain("Alice", window.HardwareViewModel.ScanStatusText, StringComparison.OrdinalIgnoreCase);
                        Assert.DoesNotContain("token", window.HardwareViewModel.ScanStatusText, StringComparison.OrdinalIgnoreCase);

                        Assert.Equal(200, viewModel.Games.Count);
                        Assert.Equal(200u, viewModel.Games[^1].SteamAppId);
                        Assert.IsType<TabItem>(window.PageNavigation.Items[0]).IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Same(window.GamesPageHeading, Keyboard.FocusedElement);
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
                        Assert.Equal(3, window.PageNavigation.Items.Count);
                        Assert.Equal("Games", Assert.IsType<TabItem>(window.PageNavigation.Items[0]).Header);
                        Assert.Equal("Hardware", Assert.IsType<TabItem>(window.PageNavigation.Items[1]).Header);
                        Assert.Equal("Windows Readiness", Assert.IsType<TabItem>(window.PageNavigation.Items[2]).Header);
                        window.HardwareTab.IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Same(window.HardwarePageHeading, Keyboard.FocusedElement);
                        for (int attempt = 0; attempt < 20 && !window.HardwareViewModel.HasCompletedReport; attempt++)
                        {
                            await Task.Delay(10);
                            await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        }
                        Assert.True(window.HardwareViewModel.HasCompletedReport);
                        Assert.Equal(1, hardwareService.Count);
                        Assert.Equal(2, hardwareFactoryCalls);
                        Assert.Equal(1, service.Count);
                        Assert.Equal(2, window.HardwareViewModel.Devices.Count);
                        Assert.True(VirtualizingPanel.GetIsVirtualizing(window.HardwareList));
                        Assert.Equal(VirtualizationMode.Recycling, VirtualizingPanel.GetVirtualizationMode(window.HardwareList));
                        Assert.IsType<HardwareDeviceViewModel>(window.HardwareList.Items[0]);
                        Assert.IsType<HardwareDeviceViewModel>(window.HardwareList.Items[1]);
                        window.HardwareList.UpdateLayout();
                        ListViewItem firstDevice = Assert.IsType<ListViewItem>(window.HardwareList.ItemContainerGenerator.ContainerFromIndex(0));
                        ListBox firstCapabilities = Assert.Single(Descendants<ListBox>(firstDevice), list => !ReferenceEquals(list, window.HardwareList));
                        Assert.Equal(320d, firstCapabilities.MaxHeight);
                        Assert.True(VirtualizingPanel.GetIsVirtualizing(firstCapabilities));
                        Assert.Equal(VirtualizationMode.Recycling, VirtualizingPanel.GetVirtualizationMode(firstCapabilities));
                        firstCapabilities.UpdateLayout();
                        ListBoxItem documentedCapability = Assert.IsType<ListBoxItem>(firstCapabilities.ItemContainerGenerator.ContainerFromIndex(0));
                        Border capabilityCard = Assert.Single(Descendants<Border>(documentedCapability), border => AutomationName(border).StartsWith("Capability:", StringComparison.Ordinal));
                        Assert.Equal("Capability: capability 1; Compatibility: Full", AutomationName(capabilityCard));
                        Assert.Equal(Visibility.Visible, Assert.Single(Descendants<Expander>(documentedCapability)).Visibility);

                        ListViewItem secondDevice = Assert.IsType<ListViewItem>(window.HardwareList.ItemContainerGenerator.ContainerFromIndex(1));
                        ListBox secondCapabilities = Assert.Single(Descendants<ListBox>(secondDevice), list => !ReferenceEquals(list, window.HardwareList));
                        secondCapabilities.UpdateLayout();
                        ListBoxItem undocumentedCapability = Assert.IsType<ListBoxItem>(secondCapabilities.ItemContainerGenerator.ContainerFromIndex(0));
                        Assert.Equal(Visibility.Collapsed, Assert.Single(Descendants<Expander>(undocumentedCapability)).Visibility);
                        Assert.IsType<TabItem>(window.PageNavigation.Items[0]).IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Same(window.GamesPageHeading, Keyboard.FocusedElement);
                        window.HardwareTab.IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Same(window.HardwarePageHeading, Keyboard.FocusedElement);
                        Assert.Equal(1, hardwareService.Count);
                        Assert.Equal(1, service.Count);
                        window.ReadinessTab.IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Same(window.ReadinessPageHeading, Keyboard.FocusedElement);
                        for (int attempt = 0; attempt < 20 && !window.ReadinessViewModel.HasCompletedReport; attempt++)
                        {
                            await Task.Delay(10);
                            await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        }
                        Assert.True(window.ReadinessViewModel.HasCompletedReport);
                        Assert.Equal(1, readinessService.Count);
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

    private static IEnumerable<T> Descendants<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match) yield return match;
            foreach (T descendant in Descendants<T>(child)) yield return descendant;
        }
    }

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
            HardwareCapabilityPresentation[] capabilities = Enumerable.Range(1, 200)
                .Select(index => new HardwareCapabilityPresentation($"capability {index}", "full", "Provenance available", provenance))
                .ToArray();
            return new([
                new("Synthetic matched device", "PCI 1234:5678", "Matched", capabilities),
                new("Synthetic unknown device", "USB FFFF:FFFF", "Matched", [new("input", "unknown", "No provenance available", null)])
            ]);
        }
    }

    private sealed class SyntheticReadinessService : IWindowsReadinessReportService
    {
        public int Count { get; private set; }
        public WindowsReadinessReportSnapshot Scan()
        {
            Count++;
            return new(
                new("uefi", "UEFI", "enabled", "Enabled"),
                [new(0, "0", 1073741824, "1 GiB (1073741824 bytes)", "gpt", "Gpt", "Yes", "Unknown", "No", "No", [new(1, 1048576, "1 MiB (1048576 bytes)", 1048576, "1 MiB (1048576 bytes)", "C", "Unknown", "Yes", "{00000000-0000-0000-0000-000000000000}", null)])],
                [new("C", "operating_system", "Operating system", "off", "Off", "fully_encrypted", "Fully encrypted", "unlocked", "Unlocked")],
                [new("storage.layout_incomplete", "Some storage layout observations could not be read.")]);
        }
    }
}
