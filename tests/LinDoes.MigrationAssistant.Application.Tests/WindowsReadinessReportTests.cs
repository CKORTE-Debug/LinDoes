using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Application.Tests;

public sealed class WindowsReadinessReportTests
{
    [Theory]
    [InlineData("uefi", "enabled")]
    [InlineData("bios", "not_applicable")]
    [InlineData("unknown", "unknown")]
    [InlineData("uefi", "disabled")]
    public void ServicePreservesCanonicalFactsAndTriState(string boot, string secureBoot)
    {
        CountingProvider provider = new(Inventory(boot, secureBoot));
        WindowsReadinessReportSnapshot report = new WindowsReadinessReportService(provider).Scan();
        Assert.Equal(1, provider.Count);
        Assert.Equal(boot, report.Firmware.BootMode);
        Assert.Equal(secureBoot, report.Firmware.SecureBoot);
        ReadinessDiskPresentation disk = Assert.Single(report.Disks);
        Assert.Equal("Unknown", disk.DiskNumberText);
        Assert.Equal("Unknown", disk.SizeText);
        Assert.Equal("Unknown", disk.IsBootText);
        Assert.Equal("No", disk.IsSystemText);
        Assert.Equal("Yes", disk.IsOfflineText);
        Assert.Equal([2u, 1u], disk.Partitions.Select(p => p.PartitionNumber));
        BitLockerVolumePresentation volume = Assert.Single(report.BitLockerVolumes);
        Assert.Equal("off", volume.ProtectionStatus);
        Assert.Equal("fully_encrypted", volume.ConversionStatus);
        Assert.Equal("locked", volume.LockStatus);
    }

    [Fact]
    public void WarningsPreserveFactsAndSafelyPresentKnownUnknownAndUnsafeCodes()
    {
        ReadinessInventory inventory = Inventory("uefi", "enabled") with { Warnings = ["storage.layout_incomplete", "future.safe_code", @"C:\Users\Alice token=secret"] };
        WindowsReadinessReportSnapshot report = new WindowsReadinessReportService(new CountingProvider(inventory)).Scan();
        Assert.Single(report.Disks);
        Assert.Contains(report.Warnings, w => w.Code == "storage.layout_incomplete");
        Assert.Contains(report.Warnings, w => w.Code == "future.safe_code" && w.Message == "Additional readiness warning");
        Assert.DoesNotContain(report.Warnings, w => w.Code.Contains("Alice", StringComparison.OrdinalIgnoreCase) || w.Code.Contains("token", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ViewModelIsLazyAtomicRetryableAndRetainsPreviousReport()
    {
        int calls = 0;
        WindowsReadinessPageViewModel viewModel = new(() => ++calls == 1 ? throw new InvalidOperationException(@"C:\Users\Alice token=secret") : new WindowsReadinessReportService(new CountingProvider(Inventory("uefi", "enabled"))), new ReportScanCoordinator());
        Assert.False(viewModel.HasCompletedReport);
        Assert.False(await viewModel.ScanAsync());
        Assert.Null(viewModel.Report);
        Assert.Equal(WindowsReadinessPageViewModel.SafeScanFailureMessage, viewModel.ScanFailureMessage);
        Assert.True(await viewModel.ScanAsync());
        WindowsReadinessReportSnapshot prior = Assert.IsType<WindowsReadinessReportSnapshot>(viewModel.Report);
        DateTimeOffset? timestamp = viewModel.CompletedAt;
        Assert.True(viewModel.HasCompletedReport);
        Assert.Same(prior, viewModel.Report);
        Assert.Equal(timestamp, viewModel.CompletedAt);
    }

    [Fact]
    public async Task SharedCoordinatorQueuesProviderWithoutBlockingCaller()
    {
        ReportScanCoordinator coordinator = new();
        ManualResetEventSlim release = new(false), ownerStarted = new(false), readinessStarted = new(false);
        Task owner = coordinator.RunAsync(() => Task.Run(() => { ownerStarted.Set(); release.Wait(TimeSpan.FromSeconds(5)); }));
        Assert.True(ownerStarted.Wait(TimeSpan.FromSeconds(2)));
        WindowsReadinessPageViewModel viewModel = new(() => new DelegateService(() => { readinessStarted.Set(); return Snapshot(); }), coordinator);
        Task<bool> scan = viewModel.ScanAsync();
        Assert.True(viewModel.IsScanning);
        Assert.False(readinessStarted.Wait(TimeSpan.FromMilliseconds(100)));
        Assert.False(scan.IsCompleted);
        release.Set(); await owner; Assert.True(await scan); Assert.True(readinessStarted.IsSet);
    }

    private static ReadinessInventory Inventory(string boot, string secureBoot) => new("synthetic", new(boot, secureBoot), [new(null, null, "unknown", null, false, true, null, [new(2, 2048, 4096, "D", null, true, null, "07"), new(1, 0, 1024, null, false, null, null, null)])], new([new("C", "operating_system", "off", "fully_encrypted", "locked")]), []);
    private static WindowsReadinessReportSnapshot Snapshot() => new WindowsReadinessReportService(new CountingProvider(Inventory("uefi", "enabled"))).Scan();
    private sealed class CountingProvider(ReadinessInventory inventory) : IReadinessInventoryProvider { public int Count { get; private set; } public ReadinessInventory Collect() { Count++; return inventory; } }
    private sealed class DelegateService(Func<WindowsReadinessReportSnapshot> scan) : IWindowsReadinessReportService { public WindowsReadinessReportSnapshot Scan() => scan(); }
}
