# LinDoes: step-by-step coding and verification guide

9 December 2026. Companion to the whole-project QA. These are scoped implementation tasks and reference code, not a claim that the complete distribution has been implemented. The active primary milestone remains M4. Tasks for later milestones are explicitly identified. No patch in this package has been merged or run against a real disk.

## 1. How to use this package

Start from the current live repository and issue, not an old SHA copied from this review. Read AGENTS.md and the complete issue acceptance criteria. Compare the live head with the review baseline before applying a patch. Keep one acceptance matrix per change: criterion, implementation, verification, and Complete/Blocked/Not done. Keep completed evidence separate from intended tests.

Three kinds of code are provided:

- `patches/PR64-build-order.patch`: a narrow proposed Containerfile change for the exact PR #64 head reviewed. It passes patch application and shell syntax checks. It has not built an image.
- `code/rollback/`: proposed recovery helpers with hermetic failure-injection tests. They do not become production-safe merely because mocks pass; guest/systemd/greenboot integration remains required.
- `code/migration-profile/`: a standalone .NET 10 reference for a future versioned profile. It validates input and returns a review plan. It contains no privileged executor or installer. It builds with zero warnings and passes 19 checks.

The two code examples are deliberately small. When integrated, reuse existing Core enums, test projects, logging and application boundaries rather than creating a parallel framework. The reference profile is not the final approved wire format; agree and version the contract before shipping it.

## 2. Task 1 — repair the desktop-session test and expose the actual failure

Target: PR #65, reviewed head `bf1ae18b5394f3cec68c9c7b424974bfb694942b`. Relevant source is the visual-test helper and its units, the VM harness, and the existing boot/update tests.

### Implementation sequence

1. Re-read the live PR, current helper and failing job. Preserve the existing failed result: the greeter starts, but the test user never gets a recognized Plasma session.
2. Add a single failure-artifact function called on every setup/session failure and on timeout, before the VM is terminated. Capture the current boot only. Bound output to the relevant service/window. Include boot ID, image digest, login-manager logs, logind session inventory, user-unit failures, compositor logs and SELinux AVCs. Exclude password hashes and unrelated account data.
3. Make account creation, config writes and session-file resolution fail explicitly. Do not print a prepared-success marker if a prior command failed. In a CI derivative, create the minimum test account with a known intended autologin state; do not weaken PAM or SELinux to conceal a setup mistake.
4. Inspect the actual installed login-manager configuration format and selected Wayland session. The repository ADR says SDDM, while the current package group selects Plasma Login Manager; diagnose the installed component rather than writing settings for a remembered one.
5. Separate the test into observable stages: booted; greeter ready; session opened; user D-Bus ready; compositor/shell stable; app started; screenshot saved. Emit a unique marker only after each condition passes.
6. Correct the demonstrated root cause. Increasing a timeout is justified only if logs show healthy progress that is slower than the existing deadline. A timeout alone is not a reason to hide the failure.
7. Add a negative fixture that prevents the user shell/session from starting. The new test must fail even though the greeter is active. This proves that the gate detects the class of fault that main currently misses.
8. Run original boot/update/manual-rollback/failed-update-rollback tests after the session test, on the same candidate. Retain a screenshot and structured result tied to image digest.

### Diagnostic shell pattern

Use this only in the disposable guest harness. It illustrates bounded diagnostics, not a universal session launcher:

```sh
collect_session_failure() {
    journalctl -b -u display-manager.service -n 200 --no-pager || true
    loginctl list-sessions --no-legend || true
    systemctl --failed --no-pager || true
    # Resolve the test user's actual session/UID before querying its user manager.
    # Record account lock status without printing /etc/shadow or password hashes.
    # Export only the relevant user's Plasma and compositor errors.
}

if ! prepare_test_account_and_session; then
    collect_session_failure
    exit 1
fi
if ! wait_for_graphical_session_and_app; then
    collect_session_failure
    exit 1
fi
```

The two named operations are integration placeholders to implement against the actual guest; they are not provided shell commands. Avoid treating the sample as a ready-to-run test.

### Done when

An ordinary app opens in an actual Plasma Wayland user session; a broken session fails; setup errors retain useful logs; update and recovery still pass; normal non-test boots contain no test autologin. The isolated test derivative should add only test machinery to the exact runtime image so the tested desktop packages match the publishable candidate.

## 3. Task 2 — fix image composition order and measure real savings

Target: Issue #62 / PR #64. The reviewed head is `597e2411a56c70c0fcadf144d3e952396858b6b7`. The original issue requires measurement first, preservation of MVP capabilities, and the recorded owner decision for any PIM-removal scope. This proposed change does not expand the existing removal list.

The bug is dependency ordering: protected Japanese-input packages are validated before their install stage. The fix must also preserve same-layer removal; deleting package contents in a later OCI layer does not remove bytes from earlier layers.

### Implementation sequence

1. Inspect the actual live head and keep all existing allowed-removal and protected-capability checks.
2. Copy the later build scripts outside `/tmp/lindoes`, because `desktop.sh` removes that directory.
3. Execute desktop, codecs, everyday, look, and final trim in one `RUN`. Placing trim last means its protected-capability assertion sees the final installed feature set and later package installs cannot reintroduce removed packages. Reassess if future stages install more packages.
4. Clean up staging scripts after the transaction. Keep `bootc container lint` and the external final content checks.
5. Run a build from the same package/builder inputs as the untrimmed baseline. Record both package changes and actual image bytes. Keep the current actual-removals log in the image.
6. Run the working user-session gate from Task 1 and every original image/recovery test. Verify Japanese input and accessibility at the function level before calling this a user-safe optimization.

### Proposed Containerfile core

```dockerfile
COPY packages/protected.txt /tmp/lindoes-protected.txt
COPY build/codecs.sh /tmp/lindoes-codecs.sh
COPY build/everyday.sh /tmp/lindoes-everyday.sh
COPY build/look.sh /tmp/lindoes-look.sh
COPY build/trim.sh /tmp/lindoes-trim.sh
RUN bash /tmp/lindoes/build/desktop.sh \
    && bash /tmp/lindoes-codecs.sh \
    && bash /tmp/lindoes-everyday.sh \
    && bash /tmp/lindoes-look.sh \
    && bash /tmp/lindoes-trim.sh \
    && rm -f /tmp/lindoes-codecs.sh /tmp/lindoes-everyday.sh \
        /tmp/lindoes-look.sh /tmp/lindoes-trim.sh /tmp/lindoes-protected.txt
```

The complete patch includes surrounding context. To inspect it in a checkout of the matching PR revision:

```sh
git rev-parse HEAD
git apply --check /path/to/PR64-build-order.patch
# Apply only after confirming that this is the intended PR checkout.
git apply /path/to/PR64-build-order.patch
git diff --check
git diff -- image/Containerfile
```

These commands change only the checkout. Run the actual image build in the project's disposable CI/build environment; do not run package-removal scripts directly on the host.

### Done when

No unexpected package is removed; every protected capability survives; the size reduction is observed in the intended metric; the user session and recovery tests pass at the final head. Keep the exact measurement label: RPM contents, unpacked image, compressed registry transfer, or installed disk usage.

## 4. Task 3 — make rollback state durable and conservative

Targets: `image/base/usr/libexec/lindoes/auto-rollback`, `mark-healthy`, their systemd units, and VM update/recovery fixtures. The accompanying `code/rollback/README.md` describes the template's exact state layout and test results.

### Required state transition

The current boot must have a trustworthy identity; the previous deployment must exactly match the last durably recorded healthy identity; the current deployment must not itself be that healthy identity; no conflicting staged update may exist; and no prior attempt for this bad deployment may exist. Only then can recovery create a durable planned record, call rollback, verify the resulting deployment order, mark scheduled and request reboot.

A missing baseline means automatic action stops with a useful message. A failure to persist state means no boot-critical command runs. A failed or interrupted rollback command leaves a failure/planned record for deliberate recovery; it is not retried blindly. This is a proposed one-automatic-transaction policy, not an assertion that all possible failures can self-repair.

### Implementation sequence

1. Add the reproduced cases to a harness with fake bootc/systemctl and temporary paths. Retain the original control-flow reproduction separately from the proposed-template tests.
2. Add a shared lock between mark-healthy and auto-rollback. Also explicitly coordinate with the update service and greenboot's own rollback mechanism; a lock used only by these two helpers cannot serialize unrelated bootc invocations.
3. Use a same-directory temporary file, restrictive ownership/mode, verified sync, atomic rename and filesystem sync for health and attempt state. Do not continue after a failed state operation.
4. Use a stable deployment identity and a versioned attempt record with from/to/state. Validate recorded values before trusting them. Handle legacy marker migration deliberately; it must not authorize a new automatic attempt after an uncertain old attempt.
5. Write healthy state successfully before announcing success. Preserve attempt history so repeatedly receiving a bad deployment cannot silently reset the loop guard. Retain only a justified bounded history with deliberate garbage collection, not ad hoc deletion on every successful boot.
6. After bootc returns success, re-read status and verify the intended rollback target/order before rebooting. Command success alone is insufficient if another actor changed state.
7. Run all mock failures, then the actual guest lifecycle. Ensure the update fixture waits for the healthy baseline to be durably written; ordering only after a greenboot target may race the separate mark-healthy helper.

### Test matrix

Required cases include matching/missing/malformed known-good identity; no previous deployment; already-healthy current image; existing attempt; staged update; failed identity read; failed write/sync/rename; bootc failure; bootc success with unexpected resulting status; failed reboot request; interrupted process; repeated bad digest; and concurrent mark-healthy/update activity. Production identity values and actual `bootc status` schema must match the installed version.

### Done when

Mock tests prove decision/persistence behavior, VM tests prove systemd/greenboot integration, and repeated recovery never creates an automatic reboot loop. Explain that OS deployment rollback preserves mutable data and is not home backup.

Upstream filesystem semantics: https://bootc.dev/bootc/bootc-filesystem.7.html

## 5. Task 4 — publish application reports atomically

Targets: `GamesPageViewModel.cs`, the existing Application tests, and the Overview observer behavior. Keep this independent of the OS-image PRs.

### Implementation sequence

1. Convert the included synthetic reproducer into an xUnit test that subscribes to every relevant PropertyChanged event. Start with App 10 marked Critical, then refresh to a report containing only App 20.
2. Assert that every success callback observes a single coherent report: games, highlights, notices, coverage, timestamp and lifecycle. Existing before/after-await assertions alone miss the defect.
3. Split projection assignment from notifications. Assign backing fields directly; do not trigger notifications while assembling the replacement.
4. On successful scan, replace session, projection and completion metadata before announcing any success field. Keep prior data untouched on failure. Match the established Hardware/Readiness approach.
5. On importance changes, replace all projection fields together but do not change scan time or recall providers.
6. Run Application, CLI and WPF startup tests. Verify importance transfers only for surviving IDs and no refresh/navigation path starts duplicate scans.

### Integration sketch

```csharp
private void AssignProjection(GamesPageProjection replacement)
{
    games = replacement.Games;
    highlights = replacement.Highlights;
    notices = replacement.Notices;
    inventoryState = replacement.InventoryState;
    coverage = replacement.Coverage;
}

private void NotifyProjection()
{
    OnPropertyChanged(nameof(Games));
    OnPropertyChanged(nameof(Highlights));
    OnPropertyChanged(nameof(Notices));
    OnPropertyChanged(nameof(InventoryState));
    OnPropertyChanged(nameof(Coverage));
    OnPropertyChanged(nameof(InventoryStateText));
    OnPropertyChanged(nameof(CoverageText));
}

private void PublishCompleted(
    GameCompatibilityReportSession replacementSession,
    GamesPageProjection replacement,
    DateTimeOffset when)
{
    session = replacementSession;
    AssignProjection(replacement);
    completedAt = when;
    hasCompletedReport = true;
    scanFailureMessage = null;
    isScanning = false;

    NotifyProjection();
    OnPropertyChanged(nameof(CompletedAt));
    OnPropertyChanged(nameof(HasCompletedReport));
    OnPropertyChanged(nameof(ScanFailureMessage));
    OnPropertyChanged(nameof(IsScanning));
    NotifyLifecycle();
}
```

This is an integration sketch, not a complete replacement file. Reconcile the existing finally path to avoid duplicate completion announcements, and use the separate assign/notify pair for importance-only recomposition. Do not announce “scan completed” before the coherent state exists.

## 6. Task 5 — enforce the shareable-text boundary

Targets: game-name/highlight view models, automation labels and announcements, live-comparison display names, and report export tests. Keep raw diagnostic CLI output distinct from privacy-safe UI/export contracts.

### Implementation sequence

1. Enumerate the display-name flows: Steam manifest → report row → game view → highlight → Overview → automation name/live announcement → exported Markdown; Windows inventory description → live comparison → Markdown.
2. Add one small field-appropriate public-name projector at the shared presentation boundary. Prefer a trusted public catalog title where available; otherwise bound length and reject controls and recognizable local path/credential forms. Use a deterministic safe fallback such as a public Steam ID or normalized hardware label.
3. Apply it before any view or exporter sees the value. Keep Markdown escaping afterward for syntax protection. Avoid separate subtly different regexes in each page.
4. Test Windows drive paths, UNC paths, POSIX home paths, multiline/control strings, overlong input and synthetic credential-like text across all outputs. Assert absence of the synthetic private marker, not merely escaped backslashes.
5. Preserve legitimate Japanese titles, combining characters, punctuation, slashes in a public title, and normal names containing words such as Cookie or Account. Provider metadata and public game names need different policies; do not reuse a blanket provider blacklist unchanged.
6. Recheck expanded details and accessibility strings. A hidden/automation-only leak still violates the normal presentation contract.

### Done when

The synthetic path cannot appear through ordinary display/export paths; valid titles remain useful; privacy-safe export remains typed and escaped; raw diagnostics have explicit separate labeling. Do not promise perfect detection of arbitrary personal text in any free-form name.

## 7. Task 6 — deliver useful catalogs and load them once per scan

Targets: existing production JSON catalogs, schemas, `GameCompatibilityCatalog.cs`, default report-service composition and catalog/provider tests.

### Data delivery

1. Define the first supported cohort from agreed machines and user-selected important games. Obtain identifiers through local exports or user-provided data; do not publish a private inventory as a bundled dataset.
2. Create evidence records using the existing schemas. Record exact public identifier, capability/scope, source, verification date, environment/version, confidence and limitations. Keep test fixtures unmistakably synthetic.
3. Distinguish upstream statement, package/module presence, observed driver, owner test, and user report. Existing issue #68 explicitly prohibits Works/Partially works/Doesn't work without physical hardware evidence; upstream/VM evidence may only support “expected” notes while overall status remains Not tested yet.
4. Preserve the six internal hardware states and the six game states. Define an explicit UI mapping rather than flattening alternative_available or experimental into a green Works label. Keep status, evidence level and freshness separate fields.
5. Add CI validation for invalid IDs, schema-forbidden duplicate identities, missing provenance and accidental empty release catalogs. Detect legitimate same-scope disagreement and preserve it through ConflictingEvidence rather than rejecting all disagreements. Do not allow a single guessed record to pass a superficial “nonempty” product gate.
6. Publish coverage for the named cohort. Unknown outside the cohort is correct. For unresolved important items, link the next live test or explain the missing evidence.

### Provider implementation

1. Load/deserialize/validate the offline file once when a scan session begins.
2. Build an immutable lookup index keyed by Steam App ID.
3. Answer each game's lookup from that snapshot; do not reopen/reparse the file per game.
4. Obtain a fresh snapshot at the next explicit scan, not on every importance change.
5. Preserve provider-unavailable versus malformed-source outcomes and per-record freshness.
6. Test one load for N games; one new load for refresh; no mixed dataset version in a report; no load during importance-only edits; and unchanged unknown/conflict semantics.

Use the existing provider interface and composition point. A general plugin framework or database server is not needed for this step.

## 8. Task 7 — define the migration profile before its consumers diverge

Future scope: M1.5, M4.6 and M4.7. The reference project is preparation for that contract, not a change to the currently shipped raw inventory format.

### Profile contract

The sample carries version, locale, keyboard layout, time zone, selected important Steam IDs, curated app-choice IDs and safe vendor/product hints. It excludes account identities, file paths, serials, credentials, disk targets, boot commands and arbitrary registries/package commands. Hardware hints are advisory; the live Linux environment supplies actual device observations.

The included parser rejects unsupported versions, duplicate/unknown fields, malformed shapes, invalid IDs, unknown importance, excessive bytes and invalid collection sizes. It reads at most 1 MiB, caps chosen games at 512 and selections at 256; these are explicit reference budgets to review for the product, not a historical product requirement. It does not claim broad locale support: the example environment advertises only three locale/keyboard choices to demonstrate availability validation. Production must populate supported choices from the actual system/catalog.

### Build and run the reference

With a .NET 10 SDK, from `code/migration-profile`:

```sh
dotnet build MigrationProfile.Reference.csproj \
  --disable-build-servers -m:1 -p:UseSharedCompilation=false
dotnet bin/Debug/net10.0/MigrationProfile.Reference.dll
dotnet bin/Debug/net10.0/MigrationProfile.Reference.dll --inspect example.json
```

The first invocation runs 19 reference checks. The second prints a review plan; it does not apply anything. Example game/hardware IDs are synthetic and assert no support. The app-selection map is trusted application configuration, not a remote URL supplied by the imported file. Locale/layout names are interchange preferences to map and validate against the actual Linux system; the sample allowlists do not perform that discovery.

Integration trust boundary: ProfilePlanner must receive parser-validated input and a locally trusted catalog. The public record constructor is a data type, not a validation barrier, and trusted in-process callers can bypass the parser. RequiresUserReview is a presentation flag, not an approval token. A future executor must independently validate its operation and bind actual user approval to the exact reviewed plan.

### Production integration sequence

1. Agree the schema, field names, supported versions, byte/item budgets and upgrade behavior in an ADR. Reuse existing game-importance enums and normalized hardware contracts where appropriate.
2. Move the parser and models into an appropriate portable project or existing shared layer. Keep it independent of WPF, shell commands and the privileged installer.
3. Add a Windows preview/export UI with explicit selected games/apps/preferences and local destination selection. Export only the allowlisted profile, not the complete raw inventory.
4. On live media, validate the file and show imported preferences alongside current Linux observations. Unknown/newer versions produce actionable guidance and no action.
5. In first boot, build a typed review plan using local supported locales, curated app IDs and actual hardware choices. A profile cannot authorize an installation or choose the system disk.
6. Add an idempotent apply service after explicit confirmation. Journal each approved action's pending/in-progress/succeeded/failed/skipped state; a crash can resume without creating duplicate accounts or reinstalling successful apps unnecessarily.
7. Keep optional app installation asynchronous and retryable. Locale/keyboard/time-zone application must use platform APIs/services and an allowlist, never string interpolation into a shell.
8. Test import/export round-trip, migration between supported schema versions, no-profile first boot, interrupted apply, offline app install/retry and user edits overriding profile suggestions.

## 9. Task 8 — expand live observations without overclaiming identity

Targets: `LinuxProbe`, `Sysfs`, `LiveComparison`, existing fixtures and the future live-report UI.

1. Add explicit availability/completeness metadata for each source. A bus that could not be read must not appear as a confidently empty bus.
2. Preserve PCI subsystem information already collected and represent the count of model-equivalent observations. Keep physical observation identity distinct from catalog identity.
3. Do not borrow Adapter B's positive driver result for Adapter A when subsystem IDs differ. Where cross-OS physical matching is ambiguous, expose ambiguity rather than collecting serial numbers merely to force a match.
4. Bound imported inventories and parser recursion/string sizes. Keep backward compatibility with the current raw comparison format until a deliberate version transition is recorded.
5. Add user-triggered functional probes in live mode: speaker/microphone, keyboard/input method, gamepad buttons/rumble, Wi-Fi/Bluetooth reconnect and display configuration. A functional probe result has timestamp/environment and limited scope.
6. Test duplicate adapters, composite USB devices, unplugged devices, unavailable sysfs, driverless devices and different subsystem variants. Keep the disclaimer that driver binding proves recognition only.

## 10. Task 9 — everyday desktop and offline setup

Targets: image services/defaults, app-store bootstrap, VM user-session test, owner hardware checklist and future first-boot service.

1. Turn each accepted default into an implementation/evidence row: panel/taskbar behavior, click behavior, fonts, locale/input, app bundles, audio, printing, Bluetooth, power, Windows read-only volumes and reset scope.
2. Add a retryable Flathub setup path. Do not equate network-online.target with live internet. Track pending/complete/error/opted-out state, with bounded retries and a user-triggered retry.
3. Keep the desktop reachable offline. If apps cannot install, show the pending choices and resume when online. Do not claim the default apps are present merely because Discover is installed.
4. Reuse KDE settings and Discover. LinDoes' UI should coordinate the experience, not duplicate a package store or desktop settings engine.
5. Test Japanese composition in at least one Qt app, one GTK app and one Flatpak. Verify fonts, keyboard layouts, punctuation and switching input methods. Component installation alone does not prove text entry works.
6. Test suspend/resume, audio route switching, Wi-Fi/Bluetooth reconnect and multi-monitor scaling on actual target hardware. Capture the exact build/device versions.
7. Implement/test Windows-volume read-only behavior before calling the coexistence default delivered. Keep NTFS/hibernation/encryption policy explicit; do not silently modify Windows settings.
8. Verify updating vendor defaults preserves existing user customizations. Reset-to-LinDoes should show what it changes and restore only that scope.

Flatpak supports both system and per-user installations; select and document the intended scope rather than mixing them implicitly: https://docs.flatpak.org/en/latest/using-flatpak.html

## 11. Task 10 — NVIDIA and peripheral delivery

Use the full current bodies of issues #67 and #68. Do not replace them with the summaries here.

Issue #67 requires a separate NVIDIA image derived from the desktop; build-time matching kernel-devel/akmods; no compiler toolchain in the final variant; signed modules and shipped public certificate; NVIDIA-only boot arguments; and physical checks for loading, Wayland/Vulkan, suspend, NVENC and Secure Boot enrollment. CI throwaway keys prove only the signing mechanism. Long-term key custody/enrollment is a release decision. Reverify the current supported driver/GPU generation matrix rather than treating a version number in an old issue as timeless.

Issue #68 requires a machine-readable matrix with source, VM and hardware evidence separate, gamepads first, then major peripheral vendors. In-kernel modules and rules can be in the common image; out-of-tree drivers require the signed-module pipeline and optional variants/extensions. No hardware-tested status may be inferred from module-file presence.

### Coding sequence

1. Add kernel/userspace/module version metadata and matching checks to the image build.
2. Build modules in a builder stage, sign after the final module transformation and verify the actual package installed into the runtime image.
3. Assert that the standard desktop contains no NVIDIA package or blacklist regression.
4. Run non-NVIDIA VM boot/session/recovery tests for the NVIDIA image's fallback behavior.
5. Add actual physical key-enrollment/module-load tests. A `modinfo` signer field is not proof that the installed kernel trusts the signature.
6. Create the matrix schema and records with physical evidence empty until tested. Map the matrix into existing compatibility semantics rather than maintaining a conflicting second truth database.
7. Deliver the first Hardware Center view from those shared records and live observations. Add only the narrowly approved optional tool/variant actions with review and rollback.

Kernel signing reference: https://www.kernel.org/doc/html/next/admin-guide/module-signing.html

## 12. Task 11 — safe installation and restartable first boot

Future M4.7 work. This package intentionally supplies no executable disk-wiping command. A correct implementation needs the project safety gates and disposable-disk evidence first.

### Module boundaries

- Inventory/eligibility: read current disks and classify supported destination candidates.
- Plan: produce a typed immutable description of exactly which destination and partitions would change.
- Review: show destination model/capacity, destructive effects, preserved Windows disk and recovery instructions.
- Executor: a minimal privileged service accepting only the validated plan, rechecking device identity immediately before writing.
- Journal/recovery: persist progress and report interrupted/failed state; never silently retry an ambiguous destructive step.

These are boundaries, not a request for five generic frameworks. Prefer integration with a maintained installer/bootc backend. Bootc provides installation primitives, and its documentation describes external-installer integration; do not write a new partition engine to draw a nicer UI.

### Implementation sequence

1. Decide the initial firmware/filesystem/disk cohort and encryption support explicitly. Model unsupported layouts as refusal with guidance.
2. Build disposable fixtures: empty target; separate simulated Windows disk; same-disk Windows; BitLocker/hibernated-style metadata; small disk; disconnected target; changed device name; ambiguous removable media; already-installed system.
3. Implement eligibility and plan generation as pure/read-only code. Assert that the live media and protected Windows disk are never proposed as an automatic target.
4. Bind user confirmation to the exact reviewed plan. A changed disk fingerprint invalidates the plan rather than reusing a stale `/dev/sdX` string.
5. Integrate the installer executor in VMs. Verify the target's boot assets are on the intended target and unrelated disks/EFI contents remain unchanged. Keep same-disk coexistence out of scope.
6. Inject failure at each destructive boundary; record what happened and the supported recovery. Test cancellation only where the executor can actually stop safely.
7. Install the unconfigured system without default credentials. First boot creates an account and applies only the approved migration preferences through restartable actions.
8. Test power loss/restart during first boot, changed preference choices, app install failure and no-network operation. A failed optional app must not force reinstalling the OS.
9. Qualify real hardware only after the fixtures, interruption tests, review and recovery guide pass.

## 13. Task 12 — release engineering and genuine update delivery

Bring artifact identity/testing delivery forward; keep final Stable qualification after the whole product journey. Use separate trust decisions for OCI signing, Secure Boot and module signing.

### Build identity

Create a machine-readable manifest for each candidate: source commit; workflow/run; builder/base digest; exact RPM NEVRAs/repos; kernel/bootc versions; variant; image digest; SBOM digest; test results; supported profile version; and previous stable digest. Keep release evidence associated with the immutable artifact.

### Signing and promotion

1. Select registry, signer identity and custody policy. Prepare the configuration for review before requesting any owner-controlled secret action.
2. Build one candidate. Generate manifest/SBOM and sign its immutable digest.
3. Verify the signature with an explicit expected signer/identity/repository policy. Never use an accept-any signer pattern as the release gate.
4. Configure the installed device's image trust policy. bootc honors container-image policy; simply running a CI sign command does not enable target enforcement.
5. Run the VM registry update from the published candidate digest, including missing/wrong signature, interrupted download, low disk space and failed health cases.
6. Publish Testing and collect pilot evidence. Promote the exact tested digest to Stable, without rebuilding it.
7. Retain previous artifacts, publish changelog/support scope, and quarantine a failed digest so update checks do not reapply it automatically.
8. Provide a graphical view of current version/channel, pending update, restart requirement and recovery. Schedule reboot with the user's workflow; do not interrupt games or work unexpectedly.

### Verification matrix

Keep the existing local-archive test as a fast deterministic test. Add the registry test rather than replacing the old one. Verify user settings/home persistence, channel switching, release upgrade, repeated bad update and recovery with no network. Verify Flatpak and firmware update UX separately; OS rollback does not rewind their mutable data automatically.

Reference: https://bootc.dev/bootc/bootc-upgrades.7.html ; https://bootc.dev/bootc/bootc-security.7.html

## 14. Task 13 — backup, Windows packaging and final acceptance

Backup should integrate a maintained backup engine and a small user flow: choose destination, explain scope, enable schedule, show last successful backup, and restore a chosen snapshot to a safe target. Keep credentials outside logs. A restore test with representative documents, localized names, symlinks and application data is the completion proof. Decide exclusions deliberately; do not back up caches indefinitely or silently omit user data.

Package the Windows assistant so the pilot user does not need an SDK and repository checkout. Choose supported Windows versions, self-contained/runtime dependency policy, version metadata, release signing and update behavior. Test a clean standard-user machine. Keep initial scanning read-only and non-elevated.

Run the existing manual checklist for Narrator, keyboard, contrast, 100/150/200% scaling and mixed DPI. Add Linux counterpart cases. Link results to a build and machine; failed checks become scoped defects. Do not mark them passed from a headless unit test.

The final acceptance run starts with Windows assessment, exports a reviewed profile, boots the live image, tests hardware, installs to the supported separate/empty target, completes first boot, installs/uses apps, performs an update and rollback, and restores home data. Record every stage's actual result. That is the finish gate for the defined MVP.

## 15. Suggested next coding-agent assignment

Use this as a self-contained starting brief, then include the current issue/PR body and the attached exact findings. It is deliberately scoped to the immediate engineering block rather than asking one agent to invent the entire distro in one change.

```text
Continue LinDoes at the current live main and open PR heads. Read AGENTS.md,
PRODUCT_VISION, ROADMAP, the complete relevant issue/PR bodies and the
2026-12-09 QA findings. M4 is the active milestone. Preserve the accepted
Fedora bootc/KDE architecture, privacy semantics and later destructive gates.

First task: make PR #65's real Plasma user-session gate diagnosable and pass
for the correct reason. Current evidence: the greeter starts, but the
lindoes-visual user session does not. Capture bounded guest/session logs,
make preparation fail on actual errors, identify the root cause, fix it,
and prove a real session plus normal application startup. Keep a negative
test in which the greeter starts but the user session fails. Preserve all
existing boot, update, manual rollback and failed-update rollback tests.
Do not weaken the gate or disable security mechanisms to get green CI.

Prepare independent focused follow-ups for:
- PR #64 build-stage ordering: full protected checks run only after required
  packages exist; installation and trim stay in one layer; later scripts
  survive desktop.sh deleting /tmp/lindoes; measure actual image savings.
- rollback health/persistence defects: positive known-good match, durable
  attempt journal, explicit failed/ambiguous state and no reboot on failed
  persistence; coordinate with greenboot and the update service.
- atomic Games publication and safe display-name projection, each with its
  reproduced regression and preserved existing behavior.

For each change map every criterion to implementation and evidence. Report
exact source head and CI run; distinguish mocks, VM tests and physical tests.
Update current records with verified facts, preserve history, and keep
proposals labelled. Reuse PR #66 for repository-record reconciliation.
No completion claim may rely on package presence, a greeter-only pass or an
old green head. Leave the next single task and remaining blockers explicit.
```

Normal project authorization and review rules still apply to actual implementation/merges. This review did not change them, send GitHub messages, or merge work.
