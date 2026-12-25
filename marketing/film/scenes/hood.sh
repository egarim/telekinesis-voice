# Under the hood: one sentence by the rules, one by the model, one that needs a yes, with the live tree beside them.
lines person; export TELEKINESIS_VOICE_MODEL=granite4:3b; voice; w=$(xdotool search --name "^Telekinesis Voice$" | tail -1); xdotool windowsize $w 1270 880; sleep 14; film; sleep .5
talk hood 1.5; xdotool windowmove $(xdotool search --name "^Under the hood$" | tail -1) 1280 0; sleep 2; shot hood
talk hmom 1.5; shot hmom; talk hreply 1.8; shot hreply; talk hsend 1.2; shot hsend; talk hyes 2; shot hyes; tk check --app "Under the hood"; cut_
