#!/usr/bin/env bash
# Live check of the Mail demo on Linux: start fresh, run the script through AT-SPI, probe the agent route, read back
# mailbox.json. Writes screenshots and a transcript to $1 (default /tmp/tkv-evidence). Run from the repo root.
set -uo pipefail
out="${1:-/tmp/tkv-evidence}"; mkdir -p "$out"
export DISPLAY="${DISPLAY:-:1}" DBUS_SESSION_BUS_ADDRESS="${DBUS_SESSION_BUS_ADDRESS:-unix:path=/run/user/$(id -u)/bus}"
[ -f /tmp/tkv-app.pid ] && kill "$(cat /tmp/tkv-app.pid)" 2>/dev/null; sleep 1
bash tools/run-linux.sh Release --fresh-mailbox
w=$(xdotool search --name "Telekinesis Voice" | head -1)
shot(){ import -window "$w" "$out/$1.png"; }
tok=$(python3 -c "import json,os;print(json.load(open(os.path.expanduser('~/.config/telekinesis-voice/agent.json')))['token'])")
api(){ curl -s -m 5 -H "Authorization: Bearer $tok" "$@"; echo; }
{
echo "run: $(date -u +%FT%TZ) on $(uname -srm), $(dotnet --version)"
shot 01-inbox
for p in "open the latest message from Javier" "Reply that I will attend." "Save as draft."; do
  python3 tools/atspi_type.py "$p" 2>/dev/null; api http://127.0.0.1:47652/state
done
shot 02-draft-saved
echo "--- agent route: saveDraft outside compose (expect unavailable)"
api -X POST -d '{"action":"saveDraft"}' http://127.0.0.1:47652/action
echo "--- agent route: confirm with nothing pending (expect unavailable here: confirm is a compose action)"
api -X POST -d '{"action":"confirm"}' http://127.0.0.1:47652/action
echo "--- agent route without token (expect 401)"
curl -s -m 5 -o /dev/null -w "%{http_code}\n" -X POST -d '{"action":"confirm"}' http://127.0.0.1:47652/action
shot 03-after-agent-probes
echo "--- mailbox.json read back from disk"
cat ~/.local/share/telekinesis-voice/mailbox.json; echo
python3 - <<'PY'
import json,os
b=json.load(open(os.path.expanduser('~/.local/share/telekinesis-voice/mailbox.json')))
ok=len(b['drafts'])==1 and b['drafts'][0]['recipient']=='Javier' and b['drafts'][0]['body']=='I will attend.' and len(b['sent'])==0
print("RESULT", "PASS" if ok else "FAIL", f"drafts={len(b['drafts'])} sent={len(b['sent'])}")
PY
echo "--- token file mode: $(stat -c %a ~/.config/telekinesis-voice/agent.json)"
} | tee "$out/transcript.txt"
