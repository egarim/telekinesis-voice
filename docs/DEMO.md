# The pitch and the demo

## Two minutes, live

| Time | On screen | Say |
| --- | --- | --- |
| 0:00 | The mail app, the assistant waves | "My test for an app is simple. Can you answer an email with it, with your eyes closed?" |
| 0:12 | Hold F and J: "Open the message from Mom." | (let it answer) |
| 0:25 | "Tell her that I will be there at one, and I will bring the dessert." "Send it." "Yes." | "It asks before it sends. Always." |
| 0:50 | "Show me what you see." | "There is no trick. No secret API. This is the accessibility tree that Uno publishes, the one screen readers use. The assistant gets this and nothing else." |
| 1:05 | The agent opens Javier's message, answers, tries Confirm send | "So an agent can use it too. And this is where it gets told no. Sending needs a person." |
| 1:22 | Uno Chefs, red X-ray, then blue | "Your beautiful Uno Chefs. An experiment: in our copy, we removed the names ourselves. Red. Then we put them back. Thirty-five of thirty-five, and it looks the same." |
| 1:40 | "Be the cat." | "And software is allowed to be fun." |
| 1:48 | Tagline | "Apps you can use with your eyes closed. Made with Uno. By sight, by voice, or by agent. And if you can use it by voice, an agent can use it too." |

Practise with a clock: the assistant's answers take about 25 of the 120 seconds. If the time is short, skip the cat.

## Before going live

1. `telekinesis-voice doctor`: everything `ok`, also the speech service.
2. Say one sentence into the real microphone in the real room.
3. Start the app new, so the mail is unread. Start Chefs, signed in, behind it.
4. Have `artifacts/films/contest.mp4` open and paused, for when the network goes.
5. If the network goes: type the same sentences. Everything except speech works without it.

## Questions people will ask

**Isn't this just a screen reader?** No, and it does not replace one. A screen reader reads the screen to you. This does a
task for you. Both need the same names, so work for one helps the other.

**Why not an MCP server in the app?** Engine users can connect through MCP. The app has no special server of its own,
because that would only help agents, and nobody would notice when it stops matching the screen.

**Is it safe to let an agent press buttons?** The app says which buttons need a person, and the engine refuses those
without a yes. That stops a well-behaved agent from acting without asking. It does not stop malware.

**Does it work with other apps?** It can X-ray and press in apps that publish names. The spoken tasks are made for the
mail app and the explorer.

**Is it accessible?** We think it is better than most, and we have not proved it: no screen reader user has tested it yet.

**What is AI in it?** Speech, and an optional small model on your computer. Simple phrases use plain rules.
