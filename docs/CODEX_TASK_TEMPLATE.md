# Codex Task Template

Use this template for Codex tasks. The assigned GitHub issue is the authoritative specification when one exists. Choose the task mode first: new/substantive feature task or review-fix/corrective update.


## Task mode

Select exactly one mode:

- **New/substantive feature task** — use the full required-reading and mandatory pre-code protocol below.
- **Review-fix/corrective update** — use the narrower corrective protocol below unless the fix touches architecture, safety, privacy, milestone scope, or another repository policy area.

The assigned issue remains authoritative in both modes. Review comments, CI failures, and corrective instructions clarify what must be fixed; they do not replace the original issue acceptance criteria.

## Assigned issue

Issue number and exact title.

Example: `#4 — M1: add local hardware compatibility catalog schema and deterministic PCI/USB matcher`

If the Codex task sandbox may not have GitHub shell credentials, include the complete authoritative issue/task text directly in the prompt so task execution does not depend on `gh`, `git fetch`, or direct GitHub API calls.

## Milestone

State the active milestone, e.g. `M1 — Migration & Compatibility Assistant`.

## Goal

One concise outcome that matches the assigned issue goal.

Before implementation, Codex should be able to restate the task in one sentence without replacing it with adjacent work.

## User value

Why this matters to the current milestone.

## Required reading

List all required repository documents and relevant ADRs.

Minimum default:

- `README.md`
- `AGENTS.md`
- `docs/PRODUCT_VISION.md`
- `docs/ROADMAP.md`
- `docs/DEFINITION_OF_DONE.md`
- `docs/ARCHITECTURE_PRINCIPLES.md`
- `docs/SECURITY_AND_SAFETY.md`
- relevant ADRs in `docs/adr/`
- the complete assigned GitHub issue body, either from available GitHub access or supplied verbatim in the task prompt


## Codex sandbox / repository-access protocol

Do not assume the task shell has the same GitHub access as the product's repository selector or **Create PR** flow.

For Codex cloud tasks:

- do not make `git fetch`, `git pull`, `gh auth`, GitHub API calls, or a manually supplied PAT/token a prerequisite unless the task actually needs live remote Git operations;
- if the complete authoritative issue/task text is supplied in the prompt, use it directly instead of stopping because the issue cannot be fetched from GitHub inside the sandbox;
- inspect the local checkout's commit and prerequisite files/implementation to determine whether it is an adequate base;
- a stale-looking branch name or inability to fetch does not by itself make the checkout unusable;
- if the local snapshot demonstrably contains the required merged prerequisite implementation, proceed and report the known base discrepancy in the final summary;
- if required prerequisite code is absent and cannot be recovered without unavailable remote access, stop and report that concrete missing prerequisite;
- do not rewrite remotes or demand a `GH_TOKEN` merely so the task can later use the normal product Create-PR flow.

The normal user workflow may be: run the task against the provided checkout, review the result, then use the product's **Create PR** button manually. Task-shell push credentials are not required for that workflow.

## Corrective-update protocol

For explicit review-fix or corrective-update work, Codex must read:

- the original assigned issue or task specification;
- all unresolved review findings or corrective instructions;
- directly affected files;
- relevant tests, logs, or CI evidence.

Codex must then:

- [ ] Create a checklist of every actionable finding.
- [ ] Classify each item as will fix, already resolved, blocked, or disagree with a technical reason.
- [ ] Address all reasonably fixable findings in the update.
- [ ] Re-run relevant tests or document exact limitations.
- [ ] Re-check the original issue acceptance criteria for regressions.
- [ ] Update affected acceptance-matrix rows or PR text when implementation, verification, limitations, or status changes.

Do not require every project-wide governance document to be reread for a tiny correction unless the correction touches architecture, safety, privacy, milestone scope, or another repository policy area.

## Mandatory pre-code protocol

Before editing files, Codex must:

- [ ] Read the assigned issue in full from GitHub **or from the complete authoritative issue text supplied in the task prompt**.
- [ ] Read all required repository documents.
- [ ] Inspect the existing code directly relevant to the task.
- [ ] Verify that the local repository snapshot contains the prerequisite implementation required by the issue; do not require remote fetch merely to prove freshness.
- [ ] Enumerate every acceptance criterion from the issue.
- [ ] Map every criterion to planned implementation work.
- [ ] Map every criterion to planned test or verification work.
- [ ] Confirm the plan implements the issue itself rather than an adjacent improvement.

If any requirement is unclear or conflicts with repository policy, stop and report the conflict before coding.

## Scope

Explicitly list what should be implemented.

## Out of scope

Explicitly list tempting adjacent work that must not be implemented.

Do not substitute out-of-scope or adjacent improvements for the requested deliverable.

## Implementation plan

Keep this concrete and small. Map work to acceptance criteria rather than to speculative architecture.

Example:

1. Add catalog model and validation.
2. Add deterministic PCI/USB matcher.
3. Add inventory integration path.
4. Add focused tests.
5. Run Windows CI and smoke test.

## Acceptance criteria

Copy every acceptance criterion from the assigned issue or task specification.

- [ ] Observable result 1
- [ ] Observable result 2
- [ ] Error/unknown behavior defined
- [ ] Tests added
- [ ] Existing tests pass
- [ ] Documentation updated if behavior changed

Do not remove or silently combine criteria during implementation.

## Acceptance matrix

Before opening the PR, fill this out for **every** acceptance criterion.

| Acceptance criterion | Implementation | Verification | Status |
|---|---|---|---|
| Criterion 1 | Files/classes/functions | Tests/commands/evidence | Complete / Blocked / Not done |
| Criterion 2 | Files/classes/functions | Tests/commands/evidence | Complete / Blocked / Not done |

Rules:

- `Complete` requires implementation and appropriate verification.
- `Blocked` requires a specific reason.
- `Not done` means the task is not complete.
- Do not claim issue completion if any row is `Blocked` or `Not done` unless the task owner explicitly accepts that limitation.

## Constraints

Examples:
- read-only;
- no admin privileges;
- no telemetry;
- do not modify boot/storage settings;
- no new dependency unless justified.

## Verification

List exact commands/tests Codex must run and report.

Include relevant CI expectations where local execution is unavailable.

Passing tests alone do not prove completion; re-check the acceptance matrix after verification.

## Review-feedback protocol

When updating an existing PR after review:

- [ ] Read all unresolved review feedback first.
- [ ] Create a checklist of every actionable item.
- [ ] Address all actionable items in one update where reasonably possible.
- [ ] Explain any item not addressed.
- [ ] Re-run relevant tests.
- [ ] Re-check the original acceptance matrix.
- [ ] Update the PR description if implementation or verification changed.

Do not fix only the most recent or easiest review comment while silently leaving earlier findings unresolved.

## Deliverable

Prefer one small PR or one reviewable commit.

The PR must:

- identify the assigned issue;
- describe the issue's actual deliverable;
- include the completed acceptance matrix;
- report tests and verification honestly;
- list blockers or known limitations explicitly;
- not merge automatically.
