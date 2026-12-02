#!/usr/bin/bash
# Content checks for lindoes-base. Runs inside the image. Every command is traced.
set -xeuo pipefail
for binary in /usr/bin/bootc /usr/lib/systemd/systemd /usr/bin/dnf5 /usr/bin/rpm /usr/bin/jq; do
    test -x "$binary" || { echo "CHECK FAILED: missing $binary"; exit 1; }
done
ls /usr/lib/modules/*/vmlinuz /usr/lib/modules/*/initramfs.img
test -f /usr/lib/lindoes/release
test -f /usr/lib/ostree/prepare-root.conf
test -L /ostree
test -d /sysroot
test ! -e /usr/bin/plasmashell
# Identity
grep -qx 'NAME="LinDoes"' /usr/lib/os-release || { echo "CHECK FAILED: os-release NAME"; exit 1; }
grep -qx 'ID=fedora' /usr/lib/os-release || { echo "CHECK FAILED: os-release ID must stay fedora"; exit 1; }
test -s /usr/share/icons/hicolor/scalable/apps/lindoes-logo.svg
grep -q '<svg xmlns="http' /usr/share/icons/hicolor/scalable/apps/lindoes-logo.svg
# Automatic return to the last healthy version
for script in bootc-id mark-healthy auto-rollback; do
    test -x "/usr/libexec/lindoes/${script}" || { echo "CHECK FAILED: missing ${script}"; exit 1; }
done
systemctl is-enabled lindoes-mark-healthy.service
grep -q 'OnFailure=lindoes-auto-rollback.service' /usr/lib/systemd/system/greenboot-healthcheck.service.d/50-lindoes-rollback.conf
cat /usr/lib/os-release
echo "packages: $(rpm -qa | wc -l)"
echo "lindoes-base checks passed"
