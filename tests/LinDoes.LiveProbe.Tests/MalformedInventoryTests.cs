using LinDoes.LiveProbe;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.LiveProbe.Tests;

public sealed class MalformedInventoryTests
{
    [Theory]
    [InlineData("{\"source\":\"windows-pnp\",\"devices\":[null]}")]
    [InlineData("{\"source\":\"windows-pnp\",\"devices\":[{\"instanceId\":\"x\",\"hardwareIds\":[],\"compatibleIds\":[],\"normalizedIds\":[null]}]}")]
    [InlineData("{\"source\":\"windows-pnp\"}")]
    [InlineData("null")]
    public void StructurallyMalformedInventoriesExitThreeWithGuidance(string json)
    {
        StringWriter stdout = new();
        StringWriter stderr = new();

        int exitCode = LiveProbeCli.Run(["--compare", "windows-hardware.json"], stdout, stderr, FakeSysfs.Laptop(), _ => json);

        Assert.Equal(3, exitCode);
        Assert.Equal(string.Empty, stdout.ToString());
        Assert.Equal(LiveProbeCli.UnreadableInventoryMessage + Environment.NewLine, stderr.ToString());
    }

    [Fact]
    public void DevicesWithoutNormalizedIdsAreSkippedNotFatal()
    {
        string json = "{\"source\":\"windows-pnp\",\"devices\":[{\"instanceId\":\"x\",\"description\":\"No ids\",\"hardwareIds\":[],\"compatibleIds\":[]}]}";
        StringWriter stdout = new();

        Assert.Equal(0, LiveProbeCli.Run(["--compare", "windows-hardware.json"], stdout, new StringWriter(), FakeSysfs.Laptop(), _ => json));

        Assert.Contains("The Windows inventory contained no PCI or USB devices to compare.", stdout.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void ComparerIgnoresNullEntriesDefensively()
    {
        HardwareInventory inventory = new("windows-pnp", [null!]);

        LiveComparisonReport report = LiveComparer.Compare(inventory, LinuxProbe.Collect(FakeSysfs.Laptop()));

        Assert.Empty(report.Devices);
    }
}
