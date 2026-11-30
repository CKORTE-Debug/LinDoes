using System.ComponentModel;

namespace LinDoes.MigrationAssistant.Application;

/// <summary>
/// Framework-light Overview view model. It reads only the published state of the three existing
/// page view models, recomposes on every change, and requests scans only through their own
/// <c>ScanAsync</c> methods, which already share one <see cref="ReportScanCoordinator"/>.
/// </summary>
public sealed class OverviewPageViewModel : INotifyPropertyChanged
{
    public const string ExportNotAvailableText = "Export becomes available after a scan has completed and while no scan is running.";
    public const string ExportSavedText = "The report was exported.";
    public const string ExportCancelledText = "Export was cancelled. No file was written.";
    public const string ExportFailedText = "The report could not be saved.";

    private readonly GamesPageViewModel games;
    private readonly HardwarePageViewModel hardware;
    private readonly WindowsReadinessPageViewModel readiness;
    private readonly object gate = new();
    private OverviewSnapshot snapshot;
    private string? exportStatusText;

    public OverviewPageViewModel(GamesPageViewModel games, HardwarePageViewModel hardware, WindowsReadinessPageViewModel readiness)
    {
        this.games = games ?? throw new ArgumentNullException(nameof(games));
        this.hardware = hardware ?? throw new ArgumentNullException(nameof(hardware));
        this.readiness = readiness ?? throw new ArgumentNullException(nameof(readiness));
        snapshot = OverviewComposer.Compose(CaptureInputs());
        games.PropertyChanged += SectionChanged;
        hardware.PropertyChanged += SectionChanged;
        readiness.PropertyChanged += SectionChanged;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event Action<OverviewSection>? NavigationRequested;

    public OverviewSnapshot Snapshot { get { lock (gate) return snapshot; } }
    public OverviewHeadingState HeadingState => Snapshot.HeadingState;
    public string HeadingText => Snapshot.HeadingText;
    public IReadOnlyList<OverviewAttentionItem> AttentionItems => Snapshot.AttentionItems;
    public string AttentionSummaryText => Snapshot.AttentionSummaryText;
    public IReadOnlyList<OverviewCoverageItem> CoverageItems => Snapshot.CoverageItems;
    public string CoverageSummaryText => Snapshot.CoverageSummaryText;
    public IReadOnlyList<OverviewSummaryCard> Cards => Snapshot.Cards;
    public string GamesStatusText => $"Games: {games.ScanStatusText}";
    public string HardwareStatusText => $"Hardware: {hardware.ScanStatusText}";
    public string ReadinessStatusText => $"Windows Readiness: {readiness.ScanStatusText}";
    public bool IsAnyScanning => games.IsScanning || hardware.IsScanning || readiness.IsScanning;
    public bool CanScanAll => !IsAnyScanning;
    public bool CanExport => !IsAnyScanning && (games.HasCompletedReport || hardware.HasCompletedReport || readiness.HasCompletedReport);
    public string? ExportStatusText => exportStatusText;

    /// <summary>Requests scans only for sections that have no completed report and are not already scanning.</summary>
    public Task EnsureScannedAsync()
    {
        List<Task<bool>> scans = [];
        if (!games.HasCompletedReport && !games.IsScanning) scans.Add(games.ScanAsync());
        if (!hardware.HasCompletedReport && !hardware.IsScanning) scans.Add(hardware.ScanAsync());
        if (!readiness.HasCompletedReport && !readiness.IsScanning) scans.Add(readiness.ScanAsync());
        return Task.WhenAll(scans);
    }

    /// <summary>Refreshes all three sections through their existing view models. Rejected while any section scans.</summary>
    public async Task<bool> ScanAllAsync()
    {
        if (IsAnyScanning) return false;
        bool[] results = await Task.WhenAll(games.ScanAsync(), hardware.ScanAsync(), readiness.ScanAsync());
        return results.All(static result => result);
    }

    /// <summary>
    /// Composes the current privacy-safe report and hands it to the target. Never starts a scan.
    /// Any target exception becomes a generic failure message.
    /// </summary>
    public ReportExportOutcome Export(IReportExportTarget target, DateTimeOffset exportedAt)
    {
        ArgumentNullException.ThrowIfNull(target);
        ReportExportOutcome outcome;
        if (!CanExport)
        {
            outcome = ReportExportOutcome.NotAvailable;
        }
        else
        {
            OverviewInputs inputs;
            OverviewSnapshot current;
            lock (gate)
            {
                inputs = CaptureInputs();
                current = OverviewComposer.Compose(inputs);
            }

            string content = ReportExportComposer.Compose(inputs, current, exportedAt);
            try
            {
                outcome = target.Save(ReportExportComposer.SuggestedFileName(exportedAt), content);
            }
            catch (Exception)
            {
                outcome = ReportExportOutcome.Failed;
            }
        }

        exportStatusText = outcome switch
        {
            ReportExportOutcome.Saved => ExportSavedText,
            ReportExportOutcome.Cancelled => ExportCancelledText,
            ReportExportOutcome.NotAvailable => ExportNotAvailableText,
            _ => ExportFailedText
        };
        OnPropertyChanged(nameof(ExportStatusText));
        return outcome;
    }

    public void RequestNavigation(OverviewSection target) => NavigationRequested?.Invoke(target);

    internal OverviewInputs CaptureInputs() => new(
        new OverviewGamesInput(
            new OverviewSectionState(games.HasCompletedReport, games.IsScanning, games.ScanFailureMessage is not null),
            games.Games,
            games.Highlights,
            games.Notices),
        new OverviewHardwareInput(
            new OverviewSectionState(hardware.HasCompletedReport, hardware.IsScanning, hardware.ScanFailureMessage is not null),
            hardware.AllDevices),
        new OverviewReadinessInput(
            new OverviewSectionState(readiness.HasCompletedReport, readiness.IsScanning, readiness.ScanFailureMessage is not null),
            readiness.Report));

    private void SectionChanged(object? sender, PropertyChangedEventArgs e) => Recompose();

    private void Recompose()
    {
        bool headingChanged;
        lock (gate)
        {
            string previousHeading = snapshot.HeadingText;
            snapshot = OverviewComposer.Compose(CaptureInputs());
            headingChanged = !string.Equals(previousHeading, snapshot.HeadingText, StringComparison.Ordinal);
        }

        OnPropertyChanged(nameof(Snapshot));
        OnPropertyChanged(nameof(HeadingState));
        OnPropertyChanged(nameof(AttentionItems));
        OnPropertyChanged(nameof(AttentionSummaryText));
        OnPropertyChanged(nameof(CoverageItems));
        OnPropertyChanged(nameof(CoverageSummaryText));
        OnPropertyChanged(nameof(Cards));
        OnPropertyChanged(nameof(GamesStatusText));
        OnPropertyChanged(nameof(HardwareStatusText));
        OnPropertyChanged(nameof(ReadinessStatusText));
        OnPropertyChanged(nameof(IsAnyScanning));
        OnPropertyChanged(nameof(CanScanAll));
        OnPropertyChanged(nameof(CanExport));
        if (headingChanged)
        {
            OnPropertyChanged(nameof(HeadingText));
        }
    }

    private void OnPropertyChanged(string propertyName) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
