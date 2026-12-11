# Shared execution contract for LinDoes task cards

Use this with one selected card. These are portable plain Markdown instructions, not installed skills or an assumption about Copilot prompt-file support. The user is using Opus through a Copilot Premium workflow; determine the actual tools available in that session without a new approval ceremony. Do not assume a model name grants filesystem, terminal, VM or hosted-agent access.

## 1. Establish the task

Read the complete assigned issue/task and unresolved review findings, relevant repository instructions and current canonical records. Inspect the actual source and current head. The 2026-12-09 packet is dated evidence; refresh it before integration. A task card supplements the original acceptance list and does not replace it.

Google Drive is canonical for project status/decisions. State any access limitation. If you cannot read or save it, do not claim you did; return the exact update for the coordinator and identify the dated context actually available. Follow the current owner instruction and repository policy for unresolved conflicts. Missing shell GitHub credentials alone do not prove that the product's GitHub tools are unavailable; AGENTS.md section 2A.1 describes the accepted task-text/checkout route.

Read the affected code, then summarize the outcome in one sentence and map every acceptance criterion to implementation plus verification. Treat observations, hypotheses, proposals and confirmed behavior separately.

## 2. Implement the whole selected outcome

Carry the task through implementation, meaningful tests, documentation and a reviewable diff. A plan-only response, unrelated cleanup, mock-only UI or increased test count does not satisfy an implementation assignment. Choose local design details yourself while preserving accepted product behavior and architecture.

Prefer existing mechanisms and narrow interfaces. Keep changes coherent enough to review; one outcome can span several files. Do not create a new generic framework for a future need.

Keep the one-primary-milestone rule and explicitly assigned corrective scope. Later roadmap tasks become implementation work when selected and eligible; this packet does not authorize every future feature. Do not expand package-removal scope or introduce new telemetry merely because it seems useful.

## 3. Preserve product boundaries

- Scanning and ordinary reports remain local, read-only and private by default.
- Keep unknown, provider failure, conflicting evidence and unsupported behavior distinct.
- Issue68 hardware Works/Partial/Doesn't work statuses require physical evidence.
- UI code must not manipulate disks/EFI or execute imported command strings.
- Profiles are preferences and public identifiers, not permission to choose disks or perform privileged actions.
- Preserve user settings, unrelated branch work and existing protections.
- Keep genuine Tier B/C confirmation, interruption/recovery and human-review requirements. Routine coding and canonical updates do not need repeated permission.
- Follow the existing owner merge/publishing authorization; a task card is not new blanket release authorization.

## 4. Verify through the tools actually available

Use targeted tests during implementation and the task's required integration gates on the final candidate. If a shell is absent, use the available repository/Actions route and identify exact-head results. If a required check cannot run, leave it unverified with a precise reason and next command or environment.

For image changes, a build is not a desktop-session test; a greeter is not a usable session; package presence is not a hardware feature; a VM is not physical device evidence. For boot-critical changes, hermetic control-flow tests do not replace full disposable-VM transitions and review.

Do not weaken or remove a failing assertion to obtain a pass. Diagnose the failure and preserve its useful purpose. Re-run tests because a real remaining risk or required gate warrants it, not to inflate the receipt.

The repository records a historical GitHub write-channel issue that stripped URLs (C-017). Preserve the current C# WPF-view guidance and inspect affected XAML namespace/configuration lines after writes. Also inspect the resulting diff for literal escapes, truncated file content and lost URLs where that channel is used.

## 5. Review and hand over

Inspect the whole diff against the original task. Account for every actionable review item as fixed, already resolved, blocked, or disagreed with a technical reason. Include screenshots for meaningful UI work when the environment can capture them; do not invent visual validation.

Finish with:

```text
Task and user-visible outcome:
Base and final commit:
Changed files and why:
Acceptance criterion -> implementation -> evidence -> status:
Commands actually run / exact-head Actions links:
Observed failures, unknowns and manual/hardware checks still needed:
Canonical record update performed and read back, or exact handoff text:
Precise next action and prerequisite:
```

Use status words honestly: implemented, verified, unverified, blocked, proposed, or superseded. A code change can be implemented while its physical qualification remains unverified. Do not merge those states into an ambiguous Done.
