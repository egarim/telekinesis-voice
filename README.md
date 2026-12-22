# Telekinesis Voice

**One application. Three ways to interact.**

Visual interfaces for sighted users. Structured voice menus for people who prefer or need audio. Semantic capabilities for AI agents.

Telekinesis Voice is a proposed accessibility-first desktop assistant and application SDK, built around Uno Platform and the Telekinesis ecosystem. It is a new application for UNO TANK 2027, not a renamed submission of our existing automation engine.

[Product vision](docs/PRODUCT.md) · [Explore the concept](concept/index.html) · [Semantic contract](docs/SEMANTICS.md) · [Development roadmap](docs/ROADMAP.md) · [UNO TANK submission](docs/UNO-TANK-SUBMISSION.md) · [Acceptance experiments](docs/VALIDATION.md)

> **Status — design and research prototype.** The concept is interactive but does not use a microphone or execute real desktop operations. The native Uno implementation has not yet been built. Test results from the specification simulator are distinct from runtime, accessibility and user-study evidence.

## Why now?

A person who needs to interact without looking at a screen should not have to reconstruct a complicated interface from hundreds of narrated controls. An agent should not need to guess which pixels constitute an action. Developers already know the intent, navigation and available operations of their applications. That meaning can be explicitly described once.

| For people | For developers | For agents |
|---|---|---|
| Navigate through contextual spoken menus and natural-language requests | Declare views, actions, objects and rules once | Discover structured capabilities, context and outcomes |
| Use ordinary keyboards and optional accessibility switches | Keep existing Uno visual UI and accessibility peers | Execute bounded operations with confirmation and verification |
| Retain control over microphone, speech and autonomy | Validate the design before designing screens | Avoid screenshots where semantic control is sufficient |

## The product

- **Voice:** installable Linux-first Uno assistant, animated ghost, speech input/output, keyboard activation, action review and cancellation.
- **Medium:** framework-neutral Semantic Application Model, deterministic navigation, voice menu projection and agent contracts.
- **Uno adapter:** projects semantic metadata onto accessible Uno UI and binds authorized semantic actions to the application's commands.
- **Reference applications:** Mail (minimum entry, one reliable voice workflow); Calendar and Documents are stretch demonstrations.
- **Telekinesis adapter:** uses existing native accessibility automation for applications that do not adopt Medium.

```mermaid
flowchart TD
 A[Application semantic model] --> B[Visual Uno interface]
 A --> C[Contextual voice menus]
 A --> D[Structured agent tools]
 B --> E[Common command and authorization boundary]
 C --> E
 D --> E
 E --> F[Application state and outcome evidence]
 G[Existing apps] --> H[Telekinesis native accessibility adapter]
 H --> E
```

The native accessibility tree is the baseline, not replaced. App metadata enriches it with business intent; voice commands must never bypass app authorization.

## Start here

1. Open `concept/index.html` locally in a browser for the interactive product walkthrough.
2. Read [PRODUCT.md](docs/PRODUCT.md) and [SEMANTICS.md](docs/SEMANTICS.md) before implementation.
3. Run the offline, standard-library-only specification simulator: `python3 tools/run_experiments.py`.
4. Follow [ROADMAP.md](docs/ROADMAP.md), development instructions in [AGENTS.md](AGENTS.md), and [HANDOFF.md](HANDOFF.md).

## Competition

New application work starts after December 18, 2026. The minimum entry is one actual Uno Mail workflow, not all proposed apps. See the [submission dossier](docs/UNO-TANK-SUBMISSION.md) for the release gate and the required materials. Target submission January 19, 2027; official deadline January 20 (11:59 PM ET). Finalist selection January 22; finals January 27. Use Uno Studio or Uno MCPs from the first screen. The competition accepts private projects, but requires the application to be new. Confirm reuse of our existing libraries and license boundaries with organizers before submission.

[Official competition announcement](https://platform.uno/blog/uno-tank-5000-usd-in-prizes-and-topped-up-ai-credits-to-build-your-dream-app/)

## Licensing proposal — not adopted yet

New independent semantic core and Uno SDK: Apache-2.0 proposed. Existing Telekinesis retains its AGPL-3.0/commercial dual license. Assistant licensing and distribution arrangement require owner approval and dependency review. No new license grant is made by this planning repository. See [LICENSING.md](docs/LICENSING.md).

Research and concept by Jose Manuel Ojeda (Joche Ojeda), with AI-assisted drafting. No endorsement by Uno Platform or contest sponsors is implied.
