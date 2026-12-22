# Factory handoff

Build the new application, not the old engine. Start with README.md, docs/PRODUCT.md, docs/SEMANTICS.md, docs/ROADMAP.md, docs/VALIDATION.md, docs/LICENSING.md and spec/application.json. Read existing Telekinesis Medium documentation before designing extensions; reuse only approved, pinned dependencies. Owner approved publication of this starter package on Dec 22, 2026; license grant and contest submission remain unapproved. Read docs/UNO-TANK-SUBMISSION.md for the minimum demo gate.

1. Run the specification simulator and retain baseline results. Review missing transitions and challenge tests; do not treat simulator pass as runtime proof.
2. Open P0 issue for exact Linux/Uno/AT-SPI/Orca and Azure smoke test. Capture real logs and screenshot; pin versions; fail honestly. If using Uno MCP, demonstrate verified live app state and keep developer MCP out of runtime.
3. Implement framework-neutral C# core, unit tests, typed parameter validation, authorization and cancellation. Bring the existing scenarios into C# test harness.
4. Build one integrated Uno Mail demo and assistant panel first. Preserve visual, voice and agent equivalence with no privileged bypass. Use sample data only.
5. Add Calendar and Documents as time permits; implement actual voice provider adapters and deterministic fallback.
6. Publish evidence per work package: commit SHA, version, test commands, counts, screenshots, actual verified vs simulated results. Update roadmap, close completed issues only with evidence.
7. Freeze scope and produce actual demo assets by Jan 19. Do not submit or publish externally without owner's separate review.

Owner must approve: future repo visibility changes, license grant, organizer communications, paid Azure provisioning, recording/publication of user research, actual external submission. Use encrypted/local secret config on developer machine, never GitHub files or logs.
