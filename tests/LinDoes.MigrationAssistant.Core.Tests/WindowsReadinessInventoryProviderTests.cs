using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class WindowsReadinessInventoryProviderTests
{
    [Fact]
    public void Constructor_ThrowsPlatformNotSupportedExceptionOnNonWindows()
    {
        if (OperatingSystem.IsWindows()) return;
        PlatformNotSupportedException exception = Assert.Throws<PlatformNotSupportedException>(() => new WindowsReadinessInventoryProvider());
        Assert.Contains("Windows readiness inventory requires Windows native system APIs", exception.Message, StringComparison.Ordinal);
    }

    [Fact] public void Collect_ReturnsUefiSecureBootEnabled() => AssertFirmware(WindowsFirmwareType.Uefi, true, "uefi", "enabled");
    [Fact] public void Collect_ReturnsUefiSecureBootDisabled() => AssertFirmware(WindowsFirmwareType.Uefi, false, "uefi", "disabled");
    [Fact] public void Collect_ReturnsBiosSecureBootNotApplicable() => AssertFirmware(WindowsFirmwareType.Bios, false, "bios", "not_applicable");
    [Fact]
    public void Collect_ReturnsUnknownFirmwareWithWarning()
    {
        ReadinessInventory inventory = Collect(new FakeFirmware { FirmwareType = WindowsFirmwareType.Unknown }, FakeStorage.Success([]));
        Assert.Equal("unknown", inventory.Firmware.BootMode);
        Assert.Equal("unknown", inventory.Firmware.SecureBoot);
        Assert.Contains("firmware.boot_mode_unavailable", inventory.Warnings);
    }

    [Fact]
    public void Collect_ReturnsUnknownFirmwareWithWarningForUnrecognizedFirmwareValue()
    {
        ReadinessInventory inventory = Collect(new FakeFirmware { FirmwareType = (WindowsFirmwareType)99 }, FakeStorage.Success([]));
        Assert.Equal("unknown", inventory.Firmware.BootMode);
        Assert.Equal("unknown", inventory.Firmware.SecureBoot);
        Assert.Contains("firmware.boot_mode_unavailable", inventory.Warnings);
    }

    [Fact]
    public void Collect_ReturnsUnknownSecureBootWarningWhenUnreadable()
    {
        ReadinessInventory inventory = Collect(new FakeFirmware { FirmwareType = WindowsFirmwareType.Uefi, SecureBootSucceeds = false }, FakeStorage.Success([]));
        Assert.Equal("uefi", inventory.Firmware.BootMode);
        Assert.Equal("unknown", inventory.Firmware.SecureBoot);
        Assert.Contains("firmware.secure_boot_unreadable", inventory.Warnings);
    }

    [Fact]
    public void Collect_PreservesStorageWhenFirmwareCollectionFails()
    {
        ReadinessInventory inventory = Collect(new FakeFirmware { FirmwareTypeSucceeds = false }, FakeStorage.Success([Disk(1, [Partition(1)])]));
        Assert.Equal("unknown", inventory.Firmware.BootMode);
        Assert.Single(inventory.Disks);
        Assert.Contains("firmware.boot_mode_unavailable", inventory.Warnings);
    }

    [Fact]
    public void Collect_ReturnsMultipleDisksAndPartitions()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([
            Disk(1, [Partition(2), Partition(1)]),
            Disk(0, [Partition(1)])
        ]));
        Assert.Equal([0u, 1u], inventory.Disks.Select(d => d.DiskNumber));
        Assert.Equal([1u, 2u], inventory.Disks[1].Partitions.Select(p => p.PartitionNumber));
    }

    [Fact]
    public void Collect_OrdersDisksDeterministicallyForReversedInput()
    {
        WindowsReadinessDisk[] disks = [Disk(2, []), Disk(1, []), Disk(0, [])];
        Assert.Equal(
            Collect(CompleteFirmware(), FakeStorage.Success(disks)).Disks,
            Collect(CompleteFirmware(), FakeStorage.Success(disks.Reverse().ToArray())).Disks);
    }

    [Fact]
    public void Collect_OrdersPartitionsByNumberThenOffsetForReversedInput()
    {
        WindowsReadinessPartition[] partitions = [Partition(2, offset: 30), Partition(1, offset: 20), Partition(1, offset: 10)];
        Assert.Equal(
            Collect(CompleteFirmware(), FakeStorage.Success([Disk(0, partitions)])).Disks[0].Partitions,
            Collect(CompleteFirmware(), FakeStorage.Success([Disk(0, partitions.Reverse().ToArray())])).Disks[0].Partitions);
    }

    [Theory]
    [InlineData((ushort)1, "mbr")]
    [InlineData((ushort)2, "gpt")]
    [InlineData((ushort)0, "unknown")]
    [InlineData((ushort)99, "unknown")]
    public void CanonicalizePartitionStyle_MapsNumericCimValues(ushort input, string expected) => Assert.Equal(expected, WindowsReadinessInventoryProvider.CanonicalizePartitionStyle(input));

    [Fact]
    public void Collect_NormalizesDriveLetter()
    {
        ReadinessPartition partition = SinglePartition(Partition(1, driveLetter: "c:"));
        Assert.Equal("C", partition.DriveLetter);
    }

    [Fact]
    public void Collect_PreservesGptTypeGuid()
    {
        ReadinessPartition partition = SinglePartition(Partition(1, gptType: "de94bba4-06d1-4d40-a16a-bfd50179d6ac"));
        Assert.Equal("DE94BBA4-06D1-4D40-A16A-BFD50179D6AC", partition.GptType);
    }

    [Fact]
    public void Collect_FormatsMbrTypeAsUppercaseTwoCharacterHex()
    {
        ReadinessPartition partition = SinglePartition(Partition(1, mbrType: 0x7));
        Assert.Equal("07", partition.MbrType);
    }

    [Fact]
    public void Collect_PreservesFirmwareWhenStorageFails()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Unavailable());
        Assert.Equal("uefi", inventory.Firmware.BootMode);
        Assert.Empty(inventory.Disks);
        Assert.Contains("storage.layout_unavailable", inventory.Warnings);
        Assert.DoesNotContain("storage.system_disk_not_identified", inventory.Warnings);
    }

    [Fact]
    public void Collect_PreservesSuccessfulDisksWhenStorageIsPartial()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Incomplete([Disk(0, [])]));
        Assert.Single(inventory.Disks);
        Assert.Contains("storage.layout_incomplete", inventory.Warnings);
        Assert.DoesNotContain("storage.layout_unavailable", inventory.Warnings);
    }

    [Fact]
    public void Collect_PreservesSuccessfulPartitionDataWhenStorageIsPartial()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Incomplete([Disk(0, [Partition(1), Partition(3)])]));

        ReadinessDisk disk = Assert.Single(inventory.Disks);
        Assert.Equal([1u, 3u], disk.Partitions.Select(partition => partition.PartitionNumber));
        Assert.Equal(["storage.layout_incomplete"], inventory.Warnings);
    }

    [Fact]
    public void Collect_SuccessfulZeroDisksWarnsSystemDiskNotIdentified()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([]));
        Assert.Empty(inventory.Disks);
        Assert.Contains("storage.system_disk_not_identified", inventory.Warnings);
    }

    [Fact]
    public void Collect_WarnsWhenNoBootOrSystemDiskIdentified()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([Disk(0, [Partition(1)])]));
        Assert.Contains("storage.system_disk_not_identified", inventory.Warnings);
    }

    [Fact]
    public void Collect_DoesNotWarnWhenBootOrSystemDiskIdentified()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([Disk(0, [Partition(1, isSystem: true)])]));
        Assert.DoesNotContain("storage.system_disk_not_identified", inventory.Warnings);
    }

    [Fact]
    public void Collect_OrdersMultipleWarningsDeterministically()
    {
        ReadinessInventory inventory = Collect(new FakeFirmware { FirmwareTypeSucceeds = false }, FakeStorage.Unavailable());
        Assert.Equal(["firmware.boot_mode_unavailable", "storage.layout_unavailable"], inventory.Warnings);
    }

    private static void AssertFirmware(WindowsFirmwareType type, bool secureBoot, string expectedBootMode, string expectedSecureBoot)
    {
        ReadinessInventory inventory = Collect(new FakeFirmware { FirmwareType = type, SecureBootEnabled = secureBoot }, FakeStorage.Success([]));
        Assert.Equal(expectedBootMode, inventory.Firmware.BootMode);
        Assert.Equal(expectedSecureBoot, inventory.Firmware.SecureBoot);
    }

    private static ReadinessPartition SinglePartition(WindowsReadinessPartition partition) => Assert.Single(Collect(CompleteFirmware(), FakeStorage.Success([Disk(0, [partition])])).Disks[0].Partitions);
    private static ReadinessInventory Collect(IWindowsFirmwareReadinessSource firmware, IWindowsStorageReadinessSource storage) => new WindowsReadinessInventoryProvider(firmware, storage).Collect();
    private static FakeFirmware CompleteFirmware() => new() { FirmwareType = WindowsFirmwareType.Uefi, SecureBootEnabled = true };
    private static WindowsReadinessDisk Disk(uint number, IReadOnlyList<WindowsReadinessPartition> partitions) => new(number, 1024, 2, false, false, false, false, partitions);
    private static WindowsReadinessPartition Partition(uint number, ulong offset = 0, string? driveLetter = null, bool? isSystem = false, string? gptType = null, uint? mbrType = null) => new(number, offset, 512, driveLetter, false, isSystem, gptType, mbrType);

    private sealed class FakeFirmware : IWindowsFirmwareReadinessSource
    {
        public bool FirmwareTypeSucceeds { get; set; } = true;
        public WindowsFirmwareType FirmwareType { get; set; }
        public bool SecureBootSucceeds { get; set; } = true;
        public bool SecureBootEnabled { get; set; }
        public bool TryGetFirmwareType(out WindowsFirmwareType firmwareType) { firmwareType = FirmwareType; return FirmwareTypeSucceeds; }
        public bool TryGetSecureBootEnabled(out bool enabled) { enabled = SecureBootEnabled; return SecureBootSucceeds; }
    }

    private sealed class FakeStorage : IWindowsStorageReadinessSource
    {
        private readonly WindowsStorageReadinessResult result;
        private FakeStorage(WindowsStorageReadinessResult result) => this.result = result;
        public static FakeStorage Success(IReadOnlyList<WindowsReadinessDisk> disks) => new(WindowsStorageReadinessResult.Success(disks));
        public static FakeStorage Unavailable() => new(WindowsStorageReadinessResult.Unavailable());
        public static FakeStorage Incomplete(IReadOnlyList<WindowsReadinessDisk> disks) => new(WindowsStorageReadinessResult.Incomplete(disks));
        public WindowsStorageReadinessResult Collect() => result;
    }
}
