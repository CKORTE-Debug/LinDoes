using System.Text.Json;
using LinDoes.LiveProbe;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.LiveProbe.Tests;

public sealed class LinuxProbeTests
{
    [Fact]
    public void PciDevicesAreNormalizedWithBoundDrivers()
    {
        LiveProbeReport report = LinuxProbe.Collect(FakeSysfs.Laptop());

        LiveProbeDevice gpu = Assert.Single(report.Devices, device => device.Bus == "pci" && device.VendorId == "8086");
        Assert.Equal("9A49", gpu.ProductId);
        Assert.Equal("1028", gpu.SubsystemVendorId);
        Assert.Equal("0A1F", gpu.SubsystemDeviceId);
        Assert.Equal("030000", gpu.ClassCode);
        Assert.Equal("i915", gpu.Driver);

        LiveProbeDevice ethernet = Assert.Single(report.Devices, device => device.Bus == "pci" && device.VendorId == "10EC");
        Assert.Null(ethernet.Driver);
    }

    [Fact]
    public void UsbDevicesSkipRootHubsAndAggregateInterfaceDrivers()
    {
        LiveProbeReport report = LinuxProbe.Collect(FakeSysfs.Laptop());

        Assert.DoesNotContain(report.Devices, device => device.VendorId == "1D6B");
        LiveProbeDevice receiver = Assert.Single(report.Devices, device => device.Bus == "usb" && device.VendorId == "046D");
        Assert.Equal("C52B", receiver.ProductId);
        Assert.Equal("usbhid", receiver.Driver);
        LiveProbeDevice adapter = Assert.Single(report.Devices, device => device.Bus == "usb" && device.VendorId == "0BDA");
        Assert.Null(adapter.Driver);
        Assert.Equal(2, report.Devices.Count(device => device.Bus == "usb"));
    }

    [Fact]
    public void SystemFactsAndSubsystemsAreRead()
    {
        LiveProbeReport report = LinuxProbe.Collect(FakeSysfs.Laptop());

        Assert.Equal(1, report.SchemaVersion);
        Assert.Equal("linux-live-probe", report.Source);
        Assert.Equal("6.11.4-301.fc41.x86_64", report.KernelRelease);
        Assert.Equal("Fedora Linux", report.DistributionName);
        Assert.Equal("41", report.DistributionVersion);
        Assert.Equal("uefi", report.BootMode);
        Assert.Equal(2, report.Subsystems.NetworkInterfaces);
        Assert.Equal(1, report.Subsystems.NetworkInterfacesWithLink);
        Assert.Equal(1, report.Subsystems.SoundCards);
        Assert.Equal(1, report.Subsystems.GraphicsDevices);
        Assert.Equal("i915", Assert.Single(report.Subsystems.GraphicsDrivers));
        Assert.Empty(report.Warnings);
    }

    [Fact]
    public void MissingSourcesProduceWarningsAndUnknownBootModeWithoutThrowing()
    {
        LiveProbeReport report = LinuxProbe.Collect(new FakeSysfs());

        Assert.Empty(report.Devices);
        Assert.Equal("unknown", report.BootMode);
        Assert.Null(report.KernelRelease);
        Assert.Equal(
            new[] { "kernel.release_unavailable", "os_release.unavailable", "pci.unavailable", "usb.unavailable" },
            report.Warnings.ToArray());
    }

    [Fact]
    public void LegacyBootIsReportedWhenFirmwareExistsWithoutEfi()
    {
        FakeSysfs fs = new();
        fs.Dir("sys/firmware/acpi");

        Assert.Equal("bios", LinuxProbe.Collect(fs).BootMode);
    }

    [Fact]
    public void UnreadablePciDeviceIsSkippedWithWarning()
    {
        FakeSysfs fs = new();
        fs.File("sys/bus/pci/devices/0000:00:00.0/vendor", "garbage");
        fs.Dir("sys/bus/usb/devices");

        LiveProbeReport report = LinuxProbe.Collect(fs);

        Assert.Empty(report.Devices);
        Assert.Contains("pci.device_unreadable", report.Warnings);
    }

    [Theory]
    [InlineData("0x8086", 4, "8086")]
    [InlineData("8086\n", 4, "8086")]
    [InlineData("0xabc", 4, "0ABC")]
    [InlineData("0x030000", 6, "030000")]
    [InlineData("0x123456", 4, null)]
    [InlineData("zz", 4, null)]
    [InlineData("", 4, null)]
    public void HexValuesAreValidatedAndNormalized(string raw, int length, string? expected)
    {
        Assert.Equal(expected, LinuxProbe.Hex(raw, length));
    }

    [Fact]
    public void ProbeOutputContainsNoSerialsMacsOrHostNames()
    {
        string json = JsonSerializer.Serialize(LinuxProbe.Collect(FakeSysfs.Laptop()), LiveProbeCli.JsonOptions);

        Assert.DoesNotContain("SECRET123", json, StringComparison.Ordinal);
        Assert.DoesNotContain("aa:bb:cc", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("alice-laptop", json, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class LiveComparisonTests
{
    [Fact]
    public void ComparisonClassifiesDeduplicatesAndSkipsUnidentifiedDevices()
    {
        LiveComparisonReport comparison = LiveComparer.Compare(WindowsInventory(), LinuxProbe.Collect(FakeSysfs.Laptop()));

        Assert.Equal(4, comparison.Devices.Count);
        Assert.Equal(2, comparison.DriverBound);
        Assert.Equal(1, comparison.PresentNoDriver);
        Assert.Equal(1, comparison.NotDetected);
        Assert.Equal(LiveComparisonStatus.NotDetected, comparison.Devices[0].Status);
        Assert.Equal("PCI 10DE:1F95", comparison.Devices[0].Identifier);
        LiveComparisonEntry gpu = Assert.Single(comparison.Devices, entry => entry.Identifier == "PCI 8086:9A49");
        Assert.Equal(LiveComparisonStatus.DriverBound, gpu.Status);
        Assert.Equal("i915", gpu.LinuxDriver);
        Assert.Equal("Intel Iris Xe Graphics", gpu.WindowsName);
        LiveComparisonEntry nic = Assert.Single(comparison.Devices, entry => entry.Identifier == "PCI 10EC:8168");
        Assert.Equal(LiveComparisonStatus.PresentNoDriver, nic.Status);
        Assert.Equal("usbhid", Assert.Single(comparison.Devices, entry => entry.Identifier == "USB 046D:C52B").LinuxDriver);
    }

    [Fact]
    public void MarkdownStatesLimitsAndEscapesWindowsNames()
    {
        LiveProbeReport probe = LinuxProbe.Collect(FakeSysfs.Laptop());
        string md = LiveComparisonMarkdown.Compose(probe, LiveComparer.Compare(WindowsInventory(), probe));

        Assert.StartsWith("# LinDoes live USB comparison\n", md, StringComparison.Ordinal);
        Assert.Contains("does not prove every feature works", md, StringComparison.Ordinal);
        Assert.Contains("Summary: kernel driver bound: 2; present, no driver bound: 1; not detected: 1.", md, StringComparison.Ordinal);
        Assert.Contains("| Intel Iris Xe Graphics | PCI 8086:9A49 | Kernel driver bound | i915 |", md, StringComparison.Ordinal);
        Assert.Contains(@"Logi \*Unifying\* \| receiver", md, StringComparison.Ordinal);
        Assert.Contains("- Network interfaces: 2 (with link: 1)", md, StringComparison.Ordinal);
        Assert.DoesNotContain("%", md, StringComparison.Ordinal);
    }

    internal static HardwareInventory WindowsInventory() => new("windows-pnp",
    [
        Device("Intel Iris Xe Graphics", @"PCI\VEN_8086&DEV_9A49&SUBSYS_0A1F1028&REV_01"),
        Device("Intel Iris Xe Graphics (duplicate)", @"PCI\VEN_8086&DEV_9A49"),
        Device("Realtek PCIe GbE", @"PCI\VEN_10EC&DEV_8168&SUBSYS_0A1F1028"),
        Device("NVIDIA GeForce GTX 1650", @"PCI\VEN_10DE&DEV_1F95"),
        Device("Logi *Unifying* | receiver", @"USB\VID_046D&PID_C52B&REV_1211"),
        Device("ACPI thermal zone", @"ACPI\ThermalZone")
    ]);

    private static HardwareDevice Device(string description, string hardwareId)
    {
        HardwareIdentifier? id = HardwareIdNormalizer.Normalize(hardwareId);
        return new HardwareDevice(
            "instance", description, null, null, null, null, null,
            [hardwareId], [], id is null ? [] : [id]);
    }
}

public sealed class LiveProbeCliTests
{
    [Fact]
    public void NoArgumentsWritesProbeJson()
    {
        StringWriter stdout = new();
        StringWriter stderr = new();

        Assert.Equal(0, LiveProbeCli.Run([], stdout, stderr, FakeSysfs.Laptop()));

        using JsonDocument document = JsonDocument.Parse(stdout.ToString());
        Assert.Equal("linux-live-probe", document.RootElement.GetProperty("source").GetString());
        Assert.Equal(1, document.RootElement.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(string.Empty, stderr.ToString());
    }

    [Fact]
    public void CompareReadsWindowsInventoryJsonAndWritesMarkdown()
    {
        string windowsJson = JsonSerializer.Serialize(LiveComparisonTests.WindowsInventory(), LiveProbeCli.JsonOptions);
        StringWriter stdout = new();
        StringWriter stderr = new();

        int exitCode = LiveProbeCli.Run(["--compare", "windows-hardware.json"], stdout, stderr, FakeSysfs.Laptop(), _ => windowsJson);

        Assert.Equal(0, exitCode);
        Assert.Contains("| Intel Iris Xe Graphics | PCI 8086:9A49 | Kernel driver bound | i915 |", stdout.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void UnreadableOrInvalidInventoryExitsThreeWithGuidance()
    {
        StringWriter stderr = new();
        Assert.Equal(3, LiveProbeCli.Run(["--compare", "missing.json"], new StringWriter(), stderr, FakeSysfs.Laptop(), _ => throw new FileNotFoundException()));
        Assert.Equal(LiveProbeCli.UnreadableInventoryMessage + Environment.NewLine, stderr.ToString());

        Assert.Equal(3, LiveProbeCli.Run(["--compare", "bad.json"], new StringWriter(), new StringWriter(), FakeSysfs.Laptop(), _ => "not json"));
    }

    [Fact]
    public void UnknownArgumentsPrintUsageAndExitTwo()
    {
        StringWriter stdout = new();
        StringWriter stderr = new();

        Assert.Equal(2, LiveProbeCli.Run(["--install"], stdout, stderr, FakeSysfs.Laptop()));

        Assert.Equal(string.Empty, stdout.ToString());
        Assert.StartsWith("Usage:", stderr.ToString(), StringComparison.Ordinal);
    }
}

internal sealed class FakeSysfs : ISysfs
{
    private readonly Dictionary<string, string> files = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> links = new(StringComparer.Ordinal);
    private readonly HashSet<string> directories = new(StringComparer.Ordinal);

    public static FakeSysfs Laptop()
    {
        FakeSysfs fs = new();
        fs.File("proc/sys/kernel/osrelease", "6.11.4-301.fc41.x86_64\n");
        fs.File("proc/sys/kernel/hostname", "alice-laptop");
        fs.File("etc/os-release", "NAME=\"Fedora Linux\"\nVERSION_ID=41\nPRETTY_NAME=\"Fedora Linux 41 (Workstation Edition)\"\n");
        fs.Dir("sys/firmware/efi");

        const string gpu = "sys/bus/pci/devices/0000:00:02.0";
        fs.File($"{gpu}/vendor", "0x8086\n");
        fs.File($"{gpu}/device", "0x9a49\n");
        fs.File($"{gpu}/subsystem_vendor", "0x1028\n");
        fs.File($"{gpu}/subsystem_device", "0x0a1f\n");
        fs.File($"{gpu}/class", "0x030000\n");
        fs.Link($"{gpu}/driver", "../../../bus/pci/drivers/i915");

        const string nic = "sys/bus/pci/devices/0000:01:00.0";
        fs.File($"{nic}/vendor", "0x10ec");
        fs.File($"{nic}/device", "0x8168");
        fs.File($"{nic}/class", "0x020000");

        fs.File("sys/bus/usb/devices/usb1/idVendor", "1d6b");
        fs.File("sys/bus/usb/devices/usb1/idProduct", "0002");
        fs.File("sys/bus/usb/devices/1-2/idVendor", "046d");
        fs.File("sys/bus/usb/devices/1-2/idProduct", "c52b");
        fs.File("sys/bus/usb/devices/1-2/serial", "SECRET123");
        fs.Link("sys/bus/usb/devices/1-2:1.0/driver", "../../../../bus/usb/drivers/usbhid");
        fs.Link("sys/bus/usb/devices/1-2:1.1/driver", "../../../../bus/usb/drivers/usbhid");
        fs.File("sys/bus/usb/devices/1-3/idVendor", "0bda");
        fs.File("sys/bus/usb/devices/1-3/idProduct", "8153");
        fs.Dir("sys/bus/usb/devices/1-3:1.0");

        fs.File("sys/class/net/lo/operstate", "unknown");
        fs.Dir("sys/class/net/enp1s0/device");
        fs.File("sys/class/net/enp1s0/operstate", "up");
        fs.File("sys/class/net/enp1s0/address", "aa:bb:cc:dd:ee:ff");
        fs.Dir("sys/class/net/wlp2s0/device");
        fs.File("sys/class/net/wlp2s0/operstate", "down");

        fs.Dir("sys/class/sound/card0");
        fs.Dir("sys/class/sound/controlC0");
        fs.Dir("sys/class/sound/timer");

        fs.Link("sys/class/drm/card0/device/driver", "../../../bus/pci/drivers/i915");
        fs.Dir("sys/class/drm/card0-eDP-1");
        fs.Dir("sys/class/drm/renderD128");
        return fs;
    }

    public void File(string path, string content)
    {
        files[path] = content;
        AddParents(path);
    }

    public void Link(string path, string target)
    {
        links[path] = target;
        AddParents(path);
    }

    public void Dir(string path)
    {
        directories.Add(path);
        AddParents(path);
    }

    public bool DirectoryExists(string relativePath) => directories.Contains(relativePath);

    public IReadOnlyList<string> ListDirectory(string relativePath)
    {
        string prefix = relativePath + "/";
        return files.Keys.Concat(links.Keys).Concat(directories)
            .Where(path => path.StartsWith(prefix, StringComparison.Ordinal))
            .Select(path => path[prefix.Length..].Split('/')[0])
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    public string? ReadText(string relativePath) => files.TryGetValue(relativePath, out string? value) ? value.Trim() : null;

    public string? ReadLinkName(string relativePath) =>
        links.TryGetValue(relativePath, out string? target) ? Path.GetFileName(target.TrimEnd('/')) : null;

    private void AddParents(string path)
    {
        int index = path.LastIndexOf('/');
        while (index > 0)
        {
            directories.Add(path[..index]);
            index = path.LastIndexOf('/', index - 1);
        }
    }
}
