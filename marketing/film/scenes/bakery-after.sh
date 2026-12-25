# The same app with its names. Then an agent presses the buttons by name.
eval "$(sed "/^#/d; s/; cut_$//" $here/scenes/bakery-before.sh)"
sleep 1; tk set-text "Edit:Type a command" "stop the x-ray" --app "$V" --enable-actions >/dev/null; tk invoke "Button:Do it" --app "$V" --enable-actions >/dev/null; sleep 4
press Bakery "Button:Add Croissant" 1.6; press Bakery "Button:Add Pretzel" 1.6; press Bakery "Button:Cart" 2.5; shot cart; cut_
