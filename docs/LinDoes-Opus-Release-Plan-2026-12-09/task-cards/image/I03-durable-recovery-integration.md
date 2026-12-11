# I03 — Integrate durable, bounded image recovery

## Outcome and contract

Make automatic recovery act only on a verified healthy target, preserve durable attempt history and avoid repeated rollback/reboot loops. Apply [TASK-CONTRACT](../../TASK-CONTRACT.md), the full assigned task and `docs/SECURITY_AND_SAFETY.md`. This is boot-critical work: disposable-VM evidence and human review remain required before merge.

## Reviewed baseline and prerequisites

Baseline: main `401e24e12bfc13cd709c231b0e0d8f931d0f7213`. Inspect current `image/base/usr/libexec/lindoes/{auto-rollback,mark-healthy,bootc-id}`, their units, greenboot integration and the VM update driver.

The accompanying QA package supplies proposed replacement templates, original-defect reproductions and **31 passing hermetic tests**. These templates were neither installed nor VM verified. Refresh the implementation before adapting them; do not copy them blindly over newer fixes.

## Known facts and policy proposals

The reviewed original permits rollback with missing known-good state and proceeds after attempted-marker persistence fails. It also conflates failed and scheduled attempts. Hermetic reproductions establish those control-flow defects, not an incident on the owner's machine.

The proposed replacement allows one automatic transaction per bad deployment, with planned/scheduled/failure records retained across healthy boots. This is a proposed conservative retry policy, not an already accepted release decision. Explicitly record the selected policy and its consequences. Bootc rollback changes deployment ordering; blind repetition can undo recovery.

## Implementation sequence

1. Map every recovery acceptance criterion to behavior and evidence. Check the installed bootc/greenboot versions and actual status JSON against upstream contracts.
2. Require an exact nonempty known-healthy target. Refuse ambiguous staged operations and corrupt, empty, oversized, dangling or unreadable legacy recovery state.
3. Persist intent atomically before boot-critical action. Distinguish scheduled recovery from failure; verify target identity and queued order before requesting reboot. Preserve evidence after success and failure.
4. Make healthy-state publication durable before announcing success. Coordinate all update/recovery actors; a helper-only flock does not control independent update daemons or greenboot's own behavior.
5. Make the VM update driver wait for successful durable healthy-state recording before staging test updates.
6. Run supplied regression tests, then VM tests with interruption at each transition boundary, unavailable/full/read-only state storage, absent previous deployment, command failures and repeated boots. Never use real owner disks for these tests.

## Proposed acceptance evidence

Capture exact from/to digests, bootc state, recovery records and observed reboot sequence. Healthy update, manual rollback and deliberate failed-update recovery pass. Failure injection cannot authorize an arbitrary target or indefinite loop. Unknown scheduling/schema state fails safely. Owner data persistence is verified separately from OS deployment recovery.

Do not claim mocks prove power-loss durability or systemd ordering. Installer execution, Windows disk changes and remote release promotion remain outside scope.

## Final receipt

Return chosen policy with status, exact head/version evidence, implementation diff, regression and VM matrix, interruption artifacts, unresolved risks and explicit human-review readiness.
