using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Desktop;

public partial class MainWindow : Window
{
    private readonly bool startInitialScan;

    public MainWindow() : this(
        new GamesPageViewModel(GameCompatibilityReportService.CreateDefault()),
        startInitialScan: true)
    {
    }

    public MainWindow(GamesPageViewModel viewModel, bool startInitialScan)
    {
        InitializeComponent();
        DataContext = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        this.startInitialScan = startInitialScan;
        ContentRendered += MainWindow_ContentRendered;
    }

    private GamesPageViewModel ViewModel => (GamesPageViewModel)DataContext;

    private async void MainWindow_ContentRendered(object? sender, EventArgs e)
    {
        ContentRendered -= MainWindow_ContentRendered;
        if (startInitialScan)
        {
            await ViewModel.ScanAsync();
        }
    }

    private async void ScanAgain_Click(object sender, RoutedEventArgs e) => await ViewModel.ScanAsync();

    private void Importance_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is not ComboBox { IsLoaded: true, Tag: uint appId, SelectedItem: GameImportance importance } comboBox)
        {
            return;
        }

        GameViewModel? current = ViewModel.Games.FirstOrDefault(game => game.SteamAppId == appId);
        if (current is null || current.Importance == importance)
        {
            return;
        }

        ViewModel.SetImportance(appId, importance);
        Dispatcher.BeginInvoke(() => FindImportanceSelector(this, appId)?.Focus());
    }

    private static ComboBox? FindImportanceSelector(DependencyObject parent, uint appId)
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(parent, index);
            if (child is ComboBox { Tag: uint tag } comboBox && tag == appId)
            {
                return comboBox;
            }

            ComboBox? nested = FindImportanceSelector(child, appId);
            if (nested is not null) return nested;
        }

        return null;
    }
}
