using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Desktop;

public partial class MainWindow : Window
{
    private readonly LiveRegionAutomationNotifier liveRegionNotifier;

    public MainWindow(GamesPageViewModel viewModel, HardwarePageViewModel hardwareViewModel, WindowsReadinessPageViewModel readinessViewModel)
        : this(viewModel, hardwareViewModel, readinessViewModel, new LiveRegionAutomationNotifier())
    {
    }

    internal MainWindow(GamesPageViewModel viewModel, HardwarePageViewModel hardwareViewModel, WindowsReadinessPageViewModel readinessViewModel, LiveRegionAutomationNotifier liveRegionNotifier)
    {
        InitializeComponent();
        DataContext = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        HardwareViewModel = hardwareViewModel ?? throw new ArgumentNullException(nameof(hardwareViewModel));
        HardwareRoot.DataContext = HardwareViewModel;
        ReadinessViewModel = readinessViewModel ?? throw new ArgumentNullException(nameof(readinessViewModel));
        ReadinessRoot.DataContext = ReadinessViewModel;
        this.liveRegionNotifier = liveRegionNotifier ?? throw new ArgumentNullException(nameof(liveRegionNotifier));

        OverviewViewModel = new OverviewPageViewModel(viewModel, HardwareViewModel, ReadinessViewModel);
        OverviewPage = new OverviewPage(OverviewViewModel);
        GamesTab = (TabItem)PageNavigation.Items[0];
        OverviewTab = new TabItem { Header = "Overview", Content = OverviewPage };
        AutomationProperties.SetName(OverviewTab, "Overview page");
        AutomationProperties.SetHelpText(OverviewTab, "Read-only migration summary across games, hardware, and Windows readiness");
        PageNavigation.Items.Insert(0, OverviewTab);
        PageNavigation.SelectedItem = OverviewTab;

        viewModel.PropertyChanged += ViewModel_PropertyChanged;
        HardwareViewModel.PropertyChanged += HardwareViewModel_PropertyChanged;
        ReadinessViewModel.PropertyChanged += ReadinessViewModel_PropertyChanged;
        OverviewViewModel.PropertyChanged += OverviewViewModel_PropertyChanged;
        OverviewViewModel.NavigationRequested += Navigate;
        ContentRendered += MainWindow_ContentRendered;
    }

    private GamesPageViewModel ViewModel => (GamesPageViewModel)DataContext;
    internal HardwarePageViewModel HardwareViewModel { get; }
    internal WindowsReadinessPageViewModel ReadinessViewModel { get; }
    internal OverviewPageViewModel OverviewViewModel { get; }
    internal OverviewPage OverviewPage { get; }
    internal TabItem OverviewTab { get; }
    internal TabItem GamesTab { get; }
    internal LiveRegionAutomationNotifier LiveRegionNotifier => liveRegionNotifier;

    internal void Navigate(OverviewSection target)
    {
        switch (target)
        {
            case OverviewSection.Games:
                GamesTab.IsSelected = true;
                break;
            case OverviewSection.Hardware:
                HardwareTab.IsSelected = true;
                break;
            case OverviewSection.Readiness:
                ReadinessTab.IsSelected = true;
                break;
            default:
                if (OverviewTab.IsSelected)
                {
                    OverviewPage.CoverageHeading.BringIntoView();
                    OverviewPage.CoverageHeading.Focus();
                }
                else
                {
                    OverviewTab.IsSelected = true;
                }

                break;
        }
    }

    private async void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GamesPageViewModel.ImportanceAnnouncement))
        {
            await liveRegionNotifier.NotifyAsync(ImportanceLiveRegion);
        }
        else if (e.PropertyName == nameof(GamesPageViewModel.ScanStatusText))
        {
            await liveRegionNotifier.NotifyAsync(ScanStatusLiveRegion);
        }
    }

    private async void HardwareViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(HardwarePageViewModel.ScanStatusText))
        {
            await liveRegionNotifier.NotifyAsync(HardwareScanStatusLiveRegion);
        }
    }

    private async void ReadinessViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WindowsReadinessPageViewModel.ScanStatusText))
        {
            await liveRegionNotifier.NotifyAsync(ReadinessScanStatusLiveRegion);
        }
    }

    private async void OverviewViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OverviewPageViewModel.HeadingText))
        {
            await liveRegionNotifier.NotifyAsync(OverviewPage.HeadingStateLiveRegion);
        }
    }

    private async void MainWindow_ContentRendered(object? sender, EventArgs e)
    {
        ContentRendered -= MainWindow_ContentRendered;
        // Overview is the initial page; it requests every missing section scan through the existing
        // page view models, which serialize provider work on the shared coordinator.
        await OverviewViewModel.EnsureScannedAsync();
    }

    private async void ScanAgain_Click(object sender, RoutedEventArgs e) => await ViewModel.ScanAsync();

    private async void HardwareScanAgain_Click(object sender, RoutedEventArgs e) => await HardwareViewModel.ScanAsync();

    private async void ReadinessScanAgain_Click(object sender, RoutedEventArgs e) => await ReadinessViewModel.ScanAsync();

    private async void PageNavigation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Nested selectors (ListBox/ComboBox) raise routed SelectionChanged events; only real page navigation counts.
        if (!ReferenceEquals(e.OriginalSource, PageNavigation))
        {
            return;
        }

        Task? overviewScans = null;
        Task<bool>? hardwareScan = null;
        Task<bool>? readinessScan = null;
        if (IsLoaded && OverviewTab?.IsSelected == true && OverviewViewModel is not null)
        {
            overviewScans = OverviewViewModel.EnsureScannedAsync();
        }

        if (HardwareTab?.IsSelected == true
            && HardwareRoot?.DataContext is HardwarePageViewModel hardwareViewModel
            && !hardwareViewModel.HasCompletedReport
            && !hardwareViewModel.IsScanning)
        {
            hardwareScan = hardwareViewModel.ScanAsync();
        }

        if (ReadinessTab?.IsSelected == true
            && ReadinessRoot?.DataContext is WindowsReadinessPageViewModel readinessViewModel
            && !readinessViewModel.HasCompletedReport
            && !readinessViewModel.IsScanning)
        {
            readinessScan = readinessViewModel.ScanAsync();
        }

        if (IsLoaded)
        {
            FrameworkElement heading = OverviewTab?.IsSelected == true && OverviewPage is not null
                ? OverviewPage.Heading
                : ReadinessTab?.IsSelected == true
                    ? ReadinessPageHeading
                    : HardwareTab?.IsSelected == true ? HardwarePageHeading : GamesPageHeading;
            await Dispatcher.InvokeAsync(heading.Focus, DispatcherPriority.Input);
        }

        if (overviewScans is not null)
        {
            await overviewScans;
        }

        if (hardwareScan is not null)
        {
            await hardwareScan;
        }

        if (readinessScan is not null)
        {
            await readinessScan;
        }
    }

    private void HardwareFilter_Changed(object sender, RoutedEventArgs e)
    {
        if (HardwareRoot?.DataContext is HardwarePageViewModel hardwareViewModel
            && sender is CheckBox { Tag: string status, IsChecked: bool selected })
        {
            hardwareViewModel.SetStatusSelected(status, selected);
        }
    }

    private async void Importance_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox { IsLoaded: true, Tag: uint appId, SelectedItem: GameImportance importance })
        {
            return;
        }

        GameViewModel? current = ViewModel.Games.FirstOrDefault(game => game.SteamAppId == appId);
        if (current is null || current.Importance == importance)
        {
            return;
        }

        ViewModel.SetImportance(appId, importance);
        await RestoreImportanceFocusAsync(appId);
    }

    internal async Task<bool> RestoreImportanceFocusAsync(uint appId)
    {
        GameViewModel? game = ViewModel.Games.FirstOrDefault(item => item.SteamAppId == appId);
        if (game is null) return false;

        GamesList.ScrollIntoView(game);
        await Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Loaded);

        for (int attempt = 0; attempt < 5; attempt++)
        {
            if (GamesList.ItemContainerGenerator.ContainerFromItem(game) is ListViewItem row)
            {
                row.BringIntoView();
                await Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Loaded);
                ComboBox? selector = FindImportanceSelector(row, appId);
                if (selector is not null)
                {
                    return selector.Focus();
                }
            }

            await WaitForContainersAsync();
        }

        return false;
    }

    private Task WaitForContainersAsync()
    {
        if (GamesList.ItemContainerGenerator.Status == GeneratorStatus.ContainersGenerated)
        {
            return Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.Loaded).Task;
        }

        TaskCompletionSource completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        EventHandler? handler = null;
        handler = (_, _) =>
        {
            if (GamesList.ItemContainerGenerator.Status != GeneratorStatus.ContainersGenerated) return;
            GamesList.ItemContainerGenerator.StatusChanged -= handler;
            completion.TrySetResult();
        };
        GamesList.ItemContainerGenerator.StatusChanged += handler;
        Dispatcher.BeginInvoke(() =>
        {
            GamesList.ItemContainerGenerator.StatusChanged -= handler;
            completion.TrySetResult();
        }, DispatcherPriority.ContextIdle);
        return completion.Task;
    }

    private static ComboBox? FindImportanceSelector(DependencyObject parent, uint appId)
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);
            if (child is ComboBox { Tag: uint tag } comboBox && tag == appId) return comboBox;
            ComboBox? nested = FindImportanceSelector(child, appId);
            if (nested is not null) return nested;
        }

        return null;
    }
}
