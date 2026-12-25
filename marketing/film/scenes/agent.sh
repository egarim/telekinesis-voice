# The same job three ways: a mouse, then an agent that reads the names on the screen. Sending needs a person.
voice --no-talk-keys --mascot=ghost; sleep 5; 
ffmpeg -loglevel error -y -f x11grab -draw_mouse 1 -framerate 30 -video_size 1920x1080 -i $DISPLAY -c:v libx264 -preset ultrafast -crf 12 $take/film.mp4 </dev/null & FILM=$!; sleep 1.5
glide(){ local x y i; eval $(xdotool getmouselocation --shell); for i in $(seq 24); do x=$((X+($1-X)*i/24)); y=$((Y+($2-Y)*i/24)); xdotool mousemove $x $y; sleep .025; done; sleep .25; }
xdotool mousemove 900 700; mark "sight open"; glide 180 310; xdotool click 1; sleep 1.2; glide 474 308; xdotool click 1; sleep 1.4; mark "sight reply"; glide 446 310; xdotool click 1; sleep 1.8; shot sight
mark "sight discard"; glide 692 476; xdotool click 1; sleep 1.5; press "$V" "Button:Back to inbox" 1; xdotool mousemove 1900 1070; sleep .5
mark "agent start"; press "$V" "ListItem:From Javier: Friday" 1; press "$V" "Button:Open message" 1.4; press "$V" "Button:Reply" 1.4; tk find "Edit:" --app "$V" > $take/edits.json
mark "agent text"; tk set-text "Edit:Message text" "Yes, Friday at ten is fine." --app "$V" --enable-actions | cut -c1-200; sleep 1.4; shot text
press "$V" "Button:Send" 1.6; shot send; mark "agent confirm"; tk invoke "Button:Confirm send" --app "$V" --enable-actions | tee $take/refused.json | cut -c1-400; sleep 2.5; shot refused; cut_
