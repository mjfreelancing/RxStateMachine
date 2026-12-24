---
id: ADR-0002
title: A machine is configured on itself and its configuration closes at the first trigger
status: accepted
date: 2026-12-17
area: api
related-prds: [PRD-0002]
---

# ADR-0002: A machine is configured on itself and its configuration closes at the first trigger

**Summary:** In the context of choosing how a consumer supplies a machine's states, transitions, guards
and actions, facing a choice between configuring each machine directly and building a shared definition
that many machines are created from, we decided that a machine is configured on itself
(`machine.Configure(state).Permit(...)`) and that its configuration closes when the first trigger is
fired with valid arguments, to keep configuration simple and let guards and actions reach per-instance data through ordinary
closures, accepting that every instance repeats its configuration and that a definition cannot be shared
between instances.

## Context and Problem Statement

Every later feature adds configuration: timeouts on a state, substates and history, external state
storage, snapshot restore. Each must know where that configuration is written and when it stops
changing. Guards and actions also need the data of the instance they belong to (the order, a service),
so how configuration relates to an instance decides how that data reaches them.
See [PRD-0002](../prd/PRD-0002-core-transitions.md), groups A and I.

## Decision Drivers

- The simplest configuration a consumer can write (low-friction adoption).
- Guards and actions read per-instance data without another generic parameter.
- Behaviour cannot change while a machine is running.

## Considered Options

1. Configure each machine on itself; configuration closes at the first trigger.
2. A builder produces an immutable, validated definition; many machines are created from it.
3. Option 1 now, with option 2 added later if a need appears.
4. As option 1, but any call to `Fire` closes configuration, even one rejected for its arguments.

## Decision Outcome

Chosen option: 1, because it is the shortest path from intent to a working machine and closures give
guards and actions their instance's data for free. Configuring per instance is one-time work, not
per-transition work. Option 3 was not chosen because a second configuration model is a new decision to
make when a real need appears, not one to promise now. A call to `Fire` rejected for its arguments does not
close configuration (option 4): it was refused before anything ran, so it does not start the machine.

The rules this imposes:

- Configuration is written through the machine's own `Configure(state)`; there is no separate definition type.
- Configuration closes at the first call to `Fire` that passes its argument checks, and any configuration call after that throws. A call rejected for its arguments leaves configuration open.
- A configuration mistake throws at the call that made it, where the call can tell; a check that needs the whole configuration runs once, when configuration closes.
- Later features add their configuration to the same per-state configuration object, under the same closing rule.

### Consequences

- Good, because a machine is usable in a few lines, and guards and actions are plain lambdas.
- Good, because a running machine's behaviour cannot change underneath it.
- Bad, because each instance repeats its configuration, and validation runs once per instance.
- Bad, because a configuration cannot be shared across threads or instances; adding that later means a second model and a new ADR.

### Confirmation

- Test: the tests proving that configuration after the first trigger throws, and that a configuration error throws at the offending call.
- Review: a configuration API that bypasses `Configure(state)`, or that can change behaviour after the first trigger, needs a new ADR.

## Pros and Cons of the Options

- **Option 2.** Good: validation once, cheap instances, a definition safe to share. Bad: shared guards and actions need a context type (another generic parameter) or the machine passed in to reach per-instance data, and more public types.
- **Option 3.** Good: leaves the door open. Bad: commits to two models before anyone needs the second.
