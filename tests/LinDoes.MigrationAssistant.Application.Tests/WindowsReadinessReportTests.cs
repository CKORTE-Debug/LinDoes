using System.Globalization;
using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Application.Tests;

public sealed class WindowsReadinessReportServiceTests
{
    [Theory]
    [InlineData("uefi", "enabled", "UEFI", "Enabled")]
    [InlineData("uefi", "disabled", "UEFI", "Disabled")]
    [InlineData("uefi", "unknown", "UEFI", "Unknown")]
    [InlineData("bios", "not_applicable", "Legacy BIOS", "Not applicable")]
    [InlineData("unknown", "unknown", "Unknown", "Unknown")]
    public void FirmwareCanonicalValuesArePreservedWithContextualLabels(string bootMode, string secureBoot, string bootText, string secureBootText)
    {
        WindowsReadinessReportSnapshot report = new WindowsReadinessReportService(new CountingProvider(Inventory(firmware: new FirmwareReadiness(bootMode, secureBoot)))).Scan();

        Assert.Equal(bootMode, report.Firmware.BootMode);
        Assert.Equal(secureBoot, report.Firmware.SecureBoot);
        Assert.Equal(bootText, report.Firmware.BootModeText);
        Assert.Equal(secureBootText, report.Firmware.SecureBootText);
        Assert.Equal("Boot mode: " + bootText, report.Firmware.BootModeAutomationName);
        Assert.Equal("Secure Boot: " + secureBootText, report.Firmware.SecureBootAutomationName);
    }

    [Fact]
    public void ProviderIsInvokedExactlyOncePerScan()
    {
        CountingProvider provider = new(Inventory());
        WindowsReadinessReportService service = new(provider);

        service.Scan();
        Assert.Equal(1, provider.Count);
        service.Scan();
        Assert.Equal(2, provider.Count);
    }

    [Fact]
    public void DefaultCompositionUsesExistingTypedWindowsReadinessProvider()
    {
        if (!OperatingSystem.IsWindows()) return;

        WindowsReadinessReportService service = WindowsReadinessReportService.CreateDefault();

        Assert.IsType<WindowsReadinessInventoryProvider>(service.Provider);
    }

    [Fact]
    public void DiskAndPartitionOrderIsExactlyTheCoreOrder()
    {
        ReadinessDisk first = Disk(3, partitions: [Partition(4), Partition(2)]);
        ReadinessDisk second = Disk(1, partitions: [Partition(9), Partition(1)]);
        WindowsReadinessReportSnapshot report = WindowsReadinessReportService.Project(Inventory(disks: [first, second]));

        Assert.Equal("3,1", string.Join(",", report.Disks.Select(disk => disk.DiskNumberText)));
        Assert.Equal("4,2", string.Join(",", report.Disks[0].Partitions.Select(partition => partition.PartitionNumber.ToString(CultureInfo.InvariantCulture))));
        Assert.Equal("9,1", string.Join(",", report.Disks[1].Partitions.Select(partition => partition.PartitionNumber.ToString(CultureInfo.InvariantCulture))));
    }

    [Fact]
    public void NullableDiskFactsRemainExplicitlyUnknown()
    {
        ReadinessDisk disk = new(null, null, "unknown", null, false, true, null, []);
        ReadinessDiskPresentation presented = Assert.Single(WindowsReadinessReportService.Project(Inventory(disks: [disk])).Disks);

        Assert.Null(presented.DiskNumber);
        Assert.Null(presented.SizeBytes);
        Assert.Equal("Unknown disk number", presented.DiskLabel);
        Assert.Equal("Unknown", presented.SizeText);
        Assert.Equal("unknown", presented.PartitionStyle);
        Assert.Equal("Unknown", presented.PartitionStyleText);
        Assert.Equal("Unknown", presented.BootText);
        Assert.Equal("No", presented.SystemText);
        Assert.Equal("Yes", presented.OfflineText);
        Assert.Equal("Unknown", presented.ReadOnlyText);
        Assert.Equal("No partitions were reported for this disk.", presented.PartitionCountText);
        Assert.Contains("Boot: Unknown", presented.AutomationName, StringComparison.Ordinal);
        Assert.Contains("Read-only: Unknown", presented.AutomationName, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("gpt", "GPT")]
    [InlineData("mbr", "MBR")]
    [InlineData("unknown", "Unknown")]
    public void PartitionStyleUsesExactCoreValuesWithoutInventingNewStyles(string style, string text)
    {
        ReadinessDiskPresentation presented = Assert.Single(WindowsReadinessReportService.Project(Inventory(disks: [Disk(0, style: style)])).Disks);

        Assert.Equal(style, presented.PartitionStyle);
        Assert.Equal(text, presented.PartitionStyleText);
    }

    [Fact]
    public void PartitionFactsKeepTruthfulFallbacksAndOnlyCanonicalDriveLetters()
    {
        ReadinessPartition withLetter = new(2, 1048576UL, 536870912UL, "C", true, null, "EBD0A0A2-B9E5-4433-87C0-68B6B72699C7", null);
        ReadinessPartition withoutLetter = new(3, 537919488UL, 104857600UL, null, null, false, null, "07");
        ReadinessDiskPresentation disk = Assert.Single(WindowsReadinessReportService.Project(Inventory(disks: [Disk(0, partitions: [withLetter, withoutLetter])])).Disks);

        ReadinessPartitionPresentation first = disk.Partitions[0];
        Assert.Equal("C", first.DriveLetter);
        Assert.Equal("C", first.DriveLetterText);
        Assert.Equal("Yes", first.BootText);
        Assert.Equal("Unknown", first.SystemText);
        Assert.Equal("EBD0A0A2-B9E5-4433-87C0-68B6B72699C7", first.GptTypeText);
        Assert.Equal("Not reported", first.MbrTypeText);
        Assert.Equal(1048576UL, first.OffsetBytes);
        Assert.Equal("1 MiB (1,048,576 bytes)", first.OffsetText);

        ReadinessPartitionPresentation second = disk.Partitions[1];
        Assert.Null(second.DriveLetter);
        Assert.Equal("None reported", second.DriveLetterText);
        Assert.Equal("Unknown", second.BootText);
        Assert.Equal("No", second.SystemText);
        Assert.Equal("Not reported", second.GptTypeText);
        Assert.Equal("07", second.MbrTypeText);
        Assert.StartsWith("Partition 3; ", second.AutomationName, StringComparison.Ordinal);
        Assert.DoesNotContain("\\", second.AutomationName, StringComparison.Ordinal);
        Assert.Equal("2 partitions reported.", disk.PartitionCountText);
    }

    [Fact]
    public void BitLockerFactsStaySeparateAndProtectionOffIsNotDecrypted()
    {
        BitLockerReadinessVolume volume = new("C", "operating_system", "off", "fully_encrypted", "locked");
        BitLockerVolumePresentation presented = Assert.Single(WindowsReadinessReportService.Project(Inventory(volumes: [volume])).BitLockerVolumes);

        Assert.Equal("operating_system", presented.VolumeType);
        Assert.Equal("off", presented.ProtectionStatus);
        Assert.Equal("fully_encrypted", presented.ConversionStatus);
        Assert.Equal("locked", presented.LockStatus);
        Assert.Equal("Operating system", presented.VolumeTypeText);
        Assert.Equal("Off", presented.ProtectionStatusText);
        Assert.Equal("Fully encrypted", presented.ConversionStatusText);
        Assert.Equal("Locked", presented.LockStatusText);
        Assert.Contains("Protection status: Off", presented.AutomationName, StringComparison.Ordinal);
        Assert.Contains("Conversion status: Fully encrypted", presented.AutomationName, StringComparison.Ordinal);
        Assert.DoesNotContain("decrypted", presented.AutomationName, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("operating_system", "on", "fully_decrypted", "unlocked", "Operating system", "On", "Fully decrypted", "Unlocked")]
    [InlineData("fixed_data", "unknown", "encryption_in_progress", "unknown", "Fixed data", "Unknown", "Encryption in progress", "Unknown")]
    [InlineData("removable", "off", "decryption_in_progress", "locked", "Removable", "Off", "Decryption in progress", "Locked")]
    [InlineData("unknown", "on", "encryption_paused", "unlocked", "Unknown", "On", "Encryption paused", "Unlocked")]
    [InlineData("unknown", "off", "decryption_paused", "unknown", "Unknown", "Off", "Decryption paused", "Unknown")]
    [InlineData("unknown", "unknown", "unknown", "unknown", "Unknown", "Unknown", "Unknown", "Unknown")]
    public void EveryCanonicalBitLockerValueHasASeparateLabel(string type, string protection, string conversion, string lockStatus, string typeText, string protectionText, string conversionText, string lockText)
    {
        BitLockerVolumePresentation presented = Assert.Single(WindowsReadinessReportService.Project(Inventory(volumes: [new BitLockerReadinessVolume(null, type, protection, conversion, lockStatus)])).BitLockerVolumes);

        Assert.Equal(typeText, presented.VolumeTypeText);
        Assert.Equal(protectionText, presented.ProtectionStatusText);
        Assert.Equal(conversionText, presented.ConversionStatusText);
        Assert.Equal(lockText, presented.LockStatusText);
        Assert.Equal("None reported", presented.DriveLetterText);
    }

    [Fact]
    public void WarningsStaySeparateFromFactsAndUnknownCodesRemainVisibleSafely()
    {
        ReadinessInventory inventory = Inventory(
            disks: [Disk(0)],
            warnings: ["storage.layout_incomplete", "future.safe_code", @"C:\Users\Alice token=secret"]);

        WindowsReadinessReportSnapshot report = WindowsReadinessReportService.Project(inventory);

        Assert.Single(report.Disks);
        Assert.Equal(3, report.Warnings.Count);
        Assert.Equal("storage.layout_incomplete", report.Warnings[0].Code);
        Assert.Equal("Storage", report.Warnings[0].Section);
        Assert.Equal("Some storage layout observations could not be read.", report.Warnings[0].Message);
        Assert.Equal("future.safe_code", report.Warnings[1].Code);
        Assert.Equal(WindowsReadinessReportService.GenericWarningMessage, report.Warnings[1].Message);
        Assert.Equal(WindowsReadinessReportService.UnrecognizedWarningCode, report.Warnings[2].Code);
        Assert.Equal(WindowsReadinessReportService.GenericWarningMessage, report.Warnings[2].Message);
        foreach (ReadinessWarningPresentation warning in report.Warnings)
        {
            Assert.DoesNotContain("Alice", warning.AutomationName, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("token", warning.AutomationName, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("unsupported", warning.AutomationName, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("blocker", warning.AutomationName, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("not a migration verdict", report.WarningSummaryText, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("firmware.boot_mode_unavailable", "Firmware")]
    [InlineData("firmware.secure_boot_unreadable", "Firmware")]
    [InlineData("storage.layout_unavailable", "Storage")]
    [InlineData("storage.layout_incomplete", "Storage")]
    [InlineData("storage.system_disk_not_identified", "Storage")]
    [InlineData("bitlocker.status_unavailable", "BitLocker")]
    [InlineData("bitlocker.status_incomplete", "BitLocker")]
    [InlineData("bitlocker.no_volumes_reported", "BitLocker")]
    [InlineData("bitlocker.os_volume_not_identified", "BitLocker")]
    public void EveryKnownWarningHasASpecificNeutralMessage(string code, string section)
    {
        ReadinessWarningPresentation warning = WindowsReadinessReportService.ProjectWarning(code);

        Assert.Equal(code, warning.Code);
        Assert.Equal(section, warning.Section);
        Assert.NotEqual(WindowsReadinessReportService.GenericWarningMessage, warning.Message);
        Assert.DoesNotContain("unsafe", warning.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("not ready", warning.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EmptyUnavailableAndIncompleteStorageStatesAreDistinguishable()
    {
        string? empty = WindowsReadinessReportService.Project(Inventory(disks: [])).StorageNotice;
        string? unavailable = WindowsReadinessReportService.Project(Inventory(disks: [], warnings: ["storage.layout_unavailable"])).StorageNotice;
        string? incomplete = WindowsReadinessReportService.Project(Inventory(disks: [Disk(0)], warnings: ["storage.layout_incomplete"])).StorageNotice;
        string? normal = WindowsReadinessReportService.Project(Inventory(disks: [Disk(0)])).StorageNotice;

        Assert.NotNull(empty);
        Assert.NotNull(unavailable);
        Assert.NotNull(incomplete);
        Assert.Null(normal);
        Assert.Equal(3, new[] { empty!, unavailable!, incomplete! }.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void EmptyUnavailableIncompleteAndNoVolumeBitLockerStatesAreDistinguishable()
    {
        string? empty = WindowsReadinessReportService.Project(Inventory(volumes: [])).BitLockerNotice;
        string? unavailable = WindowsReadinessReportService.Project(Inventory(volumes: [], warnings: ["bitlocker.status_unavailable"])).BitLockerNotice;
        string? incomplete = WindowsReadinessReportService.Project(Inventory(volumes: [Volume()], warnings: ["bitlocker.status_incomplete"])).BitLockerNotice;
        string? noVolumes = WindowsReadinessReportService.Project(Inventory(volumes: [], warnings: ["bitlocker.no_volumes_reported"])).BitLockerNotice;
        string? normal = WindowsReadinessReportService.Project(Inventory(volumes: [Volume()])).BitLockerNotice;

        Assert.NotNull(empty);
        Assert.NotNull(unavailable);
        Assert.NotNull(incomplete);
        Assert.NotNull(noVolumes);
        Assert.Null(normal);
        Assert.Equal(4, new[] { empty!, unavailable!, incomplete!, noVolumes! }.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void UnexpectedNonCanonicalValuesAreNeverEchoedUnsafely()
    {
        ReadinessInventory inventory = Inventory(
            firmware: new FirmwareReadiness(@"C:\Users\Alice", "future_state"),
            volumes: [new BitLockerReadinessVolume("D", "token=secret", "on", "fully_encrypted", "unlocked")]);

        WindowsReadinessReportSnapshot report = WindowsReadinessReportService.Project(inventory);

        Assert.Equal("Unrecognized value", report.Firmware.BootModeText);
        Assert.Equal("Unrecognized value (future_state)", report.Firmware.SecureBootText);
        Assert.Equal("Unrecognized value", Assert.Single(report.BitLockerVolumes).VolumeTypeText);
    }

    [Theory]
    [InlineData(0UL, "0 bytes")]
    [InlineData(1023UL, "1023 bytes")]
    [InlineData(1024UL, "1 KiB (1,024 bytes)")]
    [InlineData(1536UL, "1.5 KiB (1,536 bytes)")]
    [InlineData(1073741824UL, "1 GiB (1,073,741,824 bytes)")]
    [InlineData(500107862016UL, "465.76 GiB (500,107,862,016 bytes)")]
    public void ByteFormattingIsDeterministicExactAndCultureInvariant(ulong bytes, string expected)
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            Assert.Equal(expected, WindowsReadinessReportService.FormatBytes(bytes));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    internal static ReadinessInventory Inventory(
        FirmwareReadiness? firmware = null,
        IReadOnlyList<ReadinessDisk>? disks = null,
        IReadOnlyList<BitLockerReadinessVolume>? volumes = null,
        IReadOnlyList<string>? warnings = null) => new(
            "synthetic",
            firmware ?? new FirmwareReadiness("uefi", "enabled"),
            disks ?? [Disk(0)],
            new BitLockerReadiness(volumes ?? [Volume()]),
            warnings ?? []);

    internal static ReadinessDisk Disk(uint? number, string style = "gpt", IReadOnlyList<ReadinessPartition>? partitions = null) =>
        new(number, 1073741824UL, style, true, true, false, false, partitions ?? [Partition(1)]);

    internal static ReadinessPartition Partition(uint number) =>
        new(number, 1048576UL * number, 1048576UL, null, null, null, null, null);

    internal static BitLockerReadinessVolume Volume() => new("C", "operating_system", "on", "fully_encrypted", "unlocked");

    internal sealed class CountingProvider(ReadinessInventory inventory) : IReadinessInventoryProvider
    {
        private int count;
        public int Count => Volatile.Read(ref count);
        public ReadinessInventory Collect()
        {
            Interlocked.Increment(ref count);
            return inventory;
        }
    }
}

public sealed class WindowsReadinessPageViewModelTests
{
    [Fact]
    public void InitialStateHasNoFabricatedReport()
    {
        WindowsReadinessPageViewModel viewModel = new(new FixedService(Snapshot()));

        Assert.False(viewModel.HasCompletedReport);
        Assert.Null(viewModel.Report);
        Assert.Null(viewModel.CompletedAt);
        Assert.False(viewModel.IsScanning);
        Assert.True(viewModel.CanScan);
        Assert.Null(viewModel.ScanFailureMessage);
        Assert.Equal("Waiting to scan Windows readiness.", viewModel.ScanStatusText);
    }

    [Fact]
    public async Task FirstScanPublishesAndDuplicateRequestsAreRejected()
    {
        BlockingService service = new(Snapshot());
        WindowsReadinessPageViewModel viewModel = new(service);

        Task<bool> scan = viewModel.ScanAsync();
        Assert.True(service.Started.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.True(viewModel.IsScanning);
        Assert.False(viewModel.CanScan);
        Assert.Null(viewModel.Report);
        Assert.False(await viewModel.ScanAsync());
        Assert.Equal(1, service.Count);

        service.Release();
        Assert.True(await scan);
        Assert.True(viewModel.HasCompletedReport);
        Assert.NotNull(viewModel.Report);
        Assert.NotNull(viewModel.CompletedAt);
        Assert.False(viewModel.IsScanning);
        Assert.True(viewModel.CanScan);
        Assert.Equal(1, service.Count);
    }

    [Fact]
    public async Task RefreshRetainsPreviousReportAndTimestampUntilReplacement()
    {
        WindowsReadinessReportSnapshot oldSnapshot = Snapshot("bios", "not_applicable");
        WindowsReadinessReportSnapshot newSnapshot = Snapshot("uefi", "enabled");
        QueueService service = new(oldSnapshot, new BlockingService(newSnapshot));
        WindowsReadinessPageViewModel viewModel = new(service);
        Assert.True(await viewModel.ScanAsync());
        DateTimeOffset? oldTime = viewModel.CompletedAt;

        Task<bool> refresh = viewModel.ScanAsync();
        Assert.True(service.Blocking.Started.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Same(oldSnapshot, viewModel.Report);
        Assert.Equal(oldTime, viewModel.CompletedAt);
        Assert.True(viewModel.ShowingPreviousReport);
        Assert.Contains("remain visible", viewModel.ScanStatusText, StringComparison.Ordinal);
        Assert.False(viewModel.CanScan);

        service.Blocking.Release();
        Assert.True(await refresh);
        Assert.Same(newSnapshot, viewModel.Report);
        Assert.False(viewModel.ShowingPreviousReport);
    }

    [Fact]
    public async Task SuccessfulReplacementPublishesOnlyCoherentObservableState()
    {
        WindowsReadinessReportSnapshot oldSnapshot = Snapshot("bios", "not_applicable");
        WindowsReadinessReportSnapshot newSnapshot = Snapshot("uefi", "enabled");
        QueueService service = new(oldSnapshot, new BlockingService(newSnapshot));
        WindowsReadinessPageViewModel viewModel = new(service);
        Assert.True(await viewModel.ScanAsync());
        DateTimeOffset? oldTimestamp = viewModel.CompletedAt;
        await Task.Delay(20, TestContext.Current.CancellationToken);
        List<string> incoherentNotifications = [];
        viewModel.PropertyChanged += (_, args) =>
        {
            if (ReferenceEquals(viewModel.Report, newSnapshot)
                && (viewModel.CompletedAt == oldTimestamp || !viewModel.HasCompletedReport || viewModel.IsScanning || !viewModel.CanScan))
            {
                incoherentNotifications.Add(args.PropertyName ?? "<null>");
            }
        };

        Task<bool> refresh = viewModel.ScanAsync();
        Assert.True(service.Blocking.Started.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        service.Blocking.Release();

        Assert.True(await refresh);
        Assert.Empty(incoherentNotifications);
        Assert.Same(newSnapshot, viewModel.Report);
        Assert.NotEqual(oldTimestamp, viewModel.CompletedAt);
    }

    [Fact]
    public async Task FailedRefreshRetainsPreviousReportAndNeverLeaksHostileText()
    {
        WindowsReadinessReportSnapshot first = Snapshot();
        WindowsReadinessPageViewModel viewModel = new(new FirstThenFailService(first));
        Assert.True(await viewModel.ScanAsync());
        DateTimeOffset? completed = viewModel.CompletedAt;

        Assert.False(await viewModel.ScanAsync());

        Assert.Same(first, viewModel.Report);
        Assert.Equal(completed, viewModel.CompletedAt);
        Assert.Equal(WindowsReadinessPageViewModel.SafeScanFailureMessage, viewModel.ScanFailureMessage);
        Assert.Equal(WindowsReadinessPageViewModel.SafeScanFailureMessage, viewModel.ScanStatusText);
        foreach (string text in new[] { viewModel.ScanStatusText, viewModel.ScanFailureMessage ?? string.Empty })
        {
            Assert.DoesNotContain("Alice", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("token", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("\\", text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task InitialFactoryFailureFabricatesNothingAndRetryCanSucceed()
    {
        int calls = 0;
        WindowsReadinessReportSnapshot snapshot = Snapshot();
        WindowsReadinessPageViewModel viewModel = new(
            () => Interlocked.Increment(ref calls) == 1
                ? throw new InvalidOperationException(@"C:\Users\Alice\AppData token=secret")
                : new FixedService(snapshot),
            new ReportScanCoordinator());

        Assert.False(await viewModel.ScanAsync());
        Assert.Null(viewModel.Report);
        Assert.False(viewModel.HasCompletedReport);
        Assert.Null(viewModel.CompletedAt);
        Assert.Equal(WindowsReadinessPageViewModel.SafeScanFailureMessage, viewModel.ScanFailureMessage);
        Assert.True(viewModel.CanScan);

        Assert.True(await viewModel.ScanAsync());
        Assert.Same(snapshot, viewModel.Report);
        Assert.Null(viewModel.ScanFailureMessage);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task PartialInventoryWithWarningsIsPublishedNotTreatedAsFailure()
    {
        ReadinessInventory partial = WindowsReadinessReportServiceTests.Inventory(
            disks: [WindowsReadinessReportServiceTests.Disk(0)],
            volumes: [],
            warnings: ["bitlocker.status_unavailable", "storage.layout_incomplete"]);
        WindowsReadinessPageViewModel viewModel = new(new WindowsReadinessReportService(new WindowsReadinessReportServiceTests.CountingProvider(partial)));

        Assert.True(await viewModel.ScanAsync());

        WindowsReadinessReportSnapshot report = Assert.IsType<WindowsReadinessReportSnapshot>(viewModel.Report);
        Assert.Null(viewModel.ScanFailureMessage);
        Assert.Single(report.Disks);
        Assert.Empty(report.BitLockerVolumes);
        Assert.Equal(2, report.Warnings.Count);
        Assert.NotNull(report.StorageNotice);
        Assert.NotNull(report.BitLockerNotice);
    }

    [Fact]
    public async Task EmptyCollectionsAreAValidReportDistinctFromScanFailure()
    {
        ReadinessInventory empty = WindowsReadinessReportServiceTests.Inventory(disks: [], volumes: []);
        WindowsReadinessPageViewModel viewModel = new(new WindowsReadinessReportService(new WindowsReadinessReportServiceTests.CountingProvider(empty)));

        Assert.True(await viewModel.ScanAsync());

        WindowsReadinessReportSnapshot report = Assert.IsType<WindowsReadinessReportSnapshot>(viewModel.Report);
        Assert.Empty(report.Disks);
        Assert.Empty(report.BitLockerVolumes);
        Assert.Null(viewModel.ScanFailureMessage);
        Assert.Equal("Windows reported no disks.", report.StorageNotice);
        Assert.Equal("No BitLocker volumes are listed.", report.BitLockerNotice);
    }

    [Fact]
    public async Task ReadinessWorkWaitsBehindAnActiveSharedReportScan()
    {
        ReportScanCoordinator coordinator = new();
        using ManualResetEventSlim ownerStarted = new(false);
        using ManualResetEventSlim releaseOwner = new(false);
        Task<bool> owner = coordinator.RunAsync(() => Task.Run(() =>
        {
            ownerStarted.Set();
            releaseOwner.Wait(TimeSpan.FromSeconds(10));
            return true;
        }));
        Assert.True(ownerStarted.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));

        int factoryCalls = 0;
        FixedService service = new(Snapshot());
        WindowsReadinessPageViewModel viewModel = new(() =>
        {
            Interlocked.Increment(ref factoryCalls);
            return service;
        }, coordinator);

        Task<bool> scan = viewModel.ScanAsync();
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.True(viewModel.IsScanning);
        Assert.False(scan.IsCompleted);
        Assert.Equal(0, Volatile.Read(ref factoryCalls));
        Assert.Equal(0, service.Count);

        releaseOwner.Set();
        Assert.True(await owner);
        Assert.True(await scan);
        Assert.Equal(1, Volatile.Read(ref factoryCalls));
        Assert.Equal(1, service.Count);
    }

    private static WindowsReadinessReportSnapshot Snapshot(string bootMode = "uefi", string secureBoot = "enabled") =>
        WindowsReadinessReportService.Project(WindowsReadinessReportServiceTests.Inventory(firmware: new FirmwareReadiness(bootMode, secureBoot)));

    private sealed class FixedService(WindowsReadinessReportSnapshot snapshot) : IWindowsReadinessReportService
    {
        private int count;
        public int Count => Volatile.Read(ref count);
        public WindowsReadinessReportSnapshot Scan()
        {
            Interlocked.Increment(ref count);
            return snapshot;
        }
    }

    private sealed class BlockingService(WindowsReadinessReportSnapshot snapshot) : IWindowsReadinessReportService
    {
        private readonly ManualResetEventSlim release = new(false);
        private int count;
        public ManualResetEventSlim Started { get; } = new(false);
        public int Count => Volatile.Read(ref count);
        public WindowsReadinessReportSnapshot Scan()
        {
            Interlocked.Increment(ref count);
            Started.Set();
            release.Wait(TimeSpan.FromSeconds(10));
            return snapshot;
        }

        public void Release() => release.Set();
    }

    private sealed class QueueService(WindowsReadinessReportSnapshot first, BlockingService blocking) : IWindowsReadinessReportService
    {
        private int calls;
        public BlockingService Blocking => blocking;
        public WindowsReadinessReportSnapshot Scan() => Interlocked.Increment(ref calls) == 1 ? first : blocking.Scan();
    }

    private sealed class FirstThenFailService(WindowsReadinessReportSnapshot first) : IWindowsReadinessReportService
    {
        private int calls;
        public WindowsReadinessReportSnapshot Scan() => Interlocked.Increment(ref calls) == 1
            ? first
            : throw new InvalidOperationException(@"C:\Users\Alice token=secret raw exception");
    }
}
