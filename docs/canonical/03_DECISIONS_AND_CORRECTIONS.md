# LinDoes Decisions and Corrections

## Accepted decisions

### D-001 — General-purpose product, not a gaming-only distro

- Status: `confirmed_current`
- Decision: LinDoes is a general-purpose Linux desktop/distribution. Gaming, workstation use, development, media, emulation, streaming, and ordinary desktop use are equal first-class workloads.
- Rationale: The original user need was one PC serving many roles without forcing the user into a gaming/workstation/media distro silo.
- Source: user Project chat; repository Product Vision and README.

### D-002 — Windows is a supported neighbor

- Status: `confirmed_current`
- Decision: Migration, dual boot, gradual coexistence, recovery, and eventual Linux removal are product concerns. Windows is not treated as an enemy.
- Rationale: Users must be able to evaluate Linux without risking or abandoning Windows.
- Source: user Project chat; repository Product Vision and Roadmap.

### D-003 — Milestone gates and read-only M1

- Status: `confirmed_current`
- Decision: One primary active milestone at a time. M1 is strictly read-only and non-elevated. M2–M7 do not become implementation scope merely because they are on the roadmap.
- Rationale: Finish useful features and prove trustworthy discovery before mutation.
- Source: repository `AGENTS.md`, Roadmap, Security and Safety Policy.

### D-004 — M1 stack and hardware discovery boundary

- Status: `confirmed_current`
- Decision: C#/.NET 10 LTS; SetupAPI and Configuration Manager for primary hardware enumeration; CIM/WMI supplemental only; specialist APIs such as DXGI when a concrete feature needs them; scanner → normalized model → compatibility provider/catalog.
- Rationale: Broad Windows hardware visibility without tying Core to a UI or prematurely adopting a lower-level language.
- Source: accepted ADR 0002.

### D-005 — Detection and compatibility knowledge are separate

- Status: `confirmed_current`
- Decision: Detecting a device is not a compatibility claim. Hardware compatibility is capability-level and must preserve provenance.
- Rationale: Basic operation does not imply full vendor functionality.
- Source: original Hardware Center discussion; repository principles and hardware catalog design.

### D-006 — WPF on .NET 10 for the M1 Windows desktop

- Status: `confirmed_current`
- Decision: WPF is the selected M1 Windows desktop framework. Core and Application remain framework-neutral.
- Rationale: Mature accessibility/virtualization, smaller deployment and servicing complexity, and lower M1 risk. Microsoft's Windows App SDK recommendation was explicitly acknowledged; the choice is deliberate, not a claim that WPF is Microsoft's preferred new-app stack.
- Rejected/deferred alternatives: WinUI 3/Windows App SDK and Avalonia for this M1 frontend.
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
- Source: Issues #33, #35, #37; ADR 0004; report UI design.

### D-008 — Conservative game compatibility model

- Status: `confirmed_current`
- Decision: Game compatibility has its own six canonical states and remains separate from provider/knowledge health. Scoped multiplayer blockers can coexist with broader compatibility.
- Rationale: Game/mode/evidence semantics do not map cleanly to hardware capability states.
- Source: ADR 0003 and merged PRs #22–#30.

### D-009 — Session-only game importance

- Status: `confirmed_current`
- Decision: M1 importance is exactly `Unspecified`, `Important`, or `Critical`, keyed by Steam App ID and held only for the current application session. It is not inferred and does not trigger rescanning/provider calls.
- Rationale: User importance is explicit and separate from compatibility or optional activity data.
- Source: Issue #35, report UI design, PR #36.

### D-010 — Scan lifecycle

- Status: `confirmed_current`
- Decision: Show the shell first, start the scan automatically, run one scan at a time, keep previous completed data during refresh, publish replacements atomically, expose no fake cancellation, and retain prior data plus a safe generic error after unexpected failure.
- Source: Issue #33/ADR 0004 design, Issue #35, PR #36.

### D-011 — Local-first privacy

- Status: `confirmed_current`
- Decision: Local inventory stays local by default; no automatic uploads or hidden telemetry. Normal UI and expanded details expose only privacy-safe normalized information.
- Source: repository safety/privacy documents and Issues #19–#37.

### D-012 — Conservative offline providers first

- Status: `confirmed_current`
- Decision: M1 uses bundled curated offline game and hardware catalogs. Empty/sparse production catalogs are preferable to fabricated or legally questionable claims.
- Rationale: Rights, redistribution, freshness, and provider availability must be explicit.
- Source: ADR 0003, Issues #21/#23, repository README.

## Corrections and anti-regression rules

### C-001 — OpenRazer does not enable official Razer THX

- Status: `confirmed_current`
- Superseded/incorrect claim: OpenRazer might activate official Razer THX Spatial Audio.
- Correct rule: OpenRazer can support some Linux-controllable Razer device functions, but official Razer THX/Synapse processing is Windows/Synapse-based. LinDoes may present Linux audio alternatives without describing them as official THX.
- Source: corrected in the original Project chat using current Razer/OpenRazer information.

### C-002 — Fedora Atomic / Universal Blue was an early proposal, not a selected distro base

- Status: `confirmed_current`
- Correction: Early discussion proposed building later from an established Fedora Atomic/Universal Blue/Bazzite-style base. No accepted ADR has selected the LinDoes M4 base.
- Operational rule: Do not present Fedora, Universal Blue, Bazzite, KDE, or any base image as confirmed current architecture.

### C-003 — PR #5 did not implement Issue #4

- Status: `confirmed_current`
- Correction: PR #5 only strengthened scanner CI. It was substitute work, not the compatibility catalog/matcher required by Issue #4.
- Current truth: Issue #4 was completed by PR #7. PR #5 remains stale, open, and non-mergeable and must not be merged as completion.

### C-004 — Direct instructions supersede PR-comment-driven review workflow

- Status: `confirmed_current`
- Correction: Earlier reviews sometimes left GitHub comments. The user later established a preference for precise instructions to send directly to Codex.
- Operational rule: Do not leave PR comments unless the user explicitly asks.

### C-005 — The user merges PRs

- Status: `confirmed_current`
- Correction: Do not merge for the user. After the user confirms a merge, verify it live, close the completed issue if needed, and create the next scoped issue.
- Source: explicit user correction during the PR #36 lifecycle.

### C-006 — GitHub metadata claims require live verification

- Status: `confirmed_current`
- Correction: Codex repeatedly reported that PR metadata or acceptance matrices were updated when the live GitHub PR body remained stale.
- Operational rule: Never accept “updated via the PR tool,” a local SHA, or a completion summary as proof. Re-fetch the actual live PR head/body/state.

### C-007 — Passing tests do not prove issue completion

- Status: `confirmed_current`
- Correction: Green CI can miss task-scope, semantic, privacy, accessibility, or real-hardware problems.
- Operational rule: Map every acceptance criterion to implementation and evidence. Inspect surrounding code and actual behavior.

### C-008 — Hosted CI is not interactive accessibility validation

- Status: `confirmed_current`
- Correction: WPF build/startup smoke does not prove Narrator behavior, full keyboard UX, high-contrast visuals, 100/150/200% scaling, or mixed-monitor DPI behavior.
- Operational rule: Record those checks only when performed on a real/interactively available Windows desktop; otherwise mark them blocked/unverified.

### C-009 — PR #36 review target is historical

- Status: `confirmed_historical`
- Superseded target: Reviewing PR #36 as current work.
- Historical truth: PR #36 merged into `main` as `2eacdbb8396c6e5b227653a21bb5e61d47ec2786`; Issue #35 is closed.
- Operational rule: Read the current task from live GitHub and `13_ACTIVE_TASK.md`; do not encode the next issue permanently into this historical correction.

### C-010 — Issue and PR numbering share one sequence

- Status: `confirmed_current`
- Correction: There was no PR #35. Issue #35 was implemented by PR #36.
- Operational rule: Always label whether a number refers to an issue or PR.

### C-011 — Unknown is not supported or unsupported

- Status: `confirmed_current`
- Correction: No match, no evidence, provider failure, rate limit, malformed response, or incomplete inventory must not be reworded as supported or unsupported.
- Operational rule: Preserve compatibility, knowledge, source health, completeness, and freshness as separate dimensions.

### C-012 — Do not guess Windows-specific failures

- Status: `confirmed_current`
- Correction: During PR #16, speculative exception catches did not solve the readiness failure.
- Operational rule: Isolate the failing stage, capture exact stderr/exception evidence, then make the narrow fix. Do not weaken validation or add broad catches.

### C-013 — Canonical Project files are not a hidden Codex dependency

- Status: `confirmed_current`
- Correction: A Codex task may not be able to read ChatGPT Project files or this Codex-local Project mirror.
- Operational rule: Use canonical records to preserve ChatGPT/user continuity and to design a complete issue. Give Codex the authoritative requirements through the repository, complete issue body, ADR/design documents, and direct instructions.

### C-014 — Private-GitHub access failure does not disprove repository state

- Status: `confirmed_current`
- Correction: A private issue/PR returning inaccessible or 404-like results inside an unauthenticated Codex environment does not establish that it is absent.
- Operational rule: Report the access limitation, avoid fabrication, and perform live metadata/CI verification through an authenticated GitHub connection.

### C-015 — Framework/API compatibility does not define LinDoes product support

- Status: `confirmed_current`
- Correction: A Windows version on which WPF, .NET 10, or an individual required API can technically run is not automatically a LinDoes-supported Windows version.
- Operational rule: Product support is the intersection of the .NET/runtime matrix, required Windows API minima, and an explicit LinDoes support policy. That product support policy remains undecided.
