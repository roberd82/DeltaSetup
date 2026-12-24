#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."     # always work from the repo root

rid="${1:?usage: tools/package.sh <rid>}"
out="artifacts/$rid"
dist="artifacts/dist"
mkdir -p "$dist"

case "$rid" in
    win-*)
        cp "$out/gui/DeltaSetup.Gui.exe" "$dist/DeltaSetup-$rid.exe"
        ;;
    linux-*)
        # A tarball keeps the executable bit, which a plain download would lose.
        cp "$out/gui/DeltaSetup.Gui" "$out/DeltaSetup"
        tar -czf "$dist/DeltaSetup-$rid.tar.gz" -C "$out" DeltaSetup
        ;;
    osx-*)
        version="$(dotnet msbuild DeltaSetup.Gui/DeltaSetup.Gui.csproj -getProperty:Version)"
        app="$out/DeltaSetup.app"
        rm -rf "$app"
        mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
        cp -R "$out/gui/." "$app/Contents/MacOS/"
        sed "s/__VERSION__/$version/g" tools/macos/Info.plist > "$app/Contents/Info.plist"

        if [[ -f tools/macos/icon.icns ]]; then
            cp tools/macos/icon.icns "$app/Contents/Resources/icon.icns"
        fi

        # Apple Silicon refuses to run unsigned code; an ad-hoc signature (no certificate) is enough to launch.
        codesign --force --deep --sign - "$app"
        ditto -c -k --keepParent "$app" "$dist/DeltaSetup-$rid.zip"
        ;;
    *)
        echo "unknown rid: $rid" >&2
        exit 1
        ;;
esac
