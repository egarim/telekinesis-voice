#!/usr/bin/env bash
# Make the `telekinesis-voice` .NET tool package. Publishes nothing: the package lands in artifacts/tool/.
# Needs a checkout of https://github.com/egarim/telekinesis beside this one, or its place in ENGINE.
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"; engine="${ENGINE:-$root/../telekinesis}"; out="$root/artifacts/tool"
rm -rf "$out"; mkdir -p "$out/payload"
for p in TelekinesisVoice Pathfinder; do # same Uno, same files: one folder holds both
  dotnet publish "$root/src/$p/$p.csproj" -c Release -f net10.0-desktop -o "$out/payload/app" -v q --nologo
done
dotnet publish "$engine/src/Telekinesis.Cli/Telekinesis.Cli.csproj" -c Release -f net10.0 -o "$out/payload/engine" -v q --nologo
cp "$root/LICENSE" "$root/COMMERCIAL.md" "$out/payload/"
cp "$engine/LICENSE" "$engine/COMMERCIAL.md" "$out/payload/engine/"
git -C "$engine" rev-parse HEAD > "$out/payload/engine/SOURCE-COMMIT.txt"
python3 "$root/tools/notices.py" "$out/payload" "$out/payload/THIRD-PARTY-NOTICES.txt"
find "$out/payload" -name '*.pdb' -delete
rm -rf "$out"/payload/app/runtimes/{osx,win-x64,win-arm64,linux-arm} # Linux preview
dotnet pack "$root/src/TelekinesisVoice.Tool" -c Release -o "$out" -v q --nologo
ls -lh "$out"/*.nupkg
