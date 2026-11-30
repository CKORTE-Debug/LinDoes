# LinDoes Active Task

Last live verification: 2026-11-30  
Repository: `CKORTE-Debug/LinDoes`  
Default branch: `main`

This is a drift-sensitive snapshot. Refresh it from live GitHub before acting.

## Active milestone

M4 — LinDoes OS image (D-019, ADR 0006). M1 is code complete pending the owner checklist; M2's first slice is delivered and paused.

## Current issue

Issue #52 — **M4.1: minimal Fedora bootc base and KDE desktop image built in CI** (PR #53).

## Next

1. M4.2: build a disk image in CI, boot it in a VM to the login screen, and test update plus rollback.
2. M4.3: codecs, Flathub, everyday desktop services, NVIDIA variant with signed modules.
3. M4.4: publishing, installable ISO, LinDoes live image.
4. M4.5: LinDoes layer and first boot.

## Blocked on the owner

- Checklist results (OQ-007).
- Image signing keys and a registry choice before M4.4 publishing.
