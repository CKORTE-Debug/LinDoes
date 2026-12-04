#!/usr/bin/bash
# Image trim (Issue #62), based on the CI size report on PR #63.
# Removes only what LinDoes does not use. Runs after everyday.sh and before look.sh.
# Every removed package is logged, and image/ci/check-desktop.sh still verifies every
# MVP capability, so an over-eager removal fails CI instead of shipping.
set -xeuo pipefail

# - akonadi-server* and mariadb*: KDE's PIM storage service and its database server. No PIM
#   apps (KMail, Kontact, KOrganizer) are in the image, so nothing uses them (~150 MB).
#   Users who install KDE PIM apps from Discover get them as Flatpaks with their own storage.
# - ibus*: a second input-method framework. LinDoes uses Fcitx 5 (everyday.sh); two running
#   frameworks can fight over the keyboard (~150 MB).
# - plasma-workspace-wallpapers: stock KDE wallpapers; LinDoes ships its own (~295 MB).
candidates=(
    akonadi-server akonadi-server-mysql
    mariadb-server mariadb mariadb-backup mariadb-server-utils mariadb-client-utils
    mariadb-errmsg mariadb-gssapi-server mariadb-cracklib-password-check
    ibus ibus-gtk3 ibus-gtk4 ibus-libs ibus-setup ibus-panel
    plasma-workspace-wallpapers
)
remove=()
for p in "${candidates[@]}"; do
    if rpm -q "$p" >/dev/null 2>&1; then remove+=("$p"); fi
done

rpm -qa | sort > /tmp/lindoes-before.txt
if [ "${#remove[@]}" -gt 0 ]; then
    dnf -y remove "${remove[@]}"
fi
rpm -qa | sort > /tmp/lindoes-after.txt
echo "LinDoes trim removed these packages:"
comm -23 /tmp/lindoes-before.txt /tmp/lindoes-after.txt | sed 's/^/  - /'
rm -f /tmp/lindoes-before.txt /tmp/lindoes-after.txt

# Guard rails: the desktop must still be intact after removals.
for binary in /usr/bin/plasmashell /usr/bin/plasma-discover /usr/bin/fcitx5 /usr/bin/flatpak; do
    test -x "$binary" || { echo "LinDoes: trim removed $binary"; exit 1; }
done

dnf clean all
rm -rf /var/cache/* /var/log/* /var/lib/dnf /var/tmp/*
