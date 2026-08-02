using System.Windows;
using LinDoes.MigrationAssistant.Application;

namespace LinDoes.MigrationAssistant.Desktop;

public partial class App : System.Windows.Application
{
    private readonly Func<IGameCompatibilityReportService> reportServiceFactory;

    public App() : this(GameCompatibilityReportService.CreateDefault)
    {
    }

    public App(Func<IGameCompatibilityReportService> reportServiceFactory) =>
        this.reportServiceFactory = reportServiceFactory ?? throw new ArgumentNullException(nameof(reportServiceFactory));

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        MainWindow = new MainWindow(new GamesPageViewModel(reportServiceFactory()));
        MainWindow.Show();
    }
}
