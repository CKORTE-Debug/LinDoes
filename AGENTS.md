# AGENTS.md — Repository Instructions for Coding Agents

These instructions apply to Codex and any other coding agent working in this repository.

## 1. Prime directive

Build the smallest correct change that advances the **currently active milestone**.

Do not turn a narrowly requested feature into a platform rewrite, generalized framework, plugin ecosystem, abstraction layer, or future-proof architecture unless the task explicitly requires it.

## 2. Active milestone rule

Before coding:

1. Read `README.md`.
2. Read `docs/PRODUCT_VISION.md`.
3. Read `docs/ROADMAP.md`.
4. Read `docs/DEFINITION_OF_DONE.md`.
5. Identify the active milestone.
6. Confirm the task directly contributes to that milestone.

If a requested idea belongs to a later milestone:
- document it in the backlog or an ADR if appropriate;
- do not implement it unless explicitly authorized.

## 2A. Mandatory task execution protocol

The assigned GitHub issue or task specification is the authoritative source for the work.

Before changing code, the agent must:

1. Identify the exact assigned issue number and title, when an issue exists.
2. Read the **entire issue body**, including scope, out-of-scope items, constraints, acceptance criteria, verification requirements, and deliverable.
3. Read every repository document listed under the task's required-reading section.
4. Inspect the existing code directly relevant to the task.
5. Create a working checklist containing **every acceptance criterion** from the issue or task.
6. Map each acceptance criterion to:
   - implementation work;
   - test or verification work.
7. Confirm that the planned changes solve the assigned task itself rather than merely improving adjacent code.

Recent repository history, prior PRs, review discussions, nearby TODOs, or convenient cleanup opportunities do **not** replace or redefine the assigned issue.

If the issue and repository documentation conflict, stop and report the conflict rather than choosing one silently.

Do not begin implementation until the task can be summarized in one sentence that matches the issue goal.

### 2A.1 Codex sandbox and GitHub-access rule

Codex task execution and the product's GitHub/Create-PR integration are separate access paths. A task sandbox may contain a valid repository checkout while having no interactive GitHub shell credentials, no authenticated `gh` session, and no `GH_TOKEN`/`GITHUB_TOKEN`.

Therefore:

- lack of shell-level GitHub authentication is **not by itself** a stop condition;
- do not require `git fetch`, `git pull`, `gh`, direct GitHub REST calls, or a manually configured token merely to prove that a task can begin;
- do not add or rewrite Git remotes solely to work around missing sandbox credentials unless the task owner explicitly asks for shell-level GitHub access;
- the normal product **Create PR** flow may be used after the task even when the task sandbox itself cannot push or call GitHub APIs;
- if the task owner supplies the complete authoritative issue/task text in the prompt, including all acceptance criteria and required constraints, treat that supplied text as satisfying the requirement to obtain/read the authoritative task specification;
- verify the local repository snapshot by inspecting its commit, files, and prerequisite implementation rather than assuming that a branch name proves freshness;
- if the local snapshot is not the current remote branch but demonstrably contains the required merged prerequisite implementation, the task may proceed from that snapshot when the supplied authoritative specification is complete;
- report any known base/snapshot discrepancy in the final task summary so it is visible before the PR is created or updated.

Stop instead of coding when the authoritative issue/task specification cannot be obtained from either supplied task text or available repository/GitHub access, or when the local snapshot is missing required prerequisite implementation and that missing state cannot be recovered safely without unavailable remote access.

Do not confuse a failed `git fetch`, unauthenticated `gh`, or anonymous GitHub API `404` for a private repository with proof that the repository itself or the product Create-PR integration is unavailable.

## 2C. Review-fix / corrective-update mode

Use this narrower mode only when the assignment is explicitly to address review feedback, corrective follow-up, or a narrowly scoped fix to an existing PR or issue implementation. New substantive feature tasks still require the full protocol in sections 2 and 2A.

For review-fix or corrective-update work, before editing read:

1. the original assigned issue or task specification;
2. all unresolved review findings or corrective instructions;
3. directly affected source, test, documentation, and CI files;
4. relevant test or CI evidence for the failing or questioned behavior.

The agent must still:

- account for every actionable finding;
- classify each item as will fix, already resolved, blocked, or disagree with a technical reason;
- fix all reasonably fixable findings in the update;
- rerun relevant tests or explain exact limitations;
- check for regressions against the original issue acceptance criteria;
- update affected acceptance-matrix rows or PR text when implementation, verification, limitations, or status changes.

Do not require every project-wide governance document to be reread for a tiny review correction unless the correction touches architecture, safety, privacy, milestone scope, or another repository policy area.

## 2B. No substitute work rule

Do not substitute adjacent or easier work for the requested deliverable.

Examples:

- If the task is to build a compatibility matcher, strengthening scanner CI does not complete the task.
- If the task is to implement Steam detection, refactoring hardware detection does not complete the task.
- If the task is to add a schema and validation path, adding documentation alone does not complete the task.
- If review feedback contains multiple actionable findings, fixing only one does not complete the review unless the remaining items are explicitly blocked, rejected with a technical reason, or already resolved.

Adjacent improvements may be included only when they are necessary for the requested implementation, remain small, and do not obscure whether the main deliverable is complete.

Before declaring a task complete, ask:

> If a reviewer looked only at the assigned issue and this diff, would they conclude that the issue itself was implemented?

If the answer is no, the task is not complete.

## 3. Finish-before-expand rule

The repository may have only **one primary active product milestone**.

Do not begin implementation of the next major milestone while the current milestone has open blocker-level Definition-of-Done items.

A feature is not complete merely because:
- a UI exists;
- a function compiles;
- a happy-path demo works;
- mock data looks correct.

Completion requires the milestone's acceptance criteria and tests.

## 4. Scope discipline

For every task:

- implement only requested behavior;
- avoid unrelated cleanup;
- avoid drive-by dependency upgrades;
- avoid renaming unrelated files;
- avoid broad formatting changes;
- avoid speculative abstractions;
- avoid introducing infrastructure “for later”;
- prefer deleting unnecessary code over adding wrappers around it.

When uncertain, choose the simpler implementation that can be replaced later.

## 5. Code size and complexity

Prefer:
- small modules;
- explicit data flow;
- standard library/platform APIs when practical;
- existing well-maintained dependencies over home-grown replacements;
- composition over inheritance-heavy designs;
- clear schemas over implicit magic.

Reject:
- giant utility modules;
- hidden global state;
- duplicate compatibility databases;
- silent fallback behavior that masks errors;
- “temporary” production bypasses without tracking.

Any new dependency must have a concrete current-milestone purpose.

## 6. Data and truthfulness

Compatibility results must distinguish:

- `full`
- `partial`
- `alternative_available`
- `experimental`
- `unknown`
- `unsupported`

Never report “supported” when only basic functionality is known to work.

Every compatibility claim should carry provenance where feasible:
- source/provider;
- last-verified date;
- confidence level;
- exact device/game identifier used for matching.

Unknown is better than a confident guess.

## 7. Safety tiers

### Tier A — Read-only
Examples:
- hardware enumeration;
- Steam library parsing;
- compatibility lookup.

Normal unit/integration tests required.

### Tier B — Reversible system change
Examples:
- installing optional hardware support;
- changing boot-menu timeout;
- applying audio profiles.

Requires:
- explicit user confirmation;
- rollback/reversal path;
- integration tests.

### Tier C — Destructive or boot-critical
Examples:
- partition resizing;
- deleting Linux;
- EFI/UEFI manipulation;
- Windows Boot Manager changes;
- BitLocker-related workflows;
- filesystem operations;
- firmware flashing.

Rules:
- DO NOT implement Tier C behavior unless the milestone explicitly authorizes it.
- Never test destructive operations against the developer's real disks.
- Use virtual disks/VMs first.
- Require interruption/failure-path tests.
- Require backup/recovery design.
- Require human review before merge.
- Default to refusing unsafe ambiguous states.

## 8. Windows protection rules

Until a later milestone explicitly changes this:

- do not modify Windows partitions;
- do not modify Windows boot entries;
- do not disable BitLocker;
- do not alter Windows Recovery;
- do not change Fast Startup;
- do not write to Windows system directories.

The Migration Assistant MVP is read-only.

## 9. Testing

Before declaring work complete:

- run relevant tests;
- add tests for new behavior;
- include regression tests for bugs;
- test malformed/missing input;
- test unknown hardware/game IDs;
- test offline/unavailable data-provider behavior where relevant;
- re-check every acceptance criterion after tests pass.

Do not weaken tests to make code pass.

If tests cannot be run, state exactly why.

Passing tests do not prove task completion if acceptance criteria remain unimplemented.

## 10. Pull-request discipline

Prefer small, reviewable PRs.

Each PR should include:
- assigned issue number and title;
- problem;
- scope;
- solution;
- tests run;
- known limitations;
- screenshots for meaningful UI changes;
- an acceptance matrix mapping each acceptance criterion to implementation and verification.

Do not bundle unrelated features.

A PR title and description must describe the assigned task. If the PR title describes adjacent work instead of the assigned issue, stop and re-check task comprehension before opening the PR.

Do not claim an issue is complete when any acceptance criterion is unimplemented, unverified, or blocked. List such items explicitly.

## 10A. Acceptance matrix requirement

Before opening or updating a PR for a substantive task, create an acceptance matrix in the PR description.

Use this form:

| Acceptance criterion | Implementation | Verification | Status |
|---|---|---|---|
| Criterion text or concise equivalent | Files/classes/functions changed | Tests/commands/evidence | Complete / Blocked / Not done |

Rules:

- Include **every** acceptance criterion from the assigned issue.
- Do not combine unrelated criteria to hide missing work.
- `Complete` requires both implementation and appropriate verification.
- `Blocked` requires a specific reason and must not be presented as task completion.
- `Not done` means the issue is not complete.
- Re-check the matrix after addressing review feedback.

The purpose of the matrix is to make missing work obvious before review.

## 10B. Review feedback resolution protocol

When asked to address PR review feedback:

1. Read **all unresolved review comments and findings** before editing.
2. Create a checklist of every actionable item.
3. Classify each item as:
   - will fix;
   - already resolved;
   - blocked;
   - disagree, with technical reason.
4. Address all `will fix` items in the same update where reasonably possible.
5. Do not push a partial review-fix update that silently ignores other actionable items.
6. For any item not addressed, explicitly explain why in the PR discussion or update summary.
7. Run the complete relevant test suite again.
8. Re-check the original issue acceptance matrix so review fixes do not regress task requirements.
9. Update the PR description if implementation, verification, limitations, or acceptance status changed.

Review feedback is cumulative. A later comment does not erase earlier unresolved findings.

## 11. Documentation discipline

Update documentation when behavior changes.

Do not rewrite the product vision simply to match an implementation shortcut.

Architecture decisions that constrain future work should get an ADR in `docs/adr/`.

## 12. Security and privacy

The project handles potentially sensitive local-device information.

Default behavior:
- scan locally;
- do not upload hardware inventory automatically;
- do not upload Steam library/playtime automatically;
- make telemetry opt-in;
- minimize stored personal data;
- redact local usernames and filesystem paths from diagnostics where practical.

Never add telemetry without an explicit task and documented consent model.

## 13. No fake completion

Do not:
- create placeholder buttons that appear functional without being clearly marked;
- return hard-coded compatibility results as if they were live data;
- silently substitute mock data in production paths;
- claim hardware/game compatibility without a source or explicit unknown status;
- claim an assigned issue is complete because adjacent infrastructure was improved;
- mark acceptance criteria complete without implementation and verification evidence.

Mocks are allowed in tests and clearly marked development/demo modes.

## 14. Stop conditions

Stop and report rather than improvising when:
- a task would require destructive disk operations outside the authorized milestone;
- required source data licensing/terms are unclear;
- a change would expose user data;
- a requested implementation contradicts a recorded ADR;
- safety assumptions cannot be validated;
- the authoritative assigned issue/task specification cannot be obtained from either supplied task text or available repository/GitHub access;
- the local snapshot lacks required prerequisite implementation and it cannot be recovered safely with the access available to the task;
- acceptance criteria conflict with one another or with repository policy.

Missing sandbox GitHub credentials alone are not a stop condition; see section 2A.1.

## 15. Definition of success

Good agent work in this repository is:
- boring where boring is safer;
- small enough to review;
- tested;
- honest about uncertainty;
- directly useful to the active milestone;
- demonstrably complete against the assigned acceptance criteria;
- free of speculative garbage.
