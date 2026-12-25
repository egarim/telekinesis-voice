# One take of the whole story, spoken: read Mom, answer her, X-ray, save a photo, change the look.
lines person; mkdir -p $HOME/Downloads $HOME/Documents $HOME/Pictures; echo "Milk, bread, coffee" > "$HOME/Downloads/Shopping list.txt"
voice; sleep 5; shot start; film; sleep 1
talk mom 1; shot mom
talk reply 1; shot reply
talk send .6; shot send
talk yes 1; shot sent
talk xray 4; shot xray
talk normal 1
talk carlos .8; shot carlos
talk save .1; seen Pathfinder "ListItem:Beach.png"; seen "$V" "Label:Here it is"; sleep 3.5; shot saved
talk ghost 3; shot ghost
cut_
