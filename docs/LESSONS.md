# Lessons from building the minimum Mail demo

Kept while working, so the next person (or agent) does not repeat the same mistakes. Newest last.

## Tooling

- **Uno docs MCP works without a sign-in.** `https://mcp.platform.uno/v1` answers `initialize`, `tools/list`,
  `uno_platform_docs_search` and `uno_platform_docs_fetch` (argument `sourcePath`, not `url`). `tools/uno_mcp.py`
  calls it with the standard library and logs every call to `evidence/uno-mcp/calls.jsonl`.
- **The `*_rules_init` tools only return "Ok".** The agent and usage rules live in the tool *descriptions*; they were
  saved from there into `evidence/uno-mcp/`.
- **The Uno App MCP (`uno_app_*`) needs an Uno account sign-in**, which is the owner's to do. Until then the running
  app is checked through AT-SPI and screenshots instead.
- **Old `dotnet new` templates pin old Uno.** Templates 7.1.0-dev.81 on the Linux box generated `Uno.Sdk 6.5.31`.
  Check `https://api.nuget.org/v3-flatcontainer/uno.sdk/index.json` and pin the newest stable in `src/global.json`
  (7.0.22 on 2026-12-22).
- **The first build with a new Uno.Sdk restores for minutes.** Run it in the background, not under a short timeout.
- **Python on Windows prints cp1252.** Use `PYTHONIOENCODING=utf-8` for tools that print Unicode.

## Linux accessibility

- **Uno's Skia X11 target publishes a native AT-SPI2 tree** that Orca reads; no bridge needed. Limits from the docs:
  menus, trees and tooltips get a generic role, and each window shows as its own application.
- **The tree is only published when desktop accessibility is on** (`org.a11y.Status` `IsEnabled` or
  `ScreenReaderEnabled`). A headless check must switch it on first.

## Design

- **One boundary is cheap to prove.** Because visual, voice and agent all call `Workspace.Execute`, check D02 can
  compare the three runs byte for byte instead of testing three code paths.
- **"Verified" means read back.** `saveDraft` returns `verified` only after `IMailStore.Reload()` sees the draft;
  the demo panel's "Drafts · Sent" counts are read from `mailbox.json`, not from memory.
- **Dictation must be matched before commands.** "Reply that send it now and confirm" must become text; the resolver
  tries the reply pattern first (held-out check H01).
- **"Latest" removes the ambiguity, "select Javier" keeps it.** Two Javier messages: the latest is m1 by fixture
  order; a bare sender name still asks (S11, H03).

## Evidence

- **Label every result by what ran.** Python reference model, C# core (structured, synthetic), Uno app on Linux
  (live UI), speech service (live audio) are different claims. `tests/csharp-results.json` says its scope in the file.

## 2026-12-24, redesign on the Linux demo machine

- Azure recognition could not work: .NET rejects `codecs=audio/pcm` in a parsed Content-Type. Send it unvalidated.
- With only HDMI output active, the desktop's "default microphone" is a monitor of the speakers. Use the real capture device.
- The built-in microphone gives about 0.6 s of electrical thump after opening. Skip it before saying "speak now".
- A recorder started as a separate program outlives the app if it writes to a file, and keeps the microphone busy. Read it through a pipe.
- Uno 7 on X11: `AutoReverse` and `DisplayArea.Primary` are not implemented; window settings made before the window is
  mapped are lost; the window's root panel is repainted in the theme colour after start, which hides transparency.

## 2026-12-24, Telekinesis drives the app

- Uno 7 on Linux keeps the buttons of a collapsed panel in the accessibility tree, and they work. Take the panel out of its parent (`OnScreen.cs`).
- Uno answers "done" to *select* on a `ListViewItem` that is itself an item of the list, and selects nothing. The row needs its own automation peer (`MessageItem`).
- An answer of "done" is not a result. Read the screen or the disk after every action.
- Automation ids are not published on Linux (`AccessibleId` is empty), so names must be good and unique per view.
- LibreOffice Writer can be written in and read back through the same tree with no work on its side. A Calc cell does not accept text that way.

## 2026-12-25, packaging and filming

- An Uno desktop app does not need to be a tool itself. A small starter is the .NET tool, and the published apps travel
  beside it. Two Uno apps of the same version can share one folder, which halves the package.
- A started app must be let go completely (`setsid`, its messages into a file), or closing the terminal closes it.
- Do not look for `dotnet` on the PATH. The running .NET knows where it is.
- Unknown words after `telekinesis` start the MCP server and wait, silently. A script then hangs. Fixed in the engine: they are refused now.
- Resample speech with a real filter before recognition, and test each line against the recogniser before filming.
