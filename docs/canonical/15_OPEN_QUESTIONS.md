# LinDoes Open Questions

Last materially updated: 2026-08-07

These matters are genuinely undecided or deliberately deferred. They are not current facts, accepted architecture, or implementation authorization.

## OQ-001 — Final distro base and desktop environment

- Status: `deferred`
- Milestone: M4
- Known context: Fedora Atomic / Universal Blue / Bazzite-style foundations and KDE were discussed early.
- Current truth: No accepted ADR selects the LinDoes distro base, image technology, package/update model, or Linux desktop environment.

## OQ-002 — Supported Windows versions and packaging policy

- Status: `deferred`
- Milestone: later M1 distribution work
- Known context: ADR 0004 selected WPF/.NET 10 but did not promise every Windows 10/11 release.
- Still undecided: minimum supported Windows versions, packaged versus unpackaged distribution, code-signing/certificate strategy, package identity, installer/updater, and release servicing.
- Anti-regression rule: Do not infer LinDoes product support for every Windows version on which WPF or .NET 10 can technically run. Product support is the intersection of the .NET/runtime matrix, required Windows API minima, and an explicit LinDoes support policy.

## OQ-003 — External game compatibility providers

- Status: `deferred`
- Milestone: later M1 or later
- Current M1 decision: bundled curated offline provider only.
- Still undecided: whether and how to use ProtonDB exports, official Steam compatibility data, PCGamingWiki, anti-cheat sources, or other providers after licensing, terms, authentication, rate-limit, cache, privacy, and freshness review.

## OQ-004 — Persisted importance and optional activity/playtime

- Status: `deferred`
- Current M1 decision: importance is session-only; activity/playtime is disabled and not collected.
- Still undecided: consent, authorized data source, retention, privacy, failure behavior, UI, and whether either feature should ever persist.

## OQ-005 — Export and diagnostic privacy contracts

- Status: `deferred`
- Current state: no export, diagnostic/log export, PDF, or HTML workflow.
- Still undecided: safe export fields, redaction, user consent, diagnostic separation, format, and storage/retention.

## OQ-006 — Exact remaining M1 graphical slice sequence after Hardware

- Status: `planned_but_not_issued`
- Known direction: Overview and Windows-readiness graphical pages remain after Issue #37.
- Still undecided: exact issue boundaries/order and whether a small shared shell-level scan coordinator becomes necessary.
- Constraint: Do not mark the broad Compatibility Report UI complete until all required slices and M1 Definition-of-Done requirements are actually met.

## OQ-007 — Interactive Windows validation environment

- Status: `open_operational`
- Question: Which real/interactively available Windows environment will be used to record Narrator, keyboard, high-contrast, scaling, mixed-DPI, and privacy-safe screenshot evidence?
- Constraint: Hosted CI cannot answer this question.

## OQ-008 — Hardware Center remediation design

- Status: `deferred`
- Milestone: M3
- Known product intent: capability-level hardware support, optional support packages, firmware/control-tool awareness, and low base-system bloat.
- Still undecided: package-provider boundaries, consent, rollback, update notifications, vendor/community integrations, and remediation safety tiers.
- Constraint: None of this is Issue #37 or M1 mutation scope.
