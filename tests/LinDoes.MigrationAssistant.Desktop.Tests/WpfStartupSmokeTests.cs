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
                int readinessFactoryCalls = 0;
                bool queuedScansRequested = false;
                App app = new(() => service, () =>
                {
                    hardwareFactoryCalls++;
                    return hardwareFactoryCalls == 1
                        ? throw new InvalidDataException(@"C:\Users\Alice\catalog.json token=secret")
                        : hardwareService;
                }, () =>
                {
                    int call = Interlocked.Increment(ref readinessFactoryCalls);
                    return call == 1
                        ? throw new InvalidOperationException(@"C:\Users\Alice\bitlocker-recovery.txt token=secret")
                        : readinessService;
                });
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
                            if (queuedScansRequested) return;
                            queuedScansRequested = true;
                            shellVisibleBeforeScanWasReleased = window.IsVisible;

                            // Overview is the startup page and requests every missing scan through the shared coordinator.
                            Assert.True(window.OverviewTab.IsSelected);
                            Assert.True(window.HardwareViewModel.IsScanning);
                            Assert.True(window.ReadinessViewModel.IsScanning);
                            Assert.False(window.OverviewViewModel.CanScanAll);

                            window.HardwareTab.IsSelected = true;
                            await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                            Assert.True(window.HardwareViewModel.IsScanning);
                            Assert.Equal(0, hardwareFactoryCalls);
                            Assert.Equal(0, hardwareService.Count);

                            // Readiness must queue behind the active Games scan on the shared coordinator.
                            window.ReadinessTab.IsSelected = true;
                            await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                            Assert.True(window.ReadinessViewModel.IsScanning);
                            Assert.False(window.ReadinessViewModel.CanScan);
                            Assert.Equal(0, Volatile.Read(ref readinessFactoryCalls));
                            Assert.Equal(0, readinessService.Count);
                            service.ReleaseScan();
                            return;
                        }

                        GamesPageViewModel viewModel = (GamesPageViewModel)window.DataContext;
                        if (!viewModel.HasCompletedReport) return;
                        if (window.HardwareViewModel.IsScanning) return;
                        if (window.ReadinessViewModel.IsScanning) return;

                        monitor.Stop();
                        Assert.True(window.IsVisible);
                        Assert.False(window.HardwareViewModel.HasCompletedReport);
                        Assert.Empty(window.HardwareViewModel.Devices);
                        Assert.Equal(1, hardwareFactoryCalls);
                        Assert.Equal(0, hardwareService.Count);
                        Assert.Equal(HardwarePageViewModel.SafeScanFailureMessage, window.HardwareViewModel.ScanFailureMessage);
                        Assert.DoesNotContain("Alice", window.HardwareViewModel.ScanStatusText, StringComparison.OrdinalIgnoreCase);
                        Assert.DoesNotContain("token", window.HardwareViewModel.ScanStatusText, StringComparison.OrdinalIgnoreCase);

                        // The first readiness factory call failed safely: no report is fabricated and no raw text leaks.
                        Assert.False(window.ReadinessViewModel.HasCompletedReport);
                        Assert.Null(window.ReadinessViewModel.Report);
                        Assert.Equal(1, Volatile.Read(ref readinessFactoryCalls));
                        Assert.Equal(0, readinessService.Count);
                        Assert.Equal(WindowsReadinessPageViewModel.SafeScanFailureMessage, window.ReadinessViewModel.ScanFailureMessage);
                        Assert.DoesNotContain("Alice", window.ReadinessViewModel.ScanStatusText, StringComparison.OrdinalIgnoreCase);
                        Assert.DoesNotContain("token", window.ReadinessViewModel.ScanStatusText, StringComparison.OrdinalIgnoreCase);

                        // Overview reports the failed sections as coverage, never as fabricated data.
                        Assert.Contains(window.OverviewViewModel.CoverageItems, item => item.Section == OverviewSection.Hardware && item.Text.Contains("could not be completed", StringComparison.Ordinal));
                        Assert.Contains(window.OverviewViewModel.CoverageItems, item => item.Section == OverviewSection.Readiness && item.Text.Contains("could not be completed", StringComparison.Ordinal));
                        Assert.DoesNotContain(window.OverviewViewModel.CoverageItems, item => item.Text.Contains("Alice", StringComparison.OrdinalIgnoreCase));

                        Assert.Equal(200, viewModel.Games.Count);
                        Assert.Equal(200u, viewModel.Games[^1].SteamAppId);
                        window.GamesTab.IsSelected = true;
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
                        Assert.Equal(4, window.PageNavigation.Items.Count);
                        Assert.Equal("Overview", Assert.IsType<TabItem>(window.PageNavigation.Items[0]).Header);
                        Assert.Equal("Games", Assert.IsType<TabItem>(window.PageNavigation.Items[1]).Header);
                        Assert.Equal("Hardware", Assert.IsType<TabItem>(window.PageNavigation.Items[2]).Header);
                        Assert.Equal("Windows Readiness", Assert.IsType<TabItem>(window.PageNavigation.Items[3]).Header);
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
                        window.GamesTab.IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Same(window.GamesPageHeading, Keyboard.FocusedElement);
                        window.HardwareTab.IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Same(window.HardwarePageHeading, Keyboard.FocusedElement);
                        Assert.Equal(1, hardwareService.Count);
                        Assert.Equal(1, service.Count);

                        // Deliberate navigation to Readiness after the safe failure retries and publishes the synthetic report.
                        window.ReadinessTab.IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Same(window.ReadinessPageHeading, Keyboard.FocusedElement);
                        for (int attempt = 0; attempt < 50 && !window.ReadinessViewModel.HasCompletedReport; attempt++)
                        {
                            await Task.Delay(10);
                            await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        }
                        Assert.True(window.ReadinessViewModel.HasCompletedReport);
                        Assert.Null(window.ReadinessViewModel.ScanFailureMessage);
                        Assert.Equal(1, readinessService.Count);
                        Assert.Equal(2, Volatile.Read(ref readinessFactoryCalls));
                        Assert.Same(window.ReadinessPageHeading, Keyboard.FocusedElement);
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Contains("Windows Readiness scan status updates", liveRegionNotifications);

                        WindowsReadinessReportSnapshot readiness = Assert.IsType<WindowsReadinessReportSnapshot>(window.ReadinessViewModel.Report);
                        window.UpdateLayout();
                        Assert.Equal(Visibility.Visible, window.ReadinessReportScroller.Visibility);
                        Assert.Equal(Visibility.Collapsed, window.ReadinessScanFailureBorder.Visibility);
                        Assert.Equal("Boot mode: UEFI", AutomationName(window.ReadinessBootModeText));
                        Assert.Equal("Secure Boot: Enabled", AutomationName(window.ReadinessSecureBootText));
                        Assert.Contains(Descendants<Border>(window.ReadinessWarningsList), border => AutomationName(border) == readiness.Warnings[0].AutomationName);

                        Assert.True(VirtualizingPanel.GetIsVirtualizing(window.ReadinessDiskList));
                        Assert.Equal(VirtualizationMode.Recycling, VirtualizingPanel.GetVirtualizationMode(window.ReadinessDiskList));
                        window.ReadinessDiskList.UpdateLayout();
                        ListBoxItem diskRow = Assert.IsType<ListBoxItem>(window.ReadinessDiskList.ItemContainerGenerator.ContainerFromIndex(0));
                        Assert.Equal(readiness.Disks[0].AutomationName, AutomationName(diskRow));
                        Assert.StartsWith("Disk 0; ", AutomationName(diskRow), StringComparison.Ordinal);
                        Assert.Contains("Partition style: GPT", AutomationName(diskRow), StringComparison.Ordinal);
                        Assert.Contains("System: Unknown", AutomationName(diskRow), StringComparison.Ordinal);
                        Expander partitions = Assert.Single(Descendants<Expander>(diskRow));
                        Assert.Equal("Partition details for Disk 0", AutomationName(partitions));

                        Assert.True(VirtualizingPanel.GetIsVirtualizing(window.ReadinessBitLockerList));
                        Assert.Equal(VirtualizationMode.Recycling, VirtualizingPanel.GetVirtualizationMode(window.ReadinessBitLockerList));
                        window.ReadinessBitLockerList.UpdateLayout();
                        ListBoxItem volumeRow = Assert.IsType<ListBoxItem>(window.ReadinessBitLockerList.ItemContainerGenerator.ContainerFromIndex(0));
                        Assert.Equal(readiness.BitLockerVolumes[0].AutomationName, AutomationName(volumeRow));
                        Assert.Contains("Protection status: Off", AutomationName(volumeRow), StringComparison.Ordinal);
                        Assert.Contains("Conversion status: Fully encrypted", AutomationName(volumeRow), StringComparison.Ordinal);

                        // Navigating away and back after completion must not rescan any page.
                        window.GamesTab.IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        window.ReadinessTab.IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Same(window.ReadinessPageHeading, Keyboard.FocusedElement);
                        Assert.False(window.ReadinessViewModel.IsScanning);
                        Assert.Equal(1, readinessService.Count);
                        Assert.Equal(2, Volatile.Read(ref readinessFactoryCalls));
                        Assert.Equal(1, hardwareService.Count);
                        Assert.Equal(1, service.Count);

                        // Overview after every section completed: no rescans, typed summary, navigation to evidence.
                        window.OverviewTab.IsSelected = true;
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.Same(window.OverviewPage.Heading, Keyboard.FocusedElement);
                        Assert.False(window.OverviewViewModel.IsAnyScanning);
                        Assert.Equal(1, readinessService.Count);
                        Assert.Equal(1, hardwareService.Count);
                        Assert.Equal(1, service.Count);
                        OverviewSnapshot overview = window.OverviewViewModel.Snapshot;
                        Assert.Equal(viewModel.Highlights.Count, overview.AttentionItems.Count);
                        Assert.All(overview.AttentionItems, item => Assert.Equal(OverviewSection.Games, item.Target));
                        Assert.Contains(overview.CoverageItems, item => item.Section == OverviewSection.Readiness);
                        Assert.Contains(overview.CoverageItems, item => item.Section == OverviewSection.Hardware && item.Text.Contains("unknown compatibility", StringComparison.Ordinal));
                        Assert.Equal(overview.AttentionItems.Count > 0 ? OverviewHeadingState.NeedsAttention : OverviewHeadingState.SomeInformationUnknown, overview.HeadingState);
                        Assert.Equal(4, overview.Cards.Count);
                        window.UpdateLayout();
                        Assert.Equal(overview.AttentionItems.Count, window.OverviewPage.AttentionList.Items.Count);
                        Assert.True(VirtualizingPanel.GetIsVirtualizing(window.OverviewPage.AttentionList));
                        Assert.True(VirtualizingPanel.GetIsVirtualizing(window.OverviewPage.CoverageList));
                        Assert.Equal(overview.HeadingText, window.OverviewPage.HeadingStateLiveRegion.Text);
                        Assert.Contains("Overview summary updates", liveRegionNotifications);
                        window.OverviewPage.CoverageList.UpdateLayout();
                        ListBoxItem coverageRow = Assert.IsType<ListBoxItem>(window.OverviewPage.CoverageList.ItemContainerGenerator.ContainerFromIndex(0));
                        Assert.StartsWith("Coverage, ", AutomationName(coverageRow), StringComparison.Ordinal);

                        window.OverviewViewModel.RequestNavigation(OverviewSection.Hardware);
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.True(window.HardwareTab.IsSelected);
                        Assert.Same(window.HardwarePageHeading, Keyboard.FocusedElement);
                        window.OverviewViewModel.RequestNavigation(OverviewSection.Readiness);
                        await window.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Background);
                        Assert.True(window.ReadinessTab.IsSelected);
                        Assert.Same(window.ReadinessPageHeading, Keyboard.FocusedElement);
                        Assert.Equal(1, readinessService.Count);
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
        private int count;
        public int Count => Volatile.Read(ref count);

        public WindowsReadinessReportSnapshot Scan()
        {
            Interlocked.Increment(ref count);
            ReadinessPartition efi = new(1, 1048576UL, 104857600UL, null, null, true, "C12A7328-F81F-11D2-BA4B-00A0C93EC93B", null);
            ReadinessPartition windows = new(2, 105906176UL, 967835648UL, "C", true, null, "EBD0A0A2-B9E5-4433-87C0-68B6B72699C7", null);
            ReadinessDisk disk = new(0, 1073741824UL, "gpt", true, null, false, false, [efi, windows]);
            ReadinessInventory inventory = new(
                WindowsReadinessInventoryProvider.StableSource,
                new FirmwareReadiness("uefi", "enabled"),
                [disk],
                new BitLockerReadiness([new BitLockerReadinessVolume("C", "operating_system", "off", "fully_encrypted", "unlocked")]),
                ["storage.layout_incomplete"]);
            return WindowsReadinessReportService.Project(inventory);
        }
    }
}
