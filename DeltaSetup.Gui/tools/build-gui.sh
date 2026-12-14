#!/usr/bin/env bash
set -euo pipefail

rid="${1:?usage: tools/build-gui.sh <rid>   e.g. linux-x64}"
out="artifacts/$rid"

# 1. Publish the patcher for this platform
dotnet publish DeltaPatcherCLI/DeltaPatcher/DeltaPatcherCLI.csproj -c Release -r "$rid" -m:1 -o "$out/patcher"

exe="DeltaPatcherCLI"
if [[ "$rid" == win-* ]]; then
    exe="DeltaPatcherCLI.exe"
fi

# 2. Compress it
dotnet run tools/PackPatcher.cs -- "$out/patcher/$exe" "$out/patcher.br"

# 3. Publish the GUI with the patcher embedded
dotnet publish DeltaSetup.Gui/DeltaSetup.Gui.csproj -c Release -r "$rid" --self-contained \
    -p:PublishSingleFile=true -p:PatcherPackage="$PWD/$out/patcher.br" -o "$out/gui"