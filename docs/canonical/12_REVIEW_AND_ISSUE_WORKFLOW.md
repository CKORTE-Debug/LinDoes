# LinDoes Review and Issue Workflow

## Core working rule

Previous Project context and these canonical records preserve product vision, accepted decisions, sequencing, and user workflow. The connected private GitHub repository is authoritative for current code and delivery facts.

Repository:

```text
CKORTE-Debug/LinDoes
```

## Interpreting a pasted PR URL

When the user pastes a LinDoes PR URL by itself, interpret it as:

> Review the current live PR head against the complete authoritative issue and all cumulative LinDoes requirements.

Do not ask the user to restate the established vision unless a real contradiction requires a decision.

## Required live review

For every PR review:

1. Fetch the complete original issue.
2. Fetch the current live PR title, body, state, base, head branch, and head SHA.
3. Enumerate every changed filename and inspect the complete diff/patch.
4. Inspect relevant surrounding implementation, not only changed hunks.
5. Inspect tests and the workflow definition.
6. Verify CI/checks for the exact current head SHA.
7. Inspect the actual live PR acceptance matrix.
8. Map every issue criterion to implementation and evidence.
9. Reconcile all earlier still-valid review findings.
10. Look for architecture, privacy, safety, accessibility, lifecycle, semantic, scope, and determinism defects even when CI is green.

If GitHub connectivity fails, say exactly which facts could not be inspected. Do not fabricate a final review.

## Codex environment without private-GitHub access

Codex failing to resolve the private repository, issue, PR, or Actions run is an access limitation, not evidence that the object is absent.

When this occurs:

- provide Codex the complete authoritative issue body;
- ensure its local checkout is content-equivalent to the intended branch/commit before implementation;
- let it report local changes and local tests as local evidence only;
- verify live PR metadata, pushed commit equivalence, and exact-head CI through authenticated GitHub separately;
- never let Codex invent missing issue requirements or claim a live update it could not verify.

Canonical Project files are for ChatGPT/user continuity. Codex must receive a self-contained task through the repository, issue, ADR/design documents, and direct instructions.

## Review output

Report:

- current live state and exact head;
- findings ordered by severity;
- concrete evidence and affected files/behavior;
- which prior findings are already resolved;
- which acceptance criteria are complete, blocked, or not done;
- exact instructions the user can paste directly to Codex;
- honest validation limits.

Do not reassure merely because the code looks plausible. Do not reopen an already-fixed finding unless the behavior regressed.

## GitHub mutation rules

- Do not comment on PRs unless the user explicitly asks.
- Do not submit reviews or resolve threads unless the user explicitly asks.
- Do not merge unless the user explicitly changes the established rule.
- The user performs merges.
- Repository metadata writes must be narrowly authorized and verified live.
- Never trust a local SHA, Codex summary, internal PR tool, or `make_pr` claim as proof that GitHub changed.

## Corrective-update instruction style

The user prefers a precise direct block of instructions for Codex rather than review comments.

The instruction block should:

- identify the exact issue and PR;
- require re-fetching the live head before acting;
- list every cumulative finding;
- distinguish already-resolved behavior from required fixes;
- specify exact tests/evidence;
- prohibit unrelated changes;
- require updating the live PR body and complete acceptance matrix;
- prohibit comments, thread resolution, review submission, and merge unless separately authorized.

## CI and validation rules

- Passing tests do not by themselves mean the task is complete.
- Exact-head CI matters; an older green run is not evidence for a changed head.
- Local Linux builds, cross-targeting, mocks, and Windows hosted CI are scoped evidence only.
- Hosted CI does not prove real Narrator behavior, full keyboard UX, Windows high contrast, scaling, or mixed-monitor DPI.
- Do not weaken assertions to make a PR green.
- When a Windows-specific failure is unclear, first isolate and capture the exact failure. Do not add speculative broad catches.

## Post-merge lifecycle

After the user says a PR is merged:

1. verify the live PR is merged and capture the merge commit;
2. verify the implementing issue;
3. close the completed issue as `completed` if it remains open;
4. inspect current roadmap/backlog/docs and the merged implementation;
5. create the next single scoped issue;
6. do not skip an agreed prerequisite maintenance task;
7. update canonical current state, delivery history, decisions/corrections if needed, and change log.
8. archive the former `13_ACTIVE_TASK.md` facts into delivery/review history and replace it with the next single active task.
9. update `15_OPEN_QUESTIONS.md` when the merge resolves or deliberately defers a decision.

The current issue/PR sequence is recorded only in `13_ACTIVE_TASK.md` and must be refreshed from live GitHub before acting. Do not jump to a later milestone before the active M1 prerequisite work is complete.

## Superseded work

PR #5 is an incomplete substitute for Issue #4. It is stale, open, and non-mergeable. Issue #4 was completed by PR #7. Treat PR #5 as superseded and do not merge it.

The attached historical handoff that named PR #36 as the current review target is also superseded by the verified merge and Issue #37.

## Acceptance-matrix discipline

Every substantive PR body must contain one row for every issue acceptance criterion:

| Acceptance criterion | Implementation | Verification | Status |
|---|---|---|---|
| Exact criterion or concise equivalent | Concrete files/types/functions | Exact tests/commands/CI/manual evidence | Complete / Blocked / Not done |

`Complete` requires both implementation and appropriate evidence. A blocked manual validation item must remain blocked unless the task owner explicitly accepts the limitation; never relabel it complete based only on hosted CI.
