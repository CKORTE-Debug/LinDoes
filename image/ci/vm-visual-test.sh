#!/usr/bin/bash
# Boots an installed LinDoes disk with a CI visual disk attached and checks the desktop gate.
#   expect=ready (LDSHOT disk): passes only on LINDOES-DESKTOP-READY (Plasma running AND an app
#                launched). Fails on DESKTOP-FAIL, VISUAL-FAIL, early exit or timeout.
#   expect=fail  (LDBRKN disk, negative fixture): passes only on LINDOES-DESKTOP-FAIL. READY means
#                the gate cannot tell a broken session from a working one, so it fails.
# Usage: vm-visual-test.sh <disk.raw> <visual-disk.img> <screenshot-dir> <serial.log> [ready|fail]
set -uo pipefail
disk="$1"
shotdisk="$2"
shots="$3"
log="$4"
expect="${5:-ready}"
case "$expect" in ready|fail) ;; *) echo "expect must be ready or fail" >&2; exit 2 ;; esac
here="$(cd "$(dirname "$0")" && pwd)"
firmware=""
for candidate in /usr/share/ovmf/OVMF.fd /usr/share/OVMF/OVMF_CODE.fd /usr/share/qemu/OVMF.fd; do
    if [ -f "$candidate" ]; then firmware="$candidate"; break; fi
done
accel="tcg"
cpu="max"
if [ -e /dev/kvm ]; then accel="kvm"; cpu="host"; fi
echo "=== VM visual test: expect=${expect} accel=${accel} firmware=${firmware:-bios} ==="
fw_args=()
if [ -n "$firmware" ]; then fw_args=(-bios "$firmware"); fi
: > "$log"
mkdir -p "$shots"
prefix=visual
[ "$expect" = fail ] && prefix=broken
sock="$(mktemp -u /tmp/lindoes-mon-XXXXXX.sock)"

# 1920x1080 so screenshots match the most common real screen size.
qemu-system-x86_64 -machine q35,accel="$accel" -cpu "$cpu" -m 6144 -smp 2 \
    "${fw_args[@]}" \
    -drive file="$disk",if=virtio,format=raw \
    -drive file="$shotdisk",if=virtio,format=raw \
    -nic user,model=virtio-net-pci \
    -device virtio-vga,xres=1920,yres=1080 \
    -display none -monitor unix:"$sock",server,nowait -serial file:"$log" &
qemu_pid=$!

outcome=none
for second in $(seq 1 1200); do
    if [ $((second % 60)) -eq 0 ]; then
        bash "$here/screenshot.sh" "$sock" "$shots/${prefix}-$(printf '%04d' "$second")s"
    fi
    if grep -aq 'LINDOES-DESKTOP-READY' "$log" 2>/dev/null; then outcome=ready; break; fi
    if grep -aq 'LINDOES-DESKTOP-FAIL' "$log" 2>/dev/null; then outcome=fail; break; fi
    if grep -aq 'LINDOES-VISUAL-FAIL' "$log" 2>/dev/null; then outcome=setup-fail; break; fi
    if ! kill -0 "$qemu_pid" 2>/dev/null; then outcome=qemu-exit; break; fi
    sleep 1
done
echo "=== Guest outcome: ${outcome} after ${second}s (expected ${expect}) ==="
if kill -0 "$qemu_pid" 2>/dev/null; then
    bash "$here/screenshot.sh" "$sock" "$shots/${prefix}-final-${outcome}"
fi
kill "$qemu_pid" 2>/dev/null || true
wait "$qemu_pid" 2>/dev/null || true
rm -f "$sock"
echo "=== Visual test lines ==="
grep -aE 'LINDOES-(VISUAL|DESKTOP|SESSION|COMPOSITOR|APP|BOOT|UNITS)|LinDoes:' "$log" | tail -n 40 || true
if grep -aq 'LINDOES-DIAG' "$log"; then
    echo "=== Desktop failure diagnostics ==="
    grep -a 'LINDOES-DIAG' "$log" | sed 's/^\[ *[0-9.]*\] //' | tail -n 250 || true
fi
echo "=== Last serial lines ==="
tail -n 40 "$log" | cut -c1-300
if [ "$outcome" = "$expect" ]; then
    echo "=== Desktop gate behaved as expected (${expect}) ==="
    exit 0
fi
echo "=== Desktop gate FAILED: expected ${expect}, got ${outcome} ==="
exit 1
