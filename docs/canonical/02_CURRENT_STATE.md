# LinDoes Current State

Snapshot verified: 2026-11-30T12:40:00+09:00  
Repository: `CKORTE-Debug/LinDoes`  
Visibility: private  
Default branch: `main`

## Current goal

Finish M1, the read-only Windows Migration & Compatibility Assistant, through small production vertical slices without beginning later destructive or distro-image milestones.

## Live repository state

- `main` ends at merge commit `717b4a8131884acd6b43be40d6c9405defc57d74` (PR #41).
- PR #36 (Games page, Issue #35), PR #38 (Hardware page, Issue #37, merge `830fcaa09eb82494ac3ad8d116a5d07c6e42599a`), and PR #41 (Windows Readiness page, Issue #39) are merged.
- Issues #35, #37, and #39 are closed as completed.
- PR #40 (first Codex attempt at Issue #39) is closed unmerged; its commit is included in PR #41.
- PR #42 was a temporary CI baseline check on unchanged `main`; closed unmerged.
- Issue #43, **M1: implement typed Overview / migration summary and functional WPF Overview page**, is the current open product issue.
- PR #5 remains open but is stale, non-mergeable, and superseded. Do not merge.

## Delivered capabilities

M1 currently includes:

- present Windows PnP enumeration through SetupAPI;
- normalized PCI/USB identifiers, including PCI subsystem identity where available;
- a local hardware compatibility catalog/schema and deterministic matcher;
- read-only CPU, physical-memory, and DXGI GPU inventory;
- read-only firmware, Secure Boot, storage-layout, partition, and BitLocker readiness inventory;
- focused Windows-native provider integration tests and separated CI stages;
- privacy-safe local Steam installation/library/app-manifest inventory;
- source-neutral game compatibility models and deterministic combiner;
- bundled curated offline game compatibility catalog/provider;
- privacy-safe importance/activity ranking model;
- typed compatibility report composition and presentation semantics;
- read-only `--game-report` CLI;
- accepted WPF/.NET 10 M1 desktop UI architecture;
- framework-neutral Application layer with a shared `ReportScanCoordinator`;
- three functional WPF pages: Games, Hardware, Windows Readiness.

Current CLI modes:

```text
no arguments
--system-info
--readiness
--steam
--game-report
```

## Current active task

Issue #43: the Overview / migration summary page, composed only from the published typed state of the three existing page view models. See `13_ACTIVE_TASK.md`.

## Current M1 backlog

```text
[ ] WPF Overview / migration summary page.  (Issue #43)
[ ] Compatibility report UI.
[ ] Exportable privacy-safe report.
[ ] Offline/error handling.
```

## Current known limitations

- Bundled hardware and game compatibility catalogs are intentionally conservative. No match/no evidence must remain honest `unknown`.
- Hosted CI is not evidence for Narrator, real high contrast, 100/150/200% scaling, mixed-monitor DPI, or full keyboard UX. None of these have been verified interactively for any WPF page (OQ-007).
- No production installer, partition manager, boot repair, driver manager, Hardware Center, live USB, distro image, or Linux-removal feature exists.
- M1 has no playtime/activity collection, Steam authentication, live compatibility networking, persisted importance, export workflow, telemetry, elevation, or system-changing action.
- Pre-existing analyzer warnings remain (CA1416 in Core readiness sources, xUnit1051 in HardwarePageViewModelTests, xUnit3003 in WindowsNative tests, CS8631 in Core tests). Track for a separate cleanup PR.

## Immediate next steps

1. Implement Issue #43 and map all 31 criteria in its PR.
2. Decide the remaining M1 slices after Overview (export, offline/error handling) and issue them one at a time.
3. Do not revive PR #5.
