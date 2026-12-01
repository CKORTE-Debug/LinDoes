#!/usr/bin/bash
# Turns a plain installed root into a bootc-compatible root. Runs inside the image build.
set -xeuo pipefail

# Exactly one kernel is expected.
kver="$(ls /usr/lib/modules)"
test "$(echo "$kver" | wc -w)" = 1
test -f "/usr/lib/modules/${kver}/vmlinuz"

# Generic (not host-specific) initramfs with ostree support, next to the kernel as bootc expects.
dracut --no-hostonly --reproducible --add ostree --kver "$kver" -f "/usr/lib/modules/${kver}/initramfs.img"
chmod 0600 "/usr/lib/modules/${kver}/initramfs.img"

# Bootloader update metadata, needed by bootc install and disk image builders. The EFI and BIOS
# payloads are read from /boot, so this runs before /boot is emptied.
bootupctl backend generate-update-metadata -vvv

# bootc manages /boot at install time; the image must not carry boot files.
rm -rf /boot/*

# ostree layout.
mkdir -p /sysroot
ln -sfn sysroot/ostree /ostree

# Mutable locations live under /var on an image-based system.
for pair in home:home opt:opt srv:srv mnt:mnt root:roothome usr/local:usrlocal; do
    src="${pair%%:*}"
    dst="${pair##*:}"
    if [ -e "/${src}" ] && [ ! -L "/${src}" ]; then
        rm -rf "/${src}"
    fi
    if [ "$src" = "usr/local" ]; then
        ln -sfn "../var/${dst}" "/${src}"
    else
        ln -sfn "var/${dst}" "/${src}"
    fi
done

# Health checks: enable every greenboot unit the package ships.
for unit in $(ls /usr/lib/systemd/system | grep -E '^greenboot.*\.service$' || true); do
    systemctl enable "$unit" || true
done

# LinDoes automatic return to the last healthy version (see /usr/libexec/lindoes/auto-rollback).
chmod 0755 /usr/libexec/lindoes/bootc-id /usr/libexec/lindoes/mark-healthy /usr/libexec/lindoes/auto-rollback
systemctl enable lindoes-mark-healthy.service

# Keep the image clean; runtime state is recreated by tmpfiles.
rm -rf /var/cache/* /var/log/* /var/lib/dnf /var/tmp/* /tmp/*
