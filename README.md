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

**Phase 0 — Foundation and governance** is complete.

**M1 — Migration & Compatibility Assistant (non-destructive MVP)** is the active phase. The current work is a read-only Windows-side assistant that inventories the PC, matches known hardware against the local compatibility catalog, and reports migration readiness without changing Windows or disk state.

The production WPF report pages are **Overview**, **Games**, **Hardware**, and **Windows Readiness**. Overview summarizes the real evidence of the other three pages; it is not a score or an install-ready verdict.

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

Phase 0 is complete and M1 is active. No production-ready installer, partition manager, boot repair system, or hardware driver manager exists yet.

## Migration Assistant prototype

M1 currently provides a read-only Windows CLI prototype. With no arguments it enumerates present Plug-and-Play devices through Windows SetupAPI, preserves raw instance and hardware IDs, normalizes PCI and USB identifiers where possible, and writes deterministic JSON to standard output.

Additional read-only modes are available:

- `--system-info` reports CPU, memory, and GPU adapter inventory.
- `--readiness` reports firmware/boot mode, Secure Boot state, storage layout summary, and read-only BitLocker status where Windows exposes it.
- `--steam` reports a privacy-safe local Steam inventory: client detection, deterministic path-free library indexes with drive-letter-only location hints, and local app manifest records (`appId`, `name`, `sizeOnDiskBytes`, and nullable `contentPresent`).
- `--game-report` reports a local, read-only, privacy-safe game compatibility report from the Steam inventory and the bundled `lindoes-curated-offline` catalog only. It performs no external lookup, collects no playtime/activity data, does not scan Steam userdata, and does not support CLI importance selection yet. Unknown compatibility, no evidence, empty catalog results, malformed/unavailable provider states, and other degraded source states are reported as uncertainty/degradation, not as incompatibility claims.

Four production WPF pages now exist: **Overview**, **Games**, **Hardware**, and **Windows Readiness**. They scan only local, read-only sources after the shell is visible, serialize all scans through one shared coordinator, and make no compatibility network requests. Games uses the bundled curated offline game catalog. Hardware uses the bundled local hardware catalog and the existing Core identifier normalizer and matcher; unmatched hardware and `unknown` capabilities mean that evidence is insufficient, not that the device is either supported or unsupported. Windows Readiness presents typed firmware, storage, partition, BitLocker, and warning observations without a readiness score, verdict, or remediation. Importance choices (`Unspecified`, `Important`, or `Critical`) are held only for the current application session and drive the existing Core ranking/highlight pipeline; they are not persisted.

Overview is the startup page. It lists **attention items** (Core-produced highlights for important games, then hardware capabilities whose catalog status is `unsupported`), **coverage and source-health** limitations (unscanned or failed sections, unknown games and hardware, unmatched devices, source notices, and every readiness warning), and summary cards with canonical counts. It never shows a percentage, never says everything will work, and never turns readiness warnings into blockers.

Export, broader offline/error UX, persistence, and every remediation workflow remain pending. The broad Compatibility Report UI item stays open until interactive Windows accessibility validation (Narrator, high contrast, 100/150/200% scaling, mixed DPI) has been performed.

The local hardware compatibility catalog and deterministic matcher back the functional Hardware page. Catalog records live under `data/hardware-compatibility/` and map normalized PCI/USB identifiers to capability-level statuses (`full`, `partial`, `alternative_available`, `experimental`, `unknown`, `unsupported`) with provenance fields. The production catalog is intentionally conservative; unmatched devices display “No matching compatibility record.” without a fabricated capability or a supported/unsupported guess.

Steam installation and local library detection are implemented through the `--steam` mode. The `--game-report` mode composes Steam App-ID-only compatibility rows through the curated offline provider, priority model, compatibility combiner, report composer, and presentation builder. The production catalog is intentionally allowed to be empty, so `unknown`/no-evidence output is expected until verified records are added. Export workflows, broader offline/error UX, persisted importance, and playtime/activity-based prioritization remain pending M1 work.


## Local hardware compatibility catalog

M1 hardware compatibility matching starts with an offline, version-controlled JSON catalog at `data/hardware-compatibility/catalog.json`, with the catalog shape documented in `data/hardware-compatibility/catalog.schema.json`. The initial production catalog is intentionally empty until verified compatibility claims are added, so unmatched devices remain capability-less and display “No matching compatibility record.” rather than an unsupported or supported guess. Synthetic matching data for tests lives under `tests/` and is kept separate from production compatibility data.

Run it on Windows with the .NET 10 SDK:

```powershell
dotnet run --project src/LinDoes.MigrationAssistant.Cli
```

## M1 progress

- [x] Read-only game compatibility report CLI mode.
- [x] WPF Games compatibility page.
- [x] WPF Hardware compatibility page.
- [x] WPF Windows Readiness page.
- [x] WPF Overview / migration summary page.
- [ ] Compatibility report UI (all pages integrated; interactive accessibility validation outstanding).
- [ ] Exportable privacy-safe report.
- [ ] Offline/error handling.
