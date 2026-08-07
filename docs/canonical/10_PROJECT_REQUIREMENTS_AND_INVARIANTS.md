# LinDoes Project Requirements and Invariants

This is a continuity summary. Current repository documents, accepted ADRs, the complete assigned issue, live code, and live tests remain authoritative.

## Product vision

LinDoes is intended to become a user-friendly, general-purpose Linux desktop/distribution.

Core principles:

- gaming, work, development, media, emulation, streaming, and daily desktop use are first-class;
- Windows coexistence, gradual migration, recovery, and eventual Linux removal are product concerns;
- ordinary workflows should be graphical and safe without removing advanced control;
- hardware support means retained capability, not mere device detection;
- optional hardware/workload support should not bloat the base system;
- compatibility analysis comes before migration or system mutation;
- unknown is better than a confident guess;
- finish the active milestone before expanding scope.

## Milestone gates

```text
M1  Migration & Compatibility Assistant — read-only MVP — ACTIVE
M2  Live USB Compatibility Test
M3  Hardware Center MVP
M4  Distro Image MVP
M5  Windows-Friendly Installer
M6  Boot & Recovery
M7  Linux Removal
```

Later milestones are planned direction, not current implementation authorization.

## M1 safety boundary

M1 is:

- read-only;
- local-first;
- non-elevated by default;
- non-destructive;
- non-remediating.

M1 must not:

- resize, create, delete, or format partitions/filesystems;
- write EFI variables or alter boot order/configuration;
- disable or change BitLocker;
- alter Secure Boot, firmware, drivers, Windows power settings, or system configuration;
- install Linux or create installation media;
- add telemetry or upload inventory without an explicit separately approved consent design.

## Hardware compatibility

Canonical states are exactly:

```text
full
partial
alternative_available
experimental
unknown
unsupported
```

Invariants:

- `unknown` means insufficient evidence;
- `unknown` is neither supported nor unsupported;
- raw detection and compatibility knowledge are separate;
- match state and capability status are separate;
- compatibility is capability-level;
- a device roll-up must not conceal a worse or unknown capability;
- unmatched devices must not fabricate an unsupported capability;
- claims should preserve safe provenance: source, verification/retrieval date, confidence, and matched identifier where available;
- missing provenance remains absent rather than fabricated.

## Game compatibility

Canonical statuses are exactly:

```text
BroadlyCompatible
CompatibleWithLimitations
Unknown
Incompatible
MultiplayerBlocked
ConflictingEvidence
```

Canonical user importance is exactly:

```text
Unspecified
Important
Critical
```

Invariants:

- `Unknown != Incompatible`;
- `ProviderUnavailable != incompatible`;
- `RateLimited != offline`;
- `SteamNotDetected`, `NoGamesReported`, and `Incomplete` are distinct inventory states;
- `ProviderUnavailable`, `MalformedResponse`, `RateLimited`, and `SuccessNoEvidence` remain technical/knowledge states and do not redefine compatibility;
- stale evidence remains usable evidence and, when displayed, must be visibly stale;
- `SuccessNoEvidence` is not provider failure;
- compatibility and source/knowledge health are separate;
- unknown future canonical notice/warning codes remain visible through a safe generic presentation rather than being dropped or causing failure;
- same-scope unresolved contradictions can be `ConflictingEvidence`;
- general compatibility plus a scoped multiplayer/anti-cheat blocker can coexist as a limitation;
- importance is explicit, session-only, keyed by Steam App ID, and never inferred from compatibility, name, size, install/content state, App ID, or library location;
- importance recomposition uses the existing Core ranker/composer/presentation pipeline without rescanning Steam or recalling providers;
- M1 collects no activity/playtime, scans no Steam `userdata`, and requires no Steam authentication/network access.

## Architecture

M1 technology:

- C# / .NET 10 LTS;
- SetupAPI and Configuration Manager as primary device enumeration;
- CIM/WMI as supplemental inventory only;
- specialist APIs such as DXGI where justified;
- non-elevated graceful degradation.

Dependency direction:

```text
Windows scanners/providers
        ↓
Core normalization, matching, and semantics
        ↓
typed framework-neutral Application orchestration
        ↓
framework-light view models
        ↓
WPF desktop views
```

Rules:

- Core never references WPF;
- Application never references WPF;
- Desktop does not call Windows APIs for domain work;
- Desktop does not launch CLI modes or parse CLI JSON as an internal API;
- CLI DTOs and JSON serialization remain CLI-specific;
- view/view-model code does not implement a second matcher, combiner, ranking, highlight, compatibility, roll-up, or provenance algorithm;
- avoid generalized DI/plugin/MVVM frameworks without a concrete current task need;
- a future Linux UI does not need to reuse WPF views; typed Core/Application contracts are the reusable boundary.

## Desktop and scan lifecycle

- M1 Windows desktop framework: WPF on .NET 10.
- Only expose navigation for production pages that actually work.
- Shell becomes visible before automatic initial scanning.
- Run native/local work off the UI thread.
- Allow one scan at a time.
- Disable the relevant refresh command while scanning.
- Show a truthful busy state before first completion.
- Keep the previous completed report visible during refresh and label it as previous data.
- Publish trustworthy replacement results atomically.
- Do not show fake cancellation or force-abort synchronous/native scanners.
- On unexpected failure, retain previous data and show a safe generic error.
- Do not convert programming/provider failures into fake empty, unknown, or unsupported results.
- Large Games and Hardware collections require WPF virtualization/container recycling.

## Report truthfulness

- Do not present a compatibility/readiness percentage that implies installation safety.
- Do not say or imply “everything will work” from incomplete evidence.
- Prefer evidence-bounded language such as “No known blockers in available data.”
- Absence of a known blocker is not proof of complete compatibility or install safety.

## Privacy contract

Normal UI, expanded details, automation names, error states, and privacy-safe report output must not expose:

- Steam installation/library/content paths;
- Windows usernames or profile paths;
- unrelated drive letters or local filesystem paths;
- Steam user/account identifiers;
- credentials, cookies, tokens, or secrets;
- provider `Detail`;
- raw exception text;
- `RawStatus`;
- `RawEvidence`;
- unsafe source references;
- raw device instance paths or unsafe raw hardware-ID collections;
- CLI-only raw DTO fields.

Allowed when demonstrably safe and relevant:

- public Steam App ID as a game/catalog identifier;
- normalized PCI/USB/catalog identifier needed to explain a hardware match;
- normalized safe provenance such as provider/source, confidence, matched identifier, safe dataset version, verification/retrieval time, and stale state.

## Accessibility contract

- Keyboard reachability and operation for navigation, commands, selectors, filters, rows, and disclosures.
- Visible focus in ordinary and Windows high-contrast presentation.
- Explicit visible and screen-reader status text; no color-only meaning.
- No essential hover-only information or action.
- Native controls by default.
- Device-independent sizing and wrap/reflow at 100%, 150%, and 200% scaling.
- Virtualization must preserve keyboard and automation access to unrealized items.
- Hosted CI can validate build/startup/resource wiring but not real Narrator, high-contrast, full keyboard, or mixed-monitor DPI behavior.

## Delivery discipline

- The assigned issue is authoritative.
- Small, focused PRs only.
- Every acceptance criterion maps to implementation and verification.
- Passing tests are necessary but not sufficient.
- PR descriptions contain the full acceptance matrix and honest limitations.
- No placeholder buttons, fake data, silent mock fallback, or fake completion.
- Do not mark broad backlog items complete for an incremental slice.
