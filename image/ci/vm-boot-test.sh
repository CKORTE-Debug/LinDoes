#!/usr/bin/bash
# Boots a LinDoes disk image in QEMU and waits for proof that the system reached the graphical
# target and the LinDoes console login. Usage: vm-boot-test.sh <disk.qcow2> <serial.log>
set -uo pipefail
disk="$1"
log="$2"
firmware=""
for candidate in /usr/share/ovmf/OVMF.fd /usr/share/OVMF/OVMF_CODE.fd /usr/share/qemu/OVMF.fd; do
    if [ -f "$candidate" ]; then firmware="$candidate"; break; fi
done
accel="tcg"
cpu="max"
if [ -w /dev/kvm ]; then accel="kvm"; cpu="host"; fi
echo "=== VM boot test: accel=${accel} firmware=${firmware:-bios} ==="

fw_args=()
if [ -n "$firmware" ]; then fw_args=(-bios "$firmware"); fi

qemu-system-x86_64 -machine q35,accel="$accel" -cpu "$cpu" -m 4096 -smp 2 \
    "${fw_args[@]}" \
    -drive file="$disk",if=virtio,format=qcow2 \
    -nic user,model=virtio-net-pci \
    -display none -monitor none -serial file:"$log" &
qemu_pid=$!

result=1
for second in $(seq 1 900); do
    if ! kill -0 "$qemu_pid" 2>/dev/null; then echo "QEMU exited early"; break; fi
    if grep -q 'graphical.target' "$log" 2>/dev/null && grep -q 'LinDoes' "$log" 2>/dev/null; then
        echo "=== Reached graphical target and LinDoes login after ${second}s ==="
        result=0
        sleep 60
        break
    fi
    sleep 1
done
kill "$qemu_pid" 2>/dev/null || true
wait "$qemu_pid" 2>/dev/null || true
echo "=== Health check lines ==="
grep -iE 'greenboot|LinDoes:' "$log" | tail -n 30 || true
echo "=== Last serial lines ==="
tail -n 60 "$log" | cut -c1-300
exit "$result"
