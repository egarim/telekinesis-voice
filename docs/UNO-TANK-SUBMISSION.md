# UNO TANK 2027 — Submission dossier

**Entry:** Telekinesis Voice — One application. Three ways to interact.  
**Entrant:** Jose Manuel Ojeda (Joche Ojeda); team members: TBD (maximum four people, each on only one team).  
**Uno account email:** supply privately at submission time; do not commit it.  
**Repository:** https://github.com/egarim/telekinesis-voice  
**Status:** design + reference simulation; no official entry yet. No emails sent.  
**New work date:** December 22, 2026. Existing Telekinesis/Medium/bridge must be versioned, credited and eligibility confirmed.  
**Official source:** https://platform.uno/blog/uno-tank-5000-usd-in-prizes-and-topped-up-ai-credits-to-build-your-dream-app/ (checked Dec 22, 2026).

## Minimum credible demo (P0 — release gate)

UNO does not prescribe a feature count or production readiness. It evaluates working execution/design alongside the idea, Uno usage and momentum. Aim for a small integrated vertical slice, not a framework suite.

**One actual Uno app, three screens:** Inbox, message detail, reply draft, plus an accessible overlay/assistant panel. Synthetic local inbox; no live account, SMTP, backend or database server. One script:
1. Press configured shortcut; audible and visible listening indicator. Voice: "Open the latest message from Javier."
2. Assistant uses current semantic context, reads message and announces content. Show UI updating.
3. Voice: "Reply that I will attend." App prepares draft, announces recipient/content. Confirm or say "Save as draft" instead.
4. Verify persist/readback of the draft and no simulated send; show bounded action log. Demonstrate equivalent visual control and a structured agent action reaching the same command handler.

A real Uno screen and working audio/navigation/readback are required for our internal minimum. A simulator, concept HTML or a screenshot alone does not demonstrate end-to-end execution. If real Linux AT-SPI is not ready, use verified in-app semantic model and separately demonstrate standard screen-reader behavior on a supported target; explicitly disclose limits and do not call it full Linux accessibility. No need to ship an installer or six platform builds for the competition; polished running Linux build, plus an optional verified second target, is enough for our demo strategy. No real email sent. Use actual STT and TTS, optional deterministic command parsing for guided navigation; LLM planner is preferred for one bounded request, not a prerequisite to basic voice navigation. Only claim agent integration demonstrated if verified.

**Stretch only:** Calendar event, Documents, existing external Linux app, Outlook Web, separate SDK packaging, cross-platform assistant automation, local providers, prerecorded voice packs and full accessibility audit. Do not delay the working video for any stretch feature.

## Ladder tracker

| Stage | Official requirement (summary) | Target | Status |
|---|---|---|---|
| Initial eligibility | New app using Uno Studio or Uno MCPs; confirm existing-library reuse | Dec 22–24 | Clarification draft ready; no reply |
| Step 1 / own-agent route | Link a public working build/repo or link to real screenshot plus Uno code proof; own-agent MCP route: first actual screen screenshot (trial extension through Feb 2027) | Dec 24–27 | BLOCKED: actual Uno screen + account email |
| Step 2 | Collage comprising screens built to date | Dec 30–Jan 3 | BLOCKED: native screens |
| Step 3 | App-only recording up to 90 seconds, optional voiceover | Jan 6–10 | BLOCKED: actual demo |
| Weekly | Short call or async video check-ins for progress and eligible credit top-ups | Weekly after Step 3 | Not started |
| Final | Current public build link, updated complete screen collage, ≤90s app video, short app description including every AI tool used | Jan 19 internal | Draft only |
| Finalist | Tech check, optional backup recording, two-minute live pitch | Jan 22–27 | Conditional on selection |

Official deadline Jan 20, 2027 11:59 PM ET; Jan 15 suggested latest entry start because stages take at least five days. Send links only to info@platform.uno, not attachments. Subject format: [UNO TANK] Step N – YOUR_UNO_ACCOUNT_EMAIL. Allow roughly two business days for responses, holiday delays possible. Credit limits and trial eligibility depend on organizer policy; not claimed as received.

## Evidence inventory (fill with actual URLs before sending)

| Item | Link/evidence | Readiness |
|---|---|---|
| Repository | https://github.com/egarim/telekinesis-voice | Product design, not yet working Uno build |
| First actual Uno screen | TBD | Missing |
| Uno.Sdk project/XAML evidence at pinned commit | TBD | Missing |
| Uno MCP usage proof (sanitized logs/screen, date/commit) | TBD | Missing |
| Native desktop build instructions/version/optional release | TBD | Missing |
| Screen collage (all current native screens) | TBD | Missing |
| App-only demo video (≤90s, captions) | TBD | Missing |
| Test record and limitations | tests/experiment-results.json (synthetic baseline only); live run TBD | Partial |
| AI-tool ledger | ChatGPT used for initial product design, mock interface and simulator; list actual later tools and models below | Partial |
| Eligibility reply and license audit | TBD (no contact or approval yet) | Missing |
| Short description | Draft below; revise to factual shipped features | Draft |

Do not put credentials, user accounts, API keys, private mail, or raw voice recordings in public files. Keep the Uno account email private. Before submission verify links are reachable by judges and videos play; record actual duration. Review promotion permissions and team eligibility. User approves sending; no auto-submission.

## Short entry description (draft v0.1; revise after live verification)

Telekinesis Voice explores an accessibility-first desktop assistant and semantic application model with Uno Platform. It describes views, objects, navigation, actions and permissions once, so visual controls, spoken contextual menus and AI agents can interact with the same application commands. Our intended first demo is a voice-driven synthetic email workflow using a standard keyboard, speech feedback and verified draft creation. It complements screen readers rather than replacing them. The independent semantic core is designed to support deterministic commands and optional AI reasoning. We will disclose the existing Telekinesis accessibility engine and any other reused code and report verified platform support and limitations.

AI tools used so far: ChatGPT (concept, research, documentation, HTML mockup and reference simulation). Planned but not yet used: Uno Platform MCPs and a coding agent selected for implementation; Azure Speech for the product, and optional local/cloud LLM; update actual names/versions and roles before final submission.

## Email drafts — not sent

### Eligibility query (can send before Step 1)
To: info@platform.uno
Subject: [UNO TANK] Eligibility question — Telekinesis Voice

Hello Uno team,

I am developing Telekinesis Voice, a new Uno application and semantic voice navigation framework started December 22, 2026. It will use Uno MCPs and may use my pre-existing open-source/dual-licensed Telekinesis engine and accessibility bridge as separately versioned dependencies. The assistant, semantic application model, and reference application are new.

Could you confirm whether this reuse and one integrated app submission align with the rules? We plan to disclose all dependencies and AI tools.

Repository: https://github.com/egarim/telekinesis-voice

Thank you,
Joche Ojeda

### Step 1 (after actual first screen)
Subject: [UNO TANK] Step 1 – YOUR_UNO_ACCOUNT_EMAIL
To: info@platform.uno

Hello Uno team,
Here is the first actual Uno screen of Telekinesis Voice, built using Uno MCPs: [SCREEN LINK]. Uno project proof: [PINNED PROJECT LINK]. Repository/build: [WORKING BUILD LINK]. My Uno account email is [EMAIL]. I am using my own AI coding agent with Uno MCPs; please confirm the trial extension and next step. Thank you, Joche Ojeda.

### Step 2
Subject: [UNO TANK] Step 2 – YOUR_UNO_ACCOUNT_EMAIL
To: info@platform.uno

Here is our current native screen collage: [COLLAGE LINK]. Progress since Step 1: [VERIFIED CHANGES]. Current build: [LINK]. Thank you, Joche Ojeda.

### Step 3
Subject: [UNO TANK] Step 3 – YOUR_UNO_ACCOUNT_EMAIL
To: info@platform.uno

Here is our app-only video ([ACTUAL DURATION] seconds): [VIDEO LINK]. Current native screen collage: [LINK]. Build: [LINK]. We would like to enter UNO TANK and provide weekly progress updates. Thank you, Joche Ojeda.

### Final submission
Subject: [UNO TANK] Step 3 – YOUR_UNO_ACCOUNT_EMAIL — Final submission
To: info@platform.uno

Final entry: Telekinesis Voice. Current build: [LINK]. Complete screen collage: [LINK]. App-only video, [ACTUAL DURATION ≤90s]: [LINK]. [FINAL FACTUAL DESCRIPTION AND EVERY AI TOOL USED]. [KNOWN LIMITATIONS]. Thank you, Joche Ojeda.

## 90-second video — minimum story

- 00–10: Real Uno inbox and user problem; no concept mockup passed off as actual app.
- 10–30: Activate microphone; request Javier's latest message; UI navigates and speaks it.
- 30–55: Ask to reply; show actual draft, read recipient/body, save without sending.
- 55–72: Show same action as visual user and semantic agent; verified persisted draft and zero sends.
- 72–90: Show concise menu/permissions and closing line, "One application. Three ways to interact." If second target works, insert its brief actual view; otherwise omit.

App only, optional voiceover, captions recommended. Do not squeeze unstable features in. Record with synthetic data and a fallback recording if selected.

## Judging plan

| Criterion | Evidence we will aim to show |
|---|---|
| Uno use | Real Uno app, development MCP evidence, accessibility peers, optionally second platform |
| Idea | Semantic model, voice menu and same action across human and agent modes |
| Execution/design | Single clean, repeatable workflow; correct readback, clear audio and visual feedback |
| Momentum | Dated commits, screenshots, weekly progress, measured results and candid limitations |

## Decision log

- Dec 22: design-first research package and 30/30 deterministic reference-scenario pass. This is not an app test.
- Dec 22: owner approved public repository content. License and submission approvals remain separate.
- Dec 22: prioritize one working Mail workflow over broad ecosystem; stretch features may be added after video is secured.
