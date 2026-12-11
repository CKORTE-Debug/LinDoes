# Proposed LinDoes rollback templates

Status: **proposed, hermetically tested, not installed, not VM verified**.
Baseline reviewed: LinDoes main `401e24e12bfc13cd709c231b0e0d8f931d0f7213` on 2026-12-09.

Files:

- `auto-rollback`: candidate replacement for `image/base/usr/libexec/lindoes/auto-rollback`.
- `mark-healthy`: candidate replacement for `image/base/usr/libexec/lindoes/mark-healthy`.
- `test_rollback_templates.py`: behavior tests with inert bootc/systemctl/sync and temporary state. Only this harness rewrites production state/log paths; the templates retain production paths.

## Policy and reason

A rollback command changes deployment ordering. Repeating it blindly after a timeout, crash or ambiguous error can undo the intended recovery. The proposed policy therefore permits **one automatic rollback transaction per bad deployment**, not an unlimited or time-based retry loop.

Any present legacy marker must be a readable regular file, not a symlink, contain one nonempty identifier of at most 200 bytes using the same allowed identifier characters, and have at most one terminal newline. Invalid or ambiguous legacy state prevents automatic action.

The script reads one bootc status snapshot, requires that the previous deployment exactly matches a nonempty recorded healthy identity, refuses an unrelated staged change or already queued rollback, and durably records intent before invoking bootc. It reads back bootc status after success and verifies the target identity and queued rollback before requesting reboot.

Each bad deployment has an independent record under `/var/lib/lindoes/rollback-attempts/`, keyed by a SHA-256 hash of its identity. The record contains the actual from/to identities, attempt=1, phase, and failed step. The phases are:

| Phase | Meaning | Automatic next invocation |
|---|---|---|
| `planned` | Intent persisted; bootc may not have run or may have been interrupted | Do not call rollback or reboot again; inspect actual deployment state |
| `scheduled` | bootc returned success; intended target/order were read back; state persisted | Do not toggle again; inspect if the machine is still on the bad image |
| `failure` | A command or state readback failed/was ambiguous | Keep the failure visible; no blind automatic retry |

A failed transaction is not treated as successful recovery. Conservative refusal returns nonzero. A missing previous deployment or an already historically healthy current deployment causes no boot change. A completed healthy boot atomically records its identity but **preserves recovery history**, including the legacy marker; this prevents returning to the same failing digest from resetting the loop guard.

This is a proposal for a small safety policy, not a universal recovery engine. A future graphical recovery flow may authorize a retry only after inspecting actual bootc state and deliberately reconciling the recorded attempt. Do not simply delete failure files from an automatic update loop.

## Durability and coordination

Both templates use a common flock, same-directory temporary files, file synchronization, atomic rename, and filesystem synchronization. If intent cannot be persisted, no boot-critical action occurs. If persistence after bootc changes fails, the script does not automatically reboot; the prior conservative record remains.

Dependencies already included by current base package selection: Bash, coreutils (`sync`, `sha256sum`, `mktemp`, `mv`), util-linux (`flock`), jq and bootc. No Python is added to the OS; Python is only the test runner.

The field names and enum values in this proposal were checked against upstream bootc `crates/lib/src/spec.rs` on 2026-12-09 (observed blob SHA `ad991314c0919eaaf711eb6cc0702f85da01fb9f`). `BootOrder`, `HostSpec` and `HostStatus` use serde camelCase; enum variants `Default`/`Rollback` therefore serialize as `default`/`rollback`, `boot_order` as `bootOrder`, and boolean `rollback_queued` as `rollbackQueued`. `HostStatus` also defines the optional staged/booted/rollback entries. This is source/schema evidence, not execution of the exact LinDoes image. Source: https://github.com/bootc-dev/bootc/blob/main/crates/lib/src/spec.rs. Relevant fields: `.spec.bootOrder`, `.status.rollbackQueued`, `.status.staged`, and each slot's image digest/OSTree checksum. They must be checked against the **exact bootc version in the built image**. The script refuses unknown scheduling state. It has not been tested against other backends or future schema changes.

The health-state flock coordinates these two helpers. It does not magically coordinate an independent update daemon or an administrator invoking bootc directly. Before integration, configure one update/recovery authority: updates must not stage while initial health is unresolved or while recovery is active. Verify the interaction with greenboot's own rollback mechanism and its version, so two actors cannot race. No service masking or new runtime daemon is included in this template.

## Tests performed

On 2026-12-09, all **31** hermetic tests passed. They cover known/missing/empty/different healthy baselines; no previous deployment; malformed/unavailable status; preserved legacy attempts; empty, malformed, oversized, dangling, nonregular and unreadable legacy guards; a valid other-deployment guard; corrupted/planned journals; intent write/rename/sync failure; failed/ambiguous bootc operation; failed post-action persistence; failed reboot; previously queued rollback; unrelated staged image; wrong target readback; and atomic mark-healthy behavior retaining recovery history.

Run safely with:

```bash
python test_rollback_templates.py
bash -n auto-rollback
bash -n mark-healthy
```

The harness never invokes real bootc, systemctl or sync. It substitutes those command names on PATH and confines filesystem writes to temporary directories. `jq`, `flock` and ordinary temporary-file operations are real. Tests are behavioral checks, not evidence of successful firmware or systemd recovery. The sync tests inject return failures; they do not simulate real power loss or storage hardware semantics.

## Step-by-step integration work, not performed by this review

1. Open a small recovery-hardening development change based on the current integrated image branch. Carry the original IMG-01/02/03 reproductions as regression evidence and map the task's acceptance criteria.
2. Copy these candidates to their production paths, preserving executable permissions applied by finalize-base.sh. Include the hermetic tests in image CI and retain original VM checks.
3. Confirm the exact installed greenboot package, target/unit semantics, bootc status schema and default update timer behavior. The current upstream greenboot healthcheck is oneshot with RemainAfterExit=yes and a greenboot-success.target; future versions must be rechecked.
4. Make the VM update driver wait for `lindoes-mark-healthy.service` to succeed and assert `known-good` matches the running digest before each test update. In the existing driver, ordering after greenboot alone does not explicitly wait for this marker service.
5. In disposable VMs, validate first healthy boot, ordinary healthy update, manual rollback, deliberately bad update and exactly one automatic return to the recorded good digest. Capture the state JSON and bootc before/after status.
6. Inject interruption at each boundary: before intent, after planned persistence, after bootc returns, after target readback, after scheduled persistence and before reboot. Also test no previous deployment, missing/corrupted state, full state filesystem, read-only state, failed rollback command, failed reboot request and later healthy boot. Assert no indefinite reboot/toggle loop.
7. Test ordinary offline boot and a historically healthy deployment with a new hardware fault; neither should automatically jump to an arbitrary older image. Test per-deployment guard persistence across OS updates and successful boots.
8. Add signed-registry update/channel integration separately; ensure a rejected bad digest cannot be automatically reintroduced by the update timer. Keep true user data and `/var` persistence distinct from OS deployment rollback.
9. Human review and VM evidence are required before this boot-critical change is considered complete. Nothing in this package proves owner-device behavior, Secure Boot, NVIDIA modules or production recovery readiness.

Primary reference for the non-idempotent rollback and competing updater concern: https://bootc.dev/bootc/man/bootc-rollback.8.html. Primary trust-boundary reference: https://bootc.dev/bootc/bootc-security.7.html.
