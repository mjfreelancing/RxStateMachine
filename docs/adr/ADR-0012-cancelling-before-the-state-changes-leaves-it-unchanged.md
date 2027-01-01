---
id: ADR-0012
title: Cancelling a firing before the state changes leaves it unchanged; afterwards only an action can stop
status: proposed
date: 2027-01-01
area: core
related-prds: [PRD-0005]
---

# ADR-0012: Cancelling a firing before the state changes leaves it unchanged; afterwards only an action can stop

**Summary:** In the context of a caller that gives up on an awaited firing, facing guards and actions that may
ignore the token and a commit that cannot be undone, we decided that the machine checks the token up to the commit
and not after it, and that a cancelled firing throws `OperationCanceledException`, to give callers one promise they
can rely on, accepting that the exception alone does not say whether the state changed.

## Context and Problem Statement

[ADR-0003](ADR-0003-transitions-run-in-a-fixed-order-around-the-commit.md) makes the commit the point that decides
where a failure leaves the machine. Cancellation needs the same clarity, and consumer code may or may not honour a
token. Error policies and state timeouts will both have to treat a cancelled firing.
See [PRD-0005](../prd/PRD-0005-async-and-cancellation.md), group G.

## Considered Options

1. The machine passes the token on, and checks it itself up to the commit.
2. The machine only passes the token on.
3. The machine checks it throughout, after the commit too.

For telling the caller:

4. `OperationCanceledException`, with the state as the answer to whether the move happened.
5. An exception derived from it that carries the transition.
6. A result of a new kind, `Cancelled`.

## Decision Outcome

Chosen options: 1 and 4. The promise is simple: if you cancel before the state changes, it does not change. After
the commit, stopping between two entry actions would leave a half-entered state that nobody asked for. The exception
is the one .NET code expects, and reading the state afterwards is already the rule for every fault.

The rules this imposes:

- A token belongs to one call. The machine does not remember it, and no other member cancels a firing.
- The token is checked before each guard, destination function and action up to the commit, and once more just before it. Actions that already ran are not undone.
- After the commit the remaining entry actions run, unless one of them stops because of the token.
- The token of the outermost call also covers the triggers queued behind it, and is checked before each.
- A cancelled queued trigger is a failure like any other: it leaves the outermost call and discards the rest.
- An `OperationCanceledException` from consumer code is passed through as it is.

### Consequences

- Good, because the promise holds even when an action ignores its token.
- Good, because a completed move is never cut short by the machine.
- Bad, because a caller who catches the exception has to read the state to know whether the move happened.
- Bad, because an action that ignores its token and never ends cannot be stopped.

### Confirmation

- Test: the tests cancelling during each step of a transition, with work that stops and work that ignores the token, and asserting the state and the exception.
- Review: checking the token after the commit, or cancelling a firing by any means but its token, needs a new ADR.

## Pros and Cons of the Options

- **Option 2** is the simplest model: only consumer code uses the token. But a cancelled firing whose actions ignore it would move the machine and return normally, and a token cancelled before the call would stop nothing.
- **Option 6** would let a caller who ignores results miss a cancellation.
