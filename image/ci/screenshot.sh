#!/usr/bin/bash
# Takes a screenshot of a running QEMU VM through its HMP monitor socket and stores it as PNG.
# Usage: screenshot.sh <monitor.sock> <output-without-extension>
# Never fails the caller: a missing screenshot is reported, not fatal.
set -uo pipefail
sock="$1"
out="$2"
python3 - "$sock" "${out}.ppm" <<'EOF'
import socket, sys, time
s = socket.socket(socket.AF_UNIX)
s.settimeout(5)
try:
    s.connect(sys.argv[1])
    try:
        s.recv(4096)
    except Exception:
        pass
    s.sendall(("screendump %s\n" % sys.argv[2]).encode())
    time.sleep(3)
    try:
        s.recv(65536)
    except Exception:
        pass
finally:
    s.close()
EOF
if [ -s "${out}.ppm" ]; then
    if convert "${out}.ppm" "${out}.png" 2>/dev/null; then
        rm -f "${out}.ppm"
        echo "screenshot: ${out}.png"
    else
        echo "screenshot: ${out}.ppm (PNG conversion unavailable)"
    fi
else
    echo "screenshot: FAILED for ${out}"
fi
exit 0
