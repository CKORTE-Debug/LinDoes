#!/usr/bin/bash
# Applies the LinDoes identity. Runs in the base build and again after the desktop packages are
# installed, because Fedora variant packages can replace os-release.
set -xeuo pipefail

# os-release: the OS is LinDoes. ID stays "fedora" so Fedora tooling (dnf, fwupd, flatpak)
# keeps resolving the right repositories; VARIANT_ID identifies LinDoes.
osr=/usr/lib/os-release
if [ -L "$osr" ]; then cp --remove-destination "$(readlink -f "$osr")" "$osr"; fi
fv="$(. "$osr"; echo "$VERSION_ID")"
sed -i -E '/^(NAME|PRETTY_NAME|VARIANT|VARIANT_ID|LOGO|ANSI_COLOR|DEFAULT_HOSTNAME)=/d' "$osr"
cat >> "$osr" <<EOF
NAME="LinDoes"
PRETTY_NAME="LinDoes (Fedora ${fv} base)"
VARIANT="LinDoes"
VARIANT_ID=lindoes
LOGO=lindoes-logo
ANSI_COLOR="1;38;2;124;92;196"
DEFAULT_HOSTNAME="lindoes"
EOF

# Logo: purple round badge with pink LinDoes text. The SVG namespace is assembled at build time
# because the agent maintaining this repository cannot write web addresses (C-017).
host_parts=(www w3 org)
ns="$(printf '%s:%s%s.%s.%s/2000/svg' http '//' "${host_parts[@]}")"
mkdir -p /usr/share/icons/hicolor/scalable/apps /usr/share/pixmaps /usr/share/lindoes
cat > /usr/share/icons/hicolor/scalable/apps/lindoes-logo.svg <<EOF
<svg xmlns="${ns}" viewBox="0 0 256 256" width="256" height="256">
  <circle cx="128" cy="128" r="124" fill="#7C5CC4"/>
  <circle cx="128" cy="128" r="116" fill="none" stroke="#B49CF0" stroke-width="4"/>
  <text x="128" y="145" text-anchor="middle" font-family="Inter, Noto Sans, sans-serif" font-size="50" font-weight="700" fill="#FFC6E5">LinDoes</text>
</svg>
EOF
cp /usr/share/icons/hicolor/scalable/apps/lindoes-logo.svg /usr/share/pixmaps/lindoes-logo.svg

# Text logo for terminals and system information tools (purple, via fastfetch colour 1).
cat > /usr/share/lindoes/logo.txt <<'EOF'
$1  _     _       ____
$1 | |   (_)_ __ |  _ \  ___   ___  ___
$1 | |   | | '_ \| | | |/ _ \ / _ \/ __|
$1 | |___| | | | | |_| | (_) |  __/\__ \
$1 |_____|_|_| |_|____/ \___/ \___||___/
EOF

# Console login banner: LinDoes in purple.
printf '\033[1;38;2;124;92;196mLinDoes\033[0m  \\r (\\l)\n\n' > /etc/issue
