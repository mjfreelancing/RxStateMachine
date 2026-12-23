# Core Transitions PRD

**Status:** In Progress
**Priority:** High
**Last Updated:** 2026-12-21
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

Filled in during delivery. Every requirement and edge case above gets a row naming the test fixture,
sample or manual scenario that fails if it stops holding.

| Requirement | Verified by |
| ----------- | ----------- |
| A1–L11 | To be completed in delivery |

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
| [docs/README.md](../README.md) | Rows for the allocation history and for the samples area (`samples/`, listed in `samples/README.md`); `docs/explanation/` exists | (rewrite) |
| `prd-discovery` skill | The ROUND 1 coverage list says to ask whether a feature extends an existing sample or adds a new one, favouring small samples that show one thing in isolation | (rewrite) |
| [PRD-0001](PRD-0001-project-foundations.md) | Nothing it states becomes wrong: it anticipated that Core transitions starts the public API | None |

## Manual Test Plan

### Setup

1. Run `pwsh ./build.ps1` on the delivery branch and note the packed `RxStateMachine` package in the build output.
2. Create a new console project outside the repository, named **the consumer** below, with a local package source pointing at that output.

### A. Consuming the package

- **A1 — Install and use.** Add the packed package to the consumer and paste the getting-started example from the package readme.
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

Filled in by the delivery skill at close-out.

### Deliberately broken, one at a time

| Fault introduced | What the suite answered | Verdict |
| ---------------- | ----------------------- | ------- |

### What the evidence cannot show

- To be completed at close-out.
