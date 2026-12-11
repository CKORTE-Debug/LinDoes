# I04 — Complete offline setup and everyday desktop evidence

## Outcome and contract

Let users reach a useful desktop offline, complete deferred setup after connecting, and verify essential daily capabilities. Apply [TASK-CONTRACT](../../TASK-CONTRACT.md). Read the complete assigned task, roadmap and accepted desktop experience; this card's proposed acceptance does not silently replace existing requirements.

## Reviewed baseline and prerequisites

Reviewed main: `401e24e12bfc13cd709c231b0e0d8f931d0f7213`. Begin from the current integrated candidate, preferably with I01's working session gate and I02's corrected package composition.

Inspect `image/desktop/usr/libexec/lindoes/enable-flathub`, `lindoes-flathub.service`, `image/build/everyday.sh`, codec/content checks, defaults and current manual checklist. Read `docs/design/os-desktop-experience.md` and the M4.3 roadmap requirements.

## Known facts and unknowns

The reviewed Flathub service is a first-boot oneshot. It writes its completion marker only after success, but has no same-session retry mechanism. Network-online ordering does not guarantee internet access. Exact failure behavior still needs controlled offline/reconnect execution.

Existing checks establish installed components and some configuration. They do not establish usable Japanese composition, successful printing, Bluetooth reconnection, or working media acceleration on physical hardware. Default Flatpak applications and several desktop flows remain planned. Preserve that distinction.

## Implementation sequence

1. Specify setup states: not started, waiting for network, working, completed and failed with a useful retry. Keep reaching the desktop independent of store availability.
2. Implement idempotent bounded retry or a suitable timer for incomplete setup. Prefer bundled remote metadata where applicable. Preserve deliberate user disablement; a setup retry must not undo an opt-out.
3. Use explicit application identifiers and existing trusted sources for accepted default bundles. Make interrupted downloads resumable and allow a clear deferred path. Avoid adding an unrelated first-boot framework.
4. Demonstrate the offline-to-online transition within one session, transient repository failure, repeated execution and marker inconsistencies.
5. Verify Japanese input in representative Qt, GTK and Flatpak applications, plus keyboard navigation, audio switching and ordinary file/application operations. Fix only failures within the assigned slice.
6. Run available VM checks and prepare a concise physical checklist for printing/scanning, Bluetooth reconnection, displays and suspend/resume. Record actual device/software versions and capability outcomes.
7. Implement and verify the accepted read-only Windows-volume file-manager default using disposable volumes in installed-session fixtures. Carry the equivalent regression into M4.6 live-image qualification; report it unverified until that environment exists. Ordinary browsing must not write these volumes.

## Proposed acceptance evidence

Offline boot reaches a usable desktop without a false catastrophic error. Reconnection completes deferred setup without requiring an unexplained reboot. Retries do not duplicate work or override explicit choices. A successful marker reflects successful work. Input and application evidence comes from actual interactions, not package presence alone.

Separate network-service failure from ordinary lack of connectivity; internet outages must not cause automatic rollback. Keep hardware-dependent results unverified until tested. Changes to recovery policy belong in I03, not incidental setup edits.

Installer execution, account provisioning on real machines and Windows disk changes remain outside scope.

## Final receipt

Return exact candidate, state-transition behavior, affected paths, offline/reconnect evidence, daily-use matrix, physical checks outstanding and the next smallest unresolved slice.
