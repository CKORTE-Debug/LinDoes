using System.Text.Json;
using System.Text.Json.Serialization;

namespace LinDoes.MigrationAssistant.Core;

public static class HardwareCompatibilityStatuses
{
    public static readonly IReadOnlySet<string> Allowed = new HashSet<string>(StringComparer.Ordinal)
    {
        "full",
        "partial",
        "alternative_available",
        "experimental",
        "unknown",
        "unsupported",
    };
}

public static class HardwareCompatibilityConfidenceLevels
{
    public static readonly IReadOnlySet<string> Allowed = new HashSet<string>(StringComparer.Ordinal)
    {
        "low",
        "medium",
        "high",
    };
}

public sealed record HardwareCompatibilityCatalog(
    int SchemaVersion,
    IReadOnlyList<HardwareCompatibilityCatalogEntry> Devices)
{
    public static HardwareCompatibilityCatalog Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        HardwareCompatibilityCatalog? catalog = JsonSerializer.Deserialize(stream, HardwareCompatibilityJsonContext.Default.HardwareCompatibilityCatalog);
        if (catalog is null)
        {
            throw new InvalidDataException("Hardware compatibility catalog is empty or invalid JSON.");
        }

        HardwareCompatibilityCatalog normalizedCatalog = catalog.Normalize();
        normalizedCatalog.Validate();
        return normalizedCatalog;
    }

    private HardwareCompatibilityCatalog Normalize() => this with
    {
        Devices = (Devices ?? throw new InvalidDataException("Hardware compatibility catalog must define a devices array."))
            .Select((entry, index) => entry is null
                ? throw new InvalidDataException($"Hardware compatibility catalog device entry at index {index} is null.")
                : entry.Normalize())
            .ToArray(),
    };

    public void Validate()
    {
        if (SchemaVersion != 1)
        {
            throw new InvalidDataException($"Unsupported hardware compatibility catalog schema version {SchemaVersion}; expected 1.");
        }

        HashSet<string> matchKeys = new(StringComparer.Ordinal);
        foreach (HardwareCompatibilityCatalogEntry entry in Devices)
        {
            entry.Validate();
            string key = entry.MatchKey;
            if (!matchKeys.Add(key))
            {
                throw new InvalidDataException($"Duplicate hardware compatibility catalog match entry '{key}'.");
            }
        }
    }
}

public sealed record HardwareCompatibilityCatalogEntry(
    string Bus,
    string VendorId,
    string ProductId,
    string? SubsystemVendorId,
    string? SubsystemDeviceId,
    IReadOnlyList<HardwareCapabilityCompatibility> Capabilities)
{
    [JsonIgnore]
    public string MatchKey => string.Join(':', Bus, VendorId, ProductId, SubsystemVendorId ?? string.Empty, SubsystemDeviceId ?? string.Empty);

    public HardwareCompatibilityCatalogEntry Normalize() => this with
    {
        Bus = (Bus ?? throw new InvalidDataException("Catalog entry bus is required.")).ToLowerInvariant(),
        VendorId = (VendorId ?? throw new InvalidDataException("Catalog entry vendor_id is required.")).ToUpperInvariant(),
        ProductId = (ProductId ?? throw new InvalidDataException("Catalog entry product_id is required.")).ToUpperInvariant(),
        SubsystemVendorId = SubsystemVendorId?.ToUpperInvariant(),
        SubsystemDeviceId = SubsystemDeviceId?.ToUpperInvariant(),
    };

    public void Validate()
    {
        if (!string.Equals(Bus, "pci", StringComparison.Ordinal) && !string.Equals(Bus, "usb", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Catalog entry bus '{Bus}' is unsupported; expected 'pci' or 'usb'.");
        }

        RequireNormalizedHex(VendorId, nameof(VendorId), MatchKey);
        RequireNormalizedHex(ProductId, nameof(ProductId), MatchKey);

        if (string.Equals(Bus, "usb", StringComparison.Ordinal) && (SubsystemVendorId is not null || SubsystemDeviceId is not null))
        {
            throw new InvalidDataException($"USB catalog entry '{MatchKey}' must not define PCI subsystem IDs.");
        }

        if ((SubsystemVendorId is null) != (SubsystemDeviceId is null))
        {
            throw new InvalidDataException($"Catalog entry '{MatchKey}' must define both subsystem vendor and subsystem device IDs or neither.");
        }

        if (SubsystemVendorId is not null)
        {
            RequireNormalizedHex(SubsystemVendorId, nameof(SubsystemVendorId), MatchKey);
            RequireNormalizedHex(SubsystemDeviceId!, nameof(SubsystemDeviceId), MatchKey);
        }

        if (Capabilities is null)
        {
            throw new InvalidDataException($"Catalog entry '{MatchKey}' must define a capabilities array.");
        }

        if (Capabilities.Count == 0)
        {
            throw new InvalidDataException($"Catalog entry '{MatchKey}' must define at least one capability.");
        }

        HashSet<string> capabilityNames = new(StringComparer.Ordinal);
        foreach ((HardwareCapabilityCompatibility? capability, int index) in Capabilities.Select((capability, index) => (capability, index)))
        {
            if (capability is null)
            {
                throw new InvalidDataException($"Catalog entry '{MatchKey}' capability at index {index} is null.");
            }

            capability.Validate(MatchKey);
            if (!capabilityNames.Add(capability.Capability))
            {
                throw new InvalidDataException($"Catalog entry '{MatchKey}' defines duplicate capability '{capability.Capability}'.");
            }
        }
    }

    private static void RequireNormalizedHex(string value, string fieldName, string matchKey)
    {
        if (value.Length != 4 || value.Any(c => !Uri.IsHexDigit(c) || char.IsLower(c)))
        {
            throw new InvalidDataException($"Catalog entry '{matchKey}' field '{fieldName}' must be four uppercase hexadecimal characters.");
        }
    }
}

public sealed record HardwareCapabilityCompatibility(
    string Capability,
    string Status,
    HardwareCompatibilityProvenance? Provenance,
    string? Notes)
{
    public void Validate(string matchKey)
    {
        if (string.IsNullOrWhiteSpace(Capability))
        {
            throw new InvalidDataException($"Catalog entry '{matchKey}' contains a capability with no name.");
        }

        if (string.IsNullOrWhiteSpace(Status))
        {
            throw new InvalidDataException($"Catalog entry '{matchKey}' capability '{Capability}' has no status.");
        }

        if (!HardwareCompatibilityStatuses.Allowed.Contains(Status))
        {
            throw new InvalidDataException($"Catalog entry '{matchKey}' capability '{Capability}' has unsupported status '{Status}'.");
        }

        if (!string.Equals(Status, "unknown", StringComparison.Ordinal) && Provenance is null)
        {
            throw new InvalidDataException($"Catalog entry '{matchKey}' capability '{Capability}' status '{Status}' requires provenance.");
        }

        Provenance?.Validate(matchKey, Capability);
    }
}

public sealed record HardwareCompatibilityProvenance(
    string Source,
    DateOnly LastVerified,
    string Confidence,
    string MatchedIdentifier)
{
    public void Validate(string matchKey, string capability)
    {
        if (string.IsNullOrWhiteSpace(Source) || string.IsNullOrWhiteSpace(Confidence) || string.IsNullOrWhiteSpace(MatchedIdentifier))
        {
            throw new InvalidDataException($"Catalog entry '{matchKey}' capability '{capability}' provenance must include source, confidence, and matched identifier.");
        }

        if (!HardwareCompatibilityConfidenceLevels.Allowed.Contains(Confidence))
        {
            throw new InvalidDataException($"Catalog entry '{matchKey}' capability '{capability}' provenance confidence '{Confidence}' is unsupported; expected low, medium, or high.");
        }

        if (LastVerified == default)
        {
            throw new InvalidDataException($"Catalog entry '{matchKey}' capability '{capability}' provenance must include a valid last-verified date.");
        }
    }
}

public sealed record HardwareCompatibilityResult(
    HardwareDevice Device,
    IReadOnlyList<HardwareCapabilityCompatibility> Capabilities,
    string MatchStatus,
    HardwareIdentifier? MatchedIdentifier,
    string? MatchedCatalogKey);

public sealed class HardwareCompatibilityMatcher(HardwareCompatibilityCatalog catalog)
{
    public IReadOnlyList<HardwareCompatibilityResult> Match(HardwareInventory inventory)
    {
        ArgumentNullException.ThrowIfNull(inventory);

        return inventory.Devices.Select(MatchDevice).ToArray();
    }

    public HardwareCompatibilityResult MatchDevice(HardwareDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);

        foreach (HardwareIdentifier identifier in device.NormalizedIds.Select(NormalizeIdentifier).OrderByDescending(MatchSpecificity).ThenBy(MatchKey, StringComparer.Ordinal))
        {
            HardwareCompatibilityCatalogEntry? entry = FindEntry(identifier);
            if (entry is not null)
            {
                return new HardwareCompatibilityResult(device, entry.Capabilities, "matched", identifier, entry.MatchKey);
            }
        }

        return new HardwareCompatibilityResult(
            device,
            [new HardwareCapabilityCompatibility("device", "unknown", null, "No local compatibility catalog match was found.")],
            "unknown",
            null,
            null);
    }

    private HardwareCompatibilityCatalogEntry? FindEntry(HardwareIdentifier identifier)
    {
        HardwareCompatibilityCatalogEntry? exact = catalog.Devices.FirstOrDefault(entry => Matches(entry, identifier, requireSubsystem: true));
        if (exact is not null)
        {
            return exact;
        }

        return catalog.Devices.FirstOrDefault(entry => Matches(entry, identifier, requireSubsystem: false));
    }

    private static bool Matches(HardwareCompatibilityCatalogEntry entry, HardwareIdentifier identifier, bool requireSubsystem)
    {
        if (!string.Equals(entry.Bus, identifier.Bus, StringComparison.Ordinal)
            || !string.Equals(entry.VendorId, identifier.VendorId, StringComparison.Ordinal)
            || !string.Equals(entry.ProductId, identifier.ProductId, StringComparison.Ordinal))
        {
            return false;
        }

        bool entryHasSubsystem = entry.SubsystemVendorId is not null && entry.SubsystemDeviceId is not null;
        if (requireSubsystem)
        {
            return entryHasSubsystem
                && string.Equals(entry.SubsystemVendorId, identifier.SubsystemVendorId, StringComparison.Ordinal)
                && string.Equals(entry.SubsystemDeviceId, identifier.SubsystemDeviceId, StringComparison.Ordinal);
        }

        return !entryHasSubsystem;
    }

    private static HardwareIdentifier NormalizeIdentifier(HardwareIdentifier identifier) => new(
        identifier.Bus.ToLowerInvariant(),
        identifier.VendorId.ToUpperInvariant(),
        identifier.ProductId.ToUpperInvariant(),
        identifier.SubsystemVendorId?.ToUpperInvariant(),
        identifier.SubsystemDeviceId?.ToUpperInvariant(),
        identifier.SourceId);

    private static int MatchSpecificity(HardwareIdentifier identifier) => identifier.SubsystemVendorId is null || identifier.SubsystemDeviceId is null ? 0 : 1;

    private static string MatchKey(HardwareIdentifier identifier) => string.Join(':', identifier.Bus, identifier.VendorId, identifier.ProductId, identifier.SubsystemVendorId ?? string.Empty, identifier.SubsystemDeviceId ?? string.Empty);
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower, WriteIndented = true)]
[JsonSerializable(typeof(HardwareCompatibilityCatalog))]
internal sealed partial class HardwareCompatibilityJsonContext : JsonSerializerContext;
