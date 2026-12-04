#!/usr/bin/bash
# Content checks for lindoes-desktop. Runs inside the image. Every command is traced.
set -xeuo pipefail
for binary in /usr/bin/bootc /usr/bin/plasmashell /usr/sbin/NetworkManager /usr/bin/flatpak /usr/bin/pipewire /usr/bin/plasma-discover /usr/bin/fwupdmgr /usr/bin/fastfetch /usr/bin/ffmpeg /usr/bin/orca; do
    test -x "$binary" || { echo "CHECK FAILED: missing $binary"; exit 1; }
done
# Protected packages (Issue #62): every user-facing capability's package must be present.
test -s /usr/share/lindoes/protected-packages.txt || { echo "CHECK FAILED: protected package list missing"; exit 1; }
protected_missing=0
while read -r p; do
    case "$p" in ''|'#'*) continue ;; esac
    rpm -q "$p" >/dev/null 2>&1 || { echo "CHECK FAILED: protected package missing: $p"; protected_missing=1; }
done < /usr/share/lindoes/protected-packages.txt
test "$protected_missing" = 0
# Trimmed packages must not be pulled back in by a later layer (that would re-grow the image).
test -f /usr/share/lindoes/trim-removed.txt || { echo "CHECK FAILED: trim record missing"; exit 1; }
returned=0
while read -r p; do
    [ -n "$p" ] || continue
    if rpm -q "$p" >/dev/null 2>&1; then echo "CHECK FAILED: trimmed package reinstalled: $p"; returned=1; fi
done < /usr/share/lindoes/trim-removed.txt
test "$returned" = 0
# fedora-flathub-remote may install its .flatpakrepo under /usr/share or /etc; accept either.
flathub_files="$(find /usr/share/flatpak /etc/flatpak -iname '*flathub*' 2>/dev/null || true)"
echo "flathub remote files: ${flathub_files:-none}"
test -n "$flathub_files" || { echo "CHECK FAILED: no Flathub remote definition"; exit 1; }
systemctl is-enabled lindoes-flathub.service
ls /usr/lib/modules/*/vmlinuz /usr/lib/modules/*/initramfs.img
test "$(systemctl get-default)" = graphical.target
dm="$(basename "$(readlink -f /etc/systemd/system/display-manager.service)")"
echo "display manager: $dm"
test "$dm" = plasmalogin.service
# Identity and look
grep -qx 'NAME="LinDoes"' /usr/lib/os-release || { echo "CHECK FAILED: os-release NAME after desktop install"; exit 1; }
grep -qx 'ID=fedora' /usr/lib/os-release || { echo "CHECK FAILED: os-release ID must stay fedora"; exit 1; }
test -s /usr/share/icons/hicolor/scalable/apps/lindoes-logo.svg
for s in LinDoesLight LinDoesDark LinDoesGaming; do
    test -s "/usr/share/color-schemes/${s}.colors" || { echo "CHECK FAILED: colour scheme ${s}"; exit 1; }
done
# Cyberpunk look: neon focus colours (visual-identity-cyberpunk.md).
grep -q '^DecorationFocus=194,64,138$' /usr/share/color-schemes/LinDoesLight.colors || { echo "CHECK FAILED: Light neon focus"; exit 1; }
grep -q '^DecorationFocus=255,95,162$' /usr/share/color-schemes/LinDoesDark.colors || { echo "CHECK FAILED: Dark neon focus"; exit 1; }
grep -q '^DecorationFocus=79,227,224$' /usr/share/color-schemes/LinDoesGaming.colors || { echo "CHECK FAILED: Gaming cyan focus"; exit 1; }
grep -q 'ColorScheme=LinDoesLight' /etc/xdg/kdeglobals || { echo "CHECK FAILED: default colour scheme"; exit 1; }
test -s /etc/xdg/fastfetch/config.jsonc
test -s /usr/share/lindoes/logo.txt
# Wallpapers and boot splash
for size in 3840x2160 2560x1440 1920x1080; do
    test -s "/usr/share/wallpapers/LinDoes/contents/images/${size}.png" || { echo "CHECK FAILED: light wallpaper ${size}"; exit 1; }
    test -s "/usr/share/wallpapers/LinDoes/contents/images_dark/${size}.png" || { echo "CHECK FAILED: dark wallpaper ${size}"; exit 1; }
    test -s "/usr/share/wallpapers/LinDoesGaming/contents/images/${size}.png" || { echo "CHECK FAILED: gaming wallpaper ${size}"; exit 1; }
done
grep -rl 'Image=LinDoes' /usr/share/plasma/look-and-feel/*/contents/defaults || { echo "CHECK FAILED: wallpaper default not set"; exit 1; }
test "$(plymouth-set-default-theme)" = lindoes || { echo "CHECK FAILED: boot splash theme"; exit 1; }
test -s /usr/share/plymouth/themes/lindoes/watermark.png
lsinitrd "$(ls /usr/lib/modules/*/initramfs.img)" > /tmp/initrd-contents.txt
grep -q 'plymouth/themes/lindoes' /tmp/initrd-contents.txt || { echo "CHECK FAILED: splash theme not in initramfs"; exit 1; }
grep -q rhgb /usr/lib/bootc/kargs.d/10-lindoes.toml
# Full media codecs (D-021). Listings are captured to files first: piping into `grep -q` can
# close the pipe early and, with pipefail, report a false failure (SIGPIPE).
rpm -q rpmfusion-free-release rpmfusion-nonfree-release ffmpeg gstreamer1-plugins-ugly gstreamer1-plugins-bad-freeworld gstreamer1-plugin-libav
! rpm -q ffmpeg-free || { echo "CHECK FAILED: reduced ffmpeg-free still installed"; exit 1; }
ffmpeg -hide_banner -decoders > /tmp/ffmpeg-decoders.txt 2>&1
ffmpeg -hide_banner -encoders > /tmp/ffmpeg-encoders.txt 2>&1
grep -qE '[[:space:]]hevc[[:space:]]' /tmp/ffmpeg-decoders.txt || { echo "CHECK FAILED: no HEVC decoder"; exit 1; }
grep -qE '[[:space:]]h264[[:space:]]' /tmp/ffmpeg-decoders.txt || { echo "CHECK FAILED: no H.264 decoder"; exit 1; }
grep -qE 'libx264' /tmp/ffmpeg-encoders.txt || { echo "CHECK FAILED: no H.264 encoder"; exit 1; }
rpm -q mesa-va-drivers-freeworld || echo "note: mesa-va-drivers-freeworld not installed"
# Everyday services (M4.3 part 3). Capabilities, not package names, are what must exist.
test -x /usr/bin/fcitx5 || { echo "CHECK FAILED: no fcitx5 input method"; exit 1; }
find /usr/lib64/fcitx5 /usr/lib/fcitx5 -iname '*mozc*' 2>/dev/null > /tmp/mozc.txt || true
test -s /tmp/mozc.txt || { echo "CHECK FAILED: no Japanese (Mozc) engine"; exit 1; }
test -s /usr/share/applications/org.fcitx.Fcitx5.desktop || { echo "CHECK FAILED: fcitx5 desktop entry"; exit 1; }
grep -q 'InputMethod=/usr/share/applications/org.fcitx.Fcitx5.desktop' /etc/xdg/kwinrc || { echo "CHECK FAILED: Wayland input method default"; exit 1; }
fc-list > /tmp/fonts.txt
grep -qi 'Noto Sans CJK JP' /tmp/fonts.txt || { echo "CHECK FAILED: no Japanese font"; exit 1; }
grep -qi 'Noto Color Emoji' /tmp/fonts.txt || { echo "CHECK FAILED: no emoji font"; exit 1; }
grep -qi 'Inter' /tmp/fonts.txt || echo "note: Inter font not available; Noto Sans used as UI font"
grep -q '^font=' /etc/xdg/kdeglobals || { echo "CHECK FAILED: default UI font"; exit 1; }
locale -a > /tmp/locales.txt
grep -qi '^ja_JP' /tmp/locales.txt || { echo "CHECK FAILED: Japanese locale missing"; exit 1; }
grep -qi '^de_DE' /tmp/locales.txt || { echo "CHECK FAILED: international locales missing"; exit 1; }
test -x /usr/sbin/cupsd || { echo "CHECK FAILED: no CUPS printing"; exit 1; }
systemctl is-enabled cups.socket
find /usr/lib64/qt6/plugins /usr/share/applications -iname '*printer*' 2>/dev/null > /tmp/printer-ui.txt || true
test -s /tmp/printer-ui.txt || { echo "CHECK FAILED: no printer settings in System Settings"; exit 1; }
test -x /usr/libexec/bluetooth/bluetoothd || test -x /usr/lib/bluetooth/bluetoothd || { echo "CHECK FAILED: no bluetoothd"; exit 1; }
systemctl is-enabled bluetooth.service
find /usr/lib64/qt6/plugins /usr/share/plasma -iname '*bluetooth*' 2>/dev/null > /tmp/bt-ui.txt || true
test -s /tmp/bt-ui.txt || { echo "CHECK FAILED: no Bluetooth applet"; exit 1; }
# Power profiles via Fedora's TuneD provider (tuned-ppd offers the standard power-profiles API).
systemctl is-enabled tuned.service
systemctl is-enabled tuned-ppd.service
# Health checks and boot metadata
test -x /etc/greenboot/check/required.d/40-lindoes-desktop.sh
test -x /etc/greenboot/check/wanted.d/50-lindoes-network.sh
ls /usr/lib/systemd/system | grep -i greenboot
ls -R /usr/lib/bootupd/updates | head -n 20
echo "packages: $(rpm -qa | wc -l)"
echo "lindoes-desktop checks passed"
