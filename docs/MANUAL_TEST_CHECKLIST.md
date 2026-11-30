# LinDoes manual test checklist

This checklist covers what automated CI cannot verify: running on a real Windows PC, real accessibility tools, and a real Linux live USB. Work through it when you have access to a suitable machine. You do not need to do it all at once.

## How to report results

- Tick each item that behaves as expected.
- For anything that does not, note the item ID (for example `M1-07`) and what you saw. A screenshot or the exported report helps.
- Send the list of failing IDs back to the dev lead. Each failure becomes a tracked issue.

Nothing in this checklist changes Windows, your disks, or your boot settings. The only files created are the ones you explicitly save.

---

## S — Setup (Windows)

- [ ] **S-01** Use a Windows 10 or 11 PC with the .NET 10 SDK installed and the latest `main` of this repository.
- [ ] **S-02** In a terminal at the repository root run `dotnet build LinDoes.sln --configuration Release`. *Expected:* build succeeds (warnings are fine).

## M1 — Migration Assistant desktop app

Start the app with `dotnet run --project src/LinDoes.MigrationAssistant.Desktop --configuration Release`.

- [ ] **M1-01** *Expected:* the window appears immediately, with no administrator (UAC) prompt. The **Overview** tab is selected and its three status lines say scanning is in progress or waiting.
- [ ] **M1-02** Wait for the scans to finish. *Expected:* each status line reports a completed scan or a short, generic failure message. The app does not crash. The large heading shows one of: *Waiting for scan results*, *Needs attention*, *Some information is unknown*, *No known blockers in the available data*.
- [ ] **M1-03** On Overview, read **Important attention**, **Coverage and source health**, and **Summary**. *Expected:* no percentages, no claim that everything will work, and the counts look plausible for your PC.
- [ ] **M1-04** Select each summary card (Games, Hardware, Windows Readiness). *Expected:* the matching tab opens. Selecting **Data coverage** moves to the coverage list.
- [ ] **M1-05** **Games** tab (if Steam is installed). *Expected:* your installed Steam games are listed. Most will show *Unknown — not an incompatibility claim* because the bundled catalog is intentionally small.
- [ ] **M1-06** On Games, set one game to **Critical**. *Expected:* it moves to the top, and Overview's Important attention gains an item for it. Close and restart the app: *Expected:* importance is back to Unspecified (session only).
- [ ] **M1-07** (Optional, only if you have a PC without Steam.) *Expected:* Games reports that Steam was not detected and Overview lists it under coverage. No crash.
- [ ] **M1-08** **Hardware** tab. *Expected:* your devices are listed; most show *No matching compatibility record.* (expected with the conservative catalog). Typing in the search box and unticking status filters changes what is shown.
- [ ] **M1-09** **Windows Readiness** tab: compare **Boot mode** and **Secure Boot** with System Information (press Win+R, type `msinfo32`; see *BIOS Mode* and *Secure Boot State*). *Expected:* they match.
- [ ] **M1-10** Compare the disks and partitions with Disk Management (Win+X, then Disk Management). *Expected:* same disks, GPT/MBR style, and roughly the same partition sizes.
- [ ] **M1-11** Compare BitLocker with an elevated Command Prompt running `manage-bde -status`. *Expected:* protection status and conversion status match per drive letter.
- [ ] **M1-12** On Overview, select **Scan all again**. *Expected:* the scan and export buttons are disabled while scanning, the previous results stay visible, then everything refreshes.
- [ ] **M1-13** Select **Export report…**. *Expected:* a Save dialog suggests `LinDoes-report-<date>.md`. Save it, then open it in Notepad. *Expected:* sections Overview, Games, Hardware, Windows Readiness; no Windows user name or folder paths; no percentages. The app shows *The report was exported.*
- [ ] **M1-14** Select **Export report…** again and cancel the dialog. *Expected:* *Export was cancelled. No file was written.*
- [ ] **M1-15** *Expected throughout:* no administrator prompt, no settings changed, and no files created other than the export you chose.

## C — Command-line tool (Windows)

Run `dotnet build src/LinDoes.MigrationAssistant.Cli --configuration Release` once, then each command with `dotnet run --project src/LinDoes.MigrationAssistant.Cli --configuration Release --no-build -- <option>`.

- [ ] **C-01** No option (hardware inventory). *Expected:* JSON listing your devices.
- [ ] **C-02** `--system-info`. *Expected:* JSON with CPU, memory, and GPU.
- [ ] **C-03** `--readiness`. *Expected:* JSON with firmware, disks, and BitLocker.
- [ ] **C-04** `--steam` and `--game-report`. *Expected:* JSON without errors, with or without Steam installed.

## A — Accessibility (Windows desktop app)

- [ ] **A-01** Keyboard only: use Tab, Shift+Tab, arrow keys, Enter, Space, and Ctrl+Tab. *Expected:* every button, list, filter, and tab on all four pages is reachable and usable, and the focus outline is always visible.
- [ ] **A-02** Narrator (Win+Ctrl+Enter to start and stop). *Expected:* page headings are read when you switch tabs; scan status changes and the Overview heading change are announced without moving focus; list items are read with context (for example *Attention: …*, *Disk 0; …*, *BitLocker volume, drive letter: C; …*).
- [ ] **A-03** High contrast (Settings > Accessibility > Contrast themes, pick one, Apply). *Expected:* all text readable, focus visible, and nothing is communicated only by colour.
- [ ] **A-04** Display scaling at 100%, 150%, and 200% (Settings > System > Display > Scale). *Expected:* no clipped text or unreachable controls; scrolling works on every page.
- [ ] **A-05** (Only with two monitors at different scaling.) Move the window between them. *Expected:* layout stays usable and sharp.

## L — Linux live USB comparison (M2)

This uses a stock Linux live session in *try* mode. Nothing is installed.

Before you start:

- If BitLocker is on, make sure you have your BitLocker recovery key available. Booting from USB normally does not trigger recovery, but firmware changes can.
- You need two USB sticks: one for the live system, one ordinary stick for files (FAT32 or exFAT).

- [ ] **L-01** On Windows, create the hardware inventory file: `dotnet run --project src/LinDoes.MigrationAssistant.Cli --configuration Release --no-build > windows-hardware.json`. Copy `windows-hardware.json` to the file stick.
- [ ] **L-02** Download the probe: on GitHub open **Actions**, select the latest successful **.NET** run on `main`, and download the artifact **lindoes-live-probe-linux-x64**. Unzip it and copy `lindoes-live-probe` to the file stick.
- [ ] **L-03** Write a current Fedora Workstation or Ubuntu Desktop live image to the other stick (for example with Fedora Media Writer or Rufus). This erases that stick.
- [ ] **L-04** Boot from the live stick using your PC's one-time boot menu and choose the *try* / *start* option, not install. *Expected:* a desktop appears.
- [ ] **L-05** Insert the file stick, open a Terminal, and run (replace the stick path with where it was mounted, usually under `/run/media/` on Fedora or `/media/` on Ubuntu):
  `cp /path/to/stick/lindoes-live-probe ~/ && chmod +x ~/lindoes-live-probe && ~/lindoes-live-probe > ~/probe.json`
  *Expected:* no error; `probe.json` contains your kernel version and a device list.
- [ ] **L-06** Run `~/lindoes-live-probe --compare /path/to/stick/windows-hardware.json > ~/comparison.md` and open `comparison.md` in the text editor. *Expected:* a summary line and a table. Graphics, network, Wi-Fi, and audio devices mostly show *Kernel driver bound*. Note any device that shows *Not detected* or *Present, no driver bound*.
- [ ] **L-07** Copy `probe.json` and `comparison.md` to the file stick. Glance through them. *Expected:* no serial numbers, MAC addresses, or computer name.
- [ ] **L-08** Shut down, remove the live stick, and boot Windows. *Expected:* Windows starts normally and nothing has changed.

Please send back `comparison.md` together with the failing IDs; it is the most useful evidence for planning hardware support.
