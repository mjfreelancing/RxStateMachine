# Changelog

All notable changes to RxStateMachine are recorded in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project
adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- `StateMachine<TState, TTrigger>`, created in an initial state, with `State`, `Configure` and `Fire`. Any
  non-nullable type can be a state or a trigger; both are compared with their default equality.
- `StateConfiguration<TState, TTrigger>.Permit`, which moves the machine to a fixed state when a trigger is
  fired. A permit to the state's own source, or a second permit for the same trigger, throws when it is
  configured.
- `Fire` returns a `Transition<TState, TTrigger>` with the source, destination, trigger, kind
  (`TransitionKind.Transitioned`), payload and failed guards. A trigger the current state has no
  registration for throws `InvalidOperationException` and leaves the state unchanged.
- Configuration closes at the first trigger fired with valid arguments; configuring after that throws. A call
  rejected for its arguments leaves configuration open.
- `StateConfiguration<TState, TTrigger>.PermitIf`, a permit that applies only when its guard passes. A
  trigger can have several guarded permits; they are evaluated in registration order and the first that
  passes wins. A guard is described by its own source text unless a description is given.
- `StateConfiguration<TState, TTrigger>.PermitOtherwise`, the fallback used when none of a trigger's guards
  passes.
- A trigger whose guards all fail, with no fallback, returns a `TransitionKind.Blocked` result listing the
  failed guards and leaves the state unchanged. An exception thrown by a guard propagates unchanged.
- A trigger with an unguarded permit cannot also have a guarded permit or a fallback; configuring one
  throws.
- `OnEntry`, `OnExit` and `OnEntryFrom` actions on a state, and a transition action on `Permit`, `PermitIf`
  and `PermitOtherwise`. Each takes an `Action`, or an `Action<Transition<TState, TTrigger>>` that receives
  the transition in progress.
- A permitted trigger runs the source's exit actions, the transition action, the commit, the destination's
  entry actions and then its entry actions for that trigger, each kind in registration order. An action
  that throws propagates unchanged and skips the rest: before the commit the state is unchanged, after it
  the machine stays in the destination. Creating a machine runs no entry action.
- `PermitReentry` and `PermitReentryIf`, which leave a state and enter it again: the exit and entry actions
  run, and the result's kind is `TransitionKind.Reentered`.
- `InternalTransition` and `InternalTransitionIf`, which handle a trigger without leaving the state: only
  the registration's own action runs, if it has one, and the result's kind is `TransitionKind.Internal`.
  With no action, the trigger is accepted and ignored.
- `PermitDynamic` and `PermitDynamicIf`, which move the machine to the state a function selects when the
  trigger is fired. The function is called after the guards and before any action; when it selects the
  current state, the machine re-enters it. An exception it throws propagates and leaves the state
  unchanged, and so does a destination of `null`, which throws `InvalidOperationException`.
- An optional `possibleDestinations` argument on `PermitDynamic` and `PermitDynamicIf`: the states the function can
  return. An empty list, or one containing `null`, throws `ArgumentException` when it is configured. Once given, a
  function that returns any other state throws `InvalidOperationException` before any action, and the state is
  unchanged.
- Guarded registrations of every kind share one guard list per trigger, evaluated in registration order.
- `StateMachine<TState, TTrigger>.SetTriggerPayload<TPayload>`, which declares a trigger's payload type once and
  returns a `TriggerWithPayload<TTrigger, TPayload>` descriptor, and `Fire(descriptor, payload)`. The result
  carries the payload. A payload is never `null`.
- Overloads of `Permit`, `PermitIf`, `PermitOtherwise`, `PermitReentryIf`, `InternalTransition`,
  `InternalTransitionIf`, `PermitDynamic`, `PermitDynamicIf` and `OnEntryFrom` that take the descriptor and
  give guards, actions and destination functions the payload typed. Each action has an `Action<TPayload>`
  form and one that also receives the transition. A registration that ignores the payload names the plain
  trigger.
- Firing a declared trigger without its payload, or with a payload of another type, or an undeclared one with
  a payload, throws `ArgumentException` before any guard runs and leaves the state unchanged. Declaring a
  trigger's payload type again with a different type, or after the first trigger is fired, throws
  `InvalidOperationException`.
- Triggers run to completion. A trigger fired from inside an action is queued and returns a
  `TransitionKind.Queued` result; queued triggers run in firing order, in a loop, after the current firing's
  last entry action and before the outermost `Fire` returns, which returns the transition for its own
  trigger. A queued trigger that is unhandled or faults throws from the outermost `Fire` and discards the
  triggers queued behind it.
- Firing from a guard or a dynamic-destination function, or from another thread while a firing is in
  progress, throws `InvalidOperationException`. The machine is not thread-safe; calls from different threads
  that do not overlap are allowed.
- `StateMachine<TState, TTrigger>.States`, an observable that gives a new subscriber the current state and then
  each change, and `Transitioned` and `TransitionCompleted`, observables of the transitions that changed or
  re-entered a state. Subscribers are notified on the firing thread before `Fire` returns: `Transitioned` and
  then `States` when the state becomes the destination, and `TransitionCompleted` after the last entry action.
- A subscriber to a stream behaves as an action does: a trigger it fires is queued, and an exception it throws
  leaves `Fire` unchanged and skips the rest of the firing. A new subscriber to `States` that throws on the
  current state is not subscribed. Subscribing to these streams and unsubscribing are safe from any thread.
- `StateMachine<TState, TTrigger>.FireFrom`, which connects an observable of triggers, or of payloads for one
  trigger, and fires each element as `Fire` would. It returns an `IDisposable` that stops that input only. A
  source's error is thrown on the thread that raised it and ends the input; its completion ends the input
  silently.
- `StateMachine<TState, TTrigger>.Errors`, an observable of `StateMachineError<TState, TTrigger>`: the trigger,
  payload, state and exception of each failure of a trigger that came from a connected source. While it has a
  subscriber the source stays connected; while it has none, the exception is thrown back into the source. A
  failure of `Fire` is thrown to its caller.
- `StateMachine<TState, TTrigger>` is `IDisposable`. Disposing it ends every input and completes every stream, and
  never throws; during a firing it takes effect when the current trigger finishes, and discards the triggers
  still queued. Firing, connecting a source, configuring, reading `State` and subscribing to a stream then
  throw `ObjectDisposedException`.
- `Transition<TState, TTrigger>.IsReentry`, `true` exactly when the kind is `TransitionKind.Reentered`.
- `StateMachine<TState, TTrigger>.EvaluateTriggers`, which says what the machine would do with each trigger the current
  state registers, and `EvaluateTrigger`, which asks about one, with or without its payload. Neither fires a trigger,
  runs an action or closes configuration. Each `TriggerEvaluation<TTrigger>` has a `TriggerStatus` (`Permitted`,
  `Blocked`, `DependsOnPayload` or `Unhandled`) and the guards that failed when the trigger is blocked.
- A query can be made from an action or a subscriber. From a guard or a dynamic-destination function, or while another
  thread is firing or running a query, it throws `InvalidOperationException`. While a query runs, firing from another
  thread, configuring a state and declaring a payload type throw it too.
- `StateMachine<TState, TTrigger>.TriggerEvaluations`, an observable of the list `EvaluateTriggers` returns. A new subscriber
  receives the current list, then each list that differs from its last one, after a trigger that moved the machine,
  re-entered a state or ran an internal transition. No guard runs for it while nobody is subscribed. Unlike the other
  streams, it cannot be subscribed to from a guard, or while another thread is firing or running a query.
- `StateMachine<TState, TTrigger>.Blocked`, an observable of the triggers that were blocked, with the guards that failed,
  whether fired by `Fire`, by a connected source or from the queue. A blocked trigger is still not a failure.
- `StateMachine<TState, TTrigger>.IsInState`, which says whether the machine is in a state.
- `StateMachine<TState, TTrigger>.GetDefinition`, which returns a `StateMachineDefinition<TState, TTrigger>`: a read-only
  snapshot of the initial state, the states with their transitions, and the triggers with their payload types. Each
  transition has its trigger, kind, destinations, guard, action and whether it is the fallback, and each state has its
  entry actions, with the trigger each is limited to, and its exit actions. Two definitions with equal
  content are equal. It runs no guard, action or function, and leaves configuration open.
- An optional `actionDescription` argument on every configuration method that takes an action, which says how the definition
  describes it. Without one, the action is described by its source text, as a guard is. A blank description throws.
- The package readme has a getting-started example, an example of watching a machine and driving it from an
  observable, and an example of asking what is allowed. It links to pages that explain transitions, the observable
  surface, failures and asking a machine about itself, and to an FAQ.
- `StateMachine<TState, TTrigger>.FireAsync`, with or without a payload, which fires a trigger and returns a task that gives
  the transition `Fire` would return. A mistake in the call itself is thrown by the call; everything else arrives when the
  task is awaited. The task completes when the trigger and every trigger queued behind it have been processed. From
  inside an action or a subscriber it queues the trigger, as `Fire` does.
- `FireAsync` takes a `CancellationToken`. One that is already cancelled cancels the task: nothing runs, no trigger is queued
  and configuration stays open.
- Cancelling the token before the state changes leaves the state unchanged, even when the running guard, destination function or
  action ignores the token: the machine checks it before each of them, and once more before the state changes. Awaiting the task
  throws `OperationCanceledException`. Afterwards the remaining entry actions run, unless one of them stops because of the token.
- Cancelling the token also discards the queued triggers that have not started. A token given to `FireAsync` from inside a firing,
  `Fire` included, covers only the trigger it queues; cancelling it makes that trigger fail, so the outermost call throws.
- `StateMachine` and `StateMachineError` are in the `RxStateMachine` namespace. The other public types are in
  `RxStateMachine.Configuration` (`StateConfiguration`), `RxStateMachine.Transitions` (`Transition` and `TransitionKind`),
  `RxStateMachine.Triggers` (`TriggerWithPayload`, `TriggerEvaluation` and `TriggerStatus`) and `RxStateMachine.Definitions`
  (the types that describe a machine).
- `OnEntryAsync`, `OnEntryFromAsync` and `OnExitAsync`, which add actions that the machine waits for, and `PermitAsync`,
  `PermitOtherwiseAsync`, `PermitDynamicAsync` and `InternalTransitionAsync`, which do the same for the action of a transition.
  The state does not change until the transition action has finished. Each async action returns a
  `Task` and receives what its synchronous form can receive, followed by the `CancellationToken` given to `FireAsync`. Synchronous
  and async actions can be mixed, and each finishes before the next starts. One that returns `null` instead of a task fails the
  firing.
- `Fire` throws `InvalidOperationException` when the trigger would run an async action, before any action has run. Triggers that
  need none can still be fired with it on the same machine.
- `PermitIfAsync`, `PermitReentryIfAsync` and `InternalTransitionIfAsync`, whose guard, action or both can be async. An async
  guard returns a `Task<bool>` and receives the payload, when its trigger has one, and the `CancellationToken`. Guards still run
  one at a time in registration order, and stop at the first that passes.
- `Fire` and `EvaluateTrigger` throw `InvalidOperationException` when any of the trigger's guards in the current state is async,
  and `EvaluateTriggers` when a guard of any trigger of the state is. No guard has run by then. `TriggerEvaluations` cannot be used
  on a machine with an async guard: subscribing to it throws, and so does configuring such a guard while it has a subscriber.
- `PermitDynamicAsync` with an async destination function, and `PermitDynamicIfAsync`, whose guard, destination function, action or
  any mixture of them can be async. An async destination function returns a `Task<TState>` and receives the payload, when its
  trigger has one, and the `CancellationToken`. It runs once, after the guards and before any action, and not at all when the
  trigger is blocked.
- `Fire` throws `InvalidOperationException` when any of the trigger's destination functions in the current state is async. No guard
  has run by then. `EvaluateTrigger`, `EvaluateTriggers` and `TriggerEvaluations` never call a destination function, so an async
  one does not stop them.
- While `FireAsync` waits, a trigger fired from inside the firing is queued on whichever thread an action resumes, and may itself
  need async work. A call from outside to fire or evaluate a trigger throws `InvalidOperationException` until the task completes,
  even on the thread that started the firing; a trigger from a connected source is reported to `Errors` instead. Work that an
  action started and did not await counts as inside until then, and as outside afterwards.
- `StateMachine<TState, TTrigger>.EvaluateTriggersAsync` and `EvaluateTriggerAsync`, which give the answers of `EvaluateTriggers` and
  `EvaluateTrigger` and wait for async guards. They work on any machine and take a `CancellationToken`, which is checked before each
  guard. A mistake in the call itself is thrown by the call; everything else arrives when the task is awaited.
- Until the task of an async query completes, a call from outside to fire or evaluate a trigger, or to configure the machine, throws
  `InvalidOperationException`; a trigger from a connected source is reported to `Errors` instead.
- An async action can await an async query during `FireAsync`. One query runs at a time; a second one throws. When an action or a
  subscriber returns while a query it started is still running, the firing waits for the query to end and then throws
  `InvalidOperationException`. That includes a query, synchronous or async, made by work that was not awaited, so no two guards
  run at once. During `Fire` an async query answers without waiting, and throws when a guard it asks about is async.
- `GuardDefinition.IsAsync` and `ActionDefinition.IsAsync`, which say whether a guard or an action is async. Two definitions that
  differ only in this are not equal.

### Changed

- A configuration method given an `async` lambda or an `async void` method as a synchronous action, such as
  `OnEntry(async () => ...)`, throws `ArgumentException` and adds nothing. The message names the async method to use. Before, the
  action was accepted and never awaited. An action that discards a task without being `async`, such as `() => SendAsync()`, is
  still accepted.

[Unreleased]: https://github.com/mjfreelancing/RxStateMachine/commits/main/
