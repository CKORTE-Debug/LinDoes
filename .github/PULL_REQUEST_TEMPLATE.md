## Assigned issue

<!-- Exact issue number and title. The issue is the authoritative task specification. -->

Closes #

## Milestone

<!-- Which active milestone does this advance? -->

## Problem

<!-- What concrete problem from the assigned issue is being solved? -->

## Scope

<!-- What is included? -->

## Out of scope

<!-- What tempting adjacent work was intentionally left out? -->

## Changes

<!-- Concise implementation summary. This should describe the assigned issue itself, not only adjacent improvements. -->

## Acceptance matrix

<!-- Include EVERY acceptance criterion from the assigned issue. Do not silently omit or combine criteria. -->

| Acceptance criterion | Implementation | Verification | Status |
|---|---|---|---|
| <!-- criterion --> | <!-- files/classes/functions --> | <!-- tests/commands/evidence --> | Complete / Blocked / Not done |

Rules:

- `Complete` requires both implementation and appropriate verification.
- `Blocked` requires a specific explanation below.
- `Not done` means the assigned issue is not complete.
- Do not claim completion while any criterion is blocked or not done unless explicitly accepted by the task owner.

## Verification

<!-- Exact tests/commands run, including relevant CI. -->

## Review feedback resolution

<!-- For PR updates after review, list all unresolved findings and disposition. Delete this section for the initial PR if there is no review feedback yet. -->

| Review finding | Disposition | Resolution / reason |
|---|---|---|
| <!-- finding --> | Fixed / Already resolved / Blocked / Disagree | <!-- evidence or reason --> |

## Safety / privacy impact

- [ ] Read-only change
- [ ] Reversible system change
- [ ] Boot/disk/destructive change

Explain anything beyond read-only.

## Evidence

<!-- Screenshots/logs where relevant. -->

## Known limitations / blockers

<!-- Be explicit. If none, say none. -->

## Checklist

- [ ] I read the assigned issue in full before implementation
- [ ] The PR implements the assigned issue itself, not substitute/adjacent work
- [ ] Every acceptance criterion appears in the acceptance matrix
- [ ] Every `Complete` criterion has implementation and verification evidence
- [ ] All current unresolved review feedback has been addressed or explicitly dispositioned
- [ ] Tests added/updated
- [ ] Existing relevant tests pass
- [ ] No unrelated refactor
- [ ] Documentation updated if needed
- [ ] No fake/mock production behavior
- [ ] Any unimplemented or blocked requirement is clearly disclosed
