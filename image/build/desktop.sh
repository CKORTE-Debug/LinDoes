#!/usr/bin/bash
# Builds the LinDoes desktop layer inside the container build. Runs once per image build.
set -xeuo pipefail

mapfile -t packages < <(grep -Ev '^[[:space:]]*(#|$)' /tmp/lindoes/packages/desktop.txt)
dnf -y install "${packages[@]}"

systemctl enable sddm.service
systemctl enable NetworkManager.service
systemctl enable lindoes-flathub.service
systemctl set-default graphical.target

dnf clean all
rm -rf /tmp/lindoes /var/cache/* /var/log/* /var/lib/dnf
