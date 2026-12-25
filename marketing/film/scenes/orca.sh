# The real Orca screen reader in the bakery. BAKERY is the folder of a build, GAP the seconds between two Tabs.
# Orca makes no sound here. Its own log says what it spoke and when; that goes to orca.txt, and into the film.
python3 $here/quiet_orca.py --replace --debug-file=$take/orca.log > $take/orca.out 2>&1 & sleep 8
(cd $BAKERY; exec dotnet Bakery.dll) >$take/bakery.log 2>&1 & sleep 9
w=$(xdotool search --onlyvisible --name "^Bakery" | tail -1); xdotool windowmove $w 60 100; xdotool windowactivate $w; sleep 2; xdotool key Tab; sleep 2; film; sleep 1.5
for i in $(seq 8); do mark tab; xdotool key Tab; sleep ${GAP:-1.3}; done; cut_
grep "SPEECH OUTPUT" $take/orca.log | sed -E "s/^([0-9:.]+) - SPEECH OUTPUT: '(.*)' \{.*/\1 \2/" | grep -v " tab$\|Screen reader" | while read t words; do echo "$(date -d "$t" +%s.%3N) $words"; done > $take/orca.txt
