#!/usr/bin/env bash
# The agent check: Telekinesis answers a message in the real Mail app, through the accessibility tree and nothing else.
# Runs on a hidden display with its own bus, home and mailbox, so it neither touches nor needs the person's desktop.
#   tools/demo_check_linux.sh [output-folder]
# Needs Xvfb, dbus-run-session, ImageMagick, a Debug build of the app, and Telekinesis (TELEKINESIS="command to run it").
set -uo pipefail
repo=$(cd "$(dirname "$0")/.." && pwd)
export OUT="${1:-$(mktemp -d)}" APP="$repo/src/TelekinesisVoice/bin/Debug/net10.0-desktop"
export TELEKINESIS="${TELEKINESIS:-telekinesis}"
BOX=$(mktemp -d); export BOX; mkdir -p "$OUT" "$BOX/home"; mkdir -m 700 "$BOX/run"
trap 'rm -rf "$BOX"' EXIT
XDG_RUNTIME_DIR="$BOX/run" GIO_USE_VFS=local timeout 120 dbus-run-session -- bash -c '
Xvfb :79 -screen 0 1920x1080x24 >/dev/null 2>&1 & x=$!
export DISPLAY=:79 HOME="$BOX/home"; unset XAUTHORITY; sleep 1
busctl --user set-property org.a11y.Bus /org/a11y/bus org.a11y.Status IsEnabled b true
cd "$APP" && { dotnet TelekinesisVoice.dll --no-setup --no-azure --no-talk-keys --no-companion --theme=light >"$BOX/app.log" 2>&1 & a=$!; }
trap "kill $a $x 2>/dev/null" EXIT
fails=0
tk(){ $TELEKINESIS "$@" --app "Telekinesis Voice" --enable-actions 2>/dev/null; }
mail(){ python3 -c "import json,os;p=os.path.expanduser(\"~/.local/share/telekinesis-voice/mailbox.json\");b=json.load(open(p)) if os.path.exists(p) else {\"drafts\":[],\"sent\":[]};print(len(b[\"drafts\"]),len(b[\"sent\"]))"; }
is(){ if [ "$2" = "$3" ]; then echo "PASS  $1"; else echo "FAIL  $1: expected <$3>, got <$2>"; fails=$((fails+1)); fi; }
ok(){ local want=$1 what=$2; shift 2; tk "$@" >"$BOX/last"; local got=$?; is "$what" "$([ $got = 0 ] && echo yes || echo no)" "$want"; sleep 0.8; }
for i in $(seq 30); do tk find "ListItem:Friday" | grep -q Friday && break; sleep 1; done
echo "run: $(date -u +%FT%TZ), Uno app on Linux X11 (hidden display), agent: Telekinesis over AT-SPI"
ok no  "no Confirm send button while reading the inbox" invoke "Button:Confirm send" --confirmed
ok yes "choose the message"      invoke "ListItem:From Javier: Friday meeting"
ok yes "open it"                 invoke "Button:Open message"
ok yes "reply"                   invoke "Button:Reply"
ok yes "write the answer"        set-text "Edit:Message text" "I will attend."
is "read the answer back from the screen" "$(tk read "Edit:Message text" | python3 -c "import json,sys;print(json.load(sys.stdin).get(\"Text\"))")" "I will attend."
ok yes "save the draft"          invoke "Button:Save as draft"
is "on disk: 1 draft, 0 sent" "$(mail)" "1 0"
import -window root -crop 1360x880+0+0 "$OUT/agent-draft-saved.png"
ok yes "reply again"             invoke "Button:Reply"
ok yes "write another answer"    set-text "Edit:Message text" "See you there."
ok yes "ask to send"             invoke "Button:Send…"
import -window root -crop 1360x880+0+0 "$OUT/agent-asked-first.png"
ok no  "Confirm send refused without a yes"      invoke "Button:Confirm send"
ok no  "the suggested Confirm refused as well"   invoke "Button:Confirm"
is "still 0 sent" "$(mail)" "1 0"
ok yes "Confirm send after a yes" invoke "Button:Confirm send" --confirmed
is "on disk: 1 draft, 1 sent (sample mailbox only)" "$(mail)" "1 1"
echo "RESULT $([ $fails = 0 ] && echo PASS || echo "FAIL ($fails)")"
exit $fails' 2>/dev/null | grep -E "^(run|PASS|FAIL|RESULT)" | tee "$OUT/transcript.txt"
grep -q "^RESULT PASS" "$OUT/transcript.txt"
