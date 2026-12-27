#!/usr/bin/env bash
# The website: the landing page, and the mail app in the browser under app/.  tools/pages.sh <output folder>
# Needs `dotnet workload install wasm-tools`.
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"; out="${1:?where to?}"; box="$(mktemp -d)"; trap 'rm -rf "$box"' EXIT
dotnet publish "$root/src/TelekinesisVoice" -p:Web=true -p:WasmShellWebAppBasePath=./ -f net10.0-browserwasm -c Release -o "$box" --nologo -v q
mkdir -p "$out/media"
cp "$root/docs/index.html" "$out/"; cp -r "$root/docs/es" "$out/"; cp -r "$root/docs/site" "$out/"; cp "$root/docs/media/landing.png" "$out/media/"
cp -r "$box/wwwroot" "$out/app"; find "$out/app" \( -name '*.br' -o -name '*.gz' \) -delete # the host packs them itself
touch "$out/.nojekyll"
