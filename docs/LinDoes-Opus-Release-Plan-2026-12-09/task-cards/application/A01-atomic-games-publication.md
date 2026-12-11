# A01 — Publish one coherent Games report

## User outcome and authorization

Refreshing Games, changing importance, and reading Overview always describe the same report. An unsuccessful refresh keeps the previous results and their original timestamp.

This is a proposed corrective task. Implement only when selected by the coordinator for the active milestone. Follow [TASK-CONTRACT.md](../../TASK-CONTRACT.md), the complete assigned issue, and supplied canonical summaries. If live Drive is unavailable, report that limitation and give the coordinator a canonical update; never claim an update occurred.

## Existing code and evidence

Start in `src/LinDoes.MigrationAssistant.Application/GamesPageViewModel.cs`, `OverviewPageViewModel.cs`, and `tests/LinDoes.MigrationAssistant.Application.Tests/GamesPageViewModelTests.cs`. Compare the publication pattern already used by Hardware and Windows Readiness.

At audited commit `401e24e12bfc13cd709c231b0e0d8f931d0f7213`, a synthetic replacement from App 10 to App 20 raised a Games notification while Highlights still contained App 10 and the lifecycle still described the previous report. Overview recomposes on those notifications. This proves inconsistent observer state; visible flicker was not demonstrated. The existing atomic-replacement test examines only the states before and after awaiting the scan.

## Prerequisites

Record the actual base commit and confirm the defect still exists. Read the selected issue, relevant cumulative review findings, and existing scan/failure/importance tests. Keep Core and Application independent of WPF; retain the shared scan coordinator. No UI framework, provider redesign, or new scan concurrency is needed.

## Implementation sequence

1. Add a regression that captures every relevant property notification during successful replacement and checks a coherent snapshot inside the callback.
2. Separate assignment from notification. Prepare the replacement, then assign the session, complete projection, completion timestamp, success/error state, and completed scan lifecycle before raising success notifications.
3. Retain prior results throughout scanning. On failure, keep their data and completion timestamp, clear busy state, and publish the existing safe failure message. Avoid duplicate success notifications in `finally`.
4. Make importance changes publish their whole replacement coherently, including the announcement. Preserve importance only for surviving App IDs after rescans; do not rescan or change the completion time for importance edits.

## Meaningful verification

Cover first success, replacement, failed refresh, retry, importance changes, and Overview observing the replacement. Assert provider invocation counts and serialization behavior. Run the affected Application suite and applicable Windows desktop smoke; explicitly separate Linux unit results from Windows UI evidence. C-017 records historical web-address stripping by the agent GitHub write channel. If UI edits become necessary, preserve that policy: verify the current channel, use the accepted C# WPF pattern for new views, and read back existing XAML namespace lines after writes.

## Completion receipt

Return the issue/title; base and tested head SHAs; changed files; acceptance matrix; exact commands, results, and warning changes; observer-regression evidence; Windows verification status; remaining limitations; and the canonical delta for the coordinator. Unverified acceptance rows remain explicitly open.
