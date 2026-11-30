#!/usr/bin/bash
# LinDoes required health check: the graphical login must come up. If it does not after an
# update, greenboot marks the boot as failed and the previous image is restored.
set -euo pipefail
for attempt in $(seq 1 60); do
    if systemctl is-active --quiet display-manager.service; then
        echo "LinDoes: login screen is running"
        exit 0
    fi
    sleep 2
done
echo "LinDoes: login screen did not start" >&2
exit 1
