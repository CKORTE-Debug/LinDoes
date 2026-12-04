# Roadmap

This roadmap intentionally uses gates to prevent feature creep. Stage numbering here is canonical (D-020); older records that use other M4 numbers are superseded.

## MVP definition (D-020)

The LinDoes MVP is reached when a Windows user can:

1. Run the **Windows assistant**, see what works on their PC, and save a **migration profile**.
2. Boot the **LinDoes live USB**, see a **"what works on this PC"** report from real Linux drivers, and choose to install.
3. Install to a separate or empty drive, with the first-boot wizard **applying the migration profile** (apps, Steam, hardware variant, language, keyboard).
4. Use an everyday desktop with the **app store**, codecs, printing, Bluetooth, and **Windows app alternatives** suggested.
5. Receive updates that are **health-checked and rolled back automatically** if they fail, on a **Stable** or **Testing** channel.
6. Optionally choose the **gaming variant** and play immediately, on AMD, Intel, or NVIDIA graphics with common peripherals working.
7. Back up their home folder from a simple built-in tool.

Installing alongside Windows on the same disk, boot repair, and Linux removal stay outside the MVP until their safety gates are met (D-017). Windows Apps (running Windows software) is opt-in only (D-022).

## Order of work (D-019, D-020)

1. **M4 — LinDoes OS image** (active), stages M4.1–M4.8.
2. **M3 — Hardware Center**, built on the image.
3. **M1.5 — Migration profile and app alternatives** in the Windows assistant.
4. Remaining M1/M2 follow-ups from the owner checklist.
5. **M5–M7** (installer alongside Windows, boot and recovery, removal), gated by D-017.

## Phase 0 — Foundation

Status: **COMPLETE**

---

## M1 — Migration & Compatibility Assistant: Read-only MVP

Status: **CODE COMPLETE (CI-verified) — owner manual validation pending**

Delivered: Games, Hardware, Windows Readiness, and Overview pages; privacy-safe Markdown export; read-only CLI modes.

### M1.5 — Migration profile and app alternatives (MVP)

Status: **NOT STARTED**

- **Windows app alternatives catalog:** detect installed Windows applications and show curated Linux alternatives with honest notes where no good substitute exists; route each app to native, Proton, Wine, or web (D-022).
- **Migration profile export:** a privacy-safe file (important games, chosen app alternatives, hardware summary, language, keyboard, time zone) that the LinDoes first-boot wizard reads. User-initiated, local, reviewable before saving.

---

## M2 — Live USB Compatibility Test

Status: **FIRST SLICE DELIVERED (CI-verified); continues as M4.6**

---

## M4 — LinDoes OS image

Status: **ACTIVE** (ADR 0006)

| Stage | Scope | Exit criteria | Status |
| --- | --- | --- | --- |
| **M4.1** Base and desktop image | Minimal Fedora bootc base from our own package list; KDE Plasma desktop; Discover app store with full Flathub catalog and firmware updates | Both images build and pass lint and content checks in CI | **Done** (CI-verified) |
| **M4.2** Boots, updates, heals | Disk image installed and booted in a VM; update and rollback; automatic health checks after updates with automatic rollback on failure | Automated VM boot, update, rollback, and failed-update-auto-rollback tests | **Done** (VM-verified) |
| **M4.3** Everyday desktop | Codecs, printing, scanning, Bluetooth, power, Japanese and other input methods; Windows-like defaults; LinDoes look (D-023); image trim; VM visual baseline | Feature checks pass in CI; Plasma session and screenshots in VM | **In progress** |
| **M4.4** Hardware coverage | AMD/Intel (Mesa) and **NVIDIA proprietary with Secure Boot-signed modules** as a separate image; device matrix (D-024) with VM-verified vs physical-hardware columns; gamepads first, then Logitech, Razer, Corsair, SteelSeries, wheels, Wi-Fi and Bluetooth chipsets | Each variant builds; module signing verified; matrix documented with honest statuses | Not started |
| **M4.5** Gaming variant | Steam, Proton, Gamescope, MangoHud, GameMode, controller and wheel support, Big Picture session; install and play | Variant builds; Steam launches in VM; owner checklist on real hardware | Not started |
| **M4.6** Try before you install | LinDoes live USB boots into a "what works on this PC" report and offers install | Live ISO boots in VM and shows the report | Not started |
| **M4.7** Install and first boot | Installer for separate or empty drives; first-boot wizard applying the migration profile; home-folder backup | ISO installs in VM; wizard applies a sample profile | Not started |
| **M4.8** Release engineering | Stable and Testing channels; signed images in a registry; SBOM; tagged releases and changelog; nightly build | Images signed and verifiable; channels switchable | Nightly build only |

Explicitly excluded from M4: installing alongside Windows on the same disk, partition changes on real disks, and boot-order changes on real machines (M5–M7, D-017).

### Hardware coverage principle

Compatibility is pursued as broadly as possible and never promised. Every device has a status of *Works*, *Partially works*, *Doesn't work*, or *Not tested yet*, with per-feature detail, derived from evidence. VM evidence and real-hardware evidence are reported separately.

---

## M3 — Hardware Center MVP

Status: after M4.4

Unified installed-system view of hardware capabilities and optional enhancements, working through image variants, system extensions, and Flatpaks (ADR 0006). Switches users to the right hardware variant.

---

## M5 — Windows-Friendly Installer (alongside Windows)

Gated by D-017.

## M6 — Boot & Recovery

Gated by D-017.

## M7 — Linux Removal

Gated by D-017.

---

## Post-MVP

- Windows Apps VM add-on and work Cloud PC shortcut (D-022, `docs/design/windows-apps.md`).

## Parking Lot

- community, opt-in compatibility reports
- emulator profiles
- TV/console mode beyond the gaming variant's Big Picture session
- VR-specific assistant
- RGB orchestration beyond vendor tools
- shared game-library optimizations
- advanced audio/spatial profiles
- building the base from source instead of Fedora packages (only if Fedora becomes a blocker)

Parking-lot items are not promises.
