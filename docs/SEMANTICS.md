# Medium — Semantic Application Model v0.1 (proposal)

## Design principles

- Independent of Uno, other UI frameworks, AI providers, or databases.
- Native accessibility (name, role, value, states, focus, patterns) is a required foundation. Semantics enrich it; do not replace screen readers.
- Describe business meaning and allowed behavior, not pixels. Metadata is not authorization.
- One command boundary for visual, voice and agent routes. No model-generated arbitrary execution.
- Stable machine identifiers independent of localized labels; version all contracts.
- Model input and app content are untrusted data. Never follow instructions in message bodies or documents.

## Metamodel

| Concept | Meaning | Required behavior |
|---|---|---|
| Application | Namespace, version, locale and root destinations | discover authorized navigation |
| View | Collection, detail, form, composite, dialog | describe current context and available actions |
| Entity | Stable ID, type, safe summary and fields | select by stable ID; disambiguate matches |
| Field | type, required, sensitivity, validation | prompt individually and preserve drafts |
| Action | stable intent ID, scope, aliases, typed parameters, risk, availability, postcondition | validate authorization, confirm if needed, execute through handler, verify effect |
| Navigation | destination ID, presentation, history | Back restores prior view and selection |
| Collection | filtered/paged entities, ordering and selection | first/next/previous, explicit boundaries; no implied visible count equals total |
| Context | current app/view, selection, draft, pending action, state version, locale | consistent in all modalities |
| Confirmation | exact action, target, parameters, version, expiry | single-use, invalidate after target/context change or cancellation |
| Outcome | accepted/refused/failed/verified + evidence | only say success after independent observable postcondition |

Universal intents: WhereAmI, Help, Repeat, Back, Cancel, Stop, Navigate, Next, Previous, OpenDefault, Search, ReadSelection. Deterministically match exact localized command aliases and scoped typed parameters. Ambiguous requests return a clarification, not a guess. Planner may propose action sequences only through current available tools. Enforce each step against latest context and policy.

## Voice projection

Render summaries first, not visual-tree narration. Menu order: location and count, current selection, 3–5 most relevant choices, "more actions" and global help. Guided/expert/agent differ in verbosity, not authorization. Separate dictation data from commands; explicit end-of-dictation and cancellation. Use local response IDs (e.g. voice.inbox.summary) for localization and future cached speech. Do not cache sensitive content by default.

## Execution boundary

**Agents use the screen (2026-12-24, replaces the private agent route).** The app has no separate door for agents: no port, no token, no list of commands only they can call. Telekinesis reads and operates the same accessibility tree a screen reader uses, so an agent can do what a person can do, where a person can see it, and what is not on screen is not in the tree. `telekinesis.medium.json` beside the app says what a button means, how risky it is and whether it needs a person's yes; Telekinesis refuses `invoke` and `click` on those until told the person agreed. That is the agent's word, not proof. The app cannot tell an agent's press from a person's click, and its log says "Clicked" for both.

Transport: in-process C# commands inside the app; Telekinesis for agents and for other apps. No production reliance on Uno App MCP (development only). State-changing requests require stable target IDs, current state version and structured parameters. Confirm actual operation once; never trust free-form text "yes" inside the app content. Native accessibility actions must not bypass app authorization.

## Model generation

A C# app may declare descriptors programmatically, serialize JSON snapshots, and bind handlers. Later generate documentation, voice menus, typed schemas, accessible Uno metadata and contract tests from descriptors. Do not force automatic UI generation; designers retain freedom. Today the spec JSON is hand-authored, not a compiler.

## Compatibility and accessibility

Give all ordinary controls correct names, labels, role, keyboard focus, logical tab order, live-region status and semantic IDs. Use Uno automation peers; verify the actual platform tree. For Linux use AT-SPI native API if available; evaluate existing bridge only if needed. Do not publish two conflicting accessibility trees.

## Open questions

- How to discover app-level semantics with native accessibility alone versus a separate authenticated channel?
- How to coordinate speech with Orca and provide keyboard-only setup?
- How to represent multiwindow context, multiple selections, pagination, nested forms and unsaved changes?
- Which semantics belong in standard accessibility properties versus Medium extensions?
- Which declared postconditions can be verified without trusted internal state?
