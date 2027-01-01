# PRD-0005 Async and cancellation — Discovery

> Scratch document. Not a PRD and not a durable record. Delete this file once
> `PRD-0005-async-and-cancellation.md` exists and has been approved.

**Feature ID:** 0005
**Last Updated:** 2027-01-01
**Status:** Planning

## Captured input

Async, cancellation and error policies: let guards and actions await work, let a caller await and cancel a
firing, and let an application choose what happens when something fails.

- Async entry, exit and transition actions, and async guards.
- FireAsync, and what cancelling it means before and after the state changes.
- What Fire does on a machine whose configuration needs async work.
- An async version of asking what a trigger would do, and what the existing queries and TriggerEvaluations do when
  they meet an async guard.
- The Throw and Observe error policies, and how Observe relates to the Errors stream, blocked results and unhandled
  triggers.

Start from brief 05 (ASY-01 to ASY-16 and its edge cases and open questions), DD-07, DD-08, DD-11, DD-13 and DD-16,
and use cases UC-2 and UC-6 in the design backlog, and from the items PRD-0002, PRD-0003 and PRD-0004 deferred to
this feature. Check each against what has shipped, and tell me which are settled and which the code or an accepted
ADR now contradicts.

First, ask me whether this is one PRD or two (async and cancellation, then error policies), with your recommendation.

Known from earlier work, to confirm in the code and then raise as questions:

- The machine tells a nested Fire from an overlapping one by comparing managed thread ids (StateMachine.cs:
  _activeThreadId, HoldMachine, QueueTrigger). After an await, an action can resume on another thread, so that check
  no longer works. What identifies "the same firing" instead?
- Triggers run to completion (ADR-0005). If an awaited action takes 30 seconds, what happens to a Cancel trigger fired
  meanwhile, to triggers arriving from FireFrom, to queries and to Dispose?
- OnEntry(async () => ...) compiles today but is not awaited, and an exception in it ends the program, even one thrown
  before the first await. Should the async methods have their own names, or should OnEntry and the others also accept
  a Task, so that this mistake cannot happen?
- Notifications are delivered synchronously at fixed points (ADR-0007). Does that still hold when a firing awaits, and
  on which thread?

Already decided:

- Keep the pattern in docs/explanation/transitions.md, "Actions that need to wait": a state for the waiting, with the
  work done outside the action. It stays beside async actions, with advice on when to prefer each. Only its warning
  that an async lambda is not awaited, and the FAQ entry on it, are revised.
- Getting started in both readmes gains a row in the table, not another example (docs/standards/documentation.md
  rule 6).

Timers and timeouts, external state storage, hierarchical states and the thread-safe queued mode belong to later
features. Where a choice here limits one of them, ask me, without adding anything for them now.

Compare with how Stateless handles async, as a reference only, and check it against its documentation or source.

**Drawn from the design backlog:** brief 05 (ASY-01 to ASY-16, ASY-E1 to ASY-E9, open questions), DD-07, DD-08, DD-11,
DD-13, DD-16, ES-4.2, UC-2, UC-6. Candidate ideas, not answers.

## Draft problem statement

A machine can only do work that finishes before `Fire` returns. Real actions often call a server, a database or a
device, and real guards often have to ask one. Today the only supported way is to give the waiting a state of its own
and do the work outside the machine. That is the better model when the wait matters to the application, but it is a lot
of ceremony for a short call, such as saving a record on entry.

The gap is also a trap. `OnEntry(async () => ...)` compiles, looks right and is not awaited: later actions run before it
finishes, and an exception in it usually ends the program.

A caller has no way to wait for such work, to give up on it, or to know which state the machine was left in.

## Scope sketch

**Appears in scope**

- Async entry, exit, transition and internal actions, and async guards
- `FireAsync`, with and without a payload, and cancelling it
- What identifies a firing once it can change threads, and what overlapping calls, sources, queries and `Dispose` meet
  while it waits
- `Fire`, `EvaluateTriggers`, `EvaluateTrigger` and `TriggerEvaluations` on a machine with async work
- Async queries
- What `GetDefinition` says about async guards and actions
- Samples, the explanation pages, the FAQ, and the row in both readmes' Getting started

**Appears out of scope**

- The `Throw` and `Observe` policies, an `Unhandled` result and an unhandled-trigger handler — Error policies, the next PRD
- Timers, state timeouts and external state storage — Timers, timeouts and external state
- Superstates and substates — Hierarchical states
- Firing safely from several threads — Concurrency, performance and release readiness

## Findings: the planning ideas against what has shipped

### Async and cancellation (this PRD)

| Item | Finding |
| ---- | ------- |
| ASY-01 async guards, actions and firing | **Open.** Not listed there: internal actions and dynamic-destination functions |
| ASY-02, ES-4.2 `Task`-based, never blocking | **Settled** by csharp.md rules 31 to 33. "No `IAsyncEnumerable` in the public API" is open, and nothing here needs one |
| ASY-03 accept a token | **Partly settled**: rule 31 makes it last and optional. What cancelling does is open |
| ASY-04 guards one at a time, in order | **Settled** by ADR-0003 and PRD-0002, whether or not a guard waits |
| ASY-05, DD-16 `Fire` is rejected when async work is needed | **Open.** "A configuration that needs async work" is ambiguous: any async registration on the machine, or one this trigger reaches? Checking only on arrival would fail after the state changed, for an entry action (ADR-0003) |
| ASY-06 a firing reports only its own outcome | **Contradicted for failures.** ADR-0005: a queued trigger's failure leaves the outermost call, so that call can throw although its own trigger succeeded |
| ASY-13, DD-07 consistent after a failure | **Settled** by ADR-0003. Accepted limit: a throwing `Transitioned` subscriber makes `States` miss that change. Cancellation is open |
| ASY-15 an async permitted-triggers query | **Superseded in shape** by PRD-0004: queries return every trigger as a `TriggerEvaluation`. Direction agreed there: the async query returns the same type, and the synchronous one throws |
| ASY-16 keep the waiting-state pattern | **Settled** by the captured input |
| DD-08 order of operations | **Settled** by ADR-0003 and ADR-0007. **Contradicted** in one part: there is no stream of every guard, only `Blocked` (PRD-0004) |
| ASY-E1 token already cancelled | **Open** |
| ASY-E2 cancelled during an entry action | State **settled** by ADR-0003 (the destination is kept). What the caller receives is **open** |
| ASY-E4 two overlapping `FireAsync` calls | **Settled** for two threads: the second throws (ADR-0005). **Open** for one thread: see finding 2 below |
| ASY-E5 a guard that never completes | **Open**: it holds the machine, and today `Dispose` would wait for it too |
| ASY-E6 several exceptions in one firing | **Settled** by ADR-0003: the first ends the firing, so there is never a second |
| ASY-E7 a synchronization context | Library side **settled** by rule 33. Its effect on subscribers is **open**: see finding 3 below |
| ASY-E8 a completed callback that throws | **Settled** by ADR-0007. It is a stream, not a callback |
| ASY-E9 cancelling a queued firing | **Open**, for a `FireAsync` made from inside an action |
| UC-2 payment | Async entry action in scope; its timeout is not. The sketch's `machine.Subscribe(...)` is now `machine.States.Subscribe(...)`. Its timeout conflicts with run to completion: see finding 6 below |
| UC-6 background job | Async actions in scope; retry timers are not. Permitted triggers shipped in PRD-0004 |

### Error policies (the next PRD)

| Item | Finding |
| ---- | ------- |
| ASY-07, ASY-08 `Throw` is the default | **Settled** as today's behaviour (ADR-0004). How to opt in to `Observe` is open |
| ASY-09, DD-13 what an error carries | **Partly contradicted**: `StateMachineError` shipped with the trigger, payload, state and exception, and no policy |
| ASY-10 one policy for everything | **Open**, and the API sketch disagrees with it: it has one policy for unhandled triggers and another for exceptions |
| ASY-11, DD-13 source failures are always published | **Contradicted** by ADR-0008: with no subscriber to `Errors`, they are thrown back into the source |
| ASY-12 a handled failure ends nothing | **Settled** by ADR-0008, while `Errors` has a subscriber |
| ASY-E3 an `Errors` subscriber that throws | **Settled** for sources (PRD-0003): thrown into the source and not reported again. Open for `Observe` |
| DD-11 blocked throws if the policy says so | **Contradicted**: under ADR-0004, throwing on a blocked trigger needs a new ADR |
| DD-11 an `Unhandled` result kind | **Open**; ADR-0004 leaves room for it |
| `Observe` and a subscriber's exception | **Conflict**: under ADR-0007, catching one needs a new ADR |
| `Observe` on `Errors` | **Conflict**: PRD-0003 and the XML documentation say a failure of `Fire` never appears there |

### Deferred by earlier PRDs

| From | Here | Next PRD |
| ---- | ---- | -------- |
| PRD-0002 | Async guards and actions, `FireAsync`, cancellation | The policies, an `Unhandled` kind, an unhandled-trigger handler |
| PRD-0003 | `FireAsync`, async actions, cancellation | Publishing `Fire`'s own failures |
| PRD-0004 | Async guards, an async query, a synchronous query that meets an async guard, and its open question on `TriggerEvaluations` | The policies |

## Findings: the known problems, confirmed

Each becomes a question in ROUND 1.

1. **Thread ids cannot identify an async firing.** Confirmed in `HoldMachine` and `QueueTrigger`. After an await, a
   `Fire` from the action looks like another thread's and throws.
2. **The check also fails the other way.** On a user interface thread, a second click while the first firing waits has
   the same thread id. It would be taken for a nested trigger and queued, not rejected.

   An `AsyncLocal` value is the obvious replacement. A trial showed that it follows an action across an await and is
   not seen by unrelated threads, but that `Task.Run` work and timers started by the action also carry it. They would
   count as part of the firing while it runs, and could use the queue at the same time as the action.
3. **The notification thread changes.** ADR-0007 promises "synchronously on the thread that is firing". With
   `ConfigureAwait(false)`, everything after an action that waited usually runs on a pool thread. A subscriber that
   updates a window works until the first action waits. The order of notifications need not change.
4. **A waiting firing holds the machine.** By today's rules, during a 30-second action:

   | Meanwhile | Today's rule |
   | --------- | ------------ |
   | A `Cancel` trigger from another thread | Throws (ADR-0005) |
   | A trigger from `FireFrom` | Fails: goes to `Errors`, or back into the source, which usually ends it (ADR-0008) |
   | `EvaluateTriggers`, or subscribing to `TriggerEvaluations` | Throws (ADR-0009) |
   | `State`, and subscribing to the other streams | Work |
   | `Dispose` | Returns at once, and takes effect after the 30 seconds. Nothing tells the action to stop |

5. **Three existing members are synchronous by contract.** An observable's `OnNext` and `Subscribe` cannot wait. So
   `FireFrom` cannot process each element "synchronously, in order" (ADR-0008) when a trigger needs async work, and
   `TriggerEvaluations` cannot give a new subscriber its first list when a guard is async.
6. **Run to completion limits a later feature.** A state timeout could not interrupt an async entry action of that
   state: its trigger would run only after the action ended. That is UC-2's own example.
7. **Awaiting a trigger fired from inside an action must not wait for it to run.** The queued trigger runs after the
   action, so each would wait for the other. ADR-0005 already avoids this: a nested call returns `Queued` at once.
8. **An `async` lambda given to `OnEntry` is not awaited.** Confirmed: every action parameter is an `Action`. A trial of
   the two ways to fix it:

   | Written by the consumer | If `OnEntry` also accepted a `Task` |
   | ----------------------- | ----------------------------------- |
   | `OnEntry(async () => ...)` and `OnEntry(() => SendAsync())` | Awaited: the mistake is impossible |
   | `OnEntry(() => Print())` | Unchanged |
   | `OnEntry(() => throw new IOException())` | Becomes an **async** action, so `Fire` would reject it |

   Under either naming, one-parameter overloads for the transition and for a token cannot coexist:
   `async value => ...` fits both and does not compile. UC-2's `OnEntryAsync(cancellationToken => ...)` has this problem.

## Stateless, for reference

Checked against the source and readme on its `dev` branch.

| Topic | Stateless |
| ----- | --------- |
| Names | Separate: `OnEntryAsync`, `OnExitAsync`, `InternalTransitionAsync`, `PermitIfAsync`, `FireAsync` |
| Cancellation | None: no method takes a token |
| `Fire` meets an async action | Throws `InvalidOperationException` on reaching it. For an entry action, the state has already changed |
| A second `FireAsync` while one waits | Queued by default, and its task completes at once, without the outcome. Tracked by a plain `bool`; the machine is documented as single-threaded |
| A failure with triggers queued | They stay queued, and run at the next call. Here they are discarded (ADR-0005) |
| Context | Not kept, unless `RetainSynchronizationContext` is set |
| Async queries | `GetPermittedTriggersAsync`. There is no `CanFireAsync` |
| A synchronous query meets an async guard | The source has an `InvalidOperationException` for this case. Which queries reach it was not traced |

## Clarifications

- **One PRD or two?** Two: async and cancellation here, then error policies. Until then `FireAsync` follows today's
  rules: failures are thrown to its caller, and failures of sources go to `Errors`.

## Open Questions

None yet.
