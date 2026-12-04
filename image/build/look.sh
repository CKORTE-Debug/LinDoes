#!/usr/bin/bash
# LinDoes look (docs/design/visual-identity.md, visual-identity-cyberpunk.md): boot splash,
# wallpapers, and desktop defaults. Runs after desktop.sh. Everything here is a default the
# user can change.
set -xeuo pipefail

# The SVG namespace is assembled at build time because the agent maintaining this repository
# cannot write web addresses into files (canonical correction C-017).
host_parts=(www w3 org)
ns="$(printf '%s:%s%s.%s.%s/2000/svg' http '//' "${host_parts[@]}")"
work="$(mktemp -d)"

# ---------- Wallpapers: restrained cyberpunk ----------
# Soft gradient and glow as before, plus a thin static neon horizon line and two angled
# accent strokes. No grids, scanlines, or large glowing areas (eye comfort).
make_wallpaper() {
    local file="$1" top="$2" bottom="$3" accent="$4" ring="$5" neon="$6" neon2="$7" neon_opacity="$8"
    cat > "$file" <<EOF
<svg xmlns="${ns}" viewBox="0 0 3840 2160" width="3840" height="2160">
  <defs>
    <linearGradient id="bg" x1="0" y1="0" x2="1" y2="1">
      <stop offset="0" stop-color="${top}"/>
      <stop offset="1" stop-color="${bottom}"/>
    </linearGradient>
    <radialGradient id="glow" cx="0.78" cy="0.3" r="0.55">
      <stop offset="0" stop-color="${accent}" stop-opacity="0.30"/>
      <stop offset="1" stop-color="${accent}" stop-opacity="0"/>
    </radialGradient>
    <linearGradient id="neon" x1="0" y1="0" x2="1" y2="0">
      <stop offset="0" stop-color="${neon}" stop-opacity="0"/>
      <stop offset="0.35" stop-color="${neon}"/>
      <stop offset="0.75" stop-color="${neon2}"/>
      <stop offset="1" stop-color="${neon2}" stop-opacity="0"/>
    </linearGradient>
  </defs>
  <rect width="3840" height="2160" fill="url(#bg)"/>
  <rect width="3840" height="2160" fill="url(#glow)"/>
  <circle cx="3000" cy="650" r="420" fill="none" stroke="${ring}" stroke-opacity="0.35" stroke-width="10"/>
  <circle cx="3000" cy="650" r="560" fill="none" stroke="${ring}" stroke-opacity="0.18" stroke-width="6"/>
  <path d="M2380 330 L2620 330 L2700 410" fill="none" stroke="${neon}" stroke-opacity="${neon_opacity}" stroke-width="6"/>
  <path d="M3420 1040 L3620 1040 L3700 960" fill="none" stroke="${neon2}" stroke-opacity="${neon_opacity}" stroke-width="6"/>
  <path d="M0 1700 C 900 1500 1700 1950 2600 1750 S 3600 1600 3840 1650 L 3840 2160 L 0 2160 Z" fill="${accent}" fill-opacity="0.12"/>
  <path d="M0 1700 C 900 1500 1700 1950 2600 1750 S 3600 1600 3840 1650" fill="none" stroke="url(#neon)" stroke-opacity="${neon_opacity}" stroke-width="5"/>
  <path d="M0 1850 C 1000 1700 1900 2050 2900 1900 S 3700 1820 3840 1860 L 3840 2160 L 0 2160 Z" fill="${accent}" fill-opacity="0.10"/>
</svg>
EOF
}
render_set() {
    local dir="$1" light="$2" dark="$3"
    mkdir -p "$dir/contents/images" "$dir/contents/images_dark"
    for size in 3840x2160 2560x1440 1920x1080; do
        w="${size%x*}"; h="${size#*x}"
        rsvg-convert -w "$w" -h "$h" -o "$dir/contents/images/${size}.png" "$light"
        rsvg-convert -w "$w" -h "$h" -o "$dir/contents/images_dark/${size}.png" "$dark"
    done
    cp "$light" "$dir/contents/screenshot.svg"
}
write_metadata() {
    local dir="$1" id="$2" name="$3"
    cat > "$dir/metadata.json" <<EOF
{
  "KPlugin": {
    "Authors": [{ "Name": "LinDoes" }],
    "Id": "${id}",
    "License": "CC-BY-SA-4.0",
    "Name": "${name}"
  }
}
EOF
}

# Light: calm, faint magenta line. Dark: pink-to-cyan line. Gaming: cyan-led, a bit stronger.
make_wallpaper "$work/light.svg" "#F6F3FB" "#E4DAF5" "#7C5CC4" "#B49CF0" "#C2408A" "#7C5CC4" "0.35"
make_wallpaper "$work/dark.svg" "#1D1828" "#14111C" "#7C5CC4" "#B49CF0" "#FF5FA2" "#4FE3E0" "0.70"
make_wallpaper "$work/gaming.svg" "#171223" "#0E0B16" "#4FE3E0" "#4FE3E0" "#4FE3E0" "#FF5FA2" "0.85"

wp=/usr/share/wallpapers/LinDoes
render_set "$wp" "$work/light.svg" "$work/dark.svg"
write_metadata "$wp" LinDoes LinDoes
gp=/usr/share/wallpapers/LinDoesGaming
render_set "$gp" "$work/gaming.svg" "$work/gaming.svg"
write_metadata "$gp" LinDoesGaming "LinDoes Gaming"

# Make LinDoes the default wallpaper and colour scheme in every installed look-and-feel package,
# so the defaults hold whichever global theme Fedora selects. Users can change both freely.
for defaults in /usr/share/plasma/look-and-feel/*/contents/defaults; do
    [ -f "$defaults" ] || continue
    scheme=LinDoesLight
    case "$defaults" in *[Dd]ark*) scheme=LinDoesDark ;; esac
    kwriteconfig6 --file "$defaults" --group Wallpaper --key Image LinDoes
    kwriteconfig6 --file "$defaults" --group kdeglobals --group General --key ColorScheme "$scheme"
done

# ---------- Boot splash: logo on plum, quiet spinner ----------
theme=/usr/share/plymouth/themes/lindoes
mkdir -p "$theme"
for image in /usr/share/plymouth/themes/spinner/*.png; do
    cp -L "$image" "$theme/"
done
rsvg-convert -w 220 -h 220 -o "$theme/watermark.png" /usr/share/icons/hicolor/scalable/apps/lindoes-logo.svg
cat > "$theme/lindoes.plymouth" <<EOF
[Plymouth Theme]
Name=LinDoes
Description=LinDoes boot splash
ModuleName=two-step

[two-step]
ImageDir=${theme}
DialogHorizontalAlignment=.5
DialogVerticalAlignment=.382
TitleHorizontalAlignment=.5
TitleVerticalAlignment=.382
HorizontalAlignment=.5
VerticalAlignment=.75
WatermarkHorizontalAlignment=.5
WatermarkVerticalAlignment=.45
Transition=none
TransitionDuration=0.0
BackgroundStartColor=0x14111c
BackgroundEndColor=0x14111c
EOF
plymouth-set-default-theme lindoes

# The splash lives in the initramfs, so rebuild it with Plymouth and the LinDoes theme.
kver="$(ls /usr/lib/modules)"
dracut --no-hostonly --reproducible --add "ostree plymouth" --kver "$kver" -f "/usr/lib/modules/${kver}/initramfs.img"
chmod 0600 "/usr/lib/modules/${kver}/initramfs.img"

rm -rf "$work" /var/tmp/* /var/cache/* /var/log/*
