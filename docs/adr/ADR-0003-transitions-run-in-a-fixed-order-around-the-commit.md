---
id: ADR-0003
title: Transitions run in a fixed order around the commit, and a fault keeps the state reached
status: proposed
date: 2026-12-17
area: core
related-prds: [PRD-0002]
---

# ADR-0003: Transitions run in a fixed order around the commit, and a fault keeps the state reached

**Summary:** In the context of executing a transition that runs consumer guards and actions, facing the
need for an order every later feature can build on and a defined state when consumer code throws, we
decided that guards run first, then any dynamic destination is selected, and then exit actions, the
transition action, the commit, entry actions and trigger-specific entry actions, and that a fault keeps
whichever state the machine had reached at that point with nothing undone, to make every transition
predictable and never report a state the machine did not reach, accepting that a failed transition can
leave side effects of the actions that already ran.

## Context and Problem Statement

A transition runs several kinds of consumer code, any of which can throw. Later features attach to
points in this sequence: state and transition notifications are emitted at the commit, a
transition-completed notification after the last entry action, timeouts are armed on entry and cancelled
on exit, hierarchy nests exits and entries around the common ancestor, external state is written at the
commit, and async actions run in the same order. Changing the order or the fault rule later would change
what consumers' actions see without a compile error.
See [PRD-0002](../prd/PRD-0002-core-transitions.md), groups D and G.

## Considered Options

1. Fixed order around the commit; a fault keeps the state reached; nothing is undone.
2. The same order, but any fault before the last entry action restores the source state.
3. Trigger-specific entry actions before general entry actions, otherwise as option 1.
4. As option 1, but a dynamic destination is selected after the exit actions, so its function can see what they did.

## Decision Outcome

Chosen option: 1, because the commit is a single, visible point: before it the machine is in the
source, after it in the destination, and the state reported is always the one the machine is in.
Restoring the source after entry actions have run (option 2) would report a state whose exit actions
ran and whose entry is half-done, and cannot undo side effects anyway. Selecting a dynamic destination
after the exit actions (option 4) would give the exit actions a transition with no destination or kind,
so they could not all receive the same transition, and hierarchy needs the destination before any exit
action runs to know which states to leave.

The rules this imposes:

- All guards are evaluated before any action runs. A dynamic-destination function is then called once, only for the registration that applied, before any action, so every action receives the selected destination and kind.
- When permitted, the machine runs: (1) the source's exit actions; (2) the transition action; (3) the commit; (4) the destination's general entry actions; (5) its trigger-specific entry actions. Actions of one kind run in registration order.
- A guard, an exit action, the transition action or a dynamic-destination function that throws leaves the state unchanged. An entry action that throws leaves the new state in place.
- After a fault the remaining actions of that firing are skipped, and actions that already ran are not undone.
- Later features insert their work at a named step and do not reorder the steps.

### Consequences

- Good, because a consumer can predict exactly which code has run for any failure.
- Good, because notifications, timers, hierarchy and external storage have one fixed point to attach to.
- Bad, because a failed transition may leave side effects of actions that already ran; compensating is the consumer's job.

### Confirmation

- Test: the tests recording the order of exit, transition, entry and trigger-specific entry actions, and the state after a throw at each step.
- Test: the tests showing that a dynamic-destination function runs before the exit actions, once per firing, and not when its guard fails.
- Review: a change that runs consumer code at a new point, or changes the state after a fault, cites this ADR or supersedes it.
