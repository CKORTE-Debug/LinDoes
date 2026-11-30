using System.Windows;
using LinDoes.MigrationAssistant.Application;

namespace LinDoes.MigrationAssistant.Desktop;

public partial class App : System.Windows.Application
{
    private readonly Func<IGameCompatibilityReportService> reportServiceFactory;
    private readonly Func<IHardwareCompatibilityReportService> hardwareReportServiceFactory;
    private readonly Func<IWindowsReadinessReportService> readinessReportServiceFactory;

    public App() : this(GameCompatibilityReportService.CreateDefault, HardwareCompatibilityReportService.CreateDefault, WindowsReadinessReportService.CreateDefault)
    {
    }

    public App(Func<IGameCompatibilityReportService> reportServiceFactory, Func<IHardwareCompatibilityReportService>? hardwareReportServiceFactory = null, Func<IWindowsReadinessReportService>? readinessReportServiceFactory = null)
    {
        this.reportServiceFactory = reportServiceFactory ?? throw new ArgumentNullException(nameof(reportServiceFactory));
        this.hardwareReportServiceFactory = hardwareReportServiceFactory ?? HardwareCompatibilityReportService.CreateDefault;
        this.readinessReportServiceFactory = readinessReportServiceFactory ?? WindowsReadinessReportService.CreateDefault;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ReportScanCoordinator scanCoordinator = new();
        MainWindow = new MainWindow(
            new GamesPageViewModel(reportServiceFactory(), scanCoordinator),
            new HardwarePageViewModel(hardwareReportServiceFactory, scanCoordinator),
            new WindowsReadinessPageViewModel(readinessReportServiceFactory, scanCoordinator));
        MainWindow.Show();
    }
}
