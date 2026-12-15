#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."     # always work from the repo root
[[ -f tools/PackPatcher.cs ]] || { echo "tools/PackPatcher.cs not found" >&2; exit 1; }

rid="${1:?usage: tools/build-gui.sh <rid>   e.g. linux-x64}"
version="${VERSION:-0.0.0-dev}"
out="artifacts/$rid"

# MSBuild needs absolute paths with the platform's own style (Git Bash on Windows prints /d/a/...).
root="$(pwd)"
if command -v cygpath >/dev/null 2>&1; then
    root="$(cygpath -m "$root")"
fi

rm -rf "$out"
mkdir -p "$out"

# 1. The patcher for this platform
dotnet publish DeltaPatcherCLI/DeltaPatcher/DeltaPatcherCLI.csproj -c Release -r "$rid" -m:1 -o "$out/patcher"

exe="DeltaPatcherCLI"
if [[ "$rid" == win-* ]]; then
    exe="DeltaPatcherCLI.exe"
fi

# 2. Compress it
dotnet run tools/PackPatcher.cs -- "$out/patcher/$exe" "$out/patcher.br"

# 3. The GUI, with the patcher (and apktool, if given) embedded
args=(-c Release -r "$rid" --self-contained -p:Version="$version" -p:PatcherPackage="$root/$out/patcher.br"
      -p:PublishTrimmed=true -p:DebuggerSupport=false -p:EventSourceSupport=false
      -p:MetadataUpdaterSupport=false)

if [[ -n "${APKTOOL_JAR:-}" ]]; then
    args+=(-p:ApktoolJar="$root/$APKTOOL_JAR")
fi

# macOS gets a normal folder (signed as a whole inside the .app); the rest a single file.
if [[ "$rid" != osx-* ]]; then
    args+=(-p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
           -p:EnableCompressionInSingleFile=true)
fi

dotnet publish DeltaSetup.Gui/DeltaSetup.Gui.csproj "${args[@]}" -o "$out/gui"
