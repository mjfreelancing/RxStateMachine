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
- **Problem statement and scope.** Confirmed as written. Nothing else needed clearing up before ROUND 1.

## ROUND 1 — Requirements

> Answer inline after each `Answer:`. `unknown` is a valid answer, `n/a` drops the question, and
> `your call` accepts the recommendation. Add notes under `Other:` for a freeform answer.

**Taken as settled.** These follow from accepted ADRs, rule documents or PRD-0004. Object here if any should be reopened.

- Guards run one at a time, in registration order, and all before any action. Actions run in the order of ADR-0003,
  each awaited before the next starts. Synchronous and async ones can be mixed.
- A failure keeps the state reached, skips the rest and discards queued triggers. `FireAsync` throws it unwrapped.
- A guard cannot fire a trigger or ask about one, before or after an `await`.
- Everything async is `Task`-based, with the token last and optional on the machine's own methods.
- `EvaluateTriggersAsync` and both forms of `EvaluateTriggerAsync` return the same `TriggerEvaluation` as today. They
  follow ADR-0009, so a query that overlaps a firing from outside throws.
- `FireAsync` works on a machine with no async work, and then completes without waiting.

Objections:

### Configuring async work

#### 1. Which configuration methods get an async version?

- (a) Every method that takes an action or a guard: entry, entry from a trigger, exit, and the actions and guards of
  permits, reentries, internal transitions, fallbacks and dynamic permits — recommended, because a gap would have to be
  learned
- (b) Entry, exit and guards only
- Other:

Answer: A

#### 2. Can the destination function of a dynamic permit be async?

- (a) No, deferred until somebody needs it — recommended, because the destination can be looked up first and passed as
  the payload
- (b) Yes. Stateless has this (`PermitDynamicAsync`)
- Other:

Answer: B, with every mixture of guard and action, as in question 5: about 30 more overloads. A caller that looks the
destination up first pays for it even when a guard then blocks the trigger; only the machine knows whether it is needed.

- The function runs once, after the guards pass and before any action, and cannot fire a trigger.
- It always receives the token, as in question 4. Cancelling during it leaves the state unchanged.
- `Fire` throws before any guard runs when a registration for the trigger has an async destination function.
- Queries never call it, so it does not stop the synchronous ones.

Weighed and not chosen: deferring it; a state for the waiting, whose entry action looks the destination up, which suits a
lookup worth showing but is too much for a quick one.

#### 3. How are the async methods named, and how is the `async` lambda mistake prevented?

Finding 8 has the background. A further trial showed that the machine can recognise an `async` lambda passed as an
`Action` when it is configured, on .NET 10 and 11, without mistaking any other lambda for one.

- (a) Own names (`OnEntryAsync`, `PermitIfAsync`), and `OnEntry(async () => ...)` **throws when configured**, naming the
  method to use — recommended, because it catches the common mistake at the line that made it and adds nothing to the
  API. It misses `OnEntry(() => SendAsync())`, which the documentation would warn about
- (b) Own names, and both mistakes are **compile errors**, through extra overloads that exist only to be refused. Costs:
  roughly one such overload for each method that takes an action, and `OnEntry(() => throw ...)` no longer compiles
- (c) The same names: `OnEntry` and the others also accept a `Task`, so both forms are awaited. Cost:
  `OnEntry(() => throw ...)` silently becomes async, which question 7 may then reject. The repository has about 30 such
  lambdas, mostly in tests and examples
- (d) Own names and documentation only, as Stateless does
- Other:

Answer: A - this also follows the coding guidelines

#### 4. What does an async action or guard receive?

Today an action can take nothing, the transition, the payload, or the payload and the transition.

- (a) The same, always followed by the token: `cancellationToken => ...`,
  `(transition, cancellationToken) => ...`, `(payload, cancellationToken) => ...`,
  `(payload, transition, cancellationToken) => ...`. A guard gets the token, or the payload and the token —
  recommended, because nobody can overlook the token, and no two forms are ambiguous. Cost: an action that does not need
  it writes `_ => SaveAsync()`
- (b) As (a), plus a form with no parameters: `OnEntryAsync(() => SaveAsync())`. Shorter, and familiar from Stateless,
  but it hides that cancelling will not stop the work
- Other:

Answer: A - this approach also prevents capturing closures

#### 5. Which mixtures of guard and action can one registration have?

A synchronous guard is worth keeping, because it leaves the synchronous queries usable (question 18).

- (a) A synchronous or an async guard, with an async action. An async guard with a synchronous action returns
  `Task.CompletedTask` from the action — recommended, because it saves a set of overloads and costs one line
- (b) Every mixture
- Other:

Answer: B. The cost is about 12 overloads on top of the 56 that (a) needs, and returning `Task.CompletedTask` from a
synchronous flow is not natural. A trial of 11 typical calls showed that the compiler picks the right overload each time.

### Firing

#### 6. How does `FireAsync` report a mistake in the call itself, such as a wrong payload type or a disposed machine?

- (a) It throws at the call, before a task exists; everything else arrives when the task is awaited — recommended, as
  .NET's own async methods do for arguments. With `await machine.FireAsync(...)` there is no visible difference
- (b) Always through the task
- Other:

Answer: A

#### 7. What does `Fire` do on a machine that has async work? (ASY-05 proposes that it is rejected)

- (a) It throws before running anything if **any** async guard or action is configured on the machine — recommended,
  because the first test finds it, whichever trigger it fires. Cost: one async action means `FireAsync` everywhere
  outside actions
- (b) It throws, before any action runs, only if **this trigger** would need async work. `Fire` stays usable for the
  rest. Cost: a path that no test covers fails in production
- (c) It throws on reaching the async work, as Stateless does. An entry action is then skipped with the state changed
- Other:

Answer: B. `Fire` can be mixed with `FireAsync`. It throws before any guard runs when the trigger has an async guard, and
before any action runs when an action it would run is async. A follow-up trigger fired by an action that needs async work
fails as any queued trigger does: the outermost `Fire` throws, with its own move done.

#### 8. What can an action or a subscriber call to fire the next trigger during a `FireAsync`?

- (a) Either `Fire` or `FireAsync`. Both queue the trigger and return `Queued` at once, so awaiting one cannot deadlock —
  recommended, because a synchronous action or subscriber has only `Fire`
- (b) Only `FireAsync`
- Other:

Answer: A

### Recognising the same firing

#### 9. What identifies a trigger fired from inside the current firing?

- (a) An `AsyncLocal` value for `FireAsync`, and the thread for `Fire`, whose firing never changes thread — recommended:
  nothing changes for the consumer, and `Fire` should stay free of extra allocations
- (b) Something passed to the action, which it must use to fire. Exact, but a second way to fire, and a subscriber has
  nowhere to receive it
- (c) Nothing: every trigger that arrives while the machine is busy is queued, as in Stateless. This contradicts
  ADR-0005, and hides the second click of finding 2
- Other:

Answer: A

#### 10. Under 9(a), what about work an action started but did not await, such as `Task.Run` or a timer?

It carries the same identity, so the machine cannot tell it from the action.

- (a) While the firing runs, its triggers are queued like the action's own, safely even at the same moment. Once the
  firing has ended, they are ordinary calls from outside — recommended
- (b) The same, but documented as unsupported, with no protection when both fire at once
- Other:

Answer: A. Task.Run() should only be used if you understand the consequences.

### While a firing waits

#### 11. What happens to a trigger from outside, such as `Cancel`, while an action waits?

- (a) It throws, as an overlapping call does today. To stop the work, cancel the token; to accept other triggers during a
  wait, give the wait a state of its own — recommended, because it keeps ADR-0005 and is the advice you chose to keep
- (b) It waits its turn, and its task completes with its own outcome. This is the queued mode of a later feature
- (c) It is queued and returns `Queued` at once, as in Stateless. Its outcome is lost to the caller
- Other:

Answer: A - an example should be documented or be part of a sample

#### 12. What does `FireFrom` do on a machine that has async work?

- (a) Its triggers fail as `Fire` does in question 7, and the documentation shows the Rx way, in which each firing
  finishes before the next starts — recommended, because order, cancellation and failures are then in the consumer's
  hands, and ADR-0008 stays true:

  ```csharp
  using var input = triggers
      .Select(trigger => Observable.FromAsync(cancellationToken => order.FireAsync(trigger, cancellationToken)))
      .Concat()
      .Subscribe(_ => { }, error => Log(error));
  ```

  Cost: the first failure ends that input, unless the consumer catches it inside the `Select`
- (b) It starts an async firing for each element, and reports failures on `Errors`. An element that arrives during a wait
  fails as an overlap
- (c) As (b), but each input holds its elements until the previous one has finished. Needs an amendment to ADR-0008, and
  a decision on how many can wait
- Other:

Answer: A. Following 7(b), a trigger that needs no async work still arrives through `FireFrom` as it does today.

#### 13. What does `Dispose` do while an action waits?

- (a) As today: it returns at once and takes effect when the firing ends. To end it sooner, cancel the token first —
  recommended, because there is then one way to cancel
- (b) It also cancels the token the actions received. Cost: a machine disposed by its own action, as in the AuditLog
  sample, would cancel the rest of its own firing
- Other:

Answer: A

#### 14. Is there a `DisposeAsync` that waits for the firing to end?

- (a) No: await the `FireAsync` task, then dispose — recommended
- (b) Yes
- Other:

Answer: A. The `FireAsync` task already says when the firing has ended, and a `DisposeAsync` called from an action would
deadlock. It can be added later without breaking anyone.

### Cancelling

#### 15. What if the token is already cancelled when `FireAsync` is called?

- (a) The task is cancelled, nothing runs, and configuration stays open — recommended
- (b) The same, but configuration closes, because the arguments were valid
- Other:

Answer: A. A token belongs to one `FireAsync` call and the machine does not remember it, so a later `Fire` is unaffected.

#### 16. Where does the machine itself check the token?

Guards and actions always receive it, and can stop themselves.

- (a) Before each guard and each action **up to the commit**, and not after it: once the state has changed, the remaining
  entry actions run unless one of them stops — recommended, because a finished move is then not cut short between two
  actions. Exit actions that already ran are not undone (ADR-0003)
- (b) Before every guard and action, after the commit too
- (c) Nowhere: it only passes the token on
- Other:

Answer: A. The promise is: if you cancel before the state changes, it does not change.

#### 17. What does the caller receive when an entry action stops because of the token, after the state has changed?

- (a) `OperationCanceledException`, exactly as the action threw it, with `State` at the destination. This is the rule for
  any failing entry action, and `State` says whether the move happened — recommended
- (b) An exception derived from it that also carries the transition
- (c) No exception: a result with a new kind, `Cancelled`. Callers who ignore results would not notice
- Other:

Answer: A

### Asking what a trigger would do

#### 18. When do `EvaluateTriggers` and `EvaluateTrigger` throw because of an async guard?

PRD-0004 agreed that they throw. Async actions do not matter here, because a query runs guards only.

- (a) When any guard on the machine is async — recommended, if you choose 7(a), for the same reason
- (b) Only when the query would have to run one, in the current state. This matches 7(b)
- Other:

Answer: B, following 7(b).

#### 19. What does `TriggerEvaluations` do on a machine with an async guard?

- (a) Subscribing throws, and so does adding an async guard while it has a subscriber. Call `EvaluateTriggersAsync` after
  `FireAsync` instead — recommended, because `Subscribe` cannot wait for the first list
- (b) It works, but a new subscriber receives no list until the next trigger has run
- (c) It works, and the first list arrives some time after subscribing. Until then the machine is busy, and a trigger
  fired in that time throws
- Other:

Answer: A

#### 20. What if an action starts an async query and returns without awaiting it?

The firing would carry on while that query's guards still run, against ADR-0009.

- (a) The firing throws `InvalidOperationException` when the action returns, and says to await the query — recommended,
  because misuse elsewhere fails loudly too
- (b) The firing waits for the query to end
- (c) An async query inside a firing always throws
- Other:

Answer: A. The machine runs the guards itself, so it knows when a query starts and when it ends. It counts the queries started
inside the firing that have not ended, and checks the count each time an action or a subscriber returns. Above zero means that
one was not awaited. Question 31 settles what happens next.

### Triggers queued during an async firing

#### 21. Does the outer `FireAsync` token also cover the triggers queued behind it?

- (a) Yes: they run before that call returns, so cancelling it discards those not yet started, and the call throws
  `OperationCanceledException` — recommended
- (b) No: it covers its own trigger only
- Other:

Answer: A

#### 22. What does a token given to a **nested** `FireAsync` do? (ASY-E9)

- (a) It covers that trigger, along with the outer token. If it is cancelled, that is a failure of a queued trigger: it
  leaves the outermost call and discards the rest (ADR-0005) — recommended, as no new rule is needed
- (b) As (a), but if it is cancelled before its turn, only that trigger is dropped, and the rest run. Nobody is told
- (c) It is ignored, and documented so
- Other:

Answer: A

### Threads and notifications

#### 23. On which thread do actions and subscribers run after an action has waited?

Their order, one at a time, does not change under any option.

- (a) On whichever thread the work resumed, usually a pool thread. A subscriber that updates a window uses `ObserveOn`,
  and an action must switch threads itself — recommended, because it is the usual behaviour of a .NET library and
  follows csharp.md rule 33. Cost: a window that works today can fail once an async action is added
- (b) As (a), with an option on the machine to return to the caller's context, like Stateless's
  `RetainSynchronizationContext`. Safer for user interfaces. Costs: the machine's first option, an exception to rule 33,
  and a caller that blocks on the task can deadlock
- (c) Always the caller's context. The same exception and the same deadlock, with no way out
- Other:

Answer: A

#### 24. Are there async subscribers, like Stateless's `OnTransitionedAsync`?

- (a) No, excluded: an async entry or exit action does this, and Rx subscribers are synchronous — recommended
- (b) Deferred until somebody needs them
- (c) Yes, in this feature
- Other:

Answer: A

### The definition

#### 25. Does `GetDefinition` say which guards and actions are async?

- (a) Yes: an `IsAsync` property on `GuardDefinition` and `ActionDefinition` — recommended, because a test or a diagram
  can then show why `Fire` is refused
- (b) No
- Other:

Answer: A

### Later features

#### 26. A state timeout could not interrupt an async entry action of its own state (finding 6). Is that acceptable?

- (a) Yes: note it for Timers, timeouts and external state, which decides how a timeout treats a waiting action —
  recommended, because the waiting-state pattern already supports timeouts
- (b) No: discuss it now, because it would change question 11
- Other:

Answer: A

I found no choice here that limits external state storage or hierarchical states. For the queued mode, 11(a) leaves it
free to define waiting.

### Performance, samples and documentation

#### 27. What is expected of performance?

- (a) `Fire` allocates no more than today, shown by the existing benchmarks. A benchmark of `FireAsync` is added and
  recorded in the allocation history, with no target — recommended
- (b) As (a), with a target for a `FireAsync` that never has to wait
- (c) No expectation
- Other:

Answer: A

#### 28. Which samples?

- (a) Three small new ones — recommended:
  1. an async entry action that saves a record, and what the caller sees when saving fails
  2. one firing cancelled before the state changes, and one after
  3. an async guard, with `EvaluateTriggersAsync` enabling a button
- (b) As (a), plus the Rx input of question 12 as a fourth
- (c) Extend OrderLifecycle and WizardButtons instead
- Other:

Answer: B

#### 29. Where is it explained?

- (a) A new page, `docs/explanation/async.md`, holding the rules, the cancellation table and when to prefer a state for
  the waiting. "Actions that need to wait" keeps its pattern and links there. New FAQ entries for people coming from
  Stateless — recommended, because `transitions.md` is already long
- (b) All in `transitions.md`
- Other:

Answer: A

## ROUND 2 — Clarifications

> The same rules as ROUND 1: `unknown`, `n/a` and `your call` are all valid.

**What the ROUND 1 answers imply.** Nobody has stated these, but they follow from the answers named. Object here if any is
not what you meant.

- **The token is also checked just before the commit** (16), so a transition action that ignores it does not let the state
  change. An internal transition has no commit: once its action has started, the machine does not check again.
- **Cancelling during an entry action that ignores the token** (16, 21): the call returns normally if nothing is queued, and
  throws `OperationCanceledException` if a trigger is still waiting behind it.
- **A nested `FireAsync` whose token is already cancelled** (15, 22) is not queued. Its task is cancelled.
- **A queued trigger may need async work when the outermost call is `FireAsync`** (7, 12), whoever queued it: `Fire`,
  `FireAsync` or a source that emitted inside an action.
- **Only one query at a time inside a firing** (20, ADR-0009). `Task.WhenAll` over two `EvaluateTriggerAsync` calls throws;
  `EvaluateTriggersAsync` asks about them all.
- **Work that an action did not await** (10) is taken for a guard while a guard runs, so a trigger it fires at that moment
  throws.
- **`OnEntry` also refuses an `async void` method** passed by name (3), with the same `ArgumentException` as a lambda.
- **An async action, guard or destination function that returns `null` instead of a task** fails the firing with
  `InvalidOperationException`, as a destination function that returns `null` does today.
- **An action that never ends and ignores its token holds the machine for good** (11, 13, 16). Accepted, and documented.

Objections:

#### 30. Do `Fire` and the synchronous queries refuse an async guard by the same rule?

Questions 7 and 18 differ slightly. Suppose a state permits `Ship` with a synchronous guard first and an async one second,
and the first passes. Under 7, `Fire` throws because the trigger **has** an async guard. Under 18, `EvaluateTrigger` answers
`Permitted`, because it did not **have to run** the async one.

- (a) Both throw when the trigger has an async guard in the current state, whether or not it would be reached —
  recommended, because the result then depends on the configuration and not on the data, so a test finds it, and a query never
  says `Permitted` for a trigger that `Fire` refuses for its guards. `EvaluateTriggers` throws when any trigger in the state
  has one
- (b) Both throw only on reaching an async guard. Fewer refusals, but it works or fails depending on the data
- (c) Leave them different
- Other:

Answer: A

#### 31. When an action did not await its query, does the firing wait for that query before it throws?

- (a) Yes: it waits for the query to end, then throws `InvalidOperationException` — recommended, because throwing at once
  would free the machine while a guard is still running, and the next trigger could then run guards at the same time
- (b) No: it throws at once, and the query stops after the guard it is running. That one guard can overlap the next trigger
- Other:

Answer: A

#### 32. What does an async query do inside a synchronous `Fire`?

`Fire` cannot wait, so 31(a) is impossible there.

- (a) It follows the rule for synchronous queries: it answers when no async guard is involved, and otherwise throws —
  recommended, because it then never has to wait, and cannot be left unfinished
- (b) It always throws. Use `EvaluateTriggers`
- Other:

Answer: A

## Open Questions

None yet.
