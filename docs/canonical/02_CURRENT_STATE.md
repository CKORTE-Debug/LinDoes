# LinDoes Current State

Snapshot verified: 2026-08-07T21:30:56+09:00  
Repository: `CKORTE-Debug/LinDoes`  
Visibility: private  
Default branch: `main`

## Current goal

Finish M1, the read-only Windows Migration & Compatibility Assistant, through small production vertical slices without beginning later destructive or distro-image milestones.

## Live repository state

- `main` currently ends at merge commit `2eacdbb8396c6e5b227653a21bb5e61d47ec2786`.
- PR #36, **“M1: implement WPF application foundation and functional Games compatibility page,”** is merged.
- Issue #35 is closed as completed.
- Issue #37, **“M1: implement typed Hardware report pipeline and functional WPF Hardware compatibility page,”** is the current open product issue.
- No implementation PR for Issue #37 was found in the live state checked at `2026-08-07T21:30:56+09:00`.
- PR #5 remains open but is stale, non-mergeable, and superseded. It is not current work and must not be merged as Issue #4's implementation.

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
- a framework-neutral Application layer, typed game report session, WPF shell, and functional Games compatibility page.

Current CLI modes:

```text
no arguments
--system-info
--readiness
--steam
--game-report
```

## Current active task

Issue #37 requires the second production graphical vertical slice:

```text
existing Windows hardware inventory providers
        ↓
Core normalization + compatibility matching/presentation
        ↓
typed Application-layer Hardware orchestration
        ↓
framework-light Hardware view model
        ↓
functional WPF Hardware compatibility page
```

Important current scope:

- extend the Issue #35 architecture rather than creating a UI-only duplicate;
- expose only working Games and Hardware navigation;
- preserve all six hardware capability statuses exactly;
- keep match state separate from capability status;
- unmatched hardware remains unknown/no-match, never fabricated unsupported;
- use typed, privacy-safe data and provenance;
- virtualize large collections;
- preserve the established scan/refresh/failure lifecycle;
- preserve Games session-only importance and all CLI contracts;
- keep Overview and Windows-readiness graphical pages pending;
- map every acceptance criterion in the current live Issue #37 body in the eventual PR evidence matrix (38 at the last verified snapshot).

The complete live Issue #37 body is authoritative for implementation and review.

See `13_ACTIVE_TASK.md` for the isolated drift-sensitive task snapshot. If it conflicts with live GitHub, refresh the canonical records from GitHub rather than treating the snapshot as current.

## Current M1 backlog

Completed focused items include the WPF foundation and Games page. These broad items remain pending:

```text
[ ] Compatibility report UI.
[ ] Exportable privacy-safe report.
[ ] Offline/error handling.
```

Issue #37 must not mark the broad Compatibility Report UI complete. Overview and Windows-readiness graphical slices still remain after Hardware.

## Current known limitations

- The bundled production hardware and game compatibility catalogs are intentionally conservative and may contain little or no verified coverage. No match/no evidence must remain honest `unknown`.
- PR #36's automated exact-head Windows CI passed, but hosted CI was not authoritative evidence for Narrator, real high-contrast visuals, 100/150/200% scaling, mixed-monitor DPI, or full keyboard UX. Do not retroactively claim those checks occurred.
- No production installer, partition manager, boot repair, driver manager, Hardware Center, live USB, distro image, or Linux-removal feature exists.
- M1 has no playtime/activity collection, Steam authentication, live game compatibility networking, persisted importance, export workflow, telemetry, elevation, or system-changing action.

## Immediate next steps

1. Keep Issue #37 as the next implementation task.
2. Before implementation, read Issue #37 completely and map every criterion in its current live body (38 at the last verified snapshot).
3. When an Issue #37 PR exists, review its current live head against Issue #37, repository governance, cumulative decisions, exact-head CI, and the live PR acceptance matrix.
4. Do not revive PR #5 or treat the older PR #36 review request as current work.
