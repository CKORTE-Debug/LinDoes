#!/usr/bin/bash
# Boots a LinDoes disk image in QEMU and waits for the guest's explicit boot report.
# Passes only on LINDOES-BOOT-OK; fails on LINDOES-BOOT-FAIL, early exit, or timeout.
# Optional third argument: a directory for screenshots (boot progress frames and the login
# screen). Screenshots never change the pass/fail result.
# Usage: vm-boot-test.sh <disk.raw> <serial.log> [screenshot-dir]   (run as root)
set -uo pipefail
disk="$1"
log="$2"
shots="${3:-}"
here="$(cd "$(dirname "$0")" && pwd)"
firmware=""
for candidate in /usr/share/ovmf/OVMF.fd /usr/share/OVMF/OVMF_CODE.fd /usr/share/qemu/OVMF.fd; do
    if [ -f "$candidate" ]; then firmware="$candidate"; break; fi
done
accel="tcg"
cpu="max"
if [ -e /dev/kvm ]; then accel="kvm"; cpu="host"; fi
echo "=== VM boot test: accel=${accel} firmware=${firmware:-bios} ==="

fw_args=()
if [ -n "$firmware" ]; then fw_args=(-bios "$firmware"); fi
: > "$log"
sock="$(mktemp -u /tmp/lindoes-mon-XXXXXX.sock)"
if [ -n "$shots" ]; then mkdir -p "$shots"; fi

qemu-system-x86_64 -machine q35,accel="$accel" -cpu "$cpu" -m 6144 -smp 2 \
    "${fw_args[@]}" \
    -drive file="$disk",if=virtio,format=raw \
    -nic user,model=virtio-net-pci \
    -vga virtio -display none -monitor unix:"$sock",server,nowait -serial file:"$log" &
qemu_pid=$!

result=1
for second in $(seq 1 900); do
    if [ -n "$shots" ] && [ $((second % 15)) -eq 0 ] && [ "$second" -le 300 ]; then
        bash "$here/screenshot.sh" "$sock" "$shots/boot-$(printf '%03d' "$second")s"
    fi
    if grep -aq 'LINDOES-BOOT-OK' "$log" 2>/dev/null; then
        echo "=== Guest reported a healthy boot after ${second}s ==="
        result=0
        break
    fi
    if grep -aq 'LINDOES-BOOT-FAIL' "$log" 2>/dev/null; then
        echo "=== Guest reported a failed boot after ${second}s ==="
        sleep 5
        break
    fi
    if ! kill -0 "$qemu_pid" 2>/dev/null; then echo "=== QEMU exited early ==="; break; fi
    sleep 1
done
[ "$result" = 1 ] && ! grep -aqE 'LINDOES-BOOT-(OK|FAIL)' "$log" && echo "=== Timed out waiting for the guest boot report ==="
if [ -n "$shots" ] && kill -0 "$qemu_pid" 2>/dev/null; then
    sleep 10
    if [ "$result" = 0 ]; then
        bash "$here/screenshot.sh" "$sock" "$shots/login-screen"
    else
        bash "$here/screenshot.sh" "$sock" "$shots/boot-failed"
    fi
fi
kill "$qemu_pid" 2>/dev/null || true
wait "$qemu_pid" 2>/dev/null || true
rm -f "$sock"
echo "=== Boot report and health check lines ==="
grep -aiE 'LINDOES-|greenboot|LinDoes:|FAILED' "$log" | tail -n 40 || true
echo "=== Last serial lines ==="
tail -n 60 "$log" | cut -c1-300
exit "$result"
