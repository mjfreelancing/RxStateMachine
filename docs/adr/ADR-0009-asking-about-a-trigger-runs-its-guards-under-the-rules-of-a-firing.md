---
id: ADR-0009
title: Asking what a trigger would do runs its guards under the rules of a firing
status: proposed
date: 2026-12-31
area: core
related-prds: [PRD-0004]
---

# ADR-0009: Asking what a trigger would do runs its guards under the rules of a firing

**Summary:** In the context of asking a machine what a trigger would do without firing it, facing the
fact that the answer can only come from running the consumer's guards, we decided that a query runs
guards under the same rules as a firing (one thread at a time, exceptions passed through, no asking from
inside a guard), to give guards one set of conditions they can rely on, accepting that a query which
overlaps a firing on another thread makes one of the two fail.

## Context and Problem Statement

A user interface needs to know which triggers are permitted before one is fired. Only the guards know,
and guards are consumer code: they read the consumer's data, can throw, and can call the machine.
[ADR-0005](ADR-0005-triggers-run-to-completion.md) promises that a machine runs one trigger at a time and
rejects overlapping calls, and [ADR-0004](ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md)
that a guard's exception reaches the caller unwrapped. Until now guards ran only inside a firing, so
neither says what holds outside one. Async guards and a thread-safe queued mode will both have to work
within the answer. See [PRD-0004](../prd/PRD-0004-introspection.md), groups A to C.

## Considered Options

1. A query follows the rules of a firing: whichever call arrives second fails, a guard's exception reaches whoever asked, and a guard cannot ask.
2. A query is unchecked, as reading the current state is: guards may run on two threads at once.
3. As option 1, but a firing that meets a query waits for it to finish.
4. As option 1, but a guard that throws is reported in the answer instead of leaving the query.

## Decision Outcome

Chosen option: 1, because a guard written for a firing is then correct in a query without its author
thinking about it, and there is no second set of rules to learn.

The rules this imposes:

- A query and a firing on different threads cannot overlap, nor can two queries. The second call throws `InvalidOperationException`; when it is a trigger from an observable, it is an input failure ([ADR-0008](ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md)).
- A query is allowed from an action or a subscriber, and answers for the state at that moment. From a guard or a dynamic-destination function it throws, as firing does.
- A guard's exception leaves the query unwrapped, and there is no partial answer.
- A query runs guards only: no action and no dynamic-destination function. It changes no state and leaves configuration open.
- The machine cannot be configured while a query is running. The configuration call throws `InvalidOperationException`, whether it comes from a guard or from another thread.
- A stream whose values come from running guards follows the same rules, both when it notifies and when it is subscribed to.
- A member that runs no guard is not a query in this sense, and is not bound by these rules.

### Consequences

- Good, because a guard never runs on two threads at once, whoever asked.
- Good, because an answer describes one settled moment, never a state the machine is halfway out of.
- Bad, because a query can make a trigger from another thread fail, so the consumer serialises queries together with firing.
- Bad, because subscribing to a stream built from guards is not safe from any thread, unlike the other streams.
- Bad, because a guard with side effects repeats them on every query.

### Confirmation

- Test: the tests proving that an overlapping query and firing fail, that a query from a guard throws, that a guard's exception leaves the query as the same instance, and that a query runs no action or destination function.
- Review: running guards outside these rules, or making a call wait for another thread, needs a new ADR.

## Pros and Cons of the Options

- **Option 3** would protect a source from being stopped by a query that happened to be running. But it would be the first time the machine waits for another thread, and a guard that waits on that thread would deadlock. Waiting belongs to an explicit concurrent mode.
