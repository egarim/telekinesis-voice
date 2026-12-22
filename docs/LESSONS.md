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
- **A slow link makes the first Uno build take ages.** The Linux box restored at ~74 KB/s; building on the Windows
  machine (fast link) found the compile errors in 20 s while Linux kept downloading. Fix errors where it is fast.
- **Debug builds show Uno's developer overlay** (`UseStudio()` under `#if DEBUG`) over the left of the window. Demo,
  screenshots and AT-SPI checks use Release.
- **`pkill -f pattern` over ssh kills the ssh shell itself** when the pattern is in the command line. Use
  `pgrep -f "Name[.]dll"` (the bracket stops the self-match) or a pid file.
- **Python on Windows prints cp1252.** Use `PYTHONIOENCODING=utf-8` for tools that print Unicode.

## Linux accessibility

- **Uno's Skia X11 target publishes a native AT-SPI2 tree** that Orca reads; no bridge needed. Limits from the docs:
  menus, trees and tooltips get a generic role, and each window shows as its own application.
- **A locked desktop ignores synthetic keys** (`xdotool type --window`), but AT-SPI still works:
  `EditableText.set_text_contents` plus `Atspi.generate_keyboard_event(Return)` drove the whole script
  (`tools/atspi_type.py`). The window can still be captured with `import -window <id>`.
- **Don't cap the tree dump too shallow.** Uno nests controls 15–23 levels deep; a depth limit of 14 hid the list
  items and the whole assistant panel and looked like a bug in the app.
- **Collapsed panels stay in the AT-SPI tree with state `showing`** (Uno 7.0.22): Compose's buttons are listed while
  the Message view is shown. Open accessibility finding for issue #11.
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
- **Typed is not voice.** The command box runs the same phrases as speech, but logs them as `Typed` and shows
  "(typed)", so a typed run can never be passed off as a voice run.
- **On Windows, rename-over can fail for long** when a scanner holds the fresh temp file (10 retries did not help).
  The mail store now writes in place and flushes; three conformance runs in a row passed after the change.
