# LinDoes Active Task

Last live verification: 2026-12-04  
Repository: `CKORTE-Debug/LinDoes`  
Default branch: `main`

This is a drift-sensitive snapshot. Refresh it from live GitHub before acting.

## Active milestone

**M4 — LinDoes OS image** (D-019, ADR 0006), stage numbering per `docs/ROADMAP.md` (D-020). M4.1 and M4.2 are complete at VM level; **M4.3 is in progress**.

## Current work

1. **Issue #62 / PR #64 — dependency-safe image trim.** First attempt cascaded through `dnf remove` (105 packages, including Plasma); the guard failed the build. Reworked with `rpm -e --test` per group, an exact-removal assertion, and a protected package list. Merge only after the size report shows the measured reduction and all VM tests pass.
2. **PR #65 — VM visual verification.** Boot-progress frames, login screen, and a new gate that a real Plasma session starts, published as the `os-image-screenshots` artifact. Establishes the visual baseline before more styling.
3. **PR #66 — canonical reconciliation** (this change).

## Next (in order)

1. Remaining M4.3 look work against the visual baseline: angled window corners, taskbar neon edge, login screen styling.
2. **M4.4 Hardware coverage:** NVIDIA proprietary variant with Secure Boot-signed modules (separate image; AMD/Intel image unchanged); device matrix; gamepads first, then major peripheral brands (D-024 statuses, VM-verified vs physical-hardware columns).
3. M4.5 gaming variant, then M4.6–M4.8.

## Blocked on the owner

- Manual checklist results (OQ-007): no real-hardware evidence exists yet.
- Secure Boot signing key custody and container registry choice (OQ-010) before NVIDIA images can be published for real machines.
