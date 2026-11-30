# ADR 0005 — M2 live USB compatibility test via a self-contained probe on stock live sessions

- Status: accepted
- Date: 2026-11-30
- Deciders: owner (milestone activation), dev lead (approach)

## Context

M2 aims to validate real Linux operability on the user's machine before migration. The LinDoes distro base, image technology, and desktop environment are still undecided (OQ-001, M4). M1 already produces a normalized Windows PnP inventory with PCI/USB identifiers.

## Decision

1. M2 does not build a custom LinDoes live image. The user boots any mainstream live session (for example Fedora Workstation or Ubuntu Desktop) in try mode.
2. LinDoes ships `lindoes-live-probe`, a self-contained single-file linux-x64 .NET executable published by CI as a build artifact.
3. The probe is read-only and unprivileged. It reads only `/sys`, `/proc/sys/kernel/osrelease`, and os-release. It never reads serial numbers, MAC addresses, host names, or user data, never writes, and never uses the network.
4. The probe reuses the shared normalized identifier model (bus, vendor, product) so Windows and Linux results compare directly (Architecture Principle 1).
5. Comparison vocabulary is deliberately modest: *Kernel driver bound*, *Present, no driver bound*, *Not detected in this live session*. A bound driver is recognition, not proof of full functionality.
6. All parsing goes through an `ISysfs` abstraction tested with in-memory fixtures; a Linux CI job additionally runs the probe against a real kernel.

## Consequences

- M2 is useful without resolving OQ-001.
- Results depend on the live image's kernel and firmware packages, which may differ from the eventual LinDoes image. The report states the kernel and distribution so results can be interpreted.
- Interactive checks (audio playback, Wi-Fi association, suspend) are not automated in this slice; they belong to later M2 work or the owner checklist.

## Alternatives considered

- Custom LinDoes live image now: rejected; it presupposes the M4 base decision.
- Shell or Python script: rejected; it would duplicate the normalized model and be harder to test with the existing C# test infrastructure.
- Uploading results to a service: rejected; violates local-first privacy (D-011).
