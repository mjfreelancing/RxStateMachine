# PRD-0002 Core transitions — Discovery

> Scratch document. Not a PRD and not a durable record. Delete this file once
> `PRD-0002-core-transitions.md` exists and has been approved.

**Feature ID:** 0002
**Last Updated:** 2026-12-11
**Status:** Planning

## Captured input

> start discovery for core transitions

No further notes were supplied. The feature is the next one after Project foundations (PRD-0001), whose
scope ends with "public API: those start with Core transitions".

**Drawn from the design backlog:** Feature brief 02 (CORE-01…CORE-22, CORE-E1…CORE-E12 and its open
questions); DD-06, DD-07, DD-08, DD-09, DD-10 (no lifecycle, initial entry), DD-11, DD-12, DD-02 (the
payload wrapper's shape) and DD-13 (only as far as the default `Throw` behaviour); ES-1.2, ES-2.5,
ES-2.6, ES-3.2, ES-3.3, ES-4.5, ES-4.6, ES-6.1, ES-6.2 and ES-6.4 (allocation, deferred to this PRD);
Goals G3 and G4; Use cases UC-1, UC-5, UC-7 and UC-10; the Glossary terms for trigger, guard, reentry,
internal transition, payload, blocked, fault, unhandled, otherwise and dynamic destination; and the API
sketch. Candidate ideas, not answers.

## Draft problem statement

The package exists, builds and is validated, but it contains nothing a consumer can use: there is no
state machine type and no public API. Everything the library promises — observable streams, async
actions, timers, hierarchy, persistence, diagram export — needs a transition engine underneath it, and
none exists.

Core transitions provides that engine in its simplest useful form: a machine generic over any state and
trigger type, configured fluently, driven synchronously by `Fire`, that tells the caller what happened.
On its own that is already enough to replace a hand-rolled enum-and-`switch` workflow (an order
lifecycle, a wizard, a connection state), which is the problem the library exists to solve.

It matters beyond its own size because the semantics chosen here — the order in which guards and actions
run, what is an outcome and what is a failure, what `Fire` returns, what happens when an action throws or
fires another trigger — are inherited by every later feature. Changing them after the observable,
async or hierarchy features are built on top would be expensive, so they need to be argued now rather
than discovered by accident.

## Scope sketch

**Appears in scope**

- The machine type, generic over a state type and a trigger type, created with an initial state.
- Fluent per-state configuration: permitted triggers with fixed destinations, guarded permits (with an optional description), an `otherwise` destination, dynamic destinations, internal transitions and reentrant transitions.
- Entry, exit, trigger-specific entry and transition actions, run in a defined order.
- Typed trigger payloads available to guards and actions.
- Synchronous `Fire`, returning a result describing what happened (source, destination, trigger, payload, kind and possibly a time).
- The distinction between _unhandled_ (no registration), _blocked_ (no guard passed) and _fault_ (consumer code threw), and the default behaviour for each.
- Firing from inside an action or guard, and stack safety for long chains.
- Consistency after a guard or action throws.
- Configuration-time validation and when configuration closes.
- Reentrancy protection in the single-threaded (immediate) mode.
- The automated tests for all of the above, and any sample this feature ships.

**Boundary to settle** — candidates that could fall either side; each becomes a question:

- Transition-completed callbacks (CORE-11) — an action-style callback here, or only a stream in the observable surface?
- A timestamp on the returned transition (DD-12) — here, or with the observable surface that injects the scheduler?
- Whether the initial state's entry actions run on construction (CORE-12).
- Whether a zero-allocation hot path, a benchmark project and an allocation test arrive with this feature (ES-6.1, ES-6.4 deferred here; testing.md rule 26 creates the benchmark project with the first hot-path PRD).
- The error-policy switch (`Throw` / `Observe`) — only the default `Throw` behaviour here, or the switch itself?

**Appears out of scope**

Each item says whether it is **deferred** to a later feature (planned, just not here) or **excluded**
(not planned for the library at all).

- Observable outputs (state, state changes, transitions, guard results, permitted triggers, errors) and observable trigger input — **deferred** to Observable surface and trigger input.
- Permitted-trigger queries, machine description and `IsInState` — **deferred** to Introspection and diagnostics.
- Async guards and actions, `FireAsync`, cancellation and the `Observe` error policy — **deferred** to Async, cancellation and error policies.
- State timeouts, timer helpers and external state storage — **deferred** to Timers, timeouts and external state.
- Superstates, substates and history — **deferred** to Hierarchical states.
- Snapshots, restore and activation/deactivation hooks — **deferred** to Snapshot persistence.
- Mermaid, D2 and text reports — **deferred** to Diagram export and reports.
- Queued (concurrent) firing mode and stress tests — **deferred** to Concurrency, performance and release readiness.

Nothing in this feature's area is **excluded** yet. The library-wide non-goals (for example source
generation or a workflow engine) are unagreed design-backlog proposals, not exclusions.

## Clarifications

- **C1. Scope size.** One PRD covers the whole sketch, including typed payloads and dynamic destinations; it is not split. Reason: payloads shape `Fire`'s signature and its result, so deferring them would risk reshaping the public API.
- **C2. Configuration model.** Left open, to be the first Round 1 question: configure on the machine and close it at the first trigger (the design backlog's model), or build an immutable definition once and create many machine instances from it. Round 1 asks about validation timing, closing configuration and sharing across threads for both models.

## ROUND 1 — Requirements

> Answer inline after each `Answer:`. `unknown` is a valid answer, `n/a` drops the question, and
> `your call` accepts the recommendation. Add notes under `Other:` for a freeform answer. Names in the
> options (`Permit`, `Fire`, `Transition`, …) are illustrations unless a question asks about the name.
> Where an answer to an early question changes a later one, the later question says so.

### Public surface and configuration

#### 1. How a machine gets its configuration (from C2)

- (a) Configured on the machine itself — `machine.Configure(state).Permit(...)` — and closed when the first trigger fires (CORE-03, CORE-17). Recommended: simplest, and familiar to Stateless users. Actions and guards reach per-instance data (the order, a service) through ordinary closures. Cost: each instance repeats its configuration (one-time work per instance, not per transition).
- (b) A separate builder produces an immutable, validated definition, and many machines are created from it (`definition.CreateMachine(initialState)`). Validation runs once, instances are cheap and the definition is thread-safe to share. Cost: guards and actions shared by every instance need a way to reach per-instance data, which means another generic parameter (a context type) or passing the machine in, and more types in the public API.
- (c) Both: (a) now, with (b) deferred to a later feature if a need appears.
- Other:

Answer:

#### 2. The minimal public surface and its names

- (a) `StateMachine<TState, TTrigger>` in the root `RxStateMachine` namespace, with a constructor taking the initial state, a `State` property for the current state, `Configure(state)`, and `Fire(trigger)` plus a payload overload. Recommended: the shortest names that say what each member does, and the shape the design backlog's API sketch uses.
- (b) The same members, but the type is named `RxStateMachine<TState, TTrigger>` so it cannot clash with another library's `StateMachine`.
- Other:

Answer:

#### 3. Which types can be states and triggers, and nulls

- (a) Any type, constrained `notnull`. A null state or trigger is rejected at every public entry point with `ArgumentNullException`. Recommended: CORE-01's "any .NET type" (enum, record, string, integer, class), with nulls ruled out by the compiler where possible and at run time otherwise (CORE-E6).
- (b) Value types only (`struct`), or enums only (`Enum`). Simpler equality, but rules out records, strings and classes.
- (c) Unconstrained, with null allowed as a state or trigger value.
- Other:

Answer:

#### 4. How states and triggers are compared

- (a) `EqualityComparer<T>.Default` only. The XML documentation says a state or trigger type must have stable equality and that mutating a state object used as a key is unsafe (CORE-E7). Recommended: no extra option until someone needs it (`csharp.md` rule 40).
- (b) `EqualityComparer<T>.Default` by default, with optional `IEqualityComparer<TState>` and `IEqualityComparer<TTrigger>` arguments on the constructor (for example, case-insensitive string triggers).
- Other:

Answer:

#### 5. Configuration vocabulary

- (a) Stateless-style methods on a per-state configuration object: `Permit`, `PermitIf`, `PermitReentry`, `PermitDynamic`, `InternalTransition`, `OnEntry`, `OnEntryFrom`, `OnExit`. Recommended: the most widely known .NET state machine vocabulary (goal G5, low-friction adoption), and the design backlog's API sketch uses it.
- (b) A per-trigger builder: `Configure(state).On(trigger).GoTo(destination).When(guard, "description")`, with `.Reenter()`, `.Stay(action)` and `.Otherwise(destination)`. More regular and easier to extend with per-transition options, but unfamiliar.
- Other:

Answer:

### Guards and destinations

#### 6. Guard signature

- (a) A `Func<bool>` for triggers without a payload, and a `Func<TPayload, bool>` for triggers with one (see 20). Recommended: the smallest signature that does the job. Guards read anything else they need through closures.
- (b) Guards receive a context object (source state, trigger, payload). One signature for every case, but a type in the public API that exists only to carry arguments.
- Other:

Answer:

#### 7. Guard descriptions

- (a) Optional: a guard may carry a human-readable description (CORE-05). Recommended: it explains a blocked trigger (see 26) without forcing ceremony on simple guards.
- (b) Required on every guard.
- (c) No descriptions in this feature; they would arrive with Introspection and diagnostics.
- Other:

Answer:

#### 8. Which registrations accept a guard, and how they share one trigger

- (a) Every kind of registration (permit, reentry, internal, dynamic) may be guarded. For one state and one trigger, the guarded registrations form one list evaluated in registration order, and the first that passes decides what happens (DD-06). So a trigger can, for example, reenter if one guard passes and move elsewhere if another does. Recommended: one rule for guard evaluation, held in one place (`csharp.md` rule 40).
- (b) Only permits (fixed and dynamic) may be guarded. Reentry and internal transitions are unconditional.
- Other:

Answer:

#### 9. The fallback when no guard passes (`otherwise`)

- (a) An explicit fallback registration for the trigger (for example `PermitOtherwise(trigger, destination)`, or `.Otherwise(destination)` under 5b) applies when none of that trigger's guards pass (DD-06). An unguarded registration alongside guarded ones for the same trigger is a configuration error. Recommended: the intent is visible, and a stray unguarded permit cannot silently become a fallback.
- (b) No separate concept: an unguarded registration registered after the guarded ones acts as the fallback. An unguarded registration that is not last is a configuration error, because the ones after it are unreachable. Less API, but the fallback is implied by order.
- (c) No fallback in this feature: if no guard passes, the trigger is blocked.
- Other:

Answer:

#### 10. Dynamic destinations

- (a) A destination chosen by a function when the trigger fires (CORE-07), which receives the payload when there is one and may be guarded like any registration (see 8). Recommended: covers "route by data" without a guard per destination.
- (b) The function, but no guard on a dynamic registration.
- (c) No dynamic destinations in this feature (deferred, which C1 argued against).
- Other:

Answer:

#### 11. What counts as a valid destination

This decides CORE-16's "unknown destination" and CORE-E5.

- (a) Any value of the state type is a valid destination. A state with no configuration is simply a state with no outgoing triggers (a terminal state, CORE-E1). Recommended: an enum's terminal states need no empty `Configure` call, and nothing differs for a dynamic destination.
- (b) Every destination must have been configured (an empty `Configure(state)` is enough). Fixed destinations are checked at configuration time, and a dynamic destination returning an unconfigured state fails when the trigger fires (CORE-E5).
- Other:

Answer:

### Transitions

#### 12. A permit whose destination is its own source (CORE-E8)

- (a) A configuration error whose message says to use the reentry registration. Recommended: reentry is explicit, never inferred from a destination.
- (b) Allowed, and treated exactly as reentry (exit and entry actions run).
- Other:

Answer:

#### 13. Internal transitions

- (a) An internal transition runs its action without leaving the state and without exit or entry actions (CORE-08). The action is optional, so an internal transition with no action acknowledges a trigger and does nothing. The action receives the payload when there is one. Recommended: one registration also covers "ignore this trigger here" (see 44).
- (b) The same, but the action is required.
- Other:

Answer:

#### 14. Reentrant transitions

- (a) Reentry runs the state's exit actions, then its entry actions, including trigger-specific entry actions registered for the reentry trigger, in the same order as any other transition (CORE-09, and see 17). Recommended: reentry is an ordinary transition whose source and destination are equal.
- (b) Reentry runs exit and general entry actions only; trigger-specific entry actions are skipped.
- Other:

Answer:

### Actions and ordering

#### 15. What actions receive

- (a) Each action kind has two overloads: one with no arguments, and one receiving a description of the transition in progress (source, destination, trigger). Actions registered for a trigger with a payload (`OnEntryFrom`, a transition action, an internal action) get the typed payload too. Recommended: the simple case stays simple, and entry or exit actions shared by several triggers can still tell which one ran them.
- (b) Every action always receives the transition description.
- (c) No-argument actions only (plus the typed payload where there is one).
- Other:

Answer:

#### 16. Transition actions (CORE-11)

- (a) A permit (fixed or dynamic) may carry one optional action that runs after the exit actions and before the new state is committed (DD-08 step 2). Recommended: it is the natural home for work that belongs to the move itself rather than to either state.
- (b) No transition actions. Exit, entry and trigger-specific entry actions are enough.
- Other:

Answer:

#### 17. Order of operations (DD-08)

- (a) Guards are evaluated first, before any action. If the trigger is permitted: (1) exit actions; (2) the transition action; (3) the new state is committed; (4) general entry actions; (5) trigger-specific entry actions. Several actions of one kind run in registration order. Recommended: the design backlog's proposal, and the order most libraries use.
- (b) As (a), but trigger-specific entry actions run before general entry actions.
- Other:

Answer:

#### 18. Machine-level transition callbacks (boundary item)

The design backlog lists "transition-completed callbacks" (CORE-11), and Stateless has a machine-level `OnTransitioned`.

- (a) None in this feature. Transition and transition-completed notifications arrive as streams with the observable surface, and `Fire`'s result tells the caller what happened. Recommended: one mechanism for "tell me about transitions", and no callback API to keep alongside the streams later.
- (b) Machine-level callbacks now (for example `OnTransitioned` after the commit and `OnTransitionCompleted` after the last entry action), kept when the streams arrive.
- Other:

Answer:

#### 19. The initial state's entry actions (CORE-12, boundary item)

- (a) They do not run when the machine is created: construction has no side effects. A consumer who needs the work done fires an explicit trigger. Activation of the current state is deferred to Snapshot persistence (DD-10). Recommended: the design backlog's proposal, and it behaves the same however the machine is created.
- (b) They run when the machine is created.
- (c) They run on an explicit call (for example `Activate()`) added in this feature.
- Other:

Answer:

### Payloads

#### 20. How a trigger declares and carries a payload (DD-02)

- (a) A typed trigger descriptor is declared once (for example `var pay = machine.SetTriggerParameters<PaymentReceipt>(OrderTrigger.Pay)`) and used everywhere: `Fire(pay, receipt)`, `PermitIf(pay, destination, receipt => …)`, `OnEntryFrom(pay, receipt => …)`. Recommended: the payload type is fixed in one place, and every guard and action gets it typed without casting (CORE-14). This is the Stateless model.
- (b) No declaration: generic overloads such as `Fire<TPayload>(trigger, payload)` and `OnEntryFrom<TPayload>(trigger, …)`. Less ceremony, but nothing ties a trigger to one payload type until it fires.
- (c) A wrapper value such as `TriggerWithParameters<TTrigger, TPayload>` built for each firing (the design backlog's sketch, DD-02). It also suits observable input later, but the payload type is not declared anywhere.
- Other:

Answer:

#### 21. How many payload values a trigger carries

- (a) Exactly one. A consumer who needs more uses a record or a tuple. Recommended: one overload per method instead of three, and records are idiomatic.
- (b) Up to three typed arguments, as Stateless offers.
- Other:

Answer:

#### 22. Payload mismatch (DD-11)

Under 20(a) this means firing a trigger that has a declared payload without one, or a trigger that has none with one. Under 20(b) or (c) it also means a payload of the wrong type.

- (a) Rejected with `ArgumentException` naming the trigger, the expected type and the supplied type, before any guard runs. Recommended: it is a caller mistake, not a machine outcome.
- (b) Treated as an unhandled trigger.
- Other:

Answer:

#### 23. Null payloads (CORE-E6)

- (a) A payload's nullability follows its declared type: a `string?` payload accepts null, a `string` payload rejects it with `ArgumentNullException`. Recommended: the compiler already shows the contract, and the machine enforces it.
- (b) A null payload is always rejected.
- (c) A null payload is always accepted.
- Other:

Answer:

### What `Fire` returns and how failures surface

#### 24. The shape of the result

- (a) An immutable `Transition<TState, TTrigger>` record class holding source, destination, trigger, kind and payload (`object?`, null when there is none) (CORE-15, DD-12). Recommended: one simple type, easy to log and compare. Cost: one allocation per firing.
- (b) The same data as a `readonly record struct`, which does not allocate. Needed if 40 asks for an allocation-free transition.
- Other:

Answer:

#### 25. Transition kinds (DD-11)

- (a) Only the kinds this feature can return: `Transitioned` (state changed), `Reentered`, `Internal`, `Blocked` and `Queued` (see 32). `Unhandled` is added with the `Observe` policy, the only time it can be returned rather than thrown (see 27). Recommended: no kind that cannot occur yet (`csharp.md` rule 40). Adding a value before the first stable release is allowed (`packaging.md` rule 9).
- (b) The full set from DD-11 now, including `Unhandled`.
- (c) As (a) or (b) with different names (give them under Other).
- Other:

Answer:

#### 26. A blocked trigger (no guard passed and no fallback)

- (a) Returned, not thrown, with kind `Blocked`, and the result lists the descriptions of the guards that failed (ES-3.3). Recommended: blocked is an expected outcome (DD-06), and the caller can explain it before the introspection and observable features exist.
- (b) Returned with kind `Blocked` but without the failed guards.
- (c) Thrown, as an unhandled trigger is.
- Other:

Answer:

#### 27. An unhandled trigger (no registration in the current state), and the error-policy switch (boundary item)

- (a) Always thrown in this feature: `Throw` is the only behaviour. The `Throw`/`Observe` switch and any unhandled-trigger handler are deferred to Async, cancellation and error policies (CORE-18, DD-13). Recommended: one behaviour now, and the switch arrives with the errors stream it publishes to.
- (b) The `Throw`/`Observe` switch now, with `Observe` returning an `Unhandled` result.
- (c) A configurable unhandled-trigger callback (as Stateless's `OnUnhandledTrigger`) in this feature.
- Other:

Answer:

#### 28. Which exception an unhandled trigger throws

- (a) `InvalidOperationException`, whose message names the current state and the trigger and says how to permit it. Recommended: a BCL type (`csharp.md` rule 37). The message is the explanation.
- (b) A library exception (for example `UnhandledTriggerException`) exposing `State` and `Trigger` as properties, so a caller can catch exactly this case. Rule 37 allows a custom type only for that need.
- Other:

Answer:

#### 29. When a guard or action throws (a fault)

- (a) The consumer's exception propagates out of `Fire` unchanged, not wrapped, so its type and stack trace are intact. Recommended: nothing hides the consumer's own error (`csharp.md` rule 38).
- (b) Wrapped in a library exception that names the state, trigger and the step that failed (guard, exit, transition, entry), with the original as the inner exception.
- Other:

Answer:

#### 30. State after a fault (DD-07, CORE-20, CORE-E10)

- (a) A guard, an exit action or the transition action throws → the state is unchanged. An entry action throws → the new state stays. In both cases the remaining actions of that firing are skipped, and actions that already ran are not undone. Recommended: the design backlog's proposal. It never reports a state the machine did not reach.
- (b) Any throw before the last entry action completes restores the source state.
- Other:

Answer:

#### 31. A timestamp on the result (DD-12, boundary item)

- (a) No timestamp in this feature. It arrives with the observable surface, together with the injected scheduler it must come from (`csharp.md` rule 35). Recommended: no scheduler option before anything else needs it.
- (b) An optional `IScheduler` constructor argument now, defaulting to `Scheduler.Default`, so every result carries a time.
- Other:

Answer:

### Reentrancy and threading

#### 32. Firing from inside an action (DD-09, CORE-19, CORE-E9, CORE-E12)

- (a) The trigger is queued behind the current firing, and the inner `Fire` returns at once with kind `Queued`. Queued triggers run in order after the current firing's last entry action. Processing is a loop, not recursion, so long chains cannot overflow the stack. Recommended: every transition finishes before the next starts, so actions never see a half-finished transition.
- (b) Firing from inside an action throws `InvalidOperationException`.
- (c) The trigger runs immediately, nested inside the current transition (Stateless's default). Simple, but ordering and the stack depend on nesting.
- Other:

Answer:

#### 33. A queued trigger that fails (only if 32 is (a))

- (a) The failure propagates out of the outermost `Fire` call, the one that started the chain, after the state is settled as in 30. Triggers still queued behind it are discarded. Recommended: the only caller still on the stack hears about it, and later triggers do not run against a state their sender did not expect.
- (b) The remaining queued triggers still run, and the first failure is rethrown at the end.
- Other:

Answer:

#### 34. Firing from inside a guard (CORE-E9)

- (a) Throws `InvalidOperationException`: a guard decides and has no side effects. Recommended: a guard that fires would change what it is deciding about.
- (b) Allowed, and queued as from an action (32).
- Other:

Answer:

#### 35. Calls from several threads at once (CORE-21)

- (a) Not supported in this feature. A `Fire` from another thread while one is in progress is detected and throws `InvalidOperationException` that points to queued mode (deferred). A nested `Fire` on the same thread is queued (32). Recommended: misuse fails loudly instead of corrupting state, at the cost of a cheap ownership check per firing.
- (b) Not supported, and documented only; nothing detects it.
- (c) Serialised with a lock, which makes the machine safe for concurrent callers now, ahead of queued mode.
- Other:

Answer:

### Validation and the configuration lifecycle

#### 36. Configuration errors (CORE-16, CORE-E4)

- (a) Each of these fails fast, naming the state and trigger: two unguarded registrations for one state and trigger; an unguarded registration alongside guarded ones (unless 9(b)); a permit to its own source (if 12 is (a)); an unconfigured fixed destination (if 11 is (b)); a payload trigger declared twice with different types (if 20 is (a)); and a null argument. Recommended: everything that can be checked without running consumer code. Two guards cannot be compared for being "identical" (CORE-E4), so registration order decides between them instead.
- (b) As (a), plus your additions under Other.
- Other:

Answer:

#### 37. When configuration is validated

- (a) Each configuration call checks what it can and throws at the call that made the mistake. Any check needing the whole configuration runs once, when configuration closes (the first `Fire` under 1(a), or building the definition under 1(b)). Recommended: the error points at the offending line wherever possible.
- (b) An explicit `Validate()` call, also run automatically at the first `Fire`.
- (c) Everything at the first `Fire` only.
- Other:

Answer:

#### 38. Configuration after the first trigger (CORE-17; under 1(a) only)

- (a) Closed: any configuration call after the first `Fire` throws `InvalidOperationException`. Recommended: behaviour cannot change while the machine runs, and the closing checks of 37 happen exactly once.
- (b) Open: configuration may change at any time.
- Other:

Answer:

#### 39. Disposal

- (a) The machine is not `IDisposable` in this feature: it owns no subscriptions, timers or streams. Disposal (DD-10) arrives with the observable surface. Recommended: nothing to dispose yet (`csharp.md` rule 40).
- (b) `IDisposable` now, with `Fire` after disposal throwing `ObjectDisposedException`, so the contract is fixed before streams arrive.
- Other:

Answer:

### Performance

#### 40. Benchmarks and allocation (ES-6.1, ES-6.4, boundary item)

`testing.md` rule 26 already says the first PRD that touches the transition engine creates the
BenchmarkDotNet project, so this feature creates it whatever the answer. The question is what it must
show.

- (a) The benchmark project with benchmarks for a simple transition, a guarded transition and a transition with a payload. No allocation or latency requirement; later hot-path changes compare against it (rule 26). Recommended: it creates the measuring stick without a gate nobody has argued for.
- (b) As (a), plus a requirement that a simple synchronous transition without actions allocates nothing in the steady state, checked by a test on every target (ES-6.1, ES-6.4). This also forces 24(b).
- (c) As (a), plus the allocation figures recorded in the PRD's verification evidence as information, not as a requirement.
- Other:

Answer:

### Testing

#### 41. Property-based tests (`testing.md` rule 4)

- (a) Not in this feature: example-based tests cover the behaviour. Recommended: the invariants here (the result's source is the previous state; a blocked trigger changes nothing) are easy to state as examples, and FsCheck would be a new dependency.
- (b) Adopt FsCheck now for invariants over random trigger sequences (for example "the state is only ever a configured destination or the initial state", "a blocked or unhandled trigger never changes the state").
- Other:

Answer:

### Samples and documentation

#### 42. Samples (`testing.md` rule 27)

- (a) One sample, an order lifecycle (UC-1) console app that uses permits, a guard, entry actions and a payload. It creates the samples area and the build-script step that runs it. Recommended: it gives the READMEs real code to quote (rule 27), and UC-1 exercises most of this feature.
- (b) None yet: the first sample waits for the observable surface, where the library's purpose shows.
- (c) Several: UC-1, plus UC-5 (reentry and internal transitions) and UC-7 (a wizard with a payload).
- Other:

Answer:

#### 43. README and documentation updates

- (a) The root README and the package readme gain a short getting-started example taken from the sample (if 42 ships one). Transition semantics (ordering, outcomes, faults) are documented in XML documentation on the types and members. Recommended: the docs consumers see in their editor, plus one example that is known to compile and run.
- (b) As (a), plus an explanation page under `docs/` describing the transition semantics in prose.
- (c) No README change until the observable surface.
- Other:

Answer:

### Exclusions

#### 44. Ignoring a trigger

Stateless has `Ignore(trigger)` and `IgnoreIf(...)`: a state accepts a trigger and does nothing.

- (a) Excluded: an internal transition with no action (13(a)) already does it. Recommended: one way to do one thing.
- (b) Deferred to a later feature.
- (c) An `Ignore` registration in this feature, returning its own kind.
- Other:

Answer:

#### 45. Anything else to exclude for good

Is there anything in this feature's area you want marked **excluded** (not planned at all) rather than
**deferred**? Candidates: Stateless-style "substate of" calls, which belong to Hierarchical states;
up to three typed payload arguments (if 21 is (a)); a machine-level unhandled-trigger callback (if 27 is
(a)).

- (a) Nothing excluded for now; everything not in scope is deferred to a named feature. Recommended: exclusions are easier to add than to retract.
- (b) Exclude the items listed under Other.
- Other:

Answer:

## Open Questions

<None yet.>
