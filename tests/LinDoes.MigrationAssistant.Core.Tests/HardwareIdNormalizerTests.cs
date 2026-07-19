using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class HardwareIdNormalizerTests
{
    [Fact]
    public void Normalize_ReturnsPciIdentifier()
    {
        HardwareIdentifier? identifier = HardwareIdNormalizer.Normalize(@"PCI\VEN_10DE&DEV_2484&SUBSYS_147A10DE&REV_A1");

        Assert.Equal(new HardwareIdentifier("pci", "10DE", "2484", "10DE", "147A", @"PCI\VEN_10DE&DEV_2484&SUBSYS_147A10DE&REV_A1"), identifier);
    }

    [Fact]
    public void Normalize_ReturnsNullSubsystemFieldsWhenPciSubsystemIsAbsent()
    {
        HardwareIdentifier? identifier = HardwareIdNormalizer.Normalize(@"PCI\VEN_8086&DEV_9A49&REV_01");

        Assert.Equal(new HardwareIdentifier("pci", "8086", "9A49", null, null, @"PCI\VEN_8086&DEV_9A49&REV_01"), identifier);
    }

    [Fact]
    public void Normalize_ReturnsUsbIdentifier()
    {
        HardwareIdentifier? identifier = HardwareIdNormalizer.Normalize(@"USB\VID_046D&PID_C52B&REV_1211");

        Assert.Equal(new HardwareIdentifier("usb", "046D", "C52B", null, null, @"USB\VID_046D&PID_C52B&REV_1211"), identifier);
    }

    [Fact]
    public void Normalize_ReturnsNullForUnknownBus()
    {
        Assert.Null(HardwareIdNormalizer.Normalize(@"HID\VID_046D&PID_C52B"));
    }

    [Fact]
    public void Normalize_ReturnsNullForMissingInput()
    {
        Assert.Null(HardwareIdNormalizer.Normalize(""));
        Assert.Null(HardwareIdNormalizer.Normalize(null));
    }
}
