# I02 — Finish safe image trimming and composition

## Outcome and contract

Reduce measured image size while preserving the desktop's required capabilities. Apply [TASK-CONTRACT](../../TASK-CONTRACT.md). Read the complete assigned Issue #62, current PR #64 description and unresolved findings; this card does not replace their acceptance criteria.

## Reviewed baseline and prerequisites

Reviewed main: `401e24e12bfc13cd709c231b0e0d8f931d0f7213`. Reviewed PR #64 head: `597e2411a56c70c0fcadf144d3e952396858b6b7`.

Evidence: [PR #64](https://github.com/CKORTE-Debug/LinDoes/pull/64), [failed image run](https://github.com/CKORTE-Debug/LinDoes/actions/runs/47303881368). Refresh current refs and evidence before implementation. Coordinate integration with I01; retain its successful session gate when available.

Read `image/Containerfile`, `build/desktop.sh`, `build/trim.sh`, `build/everyday.sh`, package/protected lists, content checks and size reporting. Read image instructions, the active milestone and accepted desktop/accessibility requirements.

## Known facts and unresolved work

The reviewed composition runs trim immediately after desktop installation. Its protected list already requires Fcitx, Mozc and CJK packages installed later by everyday.sh. This explains the observed early protected-package failures. It does not justify deleting those checks or treating the missing packages as optional.

Current trimming uses named removal groups, dependency preflight and before/after package comparisons. Preserve those protections. Removing files only in a later container layer may reduce the visible filesystem while retaining earlier layer bytes; measure the distributed artifact as well as content size.

## Implementation sequence

1. Map each protected capability to its introducing stage and final assertion. Identify both stage-specific retention checks and final-image completeness checks.
2. Correct composition so removal shares the relevant installation layer while checks run at valid boundaries. Retain an early check that trimming removed only authorized packages and did not remove already installed protected components.
3. Assert the complete protected list and capability checks after all required installation stages. Do not convert a full final check into a best-effort warning.
4. Inspect dependency cascades and actual package differences. Do not disable dependency checking, remove accessibility/Japanese support, or purge unrelated content to meet a size target.
5. Record comparable before/after image bytes, installed package bytes, package count and removed packages. State compression, architecture and measurement method.
6. Run content, real-session and update/recovery gates on the integrated result. If a required environment is unavailable, preserve the candidate and identify the unverified gate.

## Proposed acceptance evidence

The corrected stage ordering is demonstrated by build logs. No unlisted package disappears; every final protected capability exists. The same resulting candidate boots, reaches a user session and retains update/rollback behavior. Size improvement is measured against a comparable baseline without implying all workload performance improved.

No installer execution, Windows disk modification, release publication or unrelated package upgrades belong here. Keep genuine boot-critical review gates.

## Final receipt

Return exact head, stage-order explanation, package/capability diff, comparable size results, acceptance mapping, test artifacts, limitations and any remaining Issue #62 criteria.
