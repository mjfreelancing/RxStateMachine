# Introspection and Diagnostics PRD

**Status:** Complete
**Last Updated:** 2027-01-01
**Amended:** 2027-01-01 — 1 amendment, see [Amendments](#amendments).
**Feature ID:** 0004
**Discovery:** complete
**Builds on:** [PRD-0002](PRD-0002-core-transitions.md), [PRD-0003](PRD-0003-observable-surface.md)
**Scope:** Lets a consumer ask a machine questions without firing a trigger. A query and a stream say, for each
trigger the current state registers, whether it is permitted, blocked (and by which guards) or depends on its payload;
a stream reports the triggers that were blocked; `IsInState` says whether the machine is in a state; and `GetDefinition`
returns a read-only definition of the machine's states, triggers, transitions, guards and actions. To make that
definition complete, configuration methods accept a description for an action and the possible states of a dynamic
destination. The feature adds three samples and an explanation page. It does not provide async guards or queries, error
policies, nested states, diagram or text output, timestamps, or queries that are safe while another thread fires; each is
deferred to the later feature named under [Out of Scope](#out-of-scope).

## Problem Statement

A consumer can find out what a machine will do with a trigger only by firing it. That is too late for a user interface,
which must enable or disable a button before it is pressed, and firing to find out is not safe: a permitted trigger moves
the machine, and an unhandled one throws. So the consumer repeats the machine's rules in the UI, as a second copy of the
guards and of which triggers each state accepts, and the two drift apart.

Explaining a refusal has the same limit. A blocked `Transition` lists the guards that failed, but only after firing and
only to the caller of `Fire`. Nobody can ask in advance why a button is disabled, and a trigger that arrives through
`FireFrom` and is blocked leaves no trace.

Nor can a machine describe itself. Its states, triggers, transitions and guards are written in configuration calls and
cannot be read back, so a test cannot assert the configured shape, a diagnostic page cannot show it, and the later
diagram export has nothing to draw from.

## Actors

| Actor | Definition | What it can do or cause |
| ----- | ---------- | ----------------------- |
| Consumer | Application code that configures, fires, observes and queries a machine | Asks about triggers and states, reads the definition |
| Consumer callbacks | Guards, actions and dynamic-destination functions | Guards run for a query as well as a firing, and can throw; actions may query the machine |
| Subscribers | Observers of the machine's streams | Receive evaluations and blocked results; throw; fire further triggers; query the machine |
| Input sources | Observables connected with `FireFrom` | Push triggers that may be blocked, or may overlap a query |

## Terms

- **Query** — a call that runs guards to say what a trigger would do, without firing it.
- **Evaluation** — the answer for one trigger: its status, and the guards that failed when it is blocked.
- **Depends on its payload** — the status of a trigger whose answer cannot be known without a payload (B3).
- **Definition** — the read-only account of a machine's configuration that `GetDefinition` returns. Machines are not created from it.
- **Description** - the text that says what a guard or an action does.
- **Listed destinations** — the states a consumer says a dynamic-destination function can return.
- **Permitted**, **blocked**, **unhandled**, **fallback**, **registration**, **input failure** — as in PRD-0002 and PRD-0003.

## Public API

Names below were agreed in discovery, except where marked *for example*; exact signatures are settled in delivery and
recorded in the public API files and XML documentation.

- **`StateMachine<TState, TTrigger>`** gains:
  - `EvaluateTriggers()`, returning a list of `TriggerEvaluation`;
  - `EvaluateTrigger(trigger)`, and `EvaluateTrigger(trigger, payload)` taking a typed trigger descriptor, each returning one `TriggerEvaluation`;
  - `TriggerEvaluations`, an observable of the same list;
  - `Blocked`, an `IObservable<Transition<TState, TTrigger>>`;
  - `IsInState(state)`, returning a `bool`;
  - `GetDefinition()`, returning `StateMachineDefinition`.
- **`TriggerEvaluation`**, a new immutable sealed record: the trigger, its status and the failed guards.
- **`TriggerStatus`**, a new enum: *for example* `Permitted`, `Blocked`, `DependsOnPayload` and `Unhandled`.
- **`StateMachineDefinition`**, **`StateDefinition`**, **`TransitionDefinition`**, **`TriggerDefinition`**, **`GuardDefinition`** and **`ActionDefinition`**, new immutable sealed records generic over the state and trigger types where they hold one, and an enum for a transition's kind: move, reentry or internal.
- **`StateConfiguration<TState, TTrigger>`**: every method that takes an action gains an optional action description, after the guard's description where there is one; `PermitDynamic` and `PermitDynamicIf` gain an optional list of possible destinations.

## Requirements

### A. Asking about triggers

- **A1.** `EvaluateTriggers()` returns one evaluation for every trigger the current state has a registration for, in the order the state first registered them. A state with no registrations gives an empty list.
- **A2.** `EvaluateTrigger` returns the evaluation of one trigger, with or without its payload.
- **A3.** An evaluation carries the trigger, its status and, when it is blocked, every failed guard in evaluation order, each by its description. The list of failed guards is empty for every other status. It carries no destination and no payload type; those are in the definition.
- **A4.** Two evaluations are equal when their trigger, status and failed guards are equal, comparing the guards by content.
- **A5.** An evaluation can be created only by the library. The status enum is documented as open: later features may add a value, so a `switch` over it needs a default.

### B. What the status means

- **B1.** *Permitted*: the machine would accept the trigger. *Blocked*: it has registrations, every guard failed and there is no fallback. *Unhandled*: the state has no registration for it, so `Fire` would throw; only `EvaluateTrigger` can return this, because the list holds registered triggers only.
- **B2.** With the payload supplied, or for a trigger that has none, guards run in registration order until one passes, exactly as `Fire` decides.
- **B3.** For a payload trigger asked about without its payload, guards that need no payload run in registration order and those that need one are skipped. If one passes, or there is an unguarded or fallback registration, the trigger is permitted. If every guard was run and failed, it is blocked. Otherwise it depends on its payload.
- **B4.** *Permitted* means the machine would accept the trigger, not that it can be fired without its payload. A payload trigger is permitted when it would be accepted with any payload of its type, although the payload may still decide the destination. Firing it without one throws, as before. The XML documentation of the status says so.
- **B5.** A payload of the wrong type throws `ArgumentException`, and a `null` trigger or payload `ArgumentNullException`, as for `Fire`.

### C. What a query does and does not do

- **C1.** A query runs guards only. It runs no action, does not call a dynamic-destination function, changes no state, notifies no stream and leaves configuration open ([ADR-0009](../adr/ADR-0009-asking-about-a-trigger-runs-its-guards-under-the-rules-of-a-firing.md)). A trigger with a dynamic destination is reported by its guards alone.
- **C2.** Guards run afresh on every query. The documentation says that a guard with side effects repeats them.
- **C3.** An exception thrown by a guard leaves the query unwrapped, and there is no result.
- **C4.** A query is allowed from an action or a subscriber, and answers for the state at that moment. From a guard or a dynamic-destination function it throws `InvalidOperationException`, as does firing a trigger from a guard that a query is running.
- **C5.** A query that overlaps a firing or another query on another thread is detected, and the call that arrives second throws `InvalidOperationException`. A trigger that arrives through `FireFrom` while another thread is running a query is an input failure.
- **C6.** Before configuration closes, a query answers for the configuration so far. Configuring the machine or declaring a payload type while a query is running throws `InvalidOperationException`, from a guard the query is running or from another thread.
- **C7.** After disposal every member in this feature throws `ObjectDisposedException`, and so does subscribing to either stream. Disposing while another thread runs a query takes effect when the query finishes.

### D. The stream of evaluations

- **D1.** `TriggerEvaluations` carries the list that `EvaluateTriggers()` returns. A new subscriber receives a freshly evaluated list while it subscribes. The stream is hot: it reports what the machine does and never repeats a past list. Subscribing does cause one piece of work: the guards run to produce the new subscriber's first list, whereas `States` hands over a value it already holds.
- **D2.** It is notified after each trigger that moved the machine, re-entered a state or ran an internal transition: after its last action and after `TransitionCompleted`, on the firing thread, before the next queued trigger runs. A blocked trigger does not notify it.
- **D3.** A subscriber is notified only when the list differs from the last one that subscriber received. A new subscriber causes no notification to the others. The same evaluations in a different order are a different list.
- **D4.** While it has no subscriber, no guard is run for it. With several, the guards run once for each notification, not once for each subscriber.
- **D5.** It is not notified when the data a guard reads changes without a trigger, or when configuration changes. The documentation says so, and shows how to query again, or cause a notification with an internal transition that has no action.
- **D6.** A guard that throws while the list is evaluated for a notification behaves as a subscriber's exception does ([ADR-0007](../adr/ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md)): it leaves `Fire`, or is an input failure, and the triggers queued behind are discarded. The transition has already finished. When it throws during a subscription, the exception leaves `Subscribe` and the subscription is removed.
- **D7.** When a firing fails after the state changed, for example in an entry action, the stream is not notified, as `TransitionCompleted` is not. The last list then stays out of date until the next notification; the documentation says to query after catching a fault.
- **D8.** Subscribing follows C4 and C5: unlike subscribing to the other streams, it throws while another thread is firing or running a query, and from a guard or a dynamic-destination function.
- **D9.** When disposal was requested while a trigger was being processed, no list is evaluated after it; the stream completes.
- **D10.** In everything else it behaves as the other streams do: it never calls `OnError`, completes on disposal, and a trigger fired from its notification is queued. When a subscriber fires a trigger while receiving its first list, and no other trigger is being processed, the trigger runs once that list has been delivered and before `Subscribe` returns. If it fails, the exception leaves `Subscribe` and the subscription is removed, as in D6.

### E. The stream of blocked triggers

- **E1.** `Blocked` carries the `Transition` of every trigger that was blocked, with its failed guards, whether it came from `Fire`, a source or the queue. `Fire` returns the same result as before.
- **E2.** It is notified after the guards have failed and before `Fire` returns. It is hot and replays nothing, and subscribing is safe from any thread.
- **E3.** A subscriber's exception leaves `Fire`, or is an input failure; the state is unchanged. A trigger fired from its notification is queued.
- **E4.** A blocked trigger is still not a failure: it does not appear on `Errors`, and does not disturb the source it came from.
- **E5.** A guard that failed before a later guard passed, or before the fallback applied, is not reported, here or in `FailedGuards`.

### F. Is the machine in a state

- **F1.** `IsInState(state)` returns whether the state is the current one. A state the machine does not know gives `false`; a `null` state throws `ArgumentNullException`. The XML documentation says that it is the form that stays right once states can be nested.
- **F2.** It runs no guard, so it may be called from anywhere, and is as unchecked across threads as reading `State` is.

### G. The definition

- **G1.** `GetDefinition()` returns an immutable snapshot of the configuration at the time of the call ([ADR-0010](../adr/ADR-0010-a-machine-describes-its-configuration-as-a-typed-immutable-snapshot.md)). It runs no guard, action or function, leaves configuration open, and says nothing about the current state. The XML documentation says that it is a read-only snapshot, and that machines are not created from it.
- **G2.** It holds the initial state, the states and the triggers, as values of the machine's own types.
- **G3.** The states are the initial state, every configured state, every fixed destination and every listed destination, in the order the configuration first names them, as one flat list.
- **G4.** The triggers are those that any state registers, that `OnEntryFrom` names or that have a payload type. Each has its payload type, if it has one. They are in the order the configuration first names them.
- **G5.** A state has its transitions, grouped by trigger in the order the state first registered each; its entry actions, each with the trigger it is limited to if any; and its exit actions. Both kinds of action are in registration order.
- **G6.** A transition has its trigger; its kind (move, reentry or internal); its fixed destination, or that it is dynamic with its listed destinations if any; its guard, if any; its action, if any; and whether it is the fallback. A trigger's transitions are in the order the machine considers them, so the fallback is last wherever it was registered. A dynamic transition is a move, although its function may choose the current state.
- **G7.** A guard and an action each have their description. They are types of their own rather than strings, so that later features can add to them.
- **G8.** The definition contains no display text or formatting.
- **G9.** Once configuration has closed, `GetDefinition()` may be called from anywhere. Before that, it must not overlap configuration calls on another thread; the XML documentation says so.
- **G10.** Two definitions are equal when their content is equal, and so are two of any of the types they are made of. Lists are compared by content and order.

### H. Configuration

- **H1.** Every configuration method that takes an action accepts an optional description of it. An action without one is described by its own source text, as a guard is; a written description replaces it. A blank description throws, as a guard's does.
- **H2.** `PermitDynamic` and `PermitDynamicIf` accept an optional list of the states the function can return. Without it, the destination is described as dynamic and unknown, and the machine behaves as before. An empty list, or one that contains `null`, throws `ArgumentException` at the configuration call. A state listed twice counts once.
- **H3.** When a list was given and the function returns a state that is not in it, `Fire` throws `InvalidOperationException` before any action runs, naming the trigger, the state and the state returned. The machine's state is unchanged.
- **H4.** Samples and documentation always pass these optional arguments by name.

### I. Benchmarks and allocation history

- **I1.** The benchmark project gains a benchmark for `EvaluateTriggers()` and one for a transition observed through `TriggerEvaluations`. No allocation or latency requirement applies. The end of delivery records an entry in `docs/allocation-history.md`, with the before/after comparison of `testing.md` rule 26.

### J. Samples and documentation

- **J1.** Three new samples, each with a readme, listed in `samples/README.md` and run by the build script. Each exits non-zero when its result is wrong.
  - **WizardButtons** (enables and disables buttons from `TriggerEvaluations`, and checks "Next" against form data with `EvaluateTrigger`).
  - **BlockedTriggers** (logs the triggers refused from an observable source, with the reasons).
  - **MachineReport** (prints a machine's definition, including described actions and listed destinations).
- **J2.** `docs/explanation/introspection.md` explains the feature to a reader who does not know its rules. Each part leads with an example, a table of cases where the answer depends on the situation, and states the rule after it. `docs/README.md` lists the page. It covers at least:
  - **Which member to use**: a table from the question a consumer has ("should this button be enabled?", "why was that refused?") to the member that answers it.
  - **Statuses** (B1–B4): example registrations with the status and failed guards of each and why, with and without the payload, covering every outcome of B3, including a guard that failed while the trigger still depends on its payload, and so is not listed (A3). An example of a permitted trigger that still needs its payload, with a sentence saying that `Fire` can also throw for a permitted trigger whose dynamic-destination function returns `null` or an unlisted state (C1, H3).
  - **Where a query may be called from** (C4–C6): a table of places (an exit action, an entry action, a guard, a subscriber, another thread, before configuration closes) with what happens in each. An example shows how to serialise a query with firing, using a source that a query on another thread would otherwise stop. Two more examples: a query in an exit action answers for the state being left, while a trigger fired there runs in the destination (K5); and a user interface uses the list `TriggerEvaluations` delivers through `ObserveOn`, because calling a query there can overlap the next firing.
  - **When `TriggerEvaluations` is notified** (D1–D9): a table of events (a move, an internal transition, a blocked trigger, a move that leaves the list unchanged, data changed without a trigger, configuration after subscribing, an action that faults, a guard that throws while the list is evaluated) with whether a subscriber hears of each; a Mermaid sequence diagram of its place in a firing; and an example of bringing an out-of-date list up to date, which says that a trigger used for this has to be registered in each state and appears in the list itself. An example shows `Fire` throwing after its own transition succeeded, because another trigger's guard threw (D6). Another updates a set of buttons, disabling those whose trigger is absent from the list, because the state does not handle it (A1).
  - **What happens to a refused trigger** (E1–E5): a table comparing blocked, unhandled and faulted triggers, and one whose guards failed but whose fallback applied, from `Fire` and from a source, with what is returned or thrown and what appears on `Blocked` and `Errors`.
  - **The definition** (G, H): a small configuration beside the definition it produces, and a table of a dynamic destination with no list, a list that holds the returned state and a list that does not, saying which states the definition contains in each case.
- **J3.** The FAQ gains entries for Stateless users (`CanFire`, `GetPermittedTriggers`, `GetInfo`) and ReactiveUI users (`CanExecute`), each checked against that library's documentation or source.
- **J4.** What the existing pages say about these subjects is corrected: that a blocked trigger from a source leaves no trace, that nothing describes the configured states, that there are four streams of which only `States` replays, and that subscribing to any stream is safe from any thread. This covers `faq.md`, `observable-surface.md`, `error-handling.md`, the StreamComparison sample and its readme, and the XML documentation.
- **J5.** Both readmes gain one excerpt, taken from a sample.
- **J6.** XML documentation on every new public member says what runs, what throws and from where it may be called, and for the streams when they notify, replay and complete. It is kept short: longer explanations, tables and worked examples belong in `introspection.md`.

## Edge Cases

- **K1.** A state with only a dynamic, internal or reentrant registration — evaluated like any other (A1, C1).
- **K2.** A payload trigger whose earlier guard needs its payload and whose later guard does not, and passes — permitted (B3).
- **K3.** A payload trigger with a fallback and no payload supplied — permitted (B3).
- **K4.** A payload trigger with one guard that needs no payload and fails, and one that needs it — depends on its payload (B3).
- **K5.** A query from an exit action answers for the source, and from an entry action for the destination (C4).
- **K6.** An entry action changes the data a guard reads — the notification after it reflects the change (D2).
- **K7.** An action fires a trigger — `TriggerEvaluations` is considered after each of the two, in order (D2).
- **K8.** A guard's data changed since the last notification, then someone subscribes — the new subscriber gets the current list, and the others receive nothing until a trigger is processed (D3).
- **K9.** A guard passes for `Fire` but throws when evaluated for the stream afterwards — the transition stands, and the exception leaves `Fire` (D6).
- **K10.** Someone subscribes to `TriggerEvaluations` before the machine is configured — they receive an empty list, and nothing more until a trigger is processed (C6, D5).
- **K11.** A machine with one state and no configuration — the definition holds that state, with no transitions (G3).
- **K12.** A state that appears only as a destination — listed, with no transitions or actions (G3).
- **K13.** A definition taken before further configuration — unchanged by it (G1).
- **K14.** A dynamic function returns the current state, which is not in its list — throws, as any unlisted state does (H3).
- **K15.** A list of possible destinations that is empty or contains `null` — throws when configured, because no function could satisfy an empty list and a state is never `null` (H2).
- **K16.** A guard that a query is running calls `Configure` — throws, and the exception leaves the query unless the guard catches it (C3, C6).
- **K17.** A subscriber to `TriggerEvaluations` fires a trigger from its first list — it receives that list, then the one that follows the trigger if it differs, and then `Subscribe` returns (D3, D10).
- **K18.** `GetDefinition()` called twice with no configuration between — the two are equal (G10).
- **K19.** `PermitOtherwise` called before `PermitIf` for the same trigger — the definition lists the fallback last (G6).

## Requirement Coverage

Every requirement and edge case above, with the tests, page, sample or manual scenario that fails if it stops holding. SM, SC,
SD and TE are `StateMachineFixture`, `StateConfigurationFixture`, `StateMachineDefinitionFixture` and `TriggerEvaluationFixture`
in `tests/RxStateMachine.Tests/`; the name after it is the nested test class. "Page" is
[introspection.md](../explanation/introspection.md), whose examples were run and whose table rows were checked against the built
library.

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

## Out of Scope

**Deferred** items are planned for a later feature; **excluded** items are not planned at all.

- Async guards, an async query, and what a synchronous query does when it meets an async guard — **deferred** to Async, cancellation and error policies. The agreed direction is that an async query returns the same `TriggerEvaluation`, and the synchronous one throws.
- The `Throw`/`Observe` error policy — **deferred** to Async, cancellation and error policies.
- Superstates and substates: containment in `IsInState`, inherited triggers in evaluations, parents and children in the definition — **deferred** to Hierarchical states.
- Mermaid, D2 and text output — **deferred** to Diagram export and reports.
- Timestamps — **deferred** to Timers, timeouts and external state.
- Queries that are safe while another thread fires — **deferred** to Concurrency, performance and release readiness.
- A stream of every guard evaluated while firing, passed or failed — **deferred**, with no feature named: added beside `Blocked` when somebody needs to trace guards that passed.

## Known Risks and Accepted Limitations

- **A query can stop a source** — a trigger that arrives through `FireFrom` while another thread runs a query fails, and with nobody subscribed to `Errors` that usually ends the source (C5). Accepted because two overlapping sources already behave this way; the documentation shows how to serialise access.
- **The stream can be out of date** — after data changes without a trigger (D5), and after a fault (D7). Accepted because the machine cannot see the first, and evaluating guards while reporting a failure would complicate the second. A query is always current.
- **Guards run more often** — once more for each trigger while `TriggerEvaluations` has a subscriber. Accepted, and documented, because an answer can only come from running them.
- **Long source text** — an action of several lines without a description is described by all of them. Accepted for one rule across guards and actions; a written description replaces it.

## Assumptions

- `[CallerArgumentExpression]` works for a second parameter of the same method, as it does for the guard description today.

## Decisions Carried Into This Document

| Decision | Resolution | ADR |
| -------- | ---------- | --- |
| Rules for running guards outside a firing | The same as during one: no overlap, exceptions unwrapped, no asking from a guard. Rejected: a firing that waits for a query | [ADR-0009](../adr/ADR-0009-asking-about-a-trigger-runs-its-guards-under-the-rules-of-a-firing.md) |
| What describes the configuration, and how it grows | A typed immutable snapshot, the only source for diagrams and reports, with listed destinations enforced | [ADR-0010](../adr/ADR-0010-a-machine-describes-its-configuration-as-a-typed-immutable-snapshot.md) |
| A guard that needs a payload nobody supplied | Reported as depending on its payload. Rejected: counting the trigger as permitted; leaving it out | — |
| What the query returns | Every registered trigger with its status and reasons, not only the permitted ones | — |
| Asking about one trigger | The same evaluation type; no `bool` form | — |
| A trigger with no registration | A status of its own, not an exception | — |
| Names | `EvaluateTriggers`, `EvaluateTrigger`, `TriggerEvaluation`, `TriggerStatus`, `TriggerEvaluations`, `Blocked`, `IsInState`, `GetDefinition`. Rejected: `GetInfo`, which is generic and could as well include the current state; `GetDescription`, which sounds like text and is the word used for a guard or an action; `GetConfiguration`, which may suggest the `StateConfiguration` that `Configure` returns; `GetConfigurationInfo` | — |
| When the stream is notified | After each trigger that ran, once its actions are done, and only when that subscriber's list changed | — |
| Data that changes without a trigger | Not noticed; the consumer queries again. No refresh method | — |
| A trigger fired from the first list | Queued until that list is delivered, then run before `Subscribe` returns. Rejected: running it at once, as `States` does, because a second list could arrive while the first is being handled | — |
| Configuring while a query runs | Throws. Rejected: documenting it as unsupported, with no check | — |
| Equality of definitions | By content, so a test can compare them directly. Rejected: leaving it by reference | — |
| Reporting refusals | A stream of blocked results, from sources as well as `Fire`. The stream of every guard is deferred. Rejected: leaving out triggers from sources, which are the ones with no caller to return a result to | — |
| Failed guards of an accepted trigger | Not reported | — |
| `IsInState` before nested states exist | Added now, so code that uses it stays right | — |
| Possible states of a dynamic destination | Optional, added now. Leaving it for later was recommended first and rejected: the definition would have transitions that lead nowhere, and the change is easiest before a release | [ADR-0010](../adr/ADR-0010-a-machine-describes-its-configuration-as-a-typed-immutable-snapshot.md) |
| Describing actions | Added now, defaulting to source text. Deferring it to Diagram export was recommended first and rejected: no version has been released, so it is least disruptive now | — |
| How the optional extras are passed | Optional arguments, passed by name in samples and documentation. Rejected: descriptor records, which could not replace the strings the source-text default needs; an options record for destinations only, which would mean two styles | — |
| A transition's kind in the definition | An enum of its own, because `TransitionKind` describes a firing | — |
| Benchmarks | Two added; no requirement | — |
| Samples | Three small new ones | — |

## Effect on Earlier Documents

| Document | What changes | Amendment |
| -------- | ------------ | --------- |
| [PRD-0003](PRD-0003-observable-surface.md) | B4 and E3 say that a blocked result never appears on a stream, and that one from an input is reported nowhere: it now appears on `Blocked`. C3 says that subscribing is safe from any thread: `TriggerEvaluations` is the exception | AM-1 |
| [ADR-0008](../adr/ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md) | One of its rules says a blocked result from an input "is not reported anywhere". A dated clarification says that it now appears on `Blocked`, is still not a failure, and still does nothing to the source. The decision is unchanged | Dated clarification, at delivery |
| [ADR-0004](../adr/ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md) | Nothing becomes wrong. Its background expects blocked triggers on a guard-result stream; `Blocked` is that stream in a narrower form | None |
| [ADR-0007](../adr/ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md) | Nothing becomes wrong: the two new streams add fixed points and follow its rules | None |
| [PRD-0002](PRD-0002-core-transitions.md) | Nothing becomes wrong: a dynamic permit with no list behaves as it says | None |

## Open Questions

- **Can `TriggerEvaluations` be evaluated when a guard is async?** — Its guards run inside a synchronous firing. Left to Async, cancellation and error policies, which decides how async firing works.

## Manual Test Plan

### Setup

1. Run `pwsh ./consumer.ps1` on the delivery branch ([packaging.md](../standards/packaging.md) rule 10) and create a project outside the repository, named **the consumer** below. The readme that ships in the package is then at `~/.nuget/packages/rxstatemachine/<version>/README.md`, where `~` is your user folder. Its source is `src/RxStateMachine/README.md`.

### A. Consuming the package

- **A1 — The readme example.** In the package readme, under "Asking what is allowed", copy the first two C# blocks (the program, then the types it uses) into the consumer's `Program.cs`, replacing what is there, and run it. The third C# block is part of the sample and does not run on its own.
  Expected: it builds with no warnings and prints what the readme says.
- **A2 — IntelliSense.** A1 uses only some of the new members, so add these lines to its `Program.cs`, after the last `Console.WriteLine` and before the type declarations:

  ```csharp
  wizard.Configure(WizardStep.Details)
      .PermitDynamicIf(WizardTrigger.Submit, () => WizardStep.Submitted, () => isTermsAccepted,
          guardDescription: "the terms must be accepted", possibleDestinations: [WizardStep.Submitted]);

  foreach (var evaluation in wizard.EvaluateTriggers())
  {
      Console.WriteLine($"{evaluation.Trigger}: {evaluation.Status}");
  }

  using var watching = wizard.TriggerEvaluations.Subscribe(evaluations => Console.WriteLine($"{evaluations.Count} triggers"));
  using var refusals = wizard.Blocked.Subscribe(transition => Console.WriteLine($"{transition.Trigger} was blocked."));

  Console.WriteLine($"In Details: {wizard.IsInState(WizardStep.Details)}");
  Console.WriteLine($"{wizard.GetDefinition().States.Count} states");

  TriggerStatus[] statuses = [TriggerStatus.Permitted, TriggerStatus.Blocked, TriggerStatus.DependsOnPayload, TriggerStatus.Unhandled];
  Console.WriteLine($"{statuses.Length} statuses");
  ```

  Then hover over `EvaluateTrigger` (in A1's code), `EvaluateTriggers`, `TriggerEvaluations`, `Blocked`, `IsInState`, `GetDefinition` and each `TriggerStatus` value, and read the parameters of `PermitDynamicIf` as you retype its opening bracket.
  Expected: the four methods say what they answer, what runs, from where they may be called and which exceptions they throw; the editor lists the exception types only, not when each is thrown. The two streams say when they notify, whether they start with a value and when they complete. Each status says what it means. The optional parameters of `PermitDynamicIf` are clear enough to pass by name.
- **A3 — Default action description.** Add these lines after those of A2, and run the program:

  ```csharp
  wizard.Configure(WizardStep.Submitted).OnEntry(() => Console.WriteLine("Thank you."));

  var submitted = wizard.GetDefinition().States.Single(state => state.State == WizardStep.Submitted);
  Console.WriteLine(submitted.EntryActions[0].Description);
  ```

  Expected: the last line printed is the action's source text, `() => Console.WriteLine("Thank you.")`.

### B. Documentation

- **B1 — Explanation page.** Read `docs/explanation/introspection.md` and the corrected pages from `docs/README.md`.
  Expected: links resolve, diagrams render, and no page still says that a blocked trigger from a source leaves no trace. Someone who has not read this document can predict each table's answers from the examples and rules on the page.
- **B2 — Samples.** Read the three new readmes from `samples/README.md`, and run each sample.
  Expected: each readme makes sense before its source is opened, and the MachineReport output is readable.

### Cleanup

- Delete the consumer's folder.

### Results

| ID | Scenario | Result | Notes |
| -- | -------- | ------ | ----- |
| A1 | Consuming the package | Pass | The readme's example could not be run as pasted, so it was made complete first; the step now says which blocks to copy and where the readme is |
| A2 | Consuming the package | Pass | A1's code uses only one of the new members; the step now gives the rest, and expects only what an editor shows. An editor lists exception types without when each is thrown, so the evaluation methods now say in their remarks from where they may be called |
| A3 | Consuming the package | Pass | The step now gives its code |
| B1 | Documentation | Pass | |
| B2 | Documentation | Pass | |

## Amendments

Append-only, oldest first. The text above is this document as approved; read it through these entries.
Each entry: `### AM-n — <yyyy-mm-dd> — <Superseded | Obsoleted | Corrected | Clarified>`, then what
changed, which requirement IDs it affects, and the PRD or ADR that caused it.

### AM-1 — 2027-01-01 — Superseded

By [documentation.md](../standards/documentation.md) rule 6, which keeps Getting started in both readmes to one example and one table.

- **J5:** neither readme has the excerpt from the WizardButtons sample any more. The table links to that sample and to the introspection page. Manual test A1 used the excerpt, so it can no longer be repeated as written.

## Verification Evidence

Each fault was injected on 2027-01-01 against the finished library code (`3202808`), one at a time in a copy of the repository,
and the whole test project was run on `net10.0`. Only XML documentation has changed in the library since. The full suite of 763
tests passes unbroken on `net10.0` and `net11.0`. Coverage of the library is 100% of branches and 99.8% of lines; the two
uncovered lines predate this feature and are closing braces after a statement that always throws. One method is excluded from
coverage, with its reason in the code: the `OnError` of the observer inside `TriggerEvaluations`, which no stream calls.

### Deliberately broken, one at a time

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

### What the evidence cannot show

- The first two faults ended the test run early, so how many tests would have failed is not known. Each fails at least one named test.
- The stress test for overlapping calls depends on threads meeting. The other tests of an overlap use signals, so they do not.
- The faults were run on Windows and on `net10.0` only, through the test project rather than the whole `build.ps1`.
- No fault was injected for the equality of the definition's types, disposal during a query, `IsInState` or the documentation. Each has tests, `docs-check` or a manual scenario, but those were not shown to fail at the close. Each new sample was broken once during delivery, and each then exited with a non-zero code.
- What the FAQ says about Stateless was checked by running version 5.21.0. What it says about ReactiveUI was checked against its source only.
- The timings and allocated bytes are one machine's, and no latency or allocation requirement applies.
