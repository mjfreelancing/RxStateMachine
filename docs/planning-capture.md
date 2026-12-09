# Planning Capture (scratch)

> **Scratch document. Nothing here is agreed.** It preserves everything of value from the earlier
> planning, whose original documents remain only in git history. Discovery (`prd-discovery`) draws on it for
> questions — never for answers — and marks each item as it is settled. Delete this file when every
> section is settled or dropped.

## How to use this document

- **Item IDs are the originals** (`G1`, `DD-06`, `CORE-14`, `UC-3`, …) so they can be cited in discovery documents and PRD decision tables ("Source: DD-11").
- **Marking an item settled.** Append ` — **settled:** <PRD-NNNN | ADR-NNNN | standards/<file>.md | README>` to the item, or ` — **dropped:** <reason>`. When every item in a section is marked, collapse the section to one line naming where it went.
- **"Likely home"** notes under each heading are a guess at where the material ends up. They are not decisions.
- **Provenance.** Sources: the original planning documents at commit `e5cb2ea` (branch `planning`), where they live as `Docs/*.md` and `Docs/features/*.md` — read one back with `git show e5cb2ea:Docs/vision.md` — and the SpecKit constitution deleted in that commit (`git show e5cb2ea^:.specify/memory/constitution.md`). The constitution's rules duplicate the engineering standards below; only its rationale paragraphs and governance notes were extra, and they are captured under [Engineering standards](#engineering-standards). The logo images in `resources/` are unchanged from that commit.

## Settlement progress

| Section                                                     | Items                    | Likely home                                     | Status     |
| ----------------------------------------------------------- | ------------------------ | ----------------------------------------------- | ---------- |
| [Product: vision, goals, non-goals](#product)               | G1–G6, O1–O6, non-goals  | README; ADRs for scope boundaries               | unsettled  |
| [Observable model](#observable-model)                       | streams, input modes     | ADR (hybrid architecture); PRDs; explanation    | unsettled  |
| [Design rationale](#design-rationale)                       | hybrid vs `Scan`, ideas  | ADR (hybrid architecture); explanation          | unsettled  |
| [Use cases](#use-cases)                                     | UC-1–UC-10               | PRD sample requirements; samples                | unsettled  |
| [Glossary](#glossary)                                       | terms                    | PRD Terms sections                              | unsettled  |
| [References](#references)                                   | links                    | README or explanation                           | unsettled  |
| [Design decisions](#design-decisions)                       | DD-01–DD-22              | ADRs and PRD requirements                       | unsettled  |
| [Engineering standards](#engineering-standards)             | ES-1–ES-12               | `docs/standards/`; ADRs                         | partly settled  |
| [Candidate test and style conventions](#candidate-test-and-style-conventions) | test, style | `docs/standards/`                    | mostly settled  |
| [Roadmap](#roadmap)                                         | order, risks, done       | PRD index order; risks into PRDs                | unsettled  |
| [Feature briefs](#feature-briefs)                           | FND, CORE, OBS, INS, ASY, TES, HIE, PER, EXP, HRD | one PRD each, discovered in turn | unsettled |
| [API sketch](#api-sketch)                                   | shapes                   | PRD Public API sections                         | unsettled  |
| [Diagram export examples](#diagram-export-examples)         | Mermaid, D2              | Export PRD; samples                             | unsettled  |
| [Saga exploration](#saga-exploration)                       | open question            | ADR (scope) or dropped                          | unsettled  |
| [Observations from the capture](#observations-from-the-capture) | inconsistencies      | resolved in discovery                           | unsettled  |

---

## Product

_Likely home: the root README (overview, goals, non-goals); scope boundaries may become ADRs._

**Summary.** A generic, type-safe, reusable state machine library for .NET, shareable across many
projects. Unlike most .NET state machine libraries — built around events and imperative `Fire()` calls —
it is designed around observables (`IObservable<T>` / System.Reactive). The machine is:

- a **producer** — exposes current state, transitions, guard results and errors as hot observable streams any consumer can subscribe to with LINQ operators; and
- a **consumer** — triggers can be pushed imperatively (`Fire(...)`) and/or wired directly from other observable streams (message buses, UI events, timers, webhooks).

The "hybrid" gives the readability, async support and debuggability of a classic state machine core,
plus Rx composition (`DistinctUntilChanged`, `Throttle`, `Buffer`, `CombineLatest`, scheduler control,
hot/cold semantics, painless UI/telemetry/persistence binding). Informed by the most popular C# state
machine libraries on NuGet, adopting many of their most-used features.

**Vision statement.** _"Define your state machines in a few lines of type-safe C#; subscribe to state and
transitions like any other reactive stream; and wire triggers from anything that emits values — or just
call `Fire()` when that's simpler."_ A single NuGet package (`RxStateMachine`) any .NET project can
reference, with no dependency on any application framework (UI, DI, messaging, storage), working
identically in console apps, services, Blazor/WPF/MAUI clients, IoT gateways and backend microservices.

**Problem.** Business and technical domains are full of finite-state processes: order lifecycles,
payment flows, approval workflows, device connection lifecycles, job processing, UI wizards, saga
orchestration. Teams hand-roll enums and `switch` statements that become unmaintainable and untestable
as guards, side effects and async steps accumulate.

**A different approach.** Popular libraries are built on an event/subscription or callback model, or are
tied to an external messaging stack. Modern .NET apps already use Rx for UI binding, telemetry, bus
plumbing and stream processing. RxStateMachine is natively observable, so it composes with that ecosystem
— no adapters, no manual `Subject` wiring, no missed updates — while keeping the familiar fluent
configuration style.

**Goals**

- **G1 — Reusable across projects.** One framework-agnostic NuGet package; no app-framework dependencies; used the same way in console, web, desktop, mobile and IoT code.
- **G2 — Observable-first.** The machine is a first-class `IObservable<TState>` producer and supports observable inputs, composing with Rx without adapters.
- **G3 — Type-safe.** `TState`/`TTrigger` generics, typed transition payloads, nullable annotations, and fail-fast configuration validation catch mistakes at compile time or startup.
- **G4 — Feature parity with the most-used constructs** of the .NET state machine ecosystem (entry/exit/transition actions, guards, internal/reentrant transitions, parameterized triggers, async, introspection, hierarchical states, persistence hooks).
- **G5 — Low-friction adoption.** Familiar fluent API, minimal ceremony, excellent XML docs, copy-paste samples for common scenarios.
- **G6 — Production-grade.** Deterministic, testable (scheduler-injectable), a thread-safety story, documented error/exception policies.

**Objectives (proposed as measurable; how each is measured was DD-22)**

- **O1.** Deliver the complete feature set in roadmap order with the hybrid observable API. No time constraint; the final deliverable is the only milestone.
- **O2.** Feature coverage of the most-used ecosystem surface (Permit / PermitIf / InternalTransition / PermitReentry / parameterized triggers / OnEntry / OnExit / OnTransitioned / GetPermittedTriggers / external state storage / async variants).
- **O3.** 100% of the public API covered by XML docs; at least 80% unit-test line coverage on the core engine.
- **O4.** Allocation-conscious: a simple synchronous transition with no actions completes in microseconds and does not allocate on the hot path (benchmarked).
- **O5.** A documented, runnable sample for each use case; the set is open-ended and grows.
- **O6.** Queued mode passes a concurrency stress test (e.g. 8 workers × 10,000 random valid and invalid triggers) with no lost updates or unexpected exceptions.

**Non-goals (proposed)**

- **NG1.** Not a visual designer or diagramming tool (export is in scope; a visual editor is not).
- **NG2.** Not a long-running workflow engine with built-in scheduling or compensation (saga-style usage with persistence is supported).
- **NG3.** Not tied to any DI container, ORM or messaging framework (integration examples only).
- **NG4.** Not a code generator — no source-generated state machines. A compile-time configuration variant is not required; may be revisited.
- **NG5.** Not a replacement for Rx; builds on System.Reactive and does not re-implement it.

---

## Observable model

_Likely home: an ADR for the hybrid architecture; stream semantics into the observable-surface PRD; a
`docs/explanation/` page once agreed._

An `IObservable<T>` is a push-based, potentially lazy stream: a producer pushes `OnNext`, `OnError` and
`OnCompleted` to consumers, who react with LINQ-style operators. The machine sits between two flows:

```mermaid
flowchart LR
    subgraph Upstream["Upstream (producers) — anything that emits triggers"]
        U1["User input / clicks"]
        U2["Message bus / webhooks"]
        U3["Timers / timeouts / heartbeats"]
        U4["Explicit code: Fire()"]
    end
    subgraph SM["StateMachine&lt;TState,TTrigger&gt;"]
        C["Consumer side: accepts triggers<br/>(Fire / observable input)"]
        E["Transition engine<br/>guards · actions · async · validation"]
        P["Producer side: emits observables"]
    end
    subgraph Downstream["Downstream (consumers) — subscribe with LINQ"]
        D1["UI (Blazor/WPF/MAUI)"]
        D2["Telemetry / logging"]
        D3["Persistence (persist on change)"]
        D4["Other services / sagas"]
    end
    U1 --> C
    U2 --> C
    U3 --> C
    U4 --> C
    C --> E --> P
    P --> D1
    P --> D2
    P --> D3
    P --> D4
```

- **Producer (proposed).** The machine is an `IObservable<TState>`. State and transitions are hot and replay the latest value (`BehaviorSubject`-backed), so late subscribers get the current state immediately. All streams are disposable and compose with standard Rx operators.
- **Consumer (proposed).** Triggers arrive two ways, driving one engine so behaviour is identical: (1) imperative `Fire(...)` / `FireAsync(...)`; (2) reactive — any observable of triggers piped in (e.g. `messageBus.Observe<OrderEvent>()`). Payload-carrying triggers use a wrapper pairing trigger and payload (DD-02). The input surface shape — the machine as an `IObserver`, or a method taking an observable and returning `IDisposable` — was left to the observable-surface feature; the subscription is independently disposable either way.
- **Claimed benefits.** Business logic stays readable and async-friendly while everything is available to reactive consumers; no adapters or manual `Subject` wiring; consumers who prefer `Fire()` get full functionality without learning Rx.

**Proposed streams** (names illustrative):

| Stream               | Type                                              | Semantics                                                                                   |
| -------------------- | ------------------------------------------------- | ------------------------------------------------------------------------------------------- |
| Current state        | `IObservable<TState>` (the machine itself)        | Hot, replays last, late subscribers get the current state                                   |
| State changed        | `IObservable<StateChange<TState>>`                | `Previous`, `Current`, `Timestamp`, `IsReentry`, `IsInternal`                               |
| Transition           | `IObservable<Transition<TState,TTrigger>>`        | `Source`, `Destination`, `Trigger`, payload, kind, timestamp (duration undecided — DD-12)   |
| Transition completed | `IObservable<Transition<TState,TTrigger>>`        | After the last entry action completes                                                       |
| Guard result         | `IObservable<GuardResult<TState,TTrigger>>`       | Every guard evaluation (logging, tests, "why blocked?" UI)                                  |
| Permitted triggers   | `IObservable<PermittedTriggers<TState,TTrigger>>` | Re-emitted when state changes; also queryable via `GetPermittedTriggers()`                  |
| Errors               | `IObservable<StateMachineError>`                  | Unhandled triggers, guard/action exceptions (per policy); never configuration errors        |

**Worked example 1 — producer only (most common).** A checkout UI drives a progress bar and disables
buttons; no trigger wiring needed:

```csharp
var machine = new StateMachine<OrderState, OrderTrigger>(OrderState.Draft);

machine.Configure(OrderState.Draft)
    .Permit(OrderTrigger.Submit, OrderState.Submitted);

machine.Configure(OrderState.Submitted)
    .PermitIf(OrderTrigger.Pay, OrderState.Paid, () => _payment.Succeeded, "payment succeeded")
    .Permit(OrderTrigger.Cancel, OrderState.Cancelled);

machine
    .Where(state => state is OrderState.Paid or OrderState.Cancelled)
    .Subscribe(_ => NotifyAccounting());

machine.Subscribe(state => progressBar.Value = ProgressFor(state)); // replays current state

machine.Fire(OrderTrigger.Submit);
```

**Worked example 2 — fully reactive input.** A payment gateway's events drive the machine, and an order
stalled in `Submitted` is cancelled by a state-scoped timeout (armed on entry, cancelled on exit — DD-01,
DD-17):

```csharp
paymentGateway.PaymentSucceeded        // IObservable<PaymentReceipt>
    .Select(receipt => new TriggerWithParameters<OrderTrigger, PaymentReceipt>(OrderTrigger.Pay, receipt))
    .Subscribe(machine);               // illustrative: input surface undecided

machine.Configure(OrderState.Submitted)
    .TimeoutAfter(TimeSpan.FromMinutes(10), OrderTrigger.Cancel);   // illustrative timer helper
```

---

## Design rationale

_Likely home: the Considered Options of an ADR on the hybrid architecture; principles may become
standards or ADRs._

**Hybrid architecture (proposed).** The transition engine is a classic imperative FSM core (guards,
entry/exit/transition actions, async, validation, introspection); everything observable flows through
native `IObservable<T>` streams. The engine is deliberately **not** a pure-Rx reduction of an input
stream. Argued benefits:

| Benefit                       | What it means                                                                                                  |
| ----------------------------- | -------------------------------------------------------------------------------------------------------------- |
| Natural async side effects    | Async work (I/O, retries, DB calls) is plain `async`/`await` in actions — not `SelectMany` spaghetti or race-prone pipelines |
| Readable debugging            | Standard C# stack traces in the core, not deep Rx pipelines and scheduler forensics                            |
| First-class guards & errors   | Guard logic and error handling are explicit, with clear policies and rich error objects                        |
| Explicit state ownership      | Current state owned in one place, not derived from event-stream history; no parallel copies to drift           |
| Seamless reactive consumption | UI / telemetry / persistence binding is plain LINQ over the exposed streams                                    |
| Consumer-side time operators  | Debounce, throttle and timers compose on the consumer side, with helper APIs for timers                        |

**Caveats.** The machine is not a pure function of an input stream; consumers wanting a fully derived
model build it from the streams. The sweet spot is domain services, workflows, payments and
line-of-business apps. High-frequency inputs (games, IoT telemetry) are supported through immediate
firing and observable inputs, but it is not a stream-reduction engine.

**The rejected alternative — a pure `Scan` fold.** A stream-reduction machine never stores state; it is a
running fold of the trigger stream:

```csharp
_state = _events
    .Scan(OrderState.Draft, (state, trigger) => (state, trigger) switch
    {
        (OrderState.Draft, OrderTrigger.Submit) => OrderState.Submitted,
        (OrderState.Submitted, OrderTrigger.Pay) => OrderState.Paid,
        _ => state
    })
    .DistinctUntilChanged().Replay(1).RefCount();
```

Elegant, but it breaks down when transitions must run async I/O, retries or database calls inside guards
or actions, and has no place for entry/exit side effects, guard descriptions or "why is this blocked?"
introspection. The hybrid keeps all of that while exposing the same `IObservable<TState>`.

**Proposed design principles**

- **Observable-pure core:** the engine pushes to internal subjects; the public API exposes them read-only (`AsObservable()`-style).
- **Validation at configuration time:** a validator runs after configuration is built.
- **Single source of truth:** current state lives in one place; the observable replays it.
- **No blocking:** async flows return `Task`; schedulers are injected, never ambient.

**Ideas the planning adopted from the ecosystem** (Stateless, Appccelerate, Automatonymous /
MassTransit, WorkflowCore — see [References](#references)):

1. Firing modes (immediate vs queued); transition and transition-completed notifications; external state storage via a getter/setter pair; a machine-description object for introspection; graph export in Mermaid + D2; guard descriptions for rich errors; parameterized triggers with a typed argument.
2. Hierarchical states with history (none / shallow / deep); a thread-safe worker-thread ("active") machine versus a passive one; extension callbacks around the lifecycle (entering/entered state, firing/fired event, guard and action exceptions); persistence of current state plus queued events plus history; reporting.
3. Saga-style usage; scheduling and timeouts; state-machine-as-persistence-subject; correlation (saga _orchestration_ deferred — see [Saga exploration](#saga-exploration)).
4. Persistence-first design for long-running workflows; snapshot persistence without full orchestration.

Not adopted as-is: the separate worker-thread "active" style was replaced by a single opt-in queued mode
(DD-04). Lifecycle extension callbacks (item 2) never became a feature brief requirement.

---

## Use cases

_Likely home: each PRD lists the use cases it serves; each use case becomes a runnable sample (O5)._

The yardstick for "covers most business requirements". Open-ended; grows as use cases are discovered.

| #     | Use case                             | Domain              | Features exercised                                                                                                  |
| ----- | ------------------------------------ | ------------------- | ------------------------------------------------------------------------------------------------------------------- |
| UC-1  | Order / checkout lifecycle           | E-commerce          | Basic permits, guards, entry actions, state observable → progress UI, persist-on-change, cancel paths, Mermaid/D2 export |
| UC-2  | Payment & refund processing          | Payments / fintech  | Async entry actions (gateway call), guarded transitions, timeout → auto-cancel, typed payload (receipt), error stream |
| UC-3  | Approval / document workflow         | Content / HR        | Guard "N approvals collected", escalation via timer trigger, `IsInState` for draft-of-published, history            |
| UC-4  | Device lifecycle & provisioning      | IoT                 | Connection states, heartbeat timeouts (observable triggers), reconnection with backoff (timer), telemetry throttling |
| UC-5  | Socket / session connection FSM      | Networking          | Reentrant transitions (reconnect), internal transition (heartbeat ping), queued firing under load, thread-safety    |
| UC-6  | Background job / pipeline processing | DevOps / data       | Retry-with-backoff (timer triggers), max-retry guard, async actions (worker calls), permitted-triggers UI           |
| UC-7  | UI wizard / multi-step form          | Web / desktop       | State observable drives step rendering; guard enables "Next"; `OnEntryFrom` per-step logic; typed payload           |
| UC-8  | Saga orchestration                   | Distributed systems | External state storage + snapshot persistence, async actions, error policies, timeouts; survives restarts           |
| UC-9  | Game / player state machine          | Games               | High-frequency observable input, debounce/throttle, immediate firing, virtual-time tests                            |
| UC-10 | Media player / playback control      | Media               | Typed transitions (seek position), internal transitions (volume), guarded transitions (buffered?)                   |

**UC-2 example — async + timeout + persistence:**

```csharp
var machine = new StateMachine<PaymentState, PaymentTrigger>(PaymentState.Initiated);

machine.Configure(PaymentState.Initiated)
    .Permit(PaymentTrigger.Begin, PaymentState.Authorizing);

machine.Configure(PaymentState.Authorizing)
    .OnEntryAsync(cancellationToken => AuthorizeAsync(cancellationToken))
    .Permit(PaymentTrigger.Authorized, PaymentState.Authorized)
    .Permit(PaymentTrigger.Failed, PaymentState.Failed)
    .TimeoutAfter(TimeSpan.FromSeconds(30), PaymentTrigger.Failed); // cancelled on leaving Authorizing

machine.Configure(PaymentState.Authorized)
    .Permit(PaymentTrigger.Capture, PaymentState.Captured)
    .Permit(PaymentTrigger.Refund, PaymentState.Refunded);

machine.Subscribe(state => _metrics.StateChanged(state));
machine.Subscribe(state => _repo.Save(transactionId, state));
```

**UC-5 example — reentry, internal transitions, queued firing:**

```csharp
machine.Configure(ConnectionState.Connecting)
    .Permit(ConnectionTrigger.Connected, ConnectionState.Open)
    .Permit(ConnectionTrigger.Failed, ConnectionState.Retrying);

machine.Configure(ConnectionState.Open)
    .InternalTransition(ConnectionTrigger.Heartbeat, _ => _lastSeen = DateTimeOffset.UtcNow) // no exit/entry
    .Permit(ConnectionTrigger.Lost, ConnectionState.Retrying);

machine.Configure(ConnectionState.Retrying)
    .PermitReentry(ConnectionTrigger.Retry)               // re-run entry (backoff reset)
    .Permit(ConnectionTrigger.Connected, ConnectionState.Open);
```

---

## Glossary

_Likely home: the Terms section of the PRD that first uses each term._

- **State machine (FSM):** a finite set of states, one current state, and guarded transitions between them caused by triggers.
- **Trigger:** the input that may cause a transition (an _event_ in some libraries).
- **Guard:** a predicate that must be true for a transition to be permitted.
- **Observable (`IObservable<T>`):** a push-based, lazily composed stream of values.
- **Hot vs cold:** a hot observable pushes regardless of subscribers and typically replays/loses values; a cold one produces a fresh sequence per subscriber.
- **Hybrid:** a machine that is both a classic imperative FSM core and a native observable producer plus observable-input consumer.
- **Reentry:** a transition that exits and re-enters the same state, re-running exit/entry actions.
- **Internal transition:** a side-effect transition that does not change state and runs no exit/entry actions.
- **Payload:** typed data carried by a trigger, available to guards and actions.
- **Blocked vs fault:** _blocked_ — no guard permitted the trigger (an expected outcome); _fault_ — consumer code (guard, action) threw.
- **Unhandled:** the current state has no registration for the trigger — distinct from blocked (DD-11).
- **Otherwise:** an optional destination used when none of a trigger's guards pass (DD-06).
- **Dynamic destination:** a destination chosen by a function at firing time.
- **Activation / deactivation:** consumer-invoked hooks for the state already occupied, without a transition; introduced with snapshot restore (DD-10).
- **Error policy:** `Throw` or `Observe` (DD-13).
- **Firing mode:** _immediate_ (single-threaded, reentrancy-protected) or _queued_ (safe for concurrent callers) (DD-04).
- **Scheduler:** the Rx `IScheduler` deciding where and when notifications and timers run.
- **Virtual time:** a test scheduler's simulated clock.
- **Superstate / substate:** a state containing others / a state contained in another.
- **History (none / shallow / deep):** what a superstate remembers when re-entered.
- **Snapshot:** a saved description of a machine's position (and, in queued mode, pending triggers).
- **Sample:** a runnable example project that also acts as an integration test.

---

## References

_Likely home: the README or an explanation page._

- State machine libraries for comparison: Stateless — https://github.com/dotnet-state-machine/stateless ; Appccelerate.StateMachine — https://github.com/appccelerate/statemachine ; Automatonymous / MassTransit — https://masstransit.io/documentation/configuration/sagas/automatonymous ; WorkflowCore — https://github.com/danielgerlag/workflow-core
- Supporting libraries: System.Reactive (Rx.NET) — https://github.com/dotnet/reactive ; FsCheck — https://github.com/fscheck/FsCheck
- Tooling: D2 diagram language and CLI — https://d2lang.com

---

## Design decisions

_Likely home: the architectural ones become ADRs (candidates marked **ADR?**); the rest become
requirements in the PRD that owns the behaviour. Names such as `Transition` or `Fire` were concepts, not
settled API._

- **DD-01 Examples obey the rules they illustrate.** Samples use async entry actions for async side effects (never fire-and-forget), and timeouts are tied to a real state and cancelled when it is left.
- **DD-02 Trigger input types.** Payload-free triggers can be pushed from any observable of triggers. Payload-carrying triggers use a documented wrapper pairing trigger and payload. Both paths feed the same engine and behave identically to `Fire`/`FireAsync`.
- **DD-03 Phasing.** No milestones. Delivery order is the order of the feature briefs; a feature may rely only on earlier features. The only milestone is the final deliverable. _(Process — superseded in spirit by one-feature-at-a-time discovery; re-argue.)_
- **DD-04 Firing modes.** **ADR?** Two modes only. _Immediate_ (default): single-threaded, reentrancy-protected. _Queued_: explicit opt-in, safe for concurrent `Fire` from many threads, triggers processed one at a time in arrival order, never enabled implicitly. No separate worker-thread "active" mode.
- **DD-05 Single source of requirements.** A behaviour appearing in several places is defined once, in the owning brief or the DD list. _(Process; the PRD/ADR structure now does this.)_
- **DD-06 Guards and `otherwise`.** Guards on one trigger are evaluated one at a time in registration order; the first that passes decides the destination. An optional `otherwise` destination applies when none pass. None pass and no `otherwise` → the trigger is _blocked_ (an outcome, not a fault). A guard that throws is a _fault_.
- **DD-07 Atomicity.** **ADR?** A guard throws → nothing changes. An exit or transition action throws before the new position is committed → position unchanged. A later action throws → the new position stays. In every case the error policy handles the failure and all streams stay consistent with the actual position.
- **DD-08 Order of operations and emission timing.** **ADR?** Guards first, before any action, each evaluation reported on the guard-result stream. If permitted: (1) exit actions; (2) transition action; (3) new position committed, state and transition notifications emitted; (4) general entry actions; (5) trigger-specific entry actions; (6) transition-completed notification.
- **DD-09 Firing from inside an action.** In immediate mode a trigger fired from inside an action is queued behind the current firing and runs when it completes; its call returns a transition of kind `Queued`.
- **DD-10 Disposal and lifecycle.** Disposing completes all streams, releases subscriptions and timers, and makes later `Fire` throw `ObjectDisposedException`; idempotent. No start/stop lifecycle: usable from construction; the only lifecycle operations are disposing an input subscription (stops that input only) and disposing the machine. Activation/deactivation hooks arrive with snapshot persistence (restore is the one moment the machine occupies a state without a transition), with hierarchy semantics defined there. Disposal does not run deactivation hooks.
- **DD-11 What `Fire` returns, and how failures surface.** **ADR?** `Fire`/`FireAsync` return the resulting transition. Under default `Throw` an unhandled trigger throws; under `Observe`, `Fire` returns a transition whose kind says what happened. The set of kinds is closed, decided at specification; at least: occurred, reentrant, internal, unhandled, blocked, queued. _Unhandled_ = no registration; _blocked_ = registration exists, no guard permitted, no `otherwise`. Blocked is reported on the guard-result stream and in the returned transition, and throws only if the policy says so. A payload of the wrong type is a caller mistake, rejected with an exception naming expected and supplied types, under either policy.
- **DD-12 What a transition and a state change carry.** Transition: source, destination, trigger, payload (if any), kind, when it occurred. State change: previous, current, when, whether reentry or internal. Times from the injected scheduler/clock (DD-22). Whether a duration is included: open.
- **DD-13 Error policies.** **ADR?** `Throw` (default): failure reaches the caller. `Observe`: failure published as a rich error (trigger, state, exception, policy). Failures from observable-input triggers have no caller and are always published on the errors stream. Configuration errors throw at configuration time and never appear on the errors stream. A handled failure never terminates the errors stream.
- **DD-14 State authority with external storage.** **ADR?** With external storage the consumer's store is the single owner of current state; the machine keeps no copy. State is read before each decision and written as part of a transition; if the write fails, the transition is not published.
- **DD-15 When permitted triggers re-emit.** On every state change, and whenever guard-dependent availability is re-evaluated after an internal or reentrant transition. The on-demand query always evaluates current guards. The stream re-emits on machine events only, not on changes to data a guard reads; a consumer whose guards depend on such data must re-query (or drive a re-emission) — documented, not solved in the core.
- **DD-16 Cancellation versus error policy.** Cancellation takes precedence over the error policy: a cancelled awaited firing surfaces the standard cancellation exception regardless of policy and is not counted as a failure on the errors stream. Synchronous `Fire` against a configuration requiring async work is rejected rather than blocking.
- **DD-17 Timers.** A state timeout is armed on entry, cancelled on exit; reentry restarts it; an internal transition leaves it untouched. Pending timers are not persisted. Timeout racing an explicit trigger: whichever the machine processes first wins; the other is an ordinary trigger in the resulting state. ("Confirmed at clarification time" in the old process.)
- **DD-18 Hierarchy.** The current state is always a leaf. A substate's definition takes precedence over its superstate's for the same trigger. Exits innermost-first, entries outermost-first; the lowest common ancestor is neither exited nor entered. History (none/shallow/deep) determines the re-entered substate. Each state has one parent (a tree; no orthogonal regions). Validated at configuration time; closed after the first trigger.
- **DD-19 Persistence restore.** **ADR?** (no serializer in core). A snapshot is versioned. Restore is atomic, validates structure (unknown state refused), runs no entry/exit actions and emits no historic transitions. No serializer or storage shipped; timers not captured. Persisting on change is an ordinary subscription. Serialization options for future consideration, none adopted: a plain storage-neutral data shape any serializer can handle; `System.Text.Json` (in-box on modern targets, a package on `netstandard2.0`); MessagePack or protobuf-net for compact/high-throughput; schema-first formats (Avro/Protobuf) for non-.NET readers; any adapters as separate optional packages or documentation examples, never in the core.
- **DD-20 Diagram export.** Deterministic (same configuration → identical text, stable ordering), read-only, escapes special characters, offers minimal and detailed levels; Mermaid and D2 carry equivalent content. Formatters share a format-neutral structure so a further format can be added without changing the machine description or existing formatters. The text report comes from the same introspection data as the machine description.
- **DD-21 Concurrency test guarantees.** Stress runs log their random seed so a failure can be replayed. Invariants: no lost or duplicated triggers; the observed transition sequence has no gaps (each source equals the previous destination); no unexpected exceptions. Queue depth and idleness are observable, shutdown is clean, queued triggers can be cancelled.
- **DD-22 How targets are measured.** Allocation: zero bytes per steady-state simple transition, per the benchmark memory diagnoser. Latency: a before/after benchmark comparison on the same machine when a feature touches the hot path — never an absolute figure, a stored baseline or a CI threshold. Coverage: line coverage of the core engine assembly from the CI test run. Samples: every sample builds and runs in CI. Time: timestamps and timeouts from the injected scheduler/clock so tests use virtual time. Acceptance criteria automatable where practical; where not, the limitation is stated.

---

## Engineering standards

_Likely home: `docs/standards/` rule documents and some ADRs — **only** where the maintainer agrees each
rule when the work that needs it arrives. The maintainer found this set over-prescriptive; every item is
a candidate to argue, not a rule. Wording kept close to the original so the candidates are precise._

**ES-1 Observable-first, framework-agnostic core**
- ES-1.1 Every trigger, however it arrives, flows through the same single engine; no second code path with different behaviour.
- ES-1.2 Current state owned in exactly one place; streams are engine outputs, never a fold of trigger history. With external storage the consumer's store is the single owner.
- ES-1.3 The public API exposes no `Subject<T>`, writable observer or mutable stream handle other than the documented trigger-input surface; streams read-only.
- ES-1.4 State and transition streams are hot and replay the latest value; subscriptions are disposable and don't leak; emissions honour the Rx grammar (serialized `OnNext`, nothing after `OnCompleted`/`OnError`).
- ES-1.5 `Fire()`-only callers get full functionality without knowing Rx.
- ES-1.6 No dependency on any application framework (UI, DI, messaging, storage).
- _Constitution rationale:_ the hybrid of a classic engine and native streams is the defining differentiator; two behaviours for one trigger, or leaked internals, would destroy the guarantees consumers rely on.

**ES-2 Public API discipline and versioning**
- ES-2.1 Everything not intentionally public is `internal`; new public types default to `sealed` unless extension is a documented goal. — **settled:** standards/csharp.md
- ES-2.2 Semantic Versioning 2.0.0; public API changes tracked by a public-API analyzer or equivalent API-diff gate. — API tracking **settled:** standards/packaging.md rule 3 (PublicApiAnalyzers); Semantic Versioning **settled:** standards/packaging.md rule 8 (0.x until stable)
- ES-2.3 Before the first stable release the API is unfrozen and `[Obsolete]` is not used. After it, a removal goes through `[Obsolete]` with a migration message for at least one MINOR release before removal in the next MAJOR. — **settled:** standards/packaging.md rule 9
- ES-2.4 .NET Framework Design Guidelines (naming, `Async` suffix, `CancellationToken` last and optional, no `async void`, no public fields). — **settled:** standards/csharp.md
- ES-2.5 Public models (transitions, errors, events) immutable; no mutable collections or internal state exposed; arguments validated at the boundary naming the parameter.
- ES-2.6 Types owning subscriptions or disposables implement `IDisposable` (`IAsyncDisposable` where async cleanup is needed); idempotent disposal; use after disposal throws `ObjectDisposedException`.
- ES-2.7 An exception from an observer callback never tears down the machine.
- _Constitution rationale:_ the public surface is a contract; consumers upgrade safely only if it is small, explicit, and changes are detected mechanically rather than by reviewer memory.

**ES-3 Type safety and fail-fast configuration**
- ES-3.1 Nullable reference types enabled everywhere; `notnull` on public generics where appropriate; nullable warnings are errors. — **settled:** standards/csharp.md
- ES-3.2 Invalid configuration fails fast at configuration time, naming the state and trigger and how to fix it.
- ES-3.3 Every blocked transition is explainable ("why was this blocked?").
- _Constitution rationale:_ mistakes surface at compile time or startup, never as production incidents.

**ES-4 Async, concurrency and determinism**
- ES-4.1 No blocking on async work (`.Result`, `.Wait()`, `.GetAwaiter().GetResult()`). — **settled:** standards/csharp.md
- ES-4.2 Async APIs are `Task`-based, take an optional `CancellationToken`, use `ConfigureAwait(false)` internally; no `IAsyncEnumerable` in the public API. — **settled:** standards/csharp.md (Task-based, optional token, `ConfigureAwait(false)`); `IAsyncEnumerable` in the public API still open
- ES-4.3 Schedulers injected (`IScheduler`, default `Scheduler.Default` for the machine's own timed work), never ambient; no static mutable state; no hidden dependence on wall-clock time, culture or thread state.
- ES-4.4 Every timestamp comes from the injected scheduler's clock; `TimeProvider`, `DateTime.Now`, `DateTimeOffset.UtcNow` not used to produce them; `TimeProvider` not in the public API. — **settled:** standards/csharp.md (timestamps and timers from the injected scheduler; no `DateTime.Now`/`UtcNow`)
- ES-4.5 Immediate mode single-threaded and reentrancy-protected; concurrent `Fire` only in explicit queued mode, never enabled implicitly.
- ES-4.6 No lock held across an `await` or while invoking consumer code (guards, actions, observer callbacks); lock objects private; shared state immutable, thread-confined or guarded by a documented mechanism.
- ES-4.7 Every timed behaviour reproducible under Rx `TestScheduler`.
- _Constitution rationale:_ blocking causes deadlocks and starvation in UI, server and IoT hosts; injectable schedulers make deterministic virtual-time testing possible.

**ES-5 Testing (test-first)**
- ES-5.1 Tests before implementation (red → green → refactor); a bug fix starts with a failing regression test; core engine behaviour (transition semantics, reentrancy, concurrency) has tests written first. — **settled:** standards/testing.md rule 22 (tests first for every behaviour change, not only the core engine)
- ES-5.2 xUnit.v3 (`xunit.v3` packages), covering transition correctness, guard ordering, reentry, internal transitions, async actions and guards, error policies, configuration validation. — **settled:** standards/testing.md (xUnit v3 via `xunit.v3.mtp-off`); what the suite covers is decided per PRD
- ES-5.3 Time-based and stream-ordering behaviour tested with `TestScheduler`; no real sleeps or wall-clock timing. — **settled:** standards/testing.md
- ES-5.4 State-transition invariants covered by property-based tests (FsCheck), e.g. "never transition to an unconfigured state", "permitted set matches configured transitions given guards". — **settled:** standards/testing.md (not in the baseline; a PRD adopts property tests when its invariants need them, FsCheck the first option)
- ES-5.5 Concurrency features ship with a stress test (many workers, random valid and invalid triggers, barrier start; no lost updates, no unexpected exceptions, consistent final state; replayable from a logged seed). — the principle is **settled:** standards/testing.md rule 25 (real threads, seeded, seed logged); the shape is left to the PRD that introduces concurrency
- ES-5.6 Core-engine line coverage at least 80% (a floor, not a substitute for behaviour tests). Same suite on every target runtime; `netstandard2.0` exercised by running the suite on a runtime that resolves its asset. — the `netstandard2.0` part is **dropped:** ADR-0001 (no `netstandard2.0` target); the coverage floor is **dropped:** standards/testing.md (no floor; review judges coverage)
- ES-5.7 Tests independent and order-insensitive, asserting observable behaviour, named for scenario and expected outcome; flaky tests fixed or removed, never retried or ignored. — **settled:** standards/testing.md (flaky tests: fix only; never retried, skipped or deleted)
- ES-5.8 Mutation testing (e.g. Stryker.NET) run periodically on the core engine (SHOULD). — **dropped:** standards/testing.md rule 21 (mutation testing is not used)
- ES-5.9 Every sample builds and runs in CI; samples double as integration tests. — **settled:** standards/testing.md rule 27 (built and run as smoke checks that exit 0; never the only test of a behaviour)
- _Constitution rationale:_ a state machine engine is a correctness product; reentrancy, concurrency and hierarchy bugs are cheap to prevent and expensive to diagnose downstream.

**ES-6 Performance**
- ES-6.1 A simple synchronous transition with no actions completes in microseconds and does not allocate in the steady state; unavoidable allocation justified by benchmark evidence. — **deferred:** whether any path must be allocation-free is left to the transition-engine PRD
- ES-6.2 Configuration is one-time work, not repeated per transition; exposing the observable surface allocates nothing per subscription beyond what the subscription needs.
- ES-6.3 A BenchmarkDotNet project, runnable locally. Latency judged by a before/after comparison on the same machine, not a stored baseline or CI threshold. A hot-path feature (one touching the transition engine, guard evaluation or the observable surface) records that comparison (others state "no hot-path impact"); an unexplained regression is justified or reworked before merge. — **settled:** standards/testing.md rule 26 (project arrives with the first hot-path PRD; local before/after, no baseline or CI threshold); "no hot-path impact" statements and the regression rule are not agreed
- ES-6.4 Zero-allocation enforced on every change by a deterministic test on every target runtime whose BCL exposes per-thread allocation measurement; otherwise the limitation is stated. Optimisations that reduce clarity justified by benchmarks. — **deferred:** to the transition-engine PRD
- _Constitution rationale:_ the machine is embedded in UI handlers, message pumps and processing loops, where avoidable allocation and per-transition setup show up as throughput loss and GC pressure.

**ES-7 Code quality and maintainability**
- ES-7.1 Style in a committed `.editorconfig`, enforced in CI (`dotnet format --verify-no-changes` or equivalent). — **settled:** standards/csharp.md (committed `.editorconfig`) and standards/build.md rule 1 (`dotnet format --verify-no-changes` in the build script, which CI runs)
- ES-7.2 Single, clear responsibility per method and type; every suppression justified in writing. — **settled:** standards/csharp.md rules 40 and 1
- ES-7.3 Composition over inheritance, small abstractions, immutability by default; no abstraction, option or extension point for a hypothetical need. — **settled:** standards/csharp.md rule 40
- ES-7.4 Specific exceptions (no throwing/catching bare `Exception` except at a documented policy boundary), never swallowed; messages say what happened, which state and trigger, and how to fix it. — **settled:** standards/csharp.md
- ES-7.5 Compiler and analyzer warnings are errors; suppressions narrow (scoped `#pragma` or attribute) and justified, never global. — **settled:** standards/csharp.md (style preferences stay non-fatal warnings)
- ES-7.6 Comments explain why. No dead or commented-out code merged. Deferred work tracked within the feature structure, not an external issue tracker; a `TODO` points at such an item. — **settled** differently: standards/csharp.md rule 41 (no `TODO` in merged code at all)
- ES-7.7 No reflection, `dynamic` or static mutable state in library code. — **settled:** standards/csharp.md rule 42 (reflection and `dynamic` limited by the trimming and AOT analyzers via `IsAotCompatible`; no static mutable state)
- ES-7.8 Analyzers at the latest recommended level or stricter, centralised in repository-wide build properties. — **settled:** standards/build.md rule 11 (`latest-recommended`, set once repository-wide)
- _Constitution rationale:_ a library stays trustworthy only if quality rules are mechanical and consistent rather than dependent on who reviews.

**ES-8 Dependencies, targets and packaging**
- ES-8.1 Targets `netstandard2.0`, `net10.0`, `net11.0`; no earlier `net*` (.NET 8 and 9 reach end of support November 2026). A target served by a preview SDK builds and is tested like any other. Multi-targeting differences confined to `internal` shims (`IsExternalInit`, `RequiredMemberAttribute`) and narrow `#if` gates; identical public behaviour on every target. — **settled:** ADR-0001 (`net10.0` and above; `netstandard2.0` and its shims dropped)
- ES-8.2 Only runtime dependency `System.Reactive` 6.x, plus the BCL and unavoidable compatibility backports; no DI, UI, messaging, ORM, serializer or logging-framework dependencies; integrations are documentation examples only. — **settled** in part: standards/packaging.md rule 2 (System.Reactive 7.x, not 6.x); whether other runtime dependencies are allowed is decided per PRD
- ES-8.3 One NuGet package `RxStateMachine`, MIT, with README, license expression, repository URL and icon in metadata. — **settled:** standards/packaging.md rule 1
- ES-8.4 Deterministic builds with SourceLink and symbol packages; versions from one source; package validation on every pack (framework-compatibility across target assets; baseline against the previous release for stable releases); packages published only from CI. — **settled:** standards/packaging.md rules 4–5 and standards/release.md rule 1
- ES-8.5 Central package version management and repository-wide build properties. — repository-wide build properties **settled:** standards/build.md rule 11; central package management **settled:** standards/packaging.md rule 6

**ES-9 Security and supply chain**
- ES-9.1 No dynamic code loading; no deserialization of untrusted input in the core. — **settled:** standards/csharp.md rule 42
- ES-9.2 Dependencies scanned for known vulnerabilities in CI on every change and on a schedule. — on every change **settled:** standards/build.md rule 10 (NuGet Audit as a separate, non-blocking CI check); the schedule is **dropped:** standards/release.md rule 6
- ES-9.3 A `SECURITY.md` describing how to report vulnerabilities. — **settled:** standards/release.md rule 4
- ES-9.4 Dependencies pinned centrally; no secrets in the repository. — **settled:** standards/packaging.md rule 6 and standards/release.md rule 2

**ES-10 Documentation, samples and simplicity**
- ES-10.1 100% of public members have XML documentation (missing-doc warning is an error); SHOULD state exceptions and stream threading and hot/cold behaviour; updated in the same change as the public surface. A documentation site or user guides are optional, not a gate. — **settled:** standards/csharp.md (XML documentation scope and style); the "updated in the same change" rule is still open
- ES-10.2 Each use case ends up with a runnable sample; open-ended set. — **settled** differently: standards/testing.md rule 27 (each PRD decides which samples it ships)
- ES-10.3 Simplest design that satisfies the requirement; later features don't leak partial designs into earlier public API. — **settled:** standards/csharp.md rule 40
- ES-10.4 Non-goals not built into the core without an amendment. Saga-style usage supported; compensation, distributed coordination and long-running scheduling belong in a separate companion library.
- ES-10.5 The README describes the product only; may link consumer-facing docs; must not link internal planning documents; code examples SHOULD come from the samples. _(Conflicts with the current wish for a developer-oriented README — see [Observations](#observations-from-the-capture).)_ — **settled** differently: standards/packaging.md rule 1 (a separate consumer-only package readme; the root README stays developer-facing) and standards/testing.md rule 27 (README examples come from samples)

**ES-11 Continuous integration (GitHub Actions)**
- ES-11.1 Each workflow file starts with a plain-language comment (what, when, what it needs); every step has a readable name. — **settled:** standards/build.md rule 7
- ES-11.2 On every push to `main` and every PR: restore, build every target with zero warnings, full tests on every target runtime, formatting, analyzers, build and run samples, pack, validate the package. A red build blocks a release, and blocks merge when a PR is used. — **settled:** standards/build.md (GitHub Actions on standard Ubuntu and Windows runners calling a local build script: build and test every target, format, samples, pack and validate; coverage shown, not gated; created with the foundations). Triggers (push to `main`, PRs, manual) and blocking (a ruleset requires the check for PR merges; direct pushes allowed) are settled in rules 5–6
- ES-11.3 Publishing is a separate, explicit, CI-only step, safe to re-run without duplicating a release. — **settled:** standards/release.md rule 1 (tag-triggered workflow)
- ES-11.4 No plain-text secrets; the platform secret store only. — **settled:** standards/release.md rule 2 (trusted publishing; no long-lived key)

**ES-12 Development workflow**
- ES-12.1 Features built in roadmap order; a later feature does not start before its prerequisites are complete. — **settled** differently: one PRD at a time (docs/prd/README.md); `prd-delivery` blocks until prerequisite PRDs are complete. There is no roadmap
- ES-12.2 Small, focused changes; PRs optional. Definition of Done: tests passing, analyzers clean, public-API baseline updated, XML docs updated, deferred work tracked, no unjustified suppressions. Release notes generated by the platform; no changelog file. — **settled** differently: standards/workflow.md rules 1 and 3 (every change by pull request; the definition of done adds `CHANGELOG.md`)
- ES-12.3 The maintainer (optionally with agent review) checks each change against the standards; a violation needs a fix or a justified, recorded exception. — **settled:** standards/workflow.md rule 4
- ES-12.4 Focused commits whose messages describe the why; the release process tags the commit that produced the published package. — **settled:** standards/workflow.md rule 2 and standards/release.md rule 1 (the release tag)
- ES-12.5 Each feature's brief and approach checked against the standards before implementation; conflicts resolved first. — **settled:** by PRD discovery (the `prd-discovery` skill)

**Constitution governance (dropped with SpecKit; recorded for completeness).** The constitution
superseded other practices; amendments needed a written rationale and a semantic version bump (MAJOR for
incompatible governance changes, MINOR for new principles, PATCH for wording); each feature's spec, plan
and tasks were checked against it. Version 1.0.0, ratified 2026-09-30. The PRD/ADR process replaces this.

---

## Candidate test and style conventions

_Likely home: `docs/standards/` and `.github/instructions/dotnet-tests.instructions.md`, if the maintainer
wants them. These were never part of the original planning documents; they are listed only so the Foundations
discovery can offer them as options._

- Test classes named `<Type>Fixture` (`*Fixture.cs`), with nested classes grouped by method or scenario. — **settled:** standards/testing.md
- Test methods prefixed `Should_` with sentence-style underscores (`Should_Return_No_Validation_Errors`); `[Fact]` / `[Theory]`. — **settled:** standards/testing.md
- Test order follows the implementation's logic order. — **settled:** standards/testing.md
- Shouldly assertions with NSubstitute mocks. — **settled:** standards/testing.md (NSubstitute only once a seam needs a mock)
- xUnit v3 via `xunit.v3.mtp-off` + `xunit.runner.visualstudio` + `Microsoft.NET.Test.Sdk` (never plain `xunit.v3`, because MTP-enabled projects can't run through the VSTest target that `dotnet test --filter`, `--collect` and `--settings` use); test projects set `<OutputType>Exe</OutputType>`; `IAsyncLifetime.InitializeAsync` returns `ValueTask`; pass `TestContext.Current.CancellationToken` to awaited calls (analyzer xUnit1051). — **settled:** standards/testing.md
- Snapshot testing with Verify for generated output (one `Verifier.Verify` instead of many string assertions; `Snapshots` directory per project; scrubbers for machine-specific content) — relevant to diagram export (EXP-12). — **settled:** standards/testing.md (added with the first feature that generates output)
- XML documentation on test files not required; shared helpers extended rather than duplicated; `InternalsVisibleTo` for internals. — **settled:** standards/testing.md
- Coverage via a repository script producing Cobertura output and a ReportGenerator summary. — **settled:** standards/testing.md (Microsoft.CodeCoverage, not Coverlet; ReportGenerator as a local tool; script plus VS Code task)

---

## Roadmap

_Likely home: the order PRDs are discovered in, decided one at a time; risks move into the PRD they
belong to._

| #  | Feature                                                                  | Builds on  | Complexity  |
| -- | ------------------------------------------------------------------------ | ---------- | ----------- |
| 01 | Project foundations — package, build, CI, quality gates                  | —          | Low         |
| 02 | Core transitions — configuration, guards, actions, payloads, validation  | 01         | Low–Medium  |
| 03 | Observable surface and trigger input                                     | 02         | Medium      |
| 04 | Introspection and diagnostics                                            | 02, 03     | Low–Medium  |
| 05 | Async, cancellation and error policies                                   | 02, 03, 04 | Medium      |
| 06 | Timers, timeouts and external state                                      | 03, 05     | Medium      |
| 07 | Hierarchical states                                                      | 02–05      | High        |
| 08 | Snapshot persistence                                                     | 06, 07     | Medium–High |
| 09 | Diagram export and reports                                               | 04, 07     | Medium      |
| 10 | Concurrency, performance and release readiness                           | all        | High        |

**Where the complexity lives.** Low (ship first): basic permits, entry/exit/transition actions, internal
and reentrant transitions, typed payloads, observable outputs, `Fire`, configuration validation. Medium:
guards and guard streams, async guards/actions, introspection, external state storage, scheduler
integration, error policies, timer helpers, export. High (do last): hierarchy with history, thread-safe
queued mode, full snapshot persistence, performance hardening.

**Why this order.** Core first (01–04) so the library is useful early and gives feedback for riskier
designs; async and observer input (03, 05) are where most real integrations live; hierarchy (07) is among
the most error-prone parts of any engine and benefits from a battle-tested core; hardening (10) only
after semantics are stable.

**Risks and mitigations**

| Risk                                          | Impact               | Proposed mitigation                                                                                   |
| --------------------------------------------- | -------------------- | ----------------------------------------------------------------------------------------------------- |
| Observable API over-engineered / confusing    | Adoption friction    | Hybrid keeps `Fire()` simple; streams additive; docs and samples first                                |
| Hierarchy/history bugs subtle                 | Correctness          | Built late on a proven core; modelled on well-documented semantics; heavy test coverage               |
| `netstandard2.0` costs time (shims, `#if`, an extra test leg) | Effort | **Dropped:** ADR-0001 targets `net10.0` and above |
| Thread-safety surprises in queued mode        | Production incidents | Immediate mode ships first and is documented; queued mode a clear opt-in                              |
| Scope creep (full workflow engine)            | Effort               | Non-goals kept visible; long-running orchestration out                                                |
| Rx dependency perceived as heavy              | Adoption             | System.Reactive already ubiquitous; depended on directly, no wrapper                                  |

**Proposed definition of a successful final deliverable.** Every feature complete and verified; the
most-used-constructs checklist complete; zero race conditions found by the queued-mode stress suite; at
least 80% core-engine line coverage; every sample builds and passes in CI; XML documentation complete.

---

## Feature briefs

_Likely home: one PRD each, discovered when it is next to be built. Requirement text is kept close to the
original wording; `MUST` here is the old planning's, not an agreed requirement. Retired IDs: `ASY-14`
(merged into OBS-03/CORE-11) and `HIE-11` (moved to PER-09)._

### 01 — Project foundations (`FND`)

**Builds on:** nothing. Establish the project so every later feature is built and verified the same way:
one multi-targeted NuGet package, a GitHub Actions pipeline with commented workflows, quality gates
(formatting, analyzers, coverage, documentation completeness, public-API tracking, vulnerability
scanning), a benchmark harness, and a samples area. No state machine behaviour — a green,
empty-but-complete "walking skeleton".

_Package and targets_
- **FND-01** One NuGet package `RxStateMachine`, MIT, with README, license expression, repository URL and icon in metadata. — **settled:** standards/packaging.md rule 1
- **FND-02** Targets `netstandard2.0`, `net10.0`, `net11.0`; no earlier `net*`; identical public behaviour on every target. — **settled:** ADR-0001 (`net10.0` and above)
- **FND-03** Only runtime dependency `System.Reactive` 6.x (plus BCL and unavoidable backports). — **settled** in part: standards/packaging.md rule 2 (System.Reactive 7.x; other runtime dependencies decided per PRD)
- **FND-04** Multi-targeting differences confined to `internal` `IsExternalInit` and `RequiredMemberAttribute` shims and narrow, commented `#if` gates. — **dropped:** ADR-0001 (no shims; narrow `#if` gates only)
- **FND-05** Every timestamp from the injected scheduler's clock (DD-22); not `TimeProvider`, `DateTime.Now` or `DateTimeOffset.UtcNow`; `TimeProvider` not in the public API. — **settled:** standards/csharp.md

_Build and quality gates_
- **FND-06** Nullable enabled and warnings as errors in all projects. — **settled:** standards/csharp.md rules 1 and 10 (the style tier stays a non-fatal warning)
- **FND-07** A committed `.editorconfig`, repository-wide build properties and central package version management define style, analyzer level and versions once. — **settled:** standards/packaging.md rule 6 (central package management), `.editorconfig` (standards/csharp.md) and repository-wide build properties (standards/build.md rule 11)
- **FND-08** Formatting verified in CI; a violation fails the build. — **settled:** standards/build.md rule 1 (`dotnet format --verify-no-changes` fails the build script, locally and in CI)
- **FND-09** Explicit public/`internal` boundary; public API tracked in a committed baseline so any change is visible in review. — **settled:** standards/packaging.md rule 3 (PublicApiAnalyzers)
- **FND-10** Every public member has XML documentation; a missing comment is a build error. — **settled:** standards/csharp.md rule 39 (CS1591)
- **FND-11** Version from a single source; deterministic builds with source link and symbol packages. — **settled:** standards/packaging.md rule 4 (one `Version` property)
- **FND-12** Package validation on every pack: framework-compatibility across target assets; baseline against the previous release for stable releases, skipped when none exists (FND-E8). — validation on every pack **settled:** standards/packaging.md rule 5; the previous-release baseline **settled:** rule 5 (from the first stable release)
- **FND-13** Dependencies scanned for vulnerabilities on every change and by a scheduled workflow (at least weekly); a failed scheduled run is the notification. — on every change **settled:** standards/build.md rule 10 (NuGet Audit as a separate, non-blocking CI check); the scheduled workflow is **dropped:** standards/release.md rule 6
- **FND-14** A `SECURITY.md`; release notes platform-generated; no changelog file. — **settled** differently: standards/release.md rules 3–5 (a hand-maintained `CHANGELOG.md` instead of platform notes, in Keep a Changelog format, plus `SECURITY.md`; both with the foundations)

_Tests, benchmarks, samples_
- **FND-15** A unit-test project running the same suite on every target runtime; while `netstandard2.0` is a target, the suite also runs on a runtime resolving that asset (e.g. `net48`). Property-based testing and virtual-time support available. — the `net48` leg is **dropped:** ADR-0001; the rest is still open
- **FND-16** Core-engine line coverage collected in CI with an 80% floor that fails the build, enforced once the core contains executable code (FND-E9). — **dropped:** standards/testing.md (no coverage floor; review judges coverage)
- **FND-17** A benchmark project runnable locally for same-machine before/after comparison; no stored baseline or CI latency threshold. Zero-allocation (DD-22) enforced on every change by a deterministic test on every runtime that can measure per-thread allocation; otherwise the limitation stated. — the benchmark part is **settled:** standards/testing.md rule 26; the zero-allocation part is **deferred** to the transition-engine PRD
- **FND-18** A samples area; every sample built and run in CI; an empty area or single placeholder passes (FND-E9). — **settled:** standards/testing.md rule 27 (the area is created with the first sample; no empty placeholder)

_Continuous integration_
- **FND-19** On every push to `main` and every PR: restore, build every target with zero warnings, all tests on every target, formatting, analyzers, build and run samples, pack, validate, scan. Red blocks a release, and merging when a PR is used. — **settled:** see ES-11.2; the scan is a separate NuGet Audit check that does not block merges (standards/build.md rule 10)
- **FND-20** Publishing a separate, explicit, CI-only, re-runnable step, impossible from a developer machine, triggered only by a version tag, only after build and test pass. In this feature exercised against a dry run or local feed only. — **settled:** standards/release.md rule 1
- **FND-21** Every workflow file begins with a plain-language comment; every step has a readable name. — **settled:** standards/build.md rule 7
- **FND-22** Secrets only in the platform secret store. — **settled:** standards/release.md rule 2 (trusted publishing; no long-lived key)
- **FND-23** Third-party actions pinned to a full commit SHA or exact version; least-privilege `permissions` on every workflow. — **settled:** standards/build.md rule 8 (GitHub-owned actions only, full-SHA pins, `contents: read`)
- **FND-24** Superseded runs on the same PR cancelled; package restores cached without hiding failures. — **settled:** standards/build.md rule 9
- **FND-25** A few lines noting settings that can't live in files; a ruleset on `main` requiring CI is optional. — the ruleset is **settled:** standards/build.md rule 6 (required for PR merges); the settings notes are not agreed

_Branching_
- **FND-26** Trunk-based: short-lived branches merge to `main` by PR or directly; CI on PRs and pushes to `main`; publishing only on version tags. — CI triggers **settled:** standards/build.md rule 5; every change by pull request (standards/workflow.md rule 1); tag-only publishing (standards/release.md rule 1)

_Edge cases_
- **FND-E1** First run on an empty library is green.
- **FND-E2** Pre-release and stable tags both handled; re-publishing a version doesn't fail destructively or duplicate. — **settled:** standards/release.md rule 1 (pre-release tags use the same workflow; re-runs skip published versions)
- **FND-E3** A fork's change builds and tests without secrets.
- **FND-E4** A target framework unavailable on the CI machine fails with a clear message.
- **FND-E5** A newly disclosed vulnerability fails the scheduled scan with no code change. — **dropped:** no scheduled scan (standards/release.md rule 6)
- **FND-E6** An undocumented public member or unrecorded API change fails the build.
- **FND-E7** `net11.0` may be served by a preview SDK; no carve-out; CI installs required SDKs explicitly and fails clearly if it can't. — **dropped:** .NET 11 is released; no preview SDK needed
- **FND-E8** First release has no previous version; baseline validation skipped with a logged reason. — **settled:** standards/packaging.md rule 5
- **FND-E9** With no executable core code and no samples, the coverage gate and sample run pass vacuously with a logged note. — **dropped:** no coverage gate (rule 21) and no samples area before the first sample (rule 27)

_Success criteria:_ **SC-1** one documented command builds and tests every target on a fresh clone;
**SC-2** first CI run on the empty library green on every target; **SC-3** an undocumented public member,
unrecorded API change, formatting violation or vulnerable dependency each independently turns CI red.

_Proposed tool defaults (never confirmed):_ MinVer from git tags (alt. Nerdbank.GitVersioning for a
committed version file); Coverlet (Cobertura) + ReportGenerator, scoped to the core assembly, 80% floor (**settled:** standards/testing.md: Microsoft.CodeCoverage + ReportGenerator, library only, no floor);
BenchmarkDotNet locally, allocation enforced by a unit test using `GC.GetAllocatedBytesForCurrentThread`;
FsCheck; xUnit.v3; trunk-based branching.

_Open questions:_ confirm the tool defaults. **Whether to keep `netstandard2.0`** (**settled:** ADR-0001, dropped) — the only route to
.NET Framework 4.7.2+/4.8, and the only source of the shims and `#if` gates, an extra Windows CI leg for
the `net48` run, and System.Reactive's .NET Framework compatibility closure (binding redirects for
non-SDK consumers); keep it and plan for the cost, or target `net10.0`/`net11.0` only. _Previously
"decided" (re-argue):_ weekly scheduled scan with failure as the notification; pre-release and stable
both to nuget.org distinguished by MinVer suffix; preview SDK accepted with no separate gate.

_Out of scope:_ any state machine behaviour; registering on a public feed before the final deliverable;
a documentation site or user guides; mutation testing.

### 02 — Core transitions (`CORE`)

**Builds on:** 01. The synchronous heart: a generic, type-safe machine whose states and triggers can be
any .NET type, configured fluently — states, permitted triggers, optional guards with descriptions,
entry/exit/transition actions, internal and reentrant transitions, typed payloads — driven by `Fire`,
which returns the resulting transition. Configuration mistakes fail fast. Synchronous only; immediate
firing mode only.

_Definition_
- **CORE-01** Generic over a state type and a trigger type, each any .NET type (enum, record, string, integer, class), with non-null constraints where appropriate.
- **CORE-02** Created with an initial state; a missing initial state is a configuration error.
- **CORE-03** A fluent API configures each state independently.

_Transitions_
- **CORE-04** A state can permit a trigger, moving to a specified destination.
- **CORE-05** A permit can carry a guard and an optional human-readable description.
- **CORE-06** Multiple guarded permits for one trigger evaluated one at a time in registration order; first passing guard decides; optional `otherwise` (DD-06).
- **CORE-07** A destination selectable dynamically at firing time.
- **CORE-08** An internal transition runs its action without leaving the state or running exit/entry actions.
- **CORE-09** A reentrant transition runs exit then entry actions for the same state.

_Actions_
- **CORE-10** Entry actions, exit actions, and trigger-specific entry actions.
- **CORE-11** Transition-level actions and transition-completed callbacks.
- **CORE-12** Whether the initial state's entry actions run on creation decided explicitly, documented, identical however constructed. No start/stop lifecycle or activation hooks here (activation arrives with snapshot restore, DD-10).
- **CORE-13** Actions and notifications run in DD-08 order.

_Payloads and results_
- **CORE-14** A trigger can carry a typed payload available to guards and actions without casting; wrong type rejected with an exception naming expected and supplied types (DD-11).
- **CORE-15** `Fire` returns the resulting transition (source, destination, trigger, payload, kind, time) per DD-11/DD-12.

_Validation and semantics_
- **CORE-16** Configuration errors — unknown destination, duplicate registration for the same state and trigger, a guard without a destination, missing initial state — fail fast naming state and trigger.
- **CORE-17** Configuration closed after the first trigger is fired.
- **CORE-18** An unhandled trigger under default `Throw` throws a message naming current state and trigger.
- **CORE-19** A trigger fired from inside an action is queued behind the current firing (DD-09).
- **CORE-20** A guard or action failure leaves the machine consistent (DD-07).
- **CORE-21** Immediate mode single-threaded and reentrancy-protected.
- **CORE-22** No static mutable state; no dependence on ambient time or culture.

_Edge cases_
- **CORE-E1** A terminal state accepts no trigger without error handling.
- **CORE-E2** Unhandled (no registration) distinct from blocked by guards.
- **CORE-E3** A guard that always fails vs a guard that throws (blocked vs fault).
- **CORE-E4** Two permits for the same trigger with identical guards are a duplicate registration.
- **CORE-E5** A dynamic destination returning an unconfigured state fails clearly at firing time.
- **CORE-E6** Null triggers, states and payloads rejected or defined explicitly.
- **CORE-E7** State types with custom equality behave consistently; mutable state objects documented as unsafe.
- **CORE-E8** A permit whose destination is its own source: reentry or error, stated explicitly.
- **CORE-E9** Exit, entry and guard code that fires a trigger.
- **CORE-E10** An action throwing after commit keeps the new position (DD-07).
- **CORE-E11** Firing from a subscriber callback while a transition is in progress.
- **CORE-E12** Very long trigger chains started from actions don't overflow the stack.

_Use cases:_ UC-1, UC-5, UC-7, UC-10. _DDs:_ DD-06–DD-12.

_Open questions:_ permit to the same state — reentry or configuration error? The final closed set of
transition kinds (DD-11). Shape of the payload-carrying trigger wrapper (DD-02). Whether the initial
state's entry actions run on construction (proposed: no — construction has no side effects; a consumer
fires an explicit trigger, or activates once snapshot persistence provides activation).

_Out of scope:_ async (05), observable streams and input (03), introspection (04), hierarchy (07),
timers (06), queued mode (10).

### 03 — Observable surface and trigger input (`OBS`)

**Builds on:** 02. Make the machine a first-class reactive citizen: current state as a hot, replaying
observable, plus streams for state changes, transitions, transition completions, guard results,
permitted triggers and errors — read-only and disposable. Accept triggers from any observable exactly as
if `Fire` were called. `Fire`-only users need no Rx knowledge.

_Outputs_
- **OBS-01** The machine is an observable of its state, hot, replaying the latest value.
- **OBS-02** A state-change stream reports previous, current, when, and whether reentry or internal.
- **OBS-03** A transition stream reports each transition at commit; a transition-completed stream after the last entry action (DD-08).
- **OBS-04** A guard-result stream reports every guard evaluation with outcome and description.
- **OBS-05** A permitted-triggers stream re-emits per DD-15.
- **OBS-06** An errors stream carries rich errors (trigger, state, exception, policy); policy behaviour in 05.
- **OBS-07** All streams read-only.
- **OBS-08** Every stream disposable, composable with standard Rx operators, honouring the Rx grammar.
- **OBS-09** Subscribing and unsubscribing leaks nothing.
- **OBS-10** A failing subscriber doesn't stop the machine or other subscribers.

_Inputs_
- **OBS-11** Any observable of triggers can drive the machine, same behaviour as `Fire` (DD-02).
- **OBS-12** Payload-carrying triggers accepted from observables via the documented wrapper.
- **OBS-13** An input subscription independently disposable; disposing it stops that input only.
- **OBS-14** An upstream that completes or errors doesn't stop the machine.
- **OBS-15** Failures from observable input published on the errors stream (DD-13).

_Scheduling, time, lifecycle_
- **OBS-16** Where notifications are delivered stated explicitly and consistent with DD-08; a scheduler injectable for the machine's own timed work; consumers can observe on any scheduler.
- **OBS-17** Timestamps from the injected scheduler/clock.
- **OBS-18** Disposal per DD-10.

_Edge cases_
- **OBS-E1** A late subscriber receives only the current state.
- **OBS-E2** Subscribing or firing from inside a notification callback.
- **OBS-E3** A slow subscriber doesn't corrupt ordering seen by others.
- **OBS-E4** Subscribing after disposal completes immediately; firing after disposal throws.
- **OBS-E5** An upstream emitting on several threads at once in immediate mode.
- **OBS-E6** High-frequency input (thousands per second) preserves order, drops nothing.
- **OBS-E7** An upstream emitting a trigger not permitted in the current state (per policy).
- **OBS-E8** Two upstreams feeding one machine.
- **OBS-E9** Disposing the input subscription while a firing is in progress.
- **OBS-E10** Reentrant or internal transitions still emit a state change with correct flags.
- **OBS-E11** A guard-result event for a guard that throws.

_Use cases:_ UC-1, UC-4, UC-7, UC-9. _DDs:_ DD-02, DD-08, DD-10, DD-13, DD-15, DD-22.

_Open questions:_ does the transition include a duration (DD-12)? Concurrent observable input in
immediate mode — rejected, queued or serialized? Does an internal transition re-emit the current state,
or only the state-change stream? **Input surface shape:** implement `IObserver<…>` (so
`upstream.Subscribe(machine)`), or a method taking an observable and returning `IDisposable` (proposed:
the latter — satisfies OBS-13/14 without public `OnError`/`OnCompleted`, and avoids two `IObserver`
implementations for plain and payload triggers). **Default delivery:** proposed synchronously on the
firing thread, so `Fire` returns after subscribers have seen the change and DD-08 order is directly
observable; the alternative (`Scheduler.Default`) makes delivery asynchronous, weakens DD-08 and breaks
the UI-binding examples.

_Out of scope:_ error policy beyond publishing on the errors stream (05), timers (06), queued mode (10).

### 04 — Introspection and diagnostics (`INS`)

**Builds on:** 02, 03. Ask a machine questions without firing: which triggers are permitted now
(honouring guards), the full configured shape, why a trigger was blocked, whether it is in a state.
Backs diagnostics, enable/disable UIs, tests, and diagram export.

- **INS-01** A query returns the triggers permitted in the current state, evaluating guards.
- **INS-02** The query is shaped so an async variant can be added without changing it (delivered with async guards — ASY-15).
- **INS-03** A machine-description query returns an immutable description of states, transitions, triggers, guards (with descriptions), action metadata and the initial state.
- **INS-04** Guard descriptions appear in exceptions and the guard-result stream so "why blocked?" is answerable.
- **INS-05** An "is in state" query (containment extended by hierarchy).
- **INS-06** A query runs no actions and changes no state.
- **INS-07** A guard that throws during a query is handled per the error policy (only `Throw` until 05).
- **INS-08** The machine description is the single data source for diagram export.

_Edge cases:_ **INS-E1** terminal state → empty set, not an error; **INS-E2** a guard with side effects is
evaluated by the query (documented); **INS-E3** a dynamic-destination trigger reported as permitted
without resolving the destination; **INS-E4** a query on a disposed machine; **INS-E5** a query from
inside an action mid-transition; **INS-E6** description of a single-state machine with no transitions;
**INS-E7** descriptions stable after further configuration is rejected.

_Use cases:_ UC-6, UC-7. _DDs:_ DD-06, DD-13, DD-15.

_Open questions:_ include payload types and action names in the description? Live view or point-in-time
snapshot? Do query-time guard evaluations appear on the guard-result stream (proposed: no — that stream
reports evaluations made while firing, so polling UIs don't flood it)?

_Out of scope:_ export formats (09), hierarchy containment (07).

### 05 — Async, cancellation and error policies (`ASY`)

**Builds on:** 02, 03, 04. Awaitable variants of guards, actions and firing that never block, accept
cancellation, and keep the machine consistent on failure or cancellation. A configurable error policy
(`Throw` default, `Observe`) governs unhandled triggers and consumer-code exceptions; failures with no
caller go to the errors stream. Delivers the async permitted-triggers query.

_Async_
- **ASY-01** Async variants for entry, exit and transition actions, guards, conditional permits and firing.
- **ASY-02** Async APIs return `Task`, never block, never expose `IAsyncEnumerable`.
- **ASY-03** Async operations accept a cancellation token; cancellation takes precedence over the error policy (DD-16).
- **ASY-04** Async guards evaluated one at a time in order; async firing follows DD-08.
- **ASY-05** Synchronous `Fire` against a configuration requiring async work is rejected with a clear message rather than blocking.
- **ASY-06** An awaited firing reports only its own trigger's outcome.
- **ASY-15** The async permitted-triggers query (INS-02).

_Error policies_
- **ASY-07** Default `Throw`; `Observe` opt-in via options.
- **ASY-08** `Throw` lets the failure reach the caller.
- **ASY-09** `Observe` publishes a rich error (trigger, state, exception, policy).
- **ASY-10** One policy set governs unhandled triggers and guard/action exceptions.
- **ASY-11** Observable-input failures always published on the errors stream (DD-13).
- **ASY-12** A handled failure doesn't complete the errors stream or disconnect the trigger source.
- **ASY-13** After failure or cancellation, position and streams consistent (DD-07).

_Edge cases:_ **ASY-E1** token already cancelled before firing; **ASY-E2** cancellation during an entry
action after commit; **ASY-E3** an errors-stream subscriber that throws; **ASY-E4** two `FireAsync` calls
overlapping in immediate mode; **ASY-E5** an async guard that never completes (only cancellation ends
it); **ASY-E6** multiple exceptions in one firing; **ASY-E7** a synchronization context is present — not
captured or resumed on; **ASY-E8** an exception in a transition-completed callback; **ASY-E9** cancelling
a firing queued behind another.

_Use cases:_ UC-2, UC-6. _DDs:_ DD-07, DD-08, DD-11, DD-13, DD-16.

_Open questions:_ overlapping `FireAsync` in immediate mode — reject, queue or serialize? What a
cancelled awaited firing returns or throws once the position is committed.

_Out of scope:_ timers (06), queued/concurrent firing (10).

### 06 — Timers, timeouts and external state (`TES`)

**Builds on:** 03, 05. Fire a trigger after a delay; attach a state timeout ("after N in this state, fire
Y") armed on entry, cancelled on exit; build retry/backoff and heartbeat patterns from Rx timers — all
deterministic under virtual time. Keep current state in a consumer-owned store.

_Timers_
- **TES-01** A trigger firable after a delay or from any timer-like observable, via the ordinary input path.
- **TES-02** A state timeout ("after D in state S, fire T").
- **TES-03** Armed on entry, cancelled on exit; reentry restarts; internal transition leaves it (DD-17).
- **TES-04** All timers use the injected scheduler.
- **TES-05** Disposing cancels every pending timer.
- **TES-06** Pending timers not persisted.
- **TES-07** Retry with backoff, max-retry guards and heartbeat timeouts achievable with the provided pieces and shown in samples.

_External state_
- **TES-08** A machine creatable with a consumer-supplied state getter and setter.
- **TES-09** The consumer's store is the single owner; the machine keeps no copy (DD-14).
- **TES-10** State read before each decision, written as part of each transition; a failed write means the transition is not published, and the error is handled per policy.

_Edge cases:_ **TES-E1** timeout and explicit trigger together (first processed wins); **TES-E2** a timer
firing after disposal or after its state was left (no effect); **TES-E3** zero, negative or very large
durations; **TES-E4** several timeouts on one state; **TES-E5** a timer trigger not permitted in the
resulting state (per policy); **TES-E6** the external store changed between reads by another process;
**TES-E7** the getter or setter throws; **TES-E8** reentry restarts the timeout; **TES-E9** the store holds
no value, or a value that isn't a configured state — rejected naming the value, never silently falling
back to an initial state.

_Use cases:_ UC-3, UC-4, UC-6, UC-8. _DDs:_ DD-05, DD-13, DD-14, DD-17, DD-22.

_Open questions:_ winner rule when a timeout and a trigger race in a way processing order doesn't
decide; does the external getter/setter also apply to hierarchy state? Timeouts per state, per trigger,
or both?

_Out of scope:_ snapshots (08), queued mode (10), persistence adapters.

### 07 — Hierarchical states (`HIE`)

**Builds on:** 02–05. Nested states: a substate inherits its superstate's transitions; "is in" a
superstate is true in any substate; nested exit/entry ordering is well defined; a superstate can remember
its active substate (none, shallow, deep history).

- **HIE-01** A state declarable as a substate of a superstate.
- **HIE-02** A superstate can declare an initial substate used when it is a transition destination.
- **HIE-03** History (none, shallow, deep) determines which substate is re-entered (DD-18).
- **HIE-04** "Is in state" is true for the current state and every ancestor.
- **HIE-05** The current state is always a leaf.
- **HIE-06** A substate's transition takes precedence over the superstate's for the same trigger; unhandled by the substate falls back to the superstate.
- **HIE-07** Exits innermost-first, entries outermost-first; the lowest common ancestor neither exited nor entered.
- **HIE-08** Reentry and internal transitions behave consistently with nesting (rules to be stated).
- **HIE-09** At most one parent per state; cycles forbidden.
- **HIE-10** Hierarchy validated at configuration time (unknown superstate, cycles, a superstate used as a destination without an initial substate); closed after the first trigger.
- **HIE-12** Introspection includes inherited transitions and the hierarchy.
- **HIE-13** Remembered history expressible in a storage-neutral form for snapshots.

_Edge cases:_ **HIE-E1** transition between sibling substates; **HIE-E2** substate → own superstate, and
superstate → one of its substates; **HIE-E3** history requested before the superstate was ever visited
(falls back to the initial substate); **HIE-E4** deep history across several levels; **HIE-E5** a guard on
a superstate's transition when the trigger arrives in a substate; **HIE-E6** an internal transition on a
superstate triggered from a substate; **HIE-E7** a superstate with no initial substate that is never a
destination (allowed) vs used as one (error); **HIE-E8** deep nesting still evaluates in order;
**HIE-E9** a state name reused in two branches is rejected or disambiguated (identity is global).

_Use cases:_ UC-3. _DDs:_ DD-06, DD-07, DD-08, DD-10, DD-18.

_Open questions:_ exit/entry rule for a transition from a substate to an ancestor, and for reentry of a
superstate; does "superstate as destination without an initial substate is an error" cover unresolvable
composite destinations? Are orthogonal regions permanently out of scope (currently yes)?

_Out of scope:_ orthogonal regions, snapshots (08), export rendering (09), activation/deactivation hooks
(moved to 08).

### 08 — Snapshot persistence (`PER`)

**Builds on:** 06, 07. Save and restore a machine. A snapshot captures position (including hierarchy
history, and a reserved place for queued triggers) as a storage-neutral, versioned description the
consumer serializes and stores. Restore is atomic, validated, runs no actions. Persist-on-change is an
ordinary subscription. No serializer or storage shipped.

- **PER-01** A snapshot captures the current state and remembered history; its shape reserves a place for pending queued triggers in order, left empty until queued mode fills it (HRD-06).
- **PER-02** A storage-neutral data shape any serializer can handle.
- **PER-03** Versioned; an incompatible version refused with a clear message.
- **PER-04** Restore atomic, validates structure (unknown state refused), runs no entry/exit actions, emits no historic transitions (DD-19).
- **PER-05** Restore applies to an identically configured machine; a mismatch reported with diagnostics.
- **PER-06** Persist-on-change achievable with an ordinary subscription, shown by a documented example.
- **PER-07** No serializer, storage or serializer dependency shipped.
- **PER-08** Interaction with external state storage defined and documented.
- **PER-09** Activation and deactivation hooks introduced here: activation is explicit, consumer-invoked, idempotent, runs the current state's and every ancestor's activation hooks outermost-first, emits no transition; disposal does not run deactivation hooks.

_Edge cases:_ **PER-E1** restoring into a running machine or during a transition; **PER-E2** corrupted or
truncated snapshot; **PER-E3** a snapshot naming a state that no longer exists; **PER-E4** a snapshot
taken mid-firing; **PER-E5** pending triggers keep their order after restore; **PER-E6** nested history
survives a round trip; **PER-E7** what subscribers see, and when, after a successful restore;
**PER-E8** two snapshots of an unchanged machine are equal; **PER-E9** timers not restored — consumers
re-arm by re-entering states.

_Use cases:_ UC-1, UC-8. _DDs:_ DD-05, DD-10, DD-14, DD-17, DD-18, DD-19.

_Open questions:_ what a subscriber sees immediately after restore; how much configuration identity is
verified (names only, or full shape); which serializer a sample uses; is activation also offered without
a restore (e.g. to run the current state's hooks at startup — the other half of CORE-12), and is
deactivation exposed at all here?

_Out of scope:_ any serializer, database or file storage; distributed coordination.

### 09 — Diagram export and reports (`EXP`)

**Builds on:** 04, 07. Turn configuration into documentation: Mermaid and D2 diagram text, and a
plain-text report of states, transitions, guards and actions. Deterministic, read-only, produced from the
machine description, on a shared format-neutral structure so more formats can be added.

- **EXP-01** Exportable as Mermaid state-diagram text.
- **EXP-02** Exportable as D2 text.
- **EXP-03** A plain-text report of states, transitions, guards and actions.
- **EXP-04** Deterministic: byte-identical output with stable ordering (DD-20).
- **EXP-05** Read-only: changes nothing, runs no actions or guards.
- **EXP-06** Special characters in names escaped so output stays valid.
- **EXP-07** A minimal and a detailed level; detailed annotates guards, actions and payloads.
- **EXP-08** Mermaid and D2 carry equivalent content.
- **EXP-09** Nested states rendered as nesting in both formats.
- **EXP-10** Only the machine description as data source.
- **EXP-11** Formatters share a format-neutral structure: a new format means one new formatter, no change to the description or existing formatters.
- **EXP-12** Representative output covered by snapshot (golden-file) tests; a snapshot change reviewed deliberately; validating with the formats' own tools in CI not required.

_Edge cases:_ **EXP-E1** names with quotes, brackets, colons, arrows, newlines or non-Latin characters;
**EXP-E2** very long names and very large machines (hundreds of states); **EXP-E3** one state and no
transitions, and unreachable states; **EXP-E4** self-transitions, reentry and internal transitions render
distinctly; **EXP-E5** a dynamic destination shown as unresolvable; **EXP-E6** multiple guarded permits for
one trigger as separate labelled edges; **EXP-E7** names differing only in case or whitespace;
**EXP-E8** culture never changes output.

_Use cases:_ UC-1. _DDs:_ DD-20.

_Open questions:_ final detail-level content and label wording; is the format-neutral seam internal
only, or a public extension point?

_Out of scope:_ a visual editor, image rendering, formats other than Mermaid, D2 and plain text (while
keeping the design open to more).

### 10 — Concurrency, performance and release readiness (`HRD`)

**Builds on:** all. Opt-in queued mode safe under concurrent callers, proven by reproducible stress
tests; a fast, allocation-free hot path proven by a benchmark comparison and an allocation test; and
release readiness — complete XML docs, a full sample catalogue running in CI, a final readiness check.

_Queued mode_
- **HRD-01** Explicit opt-in, never implicit (DD-04).
- **HRD-02** `Fire`/`FireAsync` safe from many threads; one at a time in arrival order; none lost or duplicated.
- **HRD-03** An enqueue-only call returns a `Queued` transition; an awaitable form lets a caller wait for its own trigger's outcome.
- **HRD-04** Queue depth and idleness observable.
- **HRD-05** Clean shutdown: drain or discard on dispose, defined and documented.
- **HRD-06** Pending queued triggers cancellable, and they fill the snapshot's reserved place (PER-01) in order.

_Verification_
- **HRD-07** A stress suite: many workers, random valid and invalid triggers, started together; no lost updates, no gaps in the transition history, no unexpected exceptions; replayable from a logged seed (DD-21).
- **HRD-08** Property-based tests assert state-transition invariants across the whole feature set.
- **HRD-09** Every timed behaviour reproducible under virtual time.
- **HRD-10** Zero steady-state allocation for a simple synchronous transition enforced by a deterministic test; a benchmark on one machine shows microsecond-scale cost; before/after comparison recorded for hot-path changes; no stored baseline or CI latency gate (DD-22).

_Release readiness_
- **HRD-11** Every use case known at release has a documented, runnable sample, built and run in CI.
- **HRD-12** API reference complete (100% XML docs); no documentation site required.
- **HRD-13** Public API baseline and README up to date and consistent with the shipped surface.
- **HRD-14** Before the first stable publish, a short manual checklist: CI green on the release commit, README matches the shipped surface.

_Edge cases:_ **HRD-E1** bounded vs unbounded queue, and behaviour at the bound; **HRD-E2** an exception in
the drain loop doesn't stop later triggers; **HRD-E3** a trigger fired during shutdown, and disposal
while draining; **HRD-E4** a queued trigger fired from inside an action of the queue's own drain;
**HRD-E5** a timer firing while the queue is busy; **HRD-E6** a synchronization context present — no
deadlock, not captured.

_Use cases:_ UC-5; all samples. _DDs:_ DD-04, DD-09, DD-19, DD-21, DD-22.

_Open questions:_ default queue bound and behaviour at the bound; drain vs discard on dispose; publish to
a public feed immediately after the readiness check?

_Out of scope:_ distributed queues, cross-process coordination, orchestration.

---

## API sketch

_Likely home: the Public API sections of the PRDs that introduce each piece. Illustrative and
non-normative; the original documents noted their own inconsistencies (below)._

```
RxStateMachine/                             (library)
├── StateMachine{TState,TTrigger}.cs        (IObservable<TState> + trigger input)
├── StateMachineConfiguration.cs            (fluent builder; Configure(...).Permit(...))
├── Transition.cs                           (record: Source, Destination, Trigger, Payload, Kind, Timestamp)
├── StateChange.cs                          (record: Previous, Current, Timestamp, Kind)
├── GuardResult.cs
├── PermittedTriggers.cs
├── StateMachineError.cs
├── TriggerWithParameters.cs
├── StateMachineOptions.cs                  (Scheduler, FiringMode, UnhandledTriggerPolicy, ExceptionPolicy)
├── Reactive/      ObservableStateMachineExtensions.cs (DistinctUntilChanged-style helpers, timer helpers)
├── Persistence/   IStateMachinePersistence, SnapshotPersistence
├── Diagnostics/   MermaidFormatter, D2Formatter, TextReport
└── Validation/    StateMachineValidator (fail-fast config checks)
```

```csharp
public sealed class StateMachine<TState, TTrigger> : IObservable<TState>, IObserver<TriggerWithParameters<TState, TTrigger>>
    where TState : notnull
    where TTrigger : notnull
{
    public StateMachine(TState initialState, StateMachineOptions? options = null);
    public StateMachine(Func<TState> accessor, Action<TState> mutator, StateMachineOptions? options = null); // external storage

    public StateMachineConfiguration<TState, TTrigger> Configure(TState state);

    public TState State { get; }
    public IObservable<TState> States { get; }                       // == this
    public IObservable<StateChange<TState>> StateChanges { get; }
    public IObservable<Transition<TState, TTrigger>> Transitions { get; }
    public IObservable<Transition<TState, TTrigger>> TransitionsCompleted { get; }
    public IObservable<GuardResult<TState, TTrigger>> GuardResults { get; }
    public IObservable<PermittedTriggers<TState, TTrigger>> PermittedTriggers { get; }
    public IObservable<StateMachineError> Errors { get; }

    public Transition<TState, TTrigger> Fire(TTrigger trigger);
    public Transition<TState, TTrigger> Fire<TArg>(TriggerWithParameters<TTrigger, TArg> trigger, TArg arg);
    public Task<Transition<TState, TTrigger>> FireAsync(TTrigger trigger, CancellationToken cancellationToken = default);
    public Task<Transition<TState, TTrigger>> FireAsync<TArg>(TriggerWithParameters<TTrigger, TArg> trigger, TArg arg, CancellationToken cancellationToken = default);

    public IEnumerable<TTrigger> GetPermittedTriggers();
    public Task<IEnumerable<TTrigger>> GetPermittedTriggersAsync(CancellationToken cancellationToken = default);
    public StateMachineInfo GetInfo();
    public bool IsInState(TState state);                             // honours hierarchy
}
```

```csharp
machine.Configure(OrderState.Draft)
    .Permit(OrderTrigger.Submit, OrderState.Submitted)
    .InternalTransition(OrderTrigger.Touch, _ => OnTouch())
    .OnExit(_ => NotifyLeaving());

machine.Configure(OrderState.Submitted)
    .PermitIf(OrderTrigger.Pay, OrderState.Paid, () => _payment.Succeeded, "payment confirmed")
    .PermitIfAsync(OrderTrigger.Ship, OrderState.Shipping, payload => _stock.ReserveAsync(payload), "stock reserved")
    .OnEntryFrom(OrderTrigger.Pay, _ => StartShippingTimer())
    .PermitReentry(OrderTrigger.RefreshStatus);
```

**Known inconsistencies in the sketch:** whether the input surface is an `IObserver` at all (OBS open
question); the observer type for plain triggers vs payload wrappers (DD-02); two different generic shapes
for `TriggerWithParameters` (`<TState, TTrigger>` vs `<TTrigger, TArg>`).

---

## Diagram export examples

_Likely home: the export PRD and its snapshot tests; informational only._

From the UC-1 order lifecycle (`Draft → Submitted → Paid → Shipped → Delivered`, with `Submitted →
Cancelled`):

```mermaid
stateDiagram-v2
    direction LR

    [*] --> Draft
    Draft --> Submitted : Submit
    Submitted --> Paid : Pay
    Submitted --> Cancelled : Cancel
    Paid --> Shipped : Ship
    Shipped --> Delivered : Deliver
    Delivered --> [*]
```

```d2
direction: right

start: {
    shape: circle
}
end: {
    shape: circle
}

start -> Draft
Draft -> Submitted: Submit
Submitted -> Paid: Pay
Submitted -> Cancelled: Cancel
Paid -> Shipped: Ship
Shipped -> Delivered: Deliver
Delivered -> end
```

Guards, entry/exit actions and payloads can be annotated as edge labels or details; the detail level is
a formatter decision (DD-20).

---

## Saga exploration

_Likely home: an ADR recording the scope boundary, or dropped._

Saga-style usage is a supported pattern (UC-8): machines composed with snapshot persistence, timeouts and
correlation act as saga participants. **Not** in scope: a built-in saga orchestration engine (automatic
compensation/undo, a distributed coordinator, a long-running workflow engine). Working assumption, not a
decision: if a saga layer is ever added it ships as a separate companion library on top of
RxStateMachine. Proposed exploration: hand-roll a few saga examples first (e.g. an order-fulfilment saga
spanning several machines that compensates by firing `Cancel` / `Refund` / `Rollback`) to see what
ergonomics the core lacks and whether the friction justifies a library. Off the roadmap.

---

## Observations from the capture

Things noticed while capturing that discovery should resolve. Not decisions.

1. **The README rule conflicts with the current ask.** ES-10.5 limited the README to the product and banned links to planning documents; the maintainer now wants a developer-oriented README covering the project and its goals. Settle in the first PRD that touches docs, or as a standard. — **settled:** standards/packaging.md rule 1 (the root README stays developer-facing; consumers get a separate package readme)
2. **Retired IDs.** `ASY-14` and `HIE-11` were retired, not reused — irrelevant once PRDs renumber requirements, but citations in this file use the old IDs.
3. **DD-03 / ES-12.1 roadmap ordering vs one-at-a-time discovery.** The old plan fixed a ten-feature order up front; the new process chooses the next feature when the previous one is done. The dependency notes ("Builds on") remain useful input.
4. **Objectives and gates were never agreed.** O3 (80% coverage, 100% XML docs), O4 (zero allocation), O6 (stress-test shape), the coverage floor (FND-16), per-change allocation test (FND-17) and the `net48` test leg (FND-15) are exactly the kind of gates the maintainer wants argued rather than assumed.
5. **`net11.0`.** Planned as a target served by a preview SDK at the time of writing (2026); check its status when Foundations is discovered. — **settled:** ADR-0001
6. **The README badges** asserted target frameworks and Rx 6.x before either was agreed; the new README drops them until they are.
7. **Lifecycle extension callbacks** (entering/entered, firing/fired, guard/action exception hooks) were listed among adopted ideas but appear in no feature brief — either an omission or covered by the observable streams. Decide when the observable surface is discovered.
8. **Package name.** `RxStateMachine` as the NuGet ID was assumed throughout; check availability on nuget.org before it is relied on.
