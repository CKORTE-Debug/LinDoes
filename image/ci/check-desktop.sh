#!/usr/bin/bash
# Content checks for lindoes-desktop. Runs inside the image. Every command is traced.
set -xeuo pipefail
for binary in /usr/bin/bootc /usr/bin/plasmashell /usr/sbin/NetworkManager /usr/bin/flatpak /usr/bin/pipewire /usr/bin/plasma-discover /usr/bin/fwupdmgr; do
    test -x "$binary" || { echo "CHECK FAILED: missing $binary"; exit 1; }
done
# fedora-flathub-remote may install its .flatpakrepo under /usr/share or /etc; accept either.
flathub_files="$(find /usr/share/flatpak /etc/flatpak -iname '*flathub*' 2>/dev/null || true)"
echo "flathub remote files: ${flathub_files:-none}"
rpm -ql fedora-flathub-remote
test -n "$flathub_files" || { echo "CHECK FAILED: no Flathub remote definition"; exit 1; }
systemctl is-enabled lindoes-flathub.service
ls /usr/lib/modules/*/vmlinuz /usr/lib/modules/*/initramfs.img
test "$(systemctl get-default)" = graphical.target
dm="$(basename "$(readlink -f /etc/systemd/system/display-manager.service)")"
echo "display manager: $dm"
test "$dm" = plasmalogin.service
echo "packages: $(rpm -qa | wc -l)"
echo "lindoes-desktop checks passed"
