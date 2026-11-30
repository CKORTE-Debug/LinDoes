# LinDoes Active Task

Last live verification: 2026-11-30  
Repository: `CKORTE-Debug/LinDoes`  
Default branch: `main`

This is a drift-sensitive snapshot. Refresh it from live GitHub before acting.

## Active milestone

M2 — Live USB Compatibility Test (activated by D-015). M1 is code complete; its interactive validation is tracked in `docs/MANUAL_TEST_CHECKLIST.md`.

## Current issue

Issue #49 — **M2: read-only Linux live-session probe and Windows-vs-Linux comparison** (PR #50).

## Next candidates

1. M1 backlog item *Offline/error handling*: verify and document the no-network, no-Steam, and provider-failure behaviour end to end.
2. Pre-existing analyzer warning cleanup (CA1416, xUnit3003, CS8631).
3. Further M2 slices driven by the owner's first live-USB comparison results.
4. M3/M4 planning requires the owner's distro-base decision (OQ-001).

## Blocked on the owner

- Checklist results (OQ-007).
- Distro base and desktop environment (OQ-001) before M3 packaging or M4 image work.
