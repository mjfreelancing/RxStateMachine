---
id: ADR-0005
title: Triggers run to completion, one at a time
status: accepted
date: 2026-12-17
area: core
related-prds: [PRD-0002]
---

# ADR-0005: Triggers run to completion, one at a time

**Summary:** In the context of consumer actions that fire further triggers, and callers on more than
one thread, facing the risk of transitions nesting inside each other or interleaving, we decided that
every transition runs to completion before the next starts: a trigger fired from an action is queued and
processed in a loop, guards may not fire, and overlapping calls from another thread are rejected, to
ensure actions never observe a half-finished transition and misuse fails loudly, accepting that the
default machine is not thread-safe and that a failure discards the triggers queued behind it.

## Context and Problem Statement

Entry actions commonly fire the next trigger (a wizard advancing, a retry loop). If that trigger ran
immediately, nested inside the current transition, the outer transition's remaining actions would run
against a state that had already moved, and a long chain would deepen the stack without bound. Later
features meet the same question: a subscriber firing from a notification, an async action, a timeout
firing during a transition, and the queued mode that accepts triggers from many threads.
See [PRD-0002](../prd/PRD-0002-core-transitions.md), group H.

## Considered Options

1. Run to completion: queue triggers fired from actions; process them in a loop; reject firing from guards and overlapping calls.
2. Reject any trigger fired from inside an action.
3. Run a trigger fired from an action immediately, nested inside the current transition.
4. Serialise all calls with a lock, making the machine safe for concurrent callers now.
5. As option 1, but a dynamic-destination function that fires a trigger has it queued, like an action.

## Decision Outcome

Chosen option: 1, because every transition then has a clean start and end, the order consumers see is
the order triggers were fired, and stack depth stays constant. Concurrency is left to an explicit queued
mode rather than an implicit lock. A dynamic-destination function is treated as a guard (option 5
rejected): both run before any action and only decide, so neither may fire.

The rules this imposes:

- A trigger fired from inside an action is queued behind the current firing; its `Fire` returns at once with a `Queued` result, and queued triggers run in firing order before the outermost `Fire` returns.
- Queued triggers are processed by a loop, never by recursion.
- When a queued trigger fails, the failure propagates out of the outermost `Fire` after the state is settled, and triggers still queued behind it are discarded.
- A guard or a dynamic-destination function that fires a trigger throws: they decide and have no side effects.
- A `Fire` from another thread while a firing is in progress throws; non-overlapping calls from different threads are allowed. Concurrent firing is only ever enabled explicitly.

### Consequences

- Good, because actions never see a transition that is half-finished, and chains of any length are safe.
- Good, because misuse from several threads fails immediately rather than corrupting state.
- Bad, because the default machine is not thread-safe; callers serialise access until queued mode exists.
- Bad, because a failure discards queued triggers, which their sender may not expect.

### Confirmation

- Test: the tests proving a trigger fired from an entry action returns `Queued` and runs after the current firing, a long chain completes without stack overflow, a guard or a dynamic-destination function that fires throws, and an overlapping call from another thread throws.
- Review: running a trigger nested inside another, or making concurrency implicit, needs a new ADR.
