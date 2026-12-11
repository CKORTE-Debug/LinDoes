# A04 — Deliver a portable profile and runnable Windows assistant

## User outcome and authorization

A Windows user runs a versioned assistant without a repository checkout or SDK, reviews a minimal local migration profile, and saves it explicitly. Linux tooling can read that profile and preview supported choices without applying system changes.

These are separate, selectable deliverables. M1.5 profile work and packaging require selection under the active milestone; later installation or first-boot execution is not authorized here. Follow [TASK-CONTRACT.md](../../TASK-CONTRACT.md), the complete issue, and supplied canonical summaries. If Drive is unavailable, report the limit and send the coordinator the canonical delta; never invent updates.

## Existing code and evidence

Inspect Application's `ReportExportComposer.cs`, `src/LinDoes.LiveProbe/LiveProbeCli.cs`, `src/LinDoes.MigrationAssistant.Desktop/LinDoes.MigrationAssistant.Desktop.csproj`, and `.github/workflows/dotnet.yml`. Reuse portable Core/Application boundaries and the existing explicit export interaction.

At audited commit `401e24e12bfc13cd709c231b0e0d8f931d0f7213`, raw inventory import read entire files without a byte budget; raw hardware objects include identifiers unsuitable for a minimal profile. Windows instructions required source and an SDK; the workflow published the Linux probe rather than a user-oriented Windows assistant release. These findings require rechecking on the selected base. The supplied reference parser is illustrative code, not accepted production integration or execution authority.

## Prerequisites

Confirm the selected profile fields, app-choice catalog, supported Windows versions/architectures, and release channel. Apply A02's safe presentation boundary. App alternatives depend on the selected A03 work; do not ship unsupported placeholder choices. Keep the legacy diagnostic import contract distinct.

## Implementation sequence

1. **Portable contract:** introduce a dedicated versioned allowlist model for important games, chosen alternatives, minimal hardware summary, and locale/input/time-zone preferences. Bound bytes, depth, items, and strings; validate IDs, duplicates, versions, and fields. Exclude usernames, paths, serials, credentials, commands, and disk-operation instructions.
2. **Windows export:** preview exactly the safe content being saved. Handle cancellation and write errors without losing the report. Retain explicit, local export; no automatic synchronization.
3. **Import preview:** validate before planning; resolve tokens against trusted local catalogs and actual platform capabilities. Show unsupported choices explicitly. A profile or “review required” flag never authorizes execution. Future executors need separately selected scope and must revalidate the reviewed plan and target state.
4. **Windows package:** publish a versioned artifact with source revision, included catalogs, integrity metadata, and clear prerequisites. Verify clean standard-user launch without an SDK. Never label an unsigned artifact signed.

## Meaningful verification

Test round trips, malformed/oversized input, version rejection, duplicate IDs, invalid preferences, private markers, export cancellation, and deterministic previews with no side effects. Test the actual packaged artifact on supported Windows. C-017 records historical web-address stripping by the agent GitHub write channel. Preserve its policy: verify current channel behavior, build new WPF views in C#, and read back edited XAML namespaces. Compilation does not prove accessibility or hardware readiness.

## Completion receipt

Return issue/title, base/tested SHAs, schema and artifact versions, acceptance matrix, exact commands/results, warning changes, artifact checksum, clean-machine evidence, remaining manual gates, limitations, and canonical delta. Report each deliverable separately.
