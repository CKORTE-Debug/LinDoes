using System.Globalization;

namespace LinDoes.MigrationAssistant.Core;

public sealed class WindowsReadinessInventoryProvider : IReadinessInventoryProvider
{
    public const string StableSource = "windows-readiness";

    private readonly IWindowsFirmwareReadinessSource firmwareSource;
    private readonly IWindowsStorageReadinessSource storageSource;
    private readonly IWindowsBitLockerReadinessSource bitLockerSource;

    public WindowsReadinessInventoryProvider()
        : this(CreateNativeFirmwareSource(), CreateNativeStorageSource(), CreateNativeBitLockerSource())
    {
    }

    internal WindowsReadinessInventoryProvider(IWindowsFirmwareReadinessSource firmwareSource, IWindowsStorageReadinessSource storageSource)
        : this(firmwareSource, storageSource, new EmptyWindowsBitLockerReadinessSource())
    {
    }

    internal WindowsReadinessInventoryProvider(IWindowsFirmwareReadinessSource firmwareSource, IWindowsStorageReadinessSource storageSource, IWindowsBitLockerReadinessSource bitLockerSource)
    {
        this.firmwareSource = firmwareSource;
        this.storageSource = storageSource;
        this.bitLockerSource = bitLockerSource;
    }

    public ReadinessInventory Collect()
    {
        List<string> warnings = [];
        FirmwareReadiness firmware = CollectFirmware(warnings);
        WindowsStorageReadinessResult storage = storageSource.Collect();
        IReadOnlyList<ReadinessDisk> disks = CollectStorage(storage, warnings);
        WindowsBitLockerReadinessResult bitLockerResult = bitLockerSource.Collect();
        BitLockerReadiness bitLocker = CollectBitLocker(bitLockerResult, warnings);

        if (!storage.LayoutUnavailable && !storage.LayoutIncomplete && !disks.Any(disk => disk.IsBoot == true || disk.IsSystem == true || disk.Partitions.Any(partition => partition.IsBoot == true || partition.IsSystem == true)))
        {
            warnings.Add("storage.system_disk_not_identified");
        }

        return new ReadinessInventory(
            StableSource,
            firmware,
            disks,
            bitLocker,
            warnings.OrderBy(warning => warning, StringComparer.Ordinal).ToArray());
    }

    internal static string CanonicalizeBootMode(WindowsFirmwareType firmwareType) => firmwareType switch
    {
        WindowsFirmwareType.Bios => "bios",
        WindowsFirmwareType.Uefi => "uefi",
        _ => "unknown"
    };

    internal static string CanonicalizePartitionStyle(ushort? partitionStyle) => partitionStyle switch
    {
        1 => "mbr",
        2 => "gpt",
        _ => "unknown"
    };

    internal static string? CanonicalizeDriveLetter(string? driveLetter)
    {
        string value = (driveLetter ?? string.Empty).Trim().TrimEnd(':');
        return value.Length == 1 && char.IsAsciiLetter(value[0]) ? value.ToUpperInvariant() : null;
    }


    internal static string CanonicalizeVolumeType(uint? volumeType) => volumeType switch
    {
        0 => "operating_system",
        1 => "fixed_data",
        2 => "removable",
        _ => "unknown"
    };

    internal static string CanonicalizeProtectionStatus(uint? protectionStatus) => protectionStatus switch
    {
        0 => "off",
        1 => "on",
        _ => "unknown"
    };

    internal static string CanonicalizeConversionStatus(uint? conversionStatus) => conversionStatus switch
    {
        0 => "fully_decrypted",
        1 => "fully_encrypted",
        2 => "encryption_in_progress",
        3 => "decryption_in_progress",
        4 => "encryption_paused",
        5 => "decryption_paused",
        _ => "unknown"
    };

    internal static string CanonicalizeLockStatus(uint? lockStatus) => lockStatus switch
    {
        0 => "unlocked",
        1 => "locked",
        _ => "unknown"
    };

    internal static IReadOnlyList<BitLockerReadinessVolume> SortBitLockerVolumes(IEnumerable<WindowsBitLockerReadinessVolume> volumes) => volumes
        .Select(volume => new BitLockerReadinessVolume(
            CanonicalizeDriveLetter(volume.DriveLetter),
            CanonicalizeVolumeType(volume.VolumeType),
            CanonicalizeProtectionStatus(volume.ProtectionStatus),
            CanonicalizeConversionStatus(volume.ConversionStatus),
            CanonicalizeLockStatus(volume.LockStatus)))
        .OrderBy(volume => volume.DriveLetter is null)
        .ThenBy(volume => volume.DriveLetter, StringComparer.Ordinal)
        .ThenBy(volume => volume.VolumeType, StringComparer.Ordinal)
        .ThenBy(volume => volume.ProtectionStatus, StringComparer.Ordinal)
        .ThenBy(volume => volume.ConversionStatus, StringComparer.Ordinal)
        .ThenBy(volume => volume.LockStatus, StringComparer.Ordinal)
        .ToArray();

    internal static string? CanonicalizeGptType(string? gptType)
    {
        string value = (gptType ?? string.Empty).Trim();
        return Guid.TryParse(value, out Guid guid) ? guid.ToString("D", CultureInfo.InvariantCulture).ToUpperInvariant() : null;
    }

    internal static string? CanonicalizeMbrType(uint? mbrType) => mbrType is <= 0xFF
        ? mbrType.Value.ToString("X2", CultureInfo.InvariantCulture)
        : null;

    internal static IReadOnlyList<ReadinessDisk> SortDisks(IEnumerable<WindowsReadinessDisk> disks) => disks
        .OrderBy(disk => disk.DiskNumber is null)
        .ThenBy(disk => disk.DiskNumber ?? uint.MaxValue)
        .ThenBy(disk => disk.SizeBytes ?? ulong.MaxValue)
        .ThenBy(disk => disk.PartitionStyle ?? ushort.MaxValue)
        .ThenBy(disk => disk.IsBoot)
        .ThenBy(disk => disk.IsSystem)
        .ThenBy(disk => disk.IsOffline)
        .ThenBy(disk => disk.IsReadOnly)
        .Select(disk => new ReadinessDisk(
            disk.DiskNumber,
            disk.SizeBytes,
            CanonicalizePartitionStyle(disk.PartitionStyle),
            disk.IsBoot,
            disk.IsSystem,
            disk.IsOffline,
            disk.IsReadOnly,
            disk.Partitions
                .OrderBy(partition => partition.PartitionNumber)
                .ThenBy(partition => partition.OffsetBytes)
                .Select(partition => new ReadinessPartition(
                    partition.PartitionNumber,
                    partition.OffsetBytes,
                    partition.SizeBytes,
                    CanonicalizeDriveLetter(partition.DriveLetter),
                    partition.IsBoot,
                    partition.IsSystem,
                    CanonicalizeGptType(partition.GptType),
                    CanonicalizeMbrType(partition.MbrType)))
                .ToArray()))
        .ToArray();

    private FirmwareReadiness CollectFirmware(List<string> warnings)
    {
        string bootMode;
        if (firmwareSource.TryGetFirmwareType(out WindowsFirmwareType firmwareType))
        {
            bootMode = CanonicalizeBootMode(firmwareType);
            if (bootMode == "unknown")
            {
                warnings.Add("firmware.boot_mode_unavailable");
            }
        }
        else
        {
            bootMode = "unknown";
            warnings.Add("firmware.boot_mode_unavailable");
        }

        string secureBoot = bootMode switch
        {
            "bios" => "not_applicable",
            "uefi" => CollectUefiSecureBoot(warnings),
            _ => "unknown"
        };

        return new FirmwareReadiness(bootMode, secureBoot);
    }

    private string CollectUefiSecureBoot(List<string> warnings)
    {
        if (firmwareSource.TryGetSecureBootEnabled(out bool enabled))
        {
            return enabled ? "enabled" : "disabled";
        }

        warnings.Add("firmware.secure_boot_unreadable");
        return "unknown";
    }

    private static IReadOnlyList<ReadinessDisk> CollectStorage(WindowsStorageReadinessResult result, List<string> warnings)
    {
        if (result.LayoutUnavailable)
        {
            warnings.Add("storage.layout_unavailable");
        }
        else if (result.LayoutIncomplete)
        {
            warnings.Add("storage.layout_incomplete");
        }

        return SortDisks(result.Disks);
    }


    private static BitLockerReadiness CollectBitLocker(WindowsBitLockerReadinessResult result, List<string> warnings)
    {
        if (result.QueryUnavailable)
        {
            warnings.Add("bitlocker.status_unavailable");
        }
        else if (result.QueryIncomplete)
        {
            warnings.Add("bitlocker.status_incomplete");
        }

        IReadOnlyList<BitLockerReadinessVolume> volumes = SortBitLockerVolumes(result.Volumes);
        if (!result.QueryUnavailable)
        {
            if (volumes.Count == 0)
            {
                if (!result.QueryIncomplete)
                {
                    warnings.Add("bitlocker.no_volumes_reported");
                }
            }
            else if (!volumes.Any(volume => volume.VolumeType == "operating_system"))
            {
                warnings.Add("bitlocker.os_volume_not_identified");
            }
        }

        return new BitLockerReadiness(volumes);
    }

    private static IWindowsFirmwareReadinessSource CreateNativeFirmwareSource()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows readiness inventory requires Windows native system APIs.");
        }

        return new NativeWindowsFirmwareReadinessSource();
    }

    private static IWindowsStorageReadinessSource CreateNativeStorageSource()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows readiness inventory requires Windows native system APIs.");
        }

        return new CimWindowsStorageReadinessSource();
    }

    private static IWindowsBitLockerReadinessSource CreateNativeBitLockerSource()
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Windows readiness inventory requires Windows native system APIs.");
        }

        return new WmiWindowsBitLockerReadinessSource();
    }
}
