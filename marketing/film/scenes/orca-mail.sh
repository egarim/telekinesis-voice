# A check, not a film: what does Orca say in the mail app, Tab by Tab? The answer is in orca.txt.
python3 $here/quiet_orca.py --replace --debug-file=$take/orca.log > $take/orca.out 2>&1 & sleep 8
(cd $root/src/TelekinesisVoice/bin/Release/net10.0-desktop; exec dotnet TelekinesisVoice.dll --theme=light --no-setup --no-talk-keys --no-azure --no-companion) >$take/app.log 2>&1 & sleep 14
w=$(xdotool search --onlyvisible --name "^Telekinesis Voice" | tail -1); xdotool windowactivate $w; sleep 2
k(){ mark "key $1"; xdotool key $1; sleep 1.6; }
for i in $(seq 12); do k Tab; done; k Down; k Down; k Return; for i in 1 2 3 4 5 6; do k Tab; done
grep "SPEECH OUTPUT" $take/orca.log | sed -E "s/^([0-9:.]+) - SPEECH OUTPUT: ['\"](.*)['\"] \{.*/\1 \2/" | grep -v " tab$" > $take/orca.txt
