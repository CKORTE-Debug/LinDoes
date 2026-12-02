#!/usr/bin/bash
# Boots the installed disk together with a test disk (label LDTEST) holding update.tar and broken.tar.
# The guest drives update -> rollback -> broken update -> automatic rollback across reboots.
# Usage: vm-update-test.sh <disk.raw> <testdisk.img> <serial.log>   (run as root)
set -uo pipefail
disk="$1"
testdisk="$2"
log="$3"
firmware=""
for candidate in /usr/share/ovmf/OVMF.fd /usr/share/OVMF/OVMF_CODE.fd /usr/share/qemu/OVMF.fd; do
    if [ -f "$candidate" ]; then firmware="$candidate"; break; fi
done
accel="tcg"; cpu="max"
if [ -e /dev/kvm ]; then accel="kvm"; cpu="host"; fi
fw_args=()
if [ -n "$firmware" ]; then fw_args=(-bios "$firmware"); fi
: > "$log"
echo "=== VM update test: accel=${accel} ==="

qemu-system-x86_64 -machine q35,accel="$accel" -cpu "$cpu" -m 6144 -smp 2 \
    "${fw_args[@]}" \
    -drive file="$disk",if=virtio,format=raw \
    -drive file="$testdisk",if=virtio,format=raw,readonly=on \
    -nic user,model=virtio-net-pci \
    -vga virtio -display none -monitor none -serial file:"$log" &
qemu_pid=$!

result=1
for second in $(seq 1 3000); do
    if grep -aq 'LINDOES-AUTOROLLBACK-OK' "$log" 2>/dev/null; then
        echo "=== Update, rollback, and automatic rollback all passed after ${second}s ==="
        result=0
        break
    fi
    if grep -aq 'LINDOES-UPDATE-FAIL' "$log" 2>/dev/null; then
        echo "=== Guest reported an update test failure after ${second}s ==="
        sleep 10
        break
    fi
    if ! kill -0 "$qemu_pid" 2>/dev/null; then echo "=== QEMU exited early ==="; break; fi
    sleep 1
done
[ "$result" = 1 ] && ! grep -aqE 'LINDOES-(AUTOROLLBACK-OK|UPDATE-FAIL)' "$log" && echo "=== Timed out during the update test ==="
kill "$qemu_pid" 2>/dev/null || true
wait "$qemu_pid" 2>/dev/null || true
echo "=== Update test markers ==="
grep -aE 'LINDOES-|greenboot|LinDoes:|Rebooting|reboot' "$log" | tail -n 80 || true
echo "=== Last serial lines ==="
tail -n 60 "$log" | cut -c1-300
exit "$result"
