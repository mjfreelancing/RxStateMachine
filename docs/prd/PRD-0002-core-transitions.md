# Core Transitions PRD

**Status:** Complete
**Priority:** High
**Last Updated:** 2026-12-24
<!-- **Amended:** <yyyy-mm-dd> — <count> amendments, see [Amendments](#amendments). Uncomment only once the document is Complete and a later change has overtaken it. -->
**Feature ID:** 0002
**Discovery:** complete
**Builds on:** [PRD-0001](PRD-0001-project-foundations.md)
**Scope:** The synchronous transition engine and the library's first public API. A consumer creates a
`StateMachine<TState, TTrigger>` with an initial state, configures each state fluently (fixed, guarded
and dynamic permits, a fallback when no guard passes, internal and reentrant transitions, entry, exit,
trigger-specific entry and transition actions, typed payloads) and drives it with `Fire`, which returns
a `Transition` saying what happened. The feature also creates the benchmark project and the allocation
history, three samples with the samples area and its index, the first explanation page, and the README
getting-started examples. It does not provide observable streams or observable trigger input, permitted-
trigger queries, async guards and actions, error policies, timers, external state, hierarchy, snapshots,
diagram export or the queued firing mode; each is deferred to the later feature named under
[Out of Scope](#out-of-scope).

## Problem Statement

The `RxStateMachine` package builds, is validated and packs, but it contains no public API: a consumer
who references it today can do nothing with it. Teams modelling an order lifecycle, a wizard or a
connection state still hand-roll an enum and a `switch`, which becomes hard to read and to test as
guards, side effects and invalid-trigger handling accumulate.

Every later feature (observable streams, async actions, timers, hierarchy, persistence, diagram export)
needs a transition engine underneath it, and none exists. The engine's semantics (the order in which
guards and actions run, what is an expected outcome and what is a failure, what `Fire` returns, the
state left behind when consumer code throws, what happens when an action fires another trigger) are
inherited by all of them, and are expensive to change once they are built upon.

## Actors

| Actor | Definition | What it can do or cause |
| ----- | ---------- | ----------------------- |
| Consumer | Application code that creates, configures and fires a machine | Configures states, fires triggers, reads the result and the current state |
| Consumer callbacks | Guards, actions and dynamic-destination functions the consumer registers, which the machine invokes | Decide whether a transition is permitted and where it goes; run side effects; throw; fire further triggers |

## Terms

- **Registration** — one configured reaction of a state to a trigger: a permit, a dynamic permit, a reentry, an internal transition or a fallback.
- **Guard** — a predicate on a registration; the registration applies only when it returns `true`.
- **Fallback** — a registration that applies when none of a trigger's guarded registrations pass.
- **Blocked** — the current state has registrations for the trigger, none of their guards passed and there is no fallback. An expected outcome, returned.
- **Unhandled** — the current state has no registration for the trigger. A failure, thrown.
- **Fault** — a guard, action or dynamic-destination function threw.
- **Commit** — the point at which the machine's current state becomes the destination.
- **Internal transition** — a registration that runs its action without leaving the state and without exit or entry actions.
- **Reentry** — a transition whose destination is its source; exit and entry actions run.
- **Payload** — one typed value carried by a trigger whose payload type has been declared.
- **Queued** — a trigger fired from inside an action, held until the current firing finishes.

## Public API

Names below were agreed in discovery; exact signatures and overloads are settled in delivery and
recorded in the public API files and XML documentation.

- **`StateMachine<TState, TTrigger>`** in the root `RxStateMachine` namespace, with `TState` and `TTrigger` both `notnull`. A constructor taking the initial state; a `State` property returning the current state; `Configure(state)` returning the state's configuration object; `Fire(trigger)` and `Fire(payloadTrigger, payload)`; a method declaring a trigger's payload type (for example `SetTriggerParameters<TPayload>(trigger)`) that returns a typed trigger descriptor. Not `IDisposable`.
- **The state configuration object**, with Stateless-style methods: `Permit`, `PermitIf`, `PermitReentry`, `PermitDynamic`, `InternalTransition`, `OnEntry`, `OnEntryFrom`, `OnExit`, and a fallback registration (for example `PermitOtherwise`). Guarded overloads take an optional description. Overloads taking the typed trigger descriptor give guards, actions and dynamic-destination functions the payload typed.
- **`Transition<TState, TTrigger>`**, an immutable record class: source, destination, trigger, kind, payload (`object?`) and the failed guards (`IReadOnlyList<string>`).
- **The transition kind enum**: `Transitioned`, `Reentered`, `Internal`, `Blocked`, `Queued`.

## Requirements

### A. The machine and its configuration

- **A1.** A machine is generic over a state type and a trigger type, each any type that is not nullable: enums, records, strings, integers and classes are all supported.
- **A2.** A machine is created with an initial state. Creating it runs no entry action and has no other side effect.
- **A3.** `State` returns the current state.
- **A4.** States and triggers are compared with `EqualityComparer<T>.Default`. The XML documentation states that a state or trigger type needs stable equality and that mutating a state object the machine holds is unsafe.
- **A5.** Each state is configured through `Configure(state)`, independently of the others; configuring the same state again adds to its existing configuration.
- **A6.** Any value of the state type is a valid destination; a state with no configuration has no outgoing triggers.

### B. Guards and destinations

- **B1.** A state can permit a trigger, moving to a fixed destination.
- **B2.** Every kind of registration (permit, dynamic permit, reentry, internal transition) may carry a guard. A guard is a `Func<bool>`, or a `Func<TPayload, bool>` when registered through a typed trigger descriptor.
- **B3.** A guard may carry a description. A guard registered without one is described by its own source text, captured at compile time; a written description replaces it.
- **B4.** A state's guarded registrations for one trigger are evaluated one at a time in registration order, and the first whose guard returns `true` decides what happens. Later guards are not evaluated.
- **B5.** A fallback registration for a trigger applies when none of that trigger's guarded registrations pass.
- **B6.** A dynamic permit chooses its destination with a function called when the trigger fires; the function receives the payload when the trigger has one. When the function selects the current state, the machine re-enters it as in C2, and the kind is `Reentered`.

### C. Internal and reentrant transitions

- **C1.** An internal transition runs its action, if any, without leaving the state and without running exit or entry actions. The action is optional; an internal transition with no action accepts the trigger and does nothing. The action receives the payload when the trigger has one.
- **C2.** A reentry runs the state's exit actions, then its entry actions, including trigger-specific entry actions registered for the reentry trigger, in the order of D3.

### D. Actions and their order

- **D1.** A state can have entry actions, exit actions and trigger-specific entry actions (`OnEntryFrom`). Each action has an overload with no arguments and one receiving the `Transition` in progress (source, destination, trigger and kind; an empty failed-guard list). Actions registered for a typed trigger descriptor receive the payload typed.
- **D2.** A permit (fixed or dynamic) may carry one optional transition action.
- **D3.** Guards are evaluated before any action runs. A dynamic-destination function is then called once, only for the registration that applied, before any action, so every action receives the selected destination. When a trigger is permitted, the machine runs, in order: (1) the source's exit actions; (2) the transition action; (3) the commit; (4) the destination's general entry actions; (5) its trigger-specific entry actions for this trigger. Several actions of one kind run in registration order.

### E. Payloads

- **E1.** A trigger's payload type is declared once per machine, which returns a typed trigger descriptor used for firing and for payload-aware registrations. The declaration may be made at any time before configuration closes.
- **E2.** A trigger carries exactly one payload value; several values are passed as a record or tuple.
- **E3.** Registrations that do not use the payload may name a declared trigger by its plain value.
- **E4.** Firing a declared trigger without its payload, or an undeclared trigger with a payload, throws `ArgumentException` naming the trigger, the expected payload type and the supplied one, before any guard runs and without changing the state.
- **E5.** A payload is never `null`: the payload type is `notnull`, like the state and trigger types, and firing with a `null` payload throws `ArgumentNullException`. Optional data is carried in a record. (At run time `string` and `string?` are the same type, so a nullable reference payload could not be told apart from a non-nullable one.)

### F. What `Fire` returns

- **F1.** `Fire` returns a `Transition` holding the source (the state when `Fire` was called), the destination, the trigger, the kind and the payload (`null` when the trigger has none).
- **F2.** The kind is `Transitioned` when the state changed, `Reentered` for a reentry, `Internal` for an internal transition, `Blocked` when the trigger was blocked, and `Queued` when the trigger was fired from inside an action (H1).
- **F3.** For `Blocked`, `Internal` and `Queued` the destination equals the source.
- **F4.** A blocked trigger is returned, not thrown, and changes nothing. Its result lists every failed guard in evaluation order, each by its description (B3). The failed-guard list is empty for every other kind.
- **F5.** The result carries no timestamp.

### G. Failures

- **G1.** An unhandled trigger throws `InvalidOperationException` whose message names the current state and the trigger and says how to permit it. There is no setting that changes this.
- **G2.** An exception thrown by a guard, an action or a dynamic-destination function propagates out of `Fire` unchanged: not wrapped, with its type and stack trace intact.
- **G3.** When a guard, an exit action, the transition action or a dynamic-destination function throws, the state is unchanged. When an entry action throws, the new state stays. In both cases the remaining actions of that firing are skipped, and actions that already ran are not undone.
- **G4.** A dynamic-destination function that returns `null` throws `InvalidOperationException` before any action runs, naming the trigger and the state; the state is unchanged.

### H. Reentrancy and threading

- **H1.** A trigger fired from inside an action is queued behind the current firing; that inner `Fire` returns at once with kind `Queued`. Queued triggers run in the order they were fired, after the current firing's last entry action, before the outermost `Fire` returns. The inner call's arguments are checked when it is made, so an argument error throws inside the action; whether the trigger is handled is decided when it runs. The outermost `Fire` returns the transition for its own trigger.
- **H2.** Queued triggers are processed in a loop, not by recursion, so a long chain of triggers fired from actions cannot overflow the stack.
- **H3.** When a queued trigger fails (unhandled or a fault), the exception propagates out of the outermost `Fire`, after the state is settled as in G3, and triggers still queued behind it are discarded.
- **H4.** Firing from inside a guard or a dynamic-destination function throws `InvalidOperationException`.
- **H5.** A `Fire` from another thread while a firing is in progress is detected and throws `InvalidOperationException` saying concurrent firing is not supported. Calls from different threads that do not overlap are allowed. The XML documentation states that the machine is not thread-safe and the caller serialises access.

### I. Configuration validation and lifecycle

- **I1.** Each configuration call checks what it can and throws at the call that made the mistake, naming the state and trigger and saying how to fix it. Any check that needs the whole configuration runs once, when configuration closes.
- **I2.** These are configuration errors: two unguarded registrations for one state and trigger; an unguarded registration (other than the fallback) alongside guarded ones for the same state and trigger; a permit whose destination is its own source (the message says to use reentry); a trigger's payload type declared twice with different types; a null state, trigger, guard, action or function argument. A null argument throws `ArgumentNullException`; a permit to its own source throws `ArgumentException`, because the argument is wrong in itself; a duplicate registration or a conflicting payload type throws `InvalidOperationException`, because the call conflicts with earlier configuration.
- **I3.** Configuration closes at the first call to `Fire` that passes its argument checks; any configuration call after that throws `InvalidOperationException`. A call rejected for its arguments (a null trigger, or a missing, mismatched or null payload) leaves configuration open.

### J. Benchmarks and allocation history

- **J1.** A BenchmarkDotNet project with benchmarks for a simple transition, a guarded transition and a transition with a payload, reporting allocated bytes. No allocation or latency requirement applies to this feature.
- **J2.** `docs/allocation-history.md` is created, newest entry first. Each entry is a dated section saying what changed that may affect the results, followed by a table of allocated bytes per benchmark with one column per runtime tested that day. This feature records the first entry, on every target, and its format is the template for later entries.

### K. Samples and documentation

- **K1.** Three samples, one console project each under `samples/`, in `RxStateMachine.slnx`, referencing the library by project reference and run by the build script: **OrderLifecycle** (permits, a described guard, a blocked result, the fallback, entry and exit actions, a payload); **ConnectionLifecycle** (reentry, internal transitions including one that ignores a trigger, a dynamic destination, a trigger fired from an action and its `Queued` result); **SignupWizard** (a payload per step, trigger-specific entry actions, transition actions, guards between steps).
- **K2.** `samples/README.md` lists each sample with what it does, what it demonstrates and how to run it.
- **K3.** `docs/explanation/transitions.md` gives a short primer on state machines (states, triggers, guards, actions, kinds of transition) and then how this library implements them: the order of operations, outcomes versus failures, the state after a fault, triggers fired from actions, and that ignoring a trigger is done with an internal transition with no action. Mermaid sequence diagrams show the order of calls in each scenario: a permitted transition, a blocked trigger and the fallback, a fault before and after the commit, a reentry, an internal transition, a dynamic destination, and a trigger fired from an action.
- **K4.** The root README and the package readme gain a getting-started example taken from a sample. The root README links to the explanation page and the package readme links to it with an absolute URL.
- **K5.** XML documentation on the public types and members states the transition semantics, including the order of operations, what each kind means, what throws, and that an internal transition with no action ignores a trigger.

## Edge Cases

- **L1.** A state with no configuration (a terminal state) receives a trigger — unhandled: throws (G1).
- **L2.** A guard that returns `false` versus a guard that throws — the first can lead to a blocked result (F4); the second is a fault that propagates (G2) with the state unchanged (G3) and later guards not evaluated.
- **L3.** Two registrations for one trigger with guards that would both pass — registration order decides (B4); it is not a configuration error, because guards cannot be compared.
- **L4.** A dynamic destination returns a state that has no configuration — a valid destination (A6); the transition completes.
- **L5.** A guarded reentry and a guarded permit for the same trigger — whichever guard passes first decides (B4).
- **L6.** An entry action, an exit action or a transition action fires a trigger — queued (H1). A guard or a dynamic-destination function fires a trigger — throws (H4).
- **L7.** A trigger fired from an action, on a machine whose current firing then faults — the fault propagates from the outermost `Fire` and the queued trigger is discarded (H3).
- **L8.** A chain of many thousands of triggers, each fired from the previous one's entry action — completes without stack overflow (H2).
- **L9.** A null state passed to the constructor or `Configure`, a null trigger passed to `Fire`, or a null guard or action — `ArgumentNullException` (A1, I2).
- **L10.** A state type with value equality (a record) — two equal instances are the same state (A4).
- **L11.** A fallback when one of the guards would throw — the guard's exception propagates; the fallback is not used (G2).

## Requirement Coverage

Every requirement and edge case above, with the test fixture, sample or manual scenario that fails if it
stops holding. SM is `StateMachineFixture` and SC is `StateConfigurationFixture`, both in
`tests/RxStateMachine.Tests/`; the name after each is the nested test class.

| Requirement | Verified by |
| ----------- | ----------- |
| A1 | SM.Equality (string, integer, record and class states); enums throughout |
| A2 | SM.Constructor.Should_Start_In_The_Initial_State; SM.Actions.Should_Run_No_Entry_Action_When_The_Machine_Is_Created |
| A3 | SM.Constructor and SM.Fire, reading `State` |
| A4 | SM.Equality.Should_Treat_Equal_Records_As_The_Same_State and …Distinct_Class_Instances…; the `StateMachine` XML remarks |
| A5 | SM.Configure: adding to an existing configuration, keeping earlier registrations |
| A6 | SM.Fire.Should_Move_To_A_State_That_Has_No_Configuration |
| B1 | SM.Fire.Should_Move_To_The_Destination_When_The_Trigger_Is_Permitted |
| B2 | SM.Guards; SM.Reentry, SM.InternalTransitions and SM.DynamicDestinations guarded tests; SM.Payloads.Should_Pass_The_Payload_To_The_Guard |
| B3 | SM.Guards: the source text, a guard passed as a variable, a written description |
| B4 | SM.Guards.Should_Use_The_First_Registration_Whose_Guard_Passes, …Not_Evaluate_Guards_After… |
| B5 | SM.Fallback |
| B6 | SM.DynamicDestinations (selection, timing, reentry when the function selects the current state); SM.Payloads, the destination function |
| C1 | SM.InternalTransitions, including an internal transition with no action; SM.Payloads, the internal action |
| C2 | SM.Reentry.Should_Run_The_Exit_Actions_Then_The_Entry_Actions |
| D1 | SM.Actions (exit, entry, trigger-specific entry, the transition in progress); SM.Payloads, entry actions for the trigger |
| D2 | SM.Actions, the transition action of a permit, a guarded permit and a fallback; SM.DynamicDestinations.Should_Run_The_Transition_Action |
| D3 | SM.Actions.Should_Run_The_Actions_In_Order_Around_The_Commit, …Several_Actions_Of_One_Kind…; SM.DynamicDestinations, before the exit actions and once per firing |
| E1 | SM.Payloads: the descriptor, a declaration after the trigger is registered, a declaration after the first `Fire` |
| E2 | The API shape: `Fire<TPayload>(descriptor, payload)` takes one value, held by the public API files |
| E3 | SM.Payloads.Should_Allow_A_Plain_Registration_On_A_Declared_Trigger |
| E4 | SM.Payloads: fired without a payload, an undeclared trigger with one, another type, no guard run |
| E5 | SM.Payloads.Should_Throw_When_The_Payload_Is_Null; the `notnull` constraint |
| F1 | SM.Fire.Should_Describe_The_Transition…; SM.Payloads.Should_Carry_The_Payload_In_The_Result |
| F2, F3 | The result-kind tests in SM.Fire, SM.Reentry, SM.InternalTransitions, SM.Guards and SM.RunToCompletion, each asserting the destination |
| F4 | SM.Guards: every failed guard in evaluation order, the state unchanged, the list empty otherwise; SM.Actions, no action when blocked |
| F5 | The API shape: `Transition` has no timestamp member, held by the public API files |
| G1 | SM.Fire: a state with no configuration, a trigger not registered (whole message), the state unchanged |
| G2 | SM.Guards, SM.ActionFaults and SM.DynamicDestinations, each exception propagated unchanged |
| G3 | SM.ActionFaults; SM.Guards, SM.DynamicDestinations and SM.InternalTransitions fault tests |
| G4 | SM.DynamicDestinations, a function that returns null |
| H1 | SM.RunToCompletion: queueing from entry, exit, transition and internal actions, firing order, the outermost result, argument checks at the call |
| H2 | SM.RunToCompletion.Should_Complete_A_Long_Chain… |
| H3 | SM.RunToCompletion: an unhandled queued trigger, a faulting one discarding the rest, firing again after a failure |
| H4 | SM.RunToCompletion: a guard and a destination function that fire a trigger |
| H5 | SM.RunToCompletion: another thread firing during a firing, calls from different threads that do not overlap; the XML remarks |
| I1 | SC: every check throws at the call that made the mistake, naming the state and trigger. No check needs the whole configuration, so none runs when configuration closes |
| I2 | SC.Permit, SC.PermitIf and the other registration fixtures, duplicate and conflicting registrations and a permit to its own source; SM.Payloads, a different payload type; the SC null-argument tests |
| I3 | SM.Configure: closing at the first `Fire`, also when unhandled, staying open after an argument error; each SC `…When_Configuration_Is_Closed` test |
| J1 | `benchmarks/RxStateMachine.Benchmarks`: simple, guarded and payload benchmarks with allocated bytes, built by `build.ps1` |
| J2 | `docs/allocation-history.md`, with the first entry |
| K1 | The three samples, run by the build's "Run the samples" step |
| K2 | `samples/README.md`; manual test B2 |
| K3 | `docs/explanation/transitions.md`; manual test B1 |
| K4 | The getting-started sections of both readmes; the `docs-check` readme-example check; manual test A1 |
| K5 | The XML documentation; manual test A2 |
| L1 | SM.Fire.Should_Throw_When_The_State_Has_No_Configuration |
| L2 | SM.Guards: a blocked result against a guard exception, later guards not evaluated |
| L3 | SM.Guards.Should_Use_The_First_Registration_Whose_Guard_Passes |
| L4 | SM.DynamicDestinations, a selected state that has no configuration |
| L5 | SM.Reentry, a guarded reentry before a guarded permit, and the reverse |
| L6 | SM.RunToCompletion: the queueing tests, and the guard and destination-function tests |
| L7 | SM.RunToCompletion.Should_Discard_Queued_Triggers_When_The_Current_Firing_Faults |
| L8 | SM.RunToCompletion.Should_Complete_A_Long_Chain… |
| L9 | SM.Constructor, SM.Configure and SM.Fire null tests; the SC null guard and action tests |
| L10 | SM.Equality.Should_Treat_Equal_Records_As_The_Same_State |
| L11 | SM.Fallback.Should_Not_Use_The_Fallback_When_A_Guard_Throws |

## Out of Scope

**Deferred** items are planned for a later feature; **excluded** items are not planned at all.

- Observable outputs (state, state changes, transitions, transition completed, guard results, permitted triggers, errors), observable trigger input, a timestamp on transitions and the injected scheduler, and disposal — **deferred** to Observable surface and trigger input.
- Machine-level transition callbacks (such as `OnTransitioned`) — **deferred** to Observable surface and trigger input, as transition and transition-completed streams rather than callbacks.
- Permitted-trigger queries, the machine description and `IsInState` — **deferred** to Introspection and diagnostics.
- Async guards and actions, `FireAsync`, cancellation, the `Throw`/`Observe` error policy, an `Unhandled` result kind and any unhandled-trigger handler — **deferred** to Async, cancellation and error policies.
- State timeouts, timer helpers and external state storage — **deferred** to Timers, timeouts and external state.
- Superstates, substates and history — **deferred** to Hierarchical states.
- Snapshots, restore, and activation and deactivation of the current state (including running the initial state's entry actions) — **deferred** to Snapshot persistence.
- Mermaid, D2 and text reports — **deferred** to Diagram export and reports.
- Concurrent firing (queued mode) and its stress tests — **deferred** to Concurrency, performance and release readiness.
- A custom equality comparer for states or triggers — **deferred**, with no feature named: added when a consumer needs one.
- Property-based tests — **deferred** to the first feature whose invariants call for them.
- An `Ignore` / `IgnoreIf` registration — **excluded**: an internal transition with no action does it (C1), and the documentation says so (K3, K5).

## Known Risks and Accepted Limitations

- **One allocation per firing** — `Transition` is a record class, so every `Fire` allocates. Accepted because no allocation requirement was agreed; the allocation history (J2) makes the cost visible, and a later change to a `readonly record struct` would be a breaking API change.
- **Concurrent misuse is detected, not prevented** — overlapping calls from two threads throw (H5) rather than being serialised. Accepted because queued mode is the agreed home for concurrency.
- **Default guard descriptions read like code** — a guard without a written description is described by its source text, and a guard passed as a variable is described by the variable's name. Accepted to avoid making descriptions required.

## Assumptions

- `[CallerArgumentExpression]` is available on every target (it is, on `net10.0` and later, per [ADR-0001](../adr/ADR-0001-the-library-targets-net10-and-above.md)).

## Decisions Carried Into This Document

| Decision | Resolution | ADR |
| -------- | ---------- | --- |
| How a machine gets its configuration | Configured on the machine itself and closed at the first trigger. Rejected: an immutable definition shared by many instances; both, with the definition later | [ADR-0002](../adr/ADR-0002-a-machine-is-configured-on-itself.md) |
| Order of operations and the state after a fault | Guards first; exit, transition action, commit, entry, trigger-specific entry; a fault before the commit keeps the source, after it keeps the destination, nothing undone | [ADR-0003](../adr/ADR-0003-transitions-run-in-a-fixed-order-around-the-commit.md) |
| What is an outcome and what is a failure | Blocked is returned; unhandled and faults throw; consumer exceptions are not wrapped | [ADR-0004](../adr/ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md) |
| Triggers fired from inside the machine, and concurrent calls | Run to completion: queued and looped; a failure reaches the outermost `Fire`; guards cannot fire; overlapping calls rejected | [ADR-0005](../adr/ADR-0005-triggers-run-to-completion.md) |
| How a trigger carries a payload | Payload type declared once, returning a typed descriptor; one value per trigger | [ADR-0006](../adr/ADR-0006-a-triggers-payload-type-is-declared-once.md) |
| Type and member names | `StateMachine<TState, TTrigger>` in `RxStateMachine`; `State`, `Configure`, `Fire` | — |
| State and trigger types | Any `notnull` type; nulls rejected with `ArgumentNullException` | — |
| Equality | `EqualityComparer<T>.Default` only; no comparer option | — |
| Configuration vocabulary | Stateless-style `Permit`, `PermitIf`, `PermitReentry`, `PermitDynamic`, `InternalTransition`, `OnEntry`, `OnEntryFrom`, `OnExit`. Rejected: a per-trigger builder (`On(trigger).GoTo(state).When(guard)`), more regular but unfamiliar | — |
| Guard signature | `Func<bool>`, or `Func<TPayload, bool>` through a typed descriptor | — |
| Guard descriptions | Optional, defaulting to the guard's source text. Rejected: required descriptions, which add boilerplate to one-line guards and go stale; optional with no default, which leaves blocked results partly undescribed | — |
| Which registrations accept a guard | All of them, in one ordered list per state and trigger | — |
| Fallback when no guard passes | An explicit fallback registration; an unguarded registration beside guarded ones is an error | — |
| Valid destinations | Any value of the state type | — |
| Permit to its own source | A configuration error pointing to reentry | — |
| Internal transition action | Optional, receives the payload | — |
| Reentry | Runs exit then entry actions, trigger-specific ones included | — |
| What actions receive | A no-argument overload and one receiving the `Transition` in progress; the payload typed through a descriptor | — |
| Transition actions | One optional action per permit | — |
| Machine-level transition callbacks | None; streams arrive with the observable surface | — |
| Initial state's entry actions | Not run on creation; activation belongs to snapshot persistence | — |
| Payload mismatch and null payloads | `ArgumentException` before any guard; a payload is never `null` | — |
| Result type | Immutable `Transition` record class, allocating once per firing | — |
| Result kinds | `Transitioned`, `Reentered`, `Internal`, `Blocked`, `Queued`; `Unhandled` arrives with the `Observe` policy | — |
| Destination when nothing moves | Equals the source for `Blocked`, `Internal` and `Queued` | — |
| Unhandled exception type | `InvalidOperationException` | — |
| Timestamp | None until the observable surface brings the scheduler | — |
| Error-policy switch | Deferred; `Throw` is the only behaviour | — |
| Disposal | Not `IDisposable` until something needs disposing | — |
| Benchmarks and allocation | A benchmark project, no allocation requirement; allocated bytes recorded in `docs/allocation-history.md` at the end of each hot-path PRD's delivery. Rejected: recording on every CI run, which costs minutes per run and needs a durable record anyway | — |
| Hot-path before/after comparisons | `testing.md` rule 26 kept: required, never a baseline | — |
| Property-based tests | Not adopted | — |
| Samples | Three, one project each, by project reference, with a `samples/README.md` index | — |
| Explanation page | One page, `docs/explanation/transitions.md` | — |
| Ignoring a trigger | Excluded; an internal transition with no action does it | — |

## Effect on Earlier Documents

| Document | What changes | Amendment |
| -------- | ------------ | --------- |
| [testing.md](../standards/testing.md) rule 26 | Adds the allocation history: an entry recorded at the end of delivering each PRD that touches a hot path, in `docs/allocation-history.md`, kept for reference and never a baseline or a gate | (rewrite) |
| [testing.md](../standards/testing.md) rule 27 | Adds `samples/README.md`, listing each sample with what it does, what it demonstrates and how to run it, updated in the same change that adds or changes a sample | (rewrite) |
| [docs/README.md](../README.md) | Rows for the allocation history and for the samples area (`samples/`, listed in `samples/README.md`); `docs/explanation/` exists. During delivery it became a reader's map, and its placement table and rules moved to [documentation.md](../standards/documentation.md), which adds that a new document outside `docs/prd/`, `docs/adr/` and `docs/standards/` gets a line in the map | (rewrite) |
| `prd-discovery` skill | The ROUND 1 coverage list says to ask whether a feature extends an existing sample or adds a new one, favouring small samples that show one thing in isolation | (rewrite) |
| [build.md](../standards/build.md) rule 13 | A sample's comments may explain what the code does as well as why | (rewrite) |
| [testing.md](../standards/testing.md) rule 27 | The documentation check fails when a part of a readme's C# example is not found in a sample | (rewrite) |
| [csharp.md](../standards/csharp.md) rule 37 | `ArgumentException` when an argument is wrong in itself; `InvalidOperationException` when a call conflicts with the object's state or earlier calls | (rewrite) |
| [PRD-0001](PRD-0001-project-foundations.md) | Nothing it states becomes wrong: it anticipated that Core transitions starts the public API | None |

## Manual Test Plan

### Setup

1. Run `pwsh ./build.ps1` on the delivery branch and note the packed `RxStateMachine` package in the build output.
2. Create a new console project outside the repository, named **the consumer** below, with a local package source pointing at that output.
3. The package keeps version `0.1.0` between builds, so delete `rxstatemachine` from the global NuGet cache (`%USERPROFILE%\.nuget\packages\rxstatemachine`) before adding it; otherwise restore uses an earlier build. A lingering MSBuild node can lock files there; `dotnet build-server shutdown` releases them.

### A. Consuming the package

- **A1 — Install and use.** Add the packed package to the consumer and paste the getting-started example from the package readme (`src/RxStateMachine/README.md`, also packed in the package): the program, then the types it uses, into one `Program.cs`.
  Expected: it builds with no warnings and prints what the readme says.
- **A2 — IntelliSense.** In an editor, hover over `StateMachine`, `Fire`, `PermitIf`, `InternalTransition` and the transition kind values.
  Expected: each shows XML documentation stating its semantics: the order of operations on `Fire`, what each kind means, what throws, and that an internal transition with no action ignores a trigger.
- **A3 — Guard description default.** In the consumer, register `PermitIf` with a lambda guard and no description, make it fail, and print the blocked result's failed guards.
  Expected: the guard's source text is printed, as written in the consumer's code.

### B. Documentation

- **B1 — Explanation page.** Read `docs/explanation/transitions.md` from the root README link, and from the package readme's absolute link once pushed.
  Expected: both links resolve; the page explains the concepts before the library's behaviour, and says how to ignore a trigger.
- **B2 — Samples index.** Read `samples/README.md`.
  Expected: it lists the three samples with what each does, what it demonstrates and how to run it.

### Cleanup

- Delete the consumer project and the local package source.

### Results

Run on 2026-12-24 by the maintainer, on Windows with the .NET 11.0.101 SDK, against a package built
from the delivery branch after the two fixes below.

| ID | Scenario | Result | Notes |
| -- | -------- | ------ | ----- |
| A1 | Consuming the package | Pass after a fix | The first run failed: the example did not build when pasted, because `OrderState`, `OrderTrigger` and `Payment` live in separate sample files and the readmes only described them. Both readmes now show the types in a second block, and `docs-check` checks each part of an example against the samples. The re-run built with no warnings and printed what the readme says |
| A2 | Consuming the package | Pass | |
| A3 | Consuming the package | Pass | |
| B1 | Documentation | Pass after a fix | The first run found three sequence diagrams that did not render: their notes held a `;`, which Mermaid reads as the end of a statement. Reworded; all nine diagrams render. The package readme's link is absolute, to `main`, so it resolves once this branch is merged |
| B2 | Documentation | Pass | |

## Amendments

Append-only, oldest first. The text above is this document as approved; read it through these entries.
Each entry: `### AM-n — <yyyy-mm-dd> — <Superseded | Obsoleted | Corrected | Clarified>`, then what
changed, which requirement IDs it affects, and the PRD or ADR that caused it.

None.

## Verification Evidence

Each fault was injected on 2026-12-24 against the finished change (`80ad371`), one at a time, and the
test project was run on `net10.0` (`dotnet test -c Release -f net10.0`), or `docs-check` for the readme
fault; each was reverted from a byte copy and the working tree checked clean after. The full suite of
280 tests passes unbroken.

### Deliberately broken, one at a time

| Fault introduced | What the suite answered | Verdict |
| ---------------- | ----------------------- | ------- |
| The last passing guard decides instead of the first | 5 fail, among them Guards.Should_Not_Evaluate_Guards_After_The_One_That_Passes and the guarded reentry-before-permit test | Proved (B4, L3, L5) |
| The fallback is never used | 6 fail, among them Fallback.Should_Use_The_Fallback_When_No_Guard_Passes | Proved (B5) |
| A blocked result lists only the first failed guard | 1 fails: Guards.Should_List_Every_Failed_Guard_In_Evaluation_Order | Proved (F4) |
| The commit happens before the exit actions | 4 fail, among them the order-around-the-commit test and both before-the-commit fault tests | Proved (D3, G3) |
| The transition action runs after the commit | 2 fail: the order-around-the-commit test and the transition-action fault test | Proved (D3, G3) |
| Trigger-specific entry actions run before the general ones | 8 fail, among them reentry, the entry-action fault test and several-actions-of-one-kind | Proved (C2, D1, D3) |
| A destination equal to the source is reported as `Transitioned` | 5 fail, among them Reentry.Should_Reenter_When_The_Guard_Passes and the dynamic reentry test | Proved (B6, F2) |
| An unhandled trigger returns `Blocked` instead of throwing | 7 fail, among them Fire.Should_Throw_When_The_State_Has_No_Configuration | Proved (G1, L1) |
| Triggers still queued survive a failed firing | 1 fails: RunToCompletion.Should_Fire_Again_After_A_Firing_Failed | Proved (H3, L7) |
| A guard or a destination function may fire a trigger, which is queued | 2 fail: the guard and destination-function tests | Proved (H4, L6) |
| Configuration never closes | 17 fail: every `…When_Configuration_Is_Closed` test | Proved (I3) |
| A null payload is accepted | 1 fails: Payloads.Should_Throw_When_The_Payload_Is_Null | Proved (E5) |
| A null destination re-enters the source instead of throwing | 2 fail: both null-destination tests | Proved (G4) |
| The readme's types block differs from the sample | `docs-check` fails, naming the package readme's line where the part starts | Proved (K4) |

### What the evidence cannot show

- The faults were run on Windows and on `net10.0` only. The full suite passes on `net10.0` and `net11.0` and CI runs it on Ubuntu as well, but no fault was injected there.
- The faults were run through the test project, not the whole `build.ps1`; the build, formatting and pack steps were proven green, not broken.
- No fault was injected for concurrent firing (H5), the long chain's stack depth (H2), payload type mismatches (E4), the configuration errors other than closing (I2), or the benchmarks and samples (J1, J2, K1). Each has tests or a build step, but those tests were not shown to fail.
- Two first attempts (configuration never closing, a null destination committed) were rejected by the compiler (`CS0649`, `CS8604`) and were rewritten so they compiled; the compiler, not the suite, answered those forms.
- The stage-by-stage red runs were not recorded; this loop was run once, at close-out.
- The allocation history's figures are one machine's, and no allocation requirement applies.
