using System.Globalization;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Application;

public interface IWindowsReadinessReportService
{
    WindowsReadinessReportSnapshot Scan();
}

public sealed class WindowsReadinessReportService(IReadinessInventoryProvider provider) : IWindowsReadinessReportService
{
    private readonly IReadinessInventoryProvider provider = provider ?? throw new ArgumentNullException(nameof(provider));

    public static WindowsReadinessReportService CreateDefault() => new(new WindowsReadinessInventoryProvider());

    public WindowsReadinessReportSnapshot Scan()
    {
        ReadinessInventory inventory = provider.Collect();
        return new(
            new(inventory.Firmware.BootMode, Display(inventory.Firmware.BootMode), inventory.Firmware.SecureBoot, Display(inventory.Firmware.SecureBoot)),
            inventory.Disks.Select(Project).ToArray(),
            inventory.BitLocker.Volumes.Select(volume => new BitLockerVolumePresentation(
                volume.DriveLetter, volume.VolumeType, Display(volume.VolumeType), volume.ProtectionStatus, Display(volume.ProtectionStatus),
                volume.ConversionStatus, Display(volume.ConversionStatus), volume.LockStatus, Display(volume.LockStatus))).ToArray(),
            inventory.Warnings.Select(ProjectWarning).ToArray());
    }

    private static ReadinessDiskPresentation Project(ReadinessDisk disk) => new(
        disk.DiskNumber, disk.DiskNumber?.ToString(CultureInfo.InvariantCulture) ?? "Unknown", disk.SizeBytes, FormatBytes(disk.SizeBytes),
        disk.PartitionStyle, Display(disk.PartitionStyle), TriState(disk.IsBoot), TriState(disk.IsSystem), TriState(disk.IsOffline), TriState(disk.IsReadOnly),
        disk.Partitions.Select(partition => new ReadinessPartitionPresentation(
            partition.PartitionNumber, partition.OffsetBytes, FormatBytes(partition.OffsetBytes), partition.SizeBytes, FormatBytes(partition.SizeBytes),
            partition.DriveLetter, TriState(partition.IsBoot), TriState(partition.IsSystem), partition.GptType, partition.MbrType)).ToArray());

    private static ReadinessWarningPresentation ProjectWarning(string code) => code switch
    {
        "firmware.boot_mode_unavailable" => new(code, "Boot mode could not be read."),
        "firmware.secure_boot_unreadable" => new(code, "Secure Boot state could not be read."),
        "storage.layout_unavailable" => new(code, "Storage layout could not be read."),
        "storage.layout_incomplete" => new(code, "Some storage layout observations could not be read."),
        "storage.system_disk_not_identified" => new(code, "A system or boot disk was not identified."),
        "bitlocker.status_unavailable" => new(code, "BitLocker status could not be read."),
        "bitlocker.status_incomplete" => new(code, "Some BitLocker observations could not be read."),
        "bitlocker.no_volumes_reported" => new(code, "No BitLocker volumes were reported."),
        "bitlocker.os_volume_not_identified" => new(code, "An operating-system BitLocker volume was not identified."),
        _ when IsSafeCode(code) => new(code, "Additional readiness warning"),
        _ => new("readiness.warning_unavailable", "Additional readiness warning")
    };

    private static bool IsSafeCode(string value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 100 && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_');
    private static string TriState(bool? value) => value switch { true => "Yes", false => "No", null => "Unknown" };
    private static string Display(string value) => value switch
    {
        "uefi" => "UEFI", "bios" => "Legacy BIOS", "not_applicable" => "Not applicable",
        "operating_system" => "Operating system", "fixed_data" => "Fixed data", "fully_decrypted" => "Fully decrypted",
        "fully_encrypted" => "Fully encrypted", "encryption_in_progress" => "Encryption in progress", "decryption_in_progress" => "Decryption in progress",
        "encryption_paused" => "Encryption paused", "decryption_paused" => "Decryption paused",
        _ => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.Replace('_', ' '))
    };
    private static string FormatBytes(ulong? bytes) => bytes is null ? "Unknown" : FormatBytes(bytes.Value);
    private static string FormatBytes(ulong bytes)
    {
        string[] units = ["bytes", "KiB", "MiB", "GiB", "TiB"];
        decimal value = bytes;
        int unit = 0;
        while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
        return unit == 0 ? $"{bytes} bytes" : $"{value:0.##} {units[unit]} ({bytes} bytes)";
    }
}

public sealed record WindowsReadinessReportSnapshot(FirmwareReadinessPresentation Firmware, IReadOnlyList<ReadinessDiskPresentation> Disks, IReadOnlyList<BitLockerVolumePresentation> BitLockerVolumes, IReadOnlyList<ReadinessWarningPresentation> Warnings);
public sealed record FirmwareReadinessPresentation(string BootMode, string BootModeText, string SecureBoot, string SecureBootText);
public sealed record ReadinessDiskPresentation(uint? DiskNumber, string DiskNumberText, ulong? SizeBytes, string SizeText, string PartitionStyle, string PartitionStyleText, string IsBootText, string IsSystemText, string IsOfflineText, string IsReadOnlyText, IReadOnlyList<ReadinessPartitionPresentation> Partitions);
public sealed record ReadinessPartitionPresentation(uint PartitionNumber, ulong OffsetBytes, string OffsetText, ulong SizeBytes, string SizeText, string? DriveLetter, string IsBootText, string IsSystemText, string? GptType, string? MbrType);
public sealed record BitLockerVolumePresentation(string? DriveLetter, string VolumeType, string VolumeTypeText, string ProtectionStatus, string ProtectionStatusText, string ConversionStatus, string ConversionStatusText, string LockStatus, string LockStatusText);
public sealed record ReadinessWarningPresentation(string Code, string Message);
