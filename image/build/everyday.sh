#!/usr/bin/bash
# Everyday desktop services (M4.3, docs/design/os-desktop-experience.md):
# input methods (Japanese and other CJK), fonts, printing, Bluetooth, power profiles.
# Runs after codecs.sh. Required capabilities are verified by image/ci/check-desktop.sh,
# so package-name differences between Fedora releases fail CI instead of shipping silently.
set -xeuo pipefail

# Required: these names are stable across current Fedora releases.
dnf -y install \
    fcitx5 fcitx5-mozc fcitx5-qt fcitx5-gtk fcitx5-configtool \
    google-noto-sans-cjk-fonts google-noto-color-emoji-fonts \
    cups cups-filters \
    bluez \
    power-profiles-daemon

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
systemctl enable power-profiles-daemon.service

# Input method: Fcitx 5 is the Plasma Wayland virtual keyboard / input method by default.
# Users switch layouts or engines in System Settings; nothing is forced on non-CJK users
# beyond the background service (keyboard layouts stay as chosen).
kwriteconfig6 --file /etc/xdg/kwinrc --group Wayland --key InputMethod /usr/share/applications/org.fcitx.Fcitx5.desktop

# Default UI font: Inter when available, Noto otherwise (docs/design/visual-identity.md).
if fc-list | grep -qi 'Inter'; then
    ui_font='Inter,10,-1,5,400,0,0,0,0,0,0,0,0,0,0,1'
else
    ui_font='Noto Sans,10,-1,5,400,0,0,0,0,0,0,0,0,0,0,1'
fi
kwriteconfig6 --file /etc/xdg/kdeglobals --group General --key font "$ui_font"
kwriteconfig6 --file /etc/xdg/kdeglobals --group General --key menuFont "$ui_font"
kwriteconfig6 --file /etc/xdg/kdeglobals --group General --key toolBarFont "$ui_font"

# Windows-friendly file manager default: show file extensions is Dolphin's default; also
# show the full path in the location bar for clarity.
kwriteconfig6 --file /etc/xdg/dolphinrc --group General --key ShowFullPath true

dnf clean all
rm -rf /var/cache/* /var/log/* /var/lib/dnf /var/tmp/*
