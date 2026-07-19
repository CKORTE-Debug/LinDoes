using System.ComponentModel;
using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using Microsoft.Win32;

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

internal enum WindowsFirmwareType : uint
{
    Unknown = 0,
    Bios = 1,
    Uefi = 2
}

internal interface IWindowsFirmwareReadinessSource
{
    bool TryGetFirmwareType(out WindowsFirmwareType firmwareType);

    bool TryGetSecureBootEnabled(out bool enabled);
}

internal sealed class NativeWindowsFirmwareReadinessSource : IWindowsFirmwareReadinessSource
{
    public bool TryGetFirmwareType(out WindowsFirmwareType firmwareType)
    {
        firmwareType = WindowsFirmwareType.Unknown;
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            return GetFirmwareType(out firmwareType);
        }
        catch (Win32Exception)
        {
            return false;
        }
    }

    public bool TryGetSecureBootEnabled(out bool enabled)
    {
        enabled = false;
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        try
        {
            using RegistryKey? key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\SecureBoot\State", writable: false);
            object? value = key?.GetValue("UEFISecureBootEnabled");
            return TryNormalizeSecureBootRegistryValue(value, out enabled);
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (System.Security.SecurityException)
        {
            return false;
        }
    }

    internal static bool TryNormalizeSecureBootRegistryValue(object? value, out bool enabled)
    {
        enabled = false;
        if (value is not int intValue)
        {
            return false;
        }

        if (intValue == 0)
        {
            return true;
        }

        if (intValue == 1)
        {
            enabled = true;
            return true;
        }

        return false;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFirmwareType(out WindowsFirmwareType firmwareType);
}

internal sealed record WindowsReadinessDisk(uint? DiskNumber, ulong? SizeBytes, ushort? PartitionStyle, bool? IsBoot, bool? IsSystem, bool? IsOffline, bool? IsReadOnly, IReadOnlyList<WindowsReadinessPartition> Partitions);
internal sealed record WindowsReadinessPartition(uint PartitionNumber, ulong OffsetBytes, ulong SizeBytes, string? DriveLetter, bool? IsBoot, bool? IsSystem, string? GptType, uint? MbrType);
internal sealed record WindowsStorageReadinessResult(IReadOnlyList<WindowsReadinessDisk> Disks, bool LayoutUnavailable, bool LayoutIncomplete)
{
    public static WindowsStorageReadinessResult Success(IReadOnlyList<WindowsReadinessDisk> disks) => new(disks, false, false);
    public static WindowsStorageReadinessResult Unavailable() => new(Array.Empty<WindowsReadinessDisk>(), true, false);
    public static WindowsStorageReadinessResult Incomplete(IReadOnlyList<WindowsReadinessDisk> disks) => new(disks, false, true);
}

internal sealed record WindowsPartitionReadinessResult(IReadOnlyList<WindowsReadinessPartition> Partitions, bool LayoutIncomplete);

internal interface IWindowsStorageReadinessSource
{
    WindowsStorageReadinessResult Collect();
}

internal sealed class CimWindowsStorageReadinessSource : IWindowsStorageReadinessSource
{
    public WindowsStorageReadinessResult Collect()
    {
        if (!OperatingSystem.IsWindows())
        {
            return WindowsStorageReadinessResult.Unavailable();
        }

        List<WindowsReadinessDisk> disks = [];
        bool incomplete = false;

        try
        {
            using ManagementObjectSearcher diskSearcher = new(@"root\Microsoft\Windows\Storage", "SELECT Number, Size, PartitionStyle, IsBoot, IsSystem, IsOffline, IsReadOnly FROM MSFT_Disk");
            using ManagementObjectCollection diskObjects = diskSearcher.Get();
            foreach (ManagementObject disk in diskObjects.Cast<ManagementObject>())
            {
                try
                {
                    uint? number = TryReadDiskNumber(disk, ref incomplete);
                    WindowsPartitionReadinessResult partitions = number is null
                        ? new WindowsPartitionReadinessResult(Array.Empty<WindowsReadinessPartition>(), true)
                        : QueryPartitions(number.Value);
                    disks.Add(new WindowsReadinessDisk(
                        number,
                        ToNullableUInt64(disk["Size"]),
                        ToNullableUInt16(disk["PartitionStyle"]),
                        ToNullableBoolean(disk["IsBoot"]),
                        ToNullableBoolean(disk["IsSystem"]),
                        ToNullableBoolean(disk["IsOffline"]),
                        ToNullableBoolean(disk["IsReadOnly"]),
                        partitions.Partitions));
                    incomplete |= partitions.LayoutIncomplete;
                }
                catch (ManagementException)
                {
                    incomplete = true;
                }
                catch (InvalidCastException)
                {
                    incomplete = true;
                }
                catch (FormatException)
                {
                    incomplete = true;
                }
                catch (OverflowException)
                {
                    incomplete = true;
                }
                finally
                {
                    disk.Dispose();
                }
            }

            return CreateStorageResult(disks, incomplete);
        }
        catch (ManagementException)
        {
            return CreateStorageResult(disks, incomplete: true);
        }
        catch (UnauthorizedAccessException)
        {
            return CreateStorageResult(disks, incomplete: true);
        }
    }

    private static uint? TryReadDiskNumber(ManagementObject disk, ref bool incomplete)
    {
        try
        {
            return ToNullableUInt32(disk["Number"]);
        }
        catch (ManagementException)
        {
            incomplete = true;
            return null;
        }
        catch (COMException)
        {
            incomplete = true;
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            incomplete = true;
            return null;
        }
        catch (System.Security.SecurityException)
        {
            incomplete = true;
            return null;
        }
        catch (InvalidCastException)
        {
            incomplete = true;
            return null;
        }
        catch (FormatException)
        {
            incomplete = true;
            return null;
        }
        catch (OverflowException)
        {
            incomplete = true;
            return null;
        }
    }

    internal static WindowsStorageReadinessResult CreateStorageResult(IReadOnlyList<WindowsReadinessDisk> disks, bool incomplete)
    {
        if (disks.Count == 0)
        {
            return incomplete ? WindowsStorageReadinessResult.Unavailable() : WindowsStorageReadinessResult.Success(disks);
        }

        return incomplete ? WindowsStorageReadinessResult.Incomplete(disks) : WindowsStorageReadinessResult.Success(disks);
    }

    private static WindowsPartitionReadinessResult QueryPartitions(uint diskNumber)
    {
        string query = string.Create(CultureInfo.InvariantCulture, $"SELECT PartitionNumber, Offset, Size, DriveLetter, IsBoot, IsSystem, GptType, MbrType FROM MSFT_Partition WHERE DiskNumber = {diskNumber}");
        List<WindowsReadinessPartition> partitions = [];
        bool incomplete = false;

        try
        {
            using ManagementObjectSearcher partitionSearcher = new(@"root\Microsoft\Windows\Storage", query);
            using ManagementObjectCollection partitionObjects = partitionSearcher.Get();
            foreach (ManagementObject partition in partitionObjects.Cast<ManagementObject>())
            {
                try
                {
                    partitions.Add(new WindowsReadinessPartition(
                        Convert.ToUInt32(partition["PartitionNumber"], CultureInfo.InvariantCulture),
                        Convert.ToUInt64(partition["Offset"], CultureInfo.InvariantCulture),
                        Convert.ToUInt64(partition["Size"], CultureInfo.InvariantCulture),
                        partition["DriveLetter"]?.ToString(),
                        ToNullableBoolean(partition["IsBoot"]),
                        ToNullableBoolean(partition["IsSystem"]),
                        partition["GptType"]?.ToString(),
                        ToNullableUInt32(partition["MbrType"])));
                }
                catch (ManagementException)
                {
                    incomplete = true;
                }
                catch (InvalidCastException)
                {
                    incomplete = true;
                }
                catch (FormatException)
                {
                    incomplete = true;
                }
                catch (OverflowException)
                {
                    incomplete = true;
                }
                finally
                {
                    partition.Dispose();
                }
            }
        }
        catch (ManagementException)
        {
            incomplete = true;
        }
        catch (UnauthorizedAccessException)
        {
            incomplete = true;
        }

        return new WindowsPartitionReadinessResult(partitions, incomplete);
    }

    private static bool? ToNullableBoolean(object? value) => value is null ? null : Convert.ToBoolean(value, CultureInfo.InvariantCulture);
    private static ulong? ToNullableUInt64(object? value) => value is null ? null : Convert.ToUInt64(value, CultureInfo.InvariantCulture);
    private static uint? ToNullableUInt32(object? value) => value is null ? null : Convert.ToUInt32(value, CultureInfo.InvariantCulture);
    private static ushort? ToNullableUInt16(object? value) => value is null ? null : Convert.ToUInt16(value, CultureInfo.InvariantCulture);
}


internal sealed record WindowsBitLockerReadinessVolume(string? DriveLetter, uint? VolumeType, uint? ProtectionStatus, uint? ConversionStatus, uint? LockStatus);
internal sealed record WindowsBitLockerLockStatusResult(uint? LockStatus, bool ReadIncomplete);
internal sealed record WindowsBitLockerReadinessResult(IReadOnlyList<WindowsBitLockerReadinessVolume> Volumes, bool QueryUnavailable, bool QueryIncomplete)
{
    public static WindowsBitLockerReadinessResult Success(IReadOnlyList<WindowsBitLockerReadinessVolume> volumes) => new(volumes, false, false);
    public static WindowsBitLockerReadinessResult Unavailable() => new(Array.Empty<WindowsBitLockerReadinessVolume>(), true, false);
    public static WindowsBitLockerReadinessResult Incomplete(IReadOnlyList<WindowsBitLockerReadinessVolume> volumes) => new(volumes, false, true);
}

internal interface IWindowsBitLockerReadinessSource
{
    WindowsBitLockerReadinessResult Collect();
}

internal sealed class EmptyWindowsBitLockerReadinessSource : IWindowsBitLockerReadinessSource
{
    public WindowsBitLockerReadinessResult Collect() => WindowsBitLockerReadinessResult.Success([]);
}

internal sealed class WmiWindowsBitLockerReadinessSource : IWindowsBitLockerReadinessSource
{
    public WindowsBitLockerReadinessResult Collect()
    {
        if (!OperatingSystem.IsWindows())
        {
            return WindowsBitLockerReadinessResult.Unavailable();
        }

        List<WindowsBitLockerReadinessVolume> volumes = [];
        bool incomplete = false;

        try
        {
            using ManagementObjectSearcher searcher = new(@"root\CIMV2\Security\MicrosoftVolumeEncryption", "SELECT DriveLetter, VolumeType, ProtectionStatus, ConversionStatus FROM Win32_EncryptableVolume");
            using ManagementObjectCollection objects = searcher.Get();
            foreach (ManagementObject volume in objects.Cast<ManagementObject>())
            {
                try
                {
                    volumes.Add(CreateVolume(
                        propertyName => volume[propertyName],
                        () => TryInvokeGetLockStatus(volume),
                        ref incomplete));
                }
                catch (ManagementException)
                {
                    incomplete = true;
                }
                catch (COMException)
                {
                    incomplete = true;
                }
                catch (UnauthorizedAccessException)
                {
                    incomplete = true;
                }
                catch (System.Security.SecurityException)
                {
                    incomplete = true;
                }
                finally
                {
                    volume.Dispose();
                }
            }
        }
        catch (ManagementException)
        {
            return CreateBitLockerResult(volumes, incomplete: true);
        }
        catch (COMException)
        {
            return CreateBitLockerResult(volumes, incomplete: true);
        }
        catch (UnauthorizedAccessException)
        {
            return CreateBitLockerResult(volumes, incomplete: true);
        }
        catch (System.Security.SecurityException)
        {
            return CreateBitLockerResult(volumes, incomplete: true);
        }

        return CreateBitLockerResult(volumes, incomplete);
    }


    internal static WindowsBitLockerReadinessVolume CreateVolume(Func<string, object?> readProperty, Func<WindowsBitLockerLockStatusResult> readLockStatus, ref bool incomplete)
    {
        string? driveLetter = TryReadDriveLetter(readProperty, ref incomplete);
        uint? volumeType = TryReadNullableUInt32(readProperty, "VolumeType", ref incomplete);
        uint? protectionStatus = TryReadNullableUInt32(readProperty, "ProtectionStatus", ref incomplete);
        uint? conversionStatus = TryReadNullableUInt32(readProperty, "ConversionStatus", ref incomplete);
        WindowsBitLockerLockStatusResult lockStatusResult = readLockStatus();
        if (lockStatusResult.ReadIncomplete)
        {
            incomplete = true;
        }

        uint? lockStatus = lockStatusResult.LockStatus is 0 or 1 ? lockStatusResult.LockStatus : null;

        return new WindowsBitLockerReadinessVolume(driveLetter, volumeType, protectionStatus, conversionStatus, lockStatus);
    }

    private static string? TryReadDriveLetter(Func<string, object?> readProperty, ref bool incomplete)
    {
        object? value;
        try
        {
            value = readProperty("DriveLetter");
        }
        catch (ManagementException)
        {
            incomplete = true;
            return null;
        }
        catch (COMException)
        {
            incomplete = true;
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            incomplete = true;
            return null;
        }
        catch (System.Security.SecurityException)
        {
            incomplete = true;
            return null;
        }

        string? driveLetter = value?.ToString();
        if (driveLetter is not null && WindowsReadinessInventoryProvider.CanonicalizeDriveLetter(driveLetter) is null)
        {
            incomplete = true;
            return null;
        }

        return driveLetter;
    }

    private static uint? TryReadNullableUInt32(Func<string, object?> readProperty, string propertyName, ref bool incomplete)
    {
        try
        {
            object? value = readProperty(propertyName);
            return value is null ? null : Convert.ToUInt32(value, CultureInfo.InvariantCulture);
        }
        catch (ManagementException)
        {
            incomplete = true;
            return null;
        }
        catch (COMException)
        {
            incomplete = true;
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            incomplete = true;
            return null;
        }
        catch (System.Security.SecurityException)
        {
            incomplete = true;
            return null;
        }
        catch (InvalidCastException)
        {
            incomplete = true;
            return null;
        }
        catch (FormatException)
        {
            incomplete = true;
            return null;
        }
        catch (OverflowException)
        {
            incomplete = true;
            return null;
        }
    }

    private static WindowsBitLockerLockStatusResult TryInvokeGetLockStatus(ManagementObject volume)
    {
        try
        {
            using ManagementBaseObject? result = volume.InvokeMethod("GetLockStatus", null, null);
            uint? returnValue = result is null ? null : ToNullableUInt32(result["ReturnValue"]);
            if (returnValue != 0)
            {
                return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
            }

            return new WindowsBitLockerLockStatusResult(result is null ? null : ToNullableUInt32(result["LockStatus"]), ReadIncomplete: false);
        }
        catch (ManagementException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
        catch (COMException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
        catch (UnauthorizedAccessException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
        catch (System.Security.SecurityException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
        catch (InvalidCastException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
        catch (FormatException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
        catch (OverflowException)
        {
            return new WindowsBitLockerLockStatusResult(null, ReadIncomplete: true);
        }
    }

    internal static WindowsBitLockerReadinessResult CreateBitLockerResult(IReadOnlyList<WindowsBitLockerReadinessVolume> volumes, bool incomplete)
    {
        if (volumes.Count == 0)
        {
            return incomplete ? WindowsBitLockerReadinessResult.Unavailable() : WindowsBitLockerReadinessResult.Success(volumes);
        }

        return incomplete ? WindowsBitLockerReadinessResult.Incomplete(volumes) : WindowsBitLockerReadinessResult.Success(volumes);
    }

    private static uint? ToNullableUInt32(object? value) => value is null ? null : Convert.ToUInt32(value, CultureInfo.InvariantCulture);
}
