using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LinDoes.MigrationAssistant.Application;

public sealed class HardwarePageViewModel : INotifyPropertyChanged
{
    public const string SafeScanFailureMessage = "The hardware scan could not be completed. No new report was published.";
    public static readonly IReadOnlyList<string> StatusFilters = ["full", "partial", "alternative_available", "experimental", "unknown", "unsupported"];
    private readonly Func<IHardwareCompatibilityReportService> serviceFactory;
    private readonly ReportScanCoordinator scanCoordinator;
    private bool isScanning;
    private bool hasCompletedReport;
    private string? scanFailureMessage;
    private DateTimeOffset? completedAt;
    private string searchText = string.Empty;
    private readonly HashSet<string> selectedStatuses = new(StatusFilters, StringComparer.Ordinal);
    private IReadOnlyList<HardwareDeviceViewModel> allDevices = [];
    private IReadOnlyList<HardwareDeviceViewModel> visibleDevices = [];

    public HardwarePageViewModel(IHardwareCompatibilityReportService service, ReportScanCoordinator? scanCoordinator = null)
        : this(() => service ?? throw new ArgumentNullException(nameof(service)), scanCoordinator)
    {
    }

    public HardwarePageViewModel(Func<IHardwareCompatibilityReportService> serviceFactory, ReportScanCoordinator? scanCoordinator = null)
    {
        this.serviceFactory = serviceFactory ?? throw new ArgumentNullException(nameof(serviceFactory));
        this.scanCoordinator = scanCoordinator ?? new ReportScanCoordinator();
    }
    public event PropertyChangedEventHandler? PropertyChanged;
    public bool IsScanning { get => isScanning; private set => Set(ref isScanning, value); }
    public bool CanScan => !IsScanning;
    public bool HasCompletedReport { get => hasCompletedReport; private set => Set(ref hasCompletedReport, value); }
    public bool ShowingPreviousReport => IsScanning && HasCompletedReport;
    public string? ScanFailureMessage { get => scanFailureMessage; private set => Set(ref scanFailureMessage, value); }
    public DateTimeOffset? CompletedAt { get => completedAt; private set => Set(ref completedAt, value); }
    public string ScanStatusText => IsScanning
        ? HasCompletedReport ? $"Scanning. Previous hardware scan from {CompletedAt:yyyy-MM-dd HH:mm:ss zzz} remains visible." : "Scanning local hardware and the bundled compatibility catalog."
        : ScanFailureMessage ?? (HasCompletedReport ? $"Hardware scan completed {CompletedAt:yyyy-MM-dd HH:mm:ss zzz}." : "Waiting to scan hardware.");
    public string SearchText { get => searchText; set { if (Set(ref searchText, value ?? string.Empty)) ApplyVisibility(); } }
    public IReadOnlyList<HardwareDeviceViewModel> Devices { get => visibleDevices; private set => Set(ref visibleDevices, value); }

    /// <summary>All devices of the last completed report, independent of the page's search and status filters.</summary>
    public IReadOnlyList<HardwareDeviceViewModel> AllDevices => allDevices;
    public IReadOnlyList<string> Filters => StatusFilters;

    public bool IsStatusSelected(string status) => selectedStatuses.Contains(status);
    public void SetStatusSelected(string status, bool selected)
    {
        if (!StatusFilters.Contains(status, StringComparer.Ordinal)) throw new ArgumentOutOfRangeException(nameof(status));
        if (selected) selectedStatuses.Add(status); else selectedStatuses.Remove(status);
        ApplyVisibility();
    }

    public async Task<bool> ScanAsync()
    {
        if (IsScanning) return false;
        IsScanning = true;
        ScanFailureMessage = null;
        NotifyLifecycle();
        try
        {
            HardwareCompatibilityReportSnapshot snapshot = await scanCoordinator.RunAsync(() => Task.Run(() => serviceFactory().Scan()));
            HardwareDeviceViewModel[] replacement = snapshot.Devices.Select(HardwareDeviceViewModel.Create).ToArray();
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

    private void PublishCompleted(IReadOnlyList<HardwareDeviceViewModel> replacement, DateTimeOffset completedTimestamp)
    {
        allDevices = replacement;
        completedAt = completedTimestamp;
        hasCompletedReport = true;
        isScanning = false;
        ApplyVisibility();
        OnPropertyChanged(nameof(AllDevices));
        OnPropertyChanged(nameof(CompletedAt));
        OnPropertyChanged(nameof(HasCompletedReport));
        OnPropertyChanged(nameof(IsScanning));
        NotifyLifecycle();
    }

    private void ApplyVisibility() => Devices = allDevices
        .Select(device =>
        {
            bool deviceMatches = string.IsNullOrWhiteSpace(SearchText) || device.SearchText.Contains(SearchText, StringComparison.OrdinalIgnoreCase);
            HardwareCapabilityViewModel[] capabilities = device.AllCapabilities
                .Where(capability => selectedStatuses.Contains(capability.Status)
                    && (deviceMatches || capability.SearchText.Contains(SearchText, StringComparison.OrdinalIgnoreCase)))
                .ToArray();
            return (Device: device with { VisibleCapabilities = capabilities }, DeviceMatches: deviceMatches);
        })
        .Where(item => (item.DeviceMatches || item.Device.VisibleCapabilities.Count > 0)
            && (item.Device.VisibleCapabilities.Count > 0 || item.Device.AllCapabilities.Count == 0))
        .Select(static item => item.Device)
        .ToArray();
    private void NotifyLifecycle() { OnPropertyChanged(nameof(CanScan)); OnPropertyChanged(nameof(ShowingPreviousReport)); OnPropertyChanged(nameof(ScanStatusText)); }
    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null) { if (EqualityComparer<T>.Default.Equals(field, value)) return false; field = value; OnPropertyChanged(name); return true; }
    private void OnPropertyChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
}

public sealed record HardwareDeviceViewModel(string DisplayName, string SafeIdentifier, string MatchState, IReadOnlyList<HardwareCapabilityViewModel> AllCapabilities, IReadOnlyList<HardwareCapabilityViewModel> VisibleCapabilities)
{
    public string SearchText => $"{DisplayName} {SafeIdentifier} {MatchState}";
    internal static HardwareDeviceViewModel Create(HardwareDevicePresentation device)
    {
        HardwareCapabilityViewModel[] capabilities = device.Capabilities.Select(HardwareCapabilityViewModel.Create).ToArray();
        return new(device.DisplayName, device.SafeIdentifier, device.MatchState, capabilities, capabilities);
    }
}

public sealed record HardwareCapabilityViewModel(string Capability, string Status, string StatusText, string ProvenanceState, HardwareProvenancePresentation? Provenance)
{
    public bool HasProvenance => Provenance is not null;
    public string AutomationName => $"Capability: {Capability}; Compatibility: {StatusText}";
    public string SearchText => string.Join(' ', new[]
    {
        Capability,
        Status,
        StatusText,
        ProvenanceState,
        Provenance?.Source,
        Provenance?.Confidence,
        Provenance?.MatchedIdentifier,
        Provenance?.LastVerified,
        Provenance?.Notes,
        Provenance?.CatalogVersion,
    }.Where(static value => !string.IsNullOrWhiteSpace(value)));
    public static HardwareCapabilityViewModel Create(HardwareCapabilityPresentation capability) => new(capability.Capability, capability.Status,
        capability.Status switch { "full" => "Full", "partial" => "Partial", "alternative_available" => "Alternative available", "experimental" => "Experimental", "unknown" => "Unknown — neither supported nor unsupported", "unsupported" => "Unsupported", _ => throw new InvalidDataException("Non-canonical hardware status.") },
        capability.ProvenanceState, capability.Provenance);
}
