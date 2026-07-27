# M1 graphical migration report: architecture and UX contract

Status: Approved design for implementation

Date: 2026-07-25

Related decision: [ADR 0004](../adr/0004-m1-desktop-ui-framework.md)

## Goal and boundaries

The first graphical report answers four user questions without changing the PC:

1. **Overview / migration summary:** what needs attention before considering migration?
2. **Hardware compatibility:** which capabilities are full, partial, replaceable, experimental, unknown, or unsupported?
3. **Games:** what is known about each local Steam title, especially games the user says matter?
4. **Windows readiness:** what did the read-only firmware, storage, and BitLocker scan observe?

This is a presentation and orchestration contract, not a production GUI implementation. It adds no export, PDF/HTML, live compatibility networking, Steam authentication, userdata/playtime scan, preference persistence, installer/updater, elevation, disk/partition/EFI/BitLocker/boot mutation, or Linux frontend.

## Dependency direction and ownership

The dependency direction is one-way:

```text
Windows scanners/providers
       ↓
Core models
       ↓
report composition/presentation
       ↓
UI orchestration/view models
       ↓
desktop views
```

- **Windows scanners/providers** collect read-only hardware, system, Steam, and readiness facts and obtain compatibility provider results.
- **Core models** own normalized facts, compatibility states, provenance, provider outcomes, `GameImportance`, ranking, highlights, and conservative combination rules.
- **Report composition/presentation** turns typed inputs into a frontend-neutral complete report and canonical notices. Hardware and readiness will need equivalent composition/presentation contracts where they do not yet exist.
- **UI orchestration/view models** initiate/cancel a scan, retain session choices, request recomposition, and map canonical presentation records to localized display text and commands. They may filter a view, but may not recompute compatibility, ranking, or highlights.
- **Desktop views** bind WPF controls to view models and own only interaction/layout concerns.

The GUI must call typed application/Core APIs. **It must not launch the CLI or parse CLI JSON to consume LinDoes data.** JSON is a CLI projection, not the in-process application contract.

### Orchestration to extract later, narrowly

`GameReportCli.BuildReport` currently performs reusable work: collect Steam inventory, construct the curated offline provider, discard invalid zero App IDs for report input, create priority candidates, call `GamePriorityRanker`, combine provider results, compose the report, and build its presentation. `GameReportCli.Project` and JSON options are CLI-specific and stay in the CLI.

A GUI implementation issue should extract the reusable sequence into a small application/report service accepting typed scanner/provider inputs, importance selections, and activity options, then returning typed report/presentation data. Hardware matching plus hardware/system/readiness collection will likewise need a single typed report coordinator. This issue intentionally performs no broad refactor; extraction should occur only when the first GUI integration makes the required boundary concrete.

## Shell and navigation

Use one resizable window with a persistent left navigation rail (or top navigation when narrow) in this order:

1. Overview
2. Hardware
3. Games
4. Windows readiness

The content header states the scan time and whether data is complete. A global “Scan again” command is read-only and clearly describes that it re-reads local state. Scanning displays determinate progress only when real progress is available; otherwise it shows an indeterminate busy state with screen-reader text.

Navigation selection, page headings, banners, status chips, and disclosure controls expose programmatic names and states. Keyboard focus moves to the page heading after deliberate navigation, not during passive updates. There are no production placeholder actions.

### Scan lifecycle

- **Initial scan:** the shell becomes visible first, then starts the first scan automatically. Until a complete report exists, the shell shows an honest busy state rather than empty compatibility results.
- **One scan at a time:** while a scan is active, “Scan again” is disabled and another initial/refresh request cannot start duplicate or concurrent scanner/provider work.
- **Refresh:** the last completed report remains visible and is labelled “Previous scan” with its scan time until a replacement report completes. The UI does not merge in-progress and completed snapshots. A successful replacement is published atomically as the new completed report.
- **Cancellation:** current synchronous/native scanners do not promise cancellation. Show a Cancel action only for orchestration operations that actually accept and honor cooperative cancellation; never imply that closing a progress surface force-stops native work. Closing or abandoning the UI must discard unpublished work and must not convert an interrupted or partial operation into false completed results.
- **Partial failure:** an orchestrated scan may publish a completed but incomplete report only when typed results/notices identify which sections failed and preserve successful sections. A failure that prevents trustworthy report composition keeps the previous report visible and presents a prominent scan error; it does not replace known data with synthetic `unknown`, unsupported, or empty results.

## Overview / migration summary

The Overview is a prioritized index into evidence, not a percentage score and not an “install ready” promise.

- A plain-language heading says either **Needs attention**, **Some information is unknown**, or **No known blockers in the available data**. The final phrase never means all hardware or games are supported.
- An **Important attention** list shows Core-produced game highlights first (Critical before Important, preserving Core order), known unsupported hardware capabilities, and material Windows-readiness warnings. Every item links to its detail page and supplies text such as “Critical game — incompatible,” not color alone.
- A **Coverage and source health** region separately reports incomplete hardware/Steam/readiness inventory, unknown compatibility, unavailable providers, rate limiting, degraded sources, and stale evidence. Source health never changes the compatibility label.
- Four summary cards link to Hardware, Games, Windows readiness, and data-coverage details. Counts use canonical report values and must not be converted into a support percentage.
- If nothing is highlighted, say “No known attention items in the available data,” followed by any coverage limitations. Never say “Everything will work.”

## Hardware compatibility

Hardware is grouped by device and then by capability; a device-level roll-up must not hide a worse or unknown capability. The default list shows device name when available, normalized identifier, match state, and capability rows. Details disclose source, last-verified date, confidence, exact matched identifier, and notes.

The six hardware capability states are preserved exactly in data and filters:

| Core value | Visible label | Required screen-reader state text | Meaning |
|---|---|---|---|
| `full` | Full | “Compatibility: Full” | Available evidence supports the complete named capability. |
| `partial` | Partial | “Compatibility: Partial” | Some of the named capability works; limitations remain. |
| `alternative_available` | Alternative available | “Compatibility: Alternative available” | The original behavior/tool is not fully available, but evidence identifies an alternative. |
| `experimental` | Experimental | “Compatibility: Experimental” | Support is not established/stable enough for a stronger claim. |
| `unknown` | Unknown | “Compatibility: Unknown” | There is insufficient evidence; this is not unsupported. |
| `unsupported` | Unsupported | “Compatibility: Unsupported” | Credible evidence says the named capability is not supported. |

Status uses label text plus icon/shape; color is secondary. Unknown devices show their normalized/raw identity where safe and “No matching compatibility record,” not a synthetic unsupported capability. Provenance absence on `unknown` remains honest rather than fabricated.

Filters may select these exact states and search visible device/capability text. Filtering changes only visibility, never compatibility or summary truth. Large device/capability collections use a virtualized list with bounded item templates.

## Games

### List and detail

The Games page begins with inventory and coverage notices from `GameCompatibilityReportPresentation`, then a virtualized list ordered by Core `OverallRank`. Each row contains name (or “Unknown title”), Steam App ID, importance selector, compatibility label, knowledge/source-health text, and an accessible details expander.

Compatibility distinctions remain the exact Core enum values:

| Core value | Visible label | Concise meaning |
|---|---|---|
| `BroadlyCompatible` | Broadly compatible | Credible general evidence indicates broad Linux/Proton operation without important caveats. |
| `CompatibleWithLimitations` | Compatible with limitations | It may work, but limitations, manual steps, performance/mode restrictions, or a scoped blocker matter. |
| `Unknown` | Unknown | Evidence is absent or insufficient; **not incompatible**. |
| `Incompatible` | Incompatible | Credible general evidence indicates the relevant Linux/Proton use case is blocked or nonfunctional. |
| `MultiplayerBlocked` | Multiplayer blocked | Multiplayer/online is blocked; this does not by itself claim single-player is incompatible. |
| `ConflictingEvidence` | Conflicting evidence | Credible evidence disagrees within a relevant scope and cannot be honestly collapsed. |

Normal report UI, including every expanded detail view, is privacy-safe progressive disclosure—not permission to reveal raw diagnostic data. It must not display provider `Detail`, raw exception text, personal or local filesystem paths, usernames, Steam user/account identifiers, credentials, cookies, tokens, `RawStatus`, or `RawEvidence`. A public Steam catalog App ID may appear only where it is the privacy-safe game or matched catalog identifier; it must never be combined with an account identifier.

Expanded details may show only privacy-safe normalized provenance: provider, source, confidence, matched identifier, dataset/version, retrieval or verification time, stale state, and canonical diagnostic/notice codes. A scoped multiplayer blocker remains visible alongside a broader limitation result. Any future diagnostic or log-export capability requires a separate explicit privacy contract and remains out of scope here.

### Compatibility is separate from knowledge and source health

Every game has two independent presentations:

1. **Compatibility:** one of the six values above.
2. **Knowledge/source health:** Core presentation state and notices such as no evidence, not evaluated, sources unavailable, sources degraded, provider unavailable, malformed response, rate limited, or stale evidence.

The UI follows these invariants:

- `Unknown` does not mean `Incompatible`.
- `ProviderUnavailable` does not mean `unsupported` or incompatible.
- `RateLimited` is a provider-specific temporary refusal, not “offline.” Other local/provider evidence remains usable.
- `stale` evidence is older than policy, not invalid. Retain its compatibility and provenance while displaying the stale warning.
- `SuccessNoEvidence` means a provider answered but lacked usable evidence; it is not provider failure.
- Partial/degraded coverage is stated adjacent to any summary based on it.

Compatibility and source-health indicators must occupy separate labelled fields and expose separate screen-reader text. The UI never derives one from the other.

Canonical presentation severity controls the notice treatment, not the compatibility result:

| Presentation severity/condition | UI treatment |
|---|---|
| `Info` | Informational inline text or an unobtrusive information banner. |
| `Warning` | A clearly visible warning beside the affected section/row and, when report-wide, in the report notice region. |
| `Error`, or a blocking scan condition | A prominent error presentation identifying what could not be completed and whether previous data remains visible. |

A technical notice never relabels a compatibility result: an `Error` is not automatically incompatible, and an incompatible result is not automatically a technical `Error`.

### Game importance interaction

Each game row and detail page exposes one single-choice selector labelled “Importance” with exactly:

- `Unspecified` — default; no user-priority reason.
- `Important` — the game matters and known blockers should be highlighted.
- `Critical` — the game is a migration blocker for this user and known blockers receive the strongest prominence.

Use a keyboard-operable combo box or radio group. It exposes the current choice and a short explanation to screen readers. Changing a value updates the session model keyed only by Steam App ID, then requests report recomposition with `GamePriorityCandidate.UserImportance`. Recomposition must call the existing `GamePriorityRanker`, `GameCompatibilityReportComposer`, and presentation builder. The UI then consumes the returned `OverallRank`, priority reasons, and `GameCompatibilityHighlight` records. **The view/view model must not sort importance itself or implement a second highlight/ranking algorithm.** During recomposition, preserve focus on the changed game's importance control and announce the updated summary through a non-interrupting live region.

M1 importance selection is **session-only**. Choices live in memory for the current application process and reset to `Unspecified` when the application closes. The page explains this near the selector: “Importance choices are kept for this session only.” This avoids an unrequested local preference/data-retention mechanism. Persistence may be designed later, but is not implemented by this issue.

### Future opt-in activity signal

M1 collects no playtime or activity and does not inspect Steam userdata. The first UI passes `GamePrioritizationOptions.ActivityDisabled`; `ReliablePlaytimeMinutes` and `ActivityRank` remain null.

A future, separately approved opt-in collector could supply a reliable activity value to the existing `GamePriorityCandidate` and enable the existing activity option. Consent, source authorization, privacy, failure behavior, and retention would require their own design. The Games UI could then show an independently labelled “Activity priority” reason and allow it to coexist with explicit importance. Absence or refusal of activity data must not block the report, change user importance, or be treated as provider/compatibility failure.

## Windows readiness

This page reports observation, not remediation:

- **Firmware:** UEFI/legacy/unknown boot mode and Secure Boot enabled/disabled/not applicable/unknown.
- **Storage:** disk number, size, GPT/MBR/raw/unknown style, boot/system/offline/read-only observations, and expandable partition summary.
- **BitLocker:** per-volume type, protection, conversion, and lock observations, including unknown values.
- **Scan notices:** incomplete or unavailable query warnings shown beside the affected section and in the page summary.

Use neutral terms: “Detected,” “Unknown,” and “Could not read,” not “safe,” when Core has not produced a readiness conclusion. BitLocker being on is an observed state, not an instruction to disable it. There are no fix, unlock, repartition, firmware, boot, or elevation actions. Disk/partition identifiers are readable but secondary so the page remains useful to non-experts.

## Offline and incomplete-data behavior

The UI renders the existing typed inventory states, coverage, knowledge states, provider outcomes, and notice codes; it does not invent replacement meanings.

- Local hardware/readiness/Steam results remain visible when a compatibility source is unavailable.
- `SteamNotDetected`, `NoGamesReported`, and `Incomplete` each receive their own message and suggested non-mutating next step; they are not a common empty state.
- Report-wide warnings summarize affected counts; row-level warnings identify the affected provider/game.
- Stale evidence remains displayed with its date/source and warning.
- Unknown notice codes are shown as a generic “Additional data warning” with a diagnostic code, not dropped.
- The scan timestamp describes when LinDoes scanned. It is never substituted for a provider's retrieval or verification timestamp.

## Accessibility and responsive layout contract

Accessibility is a release requirement, not a color/theme polish task:

- **Keyboard:** every action, navigation item, importance selector, filter, and disclosure is reachable and operable without a pointer. Tab order follows the visual/logical order; arrow-key behavior follows native control conventions; no keyboard traps exist.
- **Visible focus:** all interactive elements retain a high-contrast focus indicator in default, light, dark, and Windows high-contrast themes. Focus is not conveyed by color alone.
- **Screen reader:** headings and landmarks structure each page. Controls have programmatic names, roles, current values, expanded/selected states, and concise descriptions. Status text is explicit (for example, “Compatibility: Unknown; Source health: Provider unavailable”), and meaningful changes are announced without repeatedly interrupting reading.
- **No color-only status:** every status combines visible text with an icon/shape; charts are not the sole representation. Icons have accessible names when meaningful and are hidden from automation when decorative.
- **No hover-only content:** no essential information or action may require pointer hover. Tooltips may repeat or supplement content, but the same status, explanation, provenance, and action must be keyboard- and screen-reader-accessible without hover.
- **Scaling:** layouts use device-independent sizing, wrap/reflow rather than clip, and do not encode status text into bitmaps. Support 100%, 150%, and 200% scaling and mixed-DPI monitor changes. Text remains usable with increased Windows text size; horizontal scrolling is avoided for primary content.
- **Motion and timing:** no timed interaction is required. Indeterminate scan animation respects system animation preferences where framework support permits and always has textual busy state.
- **Virtualization:** Games and potentially large hardware lists use WPF virtualization/container recycling. Automation and keyboard navigation must continue to work for unrealized items; test with a representative large library.

Native WPF controls are the default because they provide established keyboard and automation behavior. Any custom status control must expose equivalent automation properties and state text.

## View-model contract and test seams

The first implementation should keep view models framework-light and inject a typed report orchestration interface. Expected state includes scan lifecycle, the latest typed report, selected page/filter, and the session importance map. Commands initiate a scan, navigate, filter, change importance, and expand details; they do not call Windows APIs directly.

Verification should include:

- unit tests that importance changes pass through Core and returned order/highlights drive the view model;
- tests covering every hardware and game compatibility label;
- tests proving compatibility and provider health remain independent for unavailable, rate-limited, stale, conflicting, and no-evidence cases;
- tests for Steam absent, no games, incomplete inventory, unknown hardware IDs, and unavailable readiness sections;
- Windows UI accessibility checks with keyboard, Narrator, high contrast, and scaling;
- a large-list check confirming virtualization and stable focus;
- regression runs of existing Core, Windows-native, and CLI suites.

No automated test should weaken or duplicate Core's ranking/combination assertions. View-model tests verify delegation and projection.

## Testing and CI contract

When the WPF project is added, Windows CI must:

- restore and build the WPF UI project with the pinned .NET 10 SDK;
- run view-model and typed orchestration/service tests with synthetic/injected scanner and provider data;
- run a noninteractive WPF startup and resource-load smoke that opens the application shell against synthetic/injected data and fails on startup, XAML, binding-resource, or theme-resource errors; and
- keep business-behavior assertions in typed unit/service tests, with no pixel or screenshot assertions for compatibility, ranking, notices, or other business behavior.

Hosted GitHub runners are useful for deterministic build, service, and startup smoke checks, but they are **not** the authoritative validation environment for Narrator behavior, keyboard UX, mixed-monitor DPI changes, or high-contrast visual behavior. Those require focused testing on a real or interactively available Windows desktop, with results recorded for the supported product configuration.

## Deferred work

The following remain explicitly outside this design implementation: production views/navigation, export and privacy-safe export redaction, diagnostic/log export, PDF/HTML, external compatibility networking, Steam sign-in, userdata/playtime scanning, persisted importance/preferences, installer/updater, package/signing implementation, elevation, any Windows/disk/boot change, and a Linux frontend. Offline/error **implementation** remains pending even though this document defines how the first UI must present existing states.
