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

    [Theory]
    [InlineData(0, true, false)]
    [InlineData(1, true, true)]
    [InlineData(2, false, false)]
    public void TryNormalizeSecureBootRegistryValue_AcceptsOnlyZeroAndOne(int value, bool expectedSuccess, bool expectedEnabled)
    {
        bool success = NativeWindowsFirmwareReadinessSource.TryNormalizeSecureBootRegistryValue(value, out bool enabled);

        Assert.Equal(expectedSuccess, success);
        Assert.Equal(expectedEnabled, enabled);
    }

    [Fact]
    public void Collect_ReturnsUnknownSecureBootWarningForUnexpectedRegistryValue()
    {
        ReadinessInventory inventory = Collect(new RegistryValueFirmware(2), FakeStorage.Success([]));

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
        Assert.Equal(new uint?[] { 0u, 1u }, inventory.Disks.Select(d => d.DiskNumber));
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
    public void Collect_SortsKnownDiskNumbersBeforeNullDiskNumbers()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Incomplete([
            Disk(null, sizeBytes: 10, partitions: []),
            Disk(2, sizeBytes: 20, partitions: []),
            Disk(1, sizeBytes: 30, partitions: [])
        ]));

        Assert.Equal(new uint?[] { 1u, 2u, null }, inventory.Disks.Select(disk => disk.DiskNumber));
    }

    [Fact]
    public void Collect_OrdersNullDiskNumbersDeterministicallyForReversedInput()
    {
        WindowsReadinessDisk[] disks = [
            Disk(null, sizeBytes: 30, partitionStyle: 2, isBoot: false, isSystem: true, partitions: []),
            Disk(null, sizeBytes: 10, partitionStyle: 1, isBoot: false, isSystem: false, partitions: []),
            Disk(0, sizeBytes: 20, partitions: [])
        ];

        Assert.Equal(
            Collect(CompleteFirmware(), FakeStorage.Incomplete(disks)).Disks,
            Collect(CompleteFirmware(), FakeStorage.Incomplete(disks.Reverse().ToArray())).Disks);
    }

    [Fact]
    public void Collect_PreservesNullDiskNumberDisk()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Incomplete([Disk(null, sizeBytes: 4096, partitions: [])]));

        ReadinessDisk disk = Assert.Single(inventory.Disks);
        Assert.Null(disk.DiskNumber);
        Assert.Equal(4096ul, disk.SizeBytes);
        Assert.Equal("gpt", disk.PartitionStyle);
        Assert.Contains("storage.layout_incomplete", inventory.Warnings);
    }

    [Fact]
    public void Collect_OrdersPartitionsByNumberThenOffsetForReversedInput()
    {
        WindowsReadinessPartition[] partitions = [Partition(2, offset: 30), Partition(1, offset: 20), Partition(1, offset: 10)];
        Assert.Equal(
            Collect(CompleteFirmware(), FakeStorage.Success([Disk(0, partitions)])).Disks[0].Partitions,
            Collect(CompleteFirmware(), FakeStorage.Success([Disk(0, partitions.Reverse().ToArray())])).Disks[0].Partitions);
    }

    [Fact]
    public void CreateStorageResult_ReturnsUnavailableWhenFailureOccursBeforeAnyDiskIsCollected()
    {
        WindowsStorageReadinessResult result = CimWindowsStorageReadinessSource.CreateStorageResult([], incomplete: true);

        Assert.True(result.LayoutUnavailable);
        Assert.False(result.LayoutIncomplete);
        Assert.Empty(result.Disks);
    }

    [Fact]
    public void CreateStorageResult_ReturnsIncompleteWhenFailureOccursAfterDiskIsCollected()
    {
        WindowsReadinessDisk disk = Disk(0, []);

        WindowsStorageReadinessResult result = CimWindowsStorageReadinessSource.CreateStorageResult([disk], incomplete: true);

        Assert.False(result.LayoutUnavailable);
        Assert.True(result.LayoutIncomplete);
        Assert.Equal([disk], result.Disks);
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



    [Fact]
    public void Collect_ReturnsOperatingSystemVolumeProtectedFullyEncryptedUnlocked()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([]), FakeBitLocker.Success([BitLockerVolume("c:", 0, 1, 1, 0)]));

        BitLockerReadinessVolume volume = Assert.Single(inventory.BitLocker.Volumes);
        Assert.Equal("C", volume.DriveLetter);
        Assert.Equal("operating_system", volume.VolumeType);
        Assert.Equal("on", volume.ProtectionStatus);
        Assert.Equal("fully_encrypted", volume.ConversionStatus);
        Assert.Equal("unlocked", volume.LockStatus);
    }

    [Theory]
    [InlineData(0u, "operating_system")]
    [InlineData(1u, "fixed_data")]
    [InlineData(2u, "removable")]
    [InlineData(3u, "unknown")]
    [InlineData(65536u, "unknown")]
    public void CanonicalizeVolumeType_MapsNumericWmiValues(uint input, string expected) => Assert.Equal(expected, WindowsReadinessInventoryProvider.CanonicalizeVolumeType(input));

    [Theory]
    [InlineData(0u, "off")]
    [InlineData(1u, "on")]
    [InlineData(2u, "unknown")]
    [InlineData(99u, "unknown")]
    public void CanonicalizeProtectionStatus_MapsNumericWmiValues(uint input, string expected) => Assert.Equal(expected, WindowsReadinessInventoryProvider.CanonicalizeProtectionStatus(input));

    [Theory]
    [InlineData(0u, "fully_decrypted")]
    [InlineData(1u, "fully_encrypted")]
    [InlineData(2u, "encryption_in_progress")]
    [InlineData(3u, "decryption_in_progress")]
    [InlineData(4u, "encryption_paused")]
    [InlineData(5u, "decryption_paused")]
    [InlineData(6u, "unknown")]
    public void CanonicalizeConversionStatus_MapsNumericWmiValues(uint input, string expected) => Assert.Equal(expected, WindowsReadinessInventoryProvider.CanonicalizeConversionStatus(input));

    [Theory]
    [InlineData(0u, "unlocked")]
    [InlineData(1u, "locked")]
    [InlineData(2u, "unknown")]
    public void CanonicalizeLockStatus_MapsNumericWmiValues(uint input, string expected) => Assert.Equal(expected, WindowsReadinessInventoryProvider.CanonicalizeLockStatus(input));

    [Fact]
    public void Collect_PreservesProtectionOffAndFullyEncryptedAsSeparateFacts()
    {
        BitLockerReadinessVolume volume = SingleBitLockerVolume(BitLockerVolume("D", 1, 0, 1, 0));
        Assert.Equal("off", volume.ProtectionStatus);
        Assert.Equal("fully_encrypted", volume.ConversionStatus);
    }

    [Theory]
    [InlineData("c:", "C")]
    [InlineData(" d ", "D")]
    [InlineData(null, null)]
    [InlineData("C:\\", null)]
    public void Collect_NormalizesBitLockerDriveLetter(string? input, string? expected)
    {
        BitLockerReadinessVolume volume = SingleBitLockerVolume(BitLockerVolume(input, 0, 1, 1, 0));
        Assert.Equal(expected, volume.DriveLetter);
    }

    [Fact]
    public void Collect_ReturnsMultipleBitLockerVolumes()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([]), FakeBitLocker.Success([
            BitLockerVolume("E", 2, 0, 0, 0),
            BitLockerVolume("C", 0, 1, 1, 0),
            BitLockerVolume(null, 1, 2, 6, 2)
        ]));

        Assert.Equal(["C", "E", null], inventory.BitLocker.Volumes.Select(volume => volume.DriveLetter));
    }

    [Fact]
    public void Collect_OrdersBitLockerVolumesDeterministicallyForReversedInput()
    {
        WindowsBitLockerReadinessVolume[] volumes = [
            BitLockerVolume(null, 1, 0, 0, 0),
            BitLockerVolume("D", 1, 1, 1, 1),
            BitLockerVolume("C", 0, 1, 1, 0)
        ];

        Assert.Equal(
            Collect(CompleteFirmware(), FakeStorage.Success([]), FakeBitLocker.Success(volumes)).BitLocker.Volumes,
            Collect(CompleteFirmware(), FakeStorage.Success([]), FakeBitLocker.Success(volumes.Reverse().ToArray())).BitLocker.Volumes);
    }

    [Fact]
    public void Collect_PreservesFirmwareAndStorageWhenBitLockerFails()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([Disk(0, [Partition(1, isSystem: true)])]), FakeBitLocker.Unavailable());

        Assert.Equal("uefi", inventory.Firmware.BootMode);
        Assert.Single(inventory.Disks);
        Assert.Empty(inventory.BitLocker.Volumes);
        Assert.Contains("bitlocker.status_unavailable", inventory.Warnings);
    }

    [Fact]
    public void Collect_PreservesSuccessfulVolumesWhenBitLockerIsPartial()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([]), FakeBitLocker.Incomplete([BitLockerVolume("C", 0, 1, 1, 0)]));

        Assert.Single(inventory.BitLocker.Volumes);
        Assert.Contains("bitlocker.status_incomplete", inventory.Warnings);
        Assert.DoesNotContain("bitlocker.status_unavailable", inventory.Warnings);
    }

    [Fact]
    public void CreateBitLockerResult_ReturnsUnavailableWhenFailureOccursBeforeAnyVolumeIsCollected()
    {
        WindowsBitLockerReadinessResult result = WmiWindowsBitLockerReadinessSource.CreateBitLockerResult([], incomplete: true);
        Assert.True(result.QueryUnavailable);
        Assert.False(result.QueryIncomplete);
        Assert.Empty(result.Volumes);
    }

    [Fact]
    public void CreateBitLockerResult_ReturnsIncompleteWhenFailureOccursAfterVolumeIsCollected()
    {
        WindowsBitLockerReadinessVolume volume = BitLockerVolume("C", 0, 1, 1, 0);
        WindowsBitLockerReadinessResult result = WmiWindowsBitLockerReadinessSource.CreateBitLockerResult([volume], incomplete: true);
        Assert.False(result.QueryUnavailable);
        Assert.True(result.QueryIncomplete);
        Assert.Equal([volume], result.Volumes);
    }

    [Fact]
    public void Collect_SuccessfulZeroBitLockerVolumesAddsNeutralWarning()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([]), FakeBitLocker.Success([]));
        Assert.Empty(inventory.BitLocker.Volumes);
        Assert.Contains("bitlocker.no_volumes_reported", inventory.Warnings);
    }

    [Fact]
    public void Collect_WarnsWhenNoOperatingSystemBitLockerVolumeIdentified()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([]), FakeBitLocker.Success([BitLockerVolume("D", 1, 1, 1, 0)]));
        Assert.Contains("bitlocker.os_volume_not_identified", inventory.Warnings);
    }

    [Fact]
    public void Collect_DoesNotAssumeCIsOperatingSystemVolume()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([]), FakeBitLocker.Success([BitLockerVolume("C", 1, 1, 1, 0)]));
        Assert.Contains("bitlocker.os_volume_not_identified", inventory.Warnings);
    }


    [Fact]
    public void Collect_MalformedBitLockerVolumeFieldsBecomeUnknownWithoutDroppingVolume()
    {
        BitLockerReadinessVolume volume = SingleBitLockerVolume(BitLockerVolume("C", null, null, null, null));

        Assert.Equal("C", volume.DriveLetter);
        Assert.Equal("unknown", volume.VolumeType);
        Assert.Equal("unknown", volume.ProtectionStatus);
        Assert.Equal("unknown", volume.ConversionStatus);
        Assert.Equal("unknown", volume.LockStatus);
    }

    [Fact]
    public void Collect_UnknownBitLockerEnumValuesBecomeUnknown()
    {
        BitLockerReadinessVolume volume = SingleBitLockerVolume(BitLockerVolume("Z", 99, 99, 99, 99));
        Assert.Equal("unknown", volume.VolumeType);
        Assert.Equal("unknown", volume.ProtectionStatus);
        Assert.Equal("unknown", volume.ConversionStatus);
        Assert.Equal("unknown", volume.LockStatus);
    }


    [Fact]
    public void CreateVolume_PreservesVolumeWhenVolumeTypeIsMalformed()
    {
        bool incomplete = false;
        WindowsBitLockerReadinessVolume volume = WmiWindowsBitLockerReadinessSource.CreateVolume(
            PropertyReader(new Dictionary<string, object?>
            {
                ["DriveLetter"] = "C:",
                ["VolumeType"] = "not-a-number",
                ["ProtectionStatus"] = 1u,
                ["ConversionStatus"] = 1u
            }),
            () => new WindowsBitLockerLockStatusResult(0u, ReadIncomplete: false),
            ref incomplete);

        Assert.True(incomplete);
        Assert.Equal("C:", volume.DriveLetter);
        Assert.Null(volume.VolumeType);
        Assert.Equal(1u, volume.ProtectionStatus);
        Assert.Equal(1u, volume.ConversionStatus);
        Assert.Equal(0u, volume.LockStatus);
    }

    [Fact]
    public void CreateVolume_PreservesVolumeWhenProtectionStatusIsMalformed()
    {
        bool incomplete = false;
        WindowsBitLockerReadinessVolume volume = WmiWindowsBitLockerReadinessSource.CreateVolume(
            PropertyReader(new Dictionary<string, object?>
            {
                ["DriveLetter"] = "C:",
                ["VolumeType"] = 0u,
                ["ProtectionStatus"] = "not-a-number",
                ["ConversionStatus"] = 1u
            }),
            () => new WindowsBitLockerLockStatusResult(0u, ReadIncomplete: false),
            ref incomplete);

        Assert.True(incomplete);
        Assert.Equal(0u, volume.VolumeType);
        Assert.Null(volume.ProtectionStatus);
        Assert.Equal(1u, volume.ConversionStatus);
        Assert.Equal(0u, volume.LockStatus);
    }

    [Fact]
    public void CreateVolume_PreservesVolumeWhenConversionStatusIsMalformed()
    {
        bool incomplete = false;
        WindowsBitLockerReadinessVolume volume = WmiWindowsBitLockerReadinessSource.CreateVolume(
            PropertyReader(new Dictionary<string, object?>
            {
                ["DriveLetter"] = "C:",
                ["VolumeType"] = 0u,
                ["ProtectionStatus"] = 1u,
                ["ConversionStatus"] = "not-a-number"
            }),
            () => new WindowsBitLockerLockStatusResult(0u, ReadIncomplete: false),
            ref incomplete);

        Assert.True(incomplete);
        Assert.Equal(0u, volume.VolumeType);
        Assert.Equal(1u, volume.ProtectionStatus);
        Assert.Null(volume.ConversionStatus);
        Assert.Equal(0u, volume.LockStatus);
    }

    [Fact]
    public void CreateVolume_PreservesVolumeWhenLockStatusReadFails()
    {
        bool incomplete = false;
        WindowsBitLockerReadinessVolume volume = WmiWindowsBitLockerReadinessSource.CreateVolume(
            PropertyReader(new Dictionary<string, object?>
            {
                ["DriveLetter"] = "C:",
                ["VolumeType"] = 0u,
                ["ProtectionStatus"] = 1u,
                ["ConversionStatus"] = 1u
            }),
            () => new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true),
            ref incomplete);

        Assert.True(incomplete);
        Assert.Equal(0u, volume.VolumeType);
        Assert.Equal(1u, volume.ProtectionStatus);
        Assert.Equal(1u, volume.ConversionStatus);
        Assert.Null(volume.LockStatus);
    }

    [Fact]
    public void CreateVolume_PreservesVolumeWhenDriveLetterIsUnusable()
    {
        bool incomplete = false;
        WindowsBitLockerReadinessVolume volume = WmiWindowsBitLockerReadinessSource.CreateVolume(
            PropertyReader(new Dictionary<string, object?>
            {
                ["DriveLetter"] = "C:\\",
                ["VolumeType"] = 0u,
                ["ProtectionStatus"] = 1u,
                ["ConversionStatus"] = 1u
            }),
            () => new WindowsBitLockerLockStatusResult(0u, ReadIncomplete: false),
            ref incomplete);

        Assert.True(incomplete);
        Assert.Null(volume.DriveLetter);
        Assert.Equal(0u, volume.VolumeType);
    }


    [Fact]
    public void CreateVolume_UnknownLockStatusValueDoesNotMarkEnumerationIncomplete()
    {
        bool incomplete = false;
        WindowsBitLockerReadinessVolume volume = WmiWindowsBitLockerReadinessSource.CreateVolume(
            PropertyReader(new Dictionary<string, object?>
            {
                ["DriveLetter"] = "C:",
                ["VolumeType"] = 0u,
                ["ProtectionStatus"] = 1u,
                ["ConversionStatus"] = 1u
            }),
            () => new WindowsBitLockerLockStatusResult(2u, ReadIncomplete: false),
            ref incomplete);

        Assert.False(incomplete);
        Assert.Null(volume.LockStatus);
    }


    [Fact]
    public void Collect_PreservesVolumeAndWarnsIncompleteWhenLockStatusReaderThrowsInvalidOperationException()
    {
        bool incomplete = false;
        WindowsBitLockerReadinessVolume rawVolume = WmiWindowsBitLockerReadinessSource.CreateVolume(
            PropertyReader(new Dictionary<string, object?>
            {
                ["DriveLetter"] = "C:",
                ["VolumeType"] = 0u,
                ["ProtectionStatus"] = 1u,
                ["ConversionStatus"] = 1u
            }),
            () => throw new InvalidOperationException("simulated GetLockStatus invalid state"),
            ref incomplete);

        Assert.True(incomplete);
        Assert.Equal("C:", rawVolume.DriveLetter);
        Assert.Equal(0u, rawVolume.VolumeType);
        Assert.Equal(1u, rawVolume.ProtectionStatus);
        Assert.Equal(1u, rawVolume.ConversionStatus);
        Assert.Null(rawVolume.LockStatus);

        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([]), FakeBitLocker.Incomplete([rawVolume]));

        BitLockerReadinessVolume volume = Assert.Single(inventory.BitLocker.Volumes);
        Assert.Equal("C", volume.DriveLetter);
        Assert.Equal("operating_system", volume.VolumeType);
        Assert.Equal("on", volume.ProtectionStatus);
        Assert.Equal("fully_encrypted", volume.ConversionStatus);
        Assert.Equal("unknown", volume.LockStatus);
        Assert.Contains("bitlocker.status_incomplete", inventory.Warnings);
    }

    [Fact]
    public void Collect_PartialBitLockerWithoutCollectedOsVolumeEmitsIncompleteAndOsNotIdentified()
    {
        ReadinessInventory inventory = Collect(CompleteFirmware(), FakeStorage.Success([]), FakeBitLocker.Incomplete([BitLockerVolume("D", 1, 1, 1, 0)]));

        Assert.Contains("bitlocker.status_incomplete", inventory.Warnings);
        Assert.Contains("bitlocker.os_volume_not_identified", inventory.Warnings);
    }

    [Fact]
    public void Collect_OrdersCombinedWarningsDeterministically()
    {
        ReadinessInventory inventory = Collect(new FakeFirmware { FirmwareTypeSucceeds = false }, FakeStorage.Unavailable(), FakeBitLocker.Unavailable());
        Assert.Equal(["bitlocker.status_unavailable", "firmware.boot_mode_unavailable", "storage.layout_unavailable"], inventory.Warnings);
    }

    private static void AssertFirmware(WindowsFirmwareType type, bool secureBoot, string expectedBootMode, string expectedSecureBoot)
    {
        ReadinessInventory inventory = Collect(new FakeFirmware { FirmwareType = type, SecureBootEnabled = secureBoot }, FakeStorage.Success([]));
        Assert.Equal(expectedBootMode, inventory.Firmware.BootMode);
        Assert.Equal(expectedSecureBoot, inventory.Firmware.SecureBoot);
    }

    private static ReadinessPartition SinglePartition(WindowsReadinessPartition partition) => Assert.Single(Collect(CompleteFirmware(), FakeStorage.Success([Disk(0, [partition])])).Disks[0].Partitions);
    private static ReadinessInventory Collect(IWindowsFirmwareReadinessSource firmware, IWindowsStorageReadinessSource storage) => Collect(firmware, storage, FakeBitLocker.Success([BitLockerVolume("C", 0, 1, 1, 0)]));
    private static ReadinessInventory Collect(IWindowsFirmwareReadinessSource firmware, IWindowsStorageReadinessSource storage, IWindowsBitLockerReadinessSource bitLocker) => new WindowsReadinessInventoryProvider(firmware, storage, bitLocker).Collect();
    private static FakeFirmware CompleteFirmware() => new() { FirmwareType = WindowsFirmwareType.Uefi, SecureBootEnabled = true };
    private static WindowsReadinessDisk Disk(uint? number, IReadOnlyList<WindowsReadinessPartition> partitions) => Disk(number, sizeBytes: 1024, partitions: partitions);
    private static WindowsReadinessDisk Disk(uint? number, ulong? sizeBytes, IReadOnlyList<WindowsReadinessPartition> partitions, ushort? partitionStyle = 2, bool? isBoot = false, bool? isSystem = false, bool? isOffline = false, bool? isReadOnly = false) => new(number, sizeBytes, partitionStyle, isBoot, isSystem, isOffline, isReadOnly, partitions);
    private static WindowsReadinessPartition Partition(uint number, ulong offset = 0, string? driveLetter = null, bool? isSystem = false, string? gptType = null, uint? mbrType = null) => new(number, offset, 512, driveLetter, false, isSystem, gptType, mbrType);
    private static WindowsBitLockerReadinessVolume BitLockerVolume(string? driveLetter, uint? volumeType, uint? protectionStatus, uint? conversionStatus, uint? lockStatus) => new(driveLetter, volumeType, protectionStatus, conversionStatus, lockStatus);
    private static BitLockerReadinessVolume SingleBitLockerVolume(WindowsBitLockerReadinessVolume volume) => Assert.Single(Collect(CompleteFirmware(), FakeStorage.Success([]), FakeBitLocker.Success([volume])).BitLocker.Volumes);
    private static Func<string, object?> PropertyReader(IReadOnlyDictionary<string, object?> properties) => propertyName => properties[propertyName];

    private sealed class FakeFirmware : IWindowsFirmwareReadinessSource
    {
        public bool FirmwareTypeSucceeds { get; set; } = true;
        public WindowsFirmwareType FirmwareType { get; set; }
        public bool SecureBootSucceeds { get; set; } = true;
        public bool SecureBootEnabled { get; set; }
        public bool TryGetFirmwareType(out WindowsFirmwareType firmwareType) { firmwareType = FirmwareType; return FirmwareTypeSucceeds; }
        public bool TryGetSecureBootEnabled(out bool enabled) { enabled = SecureBootEnabled; return SecureBootSucceeds; }
    }

    private sealed class RegistryValueFirmware(object? registryValue) : IWindowsFirmwareReadinessSource
    {
        public bool TryGetFirmwareType(out WindowsFirmwareType firmwareType)
        {
            firmwareType = WindowsFirmwareType.Uefi;
            return true;
        }

        public bool TryGetSecureBootEnabled(out bool enabled) => NativeWindowsFirmwareReadinessSource.TryNormalizeSecureBootRegistryValue(registryValue, out enabled);
    }

    private sealed class FakeBitLocker : IWindowsBitLockerReadinessSource
    {
        private readonly WindowsBitLockerReadinessResult result;
        private FakeBitLocker(WindowsBitLockerReadinessResult result) => this.result = result;
        public static FakeBitLocker Success(IReadOnlyList<WindowsBitLockerReadinessVolume> volumes) => new(WindowsBitLockerReadinessResult.Success(volumes));
        public static FakeBitLocker Unavailable() => new(WindowsBitLockerReadinessResult.Unavailable());
        public static FakeBitLocker Incomplete(IReadOnlyList<WindowsBitLockerReadinessVolume> volumes) => new(WindowsBitLockerReadinessResult.Incomplete(volumes));
        public WindowsBitLockerReadinessResult Collect() => result;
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
