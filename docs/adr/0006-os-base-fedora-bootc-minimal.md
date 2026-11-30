# ADR 0006 — LinDoes OS base: our own image built from Fedora's minimal bootc base

- Status: accepted
- Date: 2026-11-30
- Deciders: owner (base choice and milestone order), dev lead (implementation approach)
- Resolves: OQ-001

## Context

LinDoes is a general-purpose desktop that must be safe to update, easy to recover, and approachable for Windows users, while keeping the base system lean and hardware support honest. The Product Vision forbids writing a new kernel or forking major projects unnecessarily and asks us to integrate existing Linux projects first.

Options considered:

1. **Build our own base from source.** Rejected: KDE's own image-based distribution is still alpha after two years and is now weighing compiling its base from source; this is far beyond the value LinDoes adds.
2. **KDE Linux.** Closest in vision, but alpha and explicitly offers very limited customisation of the base OS.
3. **openSUSE Kalpa.** Alpha and rolling-release.
4. **Universal Blue images (Aurora, Bazzite) as the base.** Mature and feature-rich, but we would inherit another project's opinions and dependency.
5. **Our own image on Fedora's bootc tooling, starting from Fedora's minimal manifest.** Chosen.

## Decision

1. LinDoes is a bootable container image built with Fedora's bootc tooling. Updates are whole-image and transactional; the previous deployment stays available for rollback.
2. The base is built from Fedora's own `minimal` manifest (`bootc-base-imagectl build-rootfs --manifest=minimal`), not from Fedora's server-oriented standard image and not from a third-party image. Everything above that is added by LinDoes in reviewed package lists.
3. Desktop: KDE Plasma (Wayland), SDDM, PipeWire, NetworkManager. Applications are delivered primarily as Flatpaks.
4. Layering, each independently testable in CI:
   - `lindoes-base`: minimal Fedora bootc root, LinDoes metadata only.
   - `lindoes-desktop`: Plasma desktop and core services.
   - later: hardware variants (for example an NVIDIA variant) and the LinDoes-specific layer (Hardware Center, migration tools).
5. LinDoes-specific components stay in their own layer and packages, so the Fedora base remains replaceable.
6. Proven community practice (notably Universal Blue's handling of NVIDIA drivers, codecs, and signed images) may be reused as technique, not as a base dependency.
7. Fedora version is pinned by build argument and moved forward deliberately after CI passes on the new release.

## Consequences

- We own package selection and quality, and every addition is visible in review.
- We carry the maintenance Fedora Kinoite and Universal Blue would otherwise do: codecs, NVIDIA, Secure Boot signing of out-of-tree modules, and release upgrades roughly yearly.
- Proprietary NVIDIA support cannot come from Fedora itself; it requires a separately built, signed variant (M4.3).
- Kernel drivers cannot be installed ad hoc on an image-based system. The Hardware Center (M3) must work through image variants, system extensions, and Flatpaks rather than traditional package installs.
- The M2 live probe and M1 Windows assistant are unaffected.

## Follow-up

See the M4 stages in `docs/ROADMAP.md`.
