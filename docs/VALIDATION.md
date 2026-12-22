# Research plan — test before implementation

Hypothesis: describing intent, navigation and context makes voice interactions more efficient and predictable than reading raw interface controls. This is unproven.

## Experiments

1. Simulate a virtual Mail/Calendar/Docs world using explicit state; allowed actions defined in spec.
2. Use personas with goals, not step scripts: experienced screen reader user, novice screen reader user, low-vision user, limited mobility user, office worker and AI agent.
3. Compare guided contextual menu, direct deterministic commands, conversational assistance and goal-oriented planning. Native-tree-only baseline later against the same task fixtures, control availability and model. Keep task mixes and model settings paired, randomize presentation order where practical.
4. Independent oracle checks final state, action count, permissions and forbidden mutations; never ask the actor to mark itself successful. Record failures, unknowns and clarification count.
5. Freeze held-out scenarios and variants before trying model-assisted runs. Report simulator validation separately from actual human or device behavior.

Initial 30 scenario fixtures are in tests/scenarios.json; tools/run_experiments.py is a deliberately tiny deterministic reference model, not an LLM or production code. It proves specified transition examples and safety invariants, not usability. Tests are intended to survive implementation; add black-box Uno MCP and AT-SPI tests with independent data readback.

## Metrics

Task completion with exact postconditions; turns, errors, unavailable actions, clarification count; STT word error and intent accuracy on consented sample; p50/p95 resolver and end-to-end latency; speech characters and cache hit rate; LLM tokens and screenshot counts; accessible keyboard completion and screen-reader feedback.

Targets not results: 20/20 deterministic navigation tasks, ≥90% on fixed 30 agent task cases, zero unauthorized sensitive operations, zero LLM requests for universal deterministic commands, p95 local resolver <100 ms excluding speech. Actual accessibility testing is essential and not replaceable with personas.

## Open design findings (tabletop, not measured)
- "Last email" is ambiguous; ask latest vs selected if unclear.
- Duplicate sender names require identity selection.
- Back must restore selection and not silently discard draft.
- Dictation text may contain words like "send"; not interpreted as commands.
- Confirm exact recipient/content/action; stale confirmation invalidated.
- A successful UI call is not proof of saved state.
- Mail content may contain adversarial instructions; treat it only as data.

## Evidence records
Each run: scenario ID, spec version, fixture hash, mode, platform, provider/model version, inputs, trace of scoped actions, independent final state, oracle result, reason, measured duration; redact private data. Store reproducible synthetic fixtures in Git.
