# Design: the assistant, the mail window and the three keys

Status: built and running on the Linux demo machine. The key assignments are a proposal; the owner has not decided yet.

## The assistant

- A drawn character (a terminal cursor with a headset), original vector work in `Controls/Mascot.xaml`.
- It stands on the desktop in its own see-through window, above other windows and on every workspace. Clicks beside it go to
  whatever is behind it. Click it to show or put away the mail window, drag it to carry the mail window along.
  "Show my mail", "hide my mail" and "bring my mail here" do the same by voice. `--no-companion` keeps it inside the window.
- Its face follows real results (`Assistant.MoodFor`): happy only after a result was verified, asking while a send waits.
- These window phrases do not touch mail, so they are not in the semantic model. Everything about mail still goes
  through `Workspace.Execute`.

## Speech

- Natural voices only (Azure). There is no robotic fallback voice; without a speech service, answers are written.
- It never speaks and listens at once: the voice has stopped before the microphone opens, and it stays quiet while open.
- The microphone check is a measurement (`MicrophoneCheck`): "I can hear you" appears only when a voice is clearly louder
  than the room. The meter shows loudness above the room, so a fan alone does not move it.
- Sound is kept in memory only, and goes to the speech service when the keys are let go.

## The three keys

Two or three keys held together for 0.3 s. One key alone, and normal typing, do nothing special.

| Hold | Meaning |
| --- | --- |
| F + J | talk, let go when done |
| Space + J | yes, only as the answer to a question |
| Space + F | no / stop / back; never deletes anything |
| F + J + Space | where am I, what can I say |

The first letters ("fj") reach the program in front. They are taken out of its text again, and only when they are exactly what
stands before the cursor. This needs a program that shows its text to screen readers. Checked in Mousepad, LibreOffice Writer and
Chrome with a screen reader on. Known limits: a terminal, a web app where F or J is a shortcut, and text that was selected (it is
replaced before we know). While the keys are down they do not repeat: a screen reader would say "j, j, j" into the microphone.
X11 only; not tried on Wayland or Windows.

## One voice

An answer is said once. With spoken answers on, the app says it and does not announce it to a screen reader as well. With them
off, or when the speech service fails or takes longer than 10 seconds, the screen reader gets it. An open microphone is told with a
tone, never with words.

## References looked at (Mobbin)

Plain and Notion Mail (three panes), Superhuman (assistant beside the list), Tiimo (character with phrases to try),
Opera and Speak (a clear listening state). Layout ideas only; no asset was copied.
