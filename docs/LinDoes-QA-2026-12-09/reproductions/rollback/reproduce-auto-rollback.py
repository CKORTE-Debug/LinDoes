#!/usr/bin/env python3
"""Safe QA harness for the unmodified control flow of main's auto-rollback.
Only paths for state, identity helper and kernel log are relocated. bootc,
systemctl and sync are inert test doubles. No privileges, disks or VMs used.
"""
from pathlib import Path
import os, tempfile, subprocess, json, argparse
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('--repository', type=Path, required=True)
parser.add_argument('--output', type=Path, default=Path('original-rollback-reproduction.json'))
args=parser.parse_args()
repo=args.repository.resolve()
original=(repo/'image/base/usr/libexec/lindoes/auto-rollback').read_text()
results=[]
for name, known, attempted, write_block, fail_rollback, rerun in [
    ('known previous healthy','sha256:good',None,False,False,False),
    ('missing known-good',None,None,False,False,False),
    ('different known-good','sha256:other',None,False,False,False),
    ('already attempted','sha256:good','sha256:bad',False,False,False),
    ('state write fails','sha256:good',None,True,False,False),
    ('rollback command fails then retry','sha256:good',None,False,True,True),
]:
    with tempfile.TemporaryDirectory(prefix='lindoes-rollback-qa-') as tmp:
        root=Path(tmp); state=root/'state'; state.mkdir(); bindir=root/'bin'; bindir.mkdir()
        events=root/'events'; events.touch()
        def executable(path, body):
            path.write_text('#!/bin/bash\n'+body+'\n');path.chmod(0o700)
        executable(bindir/'bootc-id','case "$1" in booted) echo sha256:bad;; rollback) echo sha256:good;; esac')
        executable(bindir/'bootc','echo "bootc $*" >> "$QA_EVENTS"\nexit "${QA_BOOTC_EXIT:-0}"')
        executable(bindir/'systemctl','echo "systemctl $*" >> "$QA_EVENTS"')
        executable(bindir/'sync',':')
        if known is not None: (state/'known-good').write_text(known+'\n')
        if attempted is not None: (state/'rollback-attempted').write_text(attempted+'\n')
        # A directory at the state filename makes redirection fail deterministically,
        # independent of the test user's uid (also works if the harness runs as root).
        if write_block: (state/'rollback-attempted').mkdir()
        script=original.replace('state=/var/lib/lindoes','state='+str(state)).replace('/usr/libexec/lindoes/bootc-id',str(bindir/'bootc-id')).replace('/dev/kmsg',str(root/'kmsg'))
        executable(root/'script',script.removeprefix('#!/usr/bin/bash\n'))
        env=dict(os.environ,PATH=str(bindir)+':'+os.environ['PATH'],QA_EVENTS=str(events),QA_BOOTC_EXIT='1' if fail_rollback else '0')
        run=subprocess.run(['bash',str(root/'script')],env=env,text=True,capture_output=True)
        record={'case':name,'exit':run.returncode,'events':events.read_text().splitlines(),'stdout':run.stdout.strip(),'stderr':run.stderr.strip()}
        if rerun:
            events.write_text('');env['QA_BOOTC_EXIT']='0'
            second=subprocess.run(['bash',str(root/'script')],env=env,text=True,capture_output=True)
            record['retry']={'exit':second.returncode,'events':events.read_text().splitlines(),'stdout':second.stdout.strip(),'stderr':second.stderr.strip()}
        results.append(record)
out=args.output
out.write_text(json.dumps(results,indent=2)+'\n')
print(json.dumps(results,indent=2))
