# One front door: how a voice and an agent use the same Uno app

*Technical article. For developers. About 1200 words. Pictures: `docs/media/parts.png`, `docs/media/xray.png`,
`docs/media/hood.webp`, `docs/media/agent-refused.png`.*

When people ask how our assistant controls the mail app, they expect an API. There was one, in the first version. We
deleted it. This is what replaced it, and what went wrong on the way.

## The tree

Uno draws its own pixels on Linux, so you might expect the rest of the desktop to see one big picture. It does not. Uno
publishes an AT-SPI tree, the same interface that GTK apps offer to the Orca screen reader. Each control has a role, a
name, a place on screen and actions.

That was not always so. For Uno apps on Linux with X11, we wrote the part that publishes this tree and offered it to Uno:
[pull request 24381](https://github.com/unoplatform/uno/pull/24381), 18 files, long discussed and merged in November 2026.
In short: each XAML control already has an *automation peer* that knows its name and role. The backend turns the peers into
objects on the accessibility bus, answers questions about them, and sends a signal when something changes. It has known
limits, listed in the pull request. For example, links do not offer a press action there yet.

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

The third step uses Microsoft.Extensions.AI. No Semantic Kernel, no Agent Framework: we have one question to ask, not a
conversation to manage. `IChatClient` is the interface, OllamaSharp stands behind it, and another provider could take its
place. The model does not get tools. It gets a form to fill in, and the list on the form holds only what makes sense on
this screen:

```csharp
var options = new ChatOptions
{
    Temperature = 0, MaxOutputTokens = 120,
    ResponseFormat = ChatResponseFormat.ForJsonSchema(Form(workspace), "meaning"),
};
var answer = await chat.GetResponseAsync(messages, options, stop);
```

So calling the assistant an "agent" is generous. It is mostly a careful form with a nice face. We like it that way.

We learned to distrust the third step early. A model once "helpfully" wrote a reply to Mom that nobody had said. So now
every word it wants to write is checked against the words that were really spoken. If they were not said, they are not
written. And a model can never say the "yes" that sends a message.

## Look under the hood

Say "look under the hood" and a second window opens. It shows the last sentence on its way through all of this: what was
heard, what it was understood as, whether the rules or the model decided, what was done, and what was said. Below it is
the app's tree, read from outside, with the new lines marked. When something goes wrong, this window usually shows where.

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

**The assistant that stopped moving.** During filming the little character froze in the middle of a sentence. It still spoke.
Its window had lost the graphics card, probably to a language model on the same small card, and never drew again. The app
now asks Uno to draw with OpenGL, not Vulkan. We have not seen it since, and we could not make it happen on demand either.

None of the first four were visible in a screenshot. They would have confused a person using a screen reader too, which is
our whole point: the bugs an agent finds are bugs people already had.

## Numbers

- The mail app's window: 18 of 18 controls have a name, 1 warning (two buttons share one).
- 51 of 51 checks of the core in C#, including "what the model may not do".
- 32 everyday phrases, four of them caught by the rules: 26 understood with Granite 4 3B on a laptop with a 4 GB graphics
  card, usually in 0.7 seconds. Six are not. They are in the repository, with the wrong answers.

The tests are ours. Nobody independent has verified them, and we have not yet tested with Orca and its users.

## Try the X-ray on your own app

```bash
dotnet tool install -g TelekinesisVoice --prerelease   # once it is on NuGet; until then see the README
telekinesis-voice engine check --app "Your app"
```

It lists what nobody can ask for by name. Start with the red ones. The next article is about fixing them.

*Code: https://github.com/egarim/telekinesis-voice (the app) and https://github.com/egarim/telekinesis (the engine).*
