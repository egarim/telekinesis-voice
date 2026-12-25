#!/usr/bin/env bash
# Render every film (or the ones named) into artifacts/films. Needs the takes in artifacts/takes; see ../README.md.
set -euo pipefail
cd "$(dirname "$0")"; root="$(cd ../.. && pwd)"; out="$root/artifacts/films"; mkdir -p "$out"; box="$(mktemp -d)"; trap 'rm -rf "$box"' EXIT
node timeline.mjs; npx remotion bundle src/index.ts --public-dir="$root/artifacts/takes" --out-dir="$box/b" >/dev/null
[ $# -gt 0 ] || set -- movie contest long long-camera long-own-voice names keys built short-{mom,xray,chefs,no,potatoes,photo,looks,install,names,keys,own,hood}
for film in "$@"; do npx remotion render "$box/b" "$film" "$out/$film.mp4" --crf=20 --log=error; echo "$film $(ffprobe -v error -show_entries format=duration,size -of csv=p=0 "$out/$film.mp4")"; done
