# TASKS — PRD-0005 Async and cancellation

> Temporary delivery plan. Merged into `main` once approved, so its history keeps the plan as approved;
> deleted when the PRD is Complete.

- PRD: `docs/prd/PRD-0005-async-and-cancellation.md`
- Status: In Progress
- Started: 2027-01-01
- Progress: 53/69

## Settled for delivery

The PRD leaves these to delivery. They are agreed when this plan is approved.

- **P1. Names and overloads.** `PermitReentryIfAsync`, `InternalTransitionIfAsync` and the rest follow the synchronous name
  plus `Async`. A probe generated all 98 overloads and called each in two lambda styles, 196 calls in all. The compiler chose
  the right one every time.

  | Method | Overloads | Method | Overloads |
  | ------ | --------: | ------ | --------: |
  | `OnEntryAsync` | 2 | `InternalTransitionAsync` | 4 |
  | `OnEntryFromAsync` | 4 | `PermitReentryIfAsync` | 2 |
  | `OnExitAsync` | 2 | `InternalTransitionIfAsync` | 14 |
  | `PermitAsync` | 4 | `PermitDynamicAsync` | 14 |
  | `PermitOtherwiseAsync` | 4 | `PermitDynamicIfAsync` | 34 |
  | `PermitIfAsync` | 14 | | |

  One exception, harmless and documented: an action that only throws, such as `_ => throw ...`, counts as async where both
  kinds fit. That happens only beside an async guard or destination function, where `Fire` is refused already.
- **P2. `Fire` keeps its own path through the engine; `FireAsync` gets a second one.** This departs from
  [csharp.md](../standards/csharp.md) rule 40, which wants logic that decides the engine's behaviour in one place. A trial of
  the alternative, `Fire` running the async path, showed that a value an action puts in an `AsyncLocal`, such as the current
  `Activity`, would be lost when `Fire` returns. Today it is kept. So:
  - what decides an outcome is shared: which registration applies, the results and the error messages;
  - only the sequence of steps exists twice;
  - the rules of order, faults and queueing are tested through both, by the same theories, so that they cannot drift apart.
- **P3. Tests for the async members** go in `StateMachineFixture.Async.cs`, a second file of the same fixture class, made
  `partial`, because `StateMachineFixture.cs` already has 6,600 lines. Test names and filters stay as they are.
- **P4. A stress test for triggers fired by work that was not awaited** (E4), because
  [testing.md](../standards/testing.md) rule 25 asks for one with every concurrency guarantee. In the default test run: one
  `FireAsync` whose action starts four workers, which queue 10,000 triggers between them while the action queues its own. It
  is seeded, and asserts that no trigger is lost or run twice and that no two run at once.
- **P5. Recognising an `async` lambda fails open.** It reads an attribute the compiler adds. A probe found it in ordinary and
  trimmed builds. Native AOT could not be checked, because this computer has no C++ linker. If the attribute is missing
  there, the lambda is accepted as it is today, and nothing throws by mistake. 9.5 checks it, if a linker is available.
- **P6. Sample names**: DocumentSaving, TransferCancellation, StockCheck and PrintQueue, as the PRD suggests.

## Design notes

Internal, from the PRD and a reading of the engine; review can change them.

- **Who holds the machine** is recorded as now, by thread, for `Fire` and synchronous queries. An async firing or query
  records an object instead, and puts the same object in an `AsyncLocal`. A call is from inside when the two match. Work left
  over from an earlier firing carries an object that no longer matches, so it counts as outside.
- **The queue needs a lock**, because work that was not awaited can use it beside the action. Holding it must not add
  allocations to `Fire`.
- **The marker that guards are deciding** stays set across an `await`, and is read by calls from inside only.
- **A delegate is stored as either synchronous or async**, in the guard, the action and the registration. Whether a trigger
  has async guards or destination functions is worked out as it is configured, so that `Fire` checks a flag.
- **Checking the actions before any runs** (D1) needs the chosen registration and the destination, and no consumer code.
- **Awaits use `ConfigureAwait(false)`.** Actions after one that waited therefore run on the thread where it resumed.
- **The pragma for RS0026** in `StateConfiguration.cs` has to cover the new overloads too, for the reason given there.
- **`StateConfiguration.cs` has 2,457 lines**, mostly XML documentation. The async methods go in a second file of the class,
  `StateConfiguration.Async.cs`, and `StateMachine.Async.cs` holds the async path.
- **Folders.** After Stage 1 the library was grouped into folders ([csharp.md](../standards/csharp.md) rule 4), and the test
  folders mirror them. The stages below name files without their folder.

Every stage that changes the library also updates `PublicAPI.Unshipped.txt`, the XML documentation of what it adds
(short: [csharp.md](../standards/csharp.md) rule 39) and the `[Unreleased]` section of `CHANGELOG.md`. Tests that need a
firing to wait hold it open with a signal, never a delay. Test classes named below are nested in `StateMachineFixture`
unless another fixture is named.

## Try-it checkpoints

| After    | What can be tried, and how |
| -------- | -------------------------- |
| Stage 1  | A scratch console app: `await machine.FireAsync(...)` on any machine, and compare it with `Fire` |
| Stage 2  | The same app with `OnEntryAsync`: the first real async work. Then call `Fire` and read the message |
| Stage 3  | Fire from an action after an `await`, and call the machine from outside while it waits |
| Stage 4  | An async transition action, and an internal transition that waits |
| Stage 5  | An async guard; then `Fire`, `EvaluateTriggers` and subscribing to `TriggerEvaluations` |
| Stage 6  | An async destination function; every configuration method now exists |
| Stage 7  | Cancel a token during an exit action and during an entry action, and compare `State` |
| Stage 8  | `await machine.EvaluateTriggersAsync()` on a machine with an async guard |
| Stage 9  | `OnEntry(async () => ...)`, and read the message; print `IsAsync` from `GetDefinition()`. The API is complete |
| Stage 10 | `dotnet run -c Release --project benchmarks/RxStateMachine.Benchmarks --framework net10.0 -- --filter *` and `docs/allocation-history.md` |
| Stage 11 | `dotnet run --project samples/DocumentSaving`, and the same for the other three |
| Stage 12 | Read `docs/explanation/async.md` |
| Stage 13 | The corrected pages, both readmes and IntelliSense; then the Manual Test Plan |

## Stage 1 — FireAsync on a machine without async work

- Goal: a caller can await a firing and gets what `Fire` would return.
- Requirements: C1–C3, E1 for actions that do not wait, G1, G5; B1 and B3 for synchronous work.
- Touches: `src/RxStateMachine/` (`StateMachine.cs`, new `StateMachine.Async.cs`, `TriggerRegistrations.cs`);
  `StateMachineFixture.cs`, new `StateMachineFixture.Async.cs`.
- Validation: `dotnet test RxStateMachine.slnx --filter "FullyQualifiedName~StateMachineFixture"`
- Progress: 6/6 complete
- Notes: 1.1 comes first because the before/after comparison ([testing.md](../standards/testing.md) rule 26) needs the old
  engine on the same machine.

  Baseline from 1.1, .NET 10.0.16 and 11.0.1 on the same machine, time and allocated bytes for one operation:

  | Benchmark | .NET 10.0 | | .NET 11.0 | |
  | --------- | --------: | --: | --------: | --: |
  | SimpleTransition | 34.98 ns | 48 B | 35.29 ns | 48 B |
  | GuardedTransition | 38.58 ns | 48 B | 37.74 ns | 48 B |
  | TransitionWithPayload | 40.48 ns | 72 B | 39.49 ns | 72 B |
  | TransitionWithStatesSubscriber | 35.75 ns | 48 B | 35.67 ns | 48 B |
  | TransitionWithSubscriberToEachStream | 41.79 ns | 48 B | 42.99 ns | 48 B |
  | EvaluateTriggers | 74.36 ns | 312 B | 70.25 ns | 304 B |
  | TransitionWithTriggerEvaluationsSubscriber | 123.17 ns | 360 B | 128.25 ns | 352 B |

  After 1.4, `Fire` allocates the same. Moving its decisions into shared methods first made a simple transition about a third
  slower, because the JIT then inlined `RunTrigger` into its callers; an attribute on `RunTrigger` prevents that. Old and new
  are now within the noise of a busy computer, a few nanoseconds apart at most in most runs. 10.2 compares them properly, and
  both versions should be run then, one after the other, because this computer gave the old engine 35 ns and later 42 ns.

  `ConfiguredAction.cs` and a new `StateConfiguration.Async.cs` changed in this stage too, because the second path runs the
  actions through them. `TriggerRegistrations.cs` did not need to.

- [x] 1.1 **Baseline** — run the existing benchmarks on both targets before any engine change, and record the results in this stage's notes
- [x] 1.2 **Shared theories** — the rules of order, faults, blocked and unhandled triggers and queueing, each run through `Fire` (**already green**) and `FireAsync` (**red**)
- [x] 1.3 **Tests (red)** — `FireAsync`: the task is already complete when nothing waits; mistakes in the call throw at the call and leave configuration open; a token already cancelled gives a cancelled task, runs nothing and leaves configuration open; cancelling after the call has ended affects no later one; `Fire` and `FireAsync` from an action both return `Queued`; a queued trigger that fails makes the task fail
- [x] 1.4 **Green** — both `FireAsync` methods, the second path, and the decisions it shares with `Fire`
- [x] 1.5 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 1.6 Run the targeted tests and format the changed files

## Stage 2 — Async entry and exit actions

- Goal: an action can wait, the firing waits for it, and `Fire` refuses it cleanly.
- Requirements: A1, A4 and A6 for these methods, B1, B3, B4, D1 and D2 for actions, J1; M3–M6, M10, M11.
- Touches: `StateMachine.cs`, `StateMachine.Async.cs`, `StateConfiguration.cs`, new `StateConfiguration.Async.cs`,
  `ConfiguredAction.cs`; both fixtures, new `StateConfigurationFixture.Async.cs`.
- Validation: `dotnet test RxStateMachine.slnx`
- Progress: 6/6 complete
- Notes: 8 overloads. The check in `Fire` adds 1 to 3 ns to a transition of about 37 ns, and allocates nothing, measured against
  the commit before this stage on both targets. It reads two flags; looking the trigger up every time cost 6 ns.

- [x] 2.1 **Tests (red)** — `StateConfigurationFixture`, for each method: `null` arguments, a blank description, the source text by default, and the closing rule
- [x] 2.2 **Tests (red)** — running: what each delegate receives; synchronous and async actions mixed, in registration order, each finished before the next starts; an exception before and after an `await`; `null` instead of a task; an `OperationCanceledException` the caller did not cause
- [x] 2.3 **Tests (red)** — `Fire`: refused before any action for an async exit or entry action, one that never waits included, with the state unchanged and the whole message asserted; not refused for an entry action limited to another trigger, or async work elsewhere; configuration has closed. Notifications keep their order after a wait, and a synchronization context is not captured
- [x] 2.4 **Green** — the methods, the stored delegate and the check before the first action
- [x] 2.5 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 2.6 Run the whole suite and format the changed files

## Stage 3 — Inside and outside a firing that waits

- Goal: run to completion holds on any thread, and everything else is refused while a firing waits.
- Requirements: D3, E1–E4, F1; M8, M12, M13.
- Touches: `StateMachine.cs`, `StateMachine.Async.cs`; `StateMachineFixture.Async.cs`.
- Validation: as Stage 1, on both targets.
- Progress: 6/6 complete
- Notes: queries join these tests in Stage 8.

- [x] 3.1 **Tests (red)** — from inside: `Fire` and `FireAsync` after an `await` on another thread return `Queued`; a subscriber and a source that emits there are queued; a queued trigger may need async work, whoever queued it; during `Fire`, one that needs it fails the outermost call, with its own move done
- [x] 3.2 **Tests (red)** — from outside while a firing waits: one test for each row of the table in F1, on another thread and on the thread that started the firing; disposing from outside and from the action itself
- [x] 3.3 **Tests (red)** — work that was not awaited: queued while the firing runs, an ordinary call after it has ended; the stress test of P4
- [x] 3.4 **Green** — the identity that flows, and the lock on the queue
- [x] 3.5 XML documentation and `CHANGELOG.md` updated
- [x] 3.6 Run the targeted tests on both targets, the stress test 20 times, and format the changed files

## Stage 4 — Async transition and internal actions

- Goal: the action of a permit or an internal transition can wait.
- Requirements: A1, A4, A6, B1, B3, D1 and D2 for these actions.
- Touches: `StateConfiguration.Async.cs`, `StateMachine.Async.cs`; both async fixtures.
- Validation: `dotnet test RxStateMachine.slnx`
- Progress: 4/4 complete
- Notes: 16 overloads: `PermitAsync`, `PermitOtherwiseAsync`, `InternalTransitionAsync`, and `PermitDynamicAsync` with a
  synchronous destination function.

- [x] 4.1 **Tests (red)** — configuration, for each overload, as in 2.1; each action awaited at its place in the order, with the state unchanged until the commit; faults; `Fire` refused for each, with a dynamic destination selected first
- [x] 4.2 **Green** — the overloads
- [x] 4.3 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 4.4 Run the whole suite and format the changed files

## Stage 5 — Async guards

- Goal: a guard can wait, and every synchronous member that would need it says so.
- Requirements: A1, A3, A4, A6, B1, B4, B5, D1 and D2 for guards, D4–D6, E4 for guards; M1, M2.
- Touches: `TransitionGuard.cs`, `TriggerRegistrations.cs`, `StateConfiguration.Async.cs`, `StateMachine.cs`,
  `StateMachine.Async.cs`; both fixtures.
- Validation: `dotnet test RxStateMachine.slnx`
- Progress: 6/6 complete
- Notes: 30 overloads: `PermitIfAsync`, `PermitReentryIfAsync` and `InternalTransitionIfAsync`.

- [x] 5.1 **Tests (red)** — configuration, for each overload, as in 2.1, and that each mixture stores each part as the right kind; guard and action descriptions given together are not swapped
- [x] 5.2 **Tests (red)** — running: one at a time in registration order, stopping at the first that passes, so that a later async one does not run; all failing gives `Blocked` and notifies it; firing from a guard throws before and after an `await`, and from work not awaited while a guard runs; a fault; `null` instead of a task
- [x] 5.3 **Tests (red)** — refusals: `Fire` and `EvaluateTrigger` before any guard runs, even when an earlier guard would pass; `EvaluateTriggers` when any trigger in the state has one, and not for async actions; a trigger from a source, seen on `Errors`; subscribing to `TriggerEvaluations` with an async guard in any state, and configuring one while it has a subscriber, which adds nothing
- [x] 5.4 **Green** — the overloads, guard evaluation on both paths, and the refusals
- [x] 5.5 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 5.6 Run the whole suite and format the changed files

## Stage 6 — Async destination functions

- Goal: the machine can look a destination up, and only when a guard has let the trigger through.
- Requirements: A2, A3, A4, A6, B2, B4, B5, D1 for destination functions, D5.
- Touches: `TriggerRegistration.cs`, `TriggerRegistrations.cs`, `StateConfiguration.Async.cs`, both engine files; both fixtures.
- Validation: `dotnet test RxStateMachine.slnx`
- Progress: 5/5 complete
- Notes: 44 overloads: the other 10 of `PermitDynamicAsync`, and all 34 of `PermitDynamicIfAsync`. The 196 calls are in a third
  file of the fixture, `StateMachineFixture.AsyncOverloads.cs`, because their table is about 800 lines.

- [x] 6.1 **Tests (red)** — configuration, for each overload, as in 5.1, with listed destinations
- [x] 6.2 **Tests (red)** — running: once, after the guards and before any action, and not at all when the trigger is blocked; an unlisted state and `null`; firing from it throws; `Fire` refused before any guard; a query never calls it and is not refused
- [x] 6.3 **Green** — the overloads and the awaited selection
- [x] 6.4 Public API file, XML documentation and `CHANGELOG.md` updated, and the 196 probe calls kept as a compiled test of overload choice
- [x] 6.5 Run the whole suite and format the changed files

## Stage 7 — Cancellation

- Goal: cancelling before the state changes leaves it unchanged.
- Requirements: G1–G8; M9.
- Touches: `StateMachine.Async.cs`, `StateMachine.cs`, `TriggerRegistrations.cs`, both `StateConfiguration` files;
  `StateMachineFixture.Async.cs`.
- Validation: as Stage 1.
- Progress: 5/5 complete
- Notes: `Fire` checks tokens too, because an action can call `FireAsync` with one during a `Fire` (G7). Cancelling while a trigger
  from a source runs is an input failure, so it goes to `Errors`.

- [x] 7.1 **Tests (red)** — a theory over every row of the table in G8, with work that stops and work that ignores the token, asserting the state, the exception and which actions ran; the check just before the commit; an internal transition; the last guard ignoring the token and failing; the same exception instance when consumer code threw it
- [x] 7.2 **Tests (red)** — queued triggers: the outer token discards those not started; a token given to a nested `FireAsync`, cancelled before its turn and during it, fails the outermost call; one already cancelled is not queued
- [x] 7.3 **Green** — the checks, and both tokens for a nested trigger
- [x] 7.4 XML documentation and `CHANGELOG.md` updated
- [x] 7.5 Run the targeted tests and format the changed files

## Stage 8 — Async queries

- Goal: a consumer can ask what a trigger would do when its guards have to wait.
- Requirements: H1–H6, F1 for queries; M7.
- Touches: both engine files, `TriggerRegistrations.cs`, `StateConfiguration.Async.cs`, `TriggerEvaluationStream.cs`; both files
  of the fixture.
- Validation: as Stage 1, on both targets.
- Progress: 6/6 complete
- Notes: decisions taken here that the PRD and this plan left open:
  - **Work that an action started and did not await.** It counts as inside (E4), so its synchronous queries, and its subscribing
    to `TriggerEvaluations`, could run guards beside the firing's own. H5 therefore covers them too: one still running when an
    action or the subscribers return makes the firing wait and then throw, and one that starts while the firing's guards run is
    refused. The cost is that background work which polls a query can make a firing fail. A stress test checks that no two
    guards overlap.
  - **When subscribers are checked.** Together, after the last subscriber to a notification has returned, not after each one.
  - **Firing before awaiting one's own query.** An action that does this gets its own message, which says to await the query first.
  - **An async query during `Fire` that involves an async guard (H6).** It throws at the call, not through the task.
  - **A last guard that ignores a cancelled token (H3).** The query still gives its answer, as no guard is left to check before.

- [x] 8.1 **Tests (red)** — answers: the same as the synchronous queries on a machine without async guards, by shared theories; with async guards, every status, with and without the payload; cancellation; mistakes in the call
- [x] 8.2 **Tests (red)** — holding the machine: a firing, another query and configuring, from outside while a query waits; a query from outside while a firing waits; disposing during a query
- [x] 8.3 **Tests (red)** — inside a firing: awaited from an async action; from a guard, throws; two at once, the second throws; one not awaited makes the firing wait for it and then throw, or throw the action's own exception; during `Fire`, answers or throws without waiting
- [x] 8.4 **Green** — the three methods, and the count of queries still running
- [x] 8.5 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 8.6 Run the targeted tests on both targets and format the changed files

## Stage 9 — The async lambda mistake, and the definition

- Goal: `OnEntry(async () => ...)` fails where it is written, and a definition shows what is async.
- Requirements: A5, I1.
- Touches: both `StateConfiguration` files, `GuardDefinition.cs`, `ActionDefinition.cs`; a third file of the configuration fixture,
  `StateConfigurationFixture.AsyncLambdas.cs`, and `StateMachineDefinitionFixture.cs`.
- Validation: `dotnet test RxStateMachine.slnx`
- Progress: 5/5 complete
- Notes: this changes what existing code may do, so the changelog says so under "Changed".

  Decisions taken here that the PRD and this plan left open:
  - **Async methods that take a synchronous action**, such as `PermitIfAsync` with an async guard, refuse an `async` lambda too.
    Agreed during the stage and added to A5. Without it, `async () => ...` beside an async guard was silently not awaited. The
    check therefore covers 60 overloads: the 36 synchronous ones and 24 async ones.
  - **Combined delegates** are refused when any of their parts is async.

  Native AOT (9.5): checked on .NET 10 and 11, Windows x64, with the library itself. `async` lambdas, `async void` methods and
  lambdas with a payload are refused with the same messages, so P5's fallback is not needed there. The linker was an old one that
  ships with Visual Studio. It lacks two C++ runtime symbols, which the scratch project stubbed; they play no part in the check.

- [x] 9.1 **Tests (red)** — for each of the 36 synchronous methods that take an action: an `async` lambda throws, with the whole message asserted, and adds nothing; an `async void` method passed by name; lambdas that only throw, and that discard a task, are accepted (**already green**)
- [x] 9.2 **Tests (red)** — `IsAsync` for each kind of guard and action, and in equality and hash codes
- [x] 9.3 **Green** — the check and the property
- [x] 9.4 Public API file, XML documentation and `CHANGELOG.md` updated; run the whole suite and format the changed files
- [x] 9.5 **AOT** — publish a scratch project with native AOT where a linker is available, and record what P5 does there; otherwise say in the PRD's evidence that it was not checked

## Stage 10 — Benchmarks and the allocation history

- Goal: `Fire` costs what it did, and the cost of `FireAsync` is on record.
- Requirements: K1.
- Touches: `benchmarks/RxStateMachine.Benchmarks/`, `docs/allocation-history.md`.
- Validation: `dotnet run -c Release --project benchmarks/RxStateMachine.Benchmarks --framework <each target> -- --filter *`
- Progress: 4/4 complete
- Notes: no tests; the benchmarks are infrastructure. If `Fire` allocates more than in 1.1, the stage stops and reports it. If
  engine code changes after this stage, the entry is re-run before close-out.

  Comparison, the engine before Stage 1 and the engine now, run one after the other on the same machine on 2027-01-02:

  | Benchmark | .NET 10.0 old | new | .NET 11.0 old | new |
  | --------- | --: | --: | --: | --: |
  | SimpleTransition | 34.88 ns, 48 B | 41.95 ns, 48 B | 33.80 ns, 48 B | 39.68 ns, 48 B |
  | GuardedTransition | 38.93 ns, 48 B | 41.69 ns, 48 B | 36.51 ns, 48 B | 46.82 ns, 48 B |
  | TransitionWithPayload | 40.27 ns, 72 B | 45.98 ns, 72 B | 39.65 ns, 72 B | 43.79 ns, 72 B |
  | TransitionWithStatesSubscriber | 35.71 ns, 48 B | 40.57 ns, 48 B | 35.15 ns, 48 B | 40.32 ns, 48 B |
  | TransitionWithSubscriberToEachStream | 41.57 ns, 48 B | 46.87 ns, 48 B | 42.17 ns, 48 B | 44.86 ns, 48 B |
  | EvaluateTriggers | 72.54 ns, 312 B | 59.71 ns, 216 B | 67.29 ns, 304 B | 59.17 ns, 216 B |
  | TransitionWithTriggerEvaluationsSubscriber | 125.63 ns, 360 B | 107.10 ns, 264 B | 120.48 ns, 352 B | 111.53 ns, 264 B |
  | SimpleTransitionAsync (new) | | 155.61 ns, 216 B | | 157.89 ns, 216 B |

  No benchmark allocates more, so K1 is met. `Fire` is about 3 to 10 ns slower. It was still about 5 ns slower on
  .NET 10 when the order of the runs was reversed, so it is not noise. No lock or atomic operation was added to its path, only checks and parameters.
  Moving the loop that waits for an async firing out of `TryStartFiring` gained about 1 ns in a trial, and was not kept.

- [x] 10.1 **Benchmark** — the simple transition through `FireAsync`, reporting allocated bytes
- [x] 10.2 **Compare** — run on both targets, and report the existing benchmarks against the baseline from 1.1
- [x] 10.3 **History** — a new entry at the top of `docs/allocation-history.md`, and the representative timings replaced
- [x] 10.4 Run `pwsh ./build.ps1` and format the changed files

## Stage 11 — Samples

- Goal: four small samples, each showing one thing.
- Requirements: L1, F2, D4.
- Touches: `samples/DocumentSaving/`, `samples/TransferCancellation/`, `samples/StockCheck/`, `samples/PrintQueue/` (new);
  `samples/README.md`, `RxStateMachine.slnx`.
- Validation: `pwsh ./build.ps1`, which builds and runs every sample.
- Progress: 0/6 complete
- Notes: Stages 1–9 already cover every behaviour shown, so no new tests. Each sample has its own readme. Links to the page
  Stage 12 creates are added in 12.4.

- [ ] 11.1 **DocumentSaving** and its readme — an async entry action saves a record, and the caller handles a save that failed with the state already changed
- [ ] 11.2 **TransferCancellation** and its readme — one firing cancelled before the state changes and one after, and the same wait as a state that accepts `Cancel`
- [ ] 11.3 **StockCheck** and its readme — an async guard, and a button enabled from `EvaluateTriggersAsync`
- [ ] 11.4 **PrintQueue** and its readme — an observable drives `FireAsync` one job at a time, and carries on after one fails
- [ ] 11.5 **Index** — all four added to the solution and to `samples/README.md`
- [ ] 11.6 Run `pwsh ./build.ps1`, check that each sample exits non-zero when its result is wrong, and format the changed files

## Stage 12 — The explanation page

- Goal: a reader who does not know the rules can choose between an async action and a state for the waiting, and predict what
  the machine does.
- Requirements: L2, F2, D4, J2.
- Touches: `docs/explanation/async.md` (new), `docs/README.md`, the four sample readmes.
- Validation: `pwsh ./.github/scripts/docs-check/docs-check.ps1`
- Progress: 0/5 complete

- [ ] 12.1 **Writing and firing** — when to use which, the methods and their delegates, the lambda mistakes, mixing `Fire` and `FireAsync`, and cancellation
- [ ] 12.2 **While it waits** — other calls, work that was not awaited, queries and what replaces `TriggerEvaluations`
- [ ] 12.3 **Rx and user interfaces** — feeding `FireAsync` from an observable and keeping it going after a failure, and threads
- [ ] 12.4 **Links, and every example run** — each example and table row checked in a scratch project against the built library; `docs/README.md` and the sample readmes link to the page; `docs-check`
- [ ] 12.5 **Cold read** — a reader who has seen neither the PRD nor this plan predicts each table's answers from the page alone; what they get wrong is fixed in the page

## Stage 13 — Existing pages, readmes and API documentation

- Goal: nothing the library says about itself is out of date.
- Requirements: L3–L7.
- Touches: `docs/explanation/` (`transitions.md`, `faq.md`, `error-handling.md`, `introspection.md`,
  `observable-surface.md`), `README.md`, `src/RxStateMachine/README.md`, XML documentation in `src/RxStateMachine/`,
  `CHANGELOG.md`.
- Validation: `pwsh ./build.ps1` (`docs-check` included).
- Progress: 0/5 complete

- [ ] 13.1 **"Actions that need to wait"** — the pattern kept, the warning replaced, a link to the new page, and the FAQ entry on it revised
- [ ] 13.2 **FAQ** — entries for people coming from Stateless, each checked against its source, and any that cannot be confirmed reported
- [ ] 13.3 **Corrections and readmes** — what the other pages say about threads, overlapping calls and rejected calls; one row in each Getting started table; the root readme's list of what is still to come
- [ ] 13.4 **XML documentation and changelog review** — every new member against L7 and kept short; existing comments this feature made wrong; the `[Unreleased]` entries read as a whole
- [ ] 13.5 Run `pwsh ./build.ps1` and format the changed files

## Completion

- [ ] C.1 Cross-reference every PRD requirement and edge case and record where each is met
- [ ] C.2 Full build of every target framework with warnings cleared in touched code
- [ ] C.3 Full test suite on every target framework
- [ ] C.4 Every agreed quality gate in `AGENTS.md`
- [ ] C.5 Coverage of every new or changed line and branch
- [ ] C.6 Decisions taken in delivery, P2 first: ADR raised, or the reason none is needed
- [ ] C.7 Manual test plan (A1–A3, B1, B2), run by the human
- [ ] C.8 PRD bookkeeping: requirement table, verification evidence, `Complete`, index row
- [ ] C.9 Flip ADR-0011 to ADR-0014 to `accepted`, add the dated clarifications to ADR-0005, ADR-0007 and ADR-0009, run `docs-check -Update`
- [ ] C.10 Offer any remaining README update, then delete this file

## Deferred / follow-up

- None yet.
