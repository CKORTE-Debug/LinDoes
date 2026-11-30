using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LinDoes.MigrationAssistant.Application;

/// <summary>
/// Framework-light view model for the read-only Windows Readiness page.
/// Mirrors the Games/Hardware lifecycle: one request at a time, shared scan coordination,
/// previous data retained during refresh, atomic publication, and a generic safe failure.
/// </summary>
public sealed class WindowsReadinessPageViewModel : INotifyPropertyChanged
{
    public const string SafeScanFailureMessage = "The Windows readiness scan could not be completed. No new readiness report was published.";

    private readonly Func<IWindowsReadinessReportService> serviceFactory;
    private readonly ReportScanCoordinator scanCoordinator;
    private bool isScanning;
    private WindowsReadinessReportSnapshot? report;
    private DateTimeOffset? completedAt;
    private string? scanFailureMessage;

    public WindowsReadinessPageViewModel(IWindowsReadinessReportService service, ReportScanCoordinator? scanCoordinator = null)
        : this(() => service ?? throw new ArgumentNullException(nameof(service)), scanCoordinator)
    {
    }

    public WindowsReadinessPageViewModel(Func<IWindowsReadinessReportService> serviceFactory, ReportScanCoordinator? scanCoordinator = null)
    {
        this.serviceFactory = serviceFactory ?? throw new ArgumentNullException(nameof(serviceFactory));
        this.scanCoordinator = scanCoordinator ?? new ReportScanCoordinator();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsScanning { get => isScanning; private set => Set(ref isScanning, value); }
    public bool CanScan => !IsScanning;
    public bool HasCompletedReport => report is not null;
    public bool ShowingPreviousReport => IsScanning && HasCompletedReport;
    public WindowsReadinessReportSnapshot? Report => report;
    public DateTimeOffset? CompletedAt => completedAt;
    public string? ScanFailureMessage { get => scanFailureMessage; private set => Set(ref scanFailureMessage, value); }

    public string ScanStatusText => IsScanning
        ? HasCompletedReport
            ? $"Scanning. Previous readiness observations from {CompletedAt:yyyy-MM-dd HH:mm:ss zzz} remain visible."
            : "Scanning local Windows readiness observations."
        : ScanFailureMessage ?? (HasCompletedReport
            ? $"Readiness scan completed {CompletedAt:yyyy-MM-dd HH:mm:ss zzz}."
            : "Waiting to scan Windows readiness.");

    public async Task<bool> ScanAsync()
    {
        if (IsScanning) return false;
        IsScanning = true;
        ScanFailureMessage = null;
        NotifyLifecycle();
        try
        {
            // Service construction happens lazily inside the coordinated, off-UI-thread scan so that a
            // construction failure enters the safe failure lifecycle instead of breaking the shell.
            WindowsReadinessReportSnapshot replacement = await scanCoordinator.RunAsync(() => Task.Run(() => serviceFactory().Scan()));
            PublishCompleted(replacement, DateTimeOffset.Now);
            return true;
        }
        catch (Exception)
        {
            ScanFailureMessage = SafeScanFailureMessage;
            return false;
        }
        finally
        {
            if (IsScanning)
            {
                IsScanning = false;
                NotifyLifecycle();
            }
        }
    }

    private void PublishCompleted(WindowsReadinessReportSnapshot replacement, DateTimeOffset completedTimestamp)
    {
        // Assign every field before raising any notification so observers never see new data mixed with old lifecycle state.
        report = replacement;
        completedAt = completedTimestamp;
        isScanning = false;
        OnPropertyChanged(nameof(CompletedAt));
        OnPropertyChanged(nameof(IsScanning));
        OnPropertyChanged(nameof(Report));
        NotifyLifecycle();
    }

    private void NotifyLifecycle()
    {
        OnPropertyChanged(nameof(CanScan));
        OnPropertyChanged(nameof(HasCompletedReport));
        OnPropertyChanged(nameof(ShowingPreviousReport));
        OnPropertyChanged(nameof(ScanStatusText));
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
}
