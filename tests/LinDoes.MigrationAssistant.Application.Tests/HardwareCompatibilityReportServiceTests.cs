using LinDoes.MigrationAssistant.Application;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Application.Tests;

public sealed class HardwareCompatibilityReportServiceTests
{
    [Fact]
    public void CreateDefault_UsesWindowsProviderBundledCatalogAndCoreMatcher()
    {
        HardwareCompatibilityReportService service = HardwareCompatibilityReportService.CreateDefault();
        System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        IReadOnlyList<IHardwareInventoryProvider> providers = Assert.IsAssignableFrom<IReadOnlyList<IHardwareInventoryProvider>>(typeof(HardwareCompatibilityReportService).GetField("inventoryProviders", flags)!.GetValue(service));
        object matcher = typeof(HardwareCompatibilityReportService).GetField("matcher", flags)!.GetValue(service)!;
        Assert.IsType<WindowsPnpHardwareInventoryProvider>(Assert.Single(providers));
        Assert.IsType<CoreHardwareCompatibilityMatchService>(matcher);
    }

    [Fact]
    public void Scan_InvokesEveryProviderOnce_UsesMatcher_AndOrdersWithoutLeakingRawFields()
    {
        CountingProvider first = new(Device("unsafe-instance-token", "Zulu", "USB", "FFFF", "0002"));
        CountingProvider second = new(Device(@"PCI\VEN_0001 secret", "Alpha", "PCI", "0001", "0001"));
        RecordingMatcher matcher = new(inventory => inventory.Devices.Select(device => Result(device, "matched", Capability("input", "full"))).ToArray());

        HardwareCompatibilityReportSnapshot report = new HardwareCompatibilityReportService([first, second], matcher, "test-v1").Scan();

        Assert.Equal(1, first.Count);
        Assert.Equal(1, second.Count);
        Assert.Equal(1, matcher.Count);
        Assert.Equal(["Alpha", "Zulu"], report.Devices.Select(static device => device.DisplayName));
        Assert.DoesNotContain("secret", report.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("token", report.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("full")]
    [InlineData("partial")]
    [InlineData("alternative_available")]
    [InlineData("experimental")]
    [InlineData("unknown")]
    [InlineData("unsupported")]
    public void Scan_PreservesEveryCanonicalStatusAndNullableProvenance(string status)
    {
        HardwareCapabilityCompatibility capability = status == "unknown"
            ? new("unknown capability", status, null, null)
            : Capability("capability", status);
        HardwareCompatibilityReportSnapshot report = Service(Result(Device("i", "Device", "USB", "1234", "5678"), "matched", capability)).Scan();

        HardwareCapabilityPresentation presented = Assert.Single(Assert.Single(report.Devices).Capabilities);
        Assert.Equal(status, presented.Status);
        Assert.Equal(status == "unknown" ? "No provenance available" : "Provenance available", presented.ProvenanceState);
        Assert.Equal(status == "unknown", presented.Provenance is null);
    }

    [Fact]
    public void Scan_KeepsMatchStateSeparate_RetainsAllCapabilities_AndDoesNotInventUnmatchedCapability()
    {
        HardwareDevice matched = Device("one", "Matched", "PCI", "1111", "2222");
        HardwareDevice unmatched = Device("two", "Unmatched", "USB", "FFFF", "FFFF");
        HardwareCompatibilityReportService service = new([new CountingProvider(matched, unmatched)], new RecordingMatcher(_ =>
        [
            Result(matched, "matched", Capability("graphics", "full"), Capability("compute", "unsupported"), new("mystery", "unknown", null, null)),
            Result(unmatched, "unknown")
        ]));

        HardwareCompatibilityReportSnapshot report = service.Scan();

        HardwareDevicePresentation matchedPresentation = report.Devices.Single(static device => device.DisplayName == "Matched");
        Assert.Equal(3, matchedPresentation.Capabilities.Count);
        Assert.Contains(matchedPresentation.Capabilities, static capability => capability.Status == "unsupported");
        Assert.Contains(matchedPresentation.Capabilities, static capability => capability.Status == "unknown");
        HardwareDevicePresentation unmatchedPresentation = report.Devices.Single(static device => device.DisplayName == "Unmatched");
        Assert.Equal("No matching compatibility record.", unmatchedPresentation.MatchState);
        Assert.Empty(unmatchedPresentation.Capabilities);
    }

    [Fact]
    public void Scan_DisplaysTheSafeIdentifierThatActuallyMatched()
    {
        HardwareIdentifier first = new("pci", "0001", "0001", null, null, "unsafe-first-source");
        HardwareIdentifier matched = new("pci", "9999", "9999", null, null, "unsafe-matched-source");
        HardwareDevice device = new("instance", "Adapter", null, null, null, null, null, [], [], [first, matched]);
        HardwareCompatibilityResult result = new(device, [Capability("graphics", "full")], "matched", matched, "pci:9999:9999::");

        HardwareDevicePresentation presentation = Assert.Single(Service(result).Scan().Devices);

        Assert.Equal("PCI 9999:9999", presentation.SafeIdentifier);
        Assert.Equal("Matched", presentation.MatchState);
        Assert.Equal("pci:9999:9999::", Assert.Single(presentation.Capabilities).Provenance!.MatchedIdentifier);
    }

    [Fact]
    public void Scan_PropagatesProviderAndCatalogFailuresInsteadOfFabricatingCompatibility()
    {
        HardwareCompatibilityReportService providerFailure = new([new ThrowingProvider()], new RecordingMatcher(_ => []));
        HardwareCompatibilityReportService matcherFailure = new([new CountingProvider(Device("i", "D", "USB", "0001", "0002"))], new ThrowingMatcher());
        Assert.Throws<InvalidOperationException>(providerFailure.Scan);
        Assert.Throws<InvalidDataException>(matcherFailure.Scan);
    }

    private static HardwareCompatibilityReportService Service(HardwareCompatibilityResult result) => new([new CountingProvider(result.Device)], new RecordingMatcher(_ => [result]));
    private static HardwareCapabilityCompatibility Capability(string name, string status) => new(name, status, new("safe-source", new DateOnly(2026, 1, 2), "high", "USB 1234:5678"), "safe notes");
    private static HardwareCompatibilityResult Result(HardwareDevice device, string match, params HardwareCapabilityCompatibility[] capabilities) => new(device, capabilities, match, null, match == "matched" ? "usb:1234:5678::" : null);
    private static HardwareDevice Device(string instance, string name, string bus, string vendor, string product) => new(instance, name, null, null, null, null, null, ["unsafe raw"], [], [new(bus.ToLowerInvariant(), vendor, product, null, null, "unsafe source")]);
    private sealed class CountingProvider(params HardwareDevice[] devices) : IHardwareInventoryProvider { public int Count { get; private set; } public HardwareInventory Collect() { Count++; return new("fixture", devices); } }
    private sealed class ThrowingProvider : IHardwareInventoryProvider { public HardwareInventory Collect() => throw new InvalidOperationException("provider unavailable"); }
    private sealed class RecordingMatcher(Func<HardwareInventory, IReadOnlyList<HardwareCompatibilityResult>> action) : IHardwareCompatibilityMatchService { public int Count { get; private set; } public IReadOnlyList<HardwareCompatibilityResult> Match(HardwareInventory inventory) { Count++; return action(inventory); } }
    private sealed class ThrowingMatcher : IHardwareCompatibilityMatchService { public IReadOnlyList<HardwareCompatibilityResult> Match(HardwareInventory inventory) => throw new InvalidDataException("catalog unavailable"); }
}
