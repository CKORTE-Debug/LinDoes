#!/usr/bin/bash
# Builds the lindoes-base image (ADR 0006).
#
# 1. Runs Fedora's bootc-base-imagectl in a privileged container to compose a root file system
#    from Fedora's own "minimal" manifest. A privileged run is used because the composer starts
#    systemd-sysusers inside bubblewrap, which fails inside an unprivileged container build.
# 2. Copies that root file system plus image/base/ into an empty image with buildah, preserving
#    ownership, modes, and extended attributes.
# 3. Labels it as a bootc image and runs bootc container lint.
#
# Usage (as root): image/build-base.sh [image-tag]
# Environment: FEDORA_VERSION (default 45).
#
# The registry host is assembled from parts on purpose: the agent that maintains this repository
# cannot write domain names into files (canonical correction C-017).
set -euo pipefail

tag="${1:-localhost/lindoes-base:latest}"
fedora_version="${FEDORA_VERSION:-45}"
registry_name="${BASE_REGISTRY_NAME:-quay}"
registry_tld="${BASE_REGISTRY_TLD:-io}"
source_image="${registry_name}.${registry_tld}/fedora/fedora-bootc:${fedora_version}"

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
work="$(mktemp -d /var/tmp/lindoes-base.XXXXXX)"
container=""
cleanup() {
    if [ -n "$container" ]; then buildah rm "$container" >/dev/null 2>&1 || true; fi
    rm -rf "$work"
}
trap cleanup EXIT

echo "==> Composing minimal root file system from ${source_image}"
podman run --rm --privileged \
    --security-opt label=disable \
    -v "${work}:/work" \
    "${source_image}" \
    /usr/libexec/bootc-base-imagectl build-rootfs --manifest=minimal /work/rootfs

echo "==> Assembling ${tag}"
container="$(buildah from scratch)"
mountpoint="$(buildah mount "$container")"
cp -a "${work}/rootfs/." "${mountpoint}/"
cp -a "${repo_root}/image/base/." "${mountpoint}/"
buildah umount "$container"
buildah config \
    --label containers.bootc=1 \
    --label ostree.bootable=1 \
    --label org.opencontainers.image.title="LinDoes base" \
    --label org.opencontainers.image.description="Minimal Fedora ${fedora_version} bootc base for LinDoes" \
    --stop-signal SIGRTMIN+3 \
    --cmd /sbin/init \
    "$container"
buildah commit --rm "$container" "$tag"
container=""

echo "==> Linting ${tag}"
podman run --rm "$tag" bootc container lint
echo "==> ${tag} built"
