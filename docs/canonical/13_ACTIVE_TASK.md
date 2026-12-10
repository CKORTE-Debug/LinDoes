# LinDoes Active Task

Last live verification: 2026-12-11  
Repository: `CKORTE-Debug/LinDoes`  
Default branch: `main`

This is a drift-sensitive snapshot. Refresh it from live GitHub before acting.

## Active milestone

**M4 — LinDoes OS image** (D-019, ADR 0006), stage numbering per `docs/ROADMAP.md` (D-020). M4.1 and M4.2 are complete at VM level; **M4.3 is in progress**. Work order follows the 2026-12-09 QA review (`16_QA_REVIEW_2026-12-09.md`).

## Current work

1. **I01 / PR #65 — real Plasma session gate (QA-01).** Greeter starts, test user's Plasma session does not. Bounded diagnostics are now written before the VM is stopped, and test setup fails explicitly. Next: read the diagnostics, fix the root cause, add a negative broken-session fixture and an app-launch check.
2. **I02 / Issue #62 / PR #64 — image trim (QA-06).** All install stages and the trim now run in one layer with the trim last, so the full protected-package check applies. Merge only after a measured image-size reduction and passing session and recovery gates.
3. **I03 — durable rollback state (QA-02).** Not started.
4. **A01 / A02 — atomic Games publication (QA-05) and safe display names (QA-04).** Not started; independent of the image PRs.

PR #66 (canonical reconciliation) was merged 2026-12-11.

## Next (in order)

1. I04 everyday functional checks and I05 traceable candidate manifest.
2. Remaining M4.3 look work against the visual baseline: angled window corners, taskbar neon edge, login screen styling.
3. Sourced compatibility catalogs (QA-03) and migration profile v1 contract.
4. **M4.4 Hardware coverage:** Issues #67 (NVIDIA signed variant) and #68 (device matrix; physical evidence required for hardware statuses).
5. M4.5 gaming variant, then M4.6–M4.8.

## Blocked on the owner

- Manual checklist results (OQ-007): no real-hardware evidence exists yet.
- Secure Boot signing key custody and container registry choice (OQ-010) before NVIDIA images can be published for real machines.
- The review's reference code archives are not in the repository yet.
