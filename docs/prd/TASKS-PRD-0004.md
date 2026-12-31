# TASKS — PRD-0004 Introspection and diagnostics

> Temporary delivery plan. Merged into `main` once approved, so its history keeps the plan as approved;
> deleted when the PRD is Complete.

- PRD: `docs/prd/PRD-0004-introspection.md`
- Status: In Progress
- Started: 2026-12-31
- Progress: 61/65

## Settled for delivery

The PRD leaves these to delivery. They were agreed with this plan.

- **P1. Values of `TriggerStatus`**: `Permitted`, `Blocked`, `DependsOnPayload`, `Unhandled`, as the PRD's example.
- **P2. How the definition says that something is absent.** For an enum, a nullable property of a generic type
  cannot be empty: it reads as the enum's first value. So the definition uses lists instead: a transition has
  `Destinations` (one for a fixed destination, the listed ones for a dynamic one, none when a dynamic one has no
  list) with `IsDynamic`, and an entry action has `Triggers` (none when it runs for every trigger).
- **P3. Members of the definition's types**

  | Type | Members |
  | ---- | ------- |
  | `StateMachineDefinition<TState, TTrigger>` | `InitialState`, `States`, `Triggers` |
  | `StateDefinition<TState, TTrigger>` | `State`, `Transitions`, `EntryActions`, `ExitActions` |
  | `TransitionDefinition<TState, TTrigger>` | `Trigger`, `Kind`, `Destinations`, `IsDynamic`, `Guard`, `Action`, `IsFallback` |
  | `TriggerDefinition<TTrigger>` | `Trigger`, `PayloadType` |
  | `GuardDefinition` | `Description` |
  | `ActionDefinition<TTrigger>` | `Description`, `Triggers` |
  | `TransitionDefinitionKind` | `Move`, `Reentry`, `Internal` |

  A reentry and an internal transition list their own state as the destination, as `Transition` does.
- **P4. Names of the optional arguments**: `actionDescription` and `possibleDestinations` (an
  `IEnumerable<TState>`, copied), last in each method and in that order. A probe showed that the overloads
  resolve without ambiguity.
- **P5. A stress test for the overlap rule** (C5), because [testing.md](../standards/testing.md) rule 25 asks for
  one with every concurrency guarantee and the PRD does not give its shape: in the default test run, four threads,
  10,000 calls in all that mix `Fire`, `EvaluateTriggers` and subscribing to `TriggerEvaluations`, seeded, asserting
  that no two guards ever ran at once and that every refused call threw `InvalidOperationException`.

## Design notes

Internal, from the PRD and a reading of the engine; review can change them.

- **A query holds the machine as a firing does**, through the same marker, so an overlap is found in one place. It
  does not close configuration. A query on the thread that is already firing runs inside that firing.
- **The overlap message changes**, because the other thread may be running a query rather than firing. The two
  existing tests that assert the whole message change with it.
- **One place decides how guards are evaluated** ([csharp.md](../standards/csharp.md) rule 40): firing and queries
  share it. A guard has to record whether it needs the payload, so that a query without one can skip it.
- **The first list is evaluated and delivered while the machine is held.** A trigger fired from it is queued, and
  configuration closes when that trigger runs, not before. The guards have finished by then, so the subscriber may
  still configure the machine from its first list; another thread may not.
- **`TriggerEvaluations` needs its own stream type**, which keeps the last list of each subscriber.
- **The configuration has to record more**: whether a destination is fixed or dynamic, the order in which states and
  triggers are first named, and one registration order across `OnEntry` and `OnEntryFrom`. Today a destination is
  kept only as a function.
- **Records compare lists by reference**, so `TriggerEvaluation` and the definition's types define their own equality.

Every stage that changes the library also updates `PublicAPI.Unshipped.txt`, the XML documentation of what it adds
(short: [csharp.md](../standards/csharp.md) rule 39) and the `[Unreleased]` section of `CHANGELOG.md`. Library types
live in the root `RxStateMachine` namespace, one per file. Test classes named below are nested in
`StateMachineFixture` unless another fixture is named.

## Try-it checkpoints

| After    | What can be tried, and how |
| -------- | -------------------------- |
| Stage 1  | A scratch console app: call `EvaluateTriggers()` and `EvaluateTrigger(…)` in each state and compare the statuses with what `Fire` then does |
| Stage 2  | In the same app, query from a guard and from an action, and configure from a guard; run the stress test and read its seed in the output |
| Stage 3  | Subscribe to `TriggerEvaluations`, fire triggers and watch when a new list arrives |
| Stage 4  | Subscribe to `Blocked`, push a trigger that is refused through `FireFrom`, and see the reason; call `IsInState` |
| Stage 5  | Give `PermitDynamic` a list, return a state outside it and read the message |
| Stage 6  | Print `GetDefinition()`: states, triggers, transitions and guards |
| Stage 7  | The same, with actions described; the API is complete |
| Stage 8  | `dotnet run -c Release --project benchmarks/RxStateMachine.Benchmarks --framework net10.0 -- --filter *` and `docs/allocation-history.md` |
| Stage 9  | `dotnet run --project samples/WizardButtons`, and the same for `BlockedTriggers` and `MachineReport` |
| Stage 10 | Read `docs/explanation/introspection.md` with its diagram rendered |
| Stage 11 | The corrected pages, both readmes and IntelliSense; then the Manual Test Plan |

## Stage 1 — Asking about triggers

- Goal: a consumer learns what each trigger would do, and why it is blocked, without firing it.
- Requirements: A1–A5, B1–B5, C1–C3; K1–K4.
- Touches: `src/RxStateMachine/` (`StateMachine.cs`, `StateConfiguration.cs`, `TriggerRegistrations.cs`,
  `TransitionGuard.cs`, new `TriggerEvaluation.cs` and `TriggerStatus.cs`);
  `tests/RxStateMachine.Tests/StateMachineFixture.cs`.
- Validation: `dotnet test RxStateMachine.slnx --filter "FullyQualifiedName~StateMachineFixture"`
- Progress: 6/6 complete
- Notes: 1.1 comes first because the before/after comparison ([testing.md](../standards/testing.md) rule 26)
  needs the old engine on the same machine.

  Baseline from 1.1, taken on 2026-12-31 on the engine before this feature:

  | Benchmark                            | .NET 10.0      | .NET 11.0      |
  | ------------------------------------ | -------------: | -------------: |
  | SimpleTransition                     | 49.4 ns / 48 B | 55.3 ns / 48 B |
  | GuardedTransition                    | 54.5 ns / 48 B | 51.8 ns / 48 B |
  | TransitionWithPayload                | 39.8 ns / 72 B | 39.9 ns / 72 B |
  | TransitionWithStatesSubscriber       | 48.9 ns / 48 B | 49.1 ns / 48 B |
  | TransitionWithSubscriberToEachStream | 55.0 ns / 48 B | 54.1 ns / 48 B |

  The outcomes of the payload rule are separate tests rather than one theory, because each needs its own
  configuration. A query from a guard, or one that overlaps a firing, is not refused until Stage 2.

- [x] 1.1 **Baseline** — run the existing benchmarks on both targets before any engine change, and record the results in this stage's notes
- [x] 1.2 **Tests (red)** — `EvaluateTriggers`: every registered trigger in the order first registered, an empty list for a state with none, each status it can return, each kind of registration. `EvaluateTrigger`: null and mismatched arguments; unhandled; with a payload, the same decision as `Fire`; without one, a theory over every outcome of the payload rule, with the failed guards of each
- [x] 1.3 **Tests (red)** — what a query leaves alone: no action or destination function runs, the state is unchanged, no stream is notified, configuration stays open; guards run afresh each time; a guard's exception leaves as the same instance; two evaluations with equal content are equal
- [x] 1.4 **Green** — the two types, the query methods, and guard evaluation shared with `Fire`
- [x] 1.5 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 1.6 Run the targeted tests and format the changed files

## Stage 2 — Where a query may be called from

- Goal: a query never overlaps a firing, another query or configuration, and says so when it would.
- Requirements: C4–C7; K5, K16.
- Touches: `StateMachine.cs`, `StateConfiguration.cs`; `StateMachineFixture.cs`.
- Validation: as Stage 1.
- Progress: 5/5 complete
- Notes: subscribing joins the stress test in 3.3, when the stream exists. The explanation pages still say
  that only an overlapping `Fire` throws; Stage 11 corrects them.

- [x] 2.1 **Tests (red, or already green where noted in the report)** — `Queries`: from an exit action, an entry action and a subscriber, answering for the state at that moment; from a guard and from a destination function, throws; firing from a guard that a query runs, throws; configuring or declaring a payload type from such a guard, throws; before configuration closes, answers for the configuration so far; after disposal, throws; disposing during a query takes effect when it finishes
- [x] 2.2 **Concurrency tests (red)** — with signals, not delays: a query during a firing, a firing during a query, two queries, and configuring during a query, each on two threads, where the second call throws and the first is unaffected; a trigger from a source during a query is an input failure, seen on `Errors`; the stress test of P5, without subscribing
- [x] 2.3 **Green** — queries hold the machine, the configuration check, and the new overlap message
- [x] 2.4 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 2.5 Run the targeted tests on both targets, the stress test 20 times, and format the changed files

## Stage 3 — The stream of evaluations

- Goal: a subscriber holds the current list and hears when it changes.
- Requirements: D1–D10, C7 for the stream; K6–K10, K17.
- Touches: `StateMachine.cs`, a new internal stream type; `StateMachineFixture.cs`.
- Validation: as Stage 1.
- Progress: 6/6 complete

- [x] 3.1 **Tests (red)** — `TriggerEvaluations`: a fresh list on subscribing; a notification after a move, a reentry and an internal transition, after `TransitionCompleted` and before the next queued trigger; none after a blocked trigger, an unchanged list, or data or configuration that changed without a trigger; the same evaluations in another order do notify; each subscriber compared with its own last list; no guard run without a subscriber, and once per notification with several
- [x] 3.2 **Tests (red)** — failures and lifetime: a guard that throws during a notification leaves `Fire`, or is an input failure, with the transition finished and the queue discarded; one that throws while subscribing leaves `Subscribe` and removes the subscription; an entry action that throws means no notification; disposal requested while a trigger is processed means no further list, then completion; subscribing after disposal throws
- [x] 3.3 **Tests (red)** — subscribing and firing: from a guard or a destination function, and while another thread fires or queries, throws; a trigger fired from a notification is queued; one fired from the first list runs after it and before `Subscribe` returns, and its failure leaves `Subscribe` and removes the subscription; subscribing joins the stress test
- [x] 3.4 **Green** — the stream type, the property, and the evaluation in the firing pipeline
- [x] 3.5 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 3.6 Run the targeted tests on both targets, the stress test 20 times, and format the changed files

## Stage 4 — Blocked triggers, and `IsInState`

- Goal: a refused trigger can be seen wherever it came from, and a state can be checked by name.
- Requirements: E1–E5, F1, F2, C7 for both.
- Touches: `StateMachine.cs`; `StateMachineFixture.cs`.
- Validation: as Stage 1.
- Progress: 5/5 complete

- [x] 4.1 **Tests (red)** — `Blocked`: the transition and its failed guards from `Fire`, a source and the queue; before `Fire` returns; no replay; a subscriber's exception leaves `Fire` or is an input failure, with the state unchanged; a trigger fired from it is queued; nothing on `Errors`, and the source carries on; nothing for a guard that failed before another passed or the fallback applied; subscribing from another thread while one fires; completion and subscribing after disposal
- [x] 4.2 **Tests (red)** — `IsInState`: the current state, another, one the machine does not know, `null`, from a guard, after disposal
- [x] 4.3 **Green** — the stream, its notification and the method
- [x] 4.4 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 4.5 Run the targeted tests and format the changed files

## Stage 5 — Possible destinations

- Goal: a dynamic permit can state where it leads, and the machine holds it to that.
- Requirements: H2, H3; K14, K15.
- Touches: `StateConfiguration.cs`, `TriggerRegistration.cs`, `StateMachine.cs`; both fixtures.
- Validation: `dotnet test RxStateMachine.slnx`
- Progress: 4/4 complete
- Notes: all 12 `PermitDynamic` and `PermitDynamicIf` methods gain the argument.

- [x] 5.1 **Tests (red)** — `StateConfigurationFixture`, for each method: an empty list, and one containing `null`, throw. `DynamicDestinations`: a listed state is accepted; an unlisted one, the current state included, throws before any action with the state unchanged and the whole message asserted; a query still says permitted; changing the caller's collection afterwards has no effect. **Already green:** no list behaves as before
- [x] 5.2 **Green** — the argument, its checks and the enforcement
- [x] 5.3 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 5.4 Run the targeted tests and format the changed files

## Stage 6 — The definition: states, triggers and transitions

- Goal: a machine's configuration can be read back and compared.
- Requirements: G1–G4, G6–G10, G5 for transitions, C7; K11–K13, K18, K19.
- Touches: `StateMachine.cs`, `StateConfiguration.cs`, `TriggerRegistration.cs`, `TriggerRegistrations.cs`, the new
  definition types; new `tests/RxStateMachine.Tests/StateMachineDefinitionFixture.cs`.
- Validation: `dotnet test RxStateMachine.slnx --filter "FullyQualifiedName~StateMachineDefinitionFixture"`, then the whole suite.
- Progress: 5/5 complete
- Notes: a transition's `Action`, and a state's entry and exit actions, arrive in Stage 7.

- [x] 6.1 **Tests (red)** — `GetDefinition`: the states and triggers included and their order; each kind of transition, with its destinations, guard, fallback and payload type; transitions grouped by trigger, the fallback last wherever it was registered; no guard or function runs, configuration stays open, and a later change leaves an earlier definition as it was; from an action, a guard and another thread once configuration has closed; after disposal, throws
- [x] 6.2 **Tests (red)** — equality of each type: equal content is equal with an equal hash code, and a difference in each member, list order included, is not
- [x] 6.3 **Green** — the types, what the configuration has to record, and `GetDefinition`
- [x] 6.4 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 6.5 Run the whole suite and format the changed files

## Stage 7 — Described actions

- Goal: the definition says what each action does.
- Requirements: H1; G5 and G6 for actions, G7, G10 for actions.
- Touches: `StateConfiguration.cs`, `TriggerRegistration.cs`, the definition types, new `ActionDefinition.cs`; both
  configuration and definition fixtures.
- Validation: `dotnet test RxStateMachine.slnx`
- Progress: 4/4 complete
- Notes: all 36 configuration methods that take an action gain the argument.

- [x] 7.1 **Tests (red)** — `StateConfigurationFixture`, for each method: a blank description throws. `StateMachineDefinitionFixture`, for each method: the source text by default, and a written description in its place; guard and action descriptions given together are not swapped; entry actions with the trigger each is limited to, interleaved `OnEntry` and `OnEntryFrom` in registration order; exit actions in order; equality with actions
- [x] 7.2 **Green** — the argument, and actions in the definition
- [x] 7.3 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 7.4 Run the whole suite and format the changed files

## Stage 8 — Benchmarks and the allocation history

- Goal: the cost of a query and of an observed list, and the before/after comparison.
- Requirements: I1.
- Touches: `benchmarks/RxStateMachine.Benchmarks/`, `docs/allocation-history.md`.
- Validation: `dotnet run -c Release --project benchmarks/RxStateMachine.Benchmarks --framework <each target> -- --filter *`
- Progress: 4/4 complete
- Notes: no tests; the benchmarks are infrastructure. If engine code changes after this stage, the entry is re-run
  before close-out.

  Comparison from 8.2, taken on 2027-01-01. The engine before this feature was run again in the same session, one run at a
  time, because timings from different runs are not comparable. Allocations did not change.

  | Benchmark                            | .NET 10.0 before | after   | .NET 11.0 before | after   |
  | ------------------------------------ | ---------------: | ------: | ---------------: | ------: |
  | SimpleTransition                     |          49.3 ns | 39.5 ns |          48.0 ns | 35.5 ns |
  | GuardedTransition                    |          51.8 ns | 39.7 ns |          51.0 ns | 37.6 ns |
  | TransitionWithPayload                |          40.5 ns | 42.4 ns |          40.8 ns | 40.9 ns |
  | TransitionWithStatesSubscriber       |          49.0 ns | 38.3 ns |          48.9 ns | 36.6 ns |
  | TransitionWithSubscriberToEachStream |          55.2 ns | 46.1 ns |          54.5 ns | 43.4 ns |

- [x] 8.1 **Benchmarks** — `EvaluateTriggers()`, and a transition with one subscriber to `TriggerEvaluations`, reporting allocated bytes
- [x] 8.2 **Compare** — run on both targets, and report the existing benchmarks against the baseline from 1.1
- [x] 8.3 **History** — a new entry at the top of `docs/allocation-history.md`, and the representative timings replaced
- [x] 8.4 Run `pwsh ./build.ps1` and format the changed files

## Stage 9 — Samples

- Goal: three small samples, one for each way of asking.
- Requirements: J1, H4.
- Touches: `samples/WizardButtons/`, `samples/BlockedTriggers/`, `samples/MachineReport/` (new); `samples/README.md`,
  `RxStateMachine.slnx`.
- Validation: `pwsh ./build.ps1`, which builds and runs every sample.
- Progress: 5/5 complete
- Notes: Stages 1–7 already cover every behaviour shown, so no new tests. Each sample has its own readme. The code
  the root and package readmes will excerpt (from WizardButtons) is kept in blocks that can be lifted whole. Links to
  the page Stage 10 creates are added in 10.4.

- [x] 9.1 **WizardButtons** and its readme — buttons enabled and disabled from `TriggerEvaluations`, those absent from the list included, and "Next" checked against form data with `EvaluateTrigger`
- [x] 9.2 **BlockedTriggers** and its readme — triggers refused from an observable source, logged with their reasons while the source carries on
- [x] 9.3 **MachineReport** and its readme — a machine's definition printed, with described actions and listed destinations
- [x] 9.4 **Index** — all three added to the solution and to `samples/README.md`
- [x] 9.5 Run `pwsh ./build.ps1`, check that each sample exits non-zero when its result is wrong, and format the changed files

## Stage 10 — The explanation page

- Goal: a reader who does not know the rules can predict what the feature does.
- Requirements: J2.
- Touches: `docs/explanation/introspection.md` (new), `docs/README.md`, the three sample readmes.
- Validation: `pwsh ./.github/scripts/docs-check/docs-check.ps1`
- Progress: 5/5 complete

- [x] 10.1 **Asking** — which member to use; the statuses; where a query may be called from, and why a machine is configured before other threads use it; each with the tables and examples J2 lists
- [x] 10.2 **Watching** — when `TriggerEvaluations` is notified, with the Mermaid sequence diagram, and what happens to a refused trigger
- [x] 10.3 **The definition** — a configuration beside the definition it produces, and the dynamic-destination table
- [x] 10.4 **Links, and every example run** — each example and table row checked in a scratch project against the built library; `docs/README.md` and the sample readmes link to the page; `docs-check`
- [x] 10.5 **Cold read** — a reader who has seen neither the PRD nor this plan predicts each table's answers from the page alone; what they get wrong is fixed in the page

## Stage 11 — Existing pages, readmes and API documentation

- Goal: nothing the library says about itself is out of date.
- Requirements: J3–J6, H4.
- Touches: `docs/explanation/` (`faq.md`, `observable-surface.md`, `error-handling.md`, `transitions.md`),
  `samples/StreamComparison/`, `README.md`, `src/RxStateMachine/README.md`, XML documentation in
  `src/RxStateMachine/`, `CHANGELOG.md`.
- Validation: `pwsh ./build.ps1` (`docs-check` included).
- Progress: 5/5 complete
- Notes: `transitions.md` is not named in J4, but what it says about subscribing from any thread needs the same check.

- [x] 11.1 **FAQ** — entries for `CanFire`, `GetPermittedTriggers` and `GetInfo` in Stateless and `CanExecute` in ReactiveUI, each checked against that library's documentation or source, and any that cannot be confirmed reported
- [x] 11.2 **Corrections** — what the pages, the StreamComparison sample and its readme say about blocked triggers from a source, describing the configured states, the number of streams and which replay, and subscribing from any thread; links to renamed headings
- [x] 11.3 **Readmes** — one excerpt from WizardButtons in each, and neither describes this feature as still to come
- [x] 11.4 **XML documentation and changelog review** — every new member against J6 and kept short; existing comments this feature made wrong; the `[Unreleased]` entries read as a whole
- [x] 11.5 Run `pwsh ./build.ps1` and format the changed files

## Completion

- [x] C.1 Cross-reference every PRD requirement and edge case and record where each is met
- [x] C.2 Full build of every target framework with warnings cleared in touched code
- [x] C.3 Full test suite on every target framework
- [x] C.4 Every agreed quality gate in `AGENTS.md`
- [x] C.5 Coverage of every new or changed line and branch
- [x] C.6 Decisions taken in delivery: ADR raised, or the reason none is needed
- [ ] C.7 Manual test plan (A1–A3, B1, B2), run by the human
- [ ] C.8 PRD bookkeeping: requirement table, verification evidence, `Complete`, index row
- [ ] C.9 Flip ADR-0009 and ADR-0010 to `accepted`, add AM-1 to PRD-0003 and the dated clarification to ADR-0008, run `docs-check -Update`
- [x] C.10 Review the other documentation, the pages and PRDs of earlier features included, against the quality of `docs/explanation/introspection.md` (examples with their real output, tables of cases, diagrams), and propose where each could be improved
- [ ] C.11 Offer any remaining README update, then delete this file

### C.1 Requirement coverage

SM, SC, SD and TE are `StateMachineFixture`, `StateConfigurationFixture`, `StateMachineDefinitionFixture` and
`TriggerEvaluationFixture`; the name after it is the nested test class. "Page" is `docs/explanation/introspection.md`, whose
examples were run and whose table rows were checked against the built library.

| Requirement | Verified by |
| ----------- | ----------- |
| A1 | SM.EvaluateTriggers: empty lists, each trigger once in order first registered |
| A2 | SM.EvaluateTrigger, with and without a payload |
| A3 | SM.EvaluateTriggers.Should_Give_The_Status_And_Failed_Guards_Of_Each_Trigger; SM.EvaluateTrigger: every failed guard in order, none listed for other statuses; the public API files show no destination or payload type |
| A4 | TE.Equality |
| A5 | The public API files show no public constructor; the XML documentation of `TriggerStatus` |
| B1 | SM.EvaluateTrigger: one or more tests for each status |
| B2 | SM.EvaluateTrigger.Should_Decide_With_The_Payload_As_Firing_Does and …Should_Stop_At_The_First_Guard_That_Passes… |
| B3 | SM.EvaluateTrigger: the six `…Without_The_Payload…` and `Should_Depend_On_The_Payload…` tests |
| B4 | The same tests; the XML documentation of `TriggerStatus.Permitted`; Page |
| B5 | SM.EvaluateTrigger: the five `Should_Throw…` tests |
| C1 | SM.Queries: no action or destination function, no state change or notification, configuration left open; SM.DynamicDestinations.Should_Evaluate_As_Permitted_When_The_Function_Would_Return_An_Unlisted_State |
| C2 | SM.Queries.Should_Run_The_Guards_Afresh_Each_Time; the XML documentation of `EvaluateTriggers` |
| C3 | SM.Queries.Should_Let_An_Exception_From_A_Guard_Leave_Unchanged |
| C4 | SM.Queries: exit and entry actions, a subscriber, a guard, a destination function, and firing from a guard a query runs |
| C5 | SM.Queries: the four tests with another thread, a source on another thread, and the stress test |
| C6 | SM.Queries: configuration left open, and the four tests that configure during a query |
| C7 | `Should_Throw_After_Disposal` in SM.Queries, SM.IsInState and SD.GetDefinition; SM.TriggerEvaluations and SM.Blocked after disposal; SM.Queries: the two tests that dispose during a query |
| D1 | SM.TriggerEvaluations: the current list while subscribing, evaluated afresh |
| D2 | SM.TriggerEvaluations: after each move, a reentry or an internal transition, and not after a blocked trigger |
| D3 | SM.TriggerEvaluations: unchanged list, order only, and the last list of each subscriber |
| D4 | SM.TriggerEvaluations.Should_Run_No_Guard_Without_A_Subscriber_And_Each_Guard_Once_With_Several |
| D5 | SM.TriggerEvaluations.Should_Not_Be_Notified_Of_Configuration…; Page, "When the list is out of date" |
| D6 | SM.TriggerEvaluations: a guard that throws for a notification, from `Fire` and from a source, and for the first list |
| D7 | SM.TriggerEvaluations.Should_Not_Be_Notified_When_An_Entry_Action_Throws; Page |
| D8 | SM.TriggerEvaluations: subscribing from a guard, a destination function and during another thread's firing or query |
| D9 | SM.TriggerEvaluations.Should_Complete_Without_Another_List_When_The_Machine_Is_Disposed_During_A_Trigger |
| D10 | SM.TriggerEvaluations: triggers fired from a notification and from the first list, and one that fails; SM.Disposal.Should_Complete_Every_Stream |
| E1 | SM.Blocked: from `Fire`, a source and the queue |
| E2 | SM.Blocked.Should_Be_Notified_Before_Fire_Returns_And_Not_Replay and …Should_Allow_Another_Thread_To_Subscribe… |
| E3 | SM.Blocked: a subscriber's exception from `Fire` and from a source; a trigger fired from a notification |
| E4 | SM.Blocked.Should_Carry_A_Trigger_From_A_Source_Which_Is_Not_A_Failure…; the BlockedTriggers sample |
| E5 | SM.Blocked.Should_Not_Carry_A_Guard_That_Failed_Before_Another_Passed_Or_The_Fallback_Applied |
| F1 | SM.IsInState; its XML documentation |
| F2 | SM.IsInState.Should_Answer_From_A_Guard |
| G1 | SD.GetDefinition: runs nothing, leaves configuration open, an earlier definition unchanged, lists that cannot be changed; SD.States.Should_Keep_The_Initial_State_After_The_Machine_Has_Moved |
| G2, G3 | SD.States |
| G4 | SD.Triggers |
| G5 | SD.Transitions.Should_Group_Transitions_By_Trigger…; SD.Actions |
| G6 | SD.Transitions |
| G7 | SD.GuardDefinitionEquality, SD.ActionDefinitionEquality; the public API files |
| G8 | The public API files: the definition's types hold no text except descriptions |
| G9 | SD.GetDefinition: from a guard, a function, an action and another thread; its XML documentation |
| G10 | The six equality classes in SD |
| H1 | SC.ActionDescriptions, each for every method |
| H2 | SC: the `…Possible_Destinations…` tests of every method; SM.DynamicDestinations.Should_Accept_A_Destination_Listed_Twice; SD.Transitions: a dynamic permit without a list |
| H3 | SM.DynamicDestinations: the four tests that return an unlisted state, with the whole message asserted |
| H4 | Review of the samples and pages |
| I1 | `TriggerEvaluationBenchmarks`; the 2027-01-01 entry in `docs/allocation-history.md`. No engine code changed after it was measured |
| J1 | The three samples, run by `build.ps1`; each was shown to exit with 1 when broken |
| J2 | Page; two cold reads; manual test B1 |
| J3 | The FAQ: Stateless checked by running version 5.21.0, ReactiveUI against its source |
| J4 | The corrected pages, sample and XML documentation; manual test B1 |
| J5 | `docs-check` proves that both excerpts come from the sample; each was run as pasted; manual test A1 |
| J6 | CS1591 fails the build for a missing comment; review; manual test A2 |
| K1 | SM.EvaluateTriggers.Should_Evaluate_Every_Kind_Of_Registration |
| K2, K3, K4 | SM.EvaluateTrigger: a later guard that needs no payload, a fallback, and a failed guard beside one that needs the payload |
| K5 | SM.Queries.Should_Answer_For_The_Source_From_An_Exit_Action_And_The_Destination_From_An_Entry_Action |
| K6 | SM.TriggerEvaluations.Should_Be_Notified_After_A_Reentry_Or_An_Internal_Transition_Changes_The_Data_A_Guard_Reads |
| K7 | SM.TriggerEvaluations.Should_Be_Notified_After_Each_Move_Completes_And_Before_The_Next_Queued_Trigger |
| K8 | SM.TriggerEvaluations.Should_Evaluate_Afresh_For_A_New_Subscriber_And_Not_Notify_The_Others |
| K9 | SM.TriggerEvaluations.Should_Let_A_Guard_That_Throws_For_A_Notification_Leave_Fire_With_The_Transition_Finished |
| K10 | SM.TriggerEvaluations.Should_Not_Be_Notified_Of_Configuration_Until_A_Trigger_Is_Processed |
| K11, K12 | SD.States: only the initial state, and a state that is only a destination |
| K13 | SD.GetDefinition.Should_Leave_Configuration_Open_And_An_Earlier_Definition_As_It_Was |
| K14 | SM.DynamicDestinations.Should_Throw_When_The_Function_Returns_The_Current_State_And_It_Is_Not_Listed |
| K15 | The same tests as H2 |
| K16 | SM.Queries.Should_Throw_When_A_Guard_That_A_Query_Runs_Configures_A_State |
| K17 | SM.TriggerEvaluations.Should_Run_A_Trigger_Fired_From_The_First_List_After_That_List_And_Before_Subscribe_Returns |
| K18 | SD.GetDefinition.Should_Return_Equal_Definitions_When_Nothing_Is_Configured_Between |
| K19 | SD.Transitions.Should_List_The_Fallback_Last_When_It_Was_Registered_First |

### Deliberately broken, one at a time

Injected on 2027-01-01 in copies of the finished library code (`3202808`), with the whole test project run on `net10.0`.

| Fault introduced | Tests that failed | Proves |
| ---------------- | ----------------- | ------ |
| A query does not hold the machine | 1, after which the run stopped early | C5 |
| A guard may ask | The run stopped early; run alone, Queries.Should_Throw_From_A_Guard_While_Firing fails | C4 |
| Configuring is allowed while a query runs | 4 | C6, K16 |
| A guard that needs a missing payload counts as failed | 3 | B3, K4 |
| A later guard that passes does not decide after one was skipped | 1 | B3, K2 |
| Subscribers receive unchanged lists | 2 | D3 |
| Guards run for the stream with nobody subscribed | 1 | D4 |
| The list is evaluated after disposal was requested | 1 | D9 |
| The list is delivered before `TransitionCompleted` | 2 | D2 |
| A trigger fired from the first list never runs | 4 | D10, K17 |
| `Blocked` is not notified | 13 | E1 |
| An unlisted destination is accepted | 5 | H3, K14 |
| The fallback is listed first | 2 | G6, K19 |
| An action that receives the payload loses its description | 8 | H1 |
| The caller can change the list of destinations after configuring | 1 | H2 |

### C.6 Decisions taken in delivery

None needs an ADR.

| Decision | Why not |
| -------- | ------- |
| The values of `TriggerStatus` and the members of the definition's types (P1, P3) | API details, recorded in the public API files |
| The definition says "absent" with an empty list and `IsDynamic`, not `null` (P2) | An API detail within ADR-0010, stated in the XML documentation |
| Optional arguments: names, and `possibleDestinations` last (P4) | An API detail; passing them by name is already H4 |
| A bare `null` guard description on `PermitDynamicIf` no longer compiles | It was never valid; noted beside the code |
| A query holds the machine through the same marker as a firing | How ADR-0009 is met; internal |
| A trigger fired from the first list closes configuration when it runs | Follows from ADR-0002 and D10; a test records it |

## Deferred / follow-up

- For the documentation change that follows this PRD: in the PRD template's Manual Test Plan, remind the author that a scenario using readme code names the exact blocks to paste.
