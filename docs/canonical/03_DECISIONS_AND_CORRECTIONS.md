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

- Status: `confirmed_current` (gate exceptions recorded in D-015 and D-019)
- Decision: One primary active milestone at a time. M1 is strictly read-only and non-elevated. Later milestones do not become implementation scope merely because they are on the roadmap.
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

### D-015 — M1 code complete; manual validation deferred to the owner checklist

- Status: `confirmed_current`
- Decision (owner, 2026-11-30): M1 is treated as code complete. Interactive validation and real-machine runs are tracked in `docs/MANUAL_TEST_CHECKLIST.md` and performed when the owner can. Failures found by the checklist are fixed as issues against the milestone they belong to.
- Constraint: The M1 Definition of Done is not edited and is not declared met until the checklist passes.

### D-016 — M2 approach: self-contained read-only probe on stock live sessions

- Status: `confirmed_current`
- Decision: See ADR 0005. `lindoes-live-probe` runs on mainstream live sessions, reads sysfs/procfs/os-release only, and compares against the Windows inventory by normalized identifiers. Its LinDoes live USB form is M4.6 (D-020).
- Source: Issue #49.

### D-017 — Destructive milestones stay gated

- Status: `confirmed_current`
- Decision: M5–M7 (installer alongside Windows, boot changes, Linux removal) and any disk, partition, boot, encryption, driver, or firmware mutation on real machines remain blocked until the Security and Safety Policy prerequisites exist (virtual-disk fixtures, VM integration tests, interruption scenarios, rollback design, human review). The dev lead will not merge such changes on CI evidence alone.

### D-018 — OS base: own bootc image from Fedora minimal

- Status: `confirmed_current`
- Decision (owner, 2026-11-30): LinDoes is its own bootc image starting from Fedora's minimal package set, with KDE Plasma. Not a third-party base. See ADR 0006 (amended 2026-12-04 for implementation details).
- Supersedes: C-002.

### D-019 — OS image first

- Status: `confirmed_current`
- Decision (owner, 2026-11-30): M4 (OS image) moves ahead of M3 and the remaining M1/M2 follow-ups. Order of work is in `docs/ROADMAP.md`.

### D-020 — MVP definition and M4 stage numbering

- Status: `confirmed_current`
- Decision (owner, 2026-12-01): The MVP is the seven-point definition in `docs/ROADMAP.md` (assistant and migration profile, live USB "what works on this PC", install with profile, everyday desktop with app store and alternatives, health-checked auto-rollback updates on Stable/Testing, gaming variant, home backup). M4 stages are M4.1–M4.8 as listed in the roadmap; earlier stage numbers in older records are superseded.

### D-021 — Full media codecs by default

- Status: `confirmed_current`
- Decision (owner, 2026-12-02): Ship full codecs (RPM Fusion FFmpeg, GStreamer plugins, VA-API) by default, accepting that some are patent-encumbered in some countries. Delivered in PR #58.

### D-022 — Windows Apps is opt-in

- Status: `confirmed_current`
- Decision (owner, 2026-12-04): Running Windows applications (Office and productivity) is an option LinDoes offers, never installed by default. Native, Proton, Wine, and web routes are MVP; the hidden Windows VM add-on and work Cloud PC shortcut are post-MVP. LinDoes never ships Windows or bypasses activation. Games stay on the Linux side. See `docs/design/windows-apps.md`.

### D-023 — Restrained cyberpunk look

- Status: `confirmed_current`
- Decision (owner, 2026-12-04): Same layout and lavender/plum palette; neon only on focus, the taskbar edge, and angled corners; Light (default), Dark, and Gaming variants; LinDoes logo (purple round badge, pink text) in all boot and desktop contexts; everything user-recolourable. See `docs/design/visual-identity*.md`.
- Constraint (2026-12-04): further styling waits for the VM visual baseline (PR #65).

### D-024 — Honest hardware statuses

- Status: `confirmed_current`
- Decision (owner, 2026-11-30): Every device has one overall status (Works, Partially works, Doesn't work, Not tested yet) plus per-feature results. Compatibility is never promised. Graphics vendors first, then gamepads, then major peripheral brands; smaller brands rely on generic drivers. VM-verified and physical-hardware evidence are reported separately. See `docs/design/hardware-support-statuses.md`.

### D-025 — Public repository

- Status: `confirmed_current`
- Decision (owner, 2026-12-03): The repository is public, which gives unlimited standard CI minutes for the OS image builds.

## Corrections and anti-regression rules

### C-001 — OpenRazer does not enable official Razer THX

- Status: `confirmed_current`
- Correct rule: OpenRazer can support some Linux-controllable Razer device functions, but official Razer THX/Synapse processing is Windows/Synapse-based.

### C-002 — Fedora Atomic / Universal Blue was an early proposal, not a selected distro base

- Status: `superseded`
- Superseded by D-018 on 2026-11-30. The base is now decided (ADR 0006). Universal Blue remains a source of technique, not a base.

### C-003 — PR #5 did not implement Issue #4

- Status: `confirmed_current`
- Current truth: Issue #4 was completed by PR #7. PR #5 remains stale, open, and non-mergeable and must not be merged.

### C-004 — Direct instructions supersede PR-comment-driven review workflow

- Status: `superseded`
- Superseded by C-016.

### C-005 — The user merges PRs

- Status: `superseded`
- Superseded by C-016 on 2026-11-30.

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

### C-012 — Do not guess failures

- Status: `confirmed_current`
- Operational rule: Isolate the failing stage, capture exact error evidence, then make the narrow fix. The failure-report workflows post the failing step to the PR for this purpose.

### C-013 — Canonical Project files are not a hidden Codex dependency

- Status: `confirmed_current`
- Operational rule: Give any implementing agent the authoritative requirements through the repository and complete issue body.

### C-014 — Private-GitHub access failure does not disprove repository state

- Status: `confirmed_current`

### C-015 — Framework/API compatibility does not define LinDoes product support

- Status: `confirmed_current`

### C-016 — Dev-lead agent workflow

- Status: `confirmed_current`
- Decision (owner, 2026-11-30): The Microsoft 365 Copilot agent is dev lead with full approval to drive the project to MVP. It implements on branches, opens PRs, verifies exact-head CI, and merges when CI is green and acceptance is complete. It asks the owner for workflow/tool changes that need owner action and for decisions with materially different product outcomes. Verification is never weakened to obtain passing CI (owner, 2026-12-04).

### C-017 — Agent write channel strips URLs

- Status: `confirmed_current`
- Operational rule: Avoid URLs in agent-written files. New WPF UI is built in C#. Build scripts assemble web addresses from parts at build time.

### C-018 — Package removal must not cascade

- Status: `confirmed_current`
- Correction (PR #64, 2026-12-04): `dnf remove` of IBus and Akonadi packages removed 105 packages, including `plasma-workspace`, accessibility, printing, power, and HID support; the guard caught it.
- Operational rule: Image trims use `rpm -e` per group after `rpm -e --test`, never `dnf remove`. Shared libraries are never removal candidates. The build asserts that only listed packages disappeared and that every package in `image/packages/protected.txt` is installed.
