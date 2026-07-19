# LinDoes

A user-friendly, general-purpose Linux desktop focused on real PC users who may be migrating from or coexisting with Windows.

The project treats gaming, workstation use, development, media, emulation, streaming, hardware support, and everyday desktop use as equal first-class workloads.

## Core product principles

1. **You should not need to understand Linux to use Linux.**
   Advanced control remains available, but routine tasks should have graphical, safe workflows.

2. **Windows is a supported neighbor, not an enemy.**
   Dual boot, migration assessment, recovery, and eventual Linux removal are first-class experiences.

3. **Hardware support means functionality, not merely detection.**
   A device that works only partially should be reported as partially supported, with enhanced-support options clearly shown.

4. **Do not bloat the base OS.**
   Install hardware-specific and workload-specific components only when relevant or explicitly selected.

5. **Tell users what matters before they migrate.**
   Hardware compatibility and important/most-played game compatibility should be visible before installation.

6. **Safe by default.**
   Boot, partition, encryption, firmware, and driver operations require stronger validation than ordinary application features.

7. **Finish features before expanding scope.**
   The project uses milestone gates. New major features do not enter active implementation until the current milestone meets its Definition of Done.

## Current project phase

**Phase 0 — Foundation and governance**

Goal: establish architecture, engineering rules, test expectations, contribution workflow, and a controlled backlog.

## First product milestone

**M1 — Migration & Compatibility Assistant (non-destructive MVP)**

Initial target: a Windows-side application that can inspect the current PC without modifying it and produce a migration report containing:

- detected CPU, GPU, memory, storage, firmware/UEFI state;
- major PCI/USB hardware identifiers;
- Linux compatibility data from the project's hardware catalog;
- Steam library detection where available;
- game compatibility summary;
- warnings for important or frequently played games that may not work;
- Windows coexistence readiness information;
- clear distinction between full, partial, alternative, experimental, unknown, and unsupported functionality.

**M1 is read-only. It must not resize partitions, alter boot configuration, disable BitLocker, change Fast Startup, install Linux, or create installation media.**

Those capabilities come later, after the information model and safety architecture are proven.

## Planned product areas

These are product pillars, not permission to implement all of them now.

- Migration & Compatibility Assistant
- Hardware Center
- Gaming Compatibility Center
- Installer and Windows coexistence
- Boot Manager
- Recovery Environment
- Linux removal / Windows space reclamation
- OS image and update system

See `docs/PRODUCT_VISION.md` and `docs/ROADMAP.md`.

## Working with Codex

Read `AGENTS.md` before making changes.

Every implementation task must:

- name the active milestone;
- define acceptance criteria;
- stay within the requested scope;
- include tests appropriate to the risk;
- avoid unrelated refactors;
- leave the repository in a working state.

Use `docs/CODEX_TASK_TEMPLATE.md` when assigning substantial work.

## Status

Early foundation stage. No production-ready installer, partition manager, boot repair system, or hardware driver manager exists yet.

## Migration Assistant prototype

M1 implementation starts with a read-only Windows CLI prototype that enumerates present Plug-and-Play devices through Windows SetupAPI, preserves raw instance and hardware IDs, normalizes PCI and USB identifiers where possible, and writes deterministic JSON to standard output.


## Local hardware compatibility catalog

M1 hardware compatibility matching starts with an offline, version-controlled JSON catalog at `data/hardware-compatibility/catalog.json`, with the catalog shape documented in `data/hardware-compatibility/catalog.schema.json`. The initial production catalog is intentionally empty until verified compatibility claims are added, so unmatched devices produce explicit `unknown` capability results rather than unsupported or supported guesses. Synthetic matching data for tests lives under `tests/` and is kept separate from production compatibility data.

Run it on Windows with the .NET 10 SDK:

```powershell
dotnet run --project src/LinDoes.MigrationAssistant.Cli
```
