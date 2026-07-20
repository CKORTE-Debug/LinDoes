using LinDoes.MigrationAssistant.Core;
using Xunit;

namespace LinDoes.MigrationAssistant.Core.Tests;

public sealed class GameCompatibilityCombinerTests
{
    [Fact]
    public void Combine_NoProviderDataReturnsUnknown()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, []);

        Assert.Equal(GameCompatibilityStatus.Unknown, result.Status);
        Assert.Empty(result.Evidence);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void Combine_OnePositiveResultIsBroadlyCompatible()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [Available("protondb", GameCompatibilityStatus.BroadlyCompatible)]);

        Assert.Equal(GameCompatibilityStatus.BroadlyCompatible, result.Status);
    }

    [Fact]
    public void Combine_OneGeneralBlockerIsIncompatible()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [Available("steam", GameCompatibilityStatus.Incompatible)]);

        Assert.Equal(GameCompatibilityStatus.Incompatible, result.Status);
    }

    [Fact]
    public void Combine_AgreeingProvidersKeepStatus()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            Available("steam", GameCompatibilityStatus.CompatibleWithLimitations),
            Available("protondb", GameCompatibilityStatus.CompatibleWithLimitations),
        ]);

        Assert.Equal(GameCompatibilityStatus.CompatibleWithLimitations, result.Status);
    }

    [Fact]
    public void Combine_HighConfidenceBlockerWithLowConfidencePositiveKeepsBlockerAndWarns()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            Available("curated", GameCompatibilityStatus.Incompatible, confidence: GameCompatibilityConfidence.High),
            Available("community", GameCompatibilityStatus.BroadlyCompatible, confidence: GameCompatibilityConfidence.Low),
        ]);

        Assert.Equal(GameCompatibilityStatus.Incompatible, result.Status);
        Assert.Contains(GameCompatibilityWarnings.ConflictingEvidence, result.Warnings);
        Assert.Equal(2, result.Evidence.Count);
    }

    [Fact]
    public void Combine_MediumConfidenceGeneralConflictPreservesDisagreement()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            Available("protondb", GameCompatibilityStatus.BroadlyCompatible, confidence: GameCompatibilityConfidence.Medium),
            Available("steam", GameCompatibilityStatus.Incompatible, confidence: GameCompatibilityConfidence.Medium),
        ]);

        Assert.Equal(GameCompatibilityStatus.ConflictingEvidence, result.Status);
        Assert.Contains(GameCompatibilityWarnings.ConflictingEvidence, result.Warnings);
        Assert.Equal(2, result.Evidence.Count);
    }


    [Fact]
    public void Combine_UnresolvedConflictInOneScopeOverridesResolvedHighConfidenceBlockerInAnotherScope()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            Available("curated-general", GameCompatibilityStatus.Incompatible, confidence: GameCompatibilityConfidence.High),
            Available("community-general", GameCompatibilityStatus.BroadlyCompatible, confidence: GameCompatibilityConfidence.Low),
            Available("multiplayer-positive", GameCompatibilityStatus.BroadlyCompatible, GameCompatibilityEvidenceScope.Multiplayer, GameCompatibilityConfidence.Medium),
            Available("multiplayer-blocker", GameCompatibilityStatus.MultiplayerBlocked, GameCompatibilityEvidenceScope.Multiplayer, GameCompatibilityConfidence.Medium),
        ]);

        Assert.Equal(GameCompatibilityStatus.ConflictingEvidence, result.Status);
        Assert.Contains(GameCompatibilityWarnings.ConflictingEvidence, result.Warnings);
        Assert.Equal(4, result.Evidence.Count);
    }

    [Fact]
    public void Combine_MultiplayerBlockerWithPositiveGeneralEvidenceIsLimitationNotConflict()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            Available("protondb", GameCompatibilityStatus.BroadlyCompatible),
            Available("anti-cheat", GameCompatibilityStatus.MultiplayerBlocked, GameCompatibilityEvidenceScope.Multiplayer),
        ]);

        Assert.Equal(GameCompatibilityStatus.CompatibleWithLimitations, result.Status);
        Assert.NotEqual(GameCompatibilityStatus.Incompatible, result.Status);
        Assert.NotEqual(GameCompatibilityStatus.ConflictingEvidence, result.Status);
        Assert.Contains(result.Evidence, static item => item.Status == GameCompatibilityStatus.MultiplayerBlocked && item.Scope == GameCompatibilityEvidenceScope.Multiplayer);
    }



    [Fact]
    public void Combine_SameScopeMultiplayerPositiveAndBlockerConflicts()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            Available("multiplayer-positive", GameCompatibilityStatus.BroadlyCompatible, GameCompatibilityEvidenceScope.Multiplayer),
            Available("anti-cheat", GameCompatibilityStatus.MultiplayerBlocked, GameCompatibilityEvidenceScope.Multiplayer),
        ]);

        Assert.Equal(GameCompatibilityStatus.ConflictingEvidence, result.Status);
        Assert.Contains(GameCompatibilityWarnings.ConflictingEvidence, result.Warnings);
        Assert.Contains(result.Evidence, static item => item.Status == GameCompatibilityStatus.MultiplayerBlocked && item.Scope == GameCompatibilityEvidenceScope.Multiplayer);
    }

    [Fact]
    public void Combine_GeneralLimitationWithMultiplayerBlockerRemainsLimitation()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            Available("curated", GameCompatibilityStatus.CompatibleWithLimitations),
            Available("anti-cheat", GameCompatibilityStatus.MultiplayerBlocked, GameCompatibilityEvidenceScope.Multiplayer),
        ]);

        Assert.Equal(GameCompatibilityStatus.CompatibleWithLimitations, result.Status);
        Assert.DoesNotContain(GameCompatibilityWarnings.ConflictingEvidence, result.Warnings);
        Assert.Contains(result.Evidence, static item => item.Status == GameCompatibilityStatus.MultiplayerBlocked && item.Scope == GameCompatibilityEvidenceScope.Multiplayer);
    }

    [Fact]
    public void Combine_ProviderFailedAndOneValidProviderUsesValidEvidence()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            GameCompatibilityProviderResult.Failed("anti-cheat", GameCompatibilityProviderOutcome.ProviderUnavailable, "offline"),
            Available("protondb", GameCompatibilityStatus.BroadlyCompatible),
        ]);

        Assert.Equal(GameCompatibilityStatus.BroadlyCompatible, result.Status);
        Assert.Contains(GameCompatibilityWarnings.ProviderUnavailable, result.Warnings);
        Assert.Contains(result.ProviderOutcomes, static outcome => outcome.Provider == "anti-cheat" && outcome.Outcome == GameCompatibilityProviderOutcome.ProviderUnavailable);
    }

    [Fact]
    public void Combine_AllProvidersUnavailableReturnsUnknownWithTechnicalWarning()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            GameCompatibilityProviderResult.Failed("a", GameCompatibilityProviderOutcome.ProviderUnavailable, "offline"),
            GameCompatibilityProviderResult.Failed("b", GameCompatibilityProviderOutcome.ProviderUnavailable, "offline"),
        ]);

        Assert.Equal(GameCompatibilityStatus.Unknown, result.Status);
        Assert.Empty(result.Evidence);
        Assert.Contains(GameCompatibilityWarnings.ProviderUnavailable, result.Warnings);
        Assert.Contains(GameCompatibilityWarnings.AllProvidersUnavailable, result.Warnings);
    }

    [Fact]
    public void Combine_RateLimitedAndMalformedResponseEmitAllProvidersUnavailableAndSpecificWarnings()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            GameCompatibilityProviderResult.Failed("a", GameCompatibilityProviderOutcome.RateLimited, "too many requests"),
            GameCompatibilityProviderResult.Failed("b", GameCompatibilityProviderOutcome.MalformedResponse, "invalid json"),
        ]);

        Assert.Equal(GameCompatibilityStatus.Unknown, result.Status);
        Assert.Contains(GameCompatibilityWarnings.RateLimited, result.Warnings);
        Assert.Contains(GameCompatibilityWarnings.MalformedResponse, result.Warnings);
        Assert.Contains(GameCompatibilityWarnings.AllProvidersUnavailable, result.Warnings);
    }

    [Fact]
    public void Combine_UnavailableProviderAndSuccessfulNoEvidenceDoesNotEmitAllProvidersUnavailable()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            GameCompatibilityProviderResult.Failed("a", GameCompatibilityProviderOutcome.ProviderUnavailable, "offline"),
            GameCompatibilityProviderResult.Success("b", []),
        ]);

        Assert.Equal(GameCompatibilityStatus.Unknown, result.Status);
        Assert.Contains(GameCompatibilityWarnings.ProviderUnavailable, result.Warnings);
        Assert.Contains(GameCompatibilityWarnings.AppUnknownToProvider, result.Warnings);
        Assert.DoesNotContain(GameCompatibilityWarnings.AllProvidersUnavailable, result.Warnings);
    }

    [Fact]
    public void Combine_AllProvidersSuccessfullyReturnNoEvidenceReturnsUnknownWithoutFailureWarning()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            GameCompatibilityProviderResult.Success("a", []),
            GameCompatibilityProviderResult.Success("b", []),
        ]);

        Assert.Equal(GameCompatibilityStatus.Unknown, result.Status);
        Assert.Empty(result.Evidence);
        Assert.Contains(GameCompatibilityWarnings.AppUnknownToProvider, result.Warnings);
        Assert.DoesNotContain(GameCompatibilityWarnings.ProviderUnavailable, result.Warnings);
        Assert.DoesNotContain(GameCompatibilityWarnings.AllProvidersUnavailable, result.Warnings);
        Assert.All(result.ProviderOutcomes, static outcome => Assert.Equal(GameCompatibilityProviderOutcome.SuccessNoEvidence, outcome.Outcome));
    }

    [Theory]
    [InlineData(GameCompatibilityProviderOutcome.MalformedResponse, GameCompatibilityWarnings.MalformedResponse)]
    [InlineData(GameCompatibilityProviderOutcome.RateLimited, GameCompatibilityWarnings.RateLimited)]
    public void Combine_ProviderFailureTaxonomyIsMachineReadable(GameCompatibilityProviderOutcome outcome, string warning)
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [GameCompatibilityProviderResult.Failed("provider", outcome, "detail")]);

        Assert.Equal(GameCompatibilityStatus.Unknown, result.Status);
        Assert.Contains(warning, result.Warnings);
        Assert.Equal(outcome, Assert.Single(result.ProviderOutcomes).Outcome);
    }


    [Fact]
    public void Combine_RejectsDuplicateProviderResults()
    {
        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(() => GameCompatibilityCombiner.Combine(10, [
            Available("duplicate", GameCompatibilityStatus.BroadlyCompatible),
            Available("duplicate", GameCompatibilityStatus.CompatibleWithLimitations),
        ]));

        Assert.Contains("provider 'duplicate'", exception.Message);
    }

    [Fact]
    public void Combine_OrderingIsDeterministic()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            Available("z-provider", GameCompatibilityStatus.BroadlyCompatible),
            Available("a-provider", GameCompatibilityStatus.BroadlyCompatible),
        ]);

        Assert.Equal(["a-provider", "z-provider"], result.Evidence.Select(static item => item.Provenance.Provider).ToArray());
    }


    [Fact]
    public void Combine_EvidenceOrderingUsesStableTieBreakersBeyondPrimaryFields()
    {
        GameCompatibilityEvidence later = Evidence("same-provider", GameCompatibilityStatus.BroadlyCompatible, sourceReference: "https://example.invalid/b", summary: "b");
        GameCompatibilityEvidence earlier = Evidence("same-provider", GameCompatibilityStatus.BroadlyCompatible, sourceReference: "https://example.invalid/a", summary: "a");

        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [GameCompatibilityProviderResult.Success("same-provider", [later, earlier])]);

        Assert.Equal(["https://example.invalid/a", "https://example.invalid/b"], result.Evidence.Select(static item => item.Provenance.SourceReference).ToArray());
    }

    [Fact]
    public void Combine_ProvenanceIsRetained()
    {
        GameCompatibilityEvidence evidence = Evidence("protondb", GameCompatibilityStatus.BroadlyCompatible);

        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [GameCompatibilityProviderResult.Success("protondb", [evidence])]);

        Assert.Same(evidence, Assert.Single(result.Evidence));
        GameCompatibilityProvenance provenance = result.Evidence[0].Provenance;
        Assert.Equal("protondb", provenance.Provider);
        Assert.Equal("monthly-export", provenance.Source);
        Assert.Equal("https://example.invalid/app/10", provenance.SourceReference);
        Assert.Equal(new DateTimeOffset(2026, 7, 20, 12, 0, 0, TimeSpan.Zero), provenance.RetrievedAt);
        Assert.Equal(new DateTimeOffset(2026, 7, 19, 12, 0, 0, TimeSpan.Zero), provenance.SourceLastUpdatedAt);
        Assert.Equal("2026-07", provenance.DatasetVersion);
        Assert.Equal("steam_app:10", provenance.MatchedIdentifier);
    }

    [Fact]
    public void Combine_StaleCachedEvidenceAddsWarningButRetainsEvidence()
    {
        GameCompatibilityEvidence evidence = Evidence("curated", GameCompatibilityStatus.CompatibleWithLimitations, isStale: true);

        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [GameCompatibilityProviderResult.Success("curated", [evidence])]);

        Assert.Equal(GameCompatibilityStatus.CompatibleWithLimitations, result.Status);
        Assert.Contains(GameCompatibilityWarnings.StaleCachedData, result.Warnings);
        Assert.Same(evidence, Assert.Single(result.Evidence));
    }

    [Fact]
    public void Combine_UnknownIsNotUnsupported()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [Available("curated", GameCompatibilityStatus.Unknown)]);

        Assert.Equal(GameCompatibilityStatus.Unknown, result.Status);
        Assert.NotEqual(GameCompatibilityStatus.Incompatible, result.Status);
    }

    [Fact]
    public void FromSteamApp_RequestContainsOnlySteamAppId()
    {
        SteamAppInventory app = new(10, "Test", 123, true);

        GameCompatibilityRequest request = GameCompatibilityRequest.FromSteamApp(app);

        Assert.Equal(10u, request.SteamAppId);
        Assert.DoesNotContain(request.GetType().GetProperties(), property => property.Name.Contains("Path", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(request.GetType().GetProperties(), property => property.Name.Contains("User", StringComparison.OrdinalIgnoreCase));
    }

    private static GameCompatibilityProviderResult Available(
        string provider,
        GameCompatibilityStatus status,
        GameCompatibilityEvidenceScope scope = GameCompatibilityEvidenceScope.General,
        GameCompatibilityConfidence confidence = GameCompatibilityConfidence.High) =>
        GameCompatibilityProviderResult.Success(provider, [Evidence(provider, status, scope, confidence)]);

    private static GameCompatibilityEvidence Evidence(
        string provider,
        GameCompatibilityStatus status,
        GameCompatibilityEvidenceScope scope = GameCompatibilityEvidenceScope.General,
        GameCompatibilityConfidence confidence = GameCompatibilityConfidence.High,
        bool isStale = false,
        string sourceReference = "https://example.invalid/app/10",
        string summary = "synthetic evidence") => new(
        status,
        scope,
        new GameCompatibilityProvenance(
            provider,
            "monthly-export",
            sourceReference,
            new DateTimeOffset(2026, 7, 20, 12, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 7, 19, 12, 0, 0, TimeSpan.Zero),
            "2026-07",
            confidence,
            "steam_app:10"),
        summary,
        status.ToString(),
        "{ synthetic: true }",
        isStale);
}
