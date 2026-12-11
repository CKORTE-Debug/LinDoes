# LinDoes OS image QA and completion plan

Review date: 2026-12-09 (Asia/Tokyo). Source baseline: `CKORTE-Debug/LinDoes` main `401e24e12bfc13cd709c231b0e0d8f931d0f7213`. Reviewed all files under `image/`, all image workflow logic, accepted OS/product design, roadmap, ADR 0006, required repository/canonical instructions, and the current trim/visual branches without switching or editing the shared checkout.

## Assessment

The image is a credible engineering prototype: it is built from explicit Fedora packages, contains a KDE desktop and everyday services, has content assertions, and has actual VM boot/update/manual rollback/failed-update automatic rollback machinery. This is substantially more than a collection of design documents. It is not yet an end-to-end migration distribution, a validated everyday desktop, or a signed maintained release.

The main run cited by the delivery review (`https://github.com/CKORTE-Debug/LinDoes/actions/runs/48219589906`) is reported by that reviewer as passing on 2026-12-09, including update and rollback checks. This image-specific review independently read what those checks prove; it did not build an image or boot a VM. The greeter tests are narrower than a working desktop session. Open PR #65 correctly starts testing that next boundary but currently fails. Do not weaken that test or report it as fixed without tracing the session failure.

### What is good and should remain

- Keep Fedora bootc plus KDE rather than replacing the OS base to escape small integration issues. The source-to-image layering, existing upstream package ecosystem, transactional update mechanism and explicit test VM are useful foundations.
- Preserve the current distinction between base, desktop and future hardware/gaming variants. Keep LinDoes value in migration intelligence, truthful capability reporting and approachable lifecycle controls.
- Preserve `bootc container lint`, content assertions, VM boot, update, manual rollback and deliberate failed-update tests. They catch different classes of failures.
- Preserve the trim safety approach in current PR #64: named removal groups, `rpm -e --test`, checking the actual before/after package set, and a protected-capability list. Its present failure is a stage-order problem, not a reason to remove its guard.
- Keep Japanese input, accessibility, printing, Bluetooth and firmware support as product capabilities when optimizing size. A smaller unusable desktop misses the product goal.
- Keep hardware capability claims separate from a loaded driver. This also applies to GPU video acceleration, controllers, headphones and vendor-specific functions.
- Keep test helpers conditional and improve isolation before publishing. Neither the current test disk nor local OCI update archive is an end-user distribution mechanism.

## Verification performed in this review

1. `bash -n` passed for all 20 main image shell files/executable shell helpers. Full output: `image-shell-syntax.json`. This proves shell parsing, not package installation or runtime behavior.
2. Six hermetic cases executed the original `auto-rollback` control flow with only its filesystem paths relocated and bootc/systemctl/sync replaced by inert commands. Full output: `auto-rollback-reproduction.json`; reproducible harness: `reproduce-auto-rollback.py`. No disk, bootloader, service or real rollback was touched.
3. Read current PR #64 source through its remote ref. The trim runs after desktop.sh and before everyday.sh; the protected list already requires packages introduced by everyday.sh. This independently corroborates the delivery review's failing CI diagnosis.
4. Read current PR #65 source. It creates an ephemeral autologin user, waits for that user's `plasmashell`, and captures VM screenshots. It is broader than main's display-manager test, but does not yet test actual app interaction or accessibility. The reported failure does not establish whether the problem is the product session or the test account/login configuration.

## Findings

### IMG-01 — P1 before release: a missing healthy baseline still permits automatic rollback

**Verified source and hermetic reproduction.** `image/base/usr/libexec/lindoes/auto-rollback`, lines 22–25, refuses a mismatched nonempty known-good value. It does not refuse an empty/missing known-good file. With booted=`bad`, rollback=`good`, and no known-good file, the original script calls both `bootc rollback` and `systemctl reboot`. The script's own contract (lines 2–4) promises a previous version known to be healthy.

Impact: missing state, first recovery, or a failed health-state write can cause a reboot into a deployment whose health has not been established. This is an actual control-flow defect, not evidence that the owner's computer has suffered it.

Fix: require nonempty valid identities and exact rollback==known-good before any boot-critical action. No trustworthy baseline means log a clear recovery state and stop automatic action. Test missing, empty, corrupt, different and matching values.

### IMG-02 — P1 before release: rollback guard persistence can fail while reboot still proceeds

**Verified source and hermetic reproduction.** `auto-rollback` line 5 uses `set -uo pipefail`; lines 32–38 do not check whether writing the attempted marker succeeds. A deterministic redirection failure still proceeds to `bootc rollback` and `systemctl reboot` and exits zero in the harness. `mark-healthy` lines 6–9 likewise do not require the known-good write to succeed before removing the old attempted guard and announcing health.

Impact: the intended loop guard cannot be relied on after a write failure or interruption. A failed write is particularly relevant during storage exhaustion or filesystem trouble, the circumstances in which recovery needs to be conservative.

Fix: atomically write to a same-directory temporary file, synchronize the file, rename, synchronize the containing filesystem, and require each operation to succeed. Never announce healthy or remove recovery history before this durable write succeeds. Add failure injection for file write, synchronization and rename; test that no boot-critical command follows failure.

### IMG-03 — P1 before release: attempted, scheduled and failed rollback are conflated

**Verified source and hermetic reproduction.** Original `auto-rollback` writes rollback-attempted before invoking bootc. If bootc exits nonzero, it leaves the marker. The second invocation exits as already attempted even if the command would now succeed. Conversely, blindly deleting the marker and retrying would be dangerous because rollback changes deployment ordering and an ambiguous failure may have already made a change.

Fix: a small durable state record with phases planned/scheduled/failure and explicit from/to identities. Proposed conservative policy: one automatic rollback transaction per bad deployment, retained across boots. Any previous planned/scheduled/failure record blocks another automatic bootc rollback; an operator or later guided recovery flow investigates actual state before retrying. This is intentionally fail-safe; it does not pretend failed rollback is completed recovery. Do not build a generic update orchestration framework to fix these few scripts.

The review includes proposed replacement templates in image-templates/auto-rollback and image-templates/mark-healthy with 31 passing hermetic behavior tests. They add explicit planned/scheduled/failure records, one automatic attempt per bad deployment, target/order readback before reboot, atomic healthy-state writes and preserved attempt history. They need VM and greenboot lifecycle validation before release; the helper lock does not coordinate independent bootc update daemons automatically.

### IMG-04 — P1 acceptance gap: the current boot gate proves an active greeter, not a usable desktop

**Verified source.** `image/desktop/usr/libexec/lindoes/boot-report`, lines 7–13, succeeds after display-manager.service is active twice, twenty seconds apart. It enumerates failed units but does not fail on them. The required desktop health check is similarly only service activity. A compositor, user session, portal, audio service, input engine or app can fail while this check passes.

Do not claim every failed unit should unconditionally fail a desktop: some are optional. Define required services and user-session capabilities, then make those explicit. Keep greeter checks as a fast early check and add a separate session gate.

Next coding work on PR #65: collect the greeter's journal, effective autologin config, session desktop entry/Exec, PAM account result, `loginctl` session state, per-user systemd failures, compositor logs and SELinux denials. Determine whether the test harness fails to log in or the actual desktop fails. Then require a settled Plasma Wayland session, stable `plasmashell`, responsive user D-Bus, screenshot artifact, and a basic app opening. Preserve the failed screenshots and logs. A process existing is still not the entire desktop UX test.

### IMG-05 — P2 acceptance gap: network daemon failure is treated like an offline PC

**Verified source.** `image/desktop/etc/greenboot/check/wanted.d/50-lindoes-network.sh` checks only whether NetworkManager.service is active and is deliberately a nonfatal wanted check. Its rationale is that a PC may legitimately be offline. Those are different states: an active service with no network connection is normal offline operation; a crashed network manager after an image update is a potential OS regression.

Fix: keep absence of link, internet and DNS from forcing rollback. Classify local required network-service failure separately. Test active+offline, active+online, intentional disablement policy, daemon failure after update and recovery. Decide the enabled-service policy explicitly before promoting this check to required; do not make a captive portal or disconnected cable trigger reboot loops.

### IMG-06 — P2: first-boot Flathub setup has no same-boot retry after transient failure

**Verified source; actual offline behavior untested here.** `lindoes-flathub.service` is a single oneshot wanted by multi-user.target. Its script only creates the completion marker after success, which is good. It has no timer or restart path when first boot has no connection or Flathub is temporarily unavailable. `network-online.target` is ordering, not an ongoing internet monitor. Without a later explicit service start, the automatic retry is the next boot.

Fix: bounded asynchronous retry or an idempotent timer until setup succeeds, with a visible state in first boot/Discover. Prefer using the bundled remote definition when available so adding the remote itself can be performed offline. Do not block reaching the desktop on store availability. Test offline first boot -> connect during the same session -> remote enabled; transient errors; already enabled; disabled by explicit owner choice; corrupt setup marker; preserve opt-out choices.

### IMG-07 — P2 evidence gap: hardware acceleration can be absent without failing the claimed feature

**Verified source.** `image/build/codecs.sh` lines 35 and 37 make missing AMD/Intel acceleration packages nonfatal. `check-desktop.sh` checks software H.264/HEVC and merely prints a note if mesa-va-drivers-freeworld is absent. Its test does not exercise VA-API decode/encode on an actual GPU.

Fix: separate required software codecs from hardware-dependent acceleration. For the standard AMD/Intel image, make the intended userspace components deterministic and documented; fail or explicitly record unsupported/missing packages. Validate real acceleration on relevant hardware with versioned evidence. Do not make virtio software-rendered CI falsely claim acceleration. Document supported GPU generations for each provider and maintain software fallback behavior.

### IMG-08 — P1 release gate, planned work: no verified publication/update trust chain exists yet

**Verified repository absence in image/workflow tree; roadmap already schedules this.** The workflow builds local images and archives logs. There is no image push, channel promotion, signing/verification policy, SBOM, provenance artifact or public release in the reviewed pipeline. This is unfinished M4.8 work, not a failure of a completed shipping release.

Use three separate trust checks: OCI image pull/signature policy; firmware/bootloader/kernel Secure Boot; out-of-tree NVIDIA module signature and enrollment. Signing an image does not prove the other two. Upstream bootc explicitly honors `/etc/containers/policy.json` and does not require signatures for arbitrary images by default. A release gate must reject an image with a missing/wrong signature on the target system, not merely show that CI created a signature.

Coding order: identify registry and signing identity; produce a candidate once with source SHA and package manifest; generate SBOM; sign immutable digest; verify expected signer/repository/workflow identity; run VM against that exact digest; publish testing; promote the exact tested digest to stable without rebuilding. Record rollback digest and avoid automatically reapplying quarantined bad digests. Keyless CI signing may avoid storing a registry image-signing private key, but still requires a target trust policy. NVIDIA/Secure Boot keys are a separate decision.

### IMG-09 — P1 release gate, planned work: update CI does not exercise the delivery path users will use

**Verified source.** `update-test` lines 22 and 37 call `bootc switch --transport oci-archive` against an attached read-only test disk. This proves local transactional switching and rollback. It does not prove `bootc upgrade` from a registry, signature rejection, update channels, background downloads, network interruption, or cross-Fedora-release servicing.

Retain this fast deterministic offline test. Add registry-backed tests when M4.8 exists. Cover bad signature, interrupted pull/staging/finalization, insufficient disk space, repeated boot failure, corrupted state, no previous deployment, failed rollback command and settings/home persistence. Verify which layer's rollback mechanism fired so the expected marker is not mistaken for proof of every custom guard.

### IMG-10 — P2: firmware mode silently falls back; Secure Boot is unverified

**Verified source.** `vm-boot-test.sh` lines 8–18 and vm-update-test.sh discover whichever OVMF file is present, otherwise boot BIOS, and use `-bios`. There is no explicit Secure Boot enablement, persistent firmware VARS setup or assertion of the actual guest firmware/Secure Boot state.

Fix: choose the release support matrix explicitly (UEFI first is a reasonable MVP proposal). Fail the UEFI job if required firmware is unavailable; use distinct VM jobs for supported firmware modes. Preserve per-VM writable VARS and assert state inside the guest. A successful generic VM boot is not a Secure Boot validation. For NVIDIA add negative/positive key-enrollment and matching-kernel-module checks.

### IMG-11 — P2 maintainability: the actual base composition contradicts its accepted ADR description

**Verified source.** ADR 0006, image README and Containerfile comments describe `bootc-base-imagectl build-rootfs --manifest=minimal`; actual build-base.sh lines 40–45 uses `dnf --installroot` and LinDoes' package list. This can be a valid implementation choice, but the maintenance contract should match reality and its accepted rationale should be recorded. PR #66's reconciliation work is relevant; retain historical decision context and update the current description rather than silently rewriting old decisions.

### IMG-12 — P2 build provenance: Fedora major is pinned, individual build inputs are moving

**Verified source.** build-base.sh selects `fedora:45` by tag and resolves packages from current repositories. Desktop uses `@kde-desktop` with default dependency behavior, while later scripts install packages outside packages/*.txt despite image README's rule. This explains why an apparently stable source commit can produce a different dependency graph over time. Nightly rebuilds are useful for security, but currently no machine-readable RPM NEVRA manifest or input metadata is retained.

Fix: record builder digest, base image digest, exact RPM NEVRAs/repos, package reasons, OS/kernel/greenboot/bootc versions, source SHA, compressed registry size, unpacked image size and build time. Begin with auditability and promotion of one tested artifact; do not promise bit-for-bit reproducibility from a moving package repository. Make all package policy changes traceable; select explicitly or freeze reviewed group membership if group drift becomes an actual problem. Separate build-only artwork tools from runtime packages only after checking their remaining dependencies.

### IMG-13 — P2 release hardening: RPM Fusion bootstrap currently skips package signature verification

**Verified source.** codecs.sh lines 12–14 uses `dnf install --nogpgcheck` for release RPMs that introduce repository metadata and signing keys. Later package verification does not independently authenticate that initial trust root. HTTPS supplies transport authentication but not a separately pinned release-signing identity.

Before distributing builds, document and validate the bootstrap key/fingerprint or pinned verified release package source. Add negative verification tests. This is a build supply-chain issue, not a claim that the current packages are compromised or that RPM Fusion itself is unsafe. Any licensing/redistribution review should be scoped to what LinDoes actually distributes.

### IMG-14 — P2 release hygiene: test helpers are present in the production desktop layer

**Verified source.** Containerfile copies all desktop/ content; desktop.sh enables boot-report/update-test systemd services. Kernel command-line conditions keep them inactive ordinarily, and update-test also requires an attached labelled disk. That is meaningful protection. Nevertheless the same image contains a root helper capable of staging test archive images; PR #65 adds autologin/test-account behavior as well.

Before release, produce a test-only derived layer for helper services/users and assert they are absent from the published runtime image, or justify and audit a narrower retained diagnostic path. This is packaging hygiene and attack-surface reduction, not proof of an exploitable remote flaw. Ensure tests still exercise the same runtime packages and exact source image digest.

### IMG-15 — P2 release/UX gap: default app bundles and some promised defaults are design only

The accepted desktop design lists default Flatpak applications, a first-boot wizard, Windows partitions shown read-only, reversible reset of defaults and a graphical OS update experience. Source presently adds a catalog and several defaults but does not implement all those flows. Do not equate installing Discover with completing first boot, default app delivery or OS update UI. Put these into their own acceptance checklist with offline/resume/uninstall behavior.

Windows read-only mounting requires an explicit tested policy: no automount writes to Windows data and no instructions to turn off Windows security features as a shortcut. The installer remains separate/empty-drive only for this MVP; same-disk resizing and repair stay behind the recorded safety gate.

## Recommended implementation sequence

1. Reconcile current status/ADRs and exact PR bases. Keep one active primary milestone M4. No merge or remote write was performed during this QA.
2. Repair #64's layer-stage ordering while retaining same-layer removal, protected packages, accessibility/Japanese input and measured size reporting. Inspect package diffs and pass all original image and recovery gates.
3. Diagnose and repair #65; obtain a working user desktop and screenshots. Add a small login-and-application smoke test to main. A greeter-only pass must never complete M4.3's everyday checklist.
4. Harden health-state persistence and rollback decision/state tests (IMG-01–03). Test the actual systemd/greenboot lifecycle and first-ever deployment in VMs. Order CI update operations after the healthy baseline is durably recorded; update-test currently orders after greenboot but not explicitly after lindoes-mark-healthy.
5. Close basic everyday desktop cases: first boot offline and reconnect, fonts and real Japanese composition in Qt/GTK/Flatpak apps, printing, Bluetooth reconnect, audio endpoints, suspend/resume, displays/scaling, keyboard/accessibility and default applications. Record machine-specific results.
6. Implement signed NVIDIA variant and peripheral matrix without putting every vendor daemon in the universal base. Verify feature-level evidence on the owner's RTX 5070 and available peripherals; a VM cannot certify those hardware paths.
7. Add a gaming variant with Steam/Proton and chosen tools. Verify a few representative games and controller flows and label anti-cheat restrictions honestly. General desktop remains first-class.
8. Build live media and carry existing read-only probe into a GUI report. Preserve Windows inventory vs Linux observations vs support evidence as distinct fields.
9. Add separate/empty-drive installer, restartable first-boot wizard and migration-profile apply; test only disposable disks/VMs until strong recovery evidence exists. Treat profile input as data, never shell commands or arbitrary package names. Backup needs restore tests, not just a successful copy button.
10. Establish signed registry delivery and channels early enough to test updater behavior before calling the MVP complete. Maintain exact-digest promotion, previous-version retention, failed-digest quarantine, release notes and support lifecycle. Do not postpone the signing design until after publishing a supposedly stable image.
11. M3 Hardware Center and M1.5 migration profile follow agreed roadmap coordination; scope a first cohort and feature table before widening claims. Later same-disk dual boot/recovery/removal remain separately gated.

## Proposed measurable release gates

- Image: complete package manifest and SBOM; protected capability checks; measured compressed transfer/unpacked sizes; no unexpected package regressions; required lint passes.
- Desktop: user logs in and opens an app; healthy user D-Bus, compositor and core desktop services; usable keyboard/focus; Japanese input; one supported display/scaling baseline. Screenshots recorded.
- Recovery: new healthy image, manual rollback, deliberately broken update, first-install failure, missing/corrupt state, persistence failures and interrupted transition cases. Exact source/target digest recorded. No boot loop.
- Offline: installation/first boot permit an offline path; reconnect enables store/update services without requiring a mysterious reboot; no internet connectivity rule forces automatic rollback.
- Update trust: target rejects unsigned/wrong-signer image; stable/testing promotion uses the tested digest; interruption does not silently destroy the working deployment; settings and home survive supported transitions.
- Hardware: VM results are labelled VM; NVIDIA/Secure Boot/GPU acceleration/peripheral/suspend cases use physical evidence and versioned hardware identity.
- Product: walk one complete user journey Windows assessment -> profile -> live validation -> separate/empty-drive install -> first boot -> app use -> update -> rollback -> home restore. Until that journey passes, call the image a development build, not the complete LinDoes MVP.

## Primary upstream references checked

- bootc security and signature boundary: https://bootc.dev/bootc/bootc-security.7.html (web reference `turn108226650view1`). Explicit default signature policy and pull/on-disk distinction.
- bootc upgrade/rollback semantics: https://bootc.dev/bootc/upgrades.html (web reference `turn984271600search4`); cli reference https://bootc.dev/bootc/man/bootc.8.html (`turn984271600search11`).
- Current greenboot-rs usage and required/wanted checks: https://github.com/fedora-iot/greenboot-rs/blob/main/README.md (`turn633358499search1`).
- Current greenboot-rs systemd success wiring read via GitHub connector: https://github.com/fedora-iot/greenboot-rs/blob/main/usr/lib/systemd/system/greenboot-healthcheck.service and https://github.com/fedora-iot/greenboot-rs/blob/main/usr/lib/systemd/system/greenboot-success.target. These confirm success.target exists; this review does NOT flag it as an invalid LinDoes target.
- KDE Plasma Login Manager config: https://github.com/KDE/plasma-login-manager/blob/master/src/common/mainconfig.kcfg (`turn633358499search3`) and MainConfigLoader.cpp read through connector. These establish the current upstream config concept, not the exact Fedora package's runtime behavior; PR #65 still needs its actual guest diagnostics.

No claim here certifies hardware, Secure Boot, actual offline setup or interactive accessibility. Root owns Drive updates and user-facing report integration.

## Proposed-template verification addendum

Both proposed scripts pass bash -n; all 31 tests in image-templates/test_rollback_templates.py passed. The integration policy and limits are in image-templates/README.md. No image was built and no VM or host boot state was changed. Upstream rollback command semantics and updater race warning were additionally checked at https://bootc.dev/bootc/man/bootc-rollback.8.html (web reference turn629438835search0).

Focused review correction: legacy attempted-state parsing now rejects empty, malformed, oversized, dangling, nonregular or unreadable files before any boot-critical command. Seven additional behavior tests cover those cases and a valid other-deployment control. Upstream bootc serialization of bootOrder/default/rollback, rollbackQueued and deployment slots was directly checked in crates/lib/src/spec.rs (blob ad991314c0919eaaf711eb6cc0702f85da01fb9f); the exact built-image schema remains a required integration check.
