# LinDoes Open Questions

Last materially updated: 2026-11-30

These matters are genuinely undecided or deliberately deferred. They are not current facts, accepted architecture, or implementation authorization.

## OQ-001 — Final distro base and desktop environment

- Status: `resolved`
- Resolution: ADR 0006. Our own image built from Fedora's minimal bootc manifest, KDE Plasma desktop.

## OQ-002 — Supported Windows versions and packaging policy

- Status: `deferred`
- Still undecided: minimum supported Windows versions, packaging, code-signing, installer/updater, and release servicing for the Windows assistant.

## OQ-003 — External game compatibility providers

- Status: `deferred`

## OQ-004 — Persisted importance and optional activity/playtime

- Status: `deferred`

## OQ-005 — Export and diagnostic privacy contracts

- Status: `resolved_for_M1` (Issue #47 / PR #48).

## OQ-006 — Exact remaining M1 graphical slice sequence after Hardware

- Status: `resolved`

## OQ-007 — Interactive Windows validation environment

- Status: `open_operational`
- Current approach: the owner runs `docs/MANUAL_TEST_CHECKLIST.md` when possible (D-015).

## OQ-008 — Hardware Center remediation design

- Status: `deferred` to M3; constrained by ADR 0006 (image variants, system extensions, Flatpaks).

## OQ-009 — Dev-lead agent CI log access

- Status: `resolved` (PR #45; extended to the OS image workflow in PR #53).

## OQ-010 — Image signing and publishing

- Status: `needs_owner_decision` before M4.4
- Question: which container registry hosts LinDoes images, and who holds the signing keys (image signing and Secure Boot module signing)? Keys must never be stored in the repository.

## OQ-011 — Product name for the OS

- Status: `open`
- Question: is the OS itself called LinDoes, or does LinDoes remain the project name with a separate product name?
