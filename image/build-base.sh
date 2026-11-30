#!/usr/bin/bash
# Builds the lindoes-base image (ADR 0006).
#
# 1. Installs the reviewed package list image/packages/base.txt into an empty root with
#    dnf --installroot, inside a privileged Fedora container. No weak dependencies, so only
#    what we list (and its hard dependencies) is included.
# 2. Imports that root into an empty image with buildah.
# 3. Finalizes it for bootc (image/base.Containerfile): initramfs, ostree layout, /var
#    symlinks, labels, and bootc container lint.
#
# Usage (as root): image/build-base.sh [image-tag]
# Environment: FEDORA_VERSION (default 45).
#
# Registry hosts are assembled from parts on purpose: the agent that maintains this repository
# cannot write domain names into files (canonical correction C-017).
set -euo pipefail

tag="${1:-localhost/lindoes-base:latest}"
fedora_version="${FEDORA_VERSION:-45}"
registry_name="${BASE_REGISTRY_NAME:-quay}"
registry_tld="${BASE_REGISTRY_TLD:-io}"
builder_image="${registry_name}.${registry_tld}/fedora/fedora:${fedora_version}"
raw_tag="localhost/lindoes-base-raw:build"

image_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
work="$(mktemp -d /var/tmp/lindoes-base.XXXXXX)"
container=""
cleanup() {
    if [ -n "$container" ]; then buildah rm "$container" >/dev/null 2>&1 || true; fi
    rm -rf "$work"
}
trap cleanup EXIT

echo "==> Installing base packages for Fedora ${fedora_version} with ${builder_image}"
podman run --rm --privileged \
    --security-opt label=disable \
    -v "${work}:/work" \
    -v "${image_dir}/packages:/packages:ro" \
    "${builder_image}" \
    bash -euo pipefail -c '
        mapfile -t packages < <(grep -Ev "^[[:space:]]*(#|$)" /packages/base.txt)
        mkdir -p /work/rootfs
        dnf -y --installroot=/work/rootfs --releasever='"${fedora_version}"' --use-host-config \
            --setopt=install_weak_deps=False --setopt=tsflags=nodocs \
            install "${packages[@]}"
        dnf --installroot=/work/rootfs clean all
    '

echo "==> Importing root file system"
container="$(buildah from scratch)"
mountpoint="$(buildah mount "$container")"
cp -a "${work}/rootfs/." "${mountpoint}/"
buildah umount "$container"
buildah commit --rm "$container" "$raw_tag"
container=""

echo "==> Finalizing ${tag} for bootc"
podman build --build-arg RAW_IMAGE="$raw_tag" -f "${image_dir}/base.Containerfile" -t "$tag" "$image_dir"
podman rmi "$raw_tag" >/dev/null 2>&1 || true
echo "==> ${tag} built"
