#!/usr/bin/bash
# Image size report (Issue #62). Runs inside lindoes-desktop and prints Markdown.
# Read-only. No pipefail: `sort | head` may close pipes early on purpose.
set -u

echo "### OS image size report"
echo
echo "- Packages: $(rpm -qa | wc -l)"
rpm -qa --qf '%{SIZE}\n' | awk '{s+=$1} END {printf "- Installed package size: %.0f MB\n", s/1048576}'
du -sxm /usr 2>/dev/null | awk '{printf "- /usr on disk: %s MB\n", $1}'
echo
echo "Largest 40 packages (MB):"
echo
echo '~~~'
rpm -qa --qf '%{SIZE} %{NAME}\n' | sort -rn | head -n 40 | awk '{printf "%8.1f  %s\n", $1/1048576, $2}'
echo '~~~'
echo
echo "Database servers and what requires them:"
echo
echo '~~~'
found=0
for p in mariadb-server mariadb mysql-server postgresql-server; do
    if rpm -q "$p" >/dev/null 2>&1; then
        found=1
        echo "$p is installed. Required by:"
        rpm -q --whatrequires "$p" 2>/dev/null | sed 's/^/  /'
        rpm -q --provides "$p" 2>/dev/null | awk '{print $1}' | sort -u | while read -r cap; do
            rpm -q --whatrequires "$cap" 2>/dev/null | grep -v 'no package requires' | sed "s/^/  via $cap: /"
        done
        rpm -q --whatrecommends "$p" 2>/dev/null | grep -v 'no package' | sed 's/^/  recommended by: /'
    fi
done
[ "$found" = 1 ] || echo "No database server installed."
echo '~~~'
echo
echo "KDE PIM / Akonadi packages:"
echo
echo '~~~'
rpm -qa --qf '%{SIZE} %{NAME}\n' | grep -iE 'akonadi|kmail|kontact|korganizer|kaddressbook|akregator|kalendar|merkuro|kdepim|mariadb|mysql' | sort -rn | awk '{printf "%8.1f  %s\n", $1/1048576, $2}'
echo '~~~'
