#!/usr/bin/env bash
# Give the words in a take's orca.txt a sound: orca_voice.sh <take>. The words are Orca's own; the voice is eSpeak NG,
# which Orca uses on most Linux computers, a little slower so that everybody can follow.
set -euo pipefail
cut -d' ' -f2- "$1/orca.txt" | sort -u | while read -r words; do file=$(echo "${words%.}" | tr 'A-Z ' 'a-z-')
  espeak-ng -v en-gb -s 135 -a 140 -w "$1/$file.wav" "${words/ push button/, push button}"; done
