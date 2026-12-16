#!/usr/bin/env bash
set -euo pipefail
shopt -s nullglob

artifacts=$1
output=$2
mkdir -p "$output"
manifest="$output/SHA256SUMS.txt"
: > "$manifest"

version=
for rid in win-x64 win-arm64 osx-x64 osx-arm64 linux-x64 linux-arm64; do
    folder="$artifacts/PitoRealm-$rid"
    extension=zip
    case "$rid" in
        osx-*) folder="$folder-notarized" ;;
        linux-*) extension=tar.gz ;;
    esac

    checksums=("$folder"/*.sha256)
    if (( ${#checksums[@]} != 1 )); then
        echo "Expected exactly one checksum for $rid" >&2
        exit 1
    fi
    checksum=${checksums[0]}
    archive=$(basename "${checksum%.sha256}")
    suffix="-$rid.$extension"
    if [[ $archive != PitoRealm-v*"$suffix" ]]; then
        echo "Unexpected archive for $rid: $archive" >&2
        exit 1
    fi
    asset_version=${archive#PitoRealm-v}
    asset_version=${asset_version%"$suffix"}
    if [[ ! $asset_version =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || [[ -n $version && $asset_version != "$version" ]]; then
        echo "Archive $archive does not match the stable release version" >&2
        exit 1
    fi
    version=$asset_version

    expected=$(cat "$checksum")
    actual=$(cd "$folder" && sha256sum "$archive")
    if [[ $expected != "$actual" ]]; then
        echo "Checksum mismatch for $archive" >&2
        exit 1
    fi
    cp -- "$folder/$archive" "$output/"
    printf '%s\n' "$actual" >> "$manifest"
done
(cd "$output" && sha256sum --check --strict SHA256SUMS.txt)
