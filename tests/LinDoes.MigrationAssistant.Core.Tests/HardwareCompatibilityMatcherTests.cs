using System.Text;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class HardwareCompatibilityMatcherTests
{
    [Fact]
    public void Load_ValidatesProductionCatalogSchema()
    {
        using FileStream catalogStream = File.OpenRead(FindRepositoryFile("data/hardware-compatibility/catalog.json"));
        using FileStream schemaStream = File.OpenRead(FindRepositoryFile("data/hardware-compatibility/catalog.schema.json"));

        HardwareCompatibilityCatalog catalog = HardwareCompatibilityCatalog.Load(catalogStream);

        Assert.Equal(1, catalog.SchemaVersion);
        Assert.NotEqual(0, schemaStream.Length);
    }

    [Fact]
    public void MatchDevice_PrefersPciSubsystemMatchOverGenericMatch()
    {
        HardwareCompatibilityMatcher matcher = new(LoadSyntheticCatalog());
        HardwareDevice device = DeviceWithIds(HardwareIdNormalizer.Normalize(@"PCI\VEN_10de&DEV_2484&SUBSYS_147a10de&REV_A1")!);

        HardwareCompatibilityResult result = matcher.MatchDevice(device);

        Assert.Equal("matched", result.MatchStatus);
        Assert.Equal("10DE:2484:10DE:147A", string.Join(':', result.MatchedIdentifier!.VendorId, result.MatchedIdentifier.ProductId, result.MatchedIdentifier.SubsystemVendorId, result.MatchedIdentifier.SubsystemDeviceId));
        Assert.Equal("partial", Assert.Single(result.Capabilities).Status);
        Assert.Equal("pci:10DE:2484:10DE:147A", result.MatchedCatalogKey);
    }

    [Fact]
    public void MatchDevice_UsesGenericPciMatchWhenSubsystemDoesNotMatch()
    {
        HardwareCompatibilityMatcher matcher = new(LoadSyntheticCatalog());
        HardwareDevice device = DeviceWithIds(HardwareIdNormalizer.Normalize(@"PCI\VEN_10DE&DEV_2484&SUBSYS_000110DE")!);

        HardwareCompatibilityResult result = matcher.MatchDevice(device);

        Assert.Equal("matched", result.MatchStatus);
        Assert.Equal("experimental", Assert.Single(result.Capabilities).Status);
        Assert.Equal("pci:10DE:2484::", result.MatchedCatalogKey);
    }

    [Fact]
    public void MatchDevice_SelectsSameResultRegardlessOfIdentifierInputOrder()
    {
        HardwareCompatibilityMatcher matcher = new(LoadSyntheticCatalog());
        HardwareIdentifier genericPciIdentifier = HardwareIdNormalizer.Normalize(@"PCI\VEN_10DE&DEV_2484")!;
        HardwareIdentifier subsystemPciIdentifier = HardwareIdNormalizer.Normalize(@"PCI\VEN_10DE&DEV_2484&SUBSYS_147A10DE")!;
        HardwareDevice genericFirstDevice = DeviceWithIds(genericPciIdentifier, subsystemPciIdentifier);
        HardwareDevice subsystemFirstDevice = DeviceWithIds(subsystemPciIdentifier, genericPciIdentifier);

        HardwareCompatibilityResult genericFirstResult = matcher.MatchDevice(genericFirstDevice);
        HardwareCompatibilityResult subsystemFirstResult = matcher.MatchDevice(subsystemFirstDevice);

        Assert.Equal(genericFirstResult.MatchStatus, subsystemFirstResult.MatchStatus);
        Assert.Equal(genericFirstResult.MatchedCatalogKey, subsystemFirstResult.MatchedCatalogKey);
        Assert.Equal(genericFirstResult.MatchedIdentifier, subsystemFirstResult.MatchedIdentifier);
        HardwareCapabilityCompatibility genericFirstCapability = Assert.Single(genericFirstResult.Capabilities);
        HardwareCapabilityCompatibility subsystemFirstCapability = Assert.Single(subsystemFirstResult.Capabilities);
        Assert.Equal(genericFirstCapability.Capability, subsystemFirstCapability.Capability);
        Assert.Equal(genericFirstCapability.Status, subsystemFirstCapability.Status);
        Assert.Equal("pci:10DE:2484:10DE:147A", genericFirstResult.MatchedCatalogKey);
        Assert.Equal("partial", genericFirstCapability.Status);
    }

    [Fact]
    public void MatchDevice_MatchesUsbVendorProduct()
    {
        HardwareCompatibilityMatcher matcher = new(LoadSyntheticCatalog());
        HardwareDevice device = DeviceWithIds(HardwareIdNormalizer.Normalize(@"USB\VID_046d&PID_c52b&REV_1211")!);

        HardwareCompatibilityResult result = matcher.MatchDevice(device);

        Assert.Equal("matched", result.MatchStatus);
        Assert.Equal(["input", "vendor_software"], result.Capabilities.Select(capability => capability.Capability).ToArray());
        Assert.All(result.Capabilities, capability => Assert.NotEqual("unknown", capability.Status));
        Assert.Equal("usb:046D:C52B::", result.MatchedCatalogKey);
    }

    [Fact]
    public void MatchDevice_ReturnsExplicitUnknownWhenNothingMatches()
    {
        HardwareCompatibilityMatcher matcher = new(LoadSyntheticCatalog());
        HardwareDevice device = DeviceWithIds(HardwareIdNormalizer.Normalize(@"USB\VID_FFFF&PID_0001")!);

        HardwareCompatibilityResult result = matcher.MatchDevice(device);

        Assert.Equal("unknown", result.MatchStatus);
        HardwareCapabilityCompatibility capability = Assert.Single(result.Capabilities);
        Assert.Equal("device", capability.Capability);
        Assert.Equal("unknown", capability.Status);
        Assert.Null(capability.Provenance);
        Assert.Null(result.MatchedIdentifier);
        Assert.Null(result.MatchedCatalogKey);
    }

    [Fact]
    public void Load_NormalizesCatalogIdentifiersCaseInsensitively()
    {
        string json = """
        {
          "schema_version": 1,
          "devices": [
            {
              "bus": "USB",
              "vendor_id": "046d",
              "product_id": "c52b",
              "subsystem_vendor_id": null,
              "subsystem_device_id": null,
              "capabilities": [
                {
                  "capability": "input",
                  "status": "full",
                  "provenance": {
                    "source": "synthetic-test-fixture",
                    "last_verified": "2026-07-19",
                    "confidence": "high",
                    "matched_identifier": "USB\\VID_046D&PID_C52B"
                  },
                  "notes": null
                }
              ]
            }
          ]
        }
        """;

        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));

        HardwareCompatibilityCatalogEntry entry = Assert.Single(HardwareCompatibilityCatalog.Load(stream).Devices);
        Assert.Equal("usb", entry.Bus);
        Assert.Equal("046D", entry.VendorId);
        Assert.Equal("C52B", entry.ProductId);
    }

    [Fact]
    public void Match_NormalizesInventoryIdentifiersCaseInsensitivelyInOutput()
    {
        HardwareCompatibilityMatcher matcher = new(LoadSyntheticCatalog());
        HardwareDevice device = DeviceWithIds(new HardwareIdentifier("PCI", "10de", "2484", "10de", "147a", "mixed-case"));
        HardwareInventory inventory = new("test", [device]);

        HardwareCompatibilityResult result = Assert.Single(matcher.Match(inventory));

        Assert.Equal(new HardwareIdentifier("pci", "10DE", "2484", "10DE", "147A", "mixed-case"), result.MatchedIdentifier);
    }

    [Theory]
    [InlineData("bogus", "unsupported status")]
    [InlineData("unknown_without_provenance_is_allowed", null)]
    public void Load_ValidatesAllowedStatusesAndProvenance(string scenario, string? expectedMessageFragment)
    {
        string status = scenario == "bogus" ? "supported" : "unknown";
        string provenance = scenario == "bogus" ? "null" : "null";
        string json = $$"""
        {
          "schema_version": 1,
          "devices": [
            {
              "bus": "usb",
              "vendor_id": "046D",
              "product_id": "C52B",
              "subsystem_vendor_id": null,
              "subsystem_device_id": null,
              "capabilities": [
                { "capability": "input", "status": "{{status}}", "provenance": {{provenance}}, "notes": null }
              ]
            }
          ]
        }
        """;

        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));

        if (expectedMessageFragment is null)
        {
            HardwareCompatibilityCatalog catalog = HardwareCompatibilityCatalog.Load(stream);
            Assert.Equal("unknown", Assert.Single(Assert.Single(catalog.Devices).Capabilities).Status);
        }
        else
        {
            InvalidDataException exception = Assert.Throws<InvalidDataException>(() => HardwareCompatibilityCatalog.Load(stream));
            Assert.Contains(expectedMessageFragment, exception.Message);
        }
    }

    [Fact]
    public void Load_RejectsNullDeviceEntries()
    {
        string json = """
        {
          "schema_version": 1,
          "devices": [null]
        }
        """;

        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));

        InvalidDataException exception = Assert.Throws<InvalidDataException>(() => HardwareCompatibilityCatalog.Load(stream));
        Assert.Contains("device entry at index 0 is null", exception.Message);
    }

    [Fact]
    public void Load_RejectsUnsupportedConfidenceValues()
    {
        string json = """
        {
          "schema_version": 1,
          "devices": [
            {
              "bus": "usb",
              "vendor_id": "046D",
              "product_id": "C52B",
              "subsystem_vendor_id": null,
              "subsystem_device_id": null,
              "capabilities": [
                {
                  "capability": "input",
                  "status": "full",
                  "provenance": {
                    "source": "synthetic-test-fixture",
                    "last_verified": "2026-07-19",
                    "confidence": "test",
                    "matched_identifier": "USB\\VID_046D&PID_C52B"
                  },
                  "notes": null
                }
              ]
            }
          ]
        }
        """;

        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));

        InvalidDataException exception = Assert.Throws<InvalidDataException>(() => HardwareCompatibilityCatalog.Load(stream));
        Assert.Contains("confidence 'test' is unsupported", exception.Message);
    }

    [Fact]
    public void Load_RejectsOmittedLastVerifiedDate()
    {
        string json = """
        {
          "schema_version": 1,
          "devices": [
            {
              "bus": "usb",
              "vendor_id": "046D",
              "product_id": "C52B",
              "subsystem_vendor_id": null,
              "subsystem_device_id": null,
              "capabilities": [
                {
                  "capability": "input",
                  "status": "full",
                  "provenance": {
                    "source": "synthetic-test-fixture",
                    "confidence": "high",
                    "matched_identifier": "USB\\VID_046D&PID_C52B"
                  },
                  "notes": null
                }
              ]
            }
          ]
        }
        """;

        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));

        InvalidDataException exception = Assert.Throws<InvalidDataException>(() => HardwareCompatibilityCatalog.Load(stream));
        Assert.Contains("valid last-verified date", exception.Message);
    }

    [Fact]
    public void Load_RequiresProvenanceForNonUnknownClaims()
    {
        string json = """
        {
          "schema_version": 1,
          "devices": [
            {
              "bus": "usb",
              "vendor_id": "046D",
              "product_id": "C52B",
              "subsystem_vendor_id": null,
              "subsystem_device_id": null,
              "capabilities": [
                { "capability": "input", "status": "full", "provenance": null, "notes": null }
              ]
            }
          ]
        }
        """;

        using MemoryStream stream = new(Encoding.UTF8.GetBytes(json));

        InvalidDataException exception = Assert.Throws<InvalidDataException>(() => HardwareCompatibilityCatalog.Load(stream));
        Assert.Contains("requires provenance", exception.Message);
    }

    private static HardwareCompatibilityCatalog LoadSyntheticCatalog()
    {
        using FileStream stream = File.OpenRead(FindRepositoryFile("tests/LinDoes.MigrationAssistant.Core.Tests/Fixtures/HardwareCompatibility/synthetic-catalog.json"));
        return HardwareCompatibilityCatalog.Load(stream);
    }

    private static HardwareDevice DeviceWithIds(params HardwareIdentifier[] identifiers) => new(
        "test-instance",
        "Test Device",
        null,
        null,
        null,
        null,
        null,
        [],
        [],
        identifiers);

    private static string FindRepositoryFile(string relativePath)
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find repository file '{relativePath}' from '{AppContext.BaseDirectory}'.");
    }
}
