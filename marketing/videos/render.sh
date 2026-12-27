#!/usr/bin/env bash
# Render every film (or the ones named) into artifacts/films, or with FILM_LANG=es the Spanish ones into artifacts/films-es. Needs the takes in artifacts/takes; see ../README.md.
set -euo pipefail
cd "$(dirname "$0")"; root="$(cd ../.. && pwd)"; src=src out="$root/artifacts/films"; [ "${FILM_LANG:-en}" = en ] || { src=src-es; out="$root/artifacts/films-es"; }; mkdir -p "$out"; box="$(mktemp -d)"; trap 'rm -rf "$box"' EXIT
node timeline.mjs; [ $src = src ] || node es.mjs; npx remotion bundle $src/index.ts --public-dir="$root/artifacts/takes" --out-dir="$box/b" >/dev/null
[ $# -gt 0 ] || set -- movie contest long long-camera long-own-voice names keys built short-{mom,xray,chefs,no,invoice,looks,install,names,keys,own,hood}
for film in "$@"; do npx remotion render "$box/b" "$film" "$out/$film.mp4" --crf=20 --log=error; echo "$film $(ffprobe -v error -show_entries format=duration,size -of csv=p=0 "$out/$film.mp4")"; done
