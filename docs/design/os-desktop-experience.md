# LinDoes desktop experience

Status: accepted direction (owner, 2026-11-30). Implemented in stages M4.3 and M4.5.

## Principle

**Friendly by default, fully Linux underneath.** A Windows user should get a working, familiar desktop without opening a terminal. Nothing is locked: every default is an ordinary KDE or system setting that the user can change, and expert tools stay available. This follows the Product Vision rule that complexity is available, not required.

Rules:

- Defaults are shipped as vendor configuration under `/usr` (for example KDE look-and-feel packages and `/etc/xdg` defaults provided from `/usr`). User settings always win and survive updates.
- No forks of KDE or Fedora components for cosmetic reasons.
- Every default must be reversible from System Settings.

## Defaults (planned)

| Area | Default |
| --- | --- |
| Layout | Bottom taskbar, start menu bottom-left, task manager with icons, clock and tray bottom-right |
| Window behaviour | Double-click title bar maximises; minimise/maximise/close on the right; snap to edges and corners |
| Input | Single-click selects, double-click opens; tap-to-click and natural scrolling off on touchpads by default |
| Files | Dolphin with a Windows-like sidebar (Home, Documents, Downloads, Pictures, drives) and file extensions shown |
| Apps | Firefox, LibreOffice, VLC-class media player, image viewer, archive manager, and a text editor as Flatpaks on first boot; Steam and others one click away in Discover |
| App store | KDE Discover with the full Flathub catalog, KDE add-ons, firmware updates |
| Updates | Automatic background download of OS image updates; applied on next restart; previous version always selectable at boot |
| Media | Codecs available out of the box (M4.3) |
| Hardware | Printers, scanners, Bluetooth, and Wi-Fi work without manual setup where Linux supports them |
| Languages and input | Language and keyboard chosen during first boot; Japanese input (fcitx5) offered when relevant |
| Gaming | Steam, Proton, and controller support available through Discover and the Hardware Center |
| Windows coexistence | Windows partitions shown read-only in the file manager by default |

## First-boot experience (M4.5)

A short wizard: language, keyboard, time zone, network, user account, privacy choices, optional app bundles (Office, Gaming, Creative, Development), and a link to the Hardware Center.

## Customisation

All standard KDE customisation remains: themes, panels, widgets, shortcuts, virtual desktops, tiling. A **Reset to LinDoes defaults** option restores the shipped layout. Advanced users can use Toolbx containers, Flatpak overrides, and rebasing to other bootc images.
