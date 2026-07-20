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
    }

    [Fact]
    public void Combine_OnePositiveResultIsBroadlyCompatible()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [Available("protondb", GameCompatibilityStatus.BroadlyCompatible)]);

        Assert.Equal(GameCompatibilityStatus.BroadlyCompatible, result.Status);
    }

    [Fact]
    public void Combine_OneBlockerIsIncompatible()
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
    public void Combine_ConflictingProvidersPreserveDisagreement()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            Available("protondb", GameCompatibilityStatus.BroadlyCompatible),
            Available("anti-cheat", GameCompatibilityStatus.Incompatible),
        ]);

        Assert.Equal(GameCompatibilityStatus.ConflictingEvidence, result.Status);
        Assert.Equal(2, result.Evidence.Count);
    }

    [Fact]
    public void Combine_MultiplayerBlockerConflictsWithPositiveEvidence()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            Available("protondb", GameCompatibilityStatus.BroadlyCompatible),
            Available("anti-cheat", GameCompatibilityStatus.MultiplayerBlocked),
        ]);

        Assert.Equal(GameCompatibilityStatus.ConflictingEvidence, result.Status);
    }

    [Fact]
    public void Combine_OneUnavailableProviderAndOneValidProviderUsesValidEvidence()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            GameCompatibilityProviderResult.Unavailable("anti-cheat", "offline"),
            Available("protondb", GameCompatibilityStatus.BroadlyCompatible),
        ]);

        Assert.Equal(GameCompatibilityStatus.BroadlyCompatible, result.Status);
        Assert.Equal(["anti-cheat"], result.UnavailableProviders);
    }

    [Fact]
    public void Combine_AllProvidersUnavailableReturnsUnknown()
    {
        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [
            GameCompatibilityProviderResult.Unavailable("a", "offline"),
            GameCompatibilityProviderResult.Unavailable("b", "offline"),
        ]);

        Assert.Equal(GameCompatibilityStatus.Unknown, result.Status);
        Assert.Empty(result.Evidence);
        Assert.Equal(["a", "b"], result.UnavailableProviders);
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
    public void Combine_ProvenanceIsRetained()
    {
        GameCompatibilityEvidence evidence = Evidence("protondb", GameCompatibilityStatus.BroadlyCompatible);

        GameCompatibilityResult result = GameCompatibilityCombiner.Combine(10, [GameCompatibilityProviderResult.AvailableResult("protondb", [evidence])]);

        Assert.Same(evidence, Assert.Single(result.Evidence));
        Assert.Equal("steam_app:10", result.Evidence[0].Provenance.MatchedIdentifier);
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

    private static GameCompatibilityProviderResult Available(string provider, GameCompatibilityStatus status) =>
        GameCompatibilityProviderResult.AvailableResult(provider, [Evidence(provider, status)]);

    private static GameCompatibilityEvidence Evidence(string provider, GameCompatibilityStatus status) => new(
        status,
        new GameCompatibilityProvenance(provider, "synthetic-test", new DateOnly(2026, 7, 20), GameCompatibilityConfidence.High, "steam_app:10"),
        "synthetic evidence",
        status.ToString(),
        "{ synthetic: true }");
}
