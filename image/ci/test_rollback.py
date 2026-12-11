#!/usr/bin/env python3
"""Hermetic behavior tests for auto-rollback and mark-healthy (I03 / QA-02).

Never calls real bootc/systemctl/sync. Only this harness relocates state and /dev/kmsg into a
fresh temporary directory; the scripts keep their production paths. jq/flock/mv are real except
for injected failures. This does not validate Linux boot, systemd ordering, power-loss
durability or bootc itself; those are covered by the VM update test.
Source: docs/LinDoes-QA-2026-12-09/code/rollback/test_rollback_templates.py (2026-12-09 review).
"""
from pathlib import Path
import hashlib
import json
import os
import shutil
import subprocess
import tempfile
import unittest

HERE = Path(__file__).resolve().parent.parent / 'base' / 'usr' / 'libexec' / 'lindoes'
BAD = 'sha256:' + 'b' * 64
GOOD = 'sha256:' + 'a' * 64
OTHER = 'sha256:' + 'c' * 64

class Sandbox:
    def __init__(self):
        self.temp = tempfile.TemporaryDirectory(prefix='lindoes-rollback-')
        self.root = Path(self.temp.name)
        self.state = self.root / 'state'
        self.state.mkdir()
        self.bin = self.root / 'bin'
        self.bin.mkdir()
        self.events = self.root / 'events'
        self.events.touch()
        self.status = self.root / 'status.json'
        self.status.write_text(json.dumps({'spec': {'bootOrder': 'default'}, 'status': {
            'rollbackQueued': False, 'staged': None,
            'booted': {'image': {'imageDigest': BAD}},
            'rollback': {'image': {'imageDigest': GOOD}},
        }}))
        self.known = self.state / 'known-good'
        self.known.write_text(GOOD + '\n')
        self.record = self.state / 'rollback-attempts' / (hashlib.sha256(BAD.encode()).hexdigest() + '.json')
        self.env = {
            'PATH': str(self.bin) + ':' + os.environ.get('PATH', '/usr/bin:/bin'),
            'LANG': 'C',
            'QA_EVENTS': str(self.events),
            'QA_STATUS': str(self.status),
            'QA_NEXT_STATUS': str(self.root / 'next-status.json'),
            'QA_SYNC_COUNT': str(self.root / 'sync-count'),
            'QA_REAL_MV': shutil.which('mv'),
        }
        self.executable('bootc', '''case "$*" in
  'status --format=json')
    [ "${QA_STATUS_FAIL:-0}" = 0 ] || exit 1
    cat "$QA_STATUS" ;;
  rollback)
    echo 'bootc rollback' >> "$QA_EVENTS"
    [ "${QA_ROLLBACK_FAIL:-0}" = 0 ] || exit 1
    if [ "${QA_SKIP_QUEUE:-0}" = 0 ]; then
      jq --arg target "${QA_READBACK_TARGET:-}" '.spec.bootOrder = "rollback" | .status.rollbackQueued = true | if $target != "" then .status.rollback.image.imageDigest = $target else . end' "$QA_STATUS" > "$QA_NEXT_STATUS"
      cat "$QA_NEXT_STATUS" > "$QA_STATUS"
    fi
    exit 0 ;;
  *) echo 'unexpected bootc call' >&2; exit 99 ;;
esac''')
        self.executable('systemctl', '''case "$*" in
  'is-active --quiet greenboot-healthcheck.service') exit "${QA_HEALTH_FAIL:-0}" ;;
  reboot)
    echo 'systemctl reboot' >> "$QA_EVENTS"
    if [ "${QA_REBOOT_FAIL:-0}" != 0 ]; then echo 'Failed to reboot system: Transaction is destructive.' >&2; exit 1; fi
    exit 0 ;;
  is-system-running)
    state="${QA_SYSTEM_STATE:-running}"
    echo "$state"
    [ "$state" = running ] ;;
  'list-jobs --no-legend --no-pager')
    printf '%b' "${QA_JOBS:-}" ;;
  *) echo 'unexpected systemctl call' >&2; exit 99 ;;
esac''')
        self.executable('sync', '''count=$(cat "$QA_SYNC_COUNT" 2>/dev/null || echo 0)
count=$((count+1))
printf '%s\\n' "$count" > "$QA_SYNC_COUNT"
if [ "$count" = "${QA_FAIL_SYNC_ON:-0}" ]; then exit 1; fi
exit 0''')
        self.executable('mv', '''[ "${QA_MV_FAIL:-0}" = 0 ] || exit 1
exec "$QA_REAL_MV" "$@"''')
        for name in ('auto-rollback', 'mark-healthy'):
            source = (HERE / name).read_text()
            assert source.count('state=/var/lib/lindoes') == 1, name
            source = source.replace('state=/var/lib/lindoes', 'state=' + str(self.state))
            source = source.replace('/dev/kmsg', str(self.root / 'kmsg'))
            (self.root / name).write_text(source)

    def executable(self, name, body):
        path = self.bin / name
        path.write_text('#!/bin/bash\nset -eu\n' + body + '\n')
        path.chmod(0o700)

    def run(self, name='auto-rollback'):
        self.events.write_text('')
        return subprocess.run(['bash', str(self.root / name)], env=self.env,
                              text=True, capture_output=True, timeout=10)

    def actions(self):
        return self.events.read_text().splitlines()

    def close(self):
        self.temp.cleanup()

class RecoveryTests(unittest.TestCase):
    def setUp(self): self.s = Sandbox()
    def tearDown(self): self.s.close()

    def test_known_healthy_target_schedules_once(self):
        result = self.s.run()
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(self.s.actions(), ['bootc rollback', 'systemctl reboot'])
        record = json.loads(self.s.record.read_text())
        self.assertEqual(record, dict(schema_version=1, **{'from': BAD}, to=GOOD,
                                     attempt=1, phase='scheduled', failure_step=''))
        result = self.s.run()
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_missing_baseline_refuses(self):
        self.s.known.unlink()
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])
        self.assertFalse(self.s.record.exists())

    def test_empty_baseline_refuses(self):
        self.s.known.write_text('')
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_different_baseline_refuses(self):
        self.s.known.write_text(OTHER + '\n')
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_previously_healthy_current_deployment_does_not_reboot(self):
        self.s.known.write_text(BAD + '\n')
        self.assertEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_missing_previous_deployment_does_not_reboot(self):
        self.s.status.write_text(json.dumps({'status': {'booted': {'image': {'imageDigest': BAD}}}}))
        self.assertEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_status_error_and_malformed_json_refuse(self):
        for value in ('not json', '{}'):
            self.s.status.write_text(value)
            self.assertNotEqual(self.s.run().returncode, 0)
            self.assertEqual(self.s.actions(), [])
        self.s.env['QA_STATUS_FAIL'] = '1'
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_legacy_attempt_is_not_ignored(self):
        (self.s.state / 'rollback-attempted').write_text(BAD + '\n')
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_empty_legacy_marker_refuses(self):
        (self.s.state / 'rollback-attempted').write_text('')
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])
        self.assertFalse(self.s.record.exists())

    def test_malformed_legacy_marker_refuses(self):
        marker = self.s.state / 'rollback-attempted'
        for payload in (b'\n', b'sha256:bad id\n', b'first\nsecond\n', b'abc\x00def\n', b'abc\n\n', b'abc\r\n'):
            with self.subTest(payload=payload):
                marker.write_bytes(payload)
                self.assertNotEqual(self.s.run().returncode, 0)
                self.assertEqual(self.s.actions(), [])
                self.assertFalse(self.s.record.exists())

    def test_oversized_legacy_marker_refuses(self):
        (self.s.state / 'rollback-attempted').write_text('a' * 202)
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])
        self.assertFalse(self.s.record.exists())

    def test_dangling_legacy_marker_refuses(self):
        (self.s.state / 'rollback-attempted').symlink_to(self.s.root / 'missing')
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])
        self.assertFalse(self.s.record.exists())

    def test_nonregular_legacy_marker_refuses(self):
        (self.s.state / 'rollback-attempted').mkdir()
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])
        self.assertFalse(self.s.record.exists())

    def test_unreadable_legacy_marker_refuses(self):
        marker = self.s.state / 'rollback-attempted'
        marker.write_text(OTHER + '\n')
        self.s.env['QA_LEGACY_PATH'] = str(marker)
        self.s.env['QA_REAL_JQ'] = shutil.which('jq')
        # Inject a read failure at the raw-file read; deterministic even when run as root.
        self.s.executable('jq', """if [ "${@: -1}" = "$QA_LEGACY_PATH" ]; then exit 13; fi
exec "$QA_REAL_JQ" "$@"
""")
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])
        self.assertFalse(self.s.record.exists())

    def test_valid_legacy_marker_for_other_deployment_permits_one_attempt(self):
        (self.s.state / 'rollback-attempted').write_text(OTHER + '\n')
        result = self.s.run()
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertEqual(self.s.actions(), ['bootc rollback', 'systemctl reboot'])

    def test_corrupt_journal_refuses(self):
        self.s.record.parent.mkdir()
        self.s.record.write_text('not json')
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_interrupted_planned_record_is_not_repeated(self):
        self.s.record.parent.mkdir()
        self.s.record.write_text(json.dumps(dict(schema_version=1, **{'from': BAD}, to=GOOD,
                                                 attempt=1, phase='planned', failure_step='')))
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_failed_intent_sync_stops_before_bootc(self):
        self.s.env['QA_FAIL_SYNC_ON'] = '1'
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])
        self.assertFalse(self.s.record.exists())

    def test_failed_intent_rename_stops_before_bootc(self):
        self.s.env['QA_MV_FAIL'] = '1'
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])
        self.assertFalse(self.s.record.exists())

    def test_failed_intent_directory_sync_stops_before_bootc(self):
        self.s.env['QA_FAIL_SYNC_ON'] = '2'
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])
        self.assertEqual(json.loads(self.s.record.read_text())['phase'], 'planned')

    def test_failed_rollback_is_recorded_and_never_blindly_retried(self):
        self.s.env['QA_ROLLBACK_FAIL'] = '1'
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), ['bootc rollback'])
        record = json.loads(self.s.record.read_text())
        self.assertEqual((record['phase'], record['failure_step']), ('failure', 'bootc-rollback'))
        self.s.env['QA_ROLLBACK_FAIL'] = '0'
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_failed_scheduled_state_persistence_prevents_reboot(self):
        self.s.env['QA_FAIL_SYNC_ON'] = '3'
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), ['bootc rollback'])
        self.assertEqual(json.loads(self.s.record.read_text())['phase'], 'planned')

    def test_failed_reboot_request_is_visible_and_not_repeated(self):
        self.s.env['QA_REBOOT_FAIL'] = '1'
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), ['bootc rollback', 'systemctl reboot'])
        record = json.loads(self.s.record.read_text())
        self.assertEqual((record['phase'], record['failure_step']), ('failure', 'reboot-request'))
        self.s.env['QA_REBOOT_FAIL'] = '0'
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_reboot_error_with_reboot_already_queued_keeps_scheduled(self):
        # VM evidence (PR #70, 2026-12-11): systemctl reboot returned an error while a reboot was
        # already on its way; the machine restarted into the healthy version moments later.
        self.s.env['QA_REBOOT_FAIL'] = '1'
        self.s.env['QA_JOBS'] = '1234 reboot.target start waiting\\n'
        result = self.s.run()
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertEqual(self.s.actions(), ['bootc rollback', 'systemctl reboot'])
        self.assertEqual(json.loads(self.s.record.read_text())['phase'], 'scheduled')
        self.assertIn('Transaction is destructive', result.stdout)

    def test_reboot_error_while_system_stopping_keeps_scheduled(self):
        self.s.env['QA_REBOOT_FAIL'] = '1'
        self.s.env['QA_SYSTEM_STATE'] = 'stopping'
        result = self.s.run()
        self.assertEqual(result.returncode, 0, result.stdout + result.stderr)
        self.assertEqual(json.loads(self.s.record.read_text())['phase'], 'scheduled')

    def test_reboot_error_with_unrelated_job_is_still_a_failure(self):
        self.s.env['QA_REBOOT_FAIL'] = '1'
        self.s.env['QA_JOBS'] = '77 multi-user.target start waiting\\n'
        self.assertNotEqual(self.s.run().returncode, 0)
        record = json.loads(self.s.record.read_text())
        self.assertEqual((record['phase'], record['failure_step']), ('failure', 'reboot-request'))

    def test_existing_queued_rollback_is_not_toggled(self):
        status = json.loads(self.s.status.read_text())
        status['spec']['bootOrder'] = 'rollback'
        status['status']['rollbackQueued'] = True
        self.s.status.write_text(json.dumps(status))
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_unrelated_staged_deployment_is_not_discarded(self):
        status = json.loads(self.s.status.read_text())
        status['status']['staged'] = {'image': {'imageDigest': OTHER}}
        self.s.status.write_text(json.dumps(status))
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), [])

    def test_success_exit_without_queued_rollback_does_not_reboot(self):
        self.s.env['QA_SKIP_QUEUE'] = '1'
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), ['bootc rollback'])
        record = json.loads(self.s.record.read_text())
        self.assertEqual((record['phase'], record['failure_step']), ('failure', 'verify-rollback'))

    def test_unexpected_rollback_target_does_not_reboot(self):
        self.s.env['QA_READBACK_TARGET'] = OTHER
        self.assertNotEqual(self.s.run().returncode, 0)
        self.assertEqual(self.s.actions(), ['bootc rollback'])
        self.assertEqual(json.loads(self.s.record.read_text())['failure_step'], 'verify-rollback')

    def test_mark_healthy_requires_successful_greenboot(self):
        self.s.env['QA_HEALTH_FAIL'] = '1'
        self.assertNotEqual(self.s.run('mark-healthy').returncode, 0)
        self.assertEqual(self.s.known.read_text().strip(), GOOD)

    def test_mark_healthy_publishes_and_preserves_attempt_history(self):
        self.assertEqual(self.s.run().returncode, 0)
        prior_record = self.s.record.read_text()
        (self.s.state / 'rollback-attempted').write_text(OTHER + '\n')
        self.assertEqual(self.s.run('mark-healthy').returncode, 0)
        self.assertEqual(self.s.known.read_text().strip(), BAD)
        self.assertEqual(self.s.record.read_text(), prior_record)
        self.assertEqual((self.s.state / 'rollback-attempted').read_text().strip(), OTHER)
        self.assertEqual(self.s.actions(), [])

    def test_mark_healthy_failure_preserves_previous_baseline(self):
        self.s.env['QA_FAIL_SYNC_ON'] = '1'
        result = self.s.run('mark-healthy')
        self.assertNotEqual(result.returncode, 0)
        self.assertEqual(self.s.known.read_text().strip(), GOOD)
        self.assertNotIn('passed its health checks', result.stdout)
        self.assertEqual(self.s.actions(), [])

    def test_mark_healthy_rename_failure_preserves_previous_baseline(self):
        self.s.env['QA_MV_FAIL'] = '1'
        self.assertNotEqual(self.s.run('mark-healthy').returncode, 0)
        self.assertEqual(self.s.known.read_text().strip(), GOOD)
        self.assertEqual(self.s.actions(), [])

if __name__ == '__main__':
    unittest.main(verbosity=2)
