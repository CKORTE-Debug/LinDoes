# LinDoes OS image

The LinDoes operating system is built as a bootable container image on Fedora's bootc tooling (ADR 0006).

| Target | Contents |
| --- | --- |
| `lindoes-base` | Root file system built from Fedora's own `minimal` bootc manifest, plus LinDoes release metadata. Nothing desktop-specific. |
| `lindoes-desktop` | `lindoes-base` plus the packages in `packages/desktop.txt` (KDE Plasma, SDDM, NetworkManager, firmware, PipeWire, Flatpak). Boots to the graphical login. |

Rules:

- Add packages only through the lists in `packages/`, one per line, so every change is reviewed.
- Keep `lindoes-base` minimal. Anything only a desktop needs goes in the desktop layer.
- Both targets must pass `bootc container lint`.
- The Fedora version is the `FEDORA_VERSION` build argument and is bumped deliberately.

CI (`.github/workflows/os-image.yml`) builds both targets, lints them, and checks the desktop contents. It does not yet publish images or produce installable media; that is milestone M4.4.

Local build (Linux with rootful podman):

```bash
sudo podman build --cap-add=all --security-opt=label=type:container_runtime_t \
  --device /dev/fuse --target lindoes-desktop -t lindoes-desktop image
```
