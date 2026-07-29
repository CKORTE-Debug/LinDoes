using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Desktop;

public partial class MainWindow : Window
{
    public MainWindow(GamesPageViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        ContentRendered += MainWindow_ContentRendered;
    }

    private GamesPageViewModel ViewModel => (GamesPageViewModel)DataContext;

    private async void MainWindow_ContentRendered(object? sender, EventArgs e)
    {
        ContentRendered -= MainWindow_ContentRendered;
        await ViewModel.ScanAsync();
    }

    private async void ScanAgain_Click(object sender, RoutedEventArgs e) => await ViewModel.ScanAsync();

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
