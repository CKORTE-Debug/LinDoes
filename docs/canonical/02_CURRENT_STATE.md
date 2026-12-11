# LinDoes Current State

Snapshot verified: 2026-12-04T18:00:00+09:00 (live GitHub)  
Repository: `CKORTE-Debug/LinDoes`  
Visibility: **public** (owner, 2026-12-03; D-025)  
Default branch: `main`

## Current goal

Reach the MVP defined in D-020. The active milestone is **M4 — LinDoes OS image** (D-019, ADR 0006), currently finishing **M4.3 Everyday desktop** and preparing **M4.4 Hardware coverage**.

## Live repository state

- `main` ends at merge commit `401e24e12bfc13cd709c231b0e0d8f931d0f7213` (PR #63).
- Open PRs: #64 (Issue #62 dependency-safe image trim, CI pending), #65 (VM visual verification, CI pending), #66 (this reconciliation). PR #5 is stale and must not be merged (C-003).
- Open issues: #62 (image size).
- Delivery record: `11_DELIVERY_HISTORY.csv`.

## Verification levels

Every capability is reported at the highest level of evidence that exists, and no higher.

| Level | Meaning |
| --- | --- |
| **Implemented** | Code or configuration is merged on `main`. |
| **CI-verified** | Automated checks prove the content exists (unit tests, Windows UI smoke tests, image content checks). Does not prove runtime behaviour. |
| **VM-verified** | Proven at runtime in the CI QEMU virtual machine (virtio devices, software rendering, no real GPU or peripherals). |
| **Manually verified** | Confirmed by a person on real hardware. **Nothing is at this level yet.** |

## Capability matrix

| Area | Capability | Implemented | CI-verified | VM-verified | Manually verified |
| --- | --- | --- | --- | --- | --- |
| M1 | Windows assistant: Overview, Games, Hardware, Windows Readiness pages | Yes | Yes (unit + WPF smoke tests on Windows CI) | n/a | No (OQ-007) |
| M1 | Privacy-safe Markdown export | Yes | Yes | n/a | No |
| M1 | Read-only CLI modes | Yes | Yes | n/a | No |
| M1 | Accessibility (Narrator, high contrast, scaling) | Partly | No (C-008) | n/a | No |
| M2 | `lindoes-live-probe` and Windows comparison | Yes | Yes (incl. run against the CI runner kernel) | n/a | No (checklist L) |
| M4.1 | Minimal Fedora bootc base (own package list, ~250 packages) | Yes | Yes | n/a | No |
| M4.1 | KDE Plasma desktop, Plasma Login Manager | Yes | Yes | Login screen reached and stays up | No |
| M4.1 | Discover app store, full Flathub catalog, fwupd | Yes | Content yes | Runtime Flathub enablement not separately asserted | No |
| M4.2 | Self-install to blank disk (`bootc install to-disk`) | Yes | n/a | Yes | No |
| M4.2 | Post-update health checks; update; manual rollback; automatic rollback after a broken update | Yes | n/a | Yes | No |
| M4.3 | Full codecs (FFmpeg, GStreamer, VA-API AMD/Intel) | Yes | Decoders/encoder present | Playback not tested | No |
| M4.3 | Japanese input (Fcitx 5 + Mozc), CJK and emoji fonts, all locales | Yes | Yes | Typing not tested | No |
| M4.3 | Printing, Bluetooth, power profiles | Yes | Packages and services enabled | No hardware in VM | No |
| M4.3 | LinDoes identity, Light/Dark/Gaming schemes, wallpapers, boot splash | Yes | Content yes | **Not yet visually verified** (PR #65) | No |
| M4.3 | Plasma desktop session for a real user | Yes | No | **Not yet** (PR #65 adds the gate) | No |
| M4.3 | Image size trim | In review (PR #64) | — | — | — |
| M4.4 | AMD/Intel graphics (Mesa), firmware | Yes (Fedora defaults) | Packages present | VM uses virtio, not real GPUs | No |
| M4.4 | NVIDIA proprietary driver with Secure Boot | **No** | — | — | — |
| M4.4 | Gamepads and major peripheral brands | Kernel/udev defaults only | No device matrix yet | Not possible in VM | No |
| M4.5–M4.8 | Gaming variant, live USB, installer and first-boot wizard, release channels and signing | **No** | — | — | — |
| M1.5 | Migration profile, Windows app alternatives | **No** | — | — | — |
| Post-MVP | Windows Apps VM add-on (D-022) | **No** (design only) | — | — | — |

## Known limitations

- Real hardware has never booted LinDoes. All OS evidence comes from the CI VM.
- Compatibility catalogs are conservative; no evidence means `unknown` (C-011).
- The desktop image is about 6.45 GB before the Issue #62 trim.
- Pre-existing .NET analyzer warnings remain (CA1416, xUnit3003, CS8631); tracked for a cleanup PR.
- Codex automated review hit its usage limit on PR #64 (2026-12-04); CI gates remain the primary verification.

## Immediate next steps

See `13_ACTIVE_TASK.md`.
