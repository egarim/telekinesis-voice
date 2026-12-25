# UNO TANK 2027: everything to send

**Entry:** Telekinesis Voice. *Apps you can use with your eyes closed. Made with Uno. By sight, by voice, or by agent.*
**Entrant:** Joche Ojeda. Team: one person so far (up to four are allowed, each on one team only).
**State:** nothing has been sent. **Rules read again on December 25, 2026** at the
[official page](https://platform.uno/blog/uno-tank-5000-usd-in-prizes-and-topped-up-ai-credits-to-build-your-dream-app/).

## The rules, short

- A **new** app, started after the launch, built with Uno Platform, using Uno Platform Studio **or** Uno Platform MCPs.
  Open source libraries are allowed.
- Mail to `info@platform.uno`, subject `[UNO TANK] Step 1 – your@email.com` (change the number). **Links only, no
  attachments.** Each step takes them up to two business days.
- Ladder: Step 1 qualify, Step 2 collage of every screen, Step 3 a film of the app only, up to 90 seconds, voice-over
  allowed. After Step 3 a weekly check-in, by call or a short film.
- With your own agent and the Uno MCPs: a screenshot of the first screen extends the free MCP trial through February
  2027, and "jump into the ladder at Step 2".
- **January 15**: last sensible day to join. **January 20, 11:59 pm ET**: final. **January 22**: five finalists.
  **January 27**: two minutes live at UNOCONF, and the audience votes.
- Judged equally on: use of Uno Platform, the idea, execution and design, momentum over the weekly check-ins.
- What you build stays yours.

## What is ready

| Needed | Where | State |
| --- | --- | --- |
| First screen | `docs/media/first-screen.png` | Ready |
| Proof that Uno is behind it | `src/TelekinesisVoice/TelekinesisVoice.csproj`, `src/global.json` (Uno.Sdk 7.0.22) | Ready |
| Proof that the Uno MCP was used | `docs/proof/uno-docs-mcp-calls.jsonl`, 10 calls to the Uno docs MCP on December 22 | Ready. The Uno **App** MCP needs a sign-in and was not used yet |
| Collage of every screen | `docs/media/collage.png` | Ready |
| Film, up to 90 seconds, app only | `artifacts/films/contest.mp4` (89 seconds) | Ready, needs a public link |
| Public build | [In the browser](https://egarim.github.io/telekinesis-voice/app/), this repository, and the `TelekinesisVoice` package | Online, except the package: it needs a NuGet publish |
| Short description with every AI tool | Below | Ready |
| Two-minute pitch | [DEMO.md](DEMO.md) | Ready |
| More films, articles, posts | [press/](press/), `artifacts/films/` | Ready, not posted |

**Only the owner can do these:** say yes to publishing, put the films at a public address, sign in with the Uno account,
choose a licence, send the mails, and do the weekly check-ins.

## Short description

> Telekinesis Voice is for people who cannot see the screen well, or not at all, or who cannot use a mouse. It is a mail
> app, a file explorer and a small animated assistant, all made with Uno Platform. You can
> click them. You can hold two keys and talk to them. Or an agent can use them. All three go through the same front door:
> the accessibility tree that Uno publishes, the one screen readers use. There is no private route for the agent.
>
> Say "show me what you see" and an X-ray shows that tree on top of the app, with everything that has no name in red. We
> used it on Uno Chefs too: 6 of 11 controls on its home page had a name, and after a repair in the markup alone, 35 of
> 35 do. Sending a message always needs a yes from a person, and an agent that tries to press the button itself is
> refused.
>
> On Linux, Uno publishes that tree through a backend we contributed to Uno Platform earlier (pull request 24381).
>
> The app is new, begun on December 22, 2026. It uses our older open source engine, Telekinesis, as a library. The
> whole assistant runs on Linux with X11. The mail app and its X-ray also run in a browser, from the same code. It works
> with sample mail. We tried it with the Orca screen reader ourselves; people who are
> blind have not tested it yet.
>
> AI tools: see the list below.

## Every AI tool used

| Tool | For what |
| --- | --- |
| Claude Code, with Claude Opus models | Code, tests, texts, editing of the films |
| ChatGPT | The first concept, documents and mock-up |
| Uno Platform docs MCP | Rules and documentation of Uno, while building |
| Azure AI Speech | In the app: speech to text, and the assistant's voice. In the films: the person and the narrator |
| Microsoft.Extensions.AI and OllamaSharp | In the app, optional: the code that talks to the local model |
| Ollama with a local model | In the app, optional: less usual phrases. Compared: Granite 4 3B, Qwen 2.5 3B, Qwen 3.5 2B and 4B, Llama 3.2 3B |

Not AI: Remotion and FFmpeg for the films, eSpeak NG for the voice of the screen reader. Older work of ours, used as a library: Telekinesis (AGPL-3.0 or commercial).
For the comparison only: Qwen 2.5 3B has a research licence, so the app does not come with it or suggest it.

## Mails, ready to send

Fill in `YOUR_UNO_ACCOUNT_EMAIL` when sending. Do not write it in this file.

### 0. A question about the rules

> **Subject:** [UNO TANK] Question about a library, Telekinesis Voice
>
> Hello Uno team,
>
> I am building Telekinesis Voice for UNO TANK: a mail app, a file explorer and a voice assistant, all new and made with
> Uno Platform since December 22, 2026, with my own AI agent and the Uno MCPs.
>
> The assistant uses Telekinesis, an open source engine I wrote earlier (AGPL-3.0 or commercial), as a separate library.
> Is that fine under "you can use open-source libraries"? And may the apps and the assistant be one entry?
>
> I also repaired accessibility names in a copy of your Uno Chefs sample to show the tools. I would be happy to offer
> that as a pull request, if you want it.
>
> Code: https://github.com/egarim/telekinesis-voice
>
> Thank you, Joche Ojeda

### 1. Step 1

> **Subject:** [UNO TANK] Step 1 – YOUR_UNO_ACCOUNT_EMAIL
>
> Hello Uno team,
>
> This is the first screen of Telekinesis Voice, built with Uno Platform MCPs and my own agent, Claude Code:
> https://github.com/egarim/telekinesis-voice/blob/main/docs/media/first-screen.png
>
> The project file: https://github.com/egarim/telekinesis-voice/blob/main/src/TelekinesisVoice/TelekinesisVoice.csproj
> The calls to the Uno docs MCP: https://github.com/egarim/telekinesis-voice/blob/main/docs/proof/uno-docs-mcp-calls.jsonl
>
> My Uno Platform account is YOUR_UNO_ACCOUNT_EMAIL. Could you extend the MCP trial? I will continue with Step 2.
>
> Thank you, Joche Ojeda

### 2. Step 2

> **Subject:** [UNO TANK] Step 2 – YOUR_UNO_ACCOUNT_EMAIL
>
> Every screen so far:
> https://github.com/egarim/telekinesis-voice/blob/main/docs/media/collage.png
>
> New since Step 1: the assistant that floats on the desktop, the setup, the X-ray, the window that shows what happens
> under the hood, the file explorer, an install as a .NET tool, and the mail app with its X-ray in a browser.
>
> Thank you, Joche Ojeda

### 3. Step 3

> **Subject:** [UNO TANK] Step 3 – YOUR_UNO_ACCOUNT_EMAIL
>
> The app in 89 seconds: FILM_LINK
> Build and install: https://github.com/egarim/telekinesis-voice
>
> The voices in the film are computer voices, the waiting time is cut, and nothing is sped up.
> I would like to enter, and to send a short film every week.
>
> Thank you, Joche Ojeda

### 4. Final, by January 19

> **Subject:** [UNO TANK] Final submission – YOUR_UNO_ACCOUNT_EMAIL
>
> Try it in a browser: https://egarim.github.io/telekinesis-voice/app/
> Build: https://github.com/egarim/telekinesis-voice
> All screens: https://github.com/egarim/telekinesis-voice/blob/main/docs/media/collage.png
> Film, 89 seconds: FILM_LINK
>
> SHORT DESCRIPTION AND THE LIST OF AI TOOLS, FROM ABOVE
>
> Thank you, Joche Ojeda

The page does not say which step number the final mail should carry. Ask in the weekly check-in.

## Plan

| When | What |
| --- | --- |
| Dec 25 to 27 | Owner looks at everything. Push, publish the package, send 0 and 1 |
| Dec 28 to Jan 2 | Step 2, then Step 3. Post the first films |
| Each week in January | Check-in with one new thing: screen reader test, Windows, a real microphone film |
| By Jan 19 | New collage and film if the app changed, final mail |
| Jan 22 to 27 | If chosen: tech check, backup film, pitch |

## Where we are weak, and what would help most

- **Use of Uno Platform** is judged on cross-platform reach. We have Linux and, since December 25, the web. Windows and
  macOS are planned with dates in [PLATFORMS.md](PLATFORMS.md).
- **Uno App MCP and Studio** are not used yet. They need the owner's sign-in.
- **Nobody who is blind has tried it.** We ran Orca ourselves, once, and repaired what we heard. One honest session is worth more than any film here.
