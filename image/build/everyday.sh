#!/usr/bin/bash
# Everyday desktop services (M4.3, docs/design/os-desktop-experience.md):
# input methods (Japanese and other CJK), fonts, printing, Bluetooth, power profiles.
# Runs after codecs.sh. Required capabilities are verified by image/ci/check-desktop.sh,
# so package-name differences between Fedora releases fail CI instead of shipping silently.
set -xeuo pipefail

# Required: these names are stable across current Fedora releases.
# Power profiles: Fedora's KDE group already ships tuned + tuned-ppd as the power-profile
# provider (it conflicts with power-profiles-daemon), so we keep Fedora's choice.
dnf -y install \
    fcitx5 fcitx5-mozc fcitx5-qt fcitx5-gtk fcitx5-configtool \
    google-noto-sans-cjk-fonts google-noto-color-emoji-fonts \
    cups cups-filters \
    bluez \
    tuned tuned-ppd

# Best effort: KDE integration packages whose names have moved between releases.
# Capabilities are still checked in CI (printer settings module, Bluetooth applet).
dnf -y install --skip-unavailable \
    kcm-fcitx5 \
    print-manager plasma-print-manager \
    bluedevil \
    rsms-inter-fonts \
    hplip system-config-printer-udev

systemctl enable cups.socket
systemctl enable bluetooth.service
systemctl enable tuned.service
systemctl enable tuned-ppd.service

# Input method: Fcitx 5 is the Plasma Wayland input method by default.
# Users switch layouts or engines in System Settings; keyboard layouts stay as chosen.
kwriteconfig6 --file /etc/xdg/kwinrc --group Wayland --key InputMethod /usr/share/applications/org.fcitx.Fcitx5.desktop

# Default UI font: Inter when available, Noto otherwise (docs/design/visual-identity.md).
# The listing is captured first: `fc-list | grep -q` can SIGPIPE under pipefail.
fc-list > /tmp/lindoes-fonts.txt
if grep -qi 'Inter' /tmp/lindoes-fonts.txt; then
    ui_font='Inter,10,-1,5,400,0,0,0,0,0,0,0,0,0,0,1'
else
    ui_font='Noto Sans,10,-1,5,400,0,0,0,0,0,0,0,0,0,0,1'
fi
rm -f /tmp/lindoes-fonts.txt
kwriteconfig6 --file /etc/xdg/kdeglobals --group General --key font "$ui_font"
kwriteconfig6 --file /etc/xdg/kdeglobals --group General --key menuFont "$ui_font"
kwriteconfig6 --file /etc/xdg/kdeglobals --group General --key toolBarFont "$ui_font"

# File manager: show the full path in the location bar.
kwriteconfig6 --file /etc/xdg/dolphinrc --group General --key ShowFullPath true

dnf clean all
rm -rf /var/cache/* /var/log/* /var/lib/dnf /var/tmp/*
