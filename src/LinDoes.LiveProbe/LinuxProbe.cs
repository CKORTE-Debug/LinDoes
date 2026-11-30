using System.Text.RegularExpressions;

namespace LinDoes.LiveProbe;

public sealed record LiveProbeDevice(
    string Bus,
    string VendorId,
    string ProductId,
    string? SubsystemVendorId,
    string? SubsystemDeviceId,
    string? ClassCode,
    string? Driver);

public sealed record LiveProbeSubsystems(
    int NetworkInterfaces,
    int NetworkInterfacesWithLink,
    int SoundCards,
    int GraphicsDevices,
    IReadOnlyList<string> GraphicsDrivers);

public sealed record LiveProbeReport(
    int SchemaVersion,
    string Source,
    string? KernelRelease,
    string? DistributionName,
    string? DistributionVersion,
    string BootMode,
    IReadOnlyList<LiveProbeDevice> Devices,
    LiveProbeSubsystems Subsystems,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Read-only Linux live-session probe. Reads only sysfs, procfs, and os-release. Never reads serial
/// numbers, MAC addresses, host names, or user data.
/// </summary>
public static partial class LinuxProbe
{
    public const string StableSource = "linux-live-probe";
    private const string PciRoot = "sys/bus/pci/devices";
    private const string UsbRoot = "sys/bus/usb/devices";
    private const string LinuxFoundationVendor = "1D6B";

    public static LiveProbeReport Collect(ISysfs fs)
    {
        ArgumentNullException.ThrowIfNull(fs);
        SortedSet<string> warnings = new(StringComparer.Ordinal);
        List<LiveProbeDevice> devices = [];
        devices.AddRange(CollectPci(fs, warnings));
        devices.AddRange(CollectUsb(fs, warnings));

        (string? distributionName, string? distributionVersion) = ReadOsRelease(fs, warnings);
        string? kernel = Limit(fs.ReadText("proc/sys/kernel/osrelease"));
        if (kernel is null) warnings.Add("kernel.release_unavailable");

        return new LiveProbeReport(
            1,
            StableSource,
            kernel,
            distributionName,
            distributionVersion,
            BootMode(fs),
            devices
                .OrderBy(static device => device.Bus, StringComparer.Ordinal)
                .ThenBy(static device => device.VendorId, StringComparer.Ordinal)
                .ThenBy(static device => device.ProductId, StringComparer.Ordinal)
                .ThenBy(static device => device.SubsystemVendorId, StringComparer.Ordinal)
                .ThenBy(static device => device.SubsystemDeviceId, StringComparer.Ordinal)
                .ThenBy(static device => device.Driver, StringComparer.Ordinal)
                .ToArray(),
            CollectSubsystems(fs),
            warnings.ToArray());
    }

    /// <summary>Normalizes a sysfs hexadecimal value (with or without 0x) to fixed-width upper case, or null when invalid.</summary>
    public static string? Hex(string? raw, int length)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        string value = raw.Trim();
        if (value.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) value = value[2..];
        if (value.Length == 0 || value.Length > length || !value.All(Uri.IsHexDigit)) return null;
        return value.PadLeft(length, '0').ToUpperInvariant();
    }

    private static IEnumerable<LiveProbeDevice> CollectPci(ISysfs fs, SortedSet<string> warnings)
    {
        if (!fs.DirectoryExists(PciRoot))
        {
            warnings.Add("pci.unavailable");
            yield break;
        }

        foreach (string address in fs.ListDirectory(PciRoot))
        {
            string path = $"{PciRoot}/{address}";
            string? vendor = Hex(fs.ReadText($"{path}/vendor"), 4);
            string? device = Hex(fs.ReadText($"{path}/device"), 4);
            if (vendor is null || device is null)
            {
                warnings.Add("pci.device_unreadable");
                continue;
            }

            yield return new LiveProbeDevice(
                "pci",
                vendor,
                device,
                Hex(fs.ReadText($"{path}/subsystem_vendor"), 4),
                Hex(fs.ReadText($"{path}/subsystem_device"), 4),
                Hex(fs.ReadText($"{path}/class"), 6),
                SafeName(fs.ReadLinkName($"{path}/driver")));
        }
    }

    private static IEnumerable<LiveProbeDevice> CollectUsb(ISysfs fs, SortedSet<string> warnings)
    {
        if (!fs.DirectoryExists(UsbRoot))
        {
            warnings.Add("usb.unavailable");
            yield break;
        }

        IReadOnlyList<string> entries = fs.ListDirectory(UsbRoot);
        foreach (string name in entries.Where(static entry => !entry.Contains(':', StringComparison.Ordinal)))
        {
            string path = $"{UsbRoot}/{name}";
            string? vendor = Hex(fs.ReadText($"{path}/idVendor"), 4);
            string? product = Hex(fs.ReadText($"{path}/idProduct"), 4);
            if (vendor is null || product is null || vendor == LinuxFoundationVendor)
            {
                continue;
            }

            string[] interfaceDrivers = entries
                .Where(entry => entry.StartsWith(name + ":", StringComparison.Ordinal))
                .Select(entry => SafeName(fs.ReadLinkName($"{UsbRoot}/{entry}/driver")))
                .Where(static driver => driver is not null)
                .Select(static driver => driver!)
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToArray();

            yield return new LiveProbeDevice(
                "usb",
                vendor,
                product,
                null,
                null,
                null,
                interfaceDrivers.Length == 0 ? null : string.Join(",", interfaceDrivers));
        }
    }

    private static LiveProbeSubsystems CollectSubsystems(ISysfs fs)
    {
        string[] physicalInterfaces = fs.ListDirectory("sys/class/net")
            .Where(name => name != "lo" && fs.DirectoryExists($"sys/class/net/{name}/device"))
            .ToArray();
        int withLink = physicalInterfaces.Count(name => string.Equals(fs.ReadText($"sys/class/net/{name}/operstate"), "up", StringComparison.Ordinal));
        int soundCards = fs.ListDirectory("sys/class/sound").Count(static name => CardRegex().IsMatch(name));
        string[] graphicsCards = fs.ListDirectory("sys/class/drm").Where(static name => CardRegex().IsMatch(name)).ToArray();
        string[] graphicsDrivers = graphicsCards
            .Select(card => SafeName(fs.ReadLinkName($"sys/class/drm/{card}/device/driver")))
            .Where(static driver => driver is not null)
            .Select(static driver => driver!)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        return new LiveProbeSubsystems(physicalInterfaces.Length, withLink, soundCards, graphicsCards.Length, graphicsDrivers);
    }

    private static (string? Name, string? Version) ReadOsRelease(ISysfs fs, SortedSet<string> warnings)
    {
        string? text = fs.ReadText("etc/os-release") ?? fs.ReadText("usr/lib/os-release");
        if (text is null)
        {
            warnings.Add("os_release.unavailable");
            return (null, null);
        }

        string? name = null;
        string? version = null;
        foreach (string line in text.Split('\n'))
        {
            int separator = line.IndexOf('=', StringComparison.Ordinal);
            if (separator <= 0) continue;
            string key = line[..separator].Trim();
            string value = line[(separator + 1)..].Trim().Trim('"', '\'');
            if (key == "NAME") name = Limit(value);
            else if (key == "VERSION_ID") version = Limit(value);
        }

        return (name, version);
    }

    private static string BootMode(ISysfs fs)
    {
        if (!fs.DirectoryExists("sys/firmware")) return "unknown";
        return fs.DirectoryExists("sys/firmware/efi") ? "uefi" : "bios";
    }

    private static string? SafeName(string? value) =>
        value is not null && value.Length is > 0 and <= 64 && value.All(static c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.')
            ? value
            : null;

    private static string? Limit(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Length > 100 ? value[..100] : value;

    [GeneratedRegex(@"^card\d+$", RegexOptions.CultureInvariant)]
    private static partial Regex CardRegex();
}
