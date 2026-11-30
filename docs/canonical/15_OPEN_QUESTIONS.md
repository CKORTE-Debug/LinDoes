# LinDoes Open Questions

Last materially updated: 2026-11-30

These matters are genuinely undecided or deliberately deferred. They are not current facts, accepted architecture, or implementation authorization.

## OQ-001 — Final distro base and desktop environment

- Status: `needs_owner_decision`
- Milestone: M3 packaging and M4 image
- Known context: Fedora Atomic / Universal Blue / Bazzite-style foundations and KDE were discussed early.
- Current truth: No accepted ADR selects the LinDoes distro base, image technology, package/update model, or Linux desktop environment. M2 deliberately avoids depending on it (ADR 0005).

## OQ-002 — Supported Windows versions and packaging policy

- Status: `deferred`
- Milestone: later M1 distribution work
- Still undecided: minimum supported Windows versions, packaged versus unpackaged distribution, code-signing/certificate strategy, package identity, installer/updater, and release servicing.
- Anti-regression rule: Do not infer LinDoes product support for every Windows version on which WPF or .NET 10 can technically run.

## OQ-003 — External game compatibility providers

- Status: `deferred`
- Current M1 decision: bundled curated offline provider only.

## OQ-004 — Persisted importance and optional activity/playtime

- Status: `deferred`
- Current M1 decision: importance is session-only; activity/playtime is disabled and not collected.

## OQ-005 — Export and diagnostic privacy contracts

- Status: `resolved_for_M1`
- Resolution: Issue #47 / PR #48. User-initiated Markdown export through a save dialog, composed only from privacy-safe presentation values, Markdown-escaped, no automatic upload. Diagnostic/log export remains out of scope.

## OQ-006 — Exact remaining M1 graphical slice sequence after Hardware

- Status: `resolved`
- Resolution: Readiness (PR #41) and Overview (PR #46) delivered.

## OQ-007 — Interactive Windows validation environment

- Status: `open_operational`
- Current approach: the owner runs `docs/MANUAL_TEST_CHECKLIST.md` when a suitable machine is available (D-015).

## OQ-008 — Hardware Center remediation design

- Status: `deferred`
- Milestone: M3

## OQ-009 — Dev-lead agent CI log access

- Status: `resolved`
- Resolution: PR #45 added a workflow that posts failed-step log excerpts as PR comments.
