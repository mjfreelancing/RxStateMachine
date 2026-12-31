---
id: ADR-0010
title: A machine describes its configuration as a typed, immutable snapshot, the only source for diagrams and reports
status: proposed
date: 2026-12-31
area: api
related-prds: [PRD-0004]
---

# ADR-0010: A machine describes its configuration as a typed, immutable snapshot, the only source for diagrams and reports

**Summary:** In the context of reading back what a machine was configured to do, facing consumers who want
to test it, show it and later draw it, we decided that a machine returns an immutable definition made of
the consumer's own state and trigger types, that anything drawn or reported comes only from it, and that
what it says about a dynamic destination is enforced, to give one definition that can be trusted and can
grow, accepting a larger configuration API to collect what it holds.

## Context and Problem Statement

Configuration goes in through `Configure(state)`
([ADR-0002](ADR-0002-a-machine-is-configured-on-itself.md)) and cannot be read back. A test, a diagnostic
page and the later diagram export all need it. Hierarchy will add parents and children, and async work
will add async guards, so consumers will compile against a shape that is known to grow. Some of what a
reader wants, such as what an action does or where a dynamic destination can lead, is inside a delegate
and can only be known if the consumer states it.
See [PRD-0004](../prd/PRD-0004-introspection.md), groups F and G.

## Considered Options

1. A generic, immutable snapshot holding `TState` and `TTrigger` values.
2. A definition that is not generic and holds `object` values, as Stateless's does.
3. A live view of the configuration.

For a dynamic destination:

4. The consumer may list the possible destinations, and the machine enforces the list.
5. The consumer may list them, as documentation only.
6. It is described as dynamic, and nothing more.

## Decision Outcome

Chosen options: 1 and 4. With real types, a test compares values without casting. A snapshot cannot change
while it is read. An enforced list means a diagram never shows a machine that behaves differently.

The rules this imposes:

- The definition, returned by `GetDefinition()`, is generic, immutable and complete at the moment it is asked for. Asking runs no consumer code and leaves configuration open.
- Diagram export and reports read only the definition, never the machine's internals.
- It holds data, not display text or formatting, in a fixed order, so output made from it is repeatable.
- Definitions are compared by content, so two with the same content are equal.
- Its types are sealed and only the library creates them, so later features add properties without breaking consumers. States are one flat list, so that nesting can be added as properties.
- What the configuration cannot know is stated by the consumer through optional arguments, and described as unknown when it is left out.
- A stated list of destinations is enforced: a function that returns a state outside it fails before any action runs.

### Consequences

- Good, because a test can assert a machine's shape in the consumer's own types.
- Good, because a new output format needs no change to the machine.
- Bad, because code that handles many kinds of machine has to be generic too.
- Bad, because most configuration methods gain an optional argument.
- Bad, because a consumer who lists destinations must keep the list complete.

### Confirmation

- Test: the tests proving that a definition does not change when configuration continues, that its order follows the configuration, and that an unlisted destination fails with the state unchanged.
- Build: the public API files show no public constructor or setter on the definition's types.
- Review: an export or report that reads anything but the definition needs a new ADR.

## Pros and Cons of the Options

- **Option 6** was recommended first, on the grounds that the list could be added later. It leaves every dynamic transition in a diagram pointing nowhere, and adding the argument is easiest before a first release.
- **Option 5** would let the definition be wrong without anyone noticing.

## More Information

Descriptor records holding a guard or an action together with its description were weighed against optional
arguments. They would come on top of the arguments, not replace them: a description that defaults to the
delegate's source text needs an optional string parameter for the compiler to fill in.

This definition is read back from a machine. It is not the shared definition that
[ADR-0002](ADR-0002-a-machine-is-configured-on-itself.md) rejected: no machine is created from it.
