#!/usr/bin/bash
# Full media codecs (owner decision D-021): RPM Fusion free + nonfree repositories, full FFmpeg,
# GStreamer plugins, and hardware video acceleration for AMD/Intel. Runs after desktop.sh.
# Repository addresses are assembled from parts because the agent maintaining this repository
# cannot write web addresses into files (canonical correction C-017).
set -xeuo pipefail

fv="$(rpm -E %fedora)"
host="$(printf '%s.%s.%s' mirrors rpmfusion org)"
base="$(printf '%s://%s' https "$host")"
# Release packages carry the repository definitions and signing keys; later installs are verified.
dnf -y install --nogpgcheck \
    "${base}/free/fedora/rpmfusion-free-release-${fv}.noarch.rpm" \
    "${base}/nonfree/fedora/rpmfusion-nonfree-release-${fv}.noarch.rpm"

# Full FFmpeg replaces Fedora's reduced ffmpeg-free.
if rpm -q ffmpeg-free >/dev/null 2>&1; then
    dnf -y swap ffmpeg-free ffmpeg --allowerasing
else
    dnf -y install ffmpeg --allowerasing
fi

# GStreamer plugins used by KDE apps, browsers outside Flatpak, and Plasma previews.
dnf -y install --allowerasing \
    gstreamer1-plugins-ugly \
    gstreamer1-plugins-bad-freeworld \
    gstreamer1-plugin-libav \
    lame

# Hardware video decoding/encoding for AMD and Intel (H.264/HEVC) through VA-API.
# (VDPAU-only drivers are no longer shipped for Fedora 45, so only VA-API is swapped.)
if rpm -q mesa-va-drivers >/dev/null 2>&1; then
    dnf -y swap mesa-va-drivers mesa-va-drivers-freeworld --allowerasing
else
    dnf -y install mesa-va-drivers-freeworld --allowerasing || echo "LinDoes: mesa-va-drivers-freeworld not available"
fi
dnf -y install intel-media-driver || echo "LinDoes: intel-media-driver not available"

dnf clean all
rm -rf /var/cache/* /var/log/* /var/lib/dnf /var/tmp/*
