---
id: ADR-0014
title: Async configuration has its own names, allows every mixture and always passes the token
status: proposed
date: 2027-01-01
area: api
related-prds: [PRD-0005]
---

# ADR-0014: Async configuration has its own names, allows every mixture and always passes the token

**Summary:** In the context of adding async guards, actions and destination functions to the configuration API,
facing `async` lambdas that compile as synchronous actions and are never awaited, we decided on separate methods
with the suffix `Async`, in every mixture of synchronous and async parts, whose delegates always receive a token,
and that a synchronous method refuses an `async` lambda, to make async work visible and the common mistake
impossible to miss, accepting about 100 more overloads.

## Context and Problem Statement

`OnEntry(async () => ...)` compiles as an `Action`. The machine cannot await it, and an exception in it usually ends
the program. Consumers compile against these methods, so their names and delegate shapes are costly to change, and
every later feature that takes consumer code will follow them.
See [PRD-0005](../prd/PRD-0005-async-and-cancellation.md), group A.

## Considered Options

1. Names of their own, and an `async` lambda given to a synchronous method throws when it is configured.
2. Names of their own, and the mistake is a compile error, through overloads that exist only to be refused.
3. The same names, with overloads that take a `Task`-returning delegate.
4. Names of their own, and a warning in the documentation.

For mixtures:

5. Every mixture of synchronous and async guard, action and destination function.
6. An async guard only beside an async action.

## Decision Outcome

Chosen options: 1 and 5. The suffix shows in the configuration what will wait, and the exception appears at the line
that made the mistake, on the first run.

The rules this imposes:

- Every configuration method that takes consumer code has an async version with the suffix `Async`, and later features follow suit.
- An async delegate receives a `CancellationToken` as its last parameter, always. There is no form without it.
- Each part of a registration is synchronous or async on its own. A consumer never wraps synchronous code in a completed task.
- A synchronous configuration method given an `async void` lambda or method throws `ArgumentException`, naming the async method.

### Consequences

- Good, because a reader sees which work is awaited.
- Good, because nobody can overlook that an action may be cancelled.
- Bad, because the configuration API grows from about 50 overloads to about 150.
- Bad, because an action that does not need the token still has to name it: `_ => SaveAsync()`.
- Bad, because `OnEntry(() => SendAsync())`, which discards its task, is not caught.

### Confirmation

- Test: the tests proving that every synchronous configuration method refuses an `async` lambda on every target framework, and those that compile typical calls and assert which overload was chosen.
- Build: the public API files list every overload.
- Review: an async delegate without a token, or an async configuration method without the suffix, needs a new ADR.

## Pros and Cons of the Options

- **Option 2** catches both mistakes, but `OnEntry(() => throw ...)` also matches the refused overload and no longer compiles.
- **Option 3** awaits both forms, but turns `OnEntry(() => throw ...)` into an async action without a word, and `Fire` would then refuse it.
- **Option 6** was recommended first, to save overloads. It was rejected because returning a completed task from synchronous code is not natural, and the saving is small.
