# Roadmap and delivery gates

Start: Dec 22, 2026. Internal deadline: Jan 19, 2027. Official deadline: Jan 20 at 11:59 PM ET. Finalists announced Jan 22; finals Jan 27. All dates are targets, not completion claims.

**Scope gate:** one reliable Uno Mail workflow through voice, visual and structured agent interaction. Calendar, Documents, production installer, external Outlook/Linux automation and local speech are stretch goals. See [submission dossier](UNO-TANK-SUBMISSION.md).

## P0: Dec 22–24 — semantic validation and stack spike
- Freeze first semantic schema, synthetic worlds, 30 scenarios, oracle conditions and voice vocabulary.
- Establish baseline simulation, preserve traces, note what remains untested.
- Use Uno MCP from the first commit/screen; pin Uno 7.x and .NET 10 exact tested versions.
- On Ubuntu 24.04/X11: screen reader Orca and Telekinesis discover and invoke sample control; check dynamic focus, selection and state readback. Native AT-SPI if supported; prior bridge only if needed and eligible.
- Verify Azure STT/TTS using locally configured secrets (no secrets in git); verify hotkey, mic stop and spoken result.
- Submit Step 1 by Dec 24 target; organizer processing may be slower during holidays. Confirm library reuse before entry.
- Go/no-go: one real voice/text command -> current context -> selected action -> independent readback -> spoken result.

## P1: Dec 25–29 — semantic core
Deterministic contextual resolver, state contracts, view/action descriptors, voice menus, navigation stack, scoped aliases, parameter validation, command authorization, confirmation lifecycle, cancellation, evidence. Standard .NET libraries only for core. Generate JSON snapshots and contract checks, not complex UI generation. Integrate with Uno standard controls.

## P2: Dec 30–Jan 5 — assistant
Running Linux-first Uno demo app (installer stretch), accessible settings, explicit listening indicator + tones, optional push-to-talk/toggle, interruptible speech, typed fallback, Azure provider, pluggable local providers and agent planner. Safe mock provider for tests. No default always-listening. Stage 2 screen collage target Dec 30 or as soon as ready.

## P3: Jan 6–10 — sample apps
Mail first: synthetic fixture inbox, search, detail, drafts, compose/reply, archive, simulated send. Calendar small agenda and event draft/save; documents small read/search/edit demo (both stretch). Existing Linux app controlled through native accessibility (stretch). Outlook Web with demo account only if time allows. Submit first ≤90s video (Step 3) when end-to-end verified.

## P4: Jan 11–14 — benchmark and accessibility review
Run shared 30 journeys against runtime, compare semantic vs native-only modes as possible on matched tasks; capture task success, steps, latency, screenshots, tokens and refusals. Real keyboard/Orca testing and voluntary user feedback if feasible, not a claim of accessibility certification. Fix critical defects; verify build on another Uno target if available, label platform limits. Weekly check-ins with organizers.

## P5: Jan 15–19 — submission and product storytelling
Freeze P0 features; polish accessible animation, README, concept, demo, captions. Update build link if eligible, screen collage, 90-second video, short description listing all AI tools. Backup recording. Rehearse two-minute pitch. No fabricated results.

## Phase 2 — after contest (or only when P0 acceptance complete)
- Prerecorded generic voice menu packs, keyed by response ID, locale, voice/version, text and settings. Cache static responses locally; private content excluded by default. Track local counts, character savings, cache hits and latency; opt-in diagnostics. Use paid/authorized Azure tier for distribution or properly licensed local/human recordings. No competing voice model training from Azure output.
- Local STT/TTS and local planner end-to-end, offline model install and failure handling.
- Actual mail transport, expanded apps, Wayland/compositor matrix, Windows/macOS automation, accessibility switch.
- More language packs and prototype design compiler with generated semantic projections.
- Independent usability study with blind/low-vision users and accessibility review.

Cut order if late: documents, Outlook Web, advanced local models, extra languages, polish extras. Never cut confirmation, mic control, accessible status, native semantic readback or accurate demo labeling.
