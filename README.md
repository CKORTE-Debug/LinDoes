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
   The project uses milestone gates. Exceptions are recorded as owner decisions in `docs/canonical/03_DECISIONS_AND_CORRECTIONS.md`.

## Current project phase

- **Phase 0 — Foundation:** complete.
- **M1 — Windows Migration Assistant:** code complete; real-machine and accessibility validation pending the owner checklist.
- **M2 — Live probe:** first slice delivered; becomes the LinDoes live USB report in M4.6.
- **M4 — LinDoes OS image:** **active** (ADR 0006). M4.1 and M4.2 complete at VM level; M4.3 everyday desktop in progress.

The MVP definition and stage plan are in [`docs/ROADMAP.md`](docs/ROADMAP.md). The per-capability evidence matrix is in [`docs/canonical/02_CURRENT_STATE.md`](docs/canonical/02_CURRENT_STATE.md).

**Real hardware has not booted LinDoes yet.** Everything about the OS is verified in CI containers and a CI virtual machine only.

No installer for alongside-Windows setups, partition manager, boot repair, or Linux removal exists. Those stay gated (D-017).

## LinDoes OS image (M4)

A bootable container image on Fedora's bootc tooling, built from LinDoes' own minimal package list, with KDE Plasma and Plasma Login Manager. Updates are whole-image; the previous version is kept, and LinDoes rolls back automatically if required health checks fail after an update.

What CI proves on every image change (`.github/workflows/os-image.yml`):

- the base and desktop images build and pass content checks (app store, codecs, input methods, fonts, printing, Bluetooth, power, branding, protected packages);
- the image installs itself onto a blank virtual disk and boots to the login screen;
- an update applies, a manual rollback works, and a deliberately broken update is rolled back automatically;
- a size report is posted on each image pull request.

Build locally on a Linux machine with Podman:

```bash
sudo image/build-base.sh localhost/lindoes-base:latest
sudo podman build --build-arg BASE_IMAGE=localhost/lindoes-base:latest -t localhost/lindoes-desktop:latest image
```

## M1 — Windows Migration Assistant

The WPF desktop app has four pages: **Overview** (startup page, with privacy-safe Markdown export), **Games**, **Hardware**, and **Windows Readiness**. All scans are local, read-only, non-elevated, and serialized through one shared coordinator. Nothing is uploaded.

Run on Windows with the .NET 10 SDK:

```powershell
dotnet run --project src/LinDoes.MigrationAssistant.Desktop --configuration Release
```

The read-only CLI prints JSON:

```powershell
dotnet run --project src/LinDoes.MigrationAssistant.Cli --configuration Release -- [--system-info|--readiness|--steam|--game-report]
```

## M2 — Linux live USB comparison

`lindoes-live-probe` is a self-contained linux-x64 executable for stock Fedora or Ubuntu live sessions (ADR 0005). It reads only `/sys`, `/proc`, and os-release, needs no root, writes nothing, and never reads serial numbers, MAC addresses, or the host name. `--compare windows-hardware.json` shows, per Windows device, whether Linux bound a driver. A bound driver is recognition, not proof that every feature works. CI publishes it as the artifact **lindoes-live-probe-linux-x64**.

## Working on the project

Read `AGENTS.md` before making changes. Continuity records live in `docs/canonical/`. Manual tests for the owner are in [`docs/MANUAL_TEST_CHECKLIST.md`](docs/MANUAL_TEST_CHECKLIST.md).

## Progress

- [x] M1 assistant: four pages, export, CLI (CI-verified; not manually verified).
- [x] M2 live probe (CI-verified; not manually verified).
- [x] M4.1 base and desktop image (CI-verified).
- [x] M4.2 install, boot, update, rollback, automatic rollback (VM-verified).
- [ ] M4.3 everyday desktop: codecs, input, printing, Bluetooth, power, look (CI content-verified); image trim; visual baseline.
- [ ] M4.4 hardware coverage (NVIDIA, peripherals).
- [ ] M4.5–M4.8 gaming variant, live USB, installer and first boot, release engineering.
- [ ] Owner manual checklist on real hardware.
