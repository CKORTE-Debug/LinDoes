using System.Globalization;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Application;

public interface IWindowsReadinessReportService
{
    WindowsReadinessReportSnapshot Scan();
}

/// <summary>
/// Typed, framework-neutral projection of the Core readiness inventory for the Windows Readiness page.
/// This is an observation report only: it never scores, classifies blockers, or recommends system changes.
/// </summary>
public sealed class WindowsReadinessReportService : IWindowsReadinessReportService
{
    public const string UnrecognizedWarningCode = "readiness.unrecognized_warning";
    public const string GenericWarningMessage = "Additional readiness warning.";
    public const string UnknownText = "Unknown";
    public const string NoDriveLetterText = "None reported";
    public const string NotReportedText = "Not reported";
    public const string UnrecognizedValueText = "Unrecognized value";

    private const int MaximumSafeCodeLength = 100;
    private static readonly string[] BinaryUnits = ["KiB", "MiB", "GiB", "TiB", "PiB", "EiB"];

    private readonly IReadinessInventoryProvider provider;

    public WindowsReadinessReportService(IReadinessInventoryProvider provider)
    {
        this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
    }

    /// <summary>The typed Core provider used by this service. Exposed so composition can be verified in tests.</summary>
    public IReadinessInventoryProvider Provider => provider;

    /// <summary>Default production composition: the existing Core Windows readiness provider, never the CLI.</summary>
    public static WindowsReadinessReportService CreateDefault() => new(new WindowsReadinessInventoryProvider());

    public WindowsReadinessReportSnapshot Scan() => Project(provider.Collect());

    /// <summary>
    /// Projects a Core readiness inventory without reordering, rescoring, or reinterpreting its facts.
    /// Collection order is exactly the order produced by Core.
    /// </summary>
    public static WindowsReadinessReportSnapshot Project(ReadinessInventory inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);

        FirmwareReadinessPresentation firmware = new(
            inventory.Firmware.BootMode,
            BootModeText(inventory.Firmware.BootMode),
            inventory.Firmware.SecureBoot,
            SecureBootText(inventory.Firmware.SecureBoot));

        ReadinessDiskPresentation[] disks = inventory.Disks.Select(ProjectDisk).ToArray();
        BitLockerVolumePresentation[] volumes = inventory.BitLocker.Volumes.Select(ProjectVolume).ToArray();
        ReadinessWarningPresentation[] warnings = inventory.Warnings.Select(ProjectWarning).ToArray();
        HashSet<string> codes = new(inventory.Warnings, StringComparer.Ordinal);

        return new WindowsReadinessReportSnapshot(
            firmware,
            disks,
            volumes,
            warnings,
            StorageNotice(codes, disks.Length),
            BitLockerNotice(codes, volumes.Length));
    }

    /// <summary>Deterministic, culture-invariant binary size formatting that always retains the exact byte count.</summary>
    public static string FormatBytes(ulong bytes)
    {
        if (bytes < 1024)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{bytes} bytes");
        }

        double value = bytes;
        int unit = -1;
        while (value >= 1024 && unit < BinaryUnits.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return string.Create(CultureInfo.InvariantCulture, $"{value:0.##} {BinaryUnits[unit]} ({bytes:N0} bytes)");
    }

    public static string FormatBytes(ulong? bytes) => bytes is null ? UnknownText : FormatBytes(bytes.Value);

    public static string TriStateText(bool? value) => value switch
    {
        true => "Yes",
        false => "No",
        null => UnknownText
    };

    public static ReadinessWarningPresentation ProjectWarning(string code)
    {
        string message = code switch
        {
            "firmware.boot_mode_unavailable" => "Boot mode could not be read.",
            "firmware.secure_boot_unreadable" => "Secure Boot state could not be read.",
            "storage.layout_unavailable" => "Storage layout could not be read.",
            "storage.layout_incomplete" => "Some storage layout observations could not be read.",
            "storage.system_disk_not_identified" => "No disk or partition was reported as the boot or system location.",
            "bitlocker.status_unavailable" => "BitLocker status could not be read.",
            "bitlocker.status_incomplete" => "Some BitLocker observations could not be read.",
            "bitlocker.no_volumes_reported" => "Windows reported no BitLocker volumes.",
            "bitlocker.os_volume_not_identified" => "No BitLocker volume was reported as the operating-system volume.",
            _ => GenericWarningMessage
        };

        string safeCode = IsSafeCode(code) ? code : UnrecognizedWarningCode;
        return new ReadinessWarningPresentation(safeCode, message, WarningSection(safeCode));
    }

    internal static bool IsSafeCode(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && value.Length <= MaximumSafeCodeLength
        && value.All(static c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_');

    private static string WarningSection(string code)
    {
        if (code.StartsWith("firmware.", StringComparison.Ordinal)) return "Firmware";
        if (code.StartsWith("storage.", StringComparison.Ordinal)) return "Storage";
        if (code.StartsWith("bitlocker.", StringComparison.Ordinal)) return "BitLocker";
        return "Other";
    }

    private static string? StorageNotice(HashSet<string> codes, int diskCount)
    {
        if (codes.Contains("storage.layout_unavailable"))
        {
            return diskCount == 0
                ? "Storage layout could not be read, so no disks are listed. This is not evidence that the PC has no disks."
                : "Storage layout could not be read completely. The disks listed are the observations that were collected.";
        }

        if (codes.Contains("storage.layout_incomplete"))
        {
            return "Some storage layout observations could not be read. The disks listed are the observations that were collected.";
        }

        return diskCount == 0 ? "Windows reported no disks." : null;
    }

    private static string? BitLockerNotice(HashSet<string> codes, int volumeCount)
    {
        if (codes.Contains("bitlocker.status_unavailable"))
        {
            return volumeCount == 0
                ? "BitLocker status could not be read, so no volumes are listed. This is not evidence about whether BitLocker is in use."
                : "BitLocker status could not be read completely. The volumes listed are the observations that were collected.";
        }

        if (codes.Contains("bitlocker.status_incomplete"))
        {
            return "Some BitLocker observations could not be read. The volumes listed are the observations that were collected.";
        }

        if (codes.Contains("bitlocker.no_volumes_reported"))
        {
            return "Windows reported no BitLocker volumes.";
        }

        return volumeCount == 0 ? "No BitLocker volumes are listed." : null;
    }

    private static ReadinessDiskPresentation ProjectDisk(ReadinessDisk disk) => new(
        disk.DiskNumber,
        disk.DiskNumber?.ToString(CultureInfo.InvariantCulture) ?? UnknownText,
        disk.SizeBytes,
        FormatBytes(disk.SizeBytes),
        disk.PartitionStyle,
        PartitionStyleText(disk.PartitionStyle),
        TriStateText(disk.IsBoot),
        TriStateText(disk.IsSystem),
        TriStateText(disk.IsOffline),
        TriStateText(disk.IsReadOnly),
        disk.Partitions.Select(ProjectPartition).ToArray());

    private static ReadinessPartitionPresentation ProjectPartition(ReadinessPartition partition) => new(
        partition.PartitionNumber,
        partition.OffsetBytes,
        FormatBytes(partition.OffsetBytes),
        partition.SizeBytes,
        FormatBytes(partition.SizeBytes),
        partition.DriveLetter,
        partition.DriveLetter ?? NoDriveLetterText,
        TriStateText(partition.IsBoot),
        TriStateText(partition.IsSystem),
        partition.GptType,
        partition.GptType ?? NotReportedText,
        partition.MbrType,
        partition.MbrType ?? NotReportedText);

    private static BitLockerVolumePresentation ProjectVolume(BitLockerReadinessVolume volume) => new(
        volume.DriveLetter,
        volume.DriveLetter ?? NoDriveLetterText,
        volume.VolumeType,
        VolumeTypeText(volume.VolumeType),
        volume.ProtectionStatus,
        ProtectionStatusText(volume.ProtectionStatus),
        volume.ConversionStatus,
        ConversionStatusText(volume.ConversionStatus),
        volume.LockStatus,
        LockStatusText(volume.LockStatus));

    private static string BootModeText(string value) => value switch
    {
        "uefi" => "UEFI",
        "bios" => "Legacy BIOS",
        "unknown" => UnknownText,
        _ => Unrecognized(value)
    };

    private static string SecureBootText(string value) => value switch
    {
        "enabled" => "Enabled",
        "disabled" => "Disabled",
        "not_applicable" => "Not applicable",
        "unknown" => UnknownText,
        _ => Unrecognized(value)
    };

    private static string PartitionStyleText(string value) => value switch
    {
        "gpt" => "GPT",
        "mbr" => "MBR",
        "unknown" => UnknownText,
        _ => Unrecognized(value)
    };

    private static string VolumeTypeText(string value) => value switch
    {
        "operating_system" => "Operating system",
        "fixed_data" => "Fixed data",
        "removable" => "Removable",
        "unknown" => UnknownText,
        _ => Unrecognized(value)
    };

    private static string ProtectionStatusText(string value) => value switch
    {
        "on" => "On",
        "off" => "Off",
        "unknown" => UnknownText,
        _ => Unrecognized(value)
    };

    private static string ConversionStatusText(string value) => value switch
    {
        "fully_decrypted" => "Fully decrypted",
        "fully_encrypted" => "Fully encrypted",
        "encryption_in_progress" => "Encryption in progress",
        "decryption_in_progress" => "Decryption in progress",
        "encryption_paused" => "Encryption paused",
        "decryption_paused" => "Decryption paused",
        "unknown" => UnknownText,
        _ => Unrecognized(value)
    };

    private static string LockStatusText(string value) => value switch
    {
        "unlocked" => "Unlocked",
        "locked" => "Locked",
        "unknown" => UnknownText,
        _ => Unrecognized(value)
    };

    private static string Unrecognized(string value) => IsSafeCode(value)
        ? string.Create(CultureInfo.InvariantCulture, $"{UnrecognizedValueText} ({value})")
        : UnrecognizedValueText;
}

public sealed record WindowsReadinessReportSnapshot(
    FirmwareReadinessPresentation Firmware,
    IReadOnlyList<ReadinessDiskPresentation> Disks,
    IReadOnlyList<BitLockerVolumePresentation> BitLockerVolumes,
    IReadOnlyList<ReadinessWarningPresentation> Warnings,
    string? StorageNotice,
    string? BitLockerNotice)
{
    public bool HasWarnings => Warnings.Count > 0;

    public string WarningSummaryText => Warnings.Count switch
    {
        0 => "No readiness warnings were reported.",
        1 => "1 readiness warning was reported. Warnings describe observations that could not be fully read; they are not a migration verdict.",
        _ => string.Create(CultureInfo.InvariantCulture, $"{Warnings.Count} readiness warnings were reported. Warnings describe observations that could not be fully read; they are not a migration verdict.")
    };
}

public sealed record FirmwareReadinessPresentation(string BootMode, string BootModeText, string SecureBoot, string SecureBootText)
{
    public string BootModeAutomationName => $"Boot mode: {BootModeText}";
    public string SecureBootAutomationName => $"Secure Boot: {SecureBootText}";
}

public sealed record ReadinessDiskPresentation(
    uint? DiskNumber,
    string DiskNumberText,
    ulong? SizeBytes,
    string SizeText,
    string PartitionStyle,
    string PartitionStyleText,
    string BootText,
    string SystemText,
    string OfflineText,
    string ReadOnlyText,
    IReadOnlyList<ReadinessPartitionPresentation> Partitions)
{
    public string DiskLabel => DiskNumber is null ? "Unknown disk number" : $"Disk {DiskNumberText}";
    public string SummaryText => $"Size: {SizeText}; Partition style: {PartitionStyleText}";
    public string ObservationText => $"Boot: {BootText}; System: {SystemText}; Offline: {OfflineText}; Read-only: {ReadOnlyText}";
    public string AutomationName => $"{DiskLabel}; {SummaryText}; {ObservationText}";
    public string PartitionDisclosureName => $"Partition details for {DiskLabel}";
    public string PartitionCountText => Partitions.Count switch
    {
        0 => "No partitions were reported for this disk.",
        1 => "1 partition reported.",
        _ => string.Create(CultureInfo.InvariantCulture, $"{Partitions.Count} partitions reported.")
    };
}

public sealed record ReadinessPartitionPresentation(
    uint PartitionNumber,
    ulong OffsetBytes,
    string OffsetText,
    ulong SizeBytes,
    string SizeText,
    string? DriveLetter,
    string DriveLetterText,
    string BootText,
    string SystemText,
    string? GptType,
    string GptTypeText,
    string? MbrType,
    string MbrTypeText)
{
    public string PartitionLabel => string.Create(CultureInfo.InvariantCulture, $"Partition {PartitionNumber}");
    public string AutomationName => $"{PartitionLabel}; Offset: {OffsetText}; Size: {SizeText}; Drive letter: {DriveLetterText}; Boot: {BootText}; System: {SystemText}; GPT type: {GptTypeText}; MBR type: {MbrTypeText}";
}

public sealed record BitLockerVolumePresentation(
    string? DriveLetter,
    string DriveLetterText,
    string VolumeType,
    string VolumeTypeText,
    string ProtectionStatus,
    string ProtectionStatusText,
    string ConversionStatus,
    string ConversionStatusText,
    string LockStatus,
    string LockStatusText)
{
    public string VolumeLabel => $"BitLocker volume, drive letter: {DriveLetterText}";
    public string AutomationName => $"{VolumeLabel}; Volume type: {VolumeTypeText}; Protection status: {ProtectionStatusText}; Conversion status: {ConversionStatusText}; Lock status: {LockStatusText}";
}

public sealed record ReadinessWarningPresentation(string Code, string Message, string Section)
{
    public string AutomationName => $"Readiness warning ({Section}): {Message} Code: {Code}";
}
