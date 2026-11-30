#!/usr/bin/bash
# Builds the LinDoes desktop layer inside the container build. Runs once per image build.
set -xeuo pipefail

mapfile -t packages < <(grep -Ev '^[[:space:]]*(#|$)' /tmp/lindoes/packages/desktop.txt)
dnf -y install "${packages[@]}"

# The KDE group sets the display manager (Plasma Login Manager); fail loudly if it did not.
test -L /etc/systemd/system/display-manager.service
systemctl enable NetworkManager.service
systemctl enable lindoes-flathub.service
systemctl set-default graphical.target

dnf clean all
rm -rf /tmp/lindoes /var/cache/* /var/log/* /var/lib/dnf
