#!/usr/bin/env bash
# The film studio: a hidden 1920x1080 screen with its own session, home folder, microphone and speakers.
#   stage.sh <scene.sh> <folder for the take>
# Needs Xvfb, xfwm4, xdotool, ffmpeg, python3-xlib and python3-pil. Nothing appears or sounds on the real desktop.
set -u
here="$(cd "$(dirname "$0")" && pwd)"; root="$(cd "$here/../.." && pwd)"
scene="$(realpath "$1")"; take="$(realpath -m "$2")"; export here root scene take
export real_home="$HOME" CHEFS="${CHEFS:-}" TELEKINESIS="${TELEKINESIS:-dotnet $root/../telekinesis/src/Telekinesis.Cli/bin/Release/net10.0/Telekinesis.Cli.dll}"
rm -rf "$take"; mkdir -p "$take/lines"; export FILM_DIR="$take" box; box="$(mktemp -d)"; chmod 700 "$box"
mkdir -p "$box/run" "$box/ana/.config"; chmod 700 "$box/run"
mkdir -p "$box/ana/.config/telekinesis-voice"; speech="$HOME/.config/telekinesis-voice/azure-speech.env" # only this file: a scene must not write into the real settings
[ -f "$speech" ] && ln -s "$speech" "$box/ana/.config/telekinesis-voice/azure-speech.env"
XDG_RUNTIME_DIR="$box/run" timeout "${T:-300}" dbus-run-session -- bash -c '
Xvfb :${SCREEN:-77} -screen 0 1920x1080x24 +extension Composite >/dev/null 2>&1 &
export DISPLAY=:${SCREEN:-77} HOME=$box/ana XDG_RUNTIME_DIR=$box/run GIO_USE_VFS=local PATH=$here/bin:$PATH TKV_MIC=film TELEKINESIS_VOICE_CAPTIONS=$take/captions; unset XAUTHORITY SESSION_MANAGER; sleep 1
xfwm4 --compositor=on --vblank=off >/dev/null 2>&1 & sleep 1.5; python3 $here/wall.py $here/wall.png
busctl --user set-property org.a11y.Bus /org/a11y/bus org.a11y.Status IsEnabled b true
V="Telekinesis Voice"
tk(){ $TELEKINESIS "$@" 2>/dev/null; }
mark(){ echo "$(date +%s.%3N) $*" >> $take/marks; }
shot(){ import -window root $take/$1.png; }
seen(){ local i; for i in $(seq ${3:-60}); do tk find "$2" --app "$1" | grep -q "\"Ref\"" && return 0; sleep .3; done; echo "NOT SEEN: $2 in $1"; return 1; }
voice(){ (cd $root/src/TelekinesisVoice/bin/Release/net10.0-desktop; exec dotnet TelekinesisVoice.dll --theme=light --no-setup "$@") >$take/app.log 2>&1 & seen "$V" "Button:Do it"; }
# Uno Chefs, signed in with its own demo account. CHEFS is the folder of a build.
chefs(){ (cd $CHEFS; exec dotnet Chefs.dll) >/dev/null 2>&1 & seen Chefs "Button:Skip" 130; sleep 2; local w=$(xdotool search --onlyvisible --name "^Chefs" | tail -1)
  xdotool windowsize $w 1360 960; xdotool windowmove $w 40 50; sleep 1; press Chefs "Button:Skip" 2.5; tk set-text "Edit:Username" demo --app Chefs --enable-actions >/dev/null
  eval $(tk find Password --app Chefs | python3 -c "import json,sys;b=json.load(sys.stdin)[0][\"Bounds\"];print(\"PX=%d PY=%d\"%(b[\"X\"]+b[\"Width\"]//2,b[\"Y\"]+b[\"Height\"]//2))")
  xdotool windowactivate $w; sleep .3; xdotool mousemove $PX $PY click 1; sleep .4; xdotool type --delay 40 demo; sleep .6; press Chefs "Button:Login" 6; }
press(){ mark "press $1: $2"; tk invoke "$2" --app "$1" --enable-actions | python3 -c "import json,sys;d=sys.stdin.read();print(\"  \",d[:90])"; sleep ${3:-1.5}; }
answers(){ ls $take/answer-*.wav 2>/dev/null | wc -l; }
# Hold F and J, say the line into the microphone, let go, and wait until the answer has been spoken.
lines(){ local l; for l in $here/lines/$1/*.wav; do ffmpeg -loglevel error -y -i $l -ar 16000 -ac 1 $take/lines/$(basename $l) </dev/null; done; }
talk(){ local before=$(answers) i; mark "keys down $1"; xdotool keydown f keydown j; sleep 1.1
  cp $take/lines/$1.wav $take/say.tmp; mv $take/say.tmp $take/say.wav; i=0; while [ -f $take/say.wav ] && [ $i -lt 40 ]; do sleep .1; i=$((i+1)); done
  sleep $(python3 -c "import wave,sys;w=wave.open(sys.argv[1]);print(w.getnframes()/w.getframerate()+.35)" $take/lines/$1.wav)
  xdotool keyup f keyup j; mark "keys up $1"; rm -f $take/say.wav.used
  for i in $(seq 120); do [ "$(answers)" -gt "${before:-0}" ] && break; sleep .15; done; [ "$(answers)" -gt "${before:-0}" ] || echo "NO ANSWER: $1"
  local f=$(ls -t $take/answer-*.wav 2>/dev/null | head -1); [ -n "$f" ] && sleep $(python3 -c "import os,sys;print(max(0,(os.path.getsize(sys.argv[1])-44)/48000))" $f); sleep ${2:-.8}; }
type_(){ mark "type $1"; tk set-text "Edit:Type a command" "$1" --app "$V" --enable-actions >/dev/null; sleep .4; tk invoke "Button:Do it" --app "$V" --enable-actions >/dev/null; }
film(){ ffmpeg -loglevel error -y -f x11grab -draw_mouse 0 -framerate 30 -video_size 1920x1080 -i $DISPLAY -c:v libx264 -preset ultrafast -crf 12 $take/film.mp4 </dev/null & FILM=$!; sleep 1.2; }
cut_(){ kill -INT $FILM; wait $FILM 2>/dev/null; date +%s.%3N > $take/end; }
. $scene
kill $(jobs -p) 2>/dev/null; sleep 1' 2>&1 | grep -v -i -E "dbus-daemon|portal|SpiRegistry|GLib|KEYRING|SSH_AUTH|fuse|discover_other|max threads|xfconf|^$"
rm -rf "$box"
