# A03 — Provide useful, traceable migration advice

## User outcome and authorization

The assistant answers meaningful questions about a declared set of games, hardware capabilities, and Windows application alternatives, with clear limits and evidence dates. Everything outside the evidenced scope remains honestly unknown.

This card contains three separately selectable substeps, not one implementation authorization. Catalog maintenance and M1.5 app alternatives must be selected under the active milestone before coding. Follow [TASK-CONTRACT.md](../../TASK-CONTRACT.md), the complete issue, and supplied canonical summaries. Report inaccessible Drive records and provide the coordinator a proposed update; never claim an unsaved canonical change.

## Existing code and evidence

Inspect `data/game-compatibility/catalog.json`, `data/hardware-compatibility/catalog.json`, `src/LinDoes.MigrationAssistant.Core/GameCompatibilityCatalog.cs`, and Application's game/hardware report services. Read `docs/ROADMAP.md`, `docs/design/hardware-support-statuses.md`, and `docs/design/windows-apps.md` for accepted direction.

At audited commit `401e24e12bfc13cd709c231b0e0d8f931d0f7213`, both shipped catalogs contained zero records. This is an honest product data gap, not a matcher defect. An instrumented provider reproduced six catalog opens for six game lookups. No elapsed-time slowdown was measured. Windows app alternatives are accepted roadmap scope, not a completed implementation.

## Prerequisites

Recheck the selected base. Obtain the coordinator's named launch cohort and usable evidence sources. Record redistribution/usage terms before incorporating external data. Private owner inventories stay private unless explicitly approved for sharing. Preserve existing provenance, conflicts, freshness, and source-health semantics.

## Implementation sequence

1. **Evidence catalog PR:** document target identifiers and capabilities, then curate sourced records for that cohort. Include verification dates, scope, confidence, limitations, and matching identifiers. Separate basic recognition from battery, RGB, controller, audio, or other functional capabilities. Keep unsupported and unknown distinct; entry count alone is not acceptance.
2. **Per-scan loading PR:** load and validate an immutable indexed catalog snapshot once per scan. Reuse it throughout that report; acquire a fresh snapshot on the next explicit scan. Preserve missing/malformed source outcomes and time-based evidence evaluation. Importance edits perform no provider calls.
3. **M1.5 alternatives PRs:** add bounded, non-elevated local application discovery, then curated alternative recommendations and user choices. Preserve accepted routing: native alternatives, Proton for games, opt-in Bottles/Wine for evidenced suitable apps, and Office on the web where appropriate. Show workflow/file-format limits and “no good substitute”; reverify current compatibility. Reuse portable contracts and presentation patterns. Add the opt-in setup path in its separately selected first-boot/app-delivery task. This recommendation substep does not authorize automatic installation, data migration, Windows VM or Cloud PC integration.

## Meaningful verification

Validate provenance and malformed duplicate records while retaining legitimate conflicting evidence. Test unknown IDs, stale evidence, unavailable catalogs, one load per scan, changed data on refresh, and snapshot consistency. Test application ambiguity and incomplete discovery. Review a named user journey against actual sourced records. C-017 records historical web-address stripping by the agent GitHub write channel. Preserve its policy: verify the channel, use C# WPF for new views, and read back edited XAML namespaces and source references.

## Completion receipt

For each substep return issue/title, base/tested SHAs, acceptance matrix, source/terms inventory, dataset version, commands/results, warning changes, Windows/manual evidence, limitations, and canonical delta. Keep unselected substeps explicitly pending.
