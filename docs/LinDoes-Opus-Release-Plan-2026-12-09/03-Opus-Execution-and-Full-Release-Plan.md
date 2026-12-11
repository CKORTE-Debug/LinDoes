# LinDoes: Opus execution plan, public release and the complete migration lifecycle

Prepared 9 December 2026, Japan Standard Time. This is a proposed implementation and release plan within the accepted LinDoes vision. It complements the existing QA and coding guide. Release names, support policy, sequencing changes and new task boundaries below are recommendations until adopted; they are not silently accepted product decisions.

## 1. The recommendation

Use Opus as the principal implementation agent. Give it one complete, reviewable outcome with the relevant evidence, constraints and completion criteria. Let it choose the smallest sound internal implementation. A strong model benefits from precise interfaces and failure cases; it does not need every line of an implementation dictated in advance.

Keep the working GitHub-connected Copilot route. This plan does not require changing subscriptions or models. The exact Opus version, product surface, account entitlement and available execution tools are not independently verified. A model selection does not establish terminal, VM, filesystem or artifact access. Current official VS Code documentation distinguishes the model from its execution environment: https://code.visualstudio.com/docs/agents/run/agent-harnesses

The immediate assignment remains PR65's actual Plasma-session failure. Prepare trim and recovery corrections separately. Finish the current foundation before expanding image variants or installer behavior. Application corrections can proceed independently when explicitly assigned, without mixing them into the image PR.

The long-term product should remain a general-purpose desktop that makes Windows migration and coexistence understandable, preserves useful hardware functions, offers optional workloads, respects privacy, and recovers predictably. It should use Fedora bootc and KDE well. A custom kernel, KDE fork, new package ecosystem or general-purpose plugin framework is not required to accomplish that goal.

Accepted vision: https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/docs/PRODUCT_VISION.md

## 2. What is current and what this follow-up adds

The live repository and PR heads were rechecked and remain main 401e24e12bfc13cd709c231b0e0d8f931d0f7213; PR64 597e2411a56c70c0fcadf144d3e952396858b6b7; PR65 bf1ae18b5394f3cec68c9c7b424974bfb694942b; PR66 176c37d2bb390b7a73d9d8d3fca5ee6c1d72214e. Main's December 9 image run succeeds. PR64 and PR65 remain open with green .NET checks and failed OS-image checks. PR66 remains open with green .NET checks. Issues67/68 remain open. These are observations at this review, not an instruction to assume the heads will remain fixed.

The earlier review ran 501 portable tests and found the session, trim, recovery, catalog, publication and display-name issues. Its recovery proposals passed 31 hermetic checks; the profile reference passed 19 checks. Those are prior review results, not new tests performed during this planning follow-up. No repository implementation was changed or merged here.

Existing QA: https://docs.google.com/document/d/1ja6mGRzpe4kA6tpbODp7_PBHMTRz9rhwrXO7leRdKU4/edit

Existing implementation guide and reference-code description: https://docs.google.com/document/d/1EIrWpzKZFT3-K1ghRMR13IivA5v8NxyrnW43AqBW9Ak/edit

Prior code/evidence archive: https://drive.google.com/file/d/1XbZOcDrrFRjx9HCuSkOfyshr1eg78Th_/view

This follow-up adds an operating method for Copilot, portable task cards, a release qualification checklist, and an explicit path through the accepted later coexistence, recovery and removal goals. It does not replace the QA findings or issue acceptance criteria.

## 3. Four different finish lines

### Engineering alpha

A specifically identified candidate can boot, log in, run ordinary applications, update and recover in the tested environment. It is useful for development and selected-machine evaluation. It may still lack the migration, live-media or installer journey. Do not label this milestone the accepted MVP.

### Accepted functional MVP

D-020 already defines an ambitious MVP: Windows assessment and a migration profile; live USB with a real Linux report; separate/empty-drive installation; first boot applying choices; everyday desktop and application alternatives; health-checked Stable/Testing updates; a gaming option with the supported graphics/peripheral paths; and home backup. Add demonstrated restore as the evidence that the backup promise works.

These capabilities are already in scope. They should not be presented as optional extras newly invented for a full release. The existing roadmap places M4 first, then Hardware Center, M1.5 and remaining follow-ups. Because first boot consumes a profile, its shared contract must be designed before those consumers are finalized. Record this dependency explicitly without activating every later milestone at once.

Accepted roadmap and later M5-M7 goals: https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/docs/ROADMAP.md

### Public stable release

The accepted journey works repeatedly on a declared support matrix. Users can obtain the tested candidate, identify it, upgrade it, understand limitations, recover, and report a useful problem. The project can maintain it through upstream changes. Public stable primarily adds qualification, delivery and ongoing maintenance to the feature-complete MVP.

Proposed first support boundary: x86-64, one maintained Fedora base, KDE/Wayland, explicitly qualified UEFI layouts, an AMD/Intel base and a maintained NVIDIA path, plus the accepted gaming choice. Do not multiply architectures, desktop environments and driver branches before the initial cohort is dependable. Packaging may produce closely related images; ordinary Office/Creative/Development choices should generally be curated application bundles rather than a separate OS image for every combination.

This is a proposed support policy. Define actual reference machines, device capabilities, encryption support and known limitations before publishing. An untested path remains unqualified even when underlying Linux might support it.

### Complete Windows migration lifecycle

The original ambition extends beyond the separate-drive MVP: M5 alongside-Windows installation, M6 boot and recovery, and M7 safe removal. Keep these as explicit delivery stages with fixture matrices, narrow operations and interruption/recovery tests. A stable separate-drive release can be useful while these stages are being built; it should not be described as completing the entire original vision.

Version numbers are a product choice. Recommended release promises are engineering alpha, complete MVP pilot, public stable for the declared scope, and a later release completing the supported coexistence lifecycle. Do not use a version label to conceal missing behavior.

## 4. How to run each Opus task

### Supply a compact implementation packet

Give it the full current issue text or equivalent authoritative assignment, the relevant canonical decisions, exact observed source/head, failing evidence, required code areas and a complete acceptance list. Include the user-visible outcome and required failure cases. Let the agent inspect and decide the local design.

Use the roadmap to explain why the task matters. Assign one bounded outcome to implement. A request to fix a session gate should not become a speculative PAM rewrite, a new desktop framework or unrelated package cleanup.

### Establish the available execution route once

The existing GitHub-connected chat can continue through repository edits and exact-head Actions evidence when its exposed tools permit those operations. If it has no shell, it must report local tests as not run and inspect the actual CI result. If image artifacts cannot be viewed, retain them and record the visual review still needed.

If the account actually exposes a local VS Code agent, use that for short edit/build/debug loops and real Windows UI checks. If a hosted coding agent is available, it can take a bounded issue and return a reviewable branch/PR. These are optional execution routes, not assumed Copilot Premium entitlements.

Do not turn an unavailable command tool or missing shell GitHub token into a reason to abandon useful authorized work. The repository already distinguishes sandbox credentials from the product's GitHub integration. An inaccessible authoritative task, missing prerequisite implementation or actual policy conflict is a different blocker.

### Keep policy and portable prompts simple

Keep AGENTS.md as the detailed repository policy. On supported GitHub Copilot surfaces, a short .github/copilot-instructions.md can direct the agent to that policy and the current task. GitHub documents different instruction support by surface; a Microsoft 365 connector chat should not be assumed to load these files automatically. Explicitly ask it to read them when needed.

Official instruction support: https://docs.github.com/en/copilot/reference/custom-instructions-support

Use the attached plain Markdown task cards by pasting or attaching them. Their portability avoids depending on a special prompt loader. The current VS Code documentation says its newer Copilot environment uses skills for reusable workflows and does not run legacy .prompt.md files; those belong to the deprecated Local environment. Do not install a prompt-file convention merely because an older example used it. This package is not an installed skill and does not change the user's agent configuration.

Official prompt-format guidance: https://code.visualstudio.com/docs/agent-customization/prompt-files

### Implement, verify, review and integrate

One task may require several files and tests. Finish the behavior completely. Use targeted checks during editing and the required integration checks on the candidate. Do not rerun large suites for unrelated prose changes, and do not reduce a required gate because it is expensive.

Have review examine the complete diff, original acceptance list and executed evidence. A separate review is especially useful for boot, installation, privacy and privileged operations. It should check what could invalidate the solution, not merely restate the implementation summary. Routine work does not need an elaborate committee.

Preserve the existing owner authorization and merge workflow. Routine code choices and canonical maintenance do not need repeated approval. The repository's boot-critical human review and real-user confirmation requirements still apply to the operations they cover.

Current agent policy: https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/AGENTS.md

### End with a resumable receipt

Require the task, base/final commit, changed files, observed behavior, executed commands or exact-head CI links, remaining criteria, physical/manual checks still needed, and the precise next action. A generic statement that tests passed is insufficient.

Google Drive remains canonical. If the executing Copilot can access it, it should read and maintain the records with readback. If it cannot, it should state the access limitation and return the exact status/decision/evidence update to the coordinator; it must not claim a live read or save. A supplied task packet is dated context, not a substitute claim of live canonical access.

The repository also records a prior GitHub write-channel defect that stripped web addresses and broke XAML namespace declarations (C-017). Preserve its current guidance for C# WPF views and verify sensitive written configuration/XAML lines after a write. This is a specific channel-fidelity check, not a reason to restrict otherwise valid implementation work.

## 5. The immediate coding queue

### I01 — prove a real desktop session

Start with PR65. Read the full original task, unresolved findings, visual-test helper, associated units and VM harness. The failure is established; its root cause is not. Collect bounded account/session/login-manager/user-service/compositor/SELinux evidence before choosing a fix. Make preparation fail if required operations fail. Avoid password hashes and unbounded private logs.

Completion: active graphical session, sustained desktop/compositor operation, normal app launch, an intentionally broken session rejected by the gate, and the original update/recovery checks on the same candidate. Capture screenshots as additional evidence, not the sole pass criterion.

Failure evidence: https://github.com/CKORTE-Debug/LinDoes/actions/runs/47302169240/job/144936153380

### I02 — repair trim composition and measure it

PR64's ordering defect is already established. Keep its package protections and removal set. Use the prior patch as a candidate, verify it against the current head, and ensure later scripts survive desktop.sh's temporary-directory cleanup. Keep prerequisite installation and removal in the same filesystem layer. Measure equivalent builds and distinguish package contents, distributed image size and installed footprint.

Completion: full image build, intended package diff, protected functionality, working session and recovery gates. A successful patch-apply check is not a completed image fix.

Failure evidence: https://github.com/CKORTE-Debug/LinDoes/actions/runs/47303881368/job/144941894454

### I03 — integrate durable recovery state

Use the reviewed template and failure cases. Confirm the exact bootc/greenboot versions and scheduling semantics. Require the prior deployment to match a recorded healthy identity, persist intent before acting, retain conservative attempt history and coordinate the updater with recovery.

Completion: mocked regressions plus VM failures at transition boundaries, no blind retry/toggle loop, predictable missing/corrupt/full-state behavior, and normal healthy upgrade/rollback behavior. Do not expand this task into arbitrary boot repair or installer disk operations.

### A01 and A02 — close application correctness and privacy defects

Use two reviewable application changes. Atomic Games publication assigns the whole report projection and lifecycle state before notifying observers. Shared safe display-name projection must cover UI, accessibility names, summaries and exports, preserving legitimate localized titles.

Completion: observers never see a mixed report; failed refresh preserves the intended previous report; synthetic path-like names cannot escape through normal public output; valid names and current compatibility semantics remain intact.

### I04 — finish useful everyday behavior

Make offline store setup retryable in the same session and idempotent. Preserve user opt-out. Test actual application launching and Japanese composition in Qt, GTK and Flatpak paths. Finish meaningful audio, printing, Bluetooth, power, keyboard, display and customization cases on the appropriate VM/hardware environments. Preserve the accepted default that Windows partitions appear read-only in the file manager, and verify it in both live and installed environments using disposable volumes.

Completion: a named candidate is useful for real evaluation, and each result identifies whether it is automated VM or physical/manual evidence. Package presence does not close functional criteria.

### I05 — bring traceable artifact delivery forward

Create a machine-readable candidate manifest tying source, builder/base identity, package versions, kernel/bootc/greenboot, image/artifact digest and test runs together. Preserve the exact tested artifact. Decide the trust chain early enough that installation and update design can consume it.

Completion: testers can obtain and identify the candidate, and the project knows exactly what was tested. This is a proposed early slice of M4.8, not a claim that all release engineering is complete.

## 6. From the foundation to the accepted MVP

### Make the migration advice useful

Populate the bundled catalogs for an explicit pilot cohort. Add Windows application discovery and curated alternatives with truthful partial/no-substitute states. Keep provenance and environment information, preserve conflicting evidence, and distinguish live detection from verified capability.

Carry all accepted MVP application routes forward: native alternatives, Proton for games, opt-in Bottles/Wine for specifically suitable applications, and Office on the web where it meets the workflow. Add per-app routing, explicit limitations and an opt-in setup path rather than promising universal Windows application support. The productivity Windows VM and work Cloud PC integrations remain post-MVP. Reverify current application compatibility before making a recommendation.

Cache a parsed/indexed catalog snapshot once per scan. Keep refresh and data-version behavior explicit. Compatibility content should be validated data; it must not become a remote command-execution channel.

Package the Windows assistant for a clean standard-user launch without an SDK or repository checkout. Complete the deferred Windows manual/accessibility checks. A missing owner test should remain visible even if all portable tests pass.

### Define and integrate the migration contract

Use a versioned portable contract for selected preferences, public identifiers, app choices and safe hardware hints. Keep it distinct from raw diagnostic inventories. Implement bounded parsing, supported-version checks and a pure preview plan before any executor consumes it.

The earlier reference code is a starting point. Its public record constructor is not a validation boundary, its environment allowlists are illustrative, and RequiresUserReview is not proof that a user approved execution. Production integration must map choices to trusted local capabilities and bind actions to the actual reviewed plan.

### Complete hardware and gaming foundations

Work through issues67/68, maintaining an optional NVIDIA path and explicit capability evidence. The device matrix's Works/Partially works/Doesn't work statuses require physical hardware evidence. Source/VM evidence remains separate.

Implement the first Hardware Center around a small useful flow: observe a device, show what is known, explain missing functionality, preview a supported enhancement, apply through a narrow backend, and show reversal/restart needs. Use existing image, extension and Flatpak mechanisms where suitable.

Deliver the accepted gaming choice on these foundations. Test representative installs, launches, saves, controller input and updates. Preserve game-specific and multiplayer restrictions rather than declaring all gaming solved by installing Steam.

Hardware tasks: https://github.com/CKORTE-Debug/LinDoes/issues/67 and https://github.com/CKORTE-Debug/LinDoes/issues/68

### Connect live testing, installation, first boot and backup

The live environment should show imported Windows/profile choices, current Linux observations and functional checks distinctly. Preserve multiplicity/subsystem context where necessary before making per-device claims. A bound driver alone cannot prove microphone input, rumble or suspend reliability.

Integrate a maintained installer for the supported separate/empty-drive layouts. Keep read-only planning separate from a small privileged executor. Revalidate the selected device immediately before writes and bind confirmation to that exact plan. Refuse ambiguity, and test interruption on disposable disks before physical qualification.

First boot should apply reviewed choices through resumable operations. Persist pending/completed/skipped/failed states without overwriting existing personal settings during later updates. Reconnecting after a failed app download should resume the relevant work rather than restart the entire setup.

Backup needs an understandable UI and a demonstrated restore into an empty test home. OS rollback, application changes, firmware and personal files have distinct recovery behavior; explain those distinctions in the user flow.

### Close the entire MVP journey

Run one continuous pilot from Windows assessment to live testing, installation, profile application, everyday/gaming use, signed update, forced failed update and personal-data restore. Then repeat the relevant qualification on the declared cohort. Component-level success is necessary but does not replace this combined journey.

## 7. Public stable release checklist

### Product and support promise

Publish the supported architecture, firmware/disk layouts, graphics paths, reference devices and capabilities. State minimum requirements based on measured usable behavior. Decide encryption and recovery-key support explicitly. Keep unsupported and untested states visible. The release checklist must include the deferred M1 manual checks.

### Build identity and provenance

Create an artifact manifest, package inventory/SBOM, checksums, source identity, dependency/base versions and linked test results. Rebuildability and bit-identical reproducibility are different claims; do not promise the latter without measuring it. Test and promote the same immutable candidate rather than rebuilding stable from moving repositories.

### Trust

Verify the container-image signer on the installed target; separately qualify firmware/boot-chain Secure Boot and out-of-tree module signing. Exercise unauthorized-image rejection. Keep production signing credentials out of PR contexts and disposable test artifacts. Define key rotation and compromise response.

Official bootc trust model: https://bootc.dev/bootc/bootc-security.7.html

### Updates and failures

Qualify actual registry delivery, channel changes, ordinary upgrades, failed updates, low space, interrupted operations and recovery to the intended good deployment. Prevent an updater from immediately reintroducing a rejected candidate. A local OCI-archive test remains valuable but does not establish the complete registry/trust path.

Official update and rollback behavior: https://bootc.dev/bootc/bootc-upgrades.7.html and https://bootc.dev/bootc/man/bootc-rollback.8.html

### Production image contents

Ensure CI-only accounts, autologin configuration and privileged test helpers are absent from distributable images. Verify a fresh install, updated install and formerly tested disk according to the declared distribution path. Confirm no default credentials, unfinished functional-looking controls or synthetic compatibility results are presented as production behavior.

### Usability and accessibility

Test keyboard-only use, screen-reader labels, focus, contrast, scaling and localized input. Make progress/error messages actionable and consistent. Keep ordinary KDE settings available and user choices durable. Verify the read-only Windows-volume default during ordinary browsing in both live and installed sessions; separate-drive installer safety alone does not establish it. Visual branding is complete when the important surfaces feel coherent and remain usable.

### Diagnostics and support

Provide About/build identity, concise update/health status, a user-reviewed redacted diagnostic export, installation/recovery instructions and a clear issue-report route. Diagnose with bounded allowlisted data. Do not silently upload inventory or unfiltered journals. Explain how to identify a bad candidate, pause promotion and help affected users recover.

### Maintenance and rights

Define who reviews upstream changes, how supported Fedora-base upgrades are tested, which previous releases can upgrade, how long recovery candidates are retained and how security reports are handled. Tie support promises to the actual upstream maintenance and team capacity; do not imply an independently maintained long-term support distribution.

Before public redistribution, review component licences/notices, source obligations, branding/assets and the rights for distributed third-party components. This is an explicit release-review task, not an assumption that a particular package or codec is legally cleared.

### Release decision

Use one release-candidate dossier linking the exact artifact to every required gate and its remaining limitations. A candidate can be ready for a defined supported scope while other hardware remains untested. Release because the evidence satisfies the promise, not because every open feature request has been implemented or because a fixed number of days has elapsed.

## 8. Deliver the original post-MVP lifecycle

### M5 — alongside-Windows installation

Begin with a read-only layout model and a fixture catalogue: ordinary UEFI/GPT, encrypted/locked Windows state, hibernation/Fast Startup state, multiple disks/EFI partitions, recovery partitions and ambiguous layouts. Define which cases are supported and which refuse action. Do not silently change Windows settings to make a fixture pass.

Next implement a reviewed coexistence plan, then a narrowly scoped maintained-backend operation against disposable fixtures. Add interruption/recovery behavior and verify Windows bootability and data preservation. Extend the support cohort only when each layout is qualified. Partition resizing and firmware changes remain subject to D-017 and the repository's Tier C policy.

### M6 — graphical boot and recovery

Start with local boot/health diagnosis, selectable known-good deployments and recovery-media creation. Follow with clearly described repair plans for supported failure modes. Keep diagnosis useful before introducing writes. Each privileged repair needs exact preconditions, before/after evidence, reversal or recovery design, and interruption testing.

### M7 — safe LinDoes removal

First show what would be removed, what would be preserved, and how the remaining system will boot. Back up relevant user data and recovery information. Implement only supported removal layouts. In disposable fixtures, prove Windows still boots and intended partitions/data remain. Interruption testing must leave a documented recoverable state.

This lifecycle is a substantial product differentiator. Give it several focused tasks rather than a single universal partition/boot utility. Publish support limitations as the capability expands.

## 9. Later improvements that strengthen LinDoes

### Retain more hardware features

Expand from basic function to battery, extra buttons, profiles, RGB, gyro, rumble, wheel force feedback and audio capabilities where useful evidence and maintained tooling exist. Present support per feature. Add optional vendor tooling when it solves an actual case; avoid filling the common base with every daemon.

### Offer optional Windows productivity routes

The accepted Windows Apps design already includes a post-MVP Windows VM add-on and work Cloud PC route. Begin with capability checks and honest recommendations, then integrate a maintained implementation. Keep it opt-in, outside the base, and scoped to supported productivity workflows. Reverify current third-party compatibility and licensing before publishing advice. Do not assume that an existing Windows installation, work entitlement or activation automatically transfers.

Accepted direction: https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/docs/design/windows-apps.md

### Improve curated workloads and customization

Make Office, Gaming, Creative and Development choices useful through maintained app manifests, setup previews and reversal. Preserve ordinary KDE customization and provide a well-tested reset-to-LinDoes-defaults action. Share the base and contracts; avoid a separate fork for each workload.

Accepted desktop direction: https://github.com/CKORTE-Debug/LinDoes/blob/401e24e12bfc13cd709c231b0e0d8f931d0f7213/docs/design/os-desktop-experience.md

### Grow evidence responsibly

Optional community compatibility reports are a parking-lot opportunity. Start with local export and explicit preview/consent. Separate submissions from reviewed catalog facts, retain environment/version scope and define moderation/provenance before automatically promoting claims. A website/API can reuse the shared data model later; it should not create a conflicting database.

### Measure performance as user experience

Maintain comparable measurements for boot-to-usable-desktop, settled memory, application launch, background CPU/wakeups, update traffic/free-space needs, suspend/resume and representative game frame times. Use the same machine/workload for comparisons. Investigate unnecessary services and repeated work before speculative kernel tuning or indiscriminate cache clearing. Do not promise Windows will always lose every benchmark.

### Keep exploratory features bounded

Emulator profiles, expanded console mode, advanced audio, RGB coordination, shared-library optimization and VR assistance are documented parking-lot opportunities. Select one when a real user case and maintainable implementation justify it. They are not requirements for the initial stable release. Building the base from source stays a last-resort response to an actual Fedora blocker.

## 10. Sustainable working rhythm

Use one primary integration outcome at a time. Independent application fixes, catalog research and fixture design can run in parallel on isolated branches. Do not have multiple agents concurrently rewriting the same Containerfile, recovery path or installer executor.

After each completed task, update the acceptance record and canonical handover. Carry unresolved findings forward. If an environment cannot run a required check, label that criterion unverified and hand off the exact command/artifact needed; never replace the missing result with a claim that the model is confident.

For review, use the existing QA as a map of concrete risks. Review the diff and actual test evidence, ask for a specific correction, then verify it. Re-audit the entire project only when architecture or scope changes justify it. This preserves allowance for implementation.

The next task card is I01, session repair. Once the resulting baseline passes, integrate I02 and I03 with their respective full gates. The four application cards can be selected independently under the current milestone/corrective-work policy. Future-stage cards and this roadmap are a backlog and design guide until their prerequisites and assignment are satisfied.

The practical goal is a complete journey that another person can use, maintain and recover. The architecture already supports that direction; disciplined integration and evidence are the remaining work.
