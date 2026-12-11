# A02 — Make shared display names safe to present and export

## User outcome and authorization

Users can read and intentionally share a report without a hostile game title or imported device description exposing a local path. Legitimate localized names remain readable in the UI and accessibility labels.

This is a proposed corrective task, executable only when selected for the active milestone. Follow [TASK-CONTRACT.md](../../TASK-CONTRACT.md), the complete issue, and supplied canonical summaries. Report unavailable Drive access and hand a factual canonical delta to the coordinator; do not fabricate record updates.

## Existing code and evidence

Inspect `src/LinDoes.MigrationAssistant.Application/GamesPageViewModel.cs`, `ReportExportComposer.cs`, the existing hardware presentation/privacy helpers, `src/LinDoes.LiveProbe/LiveComparison.cs`, and their tests. Trace names from `WindowsSteamInventoryProvider.cs` through highlights, Overview, expanded details, automation text, and exported Markdown.

At audited commit `401e24e12bfc13cd709c231b0e0d8f931d0f7213`, the synthetic name `C:\Users\AuditPrivateIdentity\private-note.txt` survived game presentation, migration Markdown, and live-comparison Markdown. This demonstrates an uncovered presentation boundary, not an observed real-user leak or automatic upload. Markdown escaping protects formatting; it does not remove private content. Windows hardware already has a safer presentation projection worth reusing.

## Prerequisites

Reconfirm the affected paths on the actual base. Identify which outputs are shareable presentations and which are explicitly raw local diagnostics. Preserve that distinction and existing matching identifiers. Do not modify scanner evidence or silently change a raw diagnostic contract to fix presentation.

## Implementation sequence

1. Define a small, shared, framework-neutral public-name policy at an existing appropriate layer. Specify path, control-character, empty-value, and length handling; return a stable safe fallback such as `Steam app 123` or a normalized device label when necessary.
2. Apply it before constructing visible names, highlights, accessibility labels, announcements, and shareable exports. Cover imported hardware descriptions in live comparison. Avoid independent inconsistent sanitizers in each view.
3. Preserve ordinary Unicode, Japanese titles, punctuation, and legitimate slash-containing names. Do not transplant a provider-text blacklist that rejects normal titles containing words such as “Cookie” or “Account.”
4. Keep Markdown escaping after projection, local-only scanning, explicit export, and safe error messages. Do not add telemetry, automatic uploads, or a framework dependency.

## Meaningful verification

Use synthetic markers in Windows, UNC, and POSIX paths; multiline/control input; empty and oversized names. Assert marker absence from every identified shareable surface and automation string, alongside readable normal-name cases. Exercise both report export and live comparison. Run affected Application/Core/LiveProbe tests; record Windows accessibility checks separately. C-017 records historical web-address stripping by the agent GitHub write channel. Preserve its UI policy: verify current channel behavior, use C# WPF for new views, and read back existing XAML namespace lines after writes.

## Completion receipt

Return issue/title, base/tested head SHAs, changed boundaries, acceptance matrix, commands/results, warning changes, sanitized synthetic output examples, manual verification status, limitations, and the coordinator's canonical delta. Do not claim arbitrary personal information can always be recognized from unrestricted text.
