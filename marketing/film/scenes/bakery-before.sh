# A new Uno app, five minutes old: what does it say about itself? BAKERY is the folder of a build.
lines person; (cd $BAKERY; exec dotnet Bakery.dll) >$take/bakery.log 2>&1 & seen Bakery "Label:Good morning" 60; sleep 3; w=$(xdotool search --onlyvisible --name "^Bakery" | tail -1); xdotool windowmove $w 60 100
voice --mascot=toast; sleep 2; xdotool windowminimize $(xdotool search --name "^Telekinesis Voice$" | tail -1); sleep 1.5; shot start; $TELEKINESIS check --app Bakery > $take/check.txt 2>&1; film; sleep 1
talk xbakery 4; shot xray; cut_
