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
   The project uses milestone gates. New major features do not enter active implementation until the current milestone meets its Definition of Done (owner exception recorded in D-015).

## Current project phase

- **Phase 0 — Foundation and governance:** complete.
- **M1 — Migration & Compatibility Assistant (read-only MVP):** code complete. Real-machine and accessibility validation is pending the owner's run of [`docs/MANUAL_TEST_CHECKLIST.md`](docs/MANUAL_TEST_CHECKLIST.md).
- **M2 — Live USB Compatibility Test:** active. The first slice, a read-only Linux live-session probe, is delivered.

No production installer, partition manager, boot repair system, or driver manager exists. Those milestones stay gated until their safety prerequisites exist (D-017).

## M1 — Windows Migration Assistant

The WPF desktop app has four pages:

- **Overview** (startup page): attention items (Core-produced highlights for important games, then hardware capabilities whose catalog status is `unsupported`), coverage and source-health limitations, and summary cards with canonical counts. It never shows a percentage or claims everything will work, and readiness warnings are never treated as blockers. **Export report…** saves a privacy-safe Markdown report to a location you choose.
- **Games**: local Steam libraries against the bundled curated offline catalog, with session-only importance (`Unspecified`, `Important`, `Critical`).
- **Hardware**: normalized PCI/USB identifiers against the bundled local catalog; unmatched hardware and `unknown` capabilities mean evidence is missing, not supported or unsupported.
- **Windows Readiness**: firmware, Secure Boot, storage, partitions, and BitLocker observations without a score or verdict.

All scans are local, read-only, non-elevated, and serialized through one shared coordinator. Nothing is uploaded.

Run on Windows with the .NET 10 SDK:

```powershell
dotnet run --project src/LinDoes.MigrationAssistant.Desktop --configuration Release
```

The read-only CLI prints JSON:

```powershell
dotnet run --project src/LinDoes.MigrationAssistant.Cli --configuration Release -- [--system-info|--readiness|--steam|--game-report]
```

With no option it prints the hardware inventory, which is also the input for the M2 comparison.

The local hardware compatibility catalog lives in `data/hardware-compatibility/` and is intentionally conservative, so most devices currently show *No matching compatibility record.*

## M2 — Linux live USB comparison

`lindoes-live-probe` is a self-contained linux-x64 executable that runs on a stock Fedora or Ubuntu live session in try mode (ADR 0005). It reads only `/sys`, `/proc`, and os-release, needs no root, writes nothing, and never reads serial numbers, MAC addresses, or the host name.

- `lindoes-live-probe` prints a JSON probe of PCI/USB devices and their bound kernel drivers, kernel and distribution, boot mode, and network/sound/graphics summaries.
- `lindoes-live-probe --compare windows-hardware.json` prints a Markdown table showing, for each Windows device, whether Linux bound a kernel driver, saw it without a driver, or did not detect it. A bound driver is recognition, not proof that every feature works.

CI publishes the probe as the build artifact **lindoes-live-probe-linux-x64** on every run. Step-by-step instructions are in the checklist (section L).

## Working on the project

Read `AGENTS.md` before making changes. Every implementation task names the active milestone, defines acceptance criteria, stays within scope, includes tests appropriate to the risk, avoids unrelated refactors, and leaves the repository in a working state. Continuity records live in `docs/canonical/`.

## Progress

- [x] Read-only hardware, system, readiness, Steam, and game-report CLI modes.
- [x] WPF Games, Hardware, Windows Readiness, and Overview pages.
- [x] Exportable privacy-safe report.
- [x] M2 read-only Linux live probe and Windows comparison.
- [ ] Owner manual checklist (real machine, accessibility, live USB).
- [ ] M1 offline/error handling verification.
