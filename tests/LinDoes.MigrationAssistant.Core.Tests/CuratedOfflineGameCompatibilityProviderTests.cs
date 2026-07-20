using System.Text.Json;
using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class CuratedOfflineGameCompatibilityProviderTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 7, 20, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ProductionComposition_LoadsBundledCatalogFromOutputDirectory()
    {
        GameCompatibilityProviderResult result = CuratedOfflineGameCompatibilityProvider
            .CreateDefault(new FixedClock(FixedNow))
            .GetCompatibility(new GameCompatibilityRequest(10));

        Assert.Equal(CuratedOfflineGameCompatibilityProvider.ProviderId, result.Provider);
        Assert.Equal(GameCompatibilityProviderOutcome.SuccessNoEvidence, result.Outcome);
        Assert.Empty(result.Evidence);
    }

    [Fact]
    public void EmptyCatalog_ReturnsSuccessNoEvidenceForUnknownAppId()
    {
        using TempCatalog catalog = WriteCatalog("""
        { "schemaVersion": 1, "datasetVersion": "test-empty", "records": [] }
        """);

        GameCompatibilityProviderResult result = Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(10));

        Assert.Equal(CuratedOfflineGameCompatibilityProvider.ProviderId, result.Provider);
        Assert.Equal(GameCompatibilityProviderOutcome.SuccessNoEvidence, result.Outcome);
        Assert.Empty(result.Evidence);
    }

    [Fact]
    public void NonEmptyCatalog_UnmatchedAppIdReturnsSuccessNoEvidence()
    {
        using TempCatalog catalog = WriteCatalog(SyntheticCatalog());

        GameCompatibilityProviderResult result = Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(999));

        Assert.Equal(GameCompatibilityProviderOutcome.SuccessNoEvidence, result.Outcome);
        Assert.Empty(result.Evidence);
    }

    [Fact]
    public void MatchingAppId_ReturnsSuccessWithEvidenceAndProvenance()
    {
        using TempCatalog catalog = WriteCatalog(SyntheticCatalog());

        GameCompatibilityProviderResult result = Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20));

        Assert.Equal(GameCompatibilityProviderOutcome.SuccessWithEvidence, result.Outcome);
        GameCompatibilityEvidence evidence = Assert.Single(result.Evidence);
        Assert.Equal(GameCompatibilityStatus.BroadlyCompatible, evidence.Status);
        Assert.Equal(GameCompatibilityEvidenceScope.General, evidence.Scope);
        Assert.Equal(CuratedOfflineGameCompatibilityProvider.ProviderId, evidence.Provenance.Provider);
        Assert.Equal("synthetic-source", evidence.Provenance.Source);
        Assert.Equal("https://example.invalid/20", evidence.Provenance.SourceReference);
        Assert.Equal(new DateTimeOffset(2026, 7, 19, 0, 0, 0, TimeSpan.Zero), evidence.Provenance.RetrievedAt);
        Assert.Equal(new DateTimeOffset(2026, 7, 18, 0, 0, 0, TimeSpan.Zero), evidence.Provenance.SourceLastUpdatedAt);
        Assert.Equal("test-dataset", evidence.Provenance.DatasetVersion);
        Assert.Equal(GameCompatibilityConfidence.High, evidence.Provenance.Confidence);
        Assert.Equal("steam_app:20", evidence.Provenance.MatchedIdentifier);
        Assert.Equal("works", evidence.Summary);
        Assert.Equal("gold", evidence.RawStatus);
        Assert.Equal("{\"note\":\"synthetic\"}", evidence.RawEvidence);
        Assert.False(evidence.IsStale);
    }

    [Fact]
    public void EvidenceWithoutRetrievedAt_PreservesNullRetrievedAt()
    {
        using TempCatalog catalog = WriteCatalog(CatalogWithEvidence("\"retrievedAt\":null"));

        GameCompatibilityEvidence evidence = Assert.Single(Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20)).Evidence);

        Assert.Null(evidence.Provenance.RetrievedAt);
    }

    [Fact]
    public void ValidRemoteSourceReference_IsRetained()
    {
        using TempCatalog catalog = WriteCatalog(SyntheticCatalog());

        GameCompatibilityEvidence evidence = Assert.Single(Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20)).Evidence);

        Assert.Equal("https://example.invalid/20", evidence.Provenance.SourceReference);
    }

    [Theory]
    [InlineData("broadly_compatible", GameCompatibilityStatus.BroadlyCompatible)]
    [InlineData("compatible_with_limitations", GameCompatibilityStatus.CompatibleWithLimitations)]
    [InlineData("unknown", GameCompatibilityStatus.Unknown)]
    [InlineData("incompatible", GameCompatibilityStatus.Incompatible)]
    [InlineData("multiplayer_blocked", GameCompatibilityStatus.MultiplayerBlocked)]
    [InlineData("conflicting_evidence", GameCompatibilityStatus.ConflictingEvidence)]
    public void StatusMappings_AreCanonicalAndStrict(string raw, GameCompatibilityStatus expected)
    {
        using TempCatalog catalog = WriteCatalog(CatalogWithEvidence($"\"status\":\"{raw}\""));

        GameCompatibilityEvidence evidence = Assert.Single(Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20)).Evidence);

        Assert.Equal(expected, evidence.Status);
    }

    [Theory]
    [InlineData("general", GameCompatibilityEvidenceScope.General)]
    [InlineData("single_player", GameCompatibilityEvidenceScope.SinglePlayer)]
    [InlineData("multiplayer", GameCompatibilityEvidenceScope.Multiplayer)]
    [InlineData("anti_cheat", GameCompatibilityEvidenceScope.AntiCheat)]
    public void ScopeMappings_AreCanonicalAndStrict(string raw, GameCompatibilityEvidenceScope expected)
    {
        using TempCatalog catalog = WriteCatalog(CatalogWithEvidence($"\"scope\":\"{raw}\""));

        GameCompatibilityEvidence evidence = Assert.Single(Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20)).Evidence);

        Assert.Equal(expected, evidence.Scope);
    }

    [Theory]
    [InlineData("low", GameCompatibilityConfidence.Low)]
    [InlineData("medium", GameCompatibilityConfidence.Medium)]
    [InlineData("high", GameCompatibilityConfidence.High)]
    public void ConfidenceMappings_AreCanonicalAndStrict(string raw, GameCompatibilityConfidence expected)
    {
        using TempCatalog catalog = WriteCatalog(CatalogWithEvidence($"\"confidence\":\"{raw}\""));

        GameCompatibilityEvidence evidence = Assert.Single(Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20)).Evidence);

        Assert.Equal(expected, evidence.Provenance.Confidence);
    }

    [Theory]
    [InlineData("{ \"schemaVersion\": 99, \"datasetVersion\": \"x\", \"records\": [] }")]
    [InlineData("{ \"schemaVersion\": 1, \"datasetVersion\": \" \" , \"records\": [] }")]
    [InlineData("{ \"schemaVersion\": 1, \"datasetVersion\": \"x\" }")]
    [InlineData("{ \"schemaVersion\": 1, \"datasetVersion\": \"x\", \"records\": [{ \"steamAppId\": 20, \"evidence\": [] }] }")]
    [InlineData("{ \"schemaVersion\": 1, \"datasetVersion\": \"x\", \"records\": [{ \"steamAppId\": 20, \"evidence\": [{ \"status\": \"bad\", \"scope\": \"general\", \"source\": \"s\", \"confidence\": \"high\" }] }] }")]
    [InlineData("{ \"schemaVersion\": 1, \"datasetVersion\": \"x\", \"records\": [{ \"steamAppId\": 20, \"evidence\": [{ \"status\": \"unknown\", \"scope\": \"bad\", \"source\": \"s\", \"confidence\": \"high\" }] }] }")]
    [InlineData("{ \"schemaVersion\": 1, \"datasetVersion\": \"x\", \"records\": [{ \"steamAppId\": 20, \"evidence\": [{ \"status\": \"unknown\", \"scope\": \"general\", \"source\": \"s\", \"confidence\": \"bad\" }] }] }")]
    [InlineData("{ \"schemaVersion\": 1, \"datasetVersion\": \"x\", \"records\": [{ \"steamAppId\": 20, \"evidence\": [{ \"status\": \"unknown\", \"scope\": \"general\", \"source\": \" \" , \"confidence\": \"high\" }] }] }")]
    public void InvalidCatalogs_ReturnMalformedResponse(string json)
    {
        using TempCatalog catalog = WriteCatalog(json);

        GameCompatibilityProviderResult result = Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20));

        Assert.Equal(GameCompatibilityProviderOutcome.MalformedResponse, result.Outcome);
        Assert.Empty(result.Evidence);
    }

    [Theory]
    [InlineData("C:\\Users\\alice\\catalog.json")]
    [InlineData("\\\\server\\share\\catalog.json")]
    [InlineData("file:///home/alice/catalog.json")]
    [InlineData("/home/alice/catalog.json")]
    public void LocalPathSourceReferences_ReturnMalformedResponseWithSafeDetail(string sourceReference)
    {
        using TempCatalog catalog = WriteCatalog(CatalogWithSourceReference(sourceReference));

        GameCompatibilityProviderResult result = Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20));

        Assert.Equal(GameCompatibilityProviderOutcome.MalformedResponse, result.Outcome);
        Assert.Equal("Curated offline game compatibility catalog is malformed.", result.Detail);
        Assert.DoesNotContain("alice", result.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(sourceReference, result.Detail, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ \"schemaVersion\": 1, \"datasetVersion\": \"x\", \"records\": [], \"unexpected\": true }")]
    [InlineData("{ \"schemaVersion\": 1, \"datasetVersion\": \"x\", \"records\": [{ \"steamAppId\": 20, \"evidence\": [{ \"status\": \"unknown\", \"scope\": \"general\", \"source\": \"s\", \"confidence\": \"high\", \"provider\": \"evil\" }] }] }")]
    [InlineData("{ \"schemaVersion\": 1, \"datasetVersion\": \"x\", \"records\": [{ \"steamAppId\": 20, \"matchedIdentifier\": \"evil\", \"evidence\": [{ \"status\": \"unknown\", \"scope\": \"general\", \"source\": \"s\", \"confidence\": \"high\" }] }] }")]
    public void UnknownCatalogProperties_ReturnMalformedResponse(string json)
    {
        using TempCatalog catalog = WriteCatalog(json);

        GameCompatibilityProviderResult result = Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20));

        Assert.Equal(GameCompatibilityProviderOutcome.MalformedResponse, result.Outcome);
        Assert.Equal("Curated offline game compatibility catalog is malformed.", result.Detail);
    }

    [Fact]
    public void CatalogCannotOverrideProviderOrMatchedIdentifier()
    {
        using TempCatalog catalog = WriteCatalog(SyntheticCatalog());

        GameCompatibilityEvidence evidence = Assert.Single(Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20)).Evidence);

        Assert.Equal(CuratedOfflineGameCompatibilityProvider.ProviderId, evidence.Provenance.Provider);
        Assert.Equal("steam_app:20", evidence.Provenance.MatchedIdentifier);
    }

    [Fact]
    public void DuplicateAppIds_ReturnMalformedResponse()
    {
        using TempCatalog catalog = WriteCatalog("""
        { "schemaVersion": 1, "datasetVersion": "x", "records": [
          { "steamAppId": 20, "evidence": [{ "status": "unknown", "scope": "general", "source": "s", "confidence": "high" }] },
          { "steamAppId": 20, "evidence": [{ "status": "unknown", "scope": "general", "source": "s", "confidence": "high" }] }
        ] }
        """);

        Assert.Equal(GameCompatibilityProviderOutcome.MalformedResponse, Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20)).Outcome);
    }

    [Fact]
    public void MissingCatalog_ReturnsProviderUnavailableWithPathSafeDetail()
    {
        string missingPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "catalog.json");

        GameCompatibilityProviderResult result = Provider(missingPath).GetCompatibility(new GameCompatibilityRequest(20));

        Assert.Equal(GameCompatibilityProviderOutcome.ProviderUnavailable, result.Outcome);
        Assert.DoesNotContain(missingPath, result.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain(Path.DirectorySeparatorChar, result.Detail!);
    }

    [Fact]
    public void CatalogReadIoFailure_ReturnsProviderUnavailable()
    {
        CuratedOfflineGameCompatibilityProvider provider = new(() => throw new IOException("C:\\Users\\alice\\catalog.json"), new FixedClock(FixedNow));

        GameCompatibilityProviderResult result = provider.GetCompatibility(new GameCompatibilityRequest(20));

        Assert.Equal(GameCompatibilityProviderOutcome.ProviderUnavailable, result.Outcome);
        Assert.Equal("Curated offline game compatibility catalog is unavailable.", result.Detail);
        Assert.DoesNotContain("alice", result.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MalformedJson_ReturnsMalformedResponse()
    {
        using TempCatalog catalog = WriteCatalog("{ nope");

        GameCompatibilityProviderResult result = Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20));

        Assert.Equal(GameCompatibilityProviderOutcome.MalformedResponse, result.Outcome);
    }

    [Fact]
    public void PathLikeMalformedCatalogValue_ReturnsContentSafeDetail()
    {
        using TempCatalog catalog = WriteCatalog(CatalogWithEvidence("\"status\":\"C:\\\\Users\\\\alice\\\\catalog.json\""));

        GameCompatibilityProviderResult result = Provider(catalog.Path).GetCompatibility(new GameCompatibilityRequest(20));

        Assert.Equal(GameCompatibilityProviderOutcome.MalformedResponse, result.Outcome);
        Assert.Equal("Curated offline game compatibility catalog is malformed.", result.Detail);
        Assert.DoesNotContain("alice", result.Detail, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("C:", result.Detail, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Staleness_UsesExplicitBoundariesOnly()
    {
        using TempCatalog stale = WriteCatalog(CatalogWithEvidence("\"staleAfter\":\"2026-07-20T11:59:59Z\""));
        using TempCatalog future = WriteCatalog(CatalogWithEvidence("\"staleAfter\":\"2026-07-20T12:00:01Z\""));
        using TempCatalog none = WriteCatalog(SyntheticCatalog());

        Assert.True(Assert.Single(Provider(stale.Path).GetCompatibility(new GameCompatibilityRequest(20)).Evidence).IsStale);
        Assert.False(Assert.Single(Provider(future.Path).GetCompatibility(new GameCompatibilityRequest(20)).Evidence).IsStale);
        Assert.False(Assert.Single(Provider(none.Path).GetCompatibility(new GameCompatibilityRequest(20)).Evidence).IsStale);
    }

    [Fact]
    public void EvidenceOrdering_IsDeterministicForReversedRecordOrder()
    {
        using TempCatalog forward = WriteCatalog(TwoRecordCatalog(firstAppId: 20, firstSource: "b", secondAppId: 30, secondSource: "a"));
        using TempCatalog reversed = WriteCatalog(TwoRecordCatalog(firstAppId: 30, firstSource: "a", secondAppId: 20, secondSource: "b"));

        GameCompatibilityProviderResult first = Provider(forward.Path).GetCompatibility(new GameCompatibilityRequest(20));
        GameCompatibilityProviderResult second = Provider(reversed.Path).GetCompatibility(new GameCompatibilityRequest(20));

        Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(second));
    }

    [Fact]
    public void EvidenceOrdering_IsDeterministicForReversedEvidenceOrder()
    {
        using TempCatalog forward = WriteCatalog(TwoEvidenceCatalog(firstSource: "b", secondSource: "a"));
        using TempCatalog reversed = WriteCatalog(TwoEvidenceCatalog(firstSource: "a", secondSource: "b"));

        GameCompatibilityProviderResult first = Provider(forward.Path).GetCompatibility(new GameCompatibilityRequest(20));
        GameCompatibilityProviderResult second = Provider(reversed.Path).GetCompatibility(new GameCompatibilityRequest(20));

        Assert.Equal(["a", "b"], first.Evidence.Select(static item => item.Provenance.Source).ToArray());
        Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(second));
    }

    [Fact]
    public void RequestShape_RemainsSteamAppIdOnlyAndProviderDoesNotUsePrivateData()
    {
        Assert.Equal(["SteamAppId"], typeof(GameCompatibilityRequest).GetProperties().Select(static property => property.Name).ToArray());
        Assert.Equal(CuratedOfflineGameCompatibilityProvider.ProviderId, Provider("catalog.json").Name);
    }

    [Fact]
    public void CombinerIntegration_UnknownRemainsUnknownAndStaleWarningPropagates()
    {
        using TempCatalog unknown = WriteCatalog("{ \"schemaVersion\": 1, \"datasetVersion\": \"x\", \"records\": [] }");
        GameCompatibilityResult unknownResult = GameCompatibilityCombiner.Combine(999, [Provider(unknown.Path).GetCompatibility(new GameCompatibilityRequest(999))]);
        Assert.Equal(GameCompatibilityStatus.Unknown, unknownResult.Status);
        Assert.NotEqual(GameCompatibilityStatus.Incompatible, unknownResult.Status);

        using TempCatalog stale = WriteCatalog(CatalogWithEvidence("\"staleAfter\":\"2026-07-20T11:59:59Z\""));
        GameCompatibilityResult staleResult = GameCompatibilityCombiner.Combine(20, [Provider(stale.Path).GetCompatibility(new GameCompatibilityRequest(20))]);
        Assert.Contains(GameCompatibilityWarnings.StaleCachedData, staleResult.Warnings);
        GameCompatibilityEvidence retainedEvidence = Assert.Single(staleResult.Evidence);
        Assert.Equal(CuratedOfflineGameCompatibilityProvider.ProviderId, retainedEvidence.Provenance.Provider);
        Assert.Equal("steam_app:20", retainedEvidence.Provenance.MatchedIdentifier);
    }

    private static CuratedOfflineGameCompatibilityProvider Provider(string path) => new(path, new FixedClock(FixedNow));

    private static string SyntheticCatalog() => CatalogWithEvidence(null);

    private static string CatalogWithEvidence(string? overrideProperty) => $$"""
    { "schemaVersion": 1, "datasetVersion": "test-dataset", "records": [
      { "steamAppId": 20, "evidence": [{
        "status": "broadly_compatible", "scope": "general", "source": "synthetic-source", "sourceReference": "https://example.invalid/20",
        "retrievedAt": "2026-07-19T00:00:00Z", "sourceLastUpdatedAt": "2026-07-18T00:00:00Z", "confidence": "high",
        "summary": "works", "rawStatus": "gold", "rawEvidence": "{\"note\":\"synthetic\"}"{{(overrideProperty is null ? "" : ", " + overrideProperty)}}
      }] }
    ] }
    """;

    private static string TwoRecordCatalog(uint firstAppId, string firstSource, uint secondAppId, string secondSource) => $$"""
    { "schemaVersion": 1, "datasetVersion": "test-dataset", "records": [
      { "steamAppId": {{firstAppId}}, "evidence": [{ "status": "unknown", "scope": "general", "source": "{{firstSource}}", "confidence": "high" }] },
      { "steamAppId": {{secondAppId}}, "evidence": [{ "status": "unknown", "scope": "general", "source": "{{secondSource}}", "confidence": "high" }] }
    ] }
    """;

    private static string TwoEvidenceCatalog(string firstSource, string secondSource) => $$"""
    { "schemaVersion": 1, "datasetVersion": "test-dataset", "records": [
      { "steamAppId": 20, "evidence": [
        { "status": "unknown", "scope": "general", "source": "{{firstSource}}", "confidence": "high" },
        { "status": "unknown", "scope": "general", "source": "{{secondSource}}", "confidence": "high" }
      ] }
    ] }
    """;

    private static string CatalogWithSourceReference(string sourceReference) => $$"""
    { "schemaVersion": 1, "datasetVersion": "test-dataset", "records": [
      { "steamAppId": 20, "evidence": [{ "status": "unknown", "scope": "general", "source": "synthetic-source", "sourceReference": {{JsonSerializer.Serialize(sourceReference)}}, "confidence": "high" }] }
    ] }
    """;

    private static TempCatalog WriteCatalog(string json)
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "catalog.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
        return new TempCatalog(path);
    }


    private sealed record FixedClock(DateTimeOffset UtcNow) : IGameCompatibilityClock;

    private sealed class TempCatalog(string path) : IDisposable
    {
        public string Path { get; } = path;
        public void Dispose() => Directory.Delete(System.IO.Path.GetDirectoryName(Path)!, recursive: true);
    }
}
