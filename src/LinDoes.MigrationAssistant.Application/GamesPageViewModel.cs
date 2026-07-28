using System.ComponentModel;
using System.Runtime.CompilerServices;
using LinDoes.MigrationAssistant.Core;

namespace LinDoes.MigrationAssistant.Application;

public sealed class GamesPageViewModel : INotifyPropertyChanged
{
    public const string SessionOnlyExplanation = "Importance choices are kept for this session only. Playtime and activity are not collected.";
    public const string SafeScanFailureMessage = "The scan could not be completed. No new report was published.";

    private readonly IGameCompatibilityReportService reportService;
    private GameCompatibilityReportSession? session;
    private bool isScanning;
    private bool hasCompletedReport;
    private string? scanFailureMessage;
    private DateTimeOffset? completedAt;
    private IReadOnlyList<GameViewModel> games = [];
    private IReadOnlyList<HighlightViewModel> highlights = [];
    private IReadOnlyList<NoticeViewModel> notices = [];
    private GameCompatibilityInventoryState? inventoryState;
    private GameCompatibilityCoverage? coverage;

    public GamesPageViewModel(IGameCompatibilityReportService reportService) =>
        this.reportService = reportService ?? throw new ArgumentNullException(nameof(reportService));

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsScanning { get => isScanning; private set => Set(ref isScanning, value); }
    public bool CanScan => !IsScanning;
    public bool HasCompletedReport { get => hasCompletedReport; private set => Set(ref hasCompletedReport, value); }
    public bool ShowingPreviousReport => IsScanning && HasCompletedReport;
    public string? ScanFailureMessage { get => scanFailureMessage; private set => Set(ref scanFailureMessage, value); }
    public DateTimeOffset? CompletedAt { get => completedAt; private set => Set(ref completedAt, value); }
    public string ScanStatusText => IsScanning
        ? HasCompletedReport ? $"Scanning. Previous scan from {CompletedAt:yyyy-MM-dd HH:mm:ss zzz} remains visible." : "Scanning local Steam libraries and the bundled compatibility catalog."
        : ScanFailureMessage ?? (HasCompletedReport ? $"Scan completed {CompletedAt:yyyy-MM-dd HH:mm:ss zzz}." : "Waiting to scan.");
    public string ImportanceExplanation => SessionOnlyExplanation;
    public IReadOnlyList<GameImportance> ImportanceChoices { get; } = [GameImportance.Unspecified, GameImportance.Important, GameImportance.Critical];
    public IReadOnlyList<GameViewModel> Games { get => games; private set => Set(ref games, value); }
    public IReadOnlyList<HighlightViewModel> Highlights { get => highlights; private set => Set(ref highlights, value); }
    public IReadOnlyList<NoticeViewModel> Notices { get => notices; private set => Set(ref notices, value); }
    public GameCompatibilityInventoryState? InventoryState { get => inventoryState; private set => Set(ref inventoryState, value); }
    public GameCompatibilityCoverage? Coverage { get => coverage; private set => Set(ref coverage, value); }
    public string InventoryStateText => InventoryState is null ? "No report yet" : UiText.InventoryState(InventoryState.Value);
    public string CoverageText => Coverage is null ? "Not evaluated" : UiText.Coverage(Coverage.Value);

    public async Task<bool> ScanAsync()
    {
        if (IsScanning) return false;
        IsScanning = true;
        ScanFailureMessage = null;
        NotifyLifecycle();
        try
        {
            GameCompatibilityReportSession newSession = await Task.Run(reportService.StartSession);
            session = newSession;
            Publish(newSession.Current);
            CompletedAt = DateTimeOffset.Now;
            HasCompletedReport = true;
            return true;
        }
        catch (Exception)
        {
            ScanFailureMessage = SafeScanFailureMessage;
            return false;
        }
        finally
        {
            IsScanning = false;
            NotifyLifecycle();
        }
    }

    public void SetImportance(uint steamAppId, GameImportance importance)
    {
        GameCompatibilityReportSession activeSession = session ?? throw new InvalidOperationException("A completed report is required before changing importance.");
        Publish(activeSession.SetImportance(steamAppId, importance));
    }

    private void Publish(GameCompatibilityReportSnapshot snapshot)
    {
        Dictionary<uint, GameCompatibilityPresentationGame> presentationById = snapshot.Presentation.Games.ToDictionary(static game => game.SteamAppId);
        Games = snapshot.Report.Games
            .OrderBy(static game => game.OverallRank)
            .ThenBy(static game => game.SteamAppId)
            .Select(game => GameViewModel.Create(game, presentationById[game.SteamAppId]))
            .ToArray();
        Highlights = snapshot.Report.Highlights.Select(HighlightViewModel.Create).ToArray();
        Notices = snapshot.Presentation.Notices.Select(NoticeViewModel.Create).ToArray();
        InventoryState = snapshot.Presentation.InventoryState;
        Coverage = snapshot.Presentation.Coverage;
        OnPropertyChanged(nameof(InventoryStateText));
        OnPropertyChanged(nameof(CoverageText));
    }

    private void NotifyLifecycle()
    {
        OnPropertyChanged(nameof(CanScan));
        OnPropertyChanged(nameof(ShowingPreviousReport));
        OnPropertyChanged(nameof(ScanStatusText));
    }

    private void Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        OnPropertyChanged(propertyName);
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed record GameViewModel(
    uint SteamAppId,
    string Name,
    GameImportance Importance,
    int OverallRank,
    string CompatibilityText,
    string SourceHealthText,
    string StaleText,
    IReadOnlyList<NoticeViewModel> Notices,
    IReadOnlyList<ProviderOutcomeViewModel> ProviderOutcomes,
    IReadOnlyList<EvidenceViewModel> Evidence)
{
    internal static GameViewModel Create(GameCompatibilityReportRow row, GameCompatibilityPresentationGame presentation) => new(
        row.SteamAppId,
        string.IsNullOrWhiteSpace(row.Name) ? "Unknown title" : row.Name,
        row.UserImportance,
        row.OverallRank,
        UiText.Compatibility(presentation.CompatibilityStatus),
        UiText.Knowledge(presentation.KnowledgeState),
        presentation.HasStaleEvidence ? "Stale evidence — still usable" : "Current evidence",
        presentation.Notices.Select(NoticeViewModel.Create).ToArray(),
        row.ProviderOutcomes.Select(static outcome => new ProviderOutcomeViewModel(PrivacySafeText.Normalize(outcome.Provider), UiText.ProviderOutcome(outcome.Outcome))).ToArray(),
        row.Evidence.Select(EvidenceViewModel.Create).ToArray());
}

public sealed record ProviderOutcomeViewModel(string Provider, string Outcome);

public sealed record EvidenceViewModel(
    string Provider,
    string Source,
    string Confidence,
    string MatchedIdentifier,
    string? DatasetVersion,
    string? RetrievedAt,
    string? SourceUpdatedAt,
    string StaleState)
{
    internal static EvidenceViewModel Create(GameCompatibilityEvidence evidence) => new(
        PrivacySafeText.Normalize(evidence.Provenance.Provider),
        PrivacySafeText.Normalize(evidence.Provenance.Source),
        evidence.Provenance.Confidence.ToString(),
        PrivacySafeText.Normalize(evidence.Provenance.MatchedIdentifier),
        PrivacySafeText.NormalizeNullable(evidence.Provenance.DatasetVersion),
        evidence.Provenance.RetrievedAt?.ToString("u"),
        evidence.Provenance.SourceLastUpdatedAt?.ToString("u"),
        evidence.IsStale ? "Stale evidence — still usable" : "Current evidence");
}

public sealed record HighlightViewModel(uint SteamAppId, string Name, string Importance, string Kind, string Compatibility)
{
    internal static HighlightViewModel Create(GameCompatibilityHighlight highlight) => new(
        highlight.SteamAppId,
        string.IsNullOrWhiteSpace(highlight.Name) ? "Unknown title" : highlight.Name,
        highlight.UserImportance.ToString(),
        UiText.Highlight(highlight.Kind),
        UiText.Compatibility(highlight.CompatibilityStatus));
}

public sealed record NoticeViewModel(string Code, string Severity, string Message)
{
    public static NoticeViewModel Create(GameCompatibilityPresentationNotice notice) => new(
        notice.Code,
        notice.Severity.ToString(),
        UiText.Notice(notice.Code));
}

internal static class UiText
{
    public static string Compatibility(GameCompatibilityStatus status) => status switch
    {
        GameCompatibilityStatus.BroadlyCompatible => "Broadly compatible",
        GameCompatibilityStatus.CompatibleWithLimitations => "Compatible with limitations",
        GameCompatibilityStatus.Unknown => "Unknown — not an incompatibility claim",
        GameCompatibilityStatus.Incompatible => "Incompatible",
        GameCompatibilityStatus.MultiplayerBlocked => "Multiplayer blocked",
        GameCompatibilityStatus.ConflictingEvidence => "Conflicting evidence",
        _ => $"Unknown compatibility state ({status})"
    };

    public static string Knowledge(GameCompatibilityKnowledgeState state) => state switch
    {
        GameCompatibilityKnowledgeState.Known => "Known evidence",
        GameCompatibilityKnowledgeState.InconclusiveEvidence => "Inconclusive evidence",
        GameCompatibilityKnowledgeState.NoEvidence => "No evidence",
        GameCompatibilityKnowledgeState.NotEvaluated => "Not evaluated",
        GameCompatibilityKnowledgeState.SourcesUnavailable => "Sources unavailable",
        GameCompatibilityKnowledgeState.SourcesDegraded => "Sources degraded",
        _ => $"Additional source state ({state})"
    };

    public static string ProviderOutcome(GameCompatibilityProviderOutcome outcome) => outcome switch
    {
        GameCompatibilityProviderOutcome.SuccessWithEvidence => "Evidence available",
        GameCompatibilityProviderOutcome.SuccessNoEvidence => "Source responded with no evidence",
        GameCompatibilityProviderOutcome.ProviderUnavailable => "Provider unavailable",
        GameCompatibilityProviderOutcome.MalformedResponse => "Malformed response",
        GameCompatibilityProviderOutcome.RateLimited => "Rate limited",
        _ => $"Additional provider outcome ({outcome})"
    };

    public static string Notice(string code) => code switch
    {
        GameCompatibilityPresentationNoticeCodes.SteamNotDetected => "Steam was not detected.",
        GameCompatibilityPresentationNoticeCodes.NoGamesReported => "Steam reported no games.",
        GameCompatibilityPresentationNoticeCodes.InventoryIncomplete => "The local Steam inventory is incomplete.",
        GameCompatibilityPresentationNoticeCodes.CompatibilityNotEvaluated => "Compatibility was not evaluated.",
        GameCompatibilityPresentationNoticeCodes.NoCompatibilityEvidence => "No compatibility evidence was found.",
        GameCompatibilityPresentationNoticeCodes.SourcesUnavailable => "Compatibility sources are unavailable.",
        GameCompatibilityPresentationNoticeCodes.SourcesDegraded => "Compatibility sources are degraded.",
        GameCompatibilityPresentationNoticeCodes.ProviderUnavailable => "A compatibility provider is unavailable.",
        GameCompatibilityPresentationNoticeCodes.MalformedResponse => "A provider returned a malformed response.",
        GameCompatibilityPresentationNoticeCodes.RateLimited => "A provider is rate limited; network-offline state is not inferred.",
        GameCompatibilityPresentationNoticeCodes.StaleEvidence => "Some evidence is stale but remains usable.",
        _ => $"Additional data warning ({code})"
    };

    public static string InventoryState(GameCompatibilityInventoryState state) => state switch
    {
        GameCompatibilityInventoryState.Available => "Steam games available",
        GameCompatibilityInventoryState.SteamNotDetected => "Steam not detected",
        GameCompatibilityInventoryState.NoGamesReported => "No games reported",
        GameCompatibilityInventoryState.Incomplete => "Steam inventory incomplete",
        _ => $"Additional inventory state ({state})"
    };

    public static string Coverage(GameCompatibilityCoverage coverage) => coverage switch
    {
        GameCompatibilityCoverage.NotApplicable => "Compatibility coverage not applicable",
        GameCompatibilityCoverage.None => "No compatibility evidence",
        GameCompatibilityCoverage.Partial => "Partial compatibility coverage",
        GameCompatibilityCoverage.Complete => "Complete catalog coverage for reported games",
        _ => $"Additional coverage state ({coverage})"
    };

    public static string Highlight(GameCompatibilityHighlightKind kind) => kind switch
    {
        GameCompatibilityHighlightKind.KnownBlocker => "Known blocker",
        GameCompatibilityHighlightKind.MultiplayerOrAntiCheatBlocker => "Multiplayer or anti-cheat blocker",
        GameCompatibilityHighlightKind.CompatibleWithLimitations => "Important limitation",
        GameCompatibilityHighlightKind.ConflictingEvidence => "Conflicting evidence needs attention",
        GameCompatibilityHighlightKind.UnknownOrInsufficientEvidence => "Unknown or insufficient evidence",
        _ => $"Additional attention item ({kind})"
    };
}

internal static class PrivacySafeText
{
    private static readonly string[] SensitiveMarkers = ["username", "account", "credential", "cookie", "token", "\\users\\", "/home/"];

    public static string Normalize(string value) => IsSafe(value) ? value : "Unavailable";
    public static string? NormalizeNullable(string? value) => value is null ? null : Normalize(value);

    private static bool IsSafe(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 200 || value.Contains('\n') || value.Contains('\r')) return false;
        if (value.Contains('\\') || value.Contains('/')) return false;
        return !SensitiveMarkers.Any(marker => value.Contains(marker, StringComparison.OrdinalIgnoreCase));
    }
}
