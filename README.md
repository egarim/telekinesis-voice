<p align="center"><img src="docs/media/landing.png" alt="Apps you can use with your eyes closed. Made with Uno. By sight, by voice, or by agent. The mail app, half as you see it, half as a screen reader or an agent gets it, and the assistant waving."></p>

<h1 align="center">Telekinesis Voice</h1>
<p align="center"><b>Apps you can use with your eyes closed. Made with Uno. By sight, by voice, or by agent.</b></p>
<p align="center"><a href="https://egarim.github.io/telekinesis-voice/app/"><b>Try it in your browser</b></a> · <a href="https://egarim.github.io/telekinesis-voice/">Website</a> · <a href="#try-it">Install</a> · <a href="#three-keys">Three keys</a> · <a href="#how-the-parts-fit">How the parts fit</a> · <a href="#your-app">Your app</a> · <a href="#what-it-cannot-do-yet">What it cannot do yet</a></p>

**The problem.** Close your eyes. Your mom just wrote to you. Now, answer her. Many people who are blind use a screen
reader, a program that reads the screen out loud. But it can only read what an app says about itself. This is what Orca,
a real screen reader, says in the same small [shop](examples/README.md), before and after a repair of one line per button:

| Buttons without a name | The same buttons with a name |
| --- | --- |
| “Push button.” | “Add Croissant, push button.” |
| “Push button.” | “Search, push button.” |
| “Push button.” | “Cart, push button.” |

**The product.** Telekinesis Voice is an assistant for people who cannot see the screen well, or not at all, or who cannot
use a mouse. It finds everything by those names, so you can just ask.

A small assistant lives on your desktop. Hold two keys and say “Open the message from Mom.” It opens it and reads it to
you. Say what to answer. It writes that, reads it back once, and asks before it sends.

It uses apps by the names on the screen, the same names a screen reader gets. There is no private door for it. So an app
that works for people with disabilities works for your voice, and for an AI agent too.

**If you can use it by voice, an agent can use it too.**

## What you get

| Package | What it is | For whom |
| --- | --- | --- |
| **Telekinesis Voice** | The assistant: an app you install and run | People who cannot see the screen well, or cannot use a mouse |
| **[Telekinesis](https://github.com/egarim/telekinesis)** | The engine: a command line tool and MCP server | AI agents, and people who build them |
| **Telekinesis.AccessCheck** | Build warnings for buttons without a name | Developers of Uno and WinUI apps |

It is a prototype. The code is public, and it is free for personal use, schools, charities and research. Companies need a
[licence](COMMERCIAL.md); Access Check is open source (MIT), for everybody. Somebody sets it up once, and after that you just talk.

## “Show me what you see”

![The mail window turns into an X-ray: every button, row and text box becomes an outline with its name](docs/media/xray-live.webp)

That is the X-ray. It is read from the running app at that moment. Whatever has no name shows up in red, and nobody can
ask for it.

## Three ways, one front door

| By sight | By voice | By agent |
| --- | --- | --- |
| Click Reply, type, click Send. It is a normal app, and that comes first. | “Tell her that I will be there at one, and I will bring the dessert.” | It finds the button called “Reply” and presses it. No picture needed. |

**Sending always needs a yes from a person.** When an agent presses “Confirm send” by itself, it is
[told no](docs/media/agent-refused.png).

## Three keys

F and J have small bumps. Rest a finger on each and a thumb on Space. You can find them without looking, and they work
while another window is in front.

| Hold | It means |
| --- | --- |
| **F + J** | Talk. Let go when you are done. |
| **Space + J** | Yes, when it asked |
| **Space + F** | No. Also stop, and back. |
| **F + J + Space** | Where am I? |

The right hand says yes, the left hand says no. The first start shows the keys and lets you try each one.

## How the parts fit

We had the parts. This project puts them together.

![You, the assistant, Telekinesis, AT-SPI and the Uno app, in a row. Each talks only to its neighbour.](docs/media/parts.png)

| Part | What we use it for |
| --- | --- |
| [Uno Platform](https://platform.uno) | Draws the mail app, the file explorer and the assistant, and describes them to the system |
| [Our pull request to Uno](https://github.com/unoplatform/uno/pull/24381) | On Linux with X11, that description goes through a backend we contributed: 18 files, reviewed and merged in November 2026. It has known limits, listed there. |
| AT-SPI | The Linux channel that screen readers use: names, roles, places and actions, as a tree |
| [Telekinesis](https://github.com/egarim/telekinesis) | Reads that tree and presses things by name. Its Medium part marks what needs a person. |
| [Microsoft.Extensions.AI](https://learn.microsoft.com/dotnet/ai/microsoft-extensions-ai) | Talks to a small model on your own computer, through OllamaSharp and Ollama. Optional. |
| Azure AI Speech | Your voice to text, and the assistant's voice. With your own key. |

**Is it an agent framework?** No. There is no Semantic Kernel and no Agent Framework in here. Plain C# rules decide first.
Only when they do not understand, the model may pick a meaning from a list. It gets no tools, it may not make up words,
and it can never give the yes for sending.

### Look under the hood

<img align="right" width="440" src="docs/media/hood.webp" alt="The Under the hood window: what was heard, understood, decided and said, and the accessibility tree with new lines marked">

Say “look under the hood”, or run `telekinesis-voice hood`. A window shows what was heard, what was understood, who
decided it, and the app's real tree while it changes.

More: [One front door](docs/press/article-2-how-it-works.md), with what went wrong.

<br clear="right">

## Your app

Does every button have a name?

![The X-ray of a bakery app twice. Left: eight buttons in red, no name. Right: Search, Cart, Add Croissant and so on.](docs/media/names.webp)

We made a check that warns while you build: `Telekinesis.AccessCheck`. The repair is one attribute.

```xml
<Button AutomationProperties.Name="Cart">
```

- **A new app:** [the bakery](examples/README.md), where a button without a name stops the build.
- **An app you already have:** [an experiment](docs/press/article-3-repair-an-app.md). We removed the names from our copy of
  Uno Chefs, a beautiful sample by the Uno team, and put them back: from 6 of 35 to 35 of 35.

## It can be a cat

![Caret, Cat, Ghost, Folder, Toast and a home-made avocado, all with the same face and headset](docs/media/mascots.png)

Say “Be the cat.” Or bring your own. One picture is enough; the assistant adds the face, the arms and the headset.

```bash
telekinesis-voice mascot add pizza ~/Pictures/pizza.png
```

## Try it

You need Linux with an X11 desktop and the .NET 10 SDK. The package is not on NuGet yet, so build it from the code, with
[Telekinesis](https://github.com/egarim/telekinesis) in a folder beside this one:

```bash
tools/pack-tool.sh
dotnet tool install -g TelekinesisVoice --prerelease --source artifacts/tool
telekinesis-voice
```

The first start opens a setup: voice, keys, microphone and looks. Speech needs your own Azure Speech key. Without one,
you type. `telekinesis-voice doctor` says what works on your computer. Then try:

- “Open the message from Mom.” “Tell her I will be there at one.” “Send it.”
- “Save the invoice, and tell me where it is.”
- “Show me what you see.”

**In a browser**, the same mail app runs from the same code, with typed sentences, the X-ray and the hood. There Uno
describes the page to the browser instead of to Linux, and the X-ray reads that. [How to build it](docs/PLATFORMS.md#try-the-web-version).

For less usual phrases, start [Ollama](https://ollama.com) and run
`TELEKINESIS_VOICE_MODEL=granite4:3b telekinesis-voice`.

## Three projects, one idea

> **Move things without touching them.**
> [Telekinesis](https://github.com/egarim/telekinesis): an agent should ask for “the Save button”, not guess at pixels.

> **Agent accessibility is an extension of human accessibility, not a competing parallel system.**
> [Medium](https://github.com/egarim/telekinesis/blob/main/docs/MEDIUM.md): people come first, then the app can say more.

> **Give intelligence senses.**
> [Sentiora](https://github.com/egarim/sentiora-terminal): to act in the world, an agent must first be able to perceive it.

## What it cannot do yet

- **It is a prototype,** not a certified accessibility product. Testing with people who are blind is the next step.
- We went through it with the Orca screen reader ourselves, once. It says every control
  by its name, but it reads a few texts twice when it enters the assistant's part.
- The whole assistant runs on Linux with X11 only. The mail app, typed sentences and the X-ray also run in a browser.
  Windows and macOS have not been tried yet: [the plan](docs/PLATFORMS.md).
- English only.
- The mail is sample mail. Nothing is really sent.
- The confirmation stops an agent that uses the engine as intended. It is no protection against a malicious program.
- Your voice goes to the speech service you set up, only while you hold the keys.

## For developers

| | |
| --- | --- |
| `src/TelekinesisVoice` | The mail app, the assistant, the setup and the X-ray, made with Uno |
| `src/Pathfinder` | A file explorer made with Uno, with a path you can paste into |
| `src/TelekinesisVoice.Core` | What can be done and what is allowed, in plain C# |
| `src/TelekinesisVoice.Agent` | The optional model, through Microsoft.Extensions.AI |
| `src/TelekinesisVoice.Tool` | The `telekinesis-voice` command |
| `examples/` | The bakery |
| `marketing/` | How the films are made, so that anyone can make them again |

```bash
dotnet run --project src/TelekinesisVoice.Conformance -- .   # 52 checks of the core
python3 tools/run_experiments.py                             # the reference model of the rules
tools/demo_check_linux.sh                                    # the real app, through the accessibility tree
```

These were run by the authors, and by nobody else so far.

## Credits and licence

Made for [UNO TANK 2027](docs/UNO-TANK-SUBMISSION.md) by Joche Ojeda, with AI tools that are
[all listed](docs/UNO-TANK-SUBMISSION.md#every-ai-tool-used). Uno Platform has not endorsed it. Bread pictures: Noto Emoji
by Google.

Copyright (C) 2026 Jose Ojeda. The code is public, but this is not an open source licence. It is
[free](LICENSE) for personal use, research, schools, charities, public health and government. Companies need a
[commercial licence](COMMERCIAL.md). Nobody may train AI on this code. The Telekinesis engine has the same terms. The
[example apps](examples/) are under [Apache-2.0](examples/LICENSE), and Telekinesis.AccessCheck is MIT: use those anywhere.
