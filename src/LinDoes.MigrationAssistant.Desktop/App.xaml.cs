using System.Windows;
using LinDoes.MigrationAssistant.Application;

namespace LinDoes.MigrationAssistant.Desktop;

public partial class App : System.Windows.Application
{
    private readonly Func<IGameCompatibilityReportService> reportServiceFactory;
    private readonly Func<IHardwareCompatibilityReportService> hardwareReportServiceFactory;

    public App() : this(GameCompatibilityReportService.CreateDefault, HardwareCompatibilityReportService.CreateDefault)
    {
    }

    public App(Func<IGameCompatibilityReportService> reportServiceFactory, Func<IHardwareCompatibilityReportService>? hardwareReportServiceFactory = null)
    {
        this.reportServiceFactory = reportServiceFactory ?? throw new ArgumentNullException(nameof(reportServiceFactory));
        this.hardwareReportServiceFactory = hardwareReportServiceFactory ?? HardwareCompatibilityReportService.CreateDefault;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        MainWindow = new MainWindow(new GamesPageViewModel(reportServiceFactory()), new HardwarePageViewModel(hardwareReportServiceFactory()));
        MainWindow.Show();
    }
}
