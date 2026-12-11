# LinDoes application and live-probe QA

Review date: 2026-12-09 (Japan). Source snapshot: `401e24e12bfc13cd709c231b0e0d8f931d0f7213`, repository `CKORTE-Debug/LinDoes`.

This is a read-only assessment of the Windows assistant, shared C# layers, Linux live probe, data catalogs, and their tests. No tracked source was changed, no remote action was taken, and no Windows system operation was attempted. OS image, open PR, and delivery QA are covered by the other review workstreams.

## Assessment

The project has a sound, unusually explicit compatibility-reporting foundation. The typed Core/Application/WPF separation, distinct unknown and unavailable states, source provenance, preservation of previous reports after failures, and local-only operation should be retained. The assistant already implements the four intended pages and report export; rebuilding those components would waste completed work.

The largest gap is useful evidence. Both production catalogs contain zero records. The shipped assistant therefore has functioning scanners and compatibility machinery but cannot currently supply positive or negative catalog answers for real games or hardware. This is an honest data gap rather than a defect in the matcher. The documentation's description of an intentionally small catalog should say *empty* at this snapshot. Treat the recorded M1 “code complete” status as a statement about the delivered software slice, not proof of finished migration advice or completed owner validation.

There are also two reproducible current defects to fix in small follow-ups: non-atomic Games publication and inconsistent handling of hostile display names. The live probe's model-level deduplication is an intentional first-slice limitation, but needs a richer comparison contract before it can support dependable per-device migration claims.

## Verification actually performed

A .NET SDK was absent initially. SDK 10.0.405 was downloaded to scratch from Microsoft's official distribution and its SHA-512 matched Microsoft's release metadata before extraction. No host-wide installation or privilege change was made.

| Local suite | Passed | Failed | Skipped |
| --- | ---: | ---: | ---: |
| Core | 295 | 0 | 0 |
| Application and view models | 119 | 0 | 0 |
| CLI | 61 | 0 | 0 |
| Live probe | 26 | 0 | 0 |
| Total | 501 | 0 | 0 |

The first builds of the latter three suites failed because this container denies MSBuild worker named-pipe sockets. Re-running with a single build node and build servers disabled succeeded. That initial environment failure is not an application regression. Captured TRX files are in `evidence/test-results/`; the aggregate result and environment notes are in `evidence/application-test-summary.json`.

Existing emitted compiler/analyzer warnings: 17 CA1416 platform API annotations in the Windows readiness code and one CS8631 nullable assertion warning in a Core test. The test runner additionally reported its missing `VSTEST_ARTIFACTS_DIRECTORY` fallback. Do not claim the build is warning-free.

The live probe also ran read-only against this Linux container. It read the kernel, returned schema version 1, and correctly warned that PCI and USB sources were unavailable. The container exposes no physical network/audio/graphics devices. This smoke proves degraded behavior in this environment, not live-USB hardware compatibility.

Windows native integration tests, WPF execution, Narrator, contrast, mixed DPI, and physical Windows/Linux hardware were not executed locally. The root review separately checks GitHub's Windows evidence. The manual checklist remains a distinct release gate.

An independent console harness references the unmodified repository and uses synthetic data only. It compiled successfully and reproduced the findings described below. Source and exact output: `reproductions/application/Program.cs`, `reproductions/application/RegressionHarness.csproj`, and `evidence/application-reproduced-findings.json`.

## Findings

### A-01 — P1 product gap: production compatibility catalogs are empty

**Status: verified from source.**

Evidence:

- `data/hardware-compatibility/catalog.json:1-4`: `devices: []`.
- `data/game-compatibility/catalog.json:1-5`: `records: []`, dataset version `2026.07.20-empty`.
- `src/LinDoes.MigrationAssistant.Application/GameCompatibilityReportService.cs:23-25`: default service uses only the bundled offline provider.
- `src/LinDoes.MigrationAssistant.Application/HardwareCompatibilityReportService.cs:37-48`: default hardware matcher loads only the bundled hardware catalog.

Impact: every detected game lacks compatibility evidence; every detected hardware device lacks a catalog match. Windows readiness observations and Linux driver recognition remain useful, but the question “will my important games and capabilities work?” is mostly unanswered.

Fix: define a small supported launch target, curate evidence for that target, keep everything outside it unknown, and publish exact evidence dates/scopes/limitations. Do not fill catalogs with guesses or derive full support from a bound driver. Start with the owner's actual device IDs, important Steam App IDs, and the devices in the real hardware matrix; obtain those through existing explicit local exports or owner-supplied reports. A default dataset must not secretly include private owner inventory.

Acceptance: the shipped dataset answers a named set of target games and hardware capabilities with traceable evidence; unrelated identifiers remain unknown; stale, conflicting, offline, and missing data preserve their current semantics. Record the source usage/redistribution basis before integrating any external dataset. A raw entry-count threshold alone would incentivize shallow data and is insufficient.

### A-02 — P2 current defect: Games publishes inconsistent report state to observers

**Status: reproduced against the unchanged code.**

Evidence:

- `src/LinDoes.MigrationAssistant.Application/GamesPageViewModel.cs:68-72`: publish precedes updated timestamp and completion state.
- `.../GamesPageViewModel.cs:112-120`: each property setter notifies immediately; Games changes before Highlights, Notices, InventoryState, and Coverage.
- `src/LinDoes.MigrationAssistant.Application/OverviewPageViewModel.cs:128-138`: Overview recomposes on every property notification.
- Existing `GamesPageViewModelTests.Refresh_KeepsPreviousReportUntilAtomicReplacement` checks before/after the await, not consistency inside each notification.

Reproduction: first report contains Steam App 10 marked Critical; replacement contains only App 20. The `Games` notification sees `CurrentGames=[20]`, `CurrentHighlights=[10]`, `IsScanning=true`, and `ShowingPreviousReport=true`. Thus subscribers receive a new list labeled as the previous report with an attention item for a removed game. This proves an observer consistency defect; it does not claim that a human necessarily sees a rendered flicker.

Fix: assign every projection field, session, timestamp, and completed lifecycle backing field before raising any success notification. Reuse the already-correct pattern in Hardware and Readiness. Importance changes should atomically replace their whole projection without changing scan timestamps. No new state-management framework is needed.

Acceptance: on every success notification, games/highlights/notices/coverage/timestamp/lifecycle describe the same completed report; failed refresh preserves the exact previous snapshot; importance transfer still applies only to surviving App IDs; no duplicate scans or source calls are introduced.

### A-03 — P2 privacy robustness defect: safe presentation omits the display-name boundary

**Status: reproduced with deliberately synthetic hostile names. No observed real-user leak or automatic upload is claimed.**

Evidence:

- `src/LinDoes.MigrationAssistant.Core/WindowsSteamInventoryProvider.cs:259-263`: manifest names are only trimmed.
- `src/LinDoes.MigrationAssistant.Application/GamesPageViewModel.cs:162-171,206-208`: the raw name enters visible text, automation labels, and highlights.
- `src/LinDoes.LiveProbe/LiveComparison.cs:69,126`: imported hardware description enters the comparison report after trimming and Markdown escaping.
- `src/LinDoes.MigrationAssistant.Application/ReportExportComposer.cs:50-90`: escaping controls Markdown structure; it does not redact private content.

Reproduction: the synthetic title/description `C:\Users\AuditPrivateIdentity\private-note.txt` remains in the Games UI, the exported migration Markdown, and the live-comparison Markdown. In contrast, the Windows hardware presentation already uses a privacy-safe projection for device descriptions.

Fix: define a shared public-display projection for names before they enter views, accessibility labels, highlights, or exports. Use a safe fallback such as `Steam app 123` or a normalized PCI/USB label when a name resembles a local path or contains disallowed control content. Preserve legitimate Japanese and other Unicode titles. Do not copy the existing blanket provider-text blacklist unchanged: words such as “Cookie” or “Account” can be legitimate game titles. Source/provider text and public display names need field-appropriate policies.

Acceptance: hostile Windows/UNC/POSIX paths and multiline/control strings do not reveal synthetic markers through any ordinary or expanded UI, automation name, or export; normal localized names remain readable. Markdown escaping still applies after safe projection. Existing local diagnostic/raw CLI contracts must remain explicitly separate from the shareable presentation contract.

### A-04 — P2 scope limitation: live comparison reports one optimistic result per model

**Status: reproduced; intentional first-slice simplification under ADR 0005, not a regression against that accepted slice.**

Evidence: `src/LinDoes.LiveProbe/LiveComparison.cs:40-63` groups Linux devices and deduplicates Windows devices using only bus/vendor/product. It selects the first non-null driver among all matching Linux devices. PCI subsystem IDs are collected by both sides but omitted from this comparison key. The existing test `ComparisonClassifiesDeduplicatesAndSkipsUnidentifiedDevices` explicitly expects model deduplication.

Reproduction: Windows has Adapter A and Adapter B with the same vendor/product but different subsystem device IDs; Linux sees only B with a driver. The output contains one row named Adapter A marked `driver_bound` using B's driver. Counts represent model groups, not physical devices. Identical peripherals and multi-adapter PCs can therefore lose a missing/driverless device in the roll-up.

Before M4.6/M3: retain subsystem specificity for PCI; separate model identity from device observation; preserve multiplicity; report ambiguous groups or per-group counts when a privacy-safe cross-OS physical match cannot be established. Do not collect serial numbers merely to force a match. A generic model match can remain useful if clearly labeled as such.

Acceptance: different PCI subsystems do not borrow each other's positive result; multiple same-model observations keep their counts and driver states; missing/unavailable buses remain distinct from observed absence; device unplugging and composite USB interfaces are covered; no row upgrades recognition to full functionality.

### A-05 — P2 scaling issue: offline catalog is re-read and validated once per game

**Status: source verified and reproduced by an instrumented catalog-stream factory.**

Evidence:

- `src/LinDoes.MigrationAssistant.Application/GameCompatibilityReportService.cs:37-41`: one provider lookup per App ID.
- `src/LinDoes.MigrationAssistant.Core/GameCompatibilityCatalog.cs:240-246`: each lookup opens, deserializes, validates, and linearly searches the entire catalog.

Reproduction: six game lookups open the catalog six times. This is inexpensive with an empty file, but becomes avoidable work when the dataset is populated. No elapsed-time performance regression is claimed.

Fix: load and validate one immutable catalog snapshot per scan, index records by App ID, and reuse it for all lookups in that scan. Explicit refresh should obtain a new snapshot so the fix does not create permanent stale caching. Preserve current missing/malformed source outcomes and per-evidence freshness checks.

Acceptance: N games cause one catalog load per scan; a second explicit scan observes an updated dataset; missing and malformed catalogs retain provider-state semantics; catalogs cannot change halfway through a report; importance-only edits cause no file or provider calls.

## Additional bounded improvements, not reproduced production failures

1. **Import budgets and a dedicated profile contract.** `LiveProbeCli.cs:19,32,55-64` reads an unrestricted file into a string and checks only a few null collection cases. The M1.5 profile should be a versioned allowlist DTO, with bounded bytes, collection sizes, string lengths, identifier formats, and unknown-version behavior. Do not turn raw `HardwareInventory`—which includes PnP instance IDs and source IDs—into a migration profile by serializing it wholesale. Keep the current raw diagnostic comparison backward compatible until a deliberate schema transition is agreed.
2. **Malformed Steam metadata budget.** `FocusedValveDataParser.cs:20-44` recursively parses without a depth limit; Steam metadata is read wholly at `WindowsSteamInventoryProvider.cs:119,196`. Add sane byte/depth/item limits and return the existing incomplete-inventory state when exceeded. Do not stress the current process with a deliberately stack-exhausting fixture; exercise limits once implemented.
3. **Observation failure distinct from absence.** `Sysfs.cs:30-44` converts inaccessible directory listing to an empty collection, and `LinuxProbe.cs` subsystem counts do not include source availability. Extend observation metadata before the richer “what works” report so zero and unreadable remain distinguishable. The existing bus warnings should survive into comparison decisions.
4. **Native-call responsiveness investigation.** Storage and BitLocker use synchronous native/WMI operations inside the serialized coordinator. The UI stays off the scanning thread, which is good, but a hung provider can hold the shared gate. First measure actual operations on Windows and set supported native query deadlines; do not fake cancellation by abandoning a still-running scanner and freeing the gate. A process boundary would be justified only if native timeouts cannot meet a defined user-facing latency target.
5. **Packaging for real users.** Current Windows instructions require an SDK and repository checkout; the .NET workflow publishes a Linux probe artifact, not a user-oriented Windows assistant release. A versioned, documented, verified Windows binary is needed for the claimed migration workflow. Add packaging after correctness gates, with reproducible version metadata and a clear upgrade path.

## What is already good and should survive changes

- Domain and application layers do not reference WPF. The Linux probe can reuse portable contracts.
- Hardware matcher uses normalized PCI/USB IDs and prefers exact subsystem catalog entries before generic entries.
- Catalog validation rejects malformed statuses, duplicate matches, and missing required provenance.
- Game compatibility preserves source failures, rate limits, unknown evidence, scoped multiplayer blockers, conflicts, and stale evidence separately.
- Explicit importance is session-only and does not infer private playtime or activity.
- The shared coordinator serializes native scans; previous results remain during refresh; failures do not become false empty success.
- Readiness has explicit empty/unavailable/incomplete states and safe warnings; it is an observation report, not an installation approval.
- The desktop uses virtualized collections, native controls, automation labels, live-region notifications, and high-contrast-aware resources. These are good implementation signals, not substitutes for manual accessibility validation.
- Export composes from typed presentations and escapes Markdown. The narrow name-boundary fix should preserve that architecture.
- The Linux probe avoids serials, MAC addresses, hostnames, writes, and networking, and expressly limits a bound driver to recognition.

## Ordered application completion tasks

These are proposed scoped tasks for the root implementation plan; they do not silently supersede M4 as the primary active milestone.

| Order | Proposed task | Files/modules | Required evidence |
| --- | --- | --- | --- |
| 1 | Correct M1 coverage wording and track empty shipped data | README, checklist, canonical status | Source readback names empty datasets and owner-validation state |
| 2 | Fix atomic Games publication | GamesPageViewModel and focused Application tests | Observer-time regression, failure retention, importance transfer |
| 3 | Unify safe public-name projection | Application names, LiveComparison, export tests | Hostile synthetic strings absent everywhere; localized names preserved |
| 4 | Define and populate a bounded sourced launch catalog | Production catalogs, schema/data validation | Reviewed evidence for named target IDs and capabilities; unknown outside scope |
| 5 | Snapshot catalog once per scan | Offline provider and default service composition | Load-count, refresh consistency, missing/malformed tests |
| 6 | Version and bound migration-profile exchange | Dedicated portable profile DTO/parser/plan builder | Unknown version, invalid IDs, oversized input, round-trip, no commands/paths |
| 7 | Improve live observation identity and capability checks | LinuxProbe, LiveComparison, new live UI | Multiplicity/subsystem fixtures, missing source distinction, owner hardware evidence |
| 8 | Produce Windows release artifact and complete manual gates | Packaging, owner checklist evidence | Fresh standard-user Windows run, Narrator/keyboard/contrast/DPI, real Linux live test |

## Coding sequence for atomic publication

1. Move the harness observation into an xUnit regression in the existing Application test project. Capture the state from *every* relevant `PropertyChanged` callback, not just before and after `await`.
2. Add private `AssignProjection` and `NotifyProjection` helpers. The former directly assigns backing fields and emits no notifications. The latter raises the existing names only.
3. In the successful scan path, assign the new session, projection backing fields, completion timestamp, `hasCompletedReport=true`, `scanFailureMessage=null`, and `isScanning=false` before notifications.
4. Notify projection, timestamp, completion, scanning, and derived lifecycle properties only after those assignments.
5. In the failure/finally path, retain all previous report fields; clear busy state and raise the safe error as now. Avoid duplicate success completion notifications.
6. In `SetImportance`, atomically assign the new projection then notify; do not change the completion time or start a scan.
7. Run Application tests and the Windows WPF smoke. Verify old attention items cannot appear alongside a replacement game list. Keep the PR scoped to this defect.

Illustrative helper structure (integration template, not an applied patch):

```csharp
private void AssignProjection(GamesPageProjection replacement)
{
    games = replacement.Games;
    highlights = replacement.Highlights;
    notices = replacement.Notices;
    inventoryState = replacement.InventoryState;
    coverage = replacement.Coverage;
}

private void PublishCompleted(
    GameCompatibilityReportSession replacementSession,
    GamesPageProjection replacement,
    DateTimeOffset when)
{
    session = replacementSession;
    AssignProjection(replacement);
    completedAt = when;
    hasCompletedReport = true;
    scanFailureMessage = null;
    isScanning = false;
    NotifyProjection(); // Raise all existing projection property names here.
    OnPropertyChanged(nameof(CompletedAt));
    OnPropertyChanged(nameof(HasCompletedReport));
    OnPropertyChanged(nameof(ScanFailureMessage));
    OnPropertyChanged(nameof(IsScanning));
    NotifyLifecycle();
}
```

## Source navigation

All path/line references above refer to this exact snapshot:

https://github.com/CKORTE-Debug/LinDoes/tree/401e24e12bfc13cd709c231b0e0d8f931d0f7213

High-value sources for the final review:

- https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/data/game-compatibility/catalog.json
- https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/data/hardware-compatibility/catalog.json
- https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/src/LinDoes.MigrationAssistant.Application/GamesPageViewModel.cs
- https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/src/LinDoes.LiveProbe/LiveComparison.cs
- https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/src/LinDoes.MigrationAssistant.Core/GameCompatibilityCatalog.cs
- https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/docs/MANUAL_TEST_CHECKLIST.md

