# Evidence — what ran, and what kind of result it is

Every result here says which of these it is. Nothing in this folder is a human test, a real mail account or real
speech recognition.

| Label | Meaning |
|---|---|
| **Reference model (simulated)** | `tools/run_experiments.py`, Python, structured actions only |
| **C# core (simulated)** | `src/TelekinesisVoice.Conformance`, structured actions and deterministic phrases on the C# core, no UI |
| **Live app, Linux (live UI, typed input)** | the Uno app running on X11; commands entered through AT-SPI into the typed command box; no microphone |
| **Live voice** | microphone → speech service → app. **Not run yet** (no Azure Speech key on the machine) |
| **Screen reader (Orca) listening test** | **Not run yet** (needs an unlocked session with audio) |

## 2026-12-22

- Reference model (simulated): 30/30 (`tests/experiment-results.json`).
- C# core (simulated): 38/38 on Windows (.NET 10.0.400) and on Ubuntu 24.04 (.NET 10.0.116): 30 shared scenarios,
  1 spec-parity check, 2 demo checks, 5 held-out safety checks (`tests/csharp-results.json`). Resolver p95 well
  under 0.01 ms.
- Live app, Linux (live UI, typed input): `tools/demo_check_linux.sh` → `linux/transcript.txt`.
  Three phrases ("open the latest message from Javier", "Reply that I will attend.", "Save as draft.") gave
  `mailbox.json` with **1 draft to Javier, "I will attend.", in reply to m1, and 0 sent**. The agent route refused
  `saveDraft` and `confirm` outside their view, returned 401 without the token, and its token file is mode 600.
  Screenshots: `linux/01-inbox.png`, `linux/02-draft-saved.png`.
- Accessibility tree (live, AT-SPI2 on X11): `linux/atspi-tree.json`. Named controls, list items
  ("From Javier: Friday meeting"), headings, microphone state and command box are exposed. Finding: controls of
  collapsed panels are still listed with state `showing`.
- Uno docs MCP: calls logged in `uno-mcp/calls.jsonl`; rules and accessibility pages saved beside it.
