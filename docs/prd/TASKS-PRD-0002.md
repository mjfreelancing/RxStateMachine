# TASKS — PRD-0002 Core transitions

> Temporary delivery plan. Merged into `main` once approved, so its history keeps the plan as approved;
> deleted when the PRD is Complete.

- PRD: `docs/prd/PRD-0002-core-transitions.md`
- Status: In Progress
- Started: 2026-12-21
- Progress: 42/52

## Settled for delivery

Choices the PRD left open, agreed before the plan was written:

- **Names.** The state configuration object is `StateConfiguration<TState, TTrigger>`; the kind enum is
  `TransitionKind`; the fallback registration is `PermitOtherwise`; a payload type is declared with
  `SetTriggerPayload<TPayload>(trigger)`, which returns a `TriggerWithPayload<TTrigger, TPayload>`.
- **Layout.** Samples are `samples/OrderLifecycle/OrderLifecycle.csproj`, `samples/ConnectionLifecycle/…`
  and `samples/SignupWizard/…`, targeting `net10.0` only. The benchmark project is
  `benchmarks/RxStateMachine.Benchmarks/`, targeting `net10.0` and `net11.0`, because the allocation
  history records every target (J2).
- **Benchmarks.** The benchmark stage follows the finished engine and records the first allocation-history
  entry. No before/after comparison is taken inside this PRD, because there is no earlier engine to
  compare with ([testing.md](../standards/testing.md) rule 26 applies from the next change to the engine).
- **Concurrent firing (H5).** Tested deterministically: an action blocks on a signal while a second
  thread fires. No stress test: H5 detects misuse and makes no concurrency guarantee, so
  [testing.md](../standards/testing.md) rule 25 does not apply.
- **Configuration errors (I2).** `ArgumentException` when the argument itself is wrong (a permit to its
  own source); `InvalidOperationException` when the call conflicts with earlier configuration (a
  duplicate registration, a payload type declared again with a different type).
- **Nulls in tests (L9).** A test that passes `null` where the API forbids it wraps the call in a scoped
  `#pragma warning disable/restore CS8625` with a brief comment saying why.
- **`Transition`.** A sealed record with get-only properties and an internal constructor: consumers read
  results but cannot construct them.
- **Transition actions (D2).** `Permit`, `PermitIf` and `PermitOtherwise` each accept one, and
  `PermitDynamic` in Stage 4; like entry and exit actions, each has an overload taking an `Action` and one
  taking an `Action<Transition<TState, TTrigger>>`.
- **RS0026 on guarded overloads.** `[CallerArgumentExpression]` needs the guard description to be an
  optional parameter, so each family of guarded overloads is wrapped in one scoped
  `#pragma warning disable/restore RS0026` with a comment saying why: the overloads differ by a required
  parameter and the only optional one is filled by the compiler, so calls stay unambiguous.
- **Guarded forms (B2).** `PermitReentryIf`, `InternalTransitionIf` and `PermitDynamicIf`, beside
  `PermitIf`.
- **Internal transition action (C1).** `InternalTransition` and `InternalTransitionIf` each have three
  forms: no action (the trigger is accepted and ignored), an `Action`, and an
  `Action<Transition<TState, TTrigger>>`.
- **A dynamic destination equal to the source.** Treated as reentry: exit and entry actions run, the entry
  actions for the trigger included, and the result's kind is `Reentered`.
- **When a dynamic destination is selected (D3).** Once, after the guards and only for the registration
  that applied, before the exit actions, so every action receives the selected destination; recorded in
  ADR-0003.
- **Payload nullability (E5).** A payload is never `null`: `TPayload` is `notnull` and a `null` payload
  throws `ArgumentNullException`. E5 and ADR-0006 were reworded, because at run time `string` and
  `string?` are the same type.
- **Typed actions (D1, C1).** Each payload-aware action has two forms: `Action<TPayload>` and
  `Action<TPayload, Transition<TState, TTrigger>>`.
- **Descriptor overloads (E3).** Overloads taking the descriptor accept only payload-typed delegates; a
  registration that ignores the payload names the plain trigger.
- **The descriptor.** `TriggerWithPayload<TTrigger, TPayload>` is a sealed record with a public `Trigger`
  and an internal constructor, so it comes only from `SetTriggerPayload`. A descriptor this machine has
  not declared with the same payload type throws `ArgumentException` when it is configured or fired.
- **When configuration closes (I3).** At the first call to `Fire` that passes its argument checks. A call
  rejected for its arguments (a null trigger, or a missing, mismatched or null payload) leaves it open; I3,
  ADR-0002 and the XML documentation say so.
- **Firing from a dynamic-destination function (H4).** Throws `InvalidOperationException`, as firing from a
  guard does; H4, L6 and ADR-0005 say so.
- **A trigger fired from an action (H1).** Its arguments are checked when the inner `Fire` is called, so an
  argument error throws inside the action; only valid calls are queued.
- **The outermost result (H1).** The outermost `Fire` returns the transition for its own trigger, not for the
  last queued one.
- **BenchmarkDotNet on .NET 11 (J1, J2).** The project uses 0.16.0-preview.2, because the latest stable
  release, 0.15.8, does not recognise the .NET 11 runtime and stops before running. It moves to the next
  stable release that does.
- **A dynamic destination of `null` (G4).** Throws `InvalidOperationException` before any action and leaves
  the state unchanged.

Every stage also updates `PublicAPI.Unshipped.txt`, the XML documentation of what it adds, and the
`[Unreleased]` section of `CHANGELOG.md`. Library types live in the root `RxStateMachine` namespace,
one per file, in `src/RxStateMachine/`; tests mirror them in `tests/RxStateMachine.Tests/`.

## Try-it checkpoints

| After   | What can be tried, and how |
| ------- | -------------------------- |
| Stage 1 | Step through `StateMachineFixture` in the debugger: create a machine, permit a trigger, fire it and read the `Transition`; fire an unconfigured trigger and read the message |
| Stage 2 | The same fixture: guarded permits, a blocked result listing the failed guards by their source text, the fallback |
| Stage 3 | Tests that record the order in which exit, transition and entry actions run, and the state left after each one throws |
| Stage 4 | Tests for reentry, internal transitions (including one with no action that ignores a trigger) and dynamic destinations |
| Stage 5 | Tests firing triggers with typed payloads, and the payload mismatch messages |
| Stage 6 | Tests for triggers fired from actions (`Queued`) and a chain of thousands of them; the API is complete, so a scratch console app can use everything |
| Stage 7 | `dotnet run -c Release --project benchmarks/RxStateMachine.Benchmarks` and `docs/allocation-history.md` |
| Stage 8 | `dotnet run --project samples/OrderLifecycle` (and the other two), or `pwsh ./build.ps1`, which now runs them |
| Stage 9 | The explanation page, the README getting-started example, and the Manual Test Plan |

## Stage 1 — A machine with fixed permits

- Goal: create a machine, configure fixed permits and fire them, with `Transition` results, the unhandled
  failure, argument and configuration checks, and configuration closing at the first trigger.
- Requirements: A1–A6, B1, F1, F2 (`Transitioned`), F5, G1, I1, I2 (two unguarded registrations, a
  permit to its own source, null arguments), I3; L1, L9, L10.
- Touches: `src/RxStateMachine/` (`StateMachine.cs`, `StateConfiguration.cs`, `Transition.cs`,
  `TransitionKind.cs`, internal registration types), `PublicAPI.Unshipped.txt`, `CHANGELOG.md`;
  `tests/RxStateMachine.Tests/StateMachineFixture.cs`, `StateConfigurationFixture.cs`.
- Validation: `dotnet test RxStateMachine.slnx --filter "FullyQualifiedName~StateMachineFixture|FullyQualifiedName~StateConfigurationFixture"`
- Progress: 4/4 complete
- Notes: `TransitionKind` gains only `Transitioned` here; each later stage adds the members it needs.
  A2's "creating runs no entry action" can only be tested once entry actions exist, so it moved to 3.1.
  All 26 tests started red (25 on the stubs' `NotImplementedException`, the null initial-state check on
  the wrong exception) and are green on both targets.

- [x] 1.1 **Tests (red)** — construction (initial state, no side effects, null state), `State`, `Configure` (null, configuring a state twice adds to it), `Fire` on a permit (source, destination, trigger, kind, null payload, empty failed guards), equality with enum, string, integer, record and class states, an unconfigured state and an unregistered trigger (message names the state and trigger and says how to permit it), configuration errors at the call that made them, configuration after the first `Fire`
- [x] 1.2 **Green** — the public types and members above, with their XML documentation (equality and mutation warnings on the type, per A4), and the internal registration store
- [x] 1.3 Public API file and `CHANGELOG.md` updated
- [x] 1.4 Run the targeted tests and format the changed files

## Stage 2 — Guards, descriptions, blocked results and the fallback

- Goal: guarded permits evaluated in registration order, blocked results listing failed guards, the
  fallback, and guard faults.
- Requirements: B2 (permits), B3, B4, B5, F2 (`Blocked`), F3 (`Blocked`), F4, G2 (guards), G3 (guards),
  I2 (an unguarded registration beside guarded ones), L2, L3, L11.
- Touches: `StateConfiguration.cs`, `StateMachine.cs`, `TransitionKind.cs`, the internal guard type; the
  same fixtures.
- Validation: as Stage 1.
- Progress: 4/4 complete
- Notes: guard evaluation lives in one place from the start, as the C# rules require, so later stages
  reuse it for every kind of registration (`TriggerRegistrations.FindApplicableRegistrationOrDefault`).
  A guard description passed explicitly as `null`, empty or white space is rejected as an argument error.
  A fallback with no guarded registrations beside it applies unconditionally. The duplicate-permit
  message from Stage 1 now names the fallback. The 36 new tests and the reworded Stage 1 test started red
  (22 on `NotImplementedException`, 15 on the wrong exception or message); all 64 are green on both
  targets, with 100% line and branch coverage of the library.

- [x] 2.1 **Tests (red)** — `PermitIf` passing and failing; first passing guard wins and later guards are not evaluated; blocked result with destination equal to source and every failed guard in evaluation order; default description is the guard's source text, a written one replaces it; `PermitOtherwise` used only when no guard passes; a throwing guard propagates unchanged, leaves the state and skips later guards and the fallback; an unguarded permit beside guarded ones is a configuration error; null guard
- [x] 2.2 **Green** — `PermitIf` with an optional description captured by `[CallerArgumentExpression]`, `PermitOtherwise`, ordered evaluation, the `Blocked` kind
- [x] 2.3 Public API file and `CHANGELOG.md` updated
- [x] 2.4 Run the targeted tests and format the changed files

## Stage 3 — Actions and the order of operations

- Goal: entry, exit, trigger-specific entry and transition actions, run in the fixed order, with the state
  after a fault.
- Requirements: D1, D2 (fixed permits), D3, G2 (actions), G3 (actions).
- Touches: `StateConfiguration.cs`, `StateMachine.cs`, internal action types; the same fixtures.
- Validation: as Stage 1.
- Progress: 4/4 complete
- Notes: every action receives the same `Transition` instance that `Fire` returns, so a firing still
  allocates one result. The internal registration types gained the trigger type parameter to hold the
  transition action. The 36 new tests started red (20 on `NotImplementedException`, 16 on the wrong
  exception). Two more tests, for the `Action<Transition>` overloads of `PermitIf` and `PermitOtherwise`,
  were added after the implementation because coverage showed those paths unexercised; they started green.
  All 102 tests are green on both targets, with 100% line and branch coverage of the library.

- [x] 3.1 **Tests (red)** — creating a machine runs no entry action of its initial state; `OnEntry`, `OnExit`, `OnEntryFrom`, each with and without the `Transition` argument (which carries an empty failed-guard list); the transition action on `Permit` and `PermitIf`; the full order (exit, transition action, commit, entry, trigger-specific entry), several of one kind in registration order; an exit or transition action that throws leaves the source and skips the rest; an entry action that throws keeps the destination and skips the rest; nothing that ran is undone; null actions
- [x] 3.2 **Green** — the action overloads and the ordered firing pipeline around the commit
- [x] 3.3 Public API file and `CHANGELOG.md` updated
- [x] 3.4 Run the targeted tests and format the changed files

## Stage 4 — Reentry, internal transitions and dynamic destinations

- Goal: the remaining registration kinds, each guardable and taking part in the one ordered guard list.
- Requirements: B2 (all registrations), B6 (without payload), C1 (without payload), C2, D2 (dynamic
  permits), D3 (selecting a dynamic destination), F2 (`Reentered`, `Internal`), F3 (`Internal`), G3
  (dynamic-destination functions), G4, L4, L5.
- Touches: `StateConfiguration.cs`, `StateMachine.cs`, `TransitionKind.cs`; the same fixtures.
- Validation: as Stage 1.
- Progress: 4/4 complete
- Notes: a registration now holds a function from the source to the destination and an internal flag, so
  fixed, reentry and dynamic registrations share one firing path; a destination equal to the source gives
  `Reentered`. The dynamic-destination function is called after the guards and before the exit actions,
  so every action receives the selected state. The 66 new tests started red (34 on
  `NotImplementedException`, 32 on the wrong exception). After review, the selection point and a `null`
  destination (G4) were settled: two tests pinning the selection point started green, and two for a `null`
  destination started red on the dictionary's `ArgumentNullException`. All 172 tests are green on both
  targets, with 100% line and branch coverage of the library.

- [x] 4.1 **Tests (red)** — `PermitReentry` runs exit then entry, trigger-specific entry included, kind `Reentered`; `InternalTransition` runs its action without exit or entry, kind `Internal`, destination equals source; one with no action accepts the trigger and changes nothing; `PermitDynamic` reaches the function's state, including an unconfigured one; a throwing dynamic-destination function leaves the source; guarded forms of all three; a guarded reentry beside a guarded permit, first passing guard wins; configuration errors and null arguments for each
- [x] 4.2 **Green** — `PermitReentry`, `InternalTransition`, `PermitDynamic` and their guarded forms, using the guard evaluation from Stage 2
- [x] 4.3 Public API file and `CHANGELOG.md` updated
- [x] 4.4 Run the targeted tests and format the changed files

## Stage 5 — Payloads

- Goal: a trigger's payload type declared once, and typed payloads for firing, guards, actions and
  dynamic destinations.
- Requirements: B2 (`Func<TPayload, bool>`), B6, C1 (payload), D1 (typed actions), E1–E5, F1 (payload),
  I2 (a payload type declared twice with different types).
- Touches: `StateMachine.cs`, `StateConfiguration.cs`, new `TriggerWithPayload.cs`; the same fixtures and
  `TriggerWithPayloadFixture.cs` if the descriptor has behaviour of its own.
- Validation: as Stage 1, plus `TriggerWithPayloadFixture` if created.
- Progress: 4/4 complete
- Notes: guards and destination functions receive the payload internally as an `object`; each typed
  overload casts it back, which cannot fail because a typed registration needs the machine to declare that
  payload type and a declared trigger cannot be fired without one. `PermitReentryIf` gained a second
  overload with an optional parameter, so it now has its own RS0026 pragma like the other guarded groups.
  The payload checks run before configuration closes, so a rejected firing does not close it (settled as I3
  above, with three tests that started green).
  `TriggerWithPayloadFixture` was not created: the descriptor has no behaviour of its own beyond record
  equality, which `StateMachineFixture` covers. The 85 new tests started red (82 on
  `NotImplementedException`, 3 on the wrong exception). All 257 tests are green on both targets, with 100%
  line and branch coverage of the library.

- [x] 5.1 **Tests (red)** — `SetTriggerPayload` returns a descriptor; declaring the same type twice returns an equivalent descriptor, a different type is a configuration error, declaring after the first `Fire` throws; `Fire(descriptor, payload)` passes the payload to guards, the transition action, entry actions, trigger-specific entry actions, internal actions and dynamic destinations, and into the result; a plain registration on a declared trigger still works; a declared trigger fired without a payload and an undeclared one fired with a payload throw `ArgumentException` naming the trigger and both types, before any guard and without changing state; a `null` payload throws `ArgumentNullException`; a descriptor this machine has not declared with the same payload type throws `ArgumentException` when configured or fired
- [x] 5.2 **Green** — `SetTriggerPayload`, `TriggerWithPayload<TTrigger, TPayload>`, the typed overloads and the payload checks
- [x] 5.3 Public API file and `CHANGELOG.md` updated
- [x] 5.4 Run the targeted tests and format the changed files

## Stage 6 — Run to completion and threading

- Goal: triggers fired from actions are queued and run in a loop; firing from a guard and overlapping
  calls from another thread are rejected.
- Requirements: F2 (`Queued`), F3 (`Queued`), H1–H5; L6, L7, L8.
- Touches: `StateMachine.cs`, `TransitionKind.cs`; `StateMachineFixture.cs`.
- Validation: as Stage 1.
- Progress: 4/4 complete
- Notes: H5 is tested with an action that blocks on a signal while a second thread fires; no stress test.
  The type's XML documentation states that the machine is not thread-safe. Firing from a
  dynamic-destination function throws, as from a guard (settled above). The firing thread claims the
  machine with `Interlocked.CompareExchange`, so two calls that start at once cannot both run. A flag set
  while guards and destination functions run tells a call from them apart from one from an action; each of
  the two methods that set it clears it in its own `finally`. Of the 17 new tests, 9 started red (on the
  wrong exception or ordering) and 8 started green, because nested firing happened to give the same result
  in those cases; the long-chain test was left out of the red run, because nested firing overflows the stack
  and stops the test host. A later test, that an action can still queue a trigger after a guard threw,
  started green. All 279 tests are green on both targets, with 100% line and branch coverage of the library.

- [x] 6.1 **Tests (red)** — a trigger fired from an entry, exit or transition action returns `Queued` with destination equal to source, and runs after the last entry action, before the outermost `Fire` returns, in firing order; a chain of many thousands of triggers fired from entry actions completes; a queued trigger that is unhandled or faults throws from the outermost `Fire`, with the state settled and the rest of the queue discarded; firing from a guard throws `InvalidOperationException`; an overlapping `Fire` from another thread throws `InvalidOperationException`, and non-overlapping calls from different threads are allowed
- [x] 6.2 **Green** — the queue and the processing loop, the in-guard check and the overlapping-call check
- [x] 6.3 Public API file and `CHANGELOG.md` updated
- [x] 6.4 Run the targeted tests and format the changed files

## Stage 7 — Benchmarks and the allocation history

- Goal: the benchmark project and the first allocation-history entry.
- Requirements: J1, J2.
- Touches: `benchmarks/RxStateMachine.Benchmarks/` (new), `RxStateMachine.slnx`, `Directory.Packages.props`
  (BenchmarkDotNet), `.editorconfig` (the benchmark section, [build.md](../standards/build.md) rule 13),
  `docs/allocation-history.md` (new), `docs/standards/testing.md` rule 26, `docs/README.md`, `README.md`
  (repository layout).
- Validation: `pwsh ./build.ps1` (the project builds on both targets; benchmarks are not run by the build);
  `dotnet run -c Release --project benchmarks/RxStateMachine.Benchmarks --framework <each target>`.
- Progress: 5/5 complete
- Notes: no tests; the benchmarks are infrastructure. If engine code changes after this stage, the entry is
  re-run before close-out. BenchmarkDotNet 0.15.8 stopped on .NET 11 with an unrecognised runtime, so the
  project uses 0.16.0-preview.2 (settled above); both targets were then run with it and the default job.
  Allocated bytes were the same on both runtimes: 48 B for a simple or guarded transition, 72 B with an
  `int` payload, which is boxed.

- [x] 7.1 **Project** — the benchmark project with benchmarks for a simple transition, a guarded transition and a transition with a payload, reporting allocated bytes; added to the solution, its package version and its `.editorconfig` section
- [x] 7.2 **Run** — run on `net10.0` and `net11.0`, and write `docs/allocation-history.md`: newest first, a dated section saying what changed, a table of allocated bytes per benchmark with one column per runtime
- [x] 7.3 **Rule 26** — add the allocation history to [testing.md](../standards/testing.md) rule 26: an entry at the end of each PRD that touches a hot path, kept for reference, never a baseline or a gate
- [x] 7.4 **Maps** — `docs/README.md` row for the allocation history; the repository layout in `README.md`
- [x] 7.5 Run `pwsh ./build.ps1` and format the changed files

## Stage 8 — Samples

- Goal: the three samples, run by the build script, with their index.
- Requirements: K1, K2.
- Touches: `samples/OrderLifecycle/`, `samples/ConnectionLifecycle/`, `samples/SignupWizard/` (new),
  `samples/README.md` (new), `RxStateMachine.slnx`, `.editorconfig` (the samples section), `build.ps1` (the
  samples step, [build.md](../standards/build.md) rule 1 step 6), `docs/standards/testing.md` rule 27,
  `docs/README.md`, `README.md` (repository layout).
- Validation: `pwsh ./build.ps1`, which builds and runs every sample.
- Progress: 7/7 complete
- Notes: every behaviour a sample shows is already covered by Stages 1–6, so no new tests. The
  three samples run in the build and exit 0; the CI workflow's header lists the samples step.

- [x] 8.1 **OrderLifecycle** — permits, a described guard, a blocked result, the fallback, entry and exit actions, a payload; exits 0 when it worked
- [x] 8.2 **ConnectionLifecycle** — reentry, internal transitions including one that ignores a trigger, a dynamic destination, a trigger fired from an action and its `Queued` result
- [x] 8.3 **SignupWizard** — a payload per step, trigger-specific entry actions, transition actions, guards between steps
- [x] 8.4 **Build step** — the samples step in `build.ps1`, between the documentation check and pack, failing the run on a non-zero exit; the script's help text updated
- [x] 8.5 **Index and rule 27** — `samples/README.md` (what each sample does, what it demonstrates, how to run it); [testing.md](../standards/testing.md) rule 27 gains the index
- [x] 8.6 **Maps** — `docs/README.md` row for the samples area; the repository layout in `README.md`
- [x] 8.7 Run `pwsh ./build.ps1` and format the changed files

## Stage 9 — Documentation

- Goal: the explanation page, the getting-started examples, and a semantic review of the XML
  documentation.
- Requirements: K3, K4, K5.
- Touches: `docs/explanation/transitions.md` (new), `docs/README.md`, `README.md`,
  `src/RxStateMachine/README.md`, XML documentation in `src/RxStateMachine/`,
  `.github/skills/prd-discovery/SKILL.md`, `CHANGELOG.md`, `.github/scripts/docs-check/` (the
  readme-example check), `docs/standards/testing.md` rule 27, `docs/design-backlog.md` (OBS-19).
- Validation: `pwsh ./build.ps1` (docs-check included).
- Progress: 6/6 complete
- Notes: the root README's illustrative quick look is replaced by the getting-started example, because
  testing.md rule 27 forbids README code not taken from a sample; the observable example returns with the
  observable surface (design backlog, OBS-19). docs-check now fails when a C# example in either readme is
  not found line for line in a sample (blank lines and whole-line comments ignored), with eight Pester
  tests; testing.md rule 27 and the docs-check README say so. Both readmes' status text now says core
  transitions are available. The XML review corrected two statements: when configuration closes, and the
  state after a queued trigger fails.

- [x] 9.1 **Explanation page** — a short primer (states, triggers, guards, actions, kinds of transition), then this library's order of operations, outcomes versus failures, the state after a fault, triggers fired from actions, and ignoring a trigger with an internal transition with no action; Mermaid sequence diagrams of the calls in each scenario (a permitted transition, a blocked trigger and the fallback, a fault before and after the commit, reentry, an internal transition, a dynamic destination, a trigger fired from an action), because the order is hard to follow from text alone
- [x] 9.2 **Getting started** — an example taken from a sample in the root README (replacing the illustrative one where it shows this feature) and in the package readme; the root README links the explanation page, the package readme links it by absolute URL
- [x] 9.3 **XML documentation review** — the public types and members state the order of operations, what each kind means, what throws, and that an internal transition with no action ignores a trigger
- [x] 9.4 **Maps and skill** — `docs/README.md` notes `docs/explanation/`; the `prd-discovery` skill's ROUND 1 list asks whether a feature extends an existing sample or adds a new one, favouring small isolated samples
- [x] 9.5 **Changelog** — read the `[Unreleased]` entries through as a whole
- [x] 9.6 Run `pwsh ./build.ps1` and format the changed files

## Completion

- [ ] C.1 Cross-reference every PRD requirement and edge case and record where each is met
- [ ] C.2 Full build of every target framework with warnings cleared in touched code
- [ ] C.3 Full test suite on every target framework
- [ ] C.4 Every agreed quality gate in `AGENTS.md`
- [ ] C.5 Coverage of every new or changed line and branch
- [ ] C.6 Decisions taken in delivery: ADR raised, or the reason none is needed
- [ ] C.7 Manual test plan, or record `Not required` and name the automated coverage
- [ ] C.8 PRD bookkeeping: requirement table, verification evidence, `Complete`, index row
- [ ] C.9 Flip the PRD's ADRs to `accepted`, amend the documents it made wrong, run `docs-check -Update`
- [ ] C.10 Offer the README update, then delete this file

## Deferred / follow-up

- None yet.
