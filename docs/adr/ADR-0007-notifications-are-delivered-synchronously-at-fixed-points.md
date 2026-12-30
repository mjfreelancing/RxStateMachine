---
id: ADR-0007
title: Notifications are delivered synchronously at fixed points, and a subscriber's exception propagates
status: proposed
date: 2026-12-30
area: core
related-prds: [PRD-0003]
---

# ADR-0007: Notifications are delivered synchronously at fixed points, and a subscriber's exception propagates

**Summary:** In the context of a machine that publishes its state and transitions as observable streams,
facing the questions of when, on which thread and with what failure behaviour subscribers are called,
we decided to deliver every notification synchronously on the firing thread at fixed points in the
transition order, and to let a subscriber's exception propagate exactly as an action's does, to
achieve behaviour that users of Stateless and Rx.NET already expect and an order they can observe
directly, accepting that a slow or failing subscriber delays or stops the transition it observes.

## Context and Problem Statement

[ADR-0003](ADR-0003-transitions-run-in-a-fixed-order-around-the-commit.md) fixes the order of a
transition and names the commit as the point where notifications attach. Subscribers are consumer code,
like actions: they can be slow, can throw, and can fire further triggers. Later features (async actions,
timers, hierarchy, persistence) attach to the same points, so the delivery model must be settled once.
Users arrive knowing Stateless, which raises `OnTransitioned` after the state is updated and
`OnTransitionCompleted` after the last entry action, and Rx.NET, whose subjects call observers
synchronously and let an observer's exception reach the caller of `OnNext`.
See [PRD-0003](../prd/PRD-0003-observable-surface.md), groups B and C.

## Considered Options

1. Synchronous on the firing thread at fixed points; a subscriber's exception propagates like an action's.
2. Synchronous at fixed points; a subscriber's exception is caught, the remaining subscribers are still notified, the transition continues, and the exception is published on the errors stream.
3. Synchronous, but delivered only after the whole `Fire` call settles, so no subscriber runs mid-transition.
4. Delivered on an injected scheduler, asynchronously to `Fire`.
5. Synchronous by default, with an option to supply a delivery scheduler.

## Decision Outcome

Chosen option: 1, because it is what Stateless and Rx.NET users already know, the order of ADR-0003 is
directly observable without a scheduler, and a subscriber needs no rules of its own: it behaves like an
action. A consumer who wants another thread applies `ObserveOn`.

The rules this imposes:

- Notifications are delivered synchronously on the thread that is firing, before `Fire` returns.
- At the commit, the transition stream is notified first, then the state stream; the transition-completed stream is notified after the last trigger-specific entry action.
- An exception from a subscriber propagates unwrapped, with the state left as ADR-0003 says for a fault at that point: later subscribers miss that notification, a stream not yet notified is not notified, the remaining actions are skipped and the transition-completed stream is not notified. The subscriber that threw stays subscribed.
- A trigger fired from inside a notification is queued, as one fired from an action is ([ADR-0005](ADR-0005-triggers-run-to-completion.md)).
- No stream calls `OnError`; streams complete only when the machine is disposed.

### Consequences

- Good, because a Stateless user's `OnTransitioned` and `OnTransitionCompleted` map directly onto the two transition streams, at the same points.
- Good, because tests observe the exact order with plain subscriptions, without a scheduler.
- Bad, because a slow subscriber delays the transition, and a throwing one stops it, as an action would.
- Bad, because a consumer who wants delivery elsewhere must add `ObserveOn` themselves.

### Confirmation

- Test: the tests proving notifications arrive before `Fire` returns, in the order above, that a subscriber's exception propagates with the state left as for an action's fault and the completed stream not notified, and that a trigger fired from a subscriber is queued.
- Review: delivering notifications on a scheduler, or catching a subscriber's exception, needs a new ADR.

## Pros and Cons of the Options

- **Option 2** was chosen first and then rejected when the design was aligned with the libraries users know. It kept a transition running when a logger threw, and gave every subscriber failure a home on the errors stream. But neither Stateless nor Rx.NET catches a subscriber's exception, so users would be surprised that a failure disappears into a stream they may not watch.
- **Option 3** would hide the transition order from subscribers and make a transition-completed stream meaningless.
- **Options 4 and 5** make delivery asynchronous to `Fire`, so a binding updated from `Fire` sees the change later, and tests need a scheduler for every notification.
