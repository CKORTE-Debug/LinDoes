#!/usr/bin/bash
# Builds the LinDoes desktop layer inside the container build. Runs once per image build.
set -xeuo pipefail

mapfile -t packages < <(grep -Ev '^[[:space:]]*(#|$)' /tmp/lindoes/packages/desktop.txt)
dnf -y install "${packages[@]}"

# The KDE group sets the display manager (Plasma Login Manager); fail loudly if it did not.
test -L /etc/systemd/system/display-manager.service
systemctl enable NetworkManager.service
systemctl enable lindoes-flathub.service
systemctl enable lindoes-boot-report.service
systemctl enable lindoes-update-test.service
# Visual verification (test VMs only; inert without lindoes.bootreport=1 and the CI visual disk).
systemctl enable lindoes-visual-prepare.service
systemctl enable lindoes-visual-report.service
systemctl set-default graphical.target

# Health check, helper, and test scripts must be executable.
chmod 0755 /etc/greenboot/check/required.d/40-lindoes-desktop.sh /etc/greenboot/check/wanted.d/50-lindoes-network.sh
chmod 0755 /usr/libexec/lindoes/boot-report /usr/libexec/lindoes/enable-flathub /usr/libexec/lindoes/update-test /usr/libexec/lindoes/visual-test

# Identity again: desktop packages may have replaced os-release.
bash /tmp/lindoes/build/branding.sh

# LinDoes colour schemes (docs/design/visual-identity.md, visual-identity-cyberpunk.md).
# Generated so Light, Dark, and Gaming stay in sync.
# Arguments: file, display name, window, view, header, border, accent, hover, text, secondary,
#            positive, neutral, negative, text-on-accent, neon focus. Colours are R,G,B.
# The neon colour drives DecorationFocus, which Breeze uses for the focus ring and the active
# input outline: this is the "neon only on the focused item" rule of the cyberpunk look.
scheme() {
    local file="$1" name="$2" win="$3" view="$4" head="$5" alt="$6" acc="$7" hov="$8" txt="$9"
    local sub="${10}" pos="${11}" neu="${12}" neg="${13}" onacc="${14}" neon="${15}"
    {
        for group in Window View Button Header Tooltip Complementary Selection; do
            local bg="$win" fg="$txt" inact="$sub"
            case "$group" in
                View|Button|Tooltip) bg="$view" ;;
                Header|Complementary) bg="$head" ;;
                Selection) bg="$acc"; fg="$onacc"; inact="$onacc" ;;
            esac
            printf '[Colors:%s]\n' "$group"
            printf 'BackgroundNormal=%s\nBackgroundAlternate=%s\n' "$bg" "$alt"
            printf 'ForegroundNormal=%s\nForegroundInactive=%s\nForegroundActive=%s\n' "$fg" "$inact" "$acc"
            printf 'ForegroundLink=%s\nForegroundVisited=%s\n' "$acc" "$hov"
            printf 'ForegroundPositive=%s\nForegroundNeutral=%s\nForegroundNegative=%s\n' "$pos" "$neu" "$neg"
            printf 'DecorationFocus=%s\nDecorationHover=%s\n\n' "$neon" "$hov"
        done
        printf '[General]\nColorScheme=%s\nName=%s\nshadeSortColumn=true\n\n' "$(basename "$file" .colors)" "$name"
        printf '[KDE]\ncontrast=4\n\n'
        printf '[WM]\nactiveBackground=%s\nactiveForeground=%s\ninactiveBackground=%s\ninactiveForeground=%s\nactiveBlend=%s\n' "$head" "$txt" "$win" "$sub" "$neon"
    } > "$file"
}
mkdir -p /usr/share/color-schemes
# Light: calm; neon magenta only as the thin focus accent.
scheme /usr/share/color-schemes/LinDoesLight.colors "LinDoes Light" \
    246,243,251 255,255,255 236,230,246 241,236,249 124,92,196 106,75,176 31,26,43 \
    94,86,110 46,139,87 183,121,31 192,57,43 255,255,255 194,64,138
# Dark: plum night with pink neon focus.
scheme /usr/share/color-schemes/LinDoesDark.colors "LinDoes Dark" \
    20,17,28 29,24,40 35,28,49 44,38,57 180,156,240 200,182,246 236,232,244 \
    167,159,182 111,207,151 242,194,107 229,115,104 20,17,28 255,95,162
# Gaming: deepest background, cyan second accent and focus.
scheme /usr/share/color-schemes/LinDoesGaming.colors "LinDoes Gaming" \
    14,11,22 23,18,35 30,22,48 38,30,58 79,227,224 140,238,236 241,236,250 \
    180,170,203 111,207,151 242,194,107 255,95,162 14,11,22 79,227,224

# Defaults only: users can change everything; their own settings always win.
kwriteconfig6 --file /etc/xdg/kdeglobals --group General --key ColorScheme LinDoesLight
kwriteconfig6 --file /etc/xdg/kdeglobals --group General --key AccentColor 124,92,196

# Terminal system-information logo in LinDoes purple.
mkdir -p /etc/xdg/fastfetch
cat > /etc/xdg/fastfetch/config.jsonc <<'EOF'
{
  "logo": {
    "source": "/usr/share/lindoes/logo.txt",
    "color": { "1": "38;2;180;156;240" }
  },
  "display": { "color": { "keys": "38;2;180;156;240" } }
}
EOF

dnf clean all
rm -rf /tmp/lindoes /var/cache/* /var/log/* /var/lib/dnf
