# Telekinesis Voice

**Build it once with Uno. Everyone can use it. By sight, by voice, or by agent.**

![The mail app, the X-ray, the file explorer and the assistant](docs/media/collage.png)

A small animated assistant floats on your desktop. Hold **F and J** and talk, or type. It opens a message, writes the
answer, saves the photo and shows it to you. It uses apps through the same description a screen reader gets, with no
private door into them. An agent can do the same.

If your mom can use it by voice, an agent can use it too.

## Try it

```bash
dotnet tool install -g TelekinesisVoice --prerelease
telekinesis-voice doctor     # what works on this computer
telekinesis-voice
```

> The package is not on NuGet yet. Until then: `tools/pack-tool.sh`, then
> `dotnet tool install -g TelekinesisVoice --prerelease --source artifacts/tool`.

You need Linux with an X11 desktop and the .NET 10 SDK. Speech needs your own Azure Speech key; `doctor` says where it
goes. Without one, you type. Then say, or type:

- "Open the message from Mom." "Tell her I will be there at one." "Send it."
- "Save the photo and show it to me."
- "Show me what you see." That is the X-ray.
- "Be the cat."

A small local model can help with less usual phrases: `TELEKINESIS_VOICE_MODEL=granite4:3b telekinesis-voice`, with
[Ollama](https://ollama.com) running.

## The keys

| Hold | It means |
| --- | --- |
| F + J | Talk. Let go when you are done. |
| Space + J | Yes |
| Space + F | No |
| F + J + Space | Where am I? |

F and J have the bumps you can feel. The keys work while another window is in front.

## What is in here

| | |
| --- | --- |
| `src/TelekinesisVoice` | The mail app and the assistant, made with Uno Platform |
| `src/Pathfinder` | A file explorer made with Uno, with a path you can paste into |
| `src/TelekinesisVoice.Core` | What can be done and what is allowed, in plain C# |
| `src/TelekinesisVoice.Tool` | The `telekinesis-voice` command |
| [Telekinesis](https://github.com/egarim/telekinesis) | The engine that reads and uses the screen. A separate, older project |
| `marketing/` | How the films are made, so that anyone can make them again |

How it works, and what went wrong: [One front door](docs/press/article-2-how-it-works.md).
Make your own app usable this way: [From 6 of 11 to 35 of 35](docs/press/article-3-repair-an-app.md).

## Rules it keeps

- **It never sends without a yes from a person.** An agent that presses "Confirm send" by itself is refused.
- **It only writes what you said.** A model may choose a meaning from a list. It may not make up words.
- **It checks.** "Saved" means that the file was read back.
- **It listens only while you hold the keys.** The sound goes to the speech service you set up, and nowhere else.
- The mail is sample mail. Nothing leaves the computer.

## What it cannot do yet

- It has not been tested with a screen reader, or by people who use one. It is not a certified accessibility product.
- Linux with X11 only. Uno runs on Windows, macOS, phones and the web too; this assistant has not been tried there.
- English only.
- The confirmation stops an agent that uses the engine as intended. It is no protection against a malicious program.

## Tests

```bash
dotnet run --project src/TelekinesisVoice.Conformance -- .   # 48 checks of the core
python3 tools/run_experiments.py                             # the reference model of the rules
tools/demo_check_linux.sh                                    # the real app, through the accessibility tree
```

They were run by the authors, and by nobody else so far.

## Credits and licence

Made for [UNO TANK 2027](docs/UNO-TANK-SUBMISSION.md) by Joche Ojeda, with AI tools that are
[all listed](docs/UNO-TANK-SUBMISSION.md#every-ai-tool-used). Uno Platform has not endorsed it.

No licence has been chosen for this repository yet, so for now all rights are reserved; see
[LICENSING.md](docs/LICENSING.md). The Telekinesis engine is AGPL-3.0 or commercial.
