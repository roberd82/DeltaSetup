#!/usr/bin/env bash
# Publishes the patcher for each runtime given (default: win-x64).
set -euo pipefail
cd "$(dirname "$0")"

rids=("$@")
[ "${#rids[@]}" -gt 0 ] || rids=(win-x64)

for rid in "${rids[@]}"; do
    echo
    echo "=== $rid ==="
    dotnet publish DeltaPatcherCLI.csproj -c Release -r "$rid" --output "${rid//-/_}" -m:1
done
