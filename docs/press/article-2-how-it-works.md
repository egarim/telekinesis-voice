# One front door: how a voice and an agent use the same Uno app

*Technical article. For developers. About 900 words. Pictures: `docs/media/xray.png`, `docs/media/agent-refused.png`.*

When people ask how our assistant controls the mail app, they expect an API. There was one, in the first version. We
deleted it. This is what replaced it, and what went wrong on the way.

## The tree

Uno draws its own pixels on Linux, so you might expect the rest of the desktop to see one big picture. It does not. Uno
publishes an AT-SPI tree, the same interface that GTK apps offer to the Orca screen reader. Each control has a role, a
name, a place on screen and actions.

What the tree says is up to you, and mostly it is one attribute:

```xml
<Button x:Name="BackButton" Content="Back" Click="OnBack"
        AutomationProperties.Name="Back to inbox" />
```

A screen reader can say it. A voice can ask for it. An agent can press it. Same attribute.

Telekinesis, our existing engine, reads that tree and acts on it:

```bash
telekinesis invoke "Button:Reply" --app "Telekinesis Voice" --enable-actions
```

## From a sentence to a button

"Tell her that I will be there at one" goes through three steps:

1. **Speech to text**, with Azure AI Speech, only while you hold the keys.
2. **Rules.** Everyday phrases are matched by plain C# in microseconds. No model, no surprises.
3. **A small local model**, only when the rules do not understand, and only if you turn it on. It may choose from a
   closed list of meanings. It cannot invent an action.

We learned to distrust the third step early. A model once "helpfully" wrote a reply to Mom that nobody had said. So now
every word it wants to write is checked against the words that were really spoken. If they were not said, they are not
written. And a model can never say the "yes" that sends a message.

## Some buttons need a person

An agent that can press everything will, one day, press the wrong thing. Beside the app is a small file that says what a
button means:

```json
{ "name": "Confirm send", "intent": "mail.send", "risk": "privileged", "requiresConfirmation": true }
```

In our film, an agent opens a message, presses Reply and writes the answer. Then it tries Confirm send, and gets this:

> "Confirm send" needs a person's yes first (risk: privileged). Tell them exactly what will happen, and only if they
> agree repeat this with confirmed set.

Be aware of what this is. It stops an agent that follows the rules of the engine from acting without asking. It is not
a wall against a malicious program that already runs on your computer.

## Things that went wrong

**The potato incident.** We asked for the "Back" button. The engine looked for a control with "back" in its name and found
one: Hassel*back* Potatoes, on a page that was not even visible any more. It pressed it and reported success. Now a
name must match at the start of a word, and controls on covered pages are ignored.

**Buttons that were not there.** When you collapse a panel in Uno on Linux, its buttons stay in the tree, and they still
work. A person cannot see them, an agent can press them. We take hidden panels out of the page completely.

**"Done" is not a result.** A list answered "done" when we selected a row, and selected nothing. So after every action the
assistant looks again: is the draft on disk, is the file in the list? Only then does it say so.

**Disabled buttons that said yes.** Pressing one reported success. Now it is refused.

None of these were visible in a screenshot. All of them would have confused a person using a screen reader too, which is
our whole point: the bugs an agent finds are bugs people already had.

## Numbers

- The mail app's window: 18 of 18 controls have a name, 1 warning (two buttons share one).
- 48 of 48 checks of the core in C#, including "what the model may not do".
- 32 everyday phrases, four of them caught by the rules: 26 understood with Granite 4 3B on a laptop with a 4 GB graphics
  card, usually in 0.7 seconds. Six are not. They are in the repository, with the wrong answers.

The tests are ours. Nobody independent has verified them, and we have not yet tested with Orca and its users.

## Try the X-ray on your own app

```bash
dotnet tool install -g TelekinesisVoice --prerelease
telekinesis-voice engine check --app "Your app"
```

It lists what nobody can ask for by name. Start with the red ones. The next article is about fixing them.

*Code: https://github.com/egarim/telekinesis-voice (the app) and https://github.com/egarim/telekinesis (the engine).*
