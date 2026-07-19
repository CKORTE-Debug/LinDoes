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
- test offline/unavailable data-provider behavior where relevant.

Do not weaken tests to make code pass.

If tests cannot be run, state exactly why.

## 10. Pull-request discipline

Prefer small, reviewable PRs.

Each PR should include:
- problem;
- scope;
- solution;
- tests run;
- known limitations;
- screenshots for meaningful UI changes.

Do not bundle unrelated features.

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
- claim hardware/game compatibility without a source or explicit unknown status.

Mocks are allowed in tests and clearly marked development/demo modes.

## 14. Stop conditions

Stop and report rather than improvising when:
- a task would require destructive disk operations outside the authorized milestone;
- required source data licensing/terms are unclear;
- a change would expose user data;
- a requested implementation contradicts a recorded ADR;
- safety assumptions cannot be validated.

## 15. Definition of success

Good agent work in this repository is:
- boring where boring is safer;
- small enough to review;
- tested;
- honest about uncertainty;
- directly useful to the active milestone;
- free of speculative garbage.
