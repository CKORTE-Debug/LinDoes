# Next assignment to paste into Opus

Continue LinDoes in https://github.com/CKORTE-Debug/LinDoes. Implement the next concrete task: diagnose and fix the actual Plasma user-session failure in PR #65, preserving the real-session gate and the original task's acceptance criteria.

## Current verified context

On 9 December 2026 the reviewed main commit was `401e24e12bfc13cd709c231b0e0d8f931d0f7213`. PR #65 was open at `bf1ae18b5394f3cec68c9c7b424974bfb694942b`. Its .NET checks and image build passed, the login manager became active, and the actual user-session check failed with `Plasma desktop did not start for lindoes-visual`.

Failure evidence: https://github.com/CKORTE-Debug/LinDoes/actions/runs/47302169240/job/144936153380

The root cause is not established. Account preparation, PAM/account state, effective autologin settings, session selection and actual Plasma startup are investigation candidates, not predetermined diagnoses. Refresh the current PR/head before relying on this dated evidence.

The current primary milestone is M4. Keep the accepted Fedora bootc/KDE direction. The accepted MVP includes the complete migration/live/install/everyday/gaming/update/recovery/backup journey; this assignment is one prerequisite, not that whole milestone.

## Required context

Read the complete PR task/linked issue, unresolved findings, `AGENTS.md`, directly relevant visual-test/helper/unit/VM files and affected test evidence. Use the repository's corrective-update protocol where applicable. Current canonical index: https://docs.google.com/document/d/1rLAh1N99QAQAcR5hpQvvjpDE0rQyc81mOpl0pLZwtqw/edit

Existing QA: https://docs.google.com/document/d/1ja6mGRzpe4kA6tpbODp7_PBHMTRz9rhwrXO7leRdKU4/edit

Existing coding guide: https://docs.google.com/document/d/1EIrWpzKZFT3-K1ghRMR13IivA5v8NxyrnW43AqBW9Ak/edit

If Drive is inaccessible in this session, state that precisely and return the exact canonical update for the coordinator. Do not claim a live read/save or silently treat this dated task context as live project state. If a required current decision is missing, obtain it through the coordinator. Missing shell authentication alone does not mean the available GitHub connector cannot support the task.

## Implementation

Briefly state which tools this session actually exposes, summarize the task in one sentence, and map every acceptance criterion to work and verification. Then implement; do not stop after proposing a plan.

1. Make visual-test preparation fail when a required account/configuration step fails. A success message must reflect actual success.
2. Capture bounded current-boot diagnostics before the VM is terminated: account existence/lock state without password hashes, effective login/session configuration, logind sessions, login-manager journal, relevant user-service/compositor failures and SELinux denials.
3. Use that evidence to fix the actual cause. Choose the smallest complete design; do not assume the repair must be PAM, autologin or graphics changes.
4. Keep the real user-session assertion. Require a stable graphical session, desktop/compositor behavior and a normal application launch. Capture a screenshot as supporting evidence when available.
5. Add an intentional broken-session case that proves the gate rejects failure. Preserve useful diagnostics on failure.
6. Run the original boot, update, manual-rollback and failed-update automatic-recovery checks against the same candidate as the successful session test.
7. Inspect the complete diff and account for every original acceptance criterion and unresolved finding.

Do not fold trim, NVIDIA, the installer or a general desktop rewrite into this task. Keep unrelated work intact. Preserve the repository's boot-critical review and existing merge authorization. Routine scoped implementation choices do not need a new approval question.

Use the actual execution route: local commands if available, otherwise the existing GitHub/Actions workflow. Never claim that a command, VM, screenshot or physical hardware test ran unless its evidence is available. If a required tool is missing, complete the work possible through available tools and identify the precise remaining verification.

## Required final result

Return the base/final commit, changed files and rationale, observed root cause, exact tests/Actions links, an acceptance matrix, remaining unverified manual/hardware items, and the canonical update performed with readback or prepared for the coordinator. State whether this task is complete, implemented but awaiting a specific gate, or blocked. Include the exact next action. Preserve the current owner PR/merge workflow.
