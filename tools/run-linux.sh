#!/usr/bin/env bash
# Start the Mail demo on the local X display with the accessibility bus on. Usage: tools/run-linux.sh [Debug|Release] [app args...]
set -euo pipefail
cfg="${1:-Release}"; shift || true
export DISPLAY="${DISPLAY:-:1}" DBUS_SESSION_BUS_ADDRESS="${DBUS_SESSION_BUS_ADDRESS:-unix:path=/run/user/$(id -u)/bus}"
# Uno publishes its AT-SPI tree only when desktop accessibility is on (not persistent; resets with the session).
busctl --user set-property org.a11y.Bus /org/a11y/bus org.a11y.Status IsEnabled b true
dir="$(cd "$(dirname "$0")/.." && pwd)/src/TelekinesisVoice/bin/$cfg/net10.0-desktop"
# The X-ray reads through Telekinesis: the installed one, else a build in a checkout beside this one.
beside="$(cd "$(dirname "$0")/../.." && pwd)/telekinesis/src/Telekinesis.Cli/bin/Release/net10.0/Telekinesis.Cli.dll"
if [ -z "${TELEKINESIS:-}" ] && ! command -v telekinesis >/dev/null && [ -f "$beside" ]; then export TELEKINESIS="dotnet $beside"; fi
cd "$dir"
setsid -f dotnet TelekinesisVoice.dll "$@" > /tmp/tkv-app.log 2>&1 < /dev/null
sleep 8
pgrep -f "TelekinesisVoice[.]dll" > /tmp/tkv-app.pid && echo "started pid $(cat /tmp/tkv-app.pid)"
