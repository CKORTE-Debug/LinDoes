#!/usr/bin/bash
# Boots an installed LinDoes disk with the CI visual disk (label LDSHOT) attached. The guest then
# logs a throwaway test user into Plasma and reports LINDOES-DESKTOP-READY. Takes desktop
# screenshots. Passes only when the guest reports a running Plasma desktop.
# Fails on LINDOES-DESKTOP-FAIL, LINDOES-VISUAL-FAIL (setup error), early exit or timeout.
# Usage: vm-visual-test.sh <disk.raw> <ldshot.img> <screenshot-dir> <serial.log>   (run as root)
set -uo pipefail
disk="$1"
shotdisk="$2"
shots="$3"
log="$4"
here="$(cd "$(dirname "$0")" && pwd)"
firmware=""
for candidate in /usr/share/ovmf/OVMF.fd /usr/share/OVMF/OVMF_CODE.fd /usr/share/qemu/OVMF.fd; do
    if [ -f "$candidate" ]; then firmware="$candidate"; break; fi
done
accel="tcg"
cpu="max"
if [ -e /dev/kvm ]; then accel="kvm"; cpu="host"; fi
echo "=== VM visual test: accel=${accel} firmware=${firmware:-bios} ==="
fw_args=()
if [ -n "$firmware" ]; then fw_args=(-bios "$firmware"); fi
: > "$log"
mkdir -p "$shots"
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

result=1
for second in $(seq 1 1200); do
    if [ $((second % 60)) -eq 0 ]; then
        bash "$here/screenshot.sh" "$sock" "$shots/visual-$(printf '%04d' "$second")s"
    fi
    if grep -aq 'LINDOES-DESKTOP-READY' "$log" 2>/dev/null; then
        echo "=== Guest reported a running Plasma desktop after ${second}s ==="
        result=0
        break
    fi
    if grep -aq 'LINDOES-DESKTOP-FAIL' "$log" 2>/dev/null; then
        echo "=== Guest reported that the desktop did not start after ${second}s ==="
        break
    fi
    if grep -aq 'LINDOES-VISUAL-FAIL' "$log" 2>/dev/null; then
        echo "=== Guest reported a test setup failure after ${second}s ==="
        break
    fi
    if ! kill -0 "$qemu_pid" 2>/dev/null; then echo "=== QEMU exited early ==="; break; fi
    sleep 1
done
[ "$result" = 1 ] && ! grep -aqE 'LINDOES-(DESKTOP-READY|DESKTOP-FAIL|VISUAL-FAIL)' "$log" && echo "=== Timed out waiting for the desktop report ==="
if kill -0 "$qemu_pid" 2>/dev/null; then
    if [ "$result" = 0 ]; then
        bash "$here/screenshot.sh" "$sock" "$shots/desktop"
    else
        bash "$here/screenshot.sh" "$sock" "$shots/desktop-failed"
    fi
fi
kill "$qemu_pid" 2>/dev/null || true
wait "$qemu_pid" 2>/dev/null || true
rm -f "$sock"
echo "=== Visual test lines ==="
grep -aE 'LINDOES-(VISUAL|DESKTOP|BOOT|UNITS)|LinDoes:' "$log" | tail -n 40 || true
if grep -aq 'LINDOES-DIAG' "$log"; then
    echo "=== Desktop failure diagnostics ==="
    grep -a 'LINDOES-DIAG' "$log" | sed 's/^\[ *[0-9.]*\] //' | tail -n 250 || true
fi
echo "=== Last serial lines ==="
tail -n 40 "$log" | cut -c1-300
exit "$result"
