---
id: ADR-0013
title: Synchronous members refuse async work, as the configuration shows it, instead of blocking
status: proposed
date: 2027-01-01
area: api
related-prds: [PRD-0005]
---

# ADR-0013: Synchronous members refuse async work, as the configuration shows it, instead of blocking

**Summary:** In the context of a machine that has both synchronous members and async work, facing members that
cannot wait by their contract, we decided that they throw when their trigger needs async work, before any action
runs and decided from the configuration, to never block a thread and never leave a move half done, accepting that
adding async work can make an existing `Fire` throw.

## Context and Problem Statement

`Fire`, `EvaluateTriggers`, an observable's `OnNext` and `Subscribe` all return without waiting. Blocking on a task
deadlocks user interfaces and is ruled out by [csharp.md](../standards/csharp.md) rule 32. Hierarchy will add more
actions to a transition, and external storage may make reading the state async, so the line has to be drawn once.
See [PRD-0005](../prd/PRD-0005-async-and-cancellation.md), group D.

## Considered Options

1. Refuse a trigger that needs async work, before any action runs; other triggers work.
2. Refuse every synchronous call on a machine that has any async work.
3. Refuse on reaching the async work.

## Decision Outcome

Chosen option: 1, because `Fire` and `FireAsync` can then be used on one machine, and a refused trigger has changed
nothing. Guards and destination functions are judged by what the trigger has in the current state, not by what would
be reached, so that the answer does not depend on data.

The rules this imposes:

- `Fire` throws before any guard runs when the trigger has an async guard or an async destination function in the current state, and before any action runs when an action it would run is async.
- A synchronous query throws when a trigger it asks about has an async guard in the current state.
- A trigger from an observable follows the rule of `Fire`, and its refusal is an input failure. The machine starts no firing that nobody awaits.
- `TriggerEvaluations` cannot be subscribed to on a machine with an async guard in any state, because it answers for every state the machine will reach.
- What counts is how the work was configured, not whether its task had to wait.
- Async members work on every machine.

### Consequences

- Good, because nothing in the library blocks a thread.
- Good, because a refusal leaves the state unchanged.
- Bad, because adding async work to one state can make a `Fire` elsewhere throw, and a path without a test fails in production.
- Bad, because a consumer composes observable input with `FireAsync` themselves.

### Confirmation

- Test: the tests for each case in which `Fire` and the queries refuse, asserting that no action ran and the state is unchanged, and those proving that other triggers still work.
- Review: blocking on a task, or starting an async firing that no caller can await, needs a new ADR.

## Pros and Cons of the Options

- **Option 2** was recommended first, because the first test of any trigger would find the problem. It was rejected because one async guard would turn every call on the machine into `FireAsync`.
- **Option 3** is what Stateless does. An async entry action is then found only after the state has changed.
