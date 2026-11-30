# LinDoes Cumulative Review History

Last materially updated: 2026-11-30

This file preserves review outcomes that later sessions must retain. The complete assigned issue and live code remain authoritative. Do not reopen a finding marked accepted/resolved unless the live implementation regressed.

## PR #36 — Games WPF vertical slice

Final reviewed head `b5d567dc7a370e350b9dd9fcd9e2371d11975cef`; merge commit `2eacdbb8396c6e5b227653a21bb5e61d47ec2786`. Exact-head Windows Actions run #66 passed.

### Accepted/resolved implementation findings

1. Freshness text is omitted when no evidence exists.
2. Importance choices transfer across refresh for surviving App IDs.
3. Reordered virtualized rows are realized before focus restoration.
4. Scan and importance changes raise explicit polite live-region events.
5. Scan errors use system/high-contrast-aware brushes.
6. The attention list is bounded, scrollable, and virtualized.
7. The smoke exercises the real App startup, window display, `ContentRendered`, and automatic synthetic scan path.
8. Evidence status and scope appear in privacy-safe details.
9. Importance-control automation names contain the game name and Steam App ID.

## PR #38 — Hardware WPF vertical slice

Merged 2026-08-24 as `830fcaa09eb82494ac3ad8d116a5d07c6e42599a`. Introduced the shared `ReportScanCoordinator` and lazy hardware service construction so a factory failure cannot block the shell.

## PR #41 — Windows Readiness WPF vertical slice (supersedes PR #40)

Merged 2026-11-30 as `717b4a8131884acd6b43be40d6c9405defc57d74`. Final head `06173f76dbdfa0fc6ce651fc04ca08ee59254050`; exact-head Windows CI green.

### Findings against PR #40 resolved in PR #41

1. Test passed a non-generic `Func<Task>` to `ReportScanCoordinator.RunAsync<T>` (compile error).
2. Unescaped `{0}` StringFormat in XAML automation names; replaced by typed `AutomationName` properties.
3. Non-atomic publication (timestamp and lifecycle raised before `Report`).
4. No distinct empty/unavailable/incomplete storage and BitLocker states.
5. Title-case fallback mapping (`gpt` → "Gpt"); replaced by explicit canonical mapping with "Unrecognized value" fallback.
6. Missing drive letter shown as "Unknown"; now "None reported".
7. Missing tests (refresh retention, coherent publication, coordinator queueing, hostile text, empty collections, no-rescan, default composition).
8. Missing contextual automation names and Readiness live-region wiring.
9. PR body claimed work and verification that did not exist.

### Process notes

- A temporary PR #42 on unchanged `main` proved the failure was PR-caused.
- Agent-written XAML lost its namespace URIs (C-017); owner restored lines 2–3.
- Four xUnit1051 warnings introduced by the PR were fixed before merge.
- Acceptance criterion #36 (interactive accessibility) remains partial.

## Validation limitation retained

Hosted CI did not constitute interactive validation for Narrator, Windows high contrast, 100/150/200% scaling, mixed-monitor DPI, complete keyboard-only UX, or a privacy-safe UI screenshot, for any page. Do not retroactively record those checks as completed.

## Recurring review failure patterns

### Substitute work

Rule: Re-read the issue and confirm the PR implements the issue itself.

### Partial review-fix updates

Rule: Review feedback is cumulative. Enumerate every unresolved actionable item before editing.

### Stale or unverified PR metadata

Rule: Fetch the actual live body, head, and check runs after every claimed metadata or push operation. PR #40 repeated this pattern (body described a local branch and unrun verification).

### Green CI hiding semantics

Rule: Passing CI is evidence, not task completion. Inspect source semantics and issue criteria.

### Platform-dependent tests

Rule: Keep platform-specific expectations explicit.

### Speculative Windows failure handling

Rule: Split diagnostic stages, capture exact error evidence, then make the narrowest fix.

### Hosted CI overclaiming UI accessibility

Rule: WPF build/startup/resource smoke is not Narrator, scaling, high-contrast, mixed-DPI, or full keyboard evidence.

## Requirements inherited by later M1 graphical slices

- Preserve all Games, Hardware, and Readiness behavior and CLI contracts.
- Do not make page navigation trigger duplicate machine scans.
- Do not replace typed Application/Core boundaries with UI-only logic.
- Preserve privacy-safe progressive disclosure.
- Preserve truthful unknown/no-match/provider-failure distinctions.
- Preserve one-scan, previous-data, atomic-publication, and safe-failure behavior.
- Require exact-head CI and a complete live acceptance matrix covering every criterion in the current assigned issue.
