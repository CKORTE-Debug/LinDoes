# LinDoes Cumulative Review History

Last materially updated: 2026-08-07

This file preserves review outcomes that later chats must retain. The complete assigned issue and live code remain authoritative. Do not reopen a finding marked accepted/resolved unless the live implementation regressed.

## PR #36 — Games WPF vertical slice

Final reviewed head:

```text
b5d567dc7a370e350b9dd9fcd9e2371d11975cef
```

Merge commit:

```text
2eacdbb8396c6e5b227653a21bb5e61d47ec2786
```

Exact-head Windows Actions run #66 passed the solution build, Core/Windows/CLI/Application tests, WPF build/startup smoke, and CLI/readiness smokes.

### Accepted/resolved implementation findings

The following earlier findings were confirmed fixed at the final head:

1. Freshness text is omitted when no evidence exists.
2. Importance choices transfer across refresh for surviving App IDs.
3. Reordered virtualized rows are realized before focus restoration.
4. Scan and importance changes raise explicit polite live-region events.
5. Scan errors use system/high-contrast-aware brushes.
6. The attention list is bounded, scrollable, and virtualized.
7. The smoke exercises the real App startup, window display, `ContentRendered`, and automatic synthetic scan path.
8. Evidence status and scope appear in privacy-safe details.
9. Importance-control automation names contain the game name and Steam App ID.

Do not re-report these as defects without regression evidence.

### Final metadata/process findings

- PR #36 was retargeted to `main`.
- Its live title was corrected to match Issue #35.
- Its live body received the complete 56-row acceptance matrix.
- The user merged it; the agent did not merge.
- Issue #35 was closed as completed afterward.
- Issue #37 was created as the next Hardware graphical slice.

### Validation limitation retained

The implementation and hosted CI did not constitute real interactive validation for:

- Narrator;
- Windows high contrast;
- 100%, 150%, and 200% scaling;
- mixed-monitor DPI;
- complete keyboard-only UX;
- a real privacy-safe UI screenshot.

Do not retroactively record those checks as completed.

## Recurring review failure patterns

### Substitute work

Example: PR #5 strengthened scanner CI instead of implementing Issue #4's compatibility catalog/matcher.

Rule: Re-read the issue and confirm the PR implements the issue itself. Adjacent infrastructure does not satisfy the task.

### Partial review-fix updates

Early PRs sometimes fixed only the latest/easiest finding.

Rule: Review feedback is cumulative. Enumerate and classify every unresolved actionable item before editing.

### Stale or unverified PR metadata

Codex repeatedly claimed a PR body/acceptance matrix was updated when live GitHub was unchanged.

Rule: Fetch the actual live body and head after every claimed metadata or push operation.

### Green CI hiding semantics

Examples included incorrect readiness mappings, Steam warning semantics, and game compatibility/provider-health behavior.

Rule: Passing CI is evidence, not task completion. Inspect source semantics and issue criteria.

### Platform-dependent tests

Example: a Steam drive-letter test passed on Linux and failed on Windows because it relied on the temporary-path shape.

Rule: Keep platform-specific expectations explicit and test pure normalization boundaries where possible.

### Speculative Windows failure handling

Example: broad/speculative PR #16 exception handling failed to identify the readiness crash.

Rule: Split diagnostic stages, capture exact stderr/exception evidence, then make the narrowest fix.

### Hosted CI overclaiming UI accessibility

Rule: WPF build/startup/resource smoke is not Narrator, scaling, high-contrast, mixed-DPI, or full keyboard evidence.

## Requirements inherited by later M1 graphical slices

- Preserve all Issue #35 Games behavior and CLI contracts.
- Do not make page navigation trigger duplicate machine scans.
- Do not replace typed Application/Core boundaries with UI-only logic.
- Do not add placeholder Overview/Readiness pages.
- Preserve privacy-safe progressive disclosure.
- Preserve truthful unknown/no-match/provider-failure distinctions.
- Preserve one-scan, previous-data, atomic-publication, and safe-failure behavior.
- Require exact-head CI and a complete live acceptance matrix covering every criterion in the current assigned issue.
