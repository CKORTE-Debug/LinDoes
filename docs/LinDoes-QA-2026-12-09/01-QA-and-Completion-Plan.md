# LinDoes: whole-project QA and completion plan

Reviewed 9 December 2026, Japan Standard Time. Main source: `401e24e12bfc13cd709c231b0e0d8f931d0f7213`. Recommendations are proposed unless identified as existing accepted decisions. This is a source, automated-test and CI-evidence review, with explicit limits for physical hardware and interactive use.

## 1. Assessment

LinDoes has a useful engineering foundation and a coherent reason to exist. Its strongest direction is a Linux desktop that helps a Windows user understand compatibility, try their PC, migrate gradually, use a familiar desktop, and recover from updates. The current implementation supports parts of that journey; it does not yet deliver the complete journey.

Keep the Fedora bootc/KDE direction, the typed C# application architecture, the honest compatibility model and the real VM update tests. The next work should close integration and evidence gaps. A base rewrite or a new kernel would consume effort without resolving the defects found here.

The appropriate current description is an engineering prototype with several substantial working components. It is not a finished daily-use distribution, a complete migration product, or a publicly qualified stable release. There is no defensible single completion percentage: the scanner, data coverage, desktop session, installer and release process are at different stages.

The immediate problems are concrete: the real desktop-session gate fails, the trim PR has a build-order defect, rollback state handling has reproduced failure cases, both shipped compatibility catalogs are empty, and application publication/privacy edge cases need correction. After these, the project needs functional desktop validation, hardware coverage, a migration profile, live media, safe installation, first boot, backup/restore, signed delivery and support policy.

## 2. What was examined and proved

Sources included the repository instructions; vision, roadmap, architecture, safety, design and Definition-of-Done documents; the repository canonical records; the C# Core/Application/Desktop/CLI and live-probe code and tests; all OS image files; the image and .NET workflows; exact open PR heads; and relevant GitHub job logs. No existing LinDoes folder or records were found in the accessible Google Drive searches or folder inventory, so a dedicated canonical folder was created under the user's standing instruction. The repository's older record set was read and retained as project history.

Implementation source: https://github.com/CKORTE-Debug/LinDoes/tree/401e24e12bfc13cd709c231b0e0d8f931d0f7213

The local portable test run passed 501 tests: Core 295, Application 119, CLI 61, and LiveProbe 26; zero failed or skipped. A temporary .NET 10.0.405 SDK was obtained from Microsoft's release distribution and its SHA-512 checked against release metadata. The environment needed single-node MSBuild with build servers disabled. Existing CA1416 platform-annotation and CS8631 nullable-test warnings remain. Windows-native and WPF tests were not run locally on Linux; their hosted CI results are a separate source of evidence. No claim here certifies Narrator, high contrast, mixed DPI or real device behavior.

The December 9 main OS-image run passes image builds, lint/content checks, VM installation, display-manager startup, update, manual rollback and a deliberately broken update followed by automatic rollback. Those are real accomplishments. The VM gate on main checks the display manager, not a fully usable logged-in Plasma session. The latest run reports 1,633 RPM packages and a 6.45 GB Podman image; that number is not idle RAM, download size or final installed disk usage.

Main image evidence: https://github.com/CKORTE-Debug/LinDoes/actions/runs/48219589906

All 20 main image shell scripts/helpers passed Bash syntax checks. Focused sandboxed rollback tests and compiled application reproducers found defects that the existing suites do not cover. The separate migration-profile reference in this package builds with zero warnings and passes 19 checks. The proposed recovery helpers pass 31 hermetic tests with inert boot-management commands; that is not VM integration evidence. Proposed fixes are not merged, and no new VM build, real installer, public release or boot operation was executed during this review.

### Evidence labels

- VERIFIED SOURCE: inspected code/configuration at a named commit.
- VERIFIED TEST: a test actually executed, or exact-commit CI/log evidence inspected.
- REPORTED: a claim not independently established here.
- PROPOSED: a recommendation requiring normal project review, not an accepted product change.
- UNVERIFIED: runtime, hardware or user-experience evidence is absent.
- HISTORICAL/SUPERSEDED: useful history that must not drive current sequencing.

## 3. The goals to preserve

The accepted product is general-purpose. Gaming, work, development, media and everyday desktop use are first-class. It should make routine tasks understandable without removing expert control. Windows coexistence, retained hardware functions, private local assessment, safe updates and gradual migration are central. The light lavender/plum design with restrained cyberpunk accents is accepted; it is not an invitation to fork KDE or invent a desktop framework.

Product vision: https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/docs/PRODUCT_VISION.md

The current roadmap's MVP requires Windows assessment and a saved profile; a live USB report using actual Linux observations; installation to a separate/empty drive; first boot applying the profile; everyday apps and peripherals; healthy updates and rollback; a gaming option including supported GPU variants; and a simple home backup tool. Same-disk Windows installation, boot repair and Linux removal remain later work with stronger safety gates.

Roadmap: https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/docs/ROADMAP.md

The proposed definition of a polished v1 is: a user completes that entire journey without needing a terminal for the normal path, without losing Windows or personal data, and with truthful explanations when a capability is unavailable. A failure should leave an understandable recovery path. This is a better finish criterion than adding more features or reducing one size number.

## 4. What is already good

### 4.1 Architecture and semantics

Core models, typed Application services/view models, and WPF views are meaningfully separated. The desktop does not need to parse CLI JSON for its own internal API. The live probe can reuse models while a future Linux UI remains independent of WPF. Preserve those boundaries; do not port the whole Windows view layer just to share domain logic.

The compatibility states distinguish unknown knowledge, unavailable providers, conflicting evidence and actual incompatibility. Hardware claims are capability-specific. An unknown device is not automatically supported or unsupported. These rules are particularly valuable for vendor headsets, controllers, anti-cheat games and specialized peripherals.

### 4.2 Privacy and user control

Default scanning is local, read-only and non-elevated. Importance is selected by the user and remains session-only. Provider failures are not automatically rewritten as incompatible games. The export pipeline deliberately limits output and escapes Markdown. The findings below concern incomplete handling of hostile display names, not an observed telemetry or upload path.

### 4.3 OS foundation and tests

The image has explicit build stages, an upstream package base, KDE integration, Japanese-input packages, codecs, printing, Bluetooth and power-management components. Existing VM tests exercise actual deployment transitions and failed-update rollback. Keep those tests even when adding registry and graphical tests: they isolate useful failure modes.

The current trim logic is more careful than a broad package purge. It names removal groups, tests dependency closure, logs the actual removed set and protects capabilities. Its current order is wrong; its protections should remain.

### 4.4 Scope discipline

The project has already rejected a new kernel, desktop forks and premature destructive installation. Keep that discipline. The added value is the user journey and reliable integration of established components.

## 5. Current delivery state

Main is `401e24e12bfc13cd709c231b0e0d8f931d0f7213` from PR #63. The repository currently reports public visibility. No published GitHub releases were returned. Main branch metadata reports `protected: false`; required release checks should be addressed before stable publishing, with the actual repository ruleset configuration checked at that point.

PR #64, trim, is open at `597e2411a56c70c0fcadf144d3e952396858b6b7`. Its .NET checks pass; its OS build fails before a finished image or current-head size measurement.

PR #65, visual verification, is open at `bf1ae18b5394f3cec68c9c7b424974bfb694942b`. Its .NET checks, image build and greeter check pass; its actual Plasma session test fails. Later update tests in that run are skipped after the session failure.

PR #66, canonical reconciliation, is open at `176c37d2bb390b7a73d9d8d3fca5ee6c1d72214e`. Reuse its work, but refresh its now-stale pending-CI statements and the new issues. Open product issues include #62 (trim), #67 (NVIDIA variant/signing), and #68 (peripheral matrix). PR #5 remains historical/superseded and should not be revived.

PRs: https://github.com/CKORTE-Debug/LinDoes/pull/64 ; https://github.com/CKORTE-Debug/LinDoes/pull/65 ; https://github.com/CKORTE-Debug/LinDoes/pull/66

## 6. Priority QA findings

Severity here is relative to making a releasable product. A planned, unfinished feature is explicitly labelled; it is not retroactively called a defect in an earlier bounded milestone.

### QA-01 — P1: the usable-desktop gate fails

PR #65 reaches Plasma Login Manager, then logs “Plasma desktop did not start for lindoes-visual.” The cause is not established: CI account creation, PAM/account state, effective autologin settings, session selection and actual Plasma startup remain candidates. It would be inaccurate to conclude either that all real logins are broken or that this is a harmless test-only problem.

Collect bounded guest journals, account status without password hashes, login-manager configuration, logind session state, user-service failures, compositor logs and relevant SELinux denials before changing behavior. Make setup fail immediately if creating/configuring the test account fails. Keep the real-session gate. Require an active graphical session, sustained KWin/Plasma operation and a normal app launch, with screenshots as additional evidence.

Failing job: https://github.com/CKORTE-Debug/LinDoes/actions/runs/47302169240/job/144936153380

### QA-02 — P1: rollback's health and persistence guards are incomplete

The original `auto-rollback` script allows rollback when the known-good file is absent. It also proceeds after failure to write the attempted marker. Both paths were reproduced using the original control flow with temporary paths and inert bootc/systemctl commands. `mark-healthy` can clear the old guard even if its healthy-state write fails.

Require an identified previous deployment that exactly matches a durably recorded healthy deployment. Persist an attempt record before any boot-critical command, check every write/sync/rename, and distinguish planned, scheduled and failed transitions. Preserve a conservative one-automatic-attempt limit for each bad deployment. A failed or interrupted bootc command has an ambiguous outcome; blindly retrying a command that swaps deployment order can undo recovery. Record the failure and expose deliberate recovery.

The included templates implement this small state model for review. Mock tests do not certify the systemd/greenboot lifecycle. VM tests must cover first boot, missing/corrupt state, full disk, interrupted writes, failed commands, recurrent bad updates and persistent user data.

Source: https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/image/base/usr/libexec/lindoes/auto-rollback

### QA-03 — P1 for product readiness: both production catalogs are empty

The hardware catalog has `devices: []`; the game catalog has `records: []` with dataset version `2026.07.20-empty`. The default services use those files. The engine can report honest unknown states, but it cannot answer substantive compatibility questions from the bundled data.

Build a reviewed starter dataset around the first supported machine profiles and their explicitly important games. Preserve source, date, scope, identifier and environment. Driver binding, upstream support, owner testing and general game compatibility are different kinds of evidence. Steam Deck reports must not silently become universal desktop Linux claims; a single-player result must not hide a multiplayer anti-cheat blocker.

Add release checks for empty catalogs, invalid identifiers, schema-forbidden duplicate identities, missing provenance and incorrectly promoted synthetic fixtures. Preserve legitimate disagreement between sources through the existing ConflictingEvidence semantics rather than rejecting every disagreement. Track evidence coverage separately from compatibility. Do not invent records to meet a numeric target. Unknown remains correct when evidence is absent; the product must make that uncertainty actionable through live testing.

Catalogs: https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/data/hardware-compatibility/catalog.json ; https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/data/game-compatibility/catalog.json

### QA-04 — P1 against the privacy contract: display names bypass some protections

A compiled synthetic test placed a path-like value in a game name. It survived into the view model and Markdown report. A synthetic imported hardware description similarly survived the live-comparison output. Escaping Markdown changes rendering syntax; it does not remove private paths. This is a reproduced input-handling gap, not evidence that the owner's actual data leaked or was uploaded.

Use one explicit display-text boundary for UI, accessibility names, summaries, announcements and exports. Prefer trusted catalog names when available. Reject or replace recognizable local paths, controls, credentials and overlong text while preserving legitimate names and Japanese text. Keep raw data out of default output. Tests must cover all output paths and legitimate titles containing punctuation; do not introduce an indiscriminate blacklist that destroys useful names.

### QA-05 — P2: Games publishes incoherent intermediate state

`GamesPageViewModel.Publish` assigns properties through notifying setters one at a time. A subscriber such as Overview can see new Games and old Highlights/Notices/Coverage. The compiled reproducer observed Games=[20] with Highlights=[10], while the page still identified the display as previous data. Hardware and Readiness already provide a better assign-then-notify example.

Compute a complete replacement first; assign all related backing state including timestamp/report completion; notify only after the state is coherent. Add observer tests at each notification, on both first scan and refresh, with important-game transfer and failure retention. Keep one shared scan coordinator and avoid rescanning during importance changes.

### QA-06 — P1 for PR #64: trimming verifies future stages too early

The trim script requires `fcitx5`, `fcitx5-mozc` and CJK fonts before `everyday.sh` installs them. The failing job reports exactly those missing packages. The current removal pass removed the named packages without the earlier dependency cascade; retain that protection.

Install all prerequisite stages and trim in the same filesystem layer, then run final capability checks. `desktop.sh` deletes `/tmp/lindoes`, so later scripts must be copied outside that tree or cleanup moved into the orchestrator. The included patch does this without modifying the shared checkout.

Do not move trimming into a later additive layer and claim image savings. An earlier attempt reduced installed package contents by 594 MB but increased the image listing from 6.45 to 6.58 GB. The current head has no successful finished-image measurement. Compare source/package-equivalent builds and report image transfer, unpacked contents and installed footprint separately.

Failing job: https://github.com/CKORTE-Debug/LinDoes/actions/runs/47303881368/job/144941894454

### QA-07 — P2: offline first boot and recovery need functional tests

Flathub setup writes its completion marker only after success, which is correct. It is a oneshot with no same-session retry path if first boot is offline. Reconnecting later may leave the store unconfigured until another explicit start or reboot. Add a bounded idempotent retry, visible setup state and a user retry path. Store availability must not block entering the desktop. Respect deliberate user opt-out rather than re-enabling their disabled remote forever.

Similarly, the wanted network health check currently treats an inactive NetworkManager like an offline PC. Absence of internet is normal; failure of a required local network service after an update is a different condition. Define the distinction and test active-but-offline, captive portal, intentionally disabled service and failed service. A missing cable must never cause rollback.

### QA-08 — P2: live probe limits must be explicit before richer claims

The M2 comparer intentionally groups by bus/vendor/product. Two same-model devices or PCI subsystem variants can collapse into one row, and a driver bound to one matching entry can represent the group. This matches the narrow original ADR, so it is a scope limitation rather than an original-M2 regression. Before M4.6/M3 per-device UI, preserve instance counts and subsystem context where safe, and expose ambiguous correspondence.

The imported Windows inventory also needs explicit supported-schema, bounded-size, bounded-device-count and identifier validation before it becomes a first-boot handoff. Missing/inaccessible sysfs subtrees should produce a completeness warning rather than a misleadingly complete empty scan. Keep “observed,” “driver bound,” “tested capability” and “catalog evidence” separate.

### QA-09 — P2: production provider repeatedly parses the same catalog

The focused harness observed six catalog opens/parses for six game lookups. Cache an immutable parsed/indexed snapshot once per scan or provider session and refresh it deliberately. Do not introduce a global cache with hidden staleness. A representative large synthetic library should prove one catalog load per scan and preserved unknown/error semantics. This is a scalability fix; no real-device scan time was benchmarked here.

### QA-10 — P2: current project records conflict

README names M2 active. Current-state canonical names M1/Issue #43 and says delivered export/image work does not exist. Active-task canonical names M4 but an old issue and obsolete stage numbering. The requirements summary still calls M1 active. C-002 says no base is selected, while ADR 0006 selects it. The actual base script uses `dnf --installroot` and the project's package list, while the ADR still describes the bootc minimal-manifest command. OS-name/signing questions and merge-workflow records also need reconciliation against newer accepted decisions.

Correct current summaries while preserving decision history. Use Drive for canonical continuity under the current standing instruction; keep repository ADRs, issue acceptance criteria and implementation guidance self-contained so coding agents do not depend on chat-only context. Reuse PR #66 and update it rather than creating another competing repository record set.

### QA-11 — planned release gates: distribution, trust and hardware are not complete

The reviewed workflow builds local images and logs. It does not establish a published signed registry, channels, SBOM/provenance, installer media or a stable release. The local OCI-archive update test does not exercise the future registry pull, signer rejection or channel promotion path. These are unfinished M4.8 deliverables.

Three trust chains need separate proof: container-image signatures; firmware/bootloader/kernel Secure Boot; and NVIDIA module signing/enrollment. bootc uses container signature policy, and signatures are not universally required by default. The installed target must reject an unsigned or wrong-signer candidate. A signature created in CI is only half the work.

Official bootc security reference: https://bootc.dev/bootc/bootc-security.7.html

NVIDIA, GPU acceleration, suspend/resume and physical peripheral features need real-machine evidence. A package existing, a module having a signer string or a VM booting does not establish those capabilities. Retain optional variants and per-feature status instead of putting every vendor daemon into the general base.

### QA-12 — planned desktop features should not be marked delivered by package checks

Default app bundles, first boot, reset-to-defaults, a graphical OS update flow and Windows volumes shown read-only are described but not complete in the reviewed source. Hardware video packages also have nonfatal install paths, so software codec presence must not be presented as verified hardware acceleration. Track each user-visible capability and its evidence.

The current VM scripts can fall back to BIOS if OVMF is unavailable; this is not a Secure Boot test. Make firmware mode explicit in the release matrix. Move test-only accounts/autologin/root update helpers into a disposable CI derivative before public distribution. The current conditional activation reduces risk, but a tested disk can retain state when test flags are later removed.

## 7. Completion plan in dependency order

### Stage A — establish one trustworthy baseline

Refresh current status and PR #66. Keep M4 active and record the existing owner exception for M1 manual validation. Diagnose/fix PR #65's session gate, fix PR #64's stage order, harden rollback state, and correct application publication/privacy defects in focused changes. Work can be prepared in parallel on independent branches, but final integration must pass the combined desktop and recovery gates.

Exit: actual user login and one normal application succeed; injected broken sessions fail the gate; trim savings are measured without lost capabilities; rollback state tests and full VM transitions pass; UI observers see coherent state; hostile names cannot expose raw paths through normal outputs; updated canonicals match live GitHub.

### Stage B — produce a traceable testing artifact and finish everyday use

Bring a minimal part of M4.8 forward so real hardware testing can use an identified, checksummed and verified artifact. This is a proposed sequencing change, not a claim that all release engineering is now complete. Capture source SHA, base/builder digest, RPM NEVRAs, kernel/bootc versions, test results and an artifact digest. Do not rebuild a different image after testing and call it the same candidate.

Close the everyday matrix: cold boot/login/logout; app installation and launch; offline first boot and reconnect; Japanese composition in Qt, GTK and Flatpak apps; audio output/input/device switching; printing/scanning; Bluetooth pairing/reconnect; suspend/resume; displays/scaling; keyboard/accessibility; and updates preserving user preferences. Split VM evidence from physical evidence. A checkbox based solely on package installation is not completion.

Exit: a named development image is available and the agreed everyday cases pass on the supported pilot machines, with exact known limitations.

### Stage C — make the compatibility product useful

Populate the curated catalogs with sourced data for the pilot cohort. Add strict release catalog validation, one-snapshot-per-scan loading, freshness and environment information. Do not scrape external providers without checking their API/license and consent requirements. Bundled reviewed records remain a valid first route.

Design the version-1 migration-profile contract now because M4.6 and M4.7 depend on it even though M1.5 is listed later. Share the contract and parser, not WPF views. Export only selected preferences, public game IDs/importance, curated app choices and safe hardware hints. Avoid accounts, raw device paths, serials, boot changes or arbitrary package commands. The Linux side validates, shows a preview, then applies approved choices through narrow services.

Package the Windows assistant as a versioned user-oriented binary, with an explicit runtime/portable policy, version metadata and a clean standard-user launch/scan/export check. The migration journey should not require installing an SDK or cloning the repository. Decide supported Windows versions and release signing before distributing this binary as stable.

Exit: the owner's selected important games and hardware have truthful sourced outcomes or clear unresolved states; a profile round-trips and produces a reviewable first-boot plan; malformed/newer/oversized input cannot trigger action; the Windows binary runs on the supported clean standard-user environment.

### Stage D — hardware variants and the first Hardware Center slice

Use issues #67/#68 and the existing per-capability model. Stabilize AMD/Intel baseline first; build the supported NVIDIA variant with matching kernel/module/userspace versions and real Secure Boot tests. The owner's reported RTX 5070 is one useful target, not proof of coverage across NVIDIA generations or hybrid laptops.

Hardware Center first shows identity, observed driver, evidence, capabilities and a narrow next action. A proposed variant switch shows its source/target, download estimate, reboot requirement and recovery route. It must not install arbitrary kernel packages directly from UI code. Vendor tools remain optional. A mouse with pointer movement but no profile/RGB/battery support is partial, not full.

For issue #68 specifically, source and VM evidence do not authorize Works/Partially works/Doesn't work: those statuses require physical hardware evidence. Until then, overall status remains Not tested yet and upstream expectations stay in notes. Keep this stricter matrix rule distinct from older catalog evidence and from mere driver recognition.

Exit: each claimed device feature has the required environment-scoped evidence; untested stays untested; signed variant upgrade and rollback pass; optional tools can be enabled/reversed without bloating every machine.

### Stage E — gaming variant

Layer gaming behavior on the validated desktop: Steam/Proton, agreed controller tooling, optional Gamescope/MangoHud/GameMode and a Big Picture session. Avoid making a renamed overlay or a long package list the acceptance criterion. Verify installs, launches, save retention, controller input, audio, updates and recovery using representative titles chosen by the owner. Scope anti-cheat and multiplayer restrictions separately. General-purpose desktop work must remain usable.

Exit: install-and-play works on the supported GPU/device cohort; unsupported games are stated honestly; switching session/variant does not invalidate desktop or update behavior.

### Stage F — live USB and the migration handoff

Build a genuine try-mode live image and integrate the existing read-only probe into an approachable report. A bootc disk artifact or installer ISO is not automatically a live try-before-install session. Show Windows inventory, current Linux observations and evidence-based capability results distinctly. Add explicit functional checks for things detection cannot prove, such as microphone input, controller rumble or wireless reconnect.

Exit: the live image boots in VM and on pilot hardware; the report handles missing/imported profiles; protected Windows volumes are not written; unplugged devices and ambiguous matches are explained; live mode does not silently install anything.

### Stage G — separate/empty-drive installation, first boot and backup

Integrate a maintained installer with bootc rather than building a bespoke partition engine. Initially support a clearly specified UEFI and disk-layout cohort. The destination selector must distinguish the live USB, Windows disk, empty destination and ambiguous layouts. Use disposable VM disks to prove the second disk and its EFI/Windows contents are untouched. Refuse ambiguity.

Use a typed reviewed installation plan and a small privileged executor. Re-read device identity immediately before writing and bind confirmation to the reviewed plan; device names can change after hotplug. Profiles must not choose a target disk or authorize destructive actions. Test interruptions and recovery before any real-device qualification.

First boot must be resumable: choose language/input/network/account/privacy/apps, validate imported preferences, show pending/skipped/failed work, and resume after network or app-install failure. Persist per-user settings without overwriting existing customizations on update. Backup must include a demonstrated restore of representative home files and application data to an empty test home; an OS rollback is not a personal-data backup.

Official bootc installation reference: https://bootc.dev/bootc/bootc-installation.7.html

Exit: install, interruption/retry, first-boot resume, profile application and home restore pass in disposable fixtures, followed by the supported physical qualification. Same-disk Windows resizing remains a separate later milestone.

### Stage H — qualify Stable and Testing

Build once, test the immutable digest, sign it and promote that same digest through Testing and Stable. Enforce signature verification on the device. Preserve rollback artifacts and quarantine rejected digests so automatic updates do not immediately reapply a known-bad build. Provide understandable update status and restart timing; do not unexpectedly reboot an active user's work.

Add registry-backed update tests, failed signature rejection, network/power interruption, low disk space, corrupted health state, channel switching and Fedora-major upgrade qualification. OS images, Flatpaks, firmware and home data have different update/recovery lifecycles; present them coherently without pretending one rollback undoes all of them.

Publish release notes, source/component licenses and notices, supported hardware/Windows versions, known limitations, servicing window and a recovery guide. Decide signing custody, registry ownership and project license deliberately. These are concrete pre-release decisions, not reasons to stop coding the current fixes.

Exit: the complete Windows-assessment → live-test → install → use → update → recover → restore journey passes on an explicitly supported cohort. Stable promotion has evidence and a rollback owner.

## 8. Performance and size policy

Measure separately: compressed download bytes; unpacked container/root filesystem bytes; installed system footprint including Flatpak runtimes; retained rollback/update storage; idle memory and CPU after a defined settle period; cold boot to usable desktop; app launch latency; scan duration; suspend/resume; and update bytes/time. Use fixed hardware/VM resources, the same package snapshot and the same measurement protocol for comparisons.

The 6.45 GB image does not prove runtime bloat. Removing a wallpaper can reduce storage without affecting background CPU. Removing a daemon may improve idle behavior, but only measurement proves it. Removing fonts, accessibility or Japanese input can make a smaller image miss the accepted product goals. Prefer optional workload/vendor components and avoid disabling safety services merely to improve a benchmark.

First establish a reproducible baseline, then set regression budgets from it. A provisional alert at a meaningful relative increase is useful, but no absolute RAM/boot target should be represented as achieved before measurement. Record medians plus slow cases and test while normal apps are in use.

## 9. User experience to aim for

The migration assistant should answer: what is known to work; what I may lose; which important games need attention; which alternatives exist; and what I can verify in the live session. It should not issue a blanket “safe to install” verdict from incomplete data.

The installed system should present a small number of coherent surfaces: Welcome/first boot, Hardware Center, app installation, Updates & Recovery, and Backup. Reuse KDE Discover and system settings where possible. Keep driver/provider details in progressive disclosure. Keep ordinary actions keyboard-accessible, localization-ready and understandable without developer terminology.

Retain user customization. A theme update should not overwrite a chosen wallpaper or input preference. Reset-to-LinDoes should be a deliberate reversible action with a clear scope. Light, dark and gaming themes need contrast/focus validation at different scaling, not only generated wallpapers.

## 10. Release acceptance and remaining uncertainty

Before a public stable release, require all of the following: a genuine logged-in desktop; truthful and useful compatibility data; no normal-path privacy regressions; no unsafe automatic rollback on missing state; verified update signatures; tested rollback and recovery; protected Windows coexistence for the supported installation route; first-boot/profile resume; demonstrated backup restore; real GPU/peripheral evidence for each claim; and documented accessibility and support limits.

The review cannot establish physical hardware behavior, interactive Windows accessibility, production registry delivery, NVIDIA Secure Boot, installation safety on real disks, or a complete migration journey because those executions have not happened here. A passing unit suite does not fill those gaps. The included code is reviewable work toward them, with its validation level recorded.

This review found no reason to restart the project. It found a reason to prioritize integration, evidence and the complete user journey over further expansion. The next coding task should make the desktop gate reliable and meaningful, while the independent trim and rollback corrections are prepared and verified in parallel.
