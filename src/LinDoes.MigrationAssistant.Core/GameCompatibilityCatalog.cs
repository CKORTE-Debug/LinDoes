using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace LinDoes.MigrationAssistant.Core;

public interface IGameCompatibilityClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemGameCompatibilityClock : IGameCompatibilityClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public sealed record CuratedGameCompatibilityCatalog(
    int SchemaVersion,
    string DatasetVersion,
    IReadOnlyList<CuratedGameCompatibilityRecord> Records)
{
    public const int SupportedSchemaVersion = 1;

    public static CuratedGameCompatibilityCatalog Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        CuratedGameCompatibilityCatalog? catalog = JsonSerializer.Deserialize(stream, CuratedGameCompatibilityJsonContext.Default.CuratedGameCompatibilityCatalog);
        if (catalog is null)
        {
            throw new InvalidDataException("Game compatibility catalog is empty or invalid JSON.");
        }

        catalog.Validate();
        return catalog;
    }

    public void Validate()
    {
        if (SchemaVersion != SupportedSchemaVersion)
        {
            throw new InvalidDataException($"Unsupported game compatibility catalog schema version {SchemaVersion}; expected {SupportedSchemaVersion}.");
        }

        if (string.IsNullOrWhiteSpace(DatasetVersion))
        {
            throw new InvalidDataException("Game compatibility catalog dataset version must be nonblank.");
        }

        if (Records is null)
        {
            throw new InvalidDataException("Game compatibility catalog must define a records array.");
        }

        HashSet<uint> appIds = [];
        foreach ((CuratedGameCompatibilityRecord? record, int index) in Records.Select((record, index) => (record, index)))
        {
            if (record is null)
            {
                throw new InvalidDataException($"Game compatibility catalog record at index {index} is null.");
            }

            record.Validate(index);
            if (!appIds.Add(record.SteamAppId))
            {
                throw new InvalidDataException($"Duplicate game compatibility catalog Steam App ID '{record.SteamAppId}'.");
            }
        }
    }
}

public sealed record CuratedGameCompatibilityRecord(
    uint SteamAppId,
    IReadOnlyList<CuratedGameCompatibilityEvidence> Evidence);

public static class CuratedGameCompatibilityRecordExtensions
{
    public static void Validate(this CuratedGameCompatibilityRecord record, int index)
    {
        if (record.SteamAppId == 0)
        {
            throw new InvalidDataException($"Game compatibility catalog record at index {index} must define a nonzero Steam App ID.");
        }

        if (record.Evidence is null)
        {
            throw new InvalidDataException($"Game compatibility catalog record for Steam App ID '{record.SteamAppId}' must define an evidence array.");
        }

        if (record.Evidence.Count == 0)
        {
            throw new InvalidDataException($"Game compatibility catalog record for Steam App ID '{record.SteamAppId}' must include at least one evidence entry.");
        }

        foreach ((CuratedGameCompatibilityEvidence? evidence, int evidenceIndex) in record.Evidence.Select((evidence, evidenceIndex) => (evidence, evidenceIndex)))
        {
            if (evidence is null)
            {
                throw new InvalidDataException($"Game compatibility catalog record for Steam App ID '{record.SteamAppId}' has null evidence at index {evidenceIndex}.");
            }

            evidence.Validate(record.SteamAppId, evidenceIndex);
        }
    }
}

public sealed partial record CuratedGameCompatibilityEvidence(
    string Status,
    string Scope,
    string Source,
    string? SourceReference,
    DateTimeOffset? RetrievedAt,
    DateTimeOffset? SourceLastUpdatedAt,
    string Confidence,
    string? Summary,
    string? RawStatus,
    string? RawEvidence,
    DateTimeOffset? StaleAfter)
{
    public void Validate(uint steamAppId, int evidenceIndex)
    {
        _ = MapStatus(Status, steamAppId, evidenceIndex);
        _ = MapScope(Scope, steamAppId, evidenceIndex);
        _ = MapConfidence(Confidence, steamAppId, evidenceIndex);

        if (string.IsNullOrWhiteSpace(Source))
        {
            throw new InvalidDataException($"Game compatibility catalog evidence {evidenceIndex} for Steam App ID '{steamAppId}' must include a nonblank source.");
        }

        ValidateSourceReference(SourceReference, steamAppId, evidenceIndex);
    }

    public GameCompatibilityEvidence ToEvidence(uint steamAppId, string datasetVersion, IGameCompatibilityClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return new GameCompatibilityEvidence(
            MapStatus(Status, steamAppId, 0),
            MapScope(Scope, steamAppId, 0),
            new GameCompatibilityProvenance(
                CuratedOfflineGameCompatibilityProvider.ProviderId,
                Source,
                SourceReference,
                RetrievedAt,
                SourceLastUpdatedAt,
                datasetVersion,
                MapConfidence(Confidence, steamAppId, 0),
                $"steam_app:{steamAppId}"),
            Summary,
            RawStatus,
            RawEvidence,
            StaleAfter is not null && StaleAfter <= clock.UtcNow);
    }

    private static void ValidateSourceReference(string? sourceReference, uint steamAppId, int evidenceIndex)
    {
        if (sourceReference is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(sourceReference))
        {
            throw new InvalidDataException($"Game compatibility catalog evidence {evidenceIndex} for Steam App ID '{steamAppId}' has a blank source reference.");
        }

        if (sourceReference.StartsWith(@"\\", StringComparison.Ordinal)
            || WindowsDrivePathRegex().IsMatch(sourceReference)
            || sourceReference.StartsWith("/", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"Game compatibility catalog evidence {evidenceIndex} for Steam App ID '{steamAppId}' has a local filesystem source reference.");
        }

        if (Uri.TryCreate(sourceReference, UriKind.Absolute, out Uri? uri)
            && !string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"Game compatibility catalog evidence {evidenceIndex} for Steam App ID '{steamAppId}' has an unsupported source reference URI scheme.");
        }
    }

    [GeneratedRegex(@"^[A-Za-z]:[\\/]")]
    private static partial Regex WindowsDrivePathRegex();

    private static GameCompatibilityStatus MapStatus(string value, uint steamAppId, int evidenceIndex) => value switch
    {
        "broadly_compatible" => GameCompatibilityStatus.BroadlyCompatible,
        "compatible_with_limitations" => GameCompatibilityStatus.CompatibleWithLimitations,
        "unknown" => GameCompatibilityStatus.Unknown,
        "incompatible" => GameCompatibilityStatus.Incompatible,
        "multiplayer_blocked" => GameCompatibilityStatus.MultiplayerBlocked,
        "conflicting_evidence" => GameCompatibilityStatus.ConflictingEvidence,
        _ => throw new InvalidDataException($"Game compatibility catalog evidence {evidenceIndex} for Steam App ID '{steamAppId}' has unsupported status '{value}'."),
    };

    private static GameCompatibilityEvidenceScope MapScope(string value, uint steamAppId, int evidenceIndex) => value switch
    {
        "general" => GameCompatibilityEvidenceScope.General,
        "single_player" => GameCompatibilityEvidenceScope.SinglePlayer,
        "multiplayer" => GameCompatibilityEvidenceScope.Multiplayer,
        "anti_cheat" => GameCompatibilityEvidenceScope.AntiCheat,
        _ => throw new InvalidDataException($"Game compatibility catalog evidence {evidenceIndex} for Steam App ID '{steamAppId}' has unsupported scope '{value}'."),
    };

    private static GameCompatibilityConfidence MapConfidence(string value, uint steamAppId, int evidenceIndex) => value switch
    {
        "low" => GameCompatibilityConfidence.Low,
        "medium" => GameCompatibilityConfidence.Medium,
        "high" => GameCompatibilityConfidence.High,
        _ => throw new InvalidDataException($"Game compatibility catalog evidence {evidenceIndex} for Steam App ID '{steamAppId}' has unsupported confidence '{value}'."),
    };
}

public sealed class CuratedOfflineGameCompatibilityProvider : IGameCompatibilityProvider
{
    public const string ProviderId = "lindoes-curated-offline";

    private readonly Func<Stream> openCatalogStream;
    private readonly IGameCompatibilityClock clock;

    public CuratedOfflineGameCompatibilityProvider(string catalogPath, IGameCompatibilityClock clock)
        : this(() => File.OpenRead(catalogPath), clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(catalogPath);
    }

    public CuratedOfflineGameCompatibilityProvider(Func<Stream> openCatalogStream, IGameCompatibilityClock clock)
    {
        ArgumentNullException.ThrowIfNull(openCatalogStream);
        ArgumentNullException.ThrowIfNull(clock);
        this.openCatalogStream = openCatalogStream;
        this.clock = clock;
    }

    public static CuratedOfflineGameCompatibilityProvider CreateDefault(IGameCompatibilityClock clock) => new(DefaultCatalogPath(), clock);

    private static string DefaultCatalogPath() => Path.Combine(AppContext.BaseDirectory, "data", "game-compatibility", "catalog.json");

    public string Name => ProviderId;

    public GameCompatibilityProviderResult GetCompatibility(GameCompatibilityRequest request)
    {
        try
        {
            using Stream stream = openCatalogStream();
            CuratedGameCompatibilityCatalog catalog = CuratedGameCompatibilityCatalog.Load(stream);
            CuratedGameCompatibilityRecord? record = catalog.Records.FirstOrDefault(record => record.SteamAppId == request.SteamAppId);
            if (record is null)
            {
                return GameCompatibilityProviderResult.Success(ProviderId, []);
            }

            GameCompatibilityEvidence[] evidence = record.Evidence
                .Select(item => item.ToEvidence(request.SteamAppId, catalog.DatasetVersion, clock))
                .OrderBy(static item => item.Provenance.Source, StringComparer.Ordinal)
                .ThenBy(static item => item.Provenance.SourceReference, StringComparer.Ordinal)
                .ThenBy(static item => item.Scope)
                .ThenBy(static item => item.Status)
                .ThenBy(static item => item.Provenance.SourceLastUpdatedAt)
                .ThenBy(static item => item.Provenance.RetrievedAt)
                .ThenBy(static item => item.Provenance.Confidence)
                .ThenBy(static item => item.RawStatus, StringComparer.Ordinal)
                .ThenBy(static item => item.Summary, StringComparer.Ordinal)
                .ThenBy(static item => item.RawEvidence, StringComparer.Ordinal)
                .ThenBy(static item => item.IsStale)
                .ToArray();

            return GameCompatibilityProviderResult.Success(ProviderId, evidence);
        }
        catch (FileNotFoundException)
        {
            return GameCompatibilityProviderResult.Failed(ProviderId, GameCompatibilityProviderOutcome.ProviderUnavailable, "Curated offline game compatibility catalog is unavailable.");
        }
        catch (DirectoryNotFoundException)
        {
            return GameCompatibilityProviderResult.Failed(ProviderId, GameCompatibilityProviderOutcome.ProviderUnavailable, "Curated offline game compatibility catalog is unavailable.");
        }
        catch (UnauthorizedAccessException)
        {
            return GameCompatibilityProviderResult.Failed(ProviderId, GameCompatibilityProviderOutcome.ProviderUnavailable, "Curated offline game compatibility catalog is unavailable.");
        }
        catch (IOException)
        {
            return GameCompatibilityProviderResult.Failed(ProviderId, GameCompatibilityProviderOutcome.ProviderUnavailable, "Curated offline game compatibility catalog is unavailable.");
        }
        catch (JsonException)
        {
            return GameCompatibilityProviderResult.Failed(ProviderId, GameCompatibilityProviderOutcome.MalformedResponse, "Curated offline game compatibility catalog is malformed.");
        }
        catch (InvalidDataException)
        {
            return GameCompatibilityProviderResult.Failed(ProviderId, GameCompatibilityProviderOutcome.MalformedResponse, "Curated offline game compatibility catalog is malformed.");
        }
    }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, WriteIndented = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow)]
[JsonSerializable(typeof(CuratedGameCompatibilityCatalog))]
internal sealed partial class CuratedGameCompatibilityJsonContext : JsonSerializerContext;
