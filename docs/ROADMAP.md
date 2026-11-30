# Roadmap

This roadmap intentionally uses gates to prevent feature creep.

## Order of work (D-019)

The owner moved the OS image ahead of the remaining assistant and installer work. Current order:

1. **M4 — LinDoes OS image** (active), in stages M4.1–M4.5.
2. **M3 — Hardware Center**, built on the image.
3. Remaining M1/M2 follow-ups from the owner checklist.
4. **M5–M7** (installer, boot and recovery, removal), gated by D-017.

## Phase 0 — Foundation

Status: **COMPLETE**

---

## M1 — Migration & Compatibility Assistant: Read-only MVP

Status: **CODE COMPLETE — owner manual validation pending**

Delivered: Games, Hardware, Windows Readiness, and Overview pages; privacy-safe Markdown export; read-only CLI modes. Remaining: the owner's run of `docs/MANUAL_TEST_CHECKLIST.md` and fixes for anything it finds.

---

## M2 — Live USB Compatibility Test

Status: **FIRST SLICE DELIVERED, paused**

`lindoes-live-probe` runs on stock live sessions and compares Linux driver binding with the Windows inventory (ADR 0005). Further M2 work resumes once a LinDoes live image exists (M4.4) and the owner's first comparison results are in.

---

## M4 — LinDoes OS image

Status: **ACTIVE** (ADR 0006)

Goal: a repeatable, updatable, rollback-capable KDE desktop OS that LinDoes fully controls, built from Fedora's minimal bootc base.

| Stage | Scope | Exit criteria |
| --- | --- | --- |
| **M4.1** Base and desktop image | Minimal Fedora bootc base, KDE Plasma desktop layer, CI build and lint | Both images build and pass lint and content checks in CI |
| **M4.2** Boots and updates | Disk image built in CI, booted in a VM to the login screen; update to a newer image and roll back | Automated VM boot test, update and rollback test |
| **M4.3** Everyday desktop | Codecs, Flathub, firmware updates (fwupd), printing, Bluetooth, power management; NVIDIA image variant with signed modules | Feature checklist passes in VM; NVIDIA variant builds and its modules are signed |
| **M4.4** Installable media and publishing | Signed images published to a registry; installable ISO; LinDoes live image for M2 | ISO installs in a VM and boots; published image verifies |
| **M4.5** LinDoes layer | First-boot experience, LinDoes branding, and the place where Hardware Center and migration tools will live | First boot in VM reaches a usable LinDoes desktop |

Explicitly excluded from M4: installing alongside Windows, partition changes on real disks, and boot-order changes on real machines (M5–M7, D-017). M4 installs only to empty virtual disks in CI.

---

## M3 — Hardware Center MVP

Status: after M4.3

Goal: a unified installed-system view of hardware capabilities and optional enhancements, working through image variants, system extensions, and Flatpaks (ADR 0006 consequences).

---

## M5 — Windows-Friendly Installer

Goal: simple, safe coexistence paths. Gated by D-017.

---

## M6 — Boot & Recovery

Graphical boot settings, boot health checks, automatic fallback, recovery tools. Gated by D-017.

---

## M7 — Linux Removal

Guided removal when Windows is present. Strongest safety gates (D-017).

---

## Parking Lot

Ideas belong here until the active milestone can absorb them.

- Gaming Center
- emulator profiles
- TV/console mode
- VR-specific assistant
- RGB orchestration
- Windows application compatibility scanner beyond games
- shared game-library optimizations
- advanced audio/spatial profiles
- community hardware compatibility submissions
- building the base from source instead of Fedora packages (only if Fedora becomes a blocker)

Parking-lot items are not promises.
