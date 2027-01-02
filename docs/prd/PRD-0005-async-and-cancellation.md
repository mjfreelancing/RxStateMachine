# Async and Cancellation PRD

**Status:** In Progress
**Last Updated:** 2027-01-02
**Feature ID:** 0005
**Discovery:** complete
**Builds on:** [PRD-0002](PRD-0002-core-transitions.md), [PRD-0003](PRD-0003-observable-surface.md), [PRD-0004](PRD-0004-introspection.md)
**Scope:** Lets guards, actions and dynamic-destination functions await work, and lets a caller await and cancel a firing.
Configuration methods gain async versions, `FireAsync` fires a trigger on any machine, and `EvaluateTriggersAsync` and
`EvaluateTriggerAsync` ask what a trigger would do when its guards are async. It settles what identifies a firing that
changes threads, what other calls meet while it waits, and what the synchronous members do when a trigger needs async
work. The feature adds four samples and an explanation page. It does not provide error policies, async subscribers, timers
or timeouts, external state storage, nested states, or firing that is safe from several threads; each is dealt with under
[Out of Scope](#out-of-scope).

## Problem Statement

A machine can only do work that finishes before `Fire` returns. Real actions often call a server, a database or a device,
and real guards often have to ask one. Today the only supported way is to give the waiting a state of its own and do the
work outside the machine. That is the better model when the wait matters to the application, but it is a lot of ceremony for
a short call, such as saving a record on entry.

The gap is also a trap. `OnEntry(async () => ...)` compiles, looks right and is not awaited: later actions run before it
finishes, and an exception in it usually ends the program.

A caller has no way to wait for such work, to give up on it, or to know which state the machine was left in.

## Actors

| Actor | Definition | What it can do or cause |
| ----- | ---------- | ----------------------- |
| Consumer | Application code that configures, fires and queries a machine | Awaits a firing or a query, and cancels it with a token |
| Consumer callbacks | Guards, actions and dynamic-destination functions, synchronous or async | Wait, throw, stop when the token is cancelled, or ignore it. Actions may fire and query |
| Subscribers | Observers of the machine's streams, always synchronous | Receive notifications, sometimes on another thread than the caller's; throw; fire further triggers |
| Input sources | Observables connected with `FireFrom` | Push triggers that may need async work, or arrive while a firing waits |

## Terms

- **Async work** — an async guard, action or dynamic-destination function. Whether a trigger needs it is decided from the configuration, never from whether a task had to wait.
- **Firing** — the processing of a trigger fired from outside, together with every trigger queued behind it, until the outermost call ends.
- **From inside a firing** — from one of its actions or subscribers, before or after an `await`, or from work they started (E4).
- **From outside** — any other call, on any thread.
- **The commit** — the moment the machine's state becomes the destination ([ADR-0003](../adr/ADR-0003-transitions-run-in-a-fixed-order-around-the-commit.md)).
- **Query**, **evaluation**, **definition**, **blocked**, **unhandled**, **fallback**, **registration**, **input failure** — as in PRD-0002, PRD-0003 and PRD-0004.

## Public API

Names below were agreed in discovery, except where marked *for example*; exact signatures are settled in delivery and
recorded in the public API files and XML documentation.

- **`StateMachine<TState, TTrigger>`** gains, each with an optional `CancellationToken` as its last parameter:
  - `FireAsync(trigger)`, and `FireAsync(trigger, payload)` taking a typed trigger descriptor, returning `Task<Transition<TState, TTrigger>>`;
  - `EvaluateTriggersAsync()`, returning a task of the list `EvaluateTriggers` returns;
  - `EvaluateTriggerAsync(trigger)`, and `EvaluateTriggerAsync(trigger, payload)`, returning a task of one `TriggerEvaluation`.
- **`StateConfiguration<TState, TTrigger>`** gains async versions of every method that takes an action, a guard or a destination function: `OnEntryAsync`, `OnEntryFromAsync`, `OnExitAsync`, `PermitAsync`, `PermitIfAsync`, `PermitOtherwiseAsync`, `PermitReentryIfAsync`, `InternalTransitionAsync`, `InternalTransitionIfAsync`, `PermitDynamicAsync` and `PermitDynamicIfAsync` (those not named in discovery follow the same pattern). About 100 overloads are added to today's 50.
- **`GuardDefinition`** and **`ActionDefinition`** gain `IsAsync`.
- Nothing is added to `Transition`, `TransitionKind`, `TriggerStatus` or `StateMachineError`, and no existing signature changes.

## Requirements

### A. Configuring async work

- **A1.** Every configuration method that takes an action or a guard has an async version, named with the suffix `Async` ([ADR-0014](../adr/ADR-0014-async-configuration-has-its-own-names-and-always-passes-the-token.md)): entry, entry from a trigger, exit, and the guards and actions of permits, reentries, internal transitions, fallbacks and dynamic permits.
- **A2.** A dynamic permit's destination function can be async.
- **A3.** One registration can mix synchronous and async freely: its guard, its action and its destination function are each one or the other. So can the actions of one state, which run in registration order whichever they are.
- **A4.** An async delegate receives what its synchronous form can receive, always followed by a `CancellationToken`:

  | Delegate | Receives |
  | -------- | -------- |
  | Action | the token; or the transition and the token |
  | Action of a payload trigger | the payload and the token; or the payload, the transition and the token |
  | Guard, destination function | the token; or the payload and the token |

  There is no form without the token.
- **A5.** An `async` lambda, or an `async void` method passed by name, that is given to a synchronous configuration method throws `ArgumentException` at that call, and the message names the async method to use. Nothing is added to the configuration. An async method that takes a synchronous action, such as `PermitIfAsync` with an async guard, refuses one in the same way. `OnEntry(() => SendAsync())`, which discards a task without being `async`, cannot be recognised; the documentation warns about it.
- **A6.** In everything else the async versions follow the rules of the synchronous ones: descriptions and their source-text default, listed destinations, one payload type for each trigger, configuration-time checks, and closing at the first trigger.

### B. How async work runs

- **B1.** A firing runs in the order of ADR-0003 whether or not its work is async. Each guard, destination function and action is awaited before the next one starts.
- **B2.** An async destination function runs once, after the guards have passed and before any action, and only for the registration that applied. A state outside its listed destinations, or `null`, fails the firing as it does today.
- **B3.** A failure in async work has the effect of one in synchronous work: the machine keeps the state it reached, the rest of the firing is skipped, queued triggers are discarded, and the exception leaves the call unwrapped.
- **B4.** An async delegate that returns `null` instead of a task fails the firing with `InvalidOperationException`.
- **B5.** A guard or a destination function cannot fire a trigger or run a query, before or after an `await`: the call throws `InvalidOperationException`.

### C. FireAsync

- **C1.** `FireAsync` fires a trigger on any machine, and its task gives the `Transition` that `Fire` would return. When nothing has to wait, the task is already complete when the call returns.
- **C2.** A mistake in the call itself throws at the call, before a task exists: a `null` trigger or payload, a wrong or missing payload type, a disposed machine, or an overlap with another firing or query. Everything else arrives when the task is awaited.
- **C3.** The task completes when its own trigger and everything queued behind it have been processed. A queued trigger that fails makes the task fail although its own trigger succeeded, as it does for `Fire` ([ADR-0005](../adr/ADR-0005-triggers-run-to-completion.md)).

### D. Synchronous members when a trigger needs async work

- **D1.** `Fire` can be mixed with `FireAsync` on one machine. It throws `InvalidOperationException` when its trigger needs async work ([ADR-0013](../adr/ADR-0013-synchronous-members-refuse-async-work-instead-of-blocking.md)):

  | In the current state, the trigger has | `Fire` throws |
  | ------------------------------------- | ------------- |
  | A registration with an async guard, whether or not it would be reached | Before any guard runs |
  | A registration with an async destination function, whether or not it would be reached | Before any guard runs |
  | None of these, but an action that this firing would run is async | After the guards, and any destination function, and before any action |
  | None of these, and async work only elsewhere on the machine | No: it runs as today |

- **D2.** The actions that count in the third row are the source's exit actions, the transition or internal action, and the destination's entry actions that apply to this trigger. In every case the state is unchanged and no action has run. The message names the trigger and the state, and says to use `FireAsync`.
- **D3.** A trigger that an action or a subscriber queues during `Fire`, and that needs async work, fails as any queued trigger does: the outermost `Fire` throws, with its own move done. During `FireAsync` a queued trigger may need async work, whether `Fire`, `FireAsync` or a source queued it.
- **D4.** A trigger from `FireFrom` that arrives from outside follows D1, and its refusal is an input failure. The documentation shows how to feed `FireAsync` from an observable with Rx operators, so that each firing ends before the next starts.
- **D5.** `EvaluateTrigger` throws `InvalidOperationException` when the trigger has an async guard in the current state, whether or not it would be reached. `EvaluateTriggers` throws when any trigger the state registers has one. Async actions and destination functions do not matter to a query, which never runs them.
- **D6.** Subscribing to `TriggerEvaluations` throws `InvalidOperationException` when any guard on the machine is async, in whichever state. Configuring an async guard while the stream has a subscriber throws it too, and adds nothing. The documentation shows `EvaluateTriggersAsync` after `FireAsync` instead.

### E. Firing from inside a firing

- **E1.** From inside a firing, `Fire` and `FireAsync` both queue the trigger and return at once with a `Queued` result, so awaiting `FireAsync` there cannot deadlock.
- **E2.** During `FireAsync`, this holds on whichever thread an action resumes after an `await` ([ADR-0011](../adr/ADR-0011-an-async-firing-is-identified-by-a-value-that-flows-with-it.md)).
- **E3.** A call from outside is never taken for one from inside, even on the thread that started the firing. A second click in a user interface while the first firing waits therefore throws.
- **E4.** Work that an action or a subscriber started but did not await, such as `Task.Run` or a timer, counts as inside while that `FireAsync` runs: a trigger it fires is queued, safely even while the action fires one too. Once the firing has ended, its calls are ordinary calls from outside. The machine cannot tell such work from a guard, so a trigger it fires while a guard is running throws, as in B5.

### F. While a firing waits

- **F1.** The machine stays busy until the firing ends. Meanwhile, from outside:

  | Call | What happens |
  | ---- | ------------ |
  | `Fire`, `FireAsync` | Throws `InvalidOperationException` |
  | A trigger from `FireFrom` | An input failure |
  | A query of either kind, or subscribing to `TriggerEvaluations` | Throws `InvalidOperationException` |
  | `State`, `IsInState`, `GetDefinition`, subscribing to any other stream | Works as today |
  | `Dispose` | Returns at once, and takes effect when the trigger being processed ends. It cancels nothing |

- **F2.** The documentation gives the two ways to handle a `Cancel` during a wait, side by side: cancel the token to stop the work, or give the wait a state of its own when other triggers must be accepted meanwhile.

### G. Cancellation

- **G1.** A token belongs to one `FireAsync` call, and the machine does not remember it: cancelling it has no effect on any later call ([ADR-0012](../adr/ADR-0012-cancelling-before-the-state-changes-leaves-it-unchanged.md)).
- **G2.** If the token is cancelled before the state changes, the state does not change, even when the running guard or action ignores the token. The machine checks it before each guard, destination function and action, and once more before the commit. Exit actions that already ran are not undone.
- **G3.** After the commit the machine does not check the token for that trigger: the remaining entry actions run, unless one of them stops because of the token. An internal transition has no commit, and is not checked again once its action has started.
- **G4.** A cancelled firing throws `OperationCanceledException` when awaited. When an action or a guard threw it, it is that same exception. `State` says whether the move happened, as after any failure.
- **G5.** A token that is already cancelled when `FireAsync` is called cancels the task. Nothing runs, no trigger is queued, and configuration stays open.
- **G6.** The token also covers the triggers queued behind: it is checked before each one starts, and cancelling it discards those not yet started.
- **G7.** A token given to `FireAsync` from inside a firing covers that trigger, together with the outer token. When it is cancelled before or while that trigger runs, the trigger fails as any queued one does: the exception leaves the outermost call, and the triggers behind it are discarded.
- **G8.** Cancellation by case:

  | The token is cancelled | State | The caller receives |
  | ---------------------- | ----- | ------------------- |
  | Before the call | Unchanged | `OperationCanceledException` |
  | During a guard, a destination function, an exit action or the transition action, which stops or ignores it | Unchanged | `OperationCanceledException`, except in M9 |
  | During an entry action that stops | The destination | `OperationCanceledException` |
  | During an entry action that ignores it, with nothing queued | The destination | The transition, as normal |
  | The same, with a trigger still queued | The destination | `OperationCanceledException`; the queued trigger does not run |

### H. Async queries

- **H1.** `EvaluateTriggersAsync` and `EvaluateTriggerAsync` give the answers of their synchronous forms, and work on any machine. They follow [ADR-0009](../adr/ADR-0009-asking-about-a-trigger-runs-its-guards-under-the-rules-of-a-firing.md): guards only, no state change, configuration left open but not changeable meanwhile, and a guard's exception unwrapped.
- **H2.** A query from outside holds the machine until its task completes, so a firing or a query that overlaps it fails as in F1. Mistakes in the call throw at the call, as in C2.
- **H3.** The token is checked before each guard, and passed to async ones. A token already cancelled runs nothing.
- **H4.** An async query is allowed from an async action during `FireAsync`, and must be awaited there. One query runs at a time, so `Task.WhenAll` over two throws; `EvaluateTriggersAsync` asks about every trigger at once.
- **H5.** When an action or a subscriber returns while a query it started is still running, the firing waits for that query to end and then throws `InvalidOperationException`, saying to await the query. This covers queries of both kinds, and subscribing to `TriggerEvaluations`, also from work that was not awaited. One that starts while the firing's own guards run throws.
- **H6.** During a synchronous `Fire`, an async query follows D5: it answers without waiting when no async guard is involved, and otherwise throws.

### I. The definition

- **I1.** `GuardDefinition` and `ActionDefinition` say whether the guard or action is async, and the property takes part in their equality.

### J. Threads and notifications

- **J1.** Notifications keep their fixed points and order, one at a time, and are delivered synchronously by the firing. After work that had to wait, the rest of the firing, actions and subscribers included, runs on the thread where that work resumed, usually a pool thread. The caller's synchronization context is never captured.
- **J2.** The documentation says that a subscriber that updates a window needs `ObserveOn`, that an action has to switch threads itself, and that a subscriber which works today can need this once an async action is added.

### K. Performance

- **K1.** `Fire` allocates no more than before, shown by the existing benchmarks. A benchmark of `FireAsync` is added, with no target. The end of delivery records both in `docs/allocation-history.md`, with the before/after comparison of `testing.md` rule 26.

### L. Samples and documentation

- **L1.** Four new samples, each with a readme, listed in `samples/README.md` and run by the build script. Each exits non-zero when its result is wrong. Names are examples.
  - **DocumentSaving**: an async entry action saves a record, and the caller handles a save that fails, with the state already changed.
  - **TransferCancellation**: one firing cancelled before the state changes and one after, and the same wait modelled as a state that accepts `Cancel` (F2).
  - **StockCheck**: an async guard asks a service, and `EvaluateTriggersAsync` enables a button.
  - **PrintQueue**: an observable drives `FireAsync` one job at a time, and carries on after one fails (D4).
- **L2.** `docs/explanation/async.md` explains the feature to a reader who does not know its rules. Each part leads with a runnable example and its real output, gives a table of cases where the answer depends on the situation, and states the rule after it. Somebody who does not know the feature reads it cold before it is finished. `docs/README.md` lists it. It covers at least:
  - when to prefer an async action and when a state for the waiting;
  - the methods, what their delegates receive, and the mistakes of A5;
  - mixing `Fire` and `FireAsync`, with the table of D1 and an example of D3;
  - cancellation, with the table of G8;
  - what happens to other calls during a wait (F1), and work that was not awaited (E4, H5);
  - async queries, and what replaces `TriggerEvaluations`;
  - feeding `FireAsync` from an observable, including what ends the chain and how to keep it going;
  - threads and user interfaces (J1, J2).
- **L3.** "Actions that need to wait" in `transitions.md` keeps its pattern of a state for the waiting, beside async actions. Its warning that an `async` lambda is not awaited is replaced by A5, and it links to the new page. The FAQ entry on the same subject is revised.
- **L4.** The FAQ gains entries for people coming from Stateless, each checked against its source: a second `FireAsync` while one waits, cancellation, and `Fire` meeting async work.
- **L5.** What `error-handling.md`, `introspection.md`, `observable-surface.md` and the XML documentation say about threads, overlapping calls and rejected calls is brought up to date.
- **L6.** Getting started in both readmes gains a row in its table and no example ([documentation.md](../standards/documentation.md) rule 6). The root readme's list of capabilities still to come is corrected.
- **L7.** XML documentation on every new public member says what runs, what throws, what cancelling does and from where it may be called. It is kept short; longer explanations belong in `async.md`.

## Edge Cases

- **M1.** A state has a synchronous guard that passes and, after it, an async guard for the same trigger — `Fire` and `EvaluateTrigger` throw, and `FireAsync` never runs the async one (D1, D5).
- **M2.** A trigger's async guards all fail and there is no fallback — `FireAsync` gives a `Blocked` result, and `Blocked` is notified (B1, C1).
- **M3.** An action is async but never has to wait — `Fire` still refuses it (Terms, D1).
- **M4.** An entry action limited to another trigger is async — it does not stop `Fire` (D2).
- **M5.** `Fire` is refused — configuration has closed, because its arguments were valid (D1).
- **M6.** An async action throws before its first `await` — the same as after it (B3).
- **M7.** An action throws while a query it started is still running — the firing waits for the query, and the action's own exception is the one that leaves (B3, H5).
- **M8.** The machine is disposed by one of its own async actions — that trigger finishes, queued triggers are discarded, and the streams complete before the task does (F1).
- **M9.** A guard ignores a cancelled token and fails, and it was the last one — the result is `Blocked`, because no later step checks the token (G2).
- **M10.** An `OperationCanceledException` from work the caller did not cancel, such as a request that timed out — it leaves unwrapped like any other exception, with the state as B3 says.
- **M11.** A synchronization context is present — it is not captured, and a caller that blocks on the task is not deadlocked by the library (J1).
- **M12.** Calls on the same thread: one from outside while a firing waits throws, and one from inside is queued (E1, E3).
- **M13.** A source emits from inside an async action — its trigger is queued, and may need async work (D3).

## Requirement Coverage

Filled in with test names as delivery proceeds. Until then, each group names how it will be proved.

| Requirement | Verified by |
| ----------- | ----------- |
| A1–A6 | Tests of every async configuration method; a compile-checked set of typical calls for overload choice; the public API files |
| B1–B5 | Transition-order and fault tests, repeated with async work that waits and that does not |
| C1–C3 | `FireAsync` tests |
| D1–D6 | One test for each row of the D1 table, for queued and source triggers, and for queries and the stream |
| E1–E4 | Tests that resume on another thread, call from outside on the same thread, and fire from work not awaited; a stress test for E4 |
| F1 | One test for each row, held open by a signal rather than a delay |
| F2 | The second sample; `async.md` |
| G1–G8 | One test for each row of the G8 table, and for nested tokens |
| H1–H6 | Async query tests |
| I1 | Definition tests |
| J1 | Notification tests after an action that waited, and with a synchronization context installed |
| J2 | `async.md`; manual test B1 |
| K1 | The benchmarks; the allocation history |
| L1 | The samples, run by `build.ps1`; manual test B2 |
| L2–L5 | `docs-check`; a cold read; manual test B1 |
| L6 | `docs-check`; manual test A1 |
| L7 | CS1591; review; manual test A2 |
| M1–M13 | A test for each |

## Out of Scope

**Deferred** items are planned for a later feature; **excluded** items are not planned at all.

- The `Throw` and `Observe` error policies, an `Unhandled` result kind, and an unhandled-trigger handler — **deferred** to Error policies, the next feature. Until then `FireAsync` throws its failures to its caller, and failures of sources go to `Errors`.
- State timeouts, timers and external state storage — **deferred** to Timers, timeouts and external state. That feature also decides how a timeout treats an action that is still waiting.
- Superstates and substates — **deferred** to Hierarchical states.
- Triggers from outside that wait their turn during a firing — **deferred** to Concurrency, performance and release readiness.
- A `DisposeAsync` that waits for a firing — **deferred**, with no feature named: the `FireAsync` task already says when a firing ends, and it can be added without breaking anyone.
- An option to return to the caller's synchronization context — **deferred**, with no feature named: added if user-interface consumers need more than `ObserveOn`.
- Async subscribers — **excluded**: Rx observers are synchronous, and an async entry or exit action does the same job.

## Known Risks and Accepted Limitations

- **Work that never ends holds the machine** — an action that ignores its token and never finishes leaves the machine busy for good, and `Dispose` never takes effect. Accepted, because the machine cannot stop consumer code; documented.
- **A later state timeout could not interrupt an async entry action** — its trigger would run only after the action. Accepted: a state for the waiting already supports timeouts.
- **Adding async work can break a `Fire` elsewhere** — one that reaches it throws, and a path that no test covers fails in production. Accepted so that the two can be mixed; `FireAsync` always works.
- **A window can stop updating** — a subscriber that runs on the caller's thread today may not after an async action is added (J2). Accepted, because returning to the caller's context would break csharp.md rule 33 and can deadlock.
- **`OnEntry(() => SendAsync())` is not caught** (A5). Accepted: catching it at compile time would also refuse `OnEntry(() => throw ...)`.
- **The configuration API grows to about 150 overloads**, and `PermitDynamicIfAsync` alone has about 34. Accepted for the sake of A3.

## Assumptions

- The compiler marks `async void` lambdas and methods so that they can be recognised when configured. Proved by a trial on .NET 10 and 11; a test guards it on every target.
- The compiler picks the intended overload for every mixture of guard and action. A trial of 11 typical calls with an async guard did so. Async destination functions were not part of it, so delivery tries those first.
- An `AsyncLocal` value follows an action across an `await` and is not seen by unrelated threads. Proved by a trial.

## Decisions Carried Into This Document

| Decision | Resolution | ADR |
| -------- | ---------- | --- |
| One PRD or two | Async and cancellation first, error policies next. Rejected: one document, which would have made a much larger delivery | — |
| What identifies a firing, and what outside calls meet | A value that flows with `FireAsync`; the thread for `Fire`. Outside calls are refused while it waits | [ADR-0011](../adr/ADR-0011-an-async-firing-is-identified-by-a-value-that-flows-with-it.md) |
| What cancelling means | The state does not change if it has not yet; afterwards only an action can stop. Weighed: a machine that only passes the token on | [ADR-0012](../adr/ADR-0012-cancelling-before-the-state-changes-leaves-it-unchanged.md) |
| `Fire` on a machine with async work | Refused only for triggers that need it. Refusing it on the whole machine was recommended first and rejected: one async guard would have turned every call into `FireAsync` | [ADR-0013](../adr/ADR-0013-synchronous-members-refuse-async-work-instead-of-blocking.md) |
| Names, delegates and mixtures | Own names, the token always passed, every mixture, and an `async` lambda refused when configured. Allowing only async actions beside an async guard was recommended first and rejected, because returning a completed task from synchronous code is not natural | [ADR-0014](../adr/ADR-0014-async-configuration-has-its-own-names-and-always-passes-the-token.md) |
| Async destination functions | Added, in every mixture. Deferring them was recommended first and rejected: a caller that looks the destination up first pays for it even when a guard then blocks the trigger. A state whose entry action looks it up is too much for a quick lookup | — |
| Mistakes in a call to `FireAsync` | Thrown at the call, as .NET's own async methods do for arguments | — |
| One rule for `Fire` and queries on async guards | Both refuse a trigger that has one in the current state, reached or not, so that the result depends on the configuration and not on the data | [ADR-0013](../adr/ADR-0013-synchronous-members-refuse-async-work-instead-of-blocking.md) |
| A query that an action did not await | The firing waits for it, then throws, so that a guard never runs beside the next trigger | [ADR-0011](../adr/ADR-0011-an-async-firing-is-identified-by-a-value-that-flows-with-it.md) |
| `TriggerEvaluations` with an async guard | Refused, because `Subscribe` cannot wait for the first list | [ADR-0013](../adr/ADR-0013-synchronous-members-refuse-async-work-instead-of-blocking.md) |
| `Dispose` while a firing waits | As today; it cancels nothing, so there is one way to cancel | — |
| `DisposeAsync` | Not added. From an action it would deadlock | — |
| The thread after a wait | Wherever the work resumed | — |
| Waiting-state pattern | Kept beside async actions, with advice on when to prefer each | — |
| Samples | Four small new ones | — |
| Where it is explained | A page of its own | — |

## Effect on Earlier Documents

| Document | What changes | Amendment |
| -------- | ------------ | --------- |
| [ADR-0005](../adr/ADR-0005-triggers-run-to-completion.md) | It speaks of a `Fire` "from another thread while a firing is in progress". An async firing can change threads, so the same rule now means a call from outside it, on any thread. The decision is unchanged | Dated clarification, at delivery |
| [ADR-0007](../adr/ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md) | "On the thread that is firing" can now change during one firing, and for `FireAsync` "before `Fire` returns" means before its task completes. Points and order are unchanged | Dated clarification, at delivery |
| [ADR-0009](../adr/ADR-0009-asking-about-a-trigger-runs-its-guards-under-the-rules-of-a-firing.md) | "On different threads" now means inside or outside an async firing or query, as for ADR-0005. The decision is unchanged | Dated clarification, at delivery |
| [ADR-0003](../adr/ADR-0003-transitions-run-in-a-fixed-order-around-the-commit.md), [ADR-0004](../adr/ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md), [ADR-0008](../adr/ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md), [ADR-0010](../adr/ADR-0010-a-machine-describes-its-configuration-as-a-typed-immutable-snapshot.md) | Nothing becomes wrong | None |
| PRD-0002, PRD-0003, PRD-0004 | No requirement is reversed: each deferred this work here | None |

## Manual Test Plan

### Setup

1. Run `pwsh ./consumer.ps1` on the delivery branch ([packaging.md](../standards/packaging.md) rule 10) and create a project outside the repository, named **the consumer** below. The readme that ships in the package is then at `~/.nuget/packages/rxstatemachine/<version>/README.md`, where `~` is your user folder. Its source is `src/RxStateMachine/README.md`.

### A. Consuming the package

- **A1 — An async machine.** Replace the consumer's `Program.cs` with this, and run it:

  ```csharp
  using RxStateMachine;

  using var order = new StateMachine<string, string>("Draft");
  order.Configure("Draft").Permit("Submit", "Submitted");
  order.Configure("Submitted").OnEntryAsync(async token =>
  {
      await Task.Delay(500, token);
      Console.WriteLine("Saved.");
  });

  var result = await order.FireAsync("Submit");
  Console.WriteLine($"The order is {result.Destination}.");
  ```

  Expected: it builds with no warnings, and prints `Saved.` after about half a second, then `The order is Submitted.` In the package readme, the table under Getting started has a row for async work, and its links open.
- **A2 — IntelliSense.** Hover over `FireAsync` and `OnEntryAsync` in that code. Then type `order.Configure("Draft").PermitDynamicIfAsync(` and step through the overloads.
  Expected: `FireAsync` says what cancelling does and which exceptions it throws, and each overload's parameters make clear what is async.
- **A3 — The mistakes.** In A1's code, change `OnEntryAsync(async token =>` to `OnEntry(async () =>`, remove the token from `Task.Delay`, and run it. Undo that, change `await order.FireAsync("Submit")` to `order.Fire("Submit")`, and run it again.
  Expected: each throws, and the message alone is enough to correct the code.

### B. Documentation

- **B1 — Explanation pages.** Read `docs/explanation/async.md`, "Actions that need to wait" in `transitions.md`, and the new FAQ entries.
  Expected: links resolve. Someone who has not read this document can choose between an async action and a state for the waiting, and can predict each table's answers.
- **B2 — Samples.** Read the four new readmes from `samples/README.md`, and run each sample.
  Expected: each readme makes sense before its source is opened, and the output matches it.

### Cleanup

- Delete the consumer's folder.

### Results

| ID | Scenario | Result | Notes |
| -- | -------- | ------ | ----- |
| A1 | Consuming the package | | |
| A2 | Consuming the package | | |
| A3 | Consuming the package | | |
| B1 | Documentation | | |
| B2 | Documentation | | |

## Amendments

Append-only, oldest first. The text above is this document as approved; read it through these entries.
Each entry: `### AM-n — <yyyy-mm-dd> — <Superseded | Obsoleted | Corrected | Clarified>`, then what
changed, which requirement IDs it affects, and the PRD or ADR that caused it.

None.

## Verification Evidence

Filled in at the end of delivery.
