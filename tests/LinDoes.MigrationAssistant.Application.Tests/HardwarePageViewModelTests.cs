using LinDoes.MigrationAssistant.Application;
using Xunit;

namespace LinDoes.MigrationAssistant.Application.Tests;

public sealed class HardwarePageViewModelTests
{
    // Generous, cancellable start timeout: parallel test execution can briefly delay thread-pool work.
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task InitialAndSuccessfulScan_AreTruthfulAndPublishAtomically()
    {
        BlockingService service = new(Snapshot("First", "full"));
        HardwarePageViewModel viewModel = new(service);
        Assert.False(viewModel.HasCompletedReport);
        Assert.Empty(viewModel.Devices);
        Task<bool> scan = viewModel.ScanAsync();
        Assert.True(service.Started.Wait(StartTimeout, TestContext.Current.CancellationToken));
        Assert.True(viewModel.IsScanning);
        Assert.Empty(viewModel.Devices);
        Assert.False(await viewModel.ScanAsync());
        Assert.Equal(1, service.Count);
        service.Release();
        Assert.True(await scan);
        Assert.Equal("First", Assert.Single(viewModel.Devices).DisplayName);
        Assert.True(viewModel.HasCompletedReport);
    }

    [Fact]
    public async Task RefreshRetainsPreviousTimestamp_ThenAtomicallyReplaces()
    {
        QueueService service = new(Snapshot("Old", "partial"), new BlockingService(Snapshot("New", "experimental")));
        HardwarePageViewModel viewModel = new(service);
        Assert.True(await viewModel.ScanAsync());
        DateTimeOffset? oldTime = viewModel.CompletedAt;
        Task<bool> refresh = viewModel.ScanAsync();
        Assert.True(service.Blocking.Started.Wait(StartTimeout, TestContext.Current.CancellationToken));
        Assert.Equal("Old", Assert.Single(viewModel.Devices).DisplayName);
        Assert.Equal(oldTime, viewModel.CompletedAt);
        Assert.True(viewModel.ShowingPreviousReport);
        service.Blocking.Release();
        Assert.True(await refresh);
        Assert.Equal("New", Assert.Single(viewModel.Devices).DisplayName);
    }

    [Fact]
    public async Task FailedRefreshPreservesReportAndNeverLeaksHostileException()
    {
        HardwarePageViewModel viewModel = new(new FirstThenFailService(Snapshot("Known", "unknown")));
        Assert.True(await viewModel.ScanAsync());
        Assert.False(await viewModel.ScanAsync());
        Assert.Equal("Known", Assert.Single(viewModel.Devices).DisplayName);
        Assert.Equal(HardwarePageViewModel.SafeScanFailureMessage, viewModel.ScanFailureMessage);
        Assert.DoesNotContain("Alice", viewModel.ScanStatusText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("token", viewModel.ScanStatusText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SearchAndSixExactFiltersChangeVisibilityOnly()
    {
        HardwareCapabilityPresentation[] capabilities = HardwarePageViewModel.StatusFilters.Select(status => Capability(status)).ToArray();
        HardwareCompatibilityReportSnapshot snapshot = new([new("Adapter", "PCI 1234:5678", "Matched", capabilities)]);
        HardwarePageViewModel viewModel = new(new FixedService(snapshot));
        Assert.True(await viewModel.ScanAsync());
        Assert.Equal(HardwarePageViewModel.StatusFilters, viewModel.Filters);
        Assert.Equal(6, Assert.Single(viewModel.Devices).VisibleCapabilities.Count);
        viewModel.SetStatusSelected("unsupported", false);
        Assert.Equal(5, Assert.Single(viewModel.Devices).VisibleCapabilities.Count);
        viewModel.SearchText = "experimental";
        Assert.Equal("experimental", Assert.Single(Assert.Single(viewModel.Devices).VisibleCapabilities).Status);
        viewModel.SearchText = string.Empty;
        viewModel.SetStatusSelected("unsupported", true);
        Assert.Equal(6, Assert.Single(viewModel.Devices).AllCapabilities.Count);
        Assert.Equal(6, Assert.Single(viewModel.AllDevices).AllCapabilities.Count);
    }

    [Fact]
    public async Task AllDevicesIgnoresSearchAndStatusFilters()
    {
        HardwareCompatibilityReportSnapshot snapshot = new([
            new("Adapter", "PCI 1234:5678", "Matched", [Capability("unsupported")]),
            new("Other", "USB 1111:2222", "Matched", [Capability("full")])
        ]);
        HardwarePageViewModel viewModel = new(new FixedService(snapshot));
        Assert.True(await viewModel.ScanAsync());

        viewModel.SetStatusSelected("unsupported", false);
        viewModel.SearchText = "Other";

        Assert.Equal("Other", Assert.Single(viewModel.Devices).DisplayName);
        Assert.Equal(2, viewModel.AllDevices.Count);
        Assert.Equal("unsupported", Assert.Single(viewModel.AllDevices[0].AllCapabilities).Status);
    }

    [Theory]
    [InlineData("safe-source")]
    [InlineData("safe notes")]
    [InlineData("pci:1234:5678::")]
    public async Task SearchIncludesDisplayedSafeProvenanceWithoutChangingReportTruth(string search)
    {
        HardwareProvenancePresentation provenance = new("safe-source", "high", "pci:1234:5678::", "2026-02-03", "safe notes", "dataset-v2");
        HardwareCompatibilityReportSnapshot snapshot = new([new("Adapter", "PCI 1234:5678", "Matched", [new("graphics", "full", "Provenance available", provenance)])]);
        HardwarePageViewModel viewModel = new(new FixedService(snapshot));
        Assert.True(await viewModel.ScanAsync());

        viewModel.SearchText = search;

        HardwareDeviceViewModel device = Assert.Single(viewModel.Devices);
        Assert.Equal("graphics", Assert.Single(device.VisibleCapabilities).Capability);
        Assert.Equal("graphics", Assert.Single(device.AllCapabilities).Capability);
    }

    [Fact]
    public async Task SuccessfulRefreshPublishesOnlyCoherentObservableState()
    {
        QueueService service = new(Snapshot("Old", "partial"), new BlockingService(Snapshot("New", "full")));
        HardwarePageViewModel viewModel = new(service);
        Assert.True(await viewModel.ScanAsync());
        DateTimeOffset? oldTimestamp = viewModel.CompletedAt;
        await Task.Delay(10, TestContext.Current.CancellationToken);
        List<string> incoherentNotifications = [];
        viewModel.PropertyChanged += (_, args) =>
        {
            if (viewModel.Devices.SingleOrDefault()?.DisplayName == "New"
                && (viewModel.CompletedAt == oldTimestamp || !viewModel.HasCompletedReport || viewModel.IsScanning))
            {
                incoherentNotifications.Add(args.PropertyName ?? "<null>");
            }
        };

        Task<bool> refresh = viewModel.ScanAsync();
        Assert.True(service.Blocking.Started.Wait(StartTimeout, TestContext.Current.CancellationToken));
        Assert.Equal("Old", Assert.Single(viewModel.Devices).DisplayName);
        Assert.Equal(oldTimestamp, viewModel.CompletedAt);
        service.Blocking.Release();

        Assert.True(await refresh);
        Assert.Empty(incoherentNotifications);
        Assert.Equal("New", Assert.Single(viewModel.Devices).DisplayName);
        Assert.NotEqual(oldTimestamp, viewModel.CompletedAt);
        Assert.False(viewModel.IsScanning);
    }

    [Fact]
    public async Task UnknownAndUnmatchedLabelsRemainTruthful()
    {
        HardwareCompatibilityReportSnapshot snapshot = new([new("Mystery", "USB FFFF:FFFF", "No matching compatibility record.", [])]);
        HardwarePageViewModel viewModel = new(new FixedService(snapshot));
        Assert.True(await viewModel.ScanAsync());
        HardwareDeviceViewModel device = Assert.Single(viewModel.Devices);
        Assert.Equal("No matching compatibility record.", device.MatchState);
        Assert.Empty(device.AllCapabilities);
        HardwareCapabilityViewModel unknown = HardwareCapabilityViewModel.Create(Capability("unknown"));
        Assert.Equal("Unknown — neither supported nor unsupported", unknown.StatusText);
        Assert.False(unknown.HasProvenance);

        HardwareCapabilityViewModel documented = HardwareCapabilityViewModel.Create(new(
            "graphics",
            "full",
            "Provenance available",
            new("catalog", "high", "pci:1234:5678::", "2026-01-01", null, "schema 1")));
        Assert.True(documented.HasProvenance);
    }

    private static HardwareCompatibilityReportSnapshot Snapshot(string name, string status) => new([new(name, "USB 1234:5678", "Matched", [Capability(status)])]);
    private static HardwareCapabilityPresentation Capability(string status) => new(status + " capability", status, status == "unknown" ? "No provenance available" : "Provenance available", null);
    private sealed class FixedService(HardwareCompatibilityReportSnapshot snapshot) : IHardwareCompatibilityReportService { public HardwareCompatibilityReportSnapshot Scan() => snapshot; }
    private sealed class BlockingService(HardwareCompatibilityReportSnapshot snapshot) : IHardwareCompatibilityReportService { private readonly ManualResetEventSlim release = new(false); public ManualResetEventSlim Started { get; } = new(false); public int Count { get; private set; } public HardwareCompatibilityReportSnapshot Scan() { Count++; Started.Set(); release.Wait(TimeSpan.FromSeconds(10)); return snapshot; } public void Release() => release.Set(); }
    private sealed class QueueService(HardwareCompatibilityReportSnapshot first, BlockingService blocking) : IHardwareCompatibilityReportService { private int calls; public BlockingService Blocking => blocking; public HardwareCompatibilityReportSnapshot Scan() => Interlocked.Increment(ref calls) == 1 ? first : blocking.Scan(); }
    private sealed class FirstThenFailService(HardwareCompatibilityReportSnapshot first) : IHardwareCompatibilityReportService { private int calls; public HardwareCompatibilityReportSnapshot Scan() => Interlocked.Increment(ref calls) == 1 ? first : throw new InvalidOperationException(@"C:\Users\Alice token=secret raw exception"); }
}
