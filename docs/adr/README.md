# Architecture Decision Records

Every significant technical decision in RxStateMachine is recorded here, one file each, in one numbered
series. A decision that outlives the feature which prompted it belongs here; a binding convention belongs
in [docs/standards/](../standards/README.md), a product rule belongs in a PRD, and the _process_ of
writing either belongs in the skills.

One numbered file per decision gives each a stable address that a PRD, an instruction file and a review
comment can all cite, and a `status` field that answers "is this current?" without reading the body.

## When to write one

Raise an ADR when any of these is true:

- it constrains features beyond the one being built;
- it is costly to reverse — in particular anything a consumer compiles against once a stable version ships;
- it defines the public contract, the dependency set, the target frameworks or the packaging;
- it was a consequential choice, and the alternatives, rationale or trade-offs would be lost if only the code remained.

Do not raise one for a coding convention ([docs/standards/](../standards/README.md) holds those), for a
product rule or feature-specific behaviour (a PRD holds those), or for an approach that was tried and
dropped without shipping — record that in the "Considered Options" of the ADR that replaced it.

An ADR records a decision the maintainer made or accepted. An idea is a candidate until the maintainer
confirms it; an ADR may say where an idea came from, never as evidence it was agreed.

## How to create one

The template lives with the `adr` skill, which is what writes records:
[`.github/skills/adr/references/adr.template.md`](../../.github/skills/adr/references/adr.template.md).

1. Ask the agent to use the `adr` skill, or follow its procedure yourself.
2. Take the next number from the highest `id` in this folder. Numbers are never reused, and a withdrawn draft consumes its number.
3. Copy the template to `ADR-NNNN-<kebab-case-title>.md` in this folder, keeping the four-digit number.
4. Fill in the front matter: `id`, `title`, `status`, `date` (when the decision was made) and `area`. `related-prds`, `supersedes` and `superseded-by` are optional.
5. Write the body in the order the template gives. "Confirmation" must name something mechanical — a test, an analyzer, a build setting, an instruction file or a review rule — because a record nobody applies is prose.
6. Run `docs-check` (`-Update` regenerates the index below) before offering the change for review.

Related ADRs can be grouped as a decision family in an overview. The family is for navigation, not a
record that combines independent decisions; keep one decision per ADR.

## The format

The format is MADR 4, customised. Required sections: Summary, Context and Problem Statement, Considered
Options (at least two, including the status quo when the decision is already in the code), Decision
Outcome, Consequences and Confirmation. Optional: Decision Drivers, Pros and Cons of the Options, More
Information. The heading is `# ADR-NNNN: <title>`, matching the front matter.

Front matter is eight lines: five required fields and three optional links. It is limited to flat
`key: value` pairs and simple lists, because `docs-check` parses it without a YAML library and rejects
anything else.

| `area`          | Covers                                                                              |
| --------------- | ----------------------------------------------------------------------------------- |
| `core`          | Transition engine semantics: ordering, atomicity, firing modes, state ownership     |
| `api`           | The public surface: shape, naming, versioning and compatibility                     |
| `build`         | Target frameworks, dependencies, packaging, CI and release                          |
| `testing`       | How the library is verified                                                         |
| `process`       | How work is planned, reviewed and delivered                                         |
| `cross-cutting` | Anything that spans several of the above                                            |

Target 40–120 lines, with a ceiling of about 150. A longer draft is either several decisions (split it)
or a design document (move the detail to `docs/explanation/` and link it).

## Statuses and lifecycle

| Status       | Meaning                                                                                                           |
| ------------ | ----------------------------------------------------------------------------------------------------------------- |
| `proposed`   | Written down; not yet binding. An ADR raised by a PRD stays `proposed` while that PRD is Planning or In Progress. |
| `accepted`   | Binding. A standalone ADR is `accepted` when approved and committed; a PRD's ADR when the PRD is Complete.       |
| `rejected`   | Considered and not adopted. Kept so it is not proposed again without new evidence.                                |
| `deprecated` | Still recorded, no longer recommended.                                                                            |
| `superseded` | Replaced by another ADR, named in `superseded-by`.                                                                |

Status never tracks implementation progress; the PRD's status does that.

Once accepted, an ADR may only change for a typo, a link, the `status` and `superseded-by` fields, or a
dated clarification that does not change the decision.

## Amending and superseding

- **A narrower change that leaves the decision standing** is a dated clarification line in the record. A record that needs more than a clarification is superseded.
- **Supersede** when the decision statement is no longer true: set the old record to `superseded`, point `superseded-by` at the new one, and give the new one `supersedes`.
- Never rewrite an accepted decision in place. The record of what was decided is the point.

## Index

<!-- BEGIN GENERATED INDEX -->

_Generated from the ADR front matter by `.github/scripts/docs-check/docs-check.ps1`. Do not edit by hand._

## By area

### Core

| ADR                                                                                        | Title                                                                                                          | Status   |
| ------------------------------------------------------------------------------------------ | -------------------------------------------------------------------------------------------------------------- | -------- |
| [ADR-0003](ADR-0003-transitions-run-in-a-fixed-order-around-the-commit.md)                 | Transitions run in a fixed order around the commit, and a fault keeps the state reached                        | accepted |
| [ADR-0004](ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md)                     | A blocked trigger is a result; an unhandled trigger and a fault throw                                          | accepted |
| [ADR-0005](ADR-0005-triggers-run-to-completion.md)                                         | Triggers run to completion, one at a time                                                                      | accepted |
| [ADR-0007](ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md)          | Notifications are delivered synchronously at fixed points, and a subscriber's exception propagates             | accepted |
| [ADR-0009](ADR-0009-asking-about-a-trigger-runs-its-guards-under-the-rules-of-a-firing.md) | Asking what a trigger would do runs its guards under the rules of a firing                                     | accepted |
| [ADR-0011](ADR-0011-an-async-firing-is-identified-by-a-value-that-flows-with-it.md)        | An async firing is identified by a value that flows with it, and calls from outside are refused while it waits | proposed |
| [ADR-0012](ADR-0012-cancelling-before-the-state-changes-leaves-it-unchanged.md)            | Cancelling a firing before the state changes leaves it unchanged; afterwards only an action can stop           | proposed |

### API

| ADR                                                                                         | Title                                                                                                           | Status   |
| ------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------- | -------- |
| [ADR-0002](ADR-0002-a-machine-is-configured-on-itself.md)                                   | A machine is configured on itself and its configuration closes at the first trigger                             | accepted |
| [ADR-0006](ADR-0006-a-triggers-payload-type-is-declared-once.md)                            | A trigger's payload type is declared once                                                                       | accepted |
| [ADR-0008](ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md)      | Observable trigger input is a subscription made by the machine, and its failures never reach the caller of Fire | accepted |
| [ADR-0010](ADR-0010-a-machine-describes-its-configuration-as-a-typed-immutable-snapshot.md) | A machine describes its configuration as a typed, immutable snapshot, the only source for diagrams and reports  | accepted |
| [ADR-0013](ADR-0013-synchronous-members-refuse-async-work-instead-of-blocking.md)           | Synchronous members refuse async work, as the configuration shows it, instead of blocking                       | proposed |
| [ADR-0014](ADR-0014-async-configuration-has-its-own-names-and-always-passes-the-token.md)   | Async configuration has its own names, allows every mixture and always passes the token                         | proposed |

### Build

| ADR                                                         | Title                                 | Status   |
| ----------------------------------------------------------- | ------------------------------------- | -------- |
| [ADR-0001](ADR-0001-the-library-targets-net10-and-above.md) | The library targets net10.0 and above | accepted |

## By status

### Proposed (4)

- [ADR-0011](ADR-0011-an-async-firing-is-identified-by-a-value-that-flows-with-it.md) — An async firing is identified by a value that flows with it, and calls from outside are refused while it waits
- [ADR-0012](ADR-0012-cancelling-before-the-state-changes-leaves-it-unchanged.md) — Cancelling a firing before the state changes leaves it unchanged; afterwards only an action can stop
- [ADR-0013](ADR-0013-synchronous-members-refuse-async-work-instead-of-blocking.md) — Synchronous members refuse async work, as the configuration shows it, instead of blocking
- [ADR-0014](ADR-0014-async-configuration-has-its-own-names-and-always-passes-the-token.md) — Async configuration has its own names, allows every mixture and always passes the token

### Accepted (10)

- [ADR-0001](ADR-0001-the-library-targets-net10-and-above.md) — The library targets net10.0 and above
- [ADR-0002](ADR-0002-a-machine-is-configured-on-itself.md) — A machine is configured on itself and its configuration closes at the first trigger
- [ADR-0003](ADR-0003-transitions-run-in-a-fixed-order-around-the-commit.md) — Transitions run in a fixed order around the commit, and a fault keeps the state reached
- [ADR-0004](ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md) — A blocked trigger is a result; an unhandled trigger and a fault throw
- [ADR-0005](ADR-0005-triggers-run-to-completion.md) — Triggers run to completion, one at a time
- [ADR-0006](ADR-0006-a-triggers-payload-type-is-declared-once.md) — A trigger's payload type is declared once
- [ADR-0007](ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md) — Notifications are delivered synchronously at fixed points, and a subscriber's exception propagates
- [ADR-0008](ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md) — Observable trigger input is a subscription made by the machine, and its failures never reach the caller of Fire
- [ADR-0009](ADR-0009-asking-about-a-trigger-runs-its-guards-under-the-rules-of-a-firing.md) — Asking what a trigger would do runs its guards under the rules of a firing
- [ADR-0010](ADR-0010-a-machine-describes-its-configuration-as-a-typed-immutable-snapshot.md) — A machine describes its configuration as a typed, immutable snapshot, the only source for diagrams and reports

## By PRD

| PRD      | ADRs                                                                                                                                                                                                                                                                                                                                               |
| -------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| PRD-0002 | [ADR-0002](ADR-0002-a-machine-is-configured-on-itself.md), [ADR-0003](ADR-0003-transitions-run-in-a-fixed-order-around-the-commit.md), [ADR-0004](ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md), [ADR-0005](ADR-0005-triggers-run-to-completion.md), [ADR-0006](ADR-0006-a-triggers-payload-type-is-declared-once.md)                |
| PRD-0003 | [ADR-0007](ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md), [ADR-0008](ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md)                                                                                                                                                                          |
| PRD-0004 | [ADR-0009](ADR-0009-asking-about-a-trigger-runs-its-guards-under-the-rules-of-a-firing.md), [ADR-0010](ADR-0010-a-machine-describes-its-configuration-as-a-typed-immutable-snapshot.md)                                                                                                                                                            |
| PRD-0005 | [ADR-0011](ADR-0011-an-async-firing-is-identified-by-a-value-that-flows-with-it.md), [ADR-0012](ADR-0012-cancelling-before-the-state-changes-leaves-it-unchanged.md), [ADR-0013](ADR-0013-synchronous-members-refuse-async-work-instead-of-blocking.md), [ADR-0014](ADR-0014-async-configuration-has-its-own-names-and-always-passes-the-token.md) |

<!-- END GENERATED INDEX -->
