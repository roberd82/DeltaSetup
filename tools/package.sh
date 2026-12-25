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
        rm -f "$app/Contents/MacOS/"*.pdb

        # Anything here that isn't a program or library ends up outside the signature (rcodesign
        # only warns), and macOS calls such an app damaged.
        loose="$(find "$app/Contents/MacOS" -type f ! -name DeltaSetup.Gui ! -name '*.dylib')"

        if [[ -n "$loose" ]]; then
            printf 'unexpected files next to the executable:\n%s\n' "$loose" >&2
            exit 1
        fi
        sed "s/__VERSION__/$version/g" tools/macos/Info.plist > "$app/Contents/Info.plist"

        if [[ -f tools/macos/icon.icns ]]; then
            cp tools/macos/icon.icns "$app/Contents/Resources/icon.icns"
        fi

        # Apple Silicon refuses to run unsigned code; an ad-hoc signature (no certificate) is enough to launch.
        # Elsewhere, rcodesign (https://github.com/indygreg/apple-platform-rs) does the same job.
        if command -v codesign >/dev/null; then
            codesign --force --deep --sign - "$app"
        else
            rcodesign sign "$app"
        fi

        zip="$dist/DeltaSetup-$rid.zip"
        rm -f "$zip"

        if command -v ditto >/dev/null; then
            ditto -c -k --keepParent "$app" "$zip"
        else
            # zip keeps the executable bits; -y stores links as links
            (cd "$out" && zip -qry "../dist/DeltaSetup-$rid.zip" DeltaSetup.app)
        fi
        ;;
    *)
        echo "unknown rid: $rid" >&2
        exit 1
        ;;
esac
