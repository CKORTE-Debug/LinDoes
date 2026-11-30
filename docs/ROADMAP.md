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

Exit criteria:
- project rules committed;
- first milestone specified;
- initial technical stack chosen via ADR;
- first implementation issue ready.

---

## M1 — Migration & Compatibility Assistant: Read-only MVP

Status: **ACTIVE**

Goal: prove that the project can give a Windows user useful pre-migration information without modifying the machine.

Required:
- Windows app/CLI prototype;
- local hardware inventory;
- normalized hardware IDs;
- compatibility catalog schema;
- Steam library detection;
- game compatibility summary provider interface;
- important/most-played game prioritization where data is available;
- report UI/output;
- privacy-first behavior;
- robust unknown/offline states.

### Current implementation progress

The graphical report is being delivered as real vertical slices rather than placeholder navigation:

1. **Games** — complete and merged.
2. **Hardware** — complete and merged.
3. **Windows Readiness** — complete and merged.
4. **Overview / migration summary** — complete; summarizes real Games, Hardware, and readiness evidence without scores or verdicts.

Remaining M1 work: privacy-safe export, broader offline/error handling, and interactive Windows accessibility validation before the broad Compatibility Report UI item and the M1 Definition of Done can be closed. Completing a vertical slice does not activate M2 or M3 early.

Explicitly excluded:
- USB creation;
- partitioning;
- BitLocker changes;
- boot changes;
- Linux installation;
- automatic driver installation.

Exit only when `docs/DEFINITION_OF_DONE.md` M1 criteria are met.

---

## M2 — Live USB Compatibility Test

Goal: validate actual Linux operability on the target machine.

Potential scope:
- bootable live environment;
- real Linux hardware probe;
- Vulkan/graphics checks;
- network/audio checks;
- optional interactive device tests;
- compare Windows pre-scan with live-Linux results.

Not active until M1 is complete.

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

No destructive disk operations.

---

## M4 — Distro Image MVP

Goal: produce a repeatable installable OS image using an established Linux base.

Potential scope:
- base image selection;
- desktop environment;
- NVIDIA strategy;
- application distribution policy;
- rollback/update strategy.

Choice of base must be recorded in an ADR.

---

## M5 — Windows-Friendly Installer

Goal: simple, safe coexistence paths.

Potential scope:
- separate-drive install;
- alongside-Windows install;
- Windows readiness checks;
- preflight validation.

Destructive operations require dedicated VM/disk-image test infrastructure before implementation.

---

## M6 — Boot & Recovery

Potential scope:
- graphical boot settings;
- boot-once selection;
- boot health checks;
- automatic fallback;
- live/recovery repair tools.

---

## M7 — Linux Removal

Potential scope:
- guided removal when Windows is present;
- restore Windows-first boot;
- reclaim space where safely possible;
- recovery media requirement/recommendation;
- explicit handling of non-contiguous free space.

This milestone requires the strongest safety gates.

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
