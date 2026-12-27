# Licensing and contest compliance — decision record

**Decided by the owner on December 27, 2026, and in force now:** Telekinesis Voice and, from 0.10.0, the Telekinesis engine are
free for noncommercial use (PolyForm Noncommercial 1.0.0 with a rule against AI training), or commercial. Telekinesis.AccessCheck
is MIT. The example apps stay Apache-2.0. This replaces the decision below. What was public before keeps the licence it had. Still
open: a review by a lawyer, above all of the rule against AI training, and whether the Azure plan allows commercial use.

**Decided by the owner on December 25, 2026:** Telekinesis Voice is AGPL-3.0 or commercial, copyright Jose Ojeda. The example
apps are Apache-2.0. See [LICENSE](../LICENSE) and [COMMERCIAL.md](../COMMERCIAL.md). The proposal below is kept as it was; where
it says something else, the decision counts. Still open: a review by a lawyer, and whether the Azure plan allows commercial use.

Status of the proposal: replaced by the decision above.

Official rules permit private projects and existing open-source libraries, but require a genuinely new app begun after launch. Owner retains ownership; entry allows promotion of the submission. Do not submit existing Telekinesis as the new app. Record upstream version hashes and new-app start date, attribute all libraries and AI tools, and obtain organizer confirmation regarding our own pre-existing engine and SDK code.

Proposed:
- Independent new semantic contracts/runtime and Uno adapter: Apache-2.0.
- New sample apps: Apache-2.0.
- Assistant distribution: decide after dependency/license audit; commercial option may require separate authorization.
- Existing Telekinesis: unchanged AGPL-3.0 + commercial license per its COMMERCIAL.md. Keep independently licensed engine behind an explicit adapter and comply with applicable source obligations or obtain commercial authorization. IPC alone is not a legal guarantee of independence.
- Existing Medium and Uno bridge: audit file-level and dependency licenses before copying or redistribution. Do not relicense existing work.
- Uno platform: Apache-2.0; Studio/MCP developer tools have separate terms. Use official tools during development, never depend on development MCP in production.
- Azure Speech: commercial output rights for prebuilt neural voices under paid TTS tier per Microsoft Product Terms; confirm plan before shipping recorded packs. Never train a competing speech model from Azure output. Local models/voices have separate license terms; verify each artifact.

Sources:
- https://platform.uno/blog/uno-tank-5000-usd-in-prizes-and-topped-up-ai-credits-to-build-your-dream-app/
- https://github.com/egarim/telekinesis/blob/main/COMMERCIAL.md
- https://platform.uno/docs/articles/get-started-licensing.html
- https://www.microsoft.com/licensing/terms/product/MicrosoftAzure/all
- https://platform.uno/mcp/

This proposal granted no licence. The rights holder approved the licence above on December 25, 2026.
