# LinDoes Decisions and Corrections

## Accepted decisions

### D-001 — General-purpose product, not a gaming-only distro

- Status: `confirmed_current`
- Decision: LinDoes is a general-purpose Linux desktop/distribution. Gaming, workstation use, development, media, emulation, streaming, and ordinary desktop use are equal first-class workloads.
- Source: user Project chat; repository Product Vision and README.

### D-002 — Windows is a supported neighbor

- Status: `confirmed_current`
- Decision: Migration, dual boot, gradual coexistence, recovery, and eventual Linux removal are product concerns. Windows is not treated as an enemy.
- Source: user Project chat; repository Product Vision and Roadmap.

### D-003 — Milestone gates and read-only M1

- Status: `confirmed_current` (gate exception recorded in D-015)
- Decision: One primary active milestone at a time. M1 is strictly read-only and non-elevated. M2–M7 do not become implementation scope merely because they are on the roadmap.
- Source: repository `AGENTS.md`, Roadmap, Security and Safety Policy.

### D-004 — M1 stack and hardware discovery boundary

- Status: `confirmed_current`
- Decision: C#/.NET 10 LTS; SetupAPI and Configuration Manager for primary hardware enumeration; CIM/WMI supplemental only; specialist APIs such as DXGI when a concrete feature needs them; scanner → normalized model → compatibility provider/catalog.
- Source: accepted ADR 0002.

### D-005 — Detection and compatibility knowledge are separate

- Status: `confirmed_current`
- Decision: Detecting a device is not a compatibility claim. Hardware compatibility is capability-level and must preserve provenance.

### D-006 — WPF on .NET 10 for the M1 Windows desktop

- Status: `confirmed_current`
- Decision: WPF is the selected M1 Windows desktop framework. Core and Application remain framework-neutral.
- Source: accepted ADR 0004, merged PR #34.

### D-007 — Typed desktop architecture

- Status: `confirmed_current`
- Decision:

```text
Windows scanners/providers
        ↓
Core
        ↓
typed Application/report orchestration
        ↓
framework-light view models
        ↓
WPF views
```

- Rules: Core and Application do not reference WPF. Desktop does not launch the CLI or parse CLI JSON as an internal API. UI code does not perform scanners, matching, ranking, combination, or provenance policy.

### D-008 — Conservative game compatibility model

- Status: `confirmed_current`
- Decision: Game compatibility has its own six canonical states and remains separate from provider/knowledge health.
- Source: ADR 0003 and merged PRs #22–#30.

### D-009 — Session-only game importance

- Status: `confirmed_current`
- Decision: M1 importance is exactly `Unspecified`, `Important`, or `Critical`, keyed by Steam App ID and held only for the current application session.

### D-010 — Scan lifecycle

- Status: `confirmed_current`
- Decision: Show the shell first, start the scan automatically, run one scan at a time across all pages via the shared `ReportScanCoordinator`, keep previous completed data during refresh, publish replacements atomically, expose no fake cancellation, and retain prior data plus a safe generic error after unexpected failure.

### D-011 — Local-first privacy

- Status: `confirmed_current`
- Decision: Local inventory stays local by default; no automatic uploads or hidden telemetry.

### D-012 — Conservative offline providers first

- Status: `confirmed_current`
- Decision: M1 uses bundled curated offline game and hardware catalogs.

### D-013 — Readiness is observation only

- Status: `confirmed_current`
- Decision: Windows Readiness presents Core firmware/storage/BitLocker facts and warnings with explicit canonical-value mapping. Warnings describe data that could not be fully read; they are not blockers or verdicts. BitLocker protection and conversion are separate facts.
- Source: Issue #39, PR #41.

### D-014 — Overview composition rules

- Status: `confirmed_current`
- Decision: Overview is a pure composition over the three page view models. Attention items are Core game highlights then `unsupported` hardware capabilities only. Readiness warnings, unknown/unmatched hardware, unknown games, and not-scanned/failed sections are coverage items. No percentages, verdicts, or *Everything will work*. Navigation order: Overview, Games, Hardware, Windows Readiness.
- Source: Issue #43 (dev-lead decision, 2026-11-30).

### D-015 — M1 code complete; manual validation deferred to the owner checklist; M2 activated

- Status: `confirmed_current`
- Decision (owner, 2026-11-30): The owner cannot currently run interactive Windows validation. M1 is treated as code complete (four report pages and privacy-safe export merged). Interactive validation and real-machine runs are tracked in `docs/MANUAL_TEST_CHECKLIST.md` and performed when the owner can. M2 becomes the active milestone. Failures found by the checklist are fixed as issues against the milestone they belong to.
- Constraint: The M1 Definition of Done is not edited and is not declared met until the checklist passes.

### D-016 — M2 approach: self-contained read-only probe on stock live sessions

- Status: `confirmed_current`
- Decision: See ADR 0005. No custom live image in M2; `lindoes-live-probe` runs on mainstream live sessions, reads sysfs/procfs/os-release only, and compares against the Windows inventory by normalized identifiers.
- Source: Issue #49.

### D-017 — Destructive milestones stay gated

- Status: `confirmed_current`
- Decision: M5–M7 (installer, boot changes, Linux removal) and any disk, partition, boot, encryption, driver, or firmware mutation remain blocked until the Security and Safety Policy prerequisites exist (virtual-disk fixtures, VM integration tests, interruption scenarios, rollback design, human review). The dev lead will not merge such changes on CI evidence alone.

## Corrections and anti-regression rules

### C-001 — OpenRazer does not enable official Razer THX

- Status: `confirmed_current`
- Correct rule: OpenRazer can support some Linux-controllable Razer device functions, but official Razer THX/Synapse processing is Windows/Synapse-based.

### C-002 — Fedora Atomic / Universal Blue was an early proposal, not a selected distro base

- Status: `confirmed_current`
- Operational rule: Do not present any base image as confirmed current architecture.

### C-003 — PR #5 did not implement Issue #4

- Status: `confirmed_current`
- Current truth: Issue #4 was completed by PR #7. PR #5 remains stale, open, and non-mergeable and must not be merged.

### C-004 — Direct instructions supersede PR-comment-driven review workflow

- Status: `superseded`
- Superseded by C-016. Applied while Codex implemented and ChatGPT reviewed.

### C-005 — The user merges PRs

- Status: `superseded`
- Superseded by C-016 on 2026-11-30. The merge restriction existed because Codex could not merge.

### C-006 — GitHub metadata claims require live verification

- Status: `confirmed_current`
- Operational rule: Never accept a completion summary as proof. Re-fetch the actual live PR head/body/state/check runs.

### C-007 — Passing tests do not prove issue completion

- Status: `confirmed_current`
- Operational rule: Map every acceptance criterion to implementation and evidence.

### C-008 — Hosted CI is not interactive accessibility validation

- Status: `confirmed_current`
- Operational rule: Record Narrator/high-contrast/scaling/mixed-DPI/keyboard checks only when performed interactively; otherwise mark them unverified.

### C-009 — PR #36 review target is historical

- Status: `confirmed_historical`

### C-010 — Issue and PR numbering share one sequence

- Status: `confirmed_current`
- Operational rule: Always label whether a number refers to an issue or PR.

### C-011 — Unknown is not supported or unsupported

- Status: `confirmed_current`
- Operational rule: Preserve compatibility, knowledge, source health, completeness, and freshness as separate dimensions.

### C-012 — Do not guess Windows-specific failures

- Status: `confirmed_current`
- Operational rule: Isolate the failing stage, capture exact error evidence, then make the narrow fix. The CI failure-report workflow (PR #45) posts the failing step to the PR for this purpose.

### C-013 — Canonical Project files are not a hidden Codex dependency

- Status: `confirmed_current`
- Operational rule: Give any implementing agent the authoritative requirements through the repository and complete issue body.

### C-014 — Private-GitHub access failure does not disprove repository state

- Status: `confirmed_current`

### C-015 — Framework/API compatibility does not define LinDoes product support

- Status: `confirmed_current`

### C-016 — Dev-lead agent workflow

- Status: `confirmed_current`
- Decision (owner, 2026-11-30): The Microsoft 365 Copilot agent is dev lead with full approval to drive the project to MVP. It implements on branches, opens PRs, verifies exact-head CI, and merges when CI is green and the acceptance matrix is complete, cleaning up warnings it introduced before merge. It asks the owner only for workflow/tool changes that need owner action or decisions with materially different product outcomes.

### C-017 — Agent write channel strips URLs

- Status: `confirmed_current`
- Correction: Text written to GitHub by the agent has web addresses removed. This broke the WPF XAML namespace lines in `MainWindow.xaml` (MC3000) during PR #41; the owner restored them manually.
- Operational rule: Avoid URLs in agent-written files. New WPF UI is built in C# code (as in `OverviewPage.cs`) so no XAML namespace lines are needed. If an existing XAML file must be edited, read lines 2–3 back after the push.
