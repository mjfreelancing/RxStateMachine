# Observable Surface and Trigger Input PRD

**Status:** In Progress
**Priority:** High
**Last Updated:** 2026-12-30
<!-- **Amended:** <yyyy-mm-dd> — <count> amendments, see [Amendments](#amendments). Uncomment only once the document is Complete and a later change has overtaken it. -->
**Feature ID:** 0003
**Discovery:** complete
**Builds on:** [PRD-0002](PRD-0002-core-transitions.md)
**Scope:** Makes the machine a reactive producer and consumer. A consumer subscribes to the current
state (`States`), to each transition at the commit (`Transitioned`) and after its entry actions
(`TransitionCompleted`), and to failures of observable input (`Errors`); drives the machine from any
observable of triggers or payloads with `FireFrom`; and disposes the machine, which completes its
streams. Notifications are delivered synchronously at fixed points in the transition order, and their
behaviour follows what users of Stateless, Rx.NET and ReactiveUI already know. The feature adds seven
samples, a readme for every sample, two explanation pages (the observable surface, and error handling), an FAQ page of known
differences, and the observable examples in both readmes. It does not provide a guard-result or permitted-triggers stream, timestamps
or an injected scheduler, publishing of `Fire`'s own failures, async firing, or concurrent firing; each
is deferred to the later feature named under [Out of Scope](#out-of-scope).

## Problem Statement

RxStateMachine is meant to be observable-first, but today nothing on it can be observed. A consumer
configures a machine, calls `Fire` and reads `State` or the returned `Transition`; there is nothing to
subscribe to. A UI that shows the current state, a logger that records every transition, or a hook that
saves the state on change must poll `State` or wrap every `Fire` call by hand. Nor can a machine be
driven by a stream: a consumer whose triggers come from a message bus, UI events or a timer subscribes
to that source and calls `Fire` themselves, and decides alone what happens when the source errors,
completes, or emits a trigger the machine rejects.

The root README promises both a producer and a consumer, and every later feature (introspection, async
and error policies, timers, hierarchy, persistence) attaches to a notification model: what is emitted,
at which point of the transition order, on which thread, and what happens when a subscriber throws.
Until that model exists, the readmes can only show a `Fire`-only example.

## Actors

| Actor | Definition | What it can do or cause |
| ----- | ---------- | ----------------------- |
| Consumer | Application code that creates, configures, fires, observes and disposes a machine | Subscribes to the streams, connects inputs, disposes the machine |
| Consumer callbacks | Guards, actions and dynamic-destination functions the machine invokes | Decide and run side effects; throw; fire further triggers |
| Subscribers | Observers of the machine's streams | Receive notifications synchronously; throw; fire further triggers; subscribe and unsubscribe |
| Input sources | Observables connected with `FireFrom` | Push triggers or payloads; error; complete; emit from any thread |

## Terms

- **Notification** — one call to a subscriber's `OnNext` on one of the machine's streams.
- **Input** — one connection made by `FireFrom` between a source observable and the machine, ended by disposing it.
- **Input trigger** — a trigger that arrived through an input rather than from a call to `Fire`.
- **Input failure** — an input trigger that is unhandled, faults, has a subscriber throw while it is processed, arrives while another thread is firing, or is one `Fire` would reject before running it; and a trigger queued by an action or a subscriber while an input trigger is processed, when it fails (D1).
- **Commit** — as in PRD-0002: the point at which the machine's current state becomes the destination.

## Public API

Names below were agreed in discovery; exact signatures and overloads are settled in delivery and
recorded in the public API files and XML documentation.

- **`StateMachine<TState, TTrigger>`** gains:
  - `States`, an `IObservable<TState>` that gives a new subscriber the current state, then each change;
  - `Transitioned` and `TransitionCompleted`, each an `IObservable<Transition<TState, TTrigger>>`;
  - `Errors`, an `IObservable<StateMachineError<TState, TTrigger>>`;
  - `FireFrom(source)` taking an `IObservable<TTrigger>`, and `FireFrom(trigger, payloads)` taking a `TriggerWithPayload<TTrigger, TPayload>` descriptor and an `IObservable<TPayload>`, each returning an `IDisposable`;
  - `IDisposable`.
  The machine itself is not an observable.
- **`StateMachineError<TState, TTrigger>`**, a new immutable sealed record class: the trigger, its payload (`object?`), the machine's state when the failure surfaced, and the exception, unwrapped.
- **`Transition<TState, TTrigger>`** gains `IsReentry`, a read-only convenience that is `true` exactly when the kind is `Reentered`.

## Requirements

### A. The streams

- **A1.** `States` is hot: a subscriber receives the current state as soon as it subscribes, then each later change. It is a property of the machine; the machine does not implement `IObservable<TState>`.
- **A2.** `Transitioned`, `TransitionCompleted` and `Errors` replay nothing: a subscriber receives only what happens after it subscribes.
- **A3.** No stream exposes a subject, an observer or any other way to push values into it. Every stream composes with standard Rx operators and honours the Rx grammar: notifications to one subscriber never overlap, and nothing follows completion.
- **A4.** No stream calls `OnError`. Every stream completes when the machine is disposed, and only then.
- **A5.** `Transition` gains `IsReentry`, `true` exactly when its kind is `Reentered`. Its XML documentation explains that `Transitioned` means the state changed, and that a reentry ran exit and entry actions without changing the state.

### B. What is emitted, and when

- **B1.** Notifications are delivered synchronously on the thread that is firing, before `Fire` returns ([ADR-0007](../adr/ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md)).
- **B2.** At the commit, after the transition action and before the entry actions, `Transitioned` is notified first and then, if the state changed, `States`.
- **B3.** `TransitionCompleted` is notified after the last trigger-specific entry action.
- **B4.** The transition streams carry only results of kind `Transitioned` and `Reentered`. A `Blocked`, `Internal` or `Queued` result is returned by `Fire` and never appears on a stream.
- **B5.** `States` is notified only when the state changes (a `Transitioned` result). A reentry does not notify it again.
- **B6.** A trigger fired from inside an action or a notification produces its notifications when it runs, in firing order, before the outermost `Fire` returns.
- **B7.** A fault before the commit produces no notification. A fault after the commit leaves `Transitioned` and `States` notified, and `TransitionCompleted` not notified.
- **B8.** Notifications carry no timestamp and no duration, and the machine takes no scheduler.

### C. Subscribers

- **C1.** An exception thrown by a subscriber propagates out of `Fire` unwrapped, exactly as an action's exception does: the state is left as for a fault at that point, the subscribers after it miss that notification, the remaining actions are skipped, and `TransitionCompleted` is not notified. The subscriber that threw stays subscribed. A stream not yet notified is not notified either: when a subscriber to `Transitioned` throws, `States` subscribers miss that change until the next one, while `State` and a new subscriber to `States` give the new state. When a new subscriber to `States` throws while receiving the current state, the exception leaves `Subscribe` unwrapped and the subscription is removed, because the caller has nothing to dispose it with.
- **C2.** A trigger fired from inside a notification is queued, as one fired from an action is: that `Fire` returns `Queued`, and the trigger runs when the current one completes.
- **C3.** Subscribing and disposing a subscription are safe from any thread at any time, including while another thread is firing. A new subscriber to `States` receives the current state and then every later change, with none missed or duplicated.

### D. The errors stream

- **D1.** `Errors` carries a `StateMachineError` for each input failure, and nothing else: an input trigger that is unhandled; a guard, action or dynamic-destination function that throws while processing it; a subscriber that throws while it is processed; an input trigger that arrives while another thread is firing; or an element `Fire` would reject before running it (a payload missing, of the wrong type or `null`, or a trigger pushed from inside a guard or a dynamic-destination function). A `null` trigger is the exception: an error cannot carry it, so it is always rethrown into the source's `OnNext`.
- **D2.** A failure of `Fire` is never published on `Errors`; it reaches the caller of `Fire` as before. A trigger queued by `Fire` while the outermost call is an input has no caller left to throw to, so its failure is an input failure, and the error names the trigger that failed.
- **D3.** When `Errors` has no subscriber at the moment of an input failure, the exception is rethrown into the source's `OnNext` instead, as the same instance with its original stack trace.
- **D4.** An exception thrown by a subscriber to `Errors` propagates into the source's `OnNext` and is not published again.
- **D5.** An input trigger that was queued behind a call to `Fire` and then fails is published on `Errors`, and that `Fire` returns its own transition. With no subscriber to `Errors`, the source's `OnNext` has already returned, so the exception propagates out of the outermost call instead. Either way, the triggers queued behind the failed one are discarded.

### E. Observable trigger input

- **E1.** `FireFrom(source)` connects an observable of triggers, and `FireFrom(trigger, payloads)` an observable of payloads for a trigger whose payload type is declared. Each returns an `IDisposable` that stops that input only ([ADR-0008](../adr/ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md)). When a source throws while it is being subscribed to, for example because a trigger it emitted at once failed, the exception leaves `FireFrom` and that input ends, because the caller has nothing to dispose it with.
- **E2.** Each element is processed exactly as `Fire` would process it, synchronously inside the source's `OnNext`, in the order the source emits.
- **E3.** A blocked or internal result from an input trigger is not reported anywhere.
- **E4.** After an input failure that is published on `Errors`, the input stays connected and processes later elements.
- **E5.** A source's error is rethrown on the thread that raised it, as the same instance with its original stack trace, and that input ends. A source's completion ends that input without any notification.
- **E6.** An input trigger arriving while another thread is firing is not queued or serialised: it fails as an overlapping `Fire` does, and the failure is an input failure (D1). An input trigger pushed on the firing thread itself, for example from an action, is queued as a trigger fired from an action is.
- **E7.** A single source that emits faster than the machine processes has every trigger processed, in order, with none dropped.
- **E8.** Disposing an input while one of its triggers is being processed lets that trigger, and the triggers it queued, finish; no further element is taken from that input.
- **E9.** Several inputs can feed one machine, each disposed independently.

### F. Disposal

- **F1.** The machine implements `IDisposable`. Disposing it completes every stream (existing subscribers receive `OnCompleted` and no further state) and ends every input. A second `Dispose` does nothing.
- **F2.** After disposal, `Fire`, `FireFrom`, `Configure`, `SetTriggerPayload` and reading `State` throw `ObjectDisposedException`, and so does subscribing to any stream, as a disposed Rx subject's `Subscribe` and `BehaviorSubject.Value` do.
- **F3.** `Dispose` never throws. Called from inside a firing (an action or a subscriber), or from another thread while a firing is in progress, it takes effect when the current trigger finishes; triggers still queued are discarded. An exception thrown while a subscriber is completing is ignored, and the remaining subscribers still complete. An exception a source throws while it is being unsubscribed is ignored too, and the remaining inputs still end.

### G. Benchmarks and allocation history

- **G1.** The benchmark project gains benchmarks for a transition observed by subscribers, reporting allocated bytes. No allocation or latency requirement applies. The end of delivery records an entry in `docs/allocation-history.md`, and the before/after comparison of `testing.md` rule 26 is made. The same page gains one set of representative timings, measured on the final engine, with the hardware and runtime they came from and a note that readers should run the benchmarks themselves.

### H. Samples and documentation

- **H1.** Seven new samples, one console project each under `samples/`, in `RxStateMachine.slnx`, run by the build script. Each does the same thing on every run, whatever the timing, and exits non-zero when its result is wrong. `samples/README.md` lists them all.
  - **OrderProgress** (an order's `States` drives a printed progress line, and `Transitioned` logs each step).
  - **DeviceConnection** (a device driven by an observable of connection events made with `ToObservable`, with no waiting, including a failing input trigger seen on `Errors`).
  - **VenueEntry** (turnstiles on several threads feed one machine, serialised by a shared lock, and the number admitted is always exactly the capacity) (I8).
  - **PaymentMessages** (payments arrive as payloads from a message source: a bad message ends the input when nothing subscribes to `Errors`, and does not when something does; a dropped connection is recovered with `Retry` on the source) (I6, I10, E5).
  - **AuditLog** (transitions are saved in batches with `Buffer`; the machine is disposed from an entry action, the last partial batch arrives on completion with its handler catching its own failure, and using the machine afterwards throws) (I12, I13, F3).
  - **SlowDisplay** (a slow subscriber makes `Fire` wait, and `ObserveOn` moves its work off the firing thread; it prints the order of events, never timings) (I3).
  - **StreamComparison** (prints what `Fire` returns and what each stream reports for a move, a reentry, an internal transition, a blocked trigger and a late subscriber) (I1, I4, I5).
- **H2.** The root README keeps its `Fire` getting-started example and adds a short subsection after it with two excerpts taken from the samples: a state subscription and observable trigger input. The package readme gains the same two excerpts.
- **H3.** `docs/explanation/observable-surface.md`, "How the observable surface works": when each stream is notified relative to the transition order, on which thread, what a subscriber may do, how input behaves (including, for sources that emit from several threads, `Synchronize` with one lock shared by every input, `Merge` and `ObserveOn`), and disposal, compared with Rx's subjects. It links to the FAQ (H6) for differences from other libraries. Mermaid sequence diagrams show a transition with its notifications and an input with its failure paths.
- **H4.** `docs/explanation/error-handling.md`: every way a failure surfaces (`Fire`'s exceptions and the `Blocked` result, faults and the state they leave, subscriber exceptions, input failures and `Errors`, source errors, an exception ignored while a subscriber completes, including a handler that runs on completion after `Buffer` or `ToList`, use after disposal), each with a short example and Mermaid diagrams where they help. `transitions.md` and `observable-surface.md` link to it rather than repeat it. `docs/README.md` lists both new pages.
- **H5.** XML documentation on every new public member says whether its stream is hot or cold, whether it replays, when it completes, on which thread it is notified, and what throws. `FireFrom` documents source errors and completion and shows `Do`, `Catch` and `Retry` on the source for a consumer who wants to recover. `States` says that it carries the current state and each change, not the list of configured states. The `Transitioned` stream says that it also carries reentries, which the `Transitioned` kind excludes.
- **H6.** `docs/explanation/faq.md`, titled *FAQ and known differences*: short questions and answers for the whole library, each linking to the page that explains the behaviour in full. Later features add to it. Each statement about another library is checked against its documentation or source, and says what that library does and why this one differs. `docs/README.md` lists the page. It covers at least:
  - **For Stateless users:** a refused trigger returns `Blocked` rather than throwing; the `Transitioned` kind excludes reentry; triggers fired during a firing are already queued, as with `FiringMode.Queued`; `States` is the live state, not the list of configured states; there is no `Ignore`, and an internal transition with no action takes its place.
  - **For Rx.NET users:** disposing the machine completes its subscribers, where a disposed subject sends nothing; an exception thrown while a subscriber is completing is ignored; a chain of operators detaches when its subscriber throws, while a direct subscription stays; a subscriber that throws on the first value of `States` is removed, where a `BehaviorSubject` keeps it; only `States` replays; no stream calls `OnError`, so `Catch` and `Retry` on one have nothing to act on.
  - **For ReactiveUI users:** how `Errors` compares with `ThrownExceptions`, and `FireFrom` with `InvokeCommand`.
  - **Scenarios for anyone:** a throwing subscriber stops the transition, and `States` can miss that change; an input failure nobody watches usually ends the input; a blocked input trigger leaves no trace; a failure of `Fire` never appears on `Errors`; the `Transitioned` stream carries reentries; sources that emit from several threads need one lock shared by every input (`Synchronize(gate)`), `Merge` or `ObserveOn`, because a separate `Synchronize()` on each input does not stop two inputs from overlapping; `ToList` and `LastAsync` wait until the machine is disposed; `Dispose` called from another thread during a firing returns before the streams complete.
- **H7.** Every sample, the three existing ones included, has its own `README.md`: a short overview to read before the source, saying what the sample does, why it exists (what it demonstrates), how to run it and where to read more. `samples/README.md` stays the index and links to each. Rule 27 of [testing.md](../standards/testing.md) says that a sample has a readme.

## Edge Cases

- **I1.** A subscriber subscribes after several transitions — it receives only the current state on `States`, and nothing past on the other streams (A1, A2).
- **I2.** A subscriber subscribes from inside a notification — it receives the current state on `States` and later notifications (C3).
- **I3.** A slow subscriber — `Fire` returns later; the order every subscriber sees is unchanged (B1).
- **I4.** A reentry — appears on both transition streams with kind `Reentered` and `IsReentry` true; `States` is not notified (B4, B5, A5).
- **I5.** An internal transition or a blocked trigger from `Fire` — returned, with no notification (B4).
- **I6.** A subscriber throws while an input trigger is processed — an input failure: published, or rethrown into the source (C1, D1, D3).
- **I7.** A subscriber fires a trigger, and a later subscriber of the same notification throws — the queued trigger is discarded, as with a faulting action (C1, C2).
- **I8.** A source emits on several threads at once — overlapping triggers fail as input failures (E6); the documentation shows `Synchronize`, `Merge` and `ObserveOn` (H3), and VenueEntry shows the shared lock (H1).
- **I9.** Two sources on the same thread — their triggers are processed in arrival order (E2, E9).
- **I10.** A source emits a trigger the current state does not handle — an input failure (D1, D3, E4).
- **I11.** An input is disposed while its trigger is being processed — E8.
- **I12.** `Dispose` is called from a subscriber, from an action, or from another thread during a firing — F3.
- **I13.** Subscribing, firing, reading `State` or connecting an input after disposal — `ObjectDisposedException` (F2).
- **I14.** A subscriber to `Errors` throws — the exception propagates into the source (D4).
- **I15.** A subscriber to `States` throws while it receives the current state — the exception leaves `Subscribe`, and that subscriber receives nothing more (C1).
- **I16.** A source emits a trigger while it is being subscribed to, and the trigger fails with `Errors` unwatched — the exception leaves `FireFrom`, and nothing more is taken from that source (E1, D3).

## Requirement Coverage

Planned; completed during delivery. SM is `StateMachineFixture` in `tests/RxStateMachine.Tests/`; the
name after each is the nested test class to be added.

| Requirement | Verified by |
| ----------- | ----------- |
| A1 | SM.States: current state on subscribe, then each change; the public API files show no `IObservable<TState>` on the machine |
| A2 | SM.Transitioned, SM.TransitionCompleted, SM.Errors: no replay to a late subscriber |
| A3 | The public API files (no subject or observer exposed); SM stream tests composing with Rx operators |
| A4 | SM.Disposal: every stream completes; no stream test sees `OnError` |
| A5 | SM.Fire, `IsReentry` for each kind; the XML documentation, manual test A2 |
| B1 | SM.Notifications: delivered before `Fire` returns, on the firing thread |
| B2, B3 | SM.Notifications: the order around the commit and after the last entry action |
| B4, B5 | SM.Transitioned and SM.States: blocked, internal and queued results absent; reentry not re-emitted on `States` |
| B6 | SM.Notifications: queued triggers notified in firing order |
| B7 | SM.Notifications: faults before and after the commit |
| B8 | The public API files: no timestamp member and no scheduler parameter |
| C1 | SM.Subscribers: the exception propagates unchanged, the state left, later subscribers skipped, completed not notified, the subscriber still subscribed; a subscriber that throws on the current state is removed |
| C2 | SM.Subscribers: a trigger fired from a notification returns `Queued` and runs next |
| C3 | SM.Subscribers: subscribing and unsubscribing from another thread during a firing; a stress test in the default run, with 10,000 transitions over numbered states on one thread while four threads subscribe to `States` and unsubscribe, each subscription seeing consecutive states, seeded with the seed written to the output |
| D1–D5 | SM.Errors: each kind of input failure, nothing from `Fire`, the rethrow with no subscriber, a throwing `Errors` subscriber, queued triggers of mixed origin |
| E1–E9 | SM.FireFrom: plain and payload sources, processing as `Fire`, dropped results, staying connected, source errors and completion, another thread, a fast source, disposing mid-firing, several sources |
| F1–F3 | SM.Disposal: completion, a subscriber that throws while completing, idempotence, every member afterwards, disposing from an action, a subscriber and another thread |
| G1 | The benchmark project, built by `build.ps1`; the allocation-history entry and the representative timings |
| H1 | The seven samples, run by the build's "Run the samples" step; `samples/README.md` |
| H2 | Both readmes; the `docs-check` readme-example check; manual test A1 |
| H3, H4 | The two pages and `docs/README.md`; manual test B1 |
| H5 | The XML documentation; manual test A2 |
| H6 | The page and `docs/README.md`; manual test B1 |
| H7 | The ten sample readmes and `samples/README.md`; manual test B2 |
| I1–I16 | The fixture classes named for the requirements each case cites |

## Out of Scope

**Deferred** items are planned for a later feature; **excluded** items are not planned at all.

- A guard-result stream, and blocked triggers reported on it — **deferred** to Introspection and diagnostics.
- A permitted-triggers stream and query — **deferred** to Introspection and diagnostics.
- Timestamps and the injected scheduler — **deferred** to Timers, timeouts and external state. A consumer can apply Rx's `Timestamp` to a stream meanwhile; delivery is synchronous, so it records the commit time.
- Publishing `Fire`'s own failures (an `Observe` error policy), `FireAsync`, async actions and cancellation — **deferred** to Async, cancellation and error policies.
- Queuing or serialising concurrent callers and inputs — **deferred** to Concurrency, performance and release readiness. Stateless users read "queued" as run to completion on one thread, which the default machine already does; that feature names its mode with this in mind.
- Property-based tests — **deferred** to the first feature whose invariants call for them.
- A duration on transitions — **excluded**: measurable from the two transition streams with Rx's `TimeInterval` or `Timestamp`.
- A separate state-change stream — **excluded**: `Transitioned` already carries the source, destination and kind.
- A delivery scheduler option — **excluded**: consumers apply `ObserveOn`.
- Replay on the transition and errors streams — **excluded**: a replayed transition or error looks like a new one.
- Lifecycle callbacks beyond the streams (entering or entered a state, firing or fired a trigger, exception hooks) — **excluded**: the transition streams, actions and `Errors` cover them.
- A source's own error on `Errors` — **excluded**: it is rethrown on its thread (E5).
- Throwing on a refused trigger, as Stateless does — **excluded**: a refused trigger keeps returning `Blocked` ([ADR-0004](../adr/ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md)).

## Known Risks and Accepted Limitations

- **A subscriber can stop a transition** — a throwing subscriber leaves the transition where it was, as a throwing action does (C1). Accepted because it is what Stateless and Rx.NET users expect; a consumer who wants isolation catches inside the subscriber.
- **An unwatched input failure usually ends the input** — with no subscriber to `Errors`, the exception goes back into the source, and an Rx chain ends (D3). Accepted so that nothing fails silently; subscribing to `Errors` keeps the input alive.
- **Blocked input triggers are invisible** — until the guard-result stream arrives, a refused input trigger leaves no trace (E3). Accepted to match `InvokeCommand`, which drops a refused value.
- **The state in an overlap failure may be mid-transition** — for an input trigger rejected because another thread is firing, the error's state is read while that firing runs. Accepted until concurrent firing exists.
- **Disposal from another thread is deferred** — `Dispose` called during another thread's firing returns before the streams complete (F3). Accepted so that `Dispose` never throws and a transition is never cut in half.

## Assumptions

- `ExceptionDispatchInfo` keeps an exception's original stack trace when it is rethrown on another call path (it does, on every target per [ADR-0001](../adr/ADR-0001-the-library-targets-net10-and-above.md)).

## Decisions Carried Into This Document

| Decision | Resolution | ADR |
| -------- | ---------- | --- |
| When, where and how notifications are delivered | Synchronously on the firing thread at the commit and after the last entry action; a subscriber's exception propagates like an action's; a trigger fired from a notification is queued; no stream errors | [ADR-0007](../adr/ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md) |
| How triggers arrive from observables, and where their failures go | `FireFrom` returning `IDisposable`; input failures on `Errors`, or rethrown into the source when unwatched; a source error rethrown on its thread; no implicit serialisation | [ADR-0008](../adr/ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md) |
| How a consumer subscribes to the state | A `States` property. Rejected: the machine implementing `IObservable<TState>`, because a class can usefully be only one observable, so the other three streams would be properties anyway, and the `Subscribe(Action<T>)` extension, in the always-imported `System` namespace, would appear on the machine for every `Fire`-only user | — |
| Stream names | `States`, `Transitioned`, `TransitionCompleted`, `Errors`: the transition streams take Stateless's `OnTransitioned` and `OnTransitionCompleted` names. Rejected: `Transitions` with `TransitionsCompleted` (reads as an Rx completion signal) or `CompletedTransitions` (unfamiliar to Stateless users); renaming `States`, whose clash with Stateless's `GetInfo().States` is on a separate description object | — |
| Which results the transition streams carry | `Transitioned` and `Reentered`. Rejected: adding `Blocked` and `Internal`, because Stateless raises no transition event for either and `InvokeCommand` drops a refused value; adding `Queued`, a placeholder that would appear before the trigger's real result | — |
| When `States` is notified | On a change of state only. Rejected: on every result on the transition streams, which re-emits an unchanged state; on every commit, which re-emits it on a reentry | — |
| Order at the commit | `Transitioned`, then `States` | — |
| A separate state-change stream | None | — |
| Timestamp, duration, scheduler | None in this feature | — |
| Reentry on `Transition` | `IsReentry`, a convenience over the kind. Rejected: removing `Reentered` so a reentry is `Transitioned` with `IsReentry` true, as in Stateless, which would reverse PRD-0002's result kinds and make `Transitioned` no longer mean the state changed | — |
| The role of `Errors` | Input failures only, so a long-lived input survives a bad trigger when watched. Rejected: no errors stream in this feature, which would leave `FireFrom` unusable for a source such as a message bus | — |
| What an error carries | One sealed record: trigger, payload, state, exception. Rejected: a base record with subtypes, needed only if a source's own error were published; a field naming the source of the failure, unneeded once a subscriber's exception during an input trigger counts as that trigger's failure | — |
| An input failure nobody watches | Rethrown into the source, with its original stack trace, as Rx and ReactiveUI make an unobserved failure loud | — |
| Disposal | `IDisposable`; completes every stream, then every member throws `ObjectDisposedException`, `State` included, as a disposed Rx subject does. Rejected: not disposable, which leaves streams that never complete; subscribing after disposal completing at once instead of throwing; `State` staying readable, which differs from `BehaviorSubject.Value` | — |
| Disposing during a firing | Never throws; takes effect when the current trigger finishes. Rejected: throwing from another thread, against the .NET guideline that `Dispose` should not throw and against Rx's subjects | — |
| A subscriber to `Transitioned` that throws | `States` is not notified of that change, as everything after an action's exception is skipped. Rejected: notifying `States` before rethrowing, an exception to the rule that a subscriber behaves like an action | — |
| A queued trigger that fails when inputs and `Fire` mix | An input failure when the failed trigger came from an input or the outermost call is an input. Rejected: the outermost call alone deciding, which would throw a watched input failure at the caller of `Fire` | — |
| Elements `Fire` rejects before running them | Input failures, so a malformed message does not end a watched input; a `null` trigger is always rethrown. Rejected: rethrowing them all as programming mistakes | — |
| Proving C3 | A short stress test in the default test run. Rejected: outside the default run, where CI would never exercise it; deterministic tests only, against [testing.md](../standards/testing.md) rule 25 | — |
| A subscriber that throws while completing | Ignored, and the remaining subscribers still complete. Rejected: throwing once everyone has completed, which can hide the original exception in a `using` block, or come out of a `Fire` that succeeded when disposal was deferred; stopping at the subscriber that threw, which leaves later ones never completed | — |
| Refused triggers | Still returned as `Blocked`. Rejected: throwing, as Stateless does, which would make every refused input trigger a failure | — |
| Inputs faster than the machine | Processed in order, none dropped; multi-threaded sources serialised by the consumer | — |
| Benchmarks and allocation | Extended for observed transitions; an allocation-history entry; no requirement | — |
| Property-based tests | Not adopted | — |
| Samples | Seven small new samples, each showing one thing: OrderProgress, DeviceConnection, VenueEntry, PaymentMessages, AuditLog, SlowDisplay and StreamComparison. Every sample, old and new, has a readme giving the overview before the source. The edge cases a reader would meet in practice get a sample; the rest are covered by tests and the documentation | — |
| Documentation | Two explanation pages, the observable surface and error handling, with Mermaid diagrams; observable excerpts in both readmes | — |
| Known differences and surprises | One FAQ page for the whole library. Rejected: a section in `observable-surface.md`, because the entries also cover errors, disposal and core transitions | — |

## Effect on Earlier Documents

| Document | What changes | Amendment |
| -------- | ------------ | --------- |
| [ADR-0004](../adr/ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md) | Its rules ("an unhandled trigger throws by default; only an explicit error policy may turn it into a published error") read as if they covered every trigger. A dated clarification says they govern `Fire`, where there is a caller; a trigger from observable input has none, so its failure is published on `Errors` or rethrown into the source ([ADR-0008](../adr/ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md)). The decision is unchanged | Dated clarification |
| [PRD-0002](PRD-0002-core-transitions.md) | Nothing it required becomes wrong. "No timestamp" (F5) still holds; "not `IDisposable` until something needs disposing" anticipated this change; the result kinds (F2) are unchanged, and `IsReentry` only adds to them | None |
| [ADR-0003](../adr/ADR-0003-transitions-run-in-a-fixed-order-around-the-commit.md), [ADR-0005](../adr/ADR-0005-triggers-run-to-completion.md) | Nothing becomes wrong: notifications attach at the points ADR-0003 names, and a trigger fired from a notification is queued under ADR-0005's rule | None |

## Manual Test Plan

### Setup

1. Run `pwsh ./consumer.ps1` on the delivery branch ([packaging.md](../standards/packaging.md) rule 10). It builds and packs the library.
2. If it asks which cached version to delete, press Enter to accept the one just built. It does not ask when none is cached.
3. Give it a folder outside the repository, and press Enter to accept the default name. The project it creates, named **the consumer** below, already references the package.

### A. Consuming the package

- **A1 — The observable examples.** Replace the consumer's `Program.cs` with the three code blocks under "Watching a machine, and driving it from an observable" in the package readme (`src/RxStateMachine/README.md`), in order: the state subscription, the observable input, which calls `FireFrom`, and the types they use.
  Expected: it builds with no warnings and prints what the readme says.
- **A2 — IntelliSense.** A1 uses only some of the new members, so add these lines to its `Program.cs`, after the call to `FireFrom` and before the type declarations:

  ```csharp
  using var moves = device.Transitioned.Subscribe(transition =>
      Console.WriteLine($"Moved to {transition.Destination}; reentry: {transition.IsReentry}."));

  using var completions = device.TransitionCompleted.Subscribe(transition =>
      Console.WriteLine($"Finished moving to {transition.Destination}."));

  device.Fire(DeviceEvent.Dropped);
  device.Dispose();
  ```

  Then hover over `States`, `Transitioned`, `TransitionCompleted`, `Errors`, `FireFrom`, `Dispose` and `IsReentry`.
  Expected: each says whether its stream replays, when it completes, on which thread it is notified and what throws; `FireFrom` shows how to recover from a source error; `IsReentry` explains what `Transitioned` means; `States` and `Transitioned` say what they carry.

### B. Documentation

- **B1 — Explanation pages.** Open `docs/explanation/observable-surface.md`, `docs/explanation/error-handling.md` and `docs/explanation/faq.md` from the root README and from `docs/README.md`.
  Expected: the links resolve, every Mermaid diagram renders, each example matches the behaviour described, and comparisons with other libraries state what they do and why this library differs.
- **B2 — Samples index and readmes.** Read `samples/README.md` and each readme it links to.
  Expected: it lists the seven new samples beside the existing three, with what each does, what it demonstrates and how to run it, and links to each readme. Each readme makes sense before its source is opened.

### Cleanup

- Delete the consumer's folder.

### Results

| ID | Scenario | Result | Notes |
| -- | -------- | ------ | ----- |
| A1 | Consuming the package | | |
| A2 | Consuming the package | | |
| B1 | Documentation | | |
| B2 | Documentation | | |

## Amendments

Append-only, oldest first. The text above is this document as approved; read it through these entries.
Each entry: `### AM-n — <yyyy-mm-dd> — <Superseded | Obsoleted | Corrected | Clarified>`, then what
changed, which requirement IDs it affects, and the PRD or ADR that caused it.

None.

## Verification Evidence

<Filled in by the delivery skill at close-out, from the stage plan. This is the part of the plan that
cannot be reconstructed once it is deleted.>

### Deliberately broken, one at a time

| Fault introduced | What the suite answered | Verdict  |
| ---------------- | ----------------------- | -------- |
| <fault>          | <failure observed>      | <proved> |

### What the evidence cannot show

- <limit>
