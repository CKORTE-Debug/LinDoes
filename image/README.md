# LinDoes OS image

The LinDoes operating system is built as a bootable container image on Fedora's bootc tooling (ADR 0006).

| Image | Built by | Contents |
| --- | --- | --- |
| `lindoes-base` | `build-base.sh` | Root file system composed from Fedora's own `minimal` bootc manifest, plus `base/` (LinDoes release metadata). Nothing desktop-specific. |
| `lindoes-desktop` | `Containerfile` | `lindoes-base` plus the packages in `packages/desktop.txt` (KDE Plasma, SDDM, NetworkManager, firmware, PipeWire, Flatpak). Boots to the graphical login. |

Rules:

- Add packages only through the lists in `packages/`, one per line, so every change is reviewed.
- Keep `lindoes-base` minimal. Anything only a desktop needs goes in the desktop layer.
- Both images must pass `bootc container lint`.
- The Fedora version is `FEDORA_VERSION` (default 45) and is bumped deliberately.

`build-base.sh` runs the Fedora composer in a privileged container because it starts `systemd-sysusers` inside bubblewrap, which fails inside an unprivileged container build. It then assembles the image with buildah, preserving ownership and extended attributes.

CI (`.github/workflows/os-image.yml`) builds both images, lints them, and checks their contents. It does not yet publish images or produce installable media (M4.4).

Local build on Linux (needs root, podman, and buildah):

```bash
sudo image/build-base.sh localhost/lindoes-base:latest
sudo podman build --build-arg BASE_IMAGE=localhost/lindoes-base:latest \
  -t localhost/lindoes-desktop:latest image
```
