# LinDoes repository, PR and delivery audit — 2026-12-09

## Scope and state

Read-only assessment of CKORTE-Debug/LinDoes. No remote mutation, comment, workflow dispatch, merge, or source edit was performed. Repository is public; default branch main; observed main SHA **401e24e12bfc13cd709c231b0e0d8f931d0f7213**. GitHub branch metadata reports main unprotected. No GitHub releases were returned. Read repository AGENTS.md; README; canonical 01, 02, 12, 13; roadmap; image README; current workflows; exact open-PR source and comments. Root coordinator is maintaining Drive records under the user's newer standing instruction.

Sources:
- Repository: https://github.com/CKORTE-Debug/LinDoes
- Main: https://github.com/CKORTE-Debug/LinDoes/commit/401e24e12bfc13cd709c231b0e0d8f931d0f7213
- Main OS image run: https://github.com/CKORTE-Debug/LinDoes/actions/runs/48219589906

## Verified delivery summary

| Item | State on December 9 | Evidence/limits |
|---|---|---|
| Main nightly image | Green December 5–9 | Latest run 48219589906 builds/lints both images, installs virtual disk, boots login manager, tests update/manual/automatic rollback |
| Main desktop image size | 6.45 GB | Latest build output, job 148016037791; this is Podman image size, not RAM use or ISO download size |
| PR 64: trim | Open, head 597e2411a56c70c0fcadf144d3e952396858b6b7 | .NET green, OS image fails during desktop build; no final size report or VM tests on this head |
| PR 65: visual | Open, head bf1ae18b5394f3cec68c9c7b424974bfb694942b | .NET green; build/content/boot green; actual Plasma user-session gate fails |
| PR 66: records | Open, head 176c37d2bb390b7a73d9d8d3fca5ee6c1d72214e | .NET green; useful correction but already stale about PR CI status and open issues |
| PR 5 | Open, stale/superseded by canonical history | Do not merge |
| Issues 62, 67, 68 | Open | Trim, NVIDIA signing variant, peripheral/device matrix |
| Releases | None | No release or installable production-media claim supported |

PR links:
- https://github.com/CKORTE-Debug/LinDoes/pull/64
- https://github.com/CKORTE-Debug/LinDoes/pull/65
- https://github.com/CKORTE-Debug/LinDoes/pull/66

## Finding CI-01 — P1: trim fails because protection runs before protected packages are installed

**Verified root cause, not a guessed package-name mismatch.**

At exact PR 64 head, image/Containerfile executes desktop.sh then trim.sh in its first RUN. Codecs and everyday scripts execute in subsequent layers. image/build/everyday.sh explicitly installs fcitx5, fcitx5-mozc and google-noto-sans-cjk-fonts. trim.sh asserts all three are already installed, so that assertion cannot succeed at its current location.

The actual failure log says those exact three protected packages are missing. It also confirms the current script safely removed exactly 16 listed packages. The older cascading dnf removal issue is no longer the present failure.

Evidence:
- https://github.com/CKORTE-Debug/LinDoes/blob/597e2411a56c70c0fcadf144d3e952396858b6b7/image/Containerfile
- https://github.com/CKORTE-Debug/LinDoes/blob/597e2411a56c70c0fcadf144d3e952396858b6b7/image/build/trim.sh
- https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/image/build/everyday.sh
- https://github.com/CKORTE-Debug/LinDoes/actions/runs/47303881368/job/144941894454
- evidence/ci/job-144941894454.log

### Coding sequence

1. Preserve rpm -e --test, whole-group keep-on-dependency behavior, explicit allowed-removal assertion, and final protected-package checks.
2. Reorder composition so required packages exist before the full protected-package assertion.
3. Preferred small structural solution: execute desktop, codecs, everyday, trim, then look in a single image RUN. Preserve install-then-remove in one layer for packages being trimmed.
4. desktop.sh deletes /tmp/lindoes. Copy later-stage scripts outside that tree before invoking it, or refactor build-script cleanup into the orchestration layer. Do not naively combine commands that refer to deleted scripts.
5. Keep final check-desktop validation that removed packages were not reintroduced and all protected packages/capabilities survive.
6. Compare untrimmed and trimmed image bytes with the same repository/package snapshot, record RPM installed bytes separately, and run boot/update/rollback plus the repaired real-session test.
7. Do not claim the observed older 594 MB package-content reduction is a current successful image-size reduction.

An older reviewed measurement on commit 8588d35 was **1,617 packages, 4,911 MB installed package contents, but 6.58 GB image**; baseline was 1,633 packages, 5,505 MB contents, 6.45 GB image. Removing files in a later layer reduced final filesystem contents but increased total image bytes. This was explicitly acknowledged in the existing PR comment:
https://github.com/CKORTE-Debug/LinDoes/pull/64#issuecomment-7406920040

### Acceptance

No unlisted removals; all required desktop/Japanese/accessibility capabilities present; no reinstalled trimmed package; measured OCI/image reduction; logged-in Plasma session stable; boot, update and rollback all pass at the final candidate head.

## Finding CI-02 — P1: a functional user desktop is still unproven, and the first proper gate fails

PR 65 adds a useful test. It boots the same installed virtual disk with an LDSHOT disk, creates a test user, configures Plasma Login autologin, and waits for that user's plasmashell for 30 seconds.

Actual run:
- LINDOES-VISUAL reports autologin configuration prepared.
- LINDOES-BOOT-OK reports plasmalogin.service running.
- Approximately 311 guest seconds later: **LINDOES-DESKTOP-FAIL: Plasma desktop did not start for lindoes-visual**.
- Update/rollback stages are skipped because the new desktop gate fails.

The cause of that session failure is **not proven by existing logs**. It could lie in CI-user setup, PAM/account state, actual effective login-manager configuration/session selection, or desktop startup. Do not pronounce the product universally unable to login. Also do not pronounce it a harmless harness defect.

Evidence:
- https://github.com/CKORTE-Debug/LinDoes/actions/runs/47302169240/job/144936153380
- https://github.com/CKORTE-Debug/LinDoes/blob/bf1ae18b5394f3cec68c9c7b424974bfb694942b/image/desktop/usr/libexec/lindoes/visual-test
- evidence/ci/job-144936153380.log

### Coding sequence

1. Enhance failure diagnostics before changing behavior: current boot's plasmalogin journal, logind sessions, test account existence and locked/unlocked status without password hashes, effective config file and session .desktop entry, user service failures, user's Plasma session log, relevant SELinux AVCs.
2. Retain bounded logs; write a diagnostic artifact/serial excerpt before QEMU is killed.
3. Make user creation/configuration fail immediately on an actual failure. Current script uses set -uo pipefail and emits the 'prepared' marker even if useradd/config creation failed.
4. Correct the demonstrated root cause. Do not bypass PAM, disable SELinux, weaken the gate, or merely increase timeouts to get green.
5. Require an active graphical logind session, KWin/Plasma stability and a normal application startup. pgrep alone is an intentionally minimal first gate.
6. Capture and inspect screenshots of login/desktop; retain runtime probe as the pass/fail criterion.
7. Validate no-test-disk boot and update/rollback after visual testing.
8. Put test-only helpers/accounts/autologin into a clearly disposable CI overlay or test derivative before release distribution; assert production artifact contains no active test account/autologin.

Cleanup concern: the current prepare unit is skipped when lindoes.bootreport=1 is absent. If an already-used CI disk loses that kernel argument, its old autologin configuration is not actively removed. This is a test-artifact contamination scenario, not evidence that newly built normal production images currently contain an autologin account. Disposable test derivatives avoid that state escaping.

### Acceptance

Final candidate boots a genuine Plasma user session, normal app launches, no-test-media boot has no test autologin, negative broken-session case fails, original update/rollback tests still pass, screenshots retained.

## Finding CI-03 — P1/P2: records disagree about active milestone and delivery state

main README says M2 active. Main current-state canonical still points to PR 41/Issue 43, calls the repository private, says no distro image/export exists, and lists completed work as future tasks. Main active-task file knows M4 but still points to Issue 52 and superseded stage numbers. Roadmap is much newer.

PR 66 corrects most of this and is a useful starting point. It is not merged. It still calls PR 64/65 CI pending and omits issues 67/68. Its statement that nothing has ever been physically tested is a repository claim; actual owner results should be imported if they exist rather than assuming their absence outside the repository. Root coordinator is reconciling live Drive records.

Coding/document sequence:
1. Rebase/refresh PR 66 against latest actual state.
2. Carry exact head/run evidence and failure status.
3. Keep 'implemented', 'CI content checked', 'VM runtime checked', 'physical/manual checked' separate.
4. Preserve scope and decisions; do not rewrite product vision to fit current implementation.
5. Link repository implementation records to the Drive canonical authority and avoid two conflicting sources of current status.
6. Add explicit M4 exit gates while retaining historical M1 DoD as history per D-015.

## Findings CI-04/05 — delivery hardening for later release work

- No published release/registry/media is established by current workflow; it uploads logs, not an owner-installable image. Green builds are progress, not distributable MVP.
- Current main branch is reported unprotected. Required review/check policy should precede public stable publishing; owner controls merge policy.
- GitHub actions use major tags and runner/SDK/package feeds float. This is adequate for discovering upstream changes, but release manifests need source SHA, base digest, package NEVRA, kernel/bootc version, build ID and evidence association.
- The privileged failure-report workflow sensibly does not checkout/execute PR code. It identifies the target PR by branch name alone; harden to event PR number plus repository/head validation to avoid wrong-PR attribution from fork name collisions.
- .NET currently has separated tests for Windows providers, CLI, application/view-models, WPF resource startup, Linux probe and JSON smoke checks. This is a genuine strength, but it does not establish accessibility or real driver/peripheral behavior.

## Recommended order

1. Refresh current-state evidence and PR 66.
2. Repair PR 65's genuine-session gate; it becomes the regression guard for the desktop.
3. Repair PR 64's composition order and prove actual size benefit against the working session baseline.
4. Extend everyday VM checks to real applications, Flathub runtime, media playback, Japanese input; run the manual checklist on physical hardware.
5. Add a minimal signed/pinned testing-artifact pipeline early enough for physical validation.
6. Then proceed with NVIDIA/peripheral variants, gaming, live image, safe separate-drive installer, first boot and migration profile, backup/restore, stable-channel release qualification.

Do not let extra styling or new hardware work conceal failing current desktop gates. Do not require abandoning these good implementation foundations.

