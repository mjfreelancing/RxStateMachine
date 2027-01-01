# Feature Index

## How this works

A PRD records what a feature must do and why. It is written by the `prd-discovery` skill, delivered by
`prd-delivery`, and frozen once it reaches `Complete`.

- **When to write one.** A new feature, or a change to behaviour a consumer can observe through the public API. A technical decision that outlives its feature is an ADR ([docs/adr/](../adr/README.md)), a binding convention is a rule document ([docs/standards/](../standards/README.md)), and neither needs a PRD.
- **One at a time.** A feature is discovered when it is next to be built, not in advance. Ideas for later features wait in the Out of Scope section of the PRD that deferred them.
- **How to create one.** Use the `prd-discovery` skill. It claims the next number from this file, writes a scratch discovery document, gathers requirements in numbered rounds, and produces the PRD from [the template](../../.github/skills/prd-discovery/references/prd.template.md).
- **The format.** The template defines it: header metadata, problem statement, actors, terms, public API, grouped requirements, edge cases, requirement coverage, out of scope, risks, assumptions, decisions, effect on earlier documents, open questions, the manual test plan, and the empty `Amendments` and `Verification Evidence` sections that delivery fills in.
- **Statuses and lifecycle.** `Proposed` → `Planning` → `Planned` → `In Progress` → `Complete`, or `Blocked` while a prerequisite is missing. A PRD may be edited freely until `Complete`; delivery starts only from `Planned` or `In Progress`.
- **Amendments.** A `Complete` PRD is frozen. A later change that makes it wrong appends an `AM-n` entry to its `## Amendments` section and adds one `**Amended:**` line to its header; the body is never edited, because the document is the record of what was agreed and what shipped. A PRD is never superseded by another PRD: the newer document amends it.

Status legend:

- Proposed: idea captured, not yet designed in detail
- Planning: discovery in progress; requirements being argued
- Blocked: cannot proceed until a prerequisite is delivered
- Planned: PRD approved; ready for a delivery plan
- In Progress: delivery started
- Complete: delivered and verified

## Features

| ID | Feature | Status | Last Updated | Document | Summary |
| -- | ------- | ------ | ------------ | -------- | ------- |
| PRD-0001 | Project foundations | Complete | 2026-12-11 | [PRD-0001](PRD-0001-project-foundations.md) | The library and test projects with no API yet, the build and coverage scripts, the CI workflow on Ubuntu and Windows, the `RxStateMachine` package setup, `CHANGELOG.md`, `SECURITY.md` and the `main` ruleset: every agreed gate checked by tools from the first change |
| PRD-0002 | Core transitions | Complete | 2026-12-24 | [PRD-0002](PRD-0002-core-transitions.md) | The synchronous transition engine and the library's first public API: a `StateMachine<TState, TTrigger>` configured per state with fixed, guarded and dynamic permits, a fallback, internal and reentrant transitions, entry, exit and transition actions and typed payloads, driven by `Fire`, which returns a `Transition` and runs triggers fired from actions to completion; with benchmarks and an allocation history, three samples, an explanation page and readme examples checked against the samples |
| PRD-0003 | Observable surface and trigger input | Complete | 2027-01-01 | [PRD-0003](PRD-0003-observable-surface.md) | The machine as a reactive producer and consumer: `States`, `Transitioned`, `TransitionCompleted` and `Errors` delivered synchronously at fixed points, `FireFrom` for plain and payload triggers, disposal that completes the streams, behaviour aligned with Stateless, Rx.NET and ReactiveUI; seven samples, a readme for every sample, explanation pages on the observable surface and on error handling, an FAQ page of known differences, and the readmes' Rx examples |
| PRD-0004 | Introspection and diagnostics | Complete | 2027-01-01 | [PRD-0004](PRD-0004-introspection.md) | Asking a machine questions without firing a trigger: `EvaluateTriggers`, `EvaluateTrigger` and the `TriggerEvaluations` stream say which triggers are permitted, blocked and why, or depend on their payload; `Blocked` reports refused triggers, `IsInState` checks the state, and `GetDefinition` returns a typed, read-only snapshot of the configuration, with described actions and enforced possible destinations of a dynamic permit; three samples, an explanation page and FAQ entries |
| PRD-0005 | Async and cancellation | In Progress | 2027-01-01 | [PRD-0005](PRD-0005-async-and-cancellation.md) | Guards, actions and destination functions that await work, in every mixture with synchronous ones; `FireAsync`, which a caller can await and cancel, and async queries; `Fire` still works for triggers that need no async work and refuses the rest before any action runs; four samples and an explanation page |

## Notes

- Keep one row per feature; detail belongs in the feature's own document and the Summary column carries one line.
- Next free PRD number: PRD-0006. ADRs are numbered separately, from the highest number in `docs/adr/`.
- Current date of this index update: 2027-01-01.
