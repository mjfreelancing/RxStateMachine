---
id: ADR-0011
title: An async firing is identified by a value that flows with it, and calls from outside are refused while it waits
status: proposed
date: 2027-01-01
area: core
related-prds: [PRD-0005]
---

# ADR-0011: An async firing is identified by a value that flows with it, and calls from outside are refused while it waits

**Summary:** In the context of firings that await work and may resume on another thread, facing the need to tell
a trigger fired from inside a firing from one that merely overlaps it, we decided to identify an async firing by an
`AsyncLocal` value that flows with its work, and to refuse every call from outside until it ends, to keep run to
completion unchanged for consumers, accepting that work an action started without awaiting it counts as inside.

## Context and Problem Statement

[ADR-0005](ADR-0005-triggers-run-to-completion.md) queues a trigger fired from inside a firing and rejects one that
overlaps it. The machine told them apart by thread, which fails in both directions once a firing awaits. An action
that resumes on another thread looks like a stranger. A second click on a user interface thread, while the first
firing waits, looks like the action itself and would be queued silently. Timers and the explicit queued mode will
meet a waiting firing too. See [PRD-0005](../prd/PRD-0005-async-and-cancellation.md), groups E, F and H.

## Considered Options

1. An `AsyncLocal` value for `FireAsync` and async queries, and the thread for synchronous calls; outside calls are refused.
2. An object given to each action, through which it must fire.
3. No distinction: every trigger that arrives while the machine is busy is queued.
4. As option 1, but an outside trigger waits its turn.

## Decision Outcome

Chosen option: 1, because consumers fire from an action exactly as before, and the rules of ADR-0005 hold on any
thread. A synchronous firing never changes thread, so it keeps the cheaper check.

The rules this imposes:

- From inside a firing, `Fire` and `FireAsync` queue the trigger and return `Queued` at once, on any thread.
- From outside, a firing or a query that overlaps one throws, even on the thread that started it. A trigger from an observable is an input failure.
- Work that an action started without awaiting counts as inside while the firing runs, and as outside once it has ended. The queue is safe for it to use at the same time as the action.
- A query started inside a firing must end before the step that started it does. Otherwise the firing waits for it and then throws, so that guards never run beside the next trigger.

### Consequences

- Good, because an action, a subscriber and a helper method fire in one way, before or after an `await`.
- Good, because an overlap fails loudly, whichever thread it comes from.
- Bad, because a long wait makes every other trigger fail. A consumer who must accept triggers meanwhile gives the wait a state of its own.
- Bad, because a timer created by an action counts as inside for as long as that firing runs.
- Bad, because a timeout trigger cannot interrupt a waiting action.

### Confirmation

- Test: the tests proving that an action which resumed on another thread has its trigger queued, that a call from outside on the same thread throws, that work not awaited is queued during the firing and treated as outside after it, and that a query not awaited fails the firing once it has ended.
- Review: identifying a firing by thread alone, or making an outside call wait, needs a new ADR.

## Pros and Cons of the Options

- **Option 2** is exact, but it adds a second way to fire, and a subscriber has nowhere to receive the object.
- **Option 3** is what Stateless does by default. It contradicts ADR-0005, and the second caller's task completes without its outcome.
- **Option 4** makes concurrency implicit. It belongs to an explicit queued mode.
