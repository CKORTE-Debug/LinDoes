#!/usr/bin/bash
# LinDoes wanted health check: networking service is running. Failure is reported, never rolled
# back, because a PC can legitimately be offline.
set -euo pipefail
if systemctl is-active --quiet NetworkManager.service; then
    echo "LinDoes: networking service is running"
    exit 0
fi
echo "LinDoes: networking service is not running" >&2
exit 1
