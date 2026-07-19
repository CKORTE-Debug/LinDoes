# ADR 0002: M1 Technology Stack — C#/.NET 10 with Native Windows Device APIs

Status: Accepted

## Context

M1 is the read-only Windows Migration & Compatibility Assistant. Its first technical requirement is broad, reliable hardware discovery on Windows using stable hardware identifiers that can later be mapped to Linux compatibility data.

The project needs a stack that:
- exposes the actual Windows Plug-and-Play device tree;
- can access native Windows hardware APIs;
- supports fast iteration and testing;
- does not force the project into an early C++ or Rust systems-code commitment;
- keeps scanning/data models independent of the eventual UI.

## Decision

Adopt the following stack for M1:

- **Language/runtime:** C# / .NET 10 LTS.
- **Native Windows access:** generated/native bindings where practical, such as CsWin32, rather than maintaining large handwritten P/Invoke surfaces.
- **Primary hardware enumeration:** Windows SetupAPI and Configuration Manager (`CfgMgr32`).
- **Supplemental high-level inventory:** CIM/WMI where useful, but never as the sole source for hardware identity.
- **Specialist enrichment later in M1:** DXGI/DXCore, DisplayConfig, MMDevice/Core Audio, networking, storage, or other platform APIs only when a concrete feature requires them.
- **Architecture:** platform-specific scanner -> normalized common model -> compatibility providers.
- **Compatibility data:** simple version-controlled schemas/data initially.
- **UI:** a thin .NET desktop frontend, deliberately decoupled from hardware scanning and core models.
- **Privileges:** non-elevated by default. Missing or restricted information should degrade gracefully instead of triggering automatic elevation.

The first implementation spike should enumerate present PnP devices, retain raw instance/hardware IDs, normalize PCI and USB identifiers where possible, and output deterministic JSON.

## Consequences

Positive:
- broad Windows hardware visibility;
- stable IDs suitable for future Linux compatibility matching;
- good iteration speed for a small project using Codex;
- native Windows APIs remain available;
- scanner and data model can be reused independently of the UI.

Negative:
- M1 is Windows-specific at the scanner layer;
- some capabilities will still require specialist APIs later;
- future Linux-side components may use different implementation languages or frontends.

## Constraints

- M1 remains read-only.
- The scanner must not depend on the UI framework.
- Do not alter disks, boot configuration, BitLocker, firmware, drivers, or Windows settings.
- Do not build a generalized plugin framework until real implementations justify it.

## Alternatives considered

### WMI/CIM only
Rejected as the primary enumeration strategy because it is not sufficient for the project's low-level hardware-identity and compatibility goals.

### Rust or C++ first
Deferred. They may be appropriate later for isolated low-level or safety-critical components, but add complexity without a clear M1 benefit.

### Let the cross-platform UI framework determine architecture
Rejected. Hardware scanning and compatibility models must remain independent of the frontend.
