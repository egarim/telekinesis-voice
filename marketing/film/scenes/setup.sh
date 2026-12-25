# The first start: the voice, the three keys, the microphone, the look, and somebody's own mascot.
lines person; mkdir -p $HOME/Downloads
chord(){ mark "chord $*"; for k in "$@"; do xdotool keydown $k; done; sleep .75; for k in "$@"; do xdotool keyup $k; done; }
said(){ local before=$1 i; for i in $(seq 60); do [ "$(answers)" -gt "$before" ] && break; sleep .15; done; local f=$(ls -t $take/answer-*.wav 2>/dev/null | head -1); [ -n "$f" ] && sleep $(python3 -c "import os,sys;print(max(0,(os.path.getsize(sys.argv[1])-44)/48000))" $f); sleep ${2:-.5}; }
go(){ local n=$(answers); press "$V" "$1" 0; said $n ${2:-.6}; }
(cd $root/src/TelekinesisVoice/bin/Release/net10.0-desktop; exec dotnet TelekinesisVoice.dll --theme=light --setup) >$take/app.log 2>&1 & seen "$V" "Button:Say something"; sleep 8; shot voice; film; sleep 1
go "Button:Say something" 1; tk check --app "$V" > $take/check.txt
go "Button:Next" 1; shot keys; tk check --app "$V" >> $take/check.txt
n=$(answers); chord f j; said $n .5; n=$(answers); chord space j; said $n .5; n=$(answers); chord f space; said $n .5; n=$(answers); chord f space j; said $n 1; shot keys-done
go "Button:Next" .6; shot mic; talk hello 1.2; shot heard; tk check --app "$V" >> $take/check.txt
go "Button:Next" 1; shot looks; go "Button:Be the Ghost" .8; go "Button:Make my own" 0; seen Pathfinder "ListItem:avocado"; sleep 3; shot folder
xdotool windowactivate $(xdotool search --name "^Telekinesis Voice$" | tail -1); sleep 1; seen "$V" "Button:Be the avocado"; go "Button:Be the avocado" 1.2; shot avocado; tk check --app "$V" >> $take/check.txt
go "Button:Done" 1.5; shot done; tk find "Button:" --app "$V" > $take/after.json; cut_
