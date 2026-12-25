# The same app after the repair: an agent uses it by name.
lines person; chefs; voice --mascot=toast; sleep 2; xdotool windowminimize $(xdotool search --name "^Telekinesis Voice$" | tail -1); sleep 1.5; shot start
$TELEKINESIS check --app Chefs > $take/check.txt 2>&1; film; sleep 1
talk xchefs 5; shot xray; talk normal 1.5
press Chefs "Button:Hasselback" 3; shot recipe; press Chefs "TabItem:Steps" 2.5; shot steps; press Chefs "Button:Favorite" 2; press Chefs "Button:Back" 3; press Chefs "TabItem:Search" 3; shot search; cut_
