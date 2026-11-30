# Roadmap

This roadmap intentionally uses gates to prevent feature creep.

## Phase 0 — Foundation

Status: **COMPLETE**

Deliverables:
- repository;
- `AGENTS.md`;
- product vision;
- scope rules;
- Definition of Done;
- architecture decision process;
- initial backlog;
- CI baseline once implementation starts.

---

## M1 — Migration & Compatibility Assistant: Read-only MVP

Status: **CODE COMPLETE — owner manual validation pending**

Goal: prove that the project can give a Windows user useful pre-migration information without modifying the machine.

Delivered:

1. **Games**, **Hardware**, **Windows Readiness**, and **Overview / migration summary** WPF pages.
2. User-initiated privacy-safe Markdown report export.
3. Read-only CLI modes for hardware, system info, readiness, Steam, and game report.

Remaining before the M1 Definition of Done can be declared met: the owner's run of `docs/MANUAL_TEST_CHECKLIST.md` (real-machine run, keyboard, Narrator, high contrast, scaling), fixes for anything it finds, and the *Offline/error handling* backlog verification. Per D-015 the owner has activated M2 in parallel.

Explicitly excluded:
- USB creation;
- partitioning;
- BitLocker changes;
- boot changes;
- Linux installation;
- automatic driver installation.

---

## M2 — Live USB Compatibility Test

Status: **ACTIVE**

Goal: validate actual Linux operability on the target machine.

Approach (ADR 0005): a self-contained, read-only `lindoes-live-probe` runs on a stock Fedora/Ubuntu live session and compares what Linux recognised with the Windows inventory.

Potential later scope:
- Vulkan/graphics checks;
- network/audio functional checks;
- optional interactive device tests;
- LinDoes-branded live image once the distro base is chosen (M4).

---

## M3 — Hardware Center MVP

Goal: provide a unified installed-system view of hardware capabilities and optional enhancements.

Potential scope:
- hardware inventory;
- capability status;
- provider metadata;
- firmware integration;
- optional support-package discovery;
- install/update notifications.

No destructive disk operations. Packaging depends on the distro-base decision (OQ-001).

---

## M4 — Distro Image MVP

Goal: produce a repeatable installable OS image using an established Linux base.

Choice of base must be recorded in an ADR (OQ-001, owner decision).

---

## M5 — Windows-Friendly Installer

Goal: simple, safe coexistence paths.

Destructive operations require dedicated VM/disk-image test infrastructure before implementation (D-017).

---

## M6 — Boot & Recovery

Potential scope:
- graphical boot settings;
- boot-once selection;
- boot health checks;
- automatic fallback;
- live/recovery repair tools.

Gated by D-017.

---

## M7 — Linux Removal

Potential scope:
- guided removal when Windows is present;
- restore Windows-first boot;
- reclaim space where safely possible;
- recovery media requirement/recommendation;
- explicit handling of non-contiguous free space.

This milestone requires the strongest safety gates (D-017).

---

## Parking Lot

Ideas belong here until the active milestone can absorb them without delaying completion.

- Gaming Center
- emulator profiles
- TV/console mode
- VR-specific assistant
- RGB orchestration
- Windows application compatibility scanner beyond games
- shared game-library optimizations
- advanced audio/spatial profiles
- community hardware compatibility submissions

Parking-lot items are not promises.
