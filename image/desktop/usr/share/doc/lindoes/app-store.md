# LinDoes app store

LinDoes uses KDE Discover as its app store.

- Applications: the full Flathub catalog (Flatpak), enabled on first boot by `lindoes-flathub.service`.
- Plasma add-ons: themes, widgets, and wallpapers through the KDE store backend.
- Firmware: device firmware updates through fwupd (LVFS).
- The operating system itself updates as a whole image (bootc), not through individual packages.

Apps run sandboxed with per-app permissions and stay separate from the read-only base system.
