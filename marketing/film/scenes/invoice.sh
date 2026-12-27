# A file for somebody who cannot look for it: open the invoice, save it, and hear where it is.
lines person; mkdir -p $HOME/Downloads $HOME/Documents $HOME/Pictures; echo "Milk, bread, coffee" > "$HOME/Downloads/Shopping list.txt"
voice; sleep 5; shot start; film; sleep 1
talk julia .8; shot julia
talk invoice .1; seen Pathfinder "ListItem:Invoice December.txt"; seen "$V" "Label:Here it is"; sleep 9; shot saved
cut_
