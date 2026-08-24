using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Application;

public interface IHardwareCompatibilityReportService
{
    HardwareCompatibilityReportSnapshot Scan();
}

public interface IHardwareCompatibilityMatchService
{
    IReadOnlyList<HardwareCompatibilityResult> Match(HardwareInventory inventory);
}

public sealed class CoreHardwareCompatibilityMatchService(HardwareCompatibilityCatalog catalog) : IHardwareCompatibilityMatchService
{
    private readonly HardwareCompatibilityMatcher matcher = new(catalog ?? throw new ArgumentNullException(nameof(catalog)));
    public IReadOnlyList<HardwareCompatibilityResult> Match(HardwareInventory inventory) => matcher.Match(inventory);
}

public sealed class HardwareCompatibilityReportService : IHardwareCompatibilityReportService
{
    private readonly IReadOnlyList<IHardwareInventoryProvider> inventoryProviders;
    private readonly IHardwareCompatibilityMatchService matcher;
    private readonly string catalogVersion;

    public HardwareCompatibilityReportService(
        IReadOnlyList<IHardwareInventoryProvider> inventoryProviders,
        IHardwareCompatibilityMatchService matcher,
        string catalogVersion = "synthetic")
    {
        this.inventoryProviders = inventoryProviders ?? throw new ArgumentNullException(nameof(inventoryProviders));
        this.matcher = matcher ?? throw new ArgumentNullException(nameof(matcher));
        this.catalogVersion = PrivacySafeText.Normalize(catalogVersion);
    }

    public static HardwareCompatibilityReportService CreateDefault()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "data", "hardware-compatibility", "catalog.json");
        using FileStream stream = File.OpenRead(path);
        HardwareCompatibilityCatalog catalog = HardwareCompatibilityCatalog.Load(stream);
        // SetupAPI is the existing provider whose normalized PCI/USB device model is
        // directly matchable by the hardware catalog. System-info and readiness use
        // separate summary contracts and belong to their own report slices.
        return new HardwareCompatibilityReportService(
            [new WindowsPnpHardwareInventoryProvider()],
            new CoreHardwareCompatibilityMatchService(catalog),
            $"schema {catalog.SchemaVersion}");
    }

    public HardwareCompatibilityReportSnapshot Scan()
    {
        HardwareDevice[] devices = inventoryProviders
            .SelectMany(static provider => provider.Collect().Devices)
            .ToArray();
        HardwareInventory inventory = new("application-hardware-report", devices);
        HardwareDevicePresentation[] presentations = matcher.Match(inventory)
            .Select(result => Project(result, catalogVersion))
            .OrderBy(static device => device.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static device => device.SafeIdentifier, StringComparer.Ordinal)
            .ToArray();
        return new HardwareCompatibilityReportSnapshot(presentations);
    }

    private static HardwareDevicePresentation Project(HardwareCompatibilityResult result, string catalogVersion)
    {
        HardwareIdentifier? safeIdentifier = result.MatchStatus == "matched" && result.MatchedIdentifier is not null && IsSafeIdentifier(result.MatchedIdentifier)
            ? result.MatchedIdentifier
            : result.Device.NormalizedIds
                .Where(static id => IsSafeIdentifier(id))
                .OrderBy(static id => SafeIdentifier(id), StringComparer.Ordinal)
                .FirstOrDefault();
        string identity = safeIdentifier is null ? "No normalized PCI/USB identifier" : SafeIdentifier(safeIdentifier);
        string name = PrivacySafeText.NormalizeNullable(result.Device.Description) ?? "Unknown device";
        string matchState = result.MatchStatus == "matched" ? "Matched" : "No matching compatibility record.";
        HardwareCapabilityPresentation[] capabilities = result.Capabilities
            .OrderBy(static capability => capability.Capability, StringComparer.Ordinal)
            .Select(capability => new HardwareCapabilityPresentation(
                PrivacySafeText.Normalize(capability.Capability),
                capability.Status,
                capability.Provenance is null ? "No provenance available" : "Provenance available",
                capability.Provenance is null ? null : new HardwareProvenancePresentation(
                    PrivacySafeText.Normalize(capability.Provenance.Source),
                    capability.Provenance.Confidence,
                    result.MatchedCatalogKey is null ? "Unavailable" : PrivacySafeText.Normalize(result.MatchedCatalogKey),
                    capability.Provenance.LastVerified.ToString("yyyy-MM-dd"),
                    PrivacySafeText.NormalizeNullable(capability.Notes),
                    catalogVersion)))
            .ToArray();
        return new HardwareDevicePresentation(name, identity, matchState, capabilities);
    }

    private static string SafeIdentifier(HardwareIdentifier identifier) => identifier.Bus == "pci" && identifier.SubsystemVendorId is not null
        ? $"PCI {identifier.VendorId}:{identifier.ProductId}:{identifier.SubsystemVendorId}:{identifier.SubsystemDeviceId}"
        : $"{identifier.Bus.ToUpperInvariant()} {identifier.VendorId}:{identifier.ProductId}";

    private static bool IsSafeIdentifier(HardwareIdentifier identifier) =>
        (identifier.Bus == "pci" || identifier.Bus == "usb")
        && IsHex(identifier.VendorId)
        && IsHex(identifier.ProductId)
        && ((identifier.SubsystemVendorId is null && identifier.SubsystemDeviceId is null)
            || (identifier.Bus == "pci" && IsHex(identifier.SubsystemVendorId) && IsHex(identifier.SubsystemDeviceId)));

    private static bool IsHex(string? value) => value is { Length: 4 } && value.All(static character => Uri.IsHexDigit(character));
}

public sealed record HardwareCompatibilityReportSnapshot(IReadOnlyList<HardwareDevicePresentation> Devices);
public sealed record HardwareDevicePresentation(string DisplayName, string SafeIdentifier, string MatchState, IReadOnlyList<HardwareCapabilityPresentation> Capabilities);
public sealed record HardwareCapabilityPresentation(string Capability, string Status, string ProvenanceState, HardwareProvenancePresentation? Provenance);
public sealed record HardwareProvenancePresentation(string Source, string Confidence, string MatchedIdentifier, string LastVerified, string? Notes, string CatalogVersion);
