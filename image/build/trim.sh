#!/usr/bin/bash
# Image trim (Issue #62), based on the CI size report on PR #63.
#
# Safety model (after the first attempt cascaded into removing Plasma):
# - Packages are removed with `rpm -e`, never `dnf remove`. rpm never removes dependents and
#   never auto-removes "unneeded" dependencies, so nothing outside the named list can go.
# - Each group is first checked with `rpm -e --test`. If anything still requires a package in
#   the group, the whole group is kept and the requirers are logged.
# - Only runtime/daemon packages are listed. Shared libraries (for example ibus-libs) are
#   never removed, because other applications link against them.
# - Afterwards the script verifies that only listed packages disappeared and that no protected
#   package (image/packages/protected.txt) that was installed before the trim is gone.
#
# This runs in the same layer as desktop.sh, BEFORE codecs.sh and everyday.sh. Protected
# packages installed by those later layers (fcitx5, fcitx5-mozc, CJK fonts, ...) do not exist
# yet here, so they cannot be checked here. The complete protected list is enforced on the
# finished image by image/ci/check-desktop.sh.
set -xeuo pipefail

protected=/tmp/lindoes-protected.txt
test -s "$protected"

# group-name|packages. Libraries are deliberately absent.
groups=(
    "kde-pim-storage|akonadi-server akonadi-server-mysql mariadb-server mariadb-server-utils mariadb-backup mariadb-gssapi-server mariadb-cracklib-password-check mariadb mariadb-client-utils mariadb-errmsg"
    "ibus-runtime|ibus ibus-panel ibus-setup ibus-gtk3 ibus-gtk4 python3-ibus"
    "stock-wallpapers|plasma-workspace-wallpapers"
)

allowed="$(mktemp)"
rpm -qa --qf '%{NAME}\n' | sort > /tmp/lindoes-before.txt

for entry in "${groups[@]}"; do
    name="${entry%%|*}"
    installed=()
    for p in ${entry#*|}; do
        if rpm -q "$p" >/dev/null 2>&1; then installed+=("$p"); fi
    done
    if [ "${#installed[@]}" -eq 0 ]; then
        echo "LinDoes trim: group ${name}: nothing installed"
        continue
    fi
    for p in "${installed[@]}"; do
        if grep -qx "$p" "$protected"; then
            echo "LinDoes trim: ${p} is protected but listed for removal"; exit 1
        fi
    done
    if rpm -e --test "${installed[@]}" > /tmp/lindoes-test.txt 2>&1; then
        rpm -e "${installed[@]}"
        printf '%s\n' "${installed[@]}" >> "$allowed"
        echo "LinDoes trim: group ${name}: removed ${installed[*]}"
    else
        echo "LinDoes trim: group ${name}: KEPT, still required:"
        sed 's/^/    /' /tmp/lindoes-test.txt
    fi
done

rpm -qa --qf '%{NAME}\n' | sort > /tmp/lindoes-after.txt
comm -23 /tmp/lindoes-before.txt /tmp/lindoes-after.txt > /tmp/lindoes-removed.txt
echo "LinDoes trim removed $(wc -l < /tmp/lindoes-removed.txt) packages:"
sed 's/^/  - /' /tmp/lindoes-removed.txt

# 1. Nothing outside the listed groups may have been removed.
sort -u "$allowed" > /tmp/lindoes-allowed.txt
unexpected="$(comm -23 /tmp/lindoes-removed.txt /tmp/lindoes-allowed.txt)"
if [ -n "$unexpected" ]; then
    echo "LinDoes trim: unexpected removals:"; echo "$unexpected"; exit 1
fi

# 2. No protected package that existed before the trim may be gone.
#    Protected packages added by later layers are reported, not failed, here.
missing=0
while read -r p; do
    case "$p" in ''|'#'*) continue ;; esac
    if grep -qx "$p" /tmp/lindoes-before.txt; then
        if ! rpm -q "$p" >/dev/null 2>&1; then
            echo "LinDoes trim: protected package removed: $p"; missing=1
        fi
    else
        echo "LinDoes trim: protected package ${p} not installed yet (later layer); checked on the final image"
    fi
done < "$protected"
[ "$missing" = 0 ]

# 3. Core binaries that the desktop layer itself provides.
#    fcitx5 comes from everyday.sh and is checked by check-desktop.sh.
for binary in /usr/bin/plasmashell /usr/bin/plasma-discover /usr/bin/flatpak /usr/bin/orca; do
    test -x "$binary" || { echo "LinDoes trim: missing $binary"; exit 1; }
done

# Record for the size report and later audits.
mkdir -p /usr/share/lindoes
cp /tmp/lindoes-removed.txt /usr/share/lindoes/trim-removed.txt
cp "$protected" /usr/share/lindoes/protected-packages.txt
rm -f "$allowed" /tmp/lindoes-*.txt

dnf clean all
rm -rf /var/cache/* /var/log/* /var/lib/dnf /var/tmp/*
