# I01 — Diagnose and finish the Plasma session gate

## Outcome and contract

Make the existing visual/session verification reliably demonstrate a usable Plasma user session. This is the first image task. Apply [TASK-CONTRACT](../../TASK-CONTRACT.md). This card supplements the complete assigned issue and PR acceptance criteria; obtain those before editing and reconcile any conflict explicitly.

## Reviewed baseline and prerequisites

Reviewed main: `401e24e12bfc13cd709c231b0e0d8f931d0f7213`. Reviewed PR #65 head: `bf1ae18b5394f3cec68c9c7b424974bfb694942b`.

Evidence: [PR #65](https://github.com/CKORTE-Debug/LinDoes/pull/65), [failed image run](https://github.com/CKORTE-Debug/LinDoes/actions/runs/47302169240). Refresh the live head, unresolved review findings and relevant CI results. Preserve newer work; do not overwrite it with this historical snapshot.

Read `AGENTS.md`, the active canonical task, roadmap, desktop design, PR #65 changes and guest logs. Inspect `image/desktop/usr/libexec/lindoes/visual-test`, its systemd units, `image/ci/vm-visual-test.sh`, screenshot handling and the image workflow at the actual task head.

## Known facts and unresolved cause

Main's existing boot marker checks display-manager service activity. PR #65 additionally waits for the test user's `plasmashell`; its reviewed run reported “Plasma desktop did not start for lindoes-visual.” This establishes a failed session test, not its cause. Test-account creation, autologin configuration, authentication, session selection and the actual desktop remain possible fault boundaries. Do not assume SDDM when the image uses Plasma Login Manager.

## Implementation sequence

1. Preserve the failing test. Add bounded diagnostics for the effective login configuration, selected session entry, account state, login-manager journal, loginctl state, user-service failures, compositor output and relevant SELinux denials. Use disposable test identities; retain no credentials.
2. Reproduce the failure on the current candidate using the available CI/VM environment. If execution is unavailable, prepare the diagnostic change and report that precise limitation.
3. Identify the earliest failed transition: account preparation, authentication, session launch, compositor, shell or app access. Fix that transition with the smallest justified change.
4. Require a settled user session, responsive user D-Bus and successful launch of one ordinary application. Keep a screenshot and clear failure markers.
5. Add a deterministic intentionally broken session: the gate must fail while the greeter remains healthy, retaining useful diagnostics. Preserve the original update and recovery checks on the successful candidate. Keep test-only accounts/configuration isolated from release content. Do not weaken the gate into a process-exists-only success.

## Proposed acceptance evidence

The exact resulting head passes session verification and existing relevant image gates; the deliberately broken-session case fails as intended even with a healthy greeter. Logs establish the diagnosed cause and corrected transition. Success screenshots show the actual user desktop; failure diagnostics remain available. Account/autologin test behavior cannot run accidentally on ordinary installations. Report remaining physical-hardware and accessibility verification honestly.

Installer execution and Windows disk changes are outside scope. Existing human-review requirements still apply to any boot-critical change.

## Final receipt

Return head/base, cause and evidence, changed paths, acceptance mapping, commands/results, artifact links, unresolved items and recommended next task. Distinguish implemented, tested and unverified.
