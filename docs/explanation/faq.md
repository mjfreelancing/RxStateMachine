# FAQ and known differences

Short answers to common questions, and the places where RxStateMachine may not do what you expect if you know another
library. Each answer links to the page that explains it in full. The other libraries made choices that suit what they
are for; this page only says where ours differ, and why.

- [Coming from Stateless](#coming-from-stateless)
- [Coming from Rx.NET](#coming-from-rxnet)
- [Coming from ReactiveUI](#coming-from-reactiveui)
- [Things that may surprise you](#things-that-may-surprise-you)

## Coming from Stateless

[Stateless](https://github.com/dotnet-state-machine/stateless) is an established .NET state machine library, and much of
the configuration here will look familiar.

### Why does a refused trigger not throw?

When every guard fails, `Fire` returns a result of kind `Blocked` that lists the guards. By default Stateless throws,
naming the unmet guards, unless you configure `OnUnhandledTrigger`. Here, being refused is an expected outcome and a
trigger the state does not know is a mistake, so only the second throws.
See [Outcomes and failures](transitions.md#outcomes-and-failures).

### Does `Transitioned` include reentry?

The `Transitioned` stream does, as `OnTransitioned` does. The result kind `Transitioned` does not: a reentry has the kind
`Reentered`, so that `Transitioned` always means the state changed. `IsReentry` is available on every transition, as it is
in Stateless. See [The streams](observable-surface.md#the-streams).

### Where are `CanFire`, `GetPermittedTriggers` and `GetInfo`?

| In Stateless | Here |
| ------------ | ---- |
| `CanFire(trigger)` | `EvaluateTrigger(trigger).Status == TriggerStatus.Permitted` |
| `CanFire(trigger, argument)` | `EvaluateTrigger(trigger, payload).Status == TriggerStatus.Permitted` |
| `CanFire(trigger, out var unmetGuards)` | `EvaluateTrigger(trigger).FailedGuards` |
| `GetPermittedTriggers()` | `EvaluateTriggers()`, keeping those that are `Permitted` |
| `GetInfo()` | `GetDefinition()` |

The next three answers say where they differ.

### Why does `EvaluateTrigger` not return `true` or `false`, as `CanFire` does?

There are more than two answers. `CanFire` returns `false` both for a trigger whose guards fail and for one the state does not
know; its `unmetGuards` tells them apart. Here they are `Blocked` and `Unhandled`, because `Fire` treats them differently.

The other difference is a guard that needs an argument when you ask without one. `CanFire` runs it with the default value of the
argument's type, such as `0`. Here the guard is skipped, and the status is `DependsOnPayload`: ask again with the payload.
See [Triggers that carry a payload](introspection.md#triggers-that-carry-a-payload).

### Why does `EvaluateTriggers` list triggers that are not permitted?

So that you can show why. A blocked trigger is in the list with the guards that failed, where `GetPermittedTriggers` leaves it
out. For the permitted ones only:

```csharp
using RxStateMachine.Triggers;

var permitted = order.EvaluateTriggers()
    .Where(evaluation => evaluation.Status == TriggerStatus.Permitted)
    .Select(evaluation => evaluation.Trigger);
```

A trigger with a payload can be `DependsOnPayload`, and is then not in this result. `GetPermittedTriggers` takes one set of
arguments for all the triggers; here you ask about each such trigger with its own payload.
See [What a status means](introspection.md#what-a-status-means).

### Is `GetDefinition` the same as `GetInfo`?

It has the same purpose: both describe the states, transitions, guards and actions. `GetInfo` also covers what Stateless has and
this library does not, such as superstates and activation. Two things differ in what they share:

- **The possible destinations of a dynamic permit.** In Stateless they are documentation: each has a name and a criterion, and the
  function may return another state. Here they are a promise: the machine throws when the function breaks it, and in return the
  definition lists those states among its own.
- **Types.** States and triggers here have your own types rather than `object`, and each trigger lists the type of its payload.

See [What a machine is configured to do](introspection.md#what-a-machine-is-configured-to-do).

### Where is `FiringMode.Queued`?

It is how the machine always works. A trigger fired from an action waits until the current one has finished, as with
`FiringMode.Queued`, which is also the default in Stateless; there is no immediate mode. `Fire` returns a result of kind
`Queued`, and when a trigger fails, the ones queued behind it are discarded. It does not make the machine safe to fire
from several threads at once. See [Triggers fired from actions](transitions.md#triggers-fired-from-actions).

### Is `States` the list of states?

No. It is a stream of the state the machine is in: the current one, then each change. In Stateless, `GetInfo().States`
describes the configured states; here, `GetDefinition().States` does.
See [The streams](observable-surface.md#the-streams).

### Where is `Ignore`?

Use an internal transition with no action. The trigger is accepted, nothing runs, and the result has the kind `Internal`.
See [Ignoring a trigger](transitions.md#ignoring-a-trigger).

## Coming from Rx.NET

The streams are ordinary observables, and every [Rx](https://github.com/dotnet/reactive) operator works on them. These
are the differences from a `Subject` or a `BehaviorSubject`.

### What do subscribers see when the machine is disposed?

They receive `OnCompleted`. A disposed subject releases its subscribers without telling them, which is right for a
low-level building block; a machine has a clear end, so it says so. Using either afterwards throws
`ObjectDisposedException`. See [Disposal](observable-surface.md#disposal).

### Why did my exception in `OnCompleted` disappear?

An exception thrown while a subscriber is completing is ignored, and the remaining subscribers still complete. With a
subject, it reaches whoever called `OnCompleted`. Here that would be `Dispose`, which should never throw. This includes
handlers that `Buffer` and `ToList` call on completion, so let those catch their own failures.
See [A subscriber that throws while completing](error-handling.md#a-subscriber-that-throws-while-completing).

### Does a subscriber that throws stay subscribed?

A direct subscription does, as with a subject. Behind an operator such as `Where` or `Select` it does not, because Rx
ends the whole chain when its subscriber throws. That is how Rx works everywhere, but it can look like the machine went
quiet. See [Subscribers that throw](error-handling.md#subscribers-that-throw).

### What if a subscriber throws on the first value of `States` or `TriggerEvaluations`?

The exception leaves `Subscribe`, and it is not subscribed. A `BehaviorSubject` keeps it, although the caller never
received a subscription to dispose. We remove it, because nobody could.
See [Subscribers that throw](error-handling.md#subscribers-that-throw).

### Which streams replay?

`States` starts with the current state, and `TriggerEvaluations` with what each trigger would do now. That list is made when you
subscribe rather than kept from earlier, so it is never an old one. The others start with whatever happens next, because an old
transition, refusal or failure would look like a new one. See [The streams](observable-surface.md#the-streams).

### Can I subscribe from any thread?

To every stream except one, even while a trigger is being fired. Subscribing to `TriggerEvaluations` runs guards, so it throws
`InvalidOperationException` while another thread is using the machine.
See [Where you can ask from](introspection.md#where-you-can-ask-from).

### Why do `Catch` and `Retry` on a stream do nothing?

No stream ever calls `OnError`, so there is nothing for them to act on. Failures leave `Fire`, or appear as values on
`Errors`. `Catch` and `Retry` are useful on a source, before you connect it with `FireFrom`.
See [A source that fails](error-handling.md#a-source-that-fails).

## Coming from ReactiveUI

[ReactiveUI](https://www.reactiveui.net/)'s `ReactiveCommand` runs work for a user interface, so its choices suit
commands, which may take a while. A machine's triggers are quick and synchronous.

### Is `Errors` like `ThrownExceptions`?

It has the same purpose: subscribe, and failures become values while everything keeps running. There are two differences.
`ThrownExceptions` carries every failure of a command, including one that the caller of `Execute` also sees; `Errors`
carries only the failures of triggers that came from an observable, because `Fire` throws to its caller. And when nobody
is subscribed, ReactiveUI passes the exception to one handler for the whole application, while here it goes back into the
source it came from. See [Triggers from observables](error-handling.md#triggers-from-observables).

### Is `TriggerEvaluations` like `CanExecute`?

Both are streams that keep a button up to date, and both give a new subscriber the current answer. They get the answer from
different places:

| | `CanExecute` on a `ReactiveCommand` | `TriggerEvaluations` |
| --- | --- | --- |
| What it carries | One `bool`, for one command | A list, with a status and reasons for every trigger |
| Who decides | An `IObservable<bool>` that you give the command | The machine's guards |
| When data changes | It follows your observable at once | Nothing is notified until a trigger runs, because a guard is only a function |
| While the work is running | `false`, because a command may take a while | Not affected, because a trigger has finished when `Fire` returns |

The third row is the one to remember. When a form changes without firing a trigger, ask again with `EvaluateTrigger`, as the
[WizardButtons sample](../../samples/WizardButtons/README.md) does.
See [When the list is out of date](introspection.md#when-the-list-is-out-of-date).

### Is `FireFrom` like `InvokeCommand`?

Very much so. Both return an `IDisposable` that stops the connection, both carry on after a refused value, and both
rethrow a source's error on the thread that raised it. The difference is what happens to a value that arrives too soon.
A command cannot run again while it is running, so `InvokeCommand` drops the value. The machine finishes each trigger
before the source continues, so one source never loses any; a value from another thread that overlaps is a failure, not a
silent drop. A refused trigger is reported on `Blocked`. See [Triggers from observables](observable-surface.md#triggers-from-observables).

## Things that may surprise you

### Can a subscriber stop a transition?

Yes, by throwing: the exception leaves `Fire`, and what is left of the transition is skipped. For a subscriber to
`Transitioned` or `States`, that includes the entry actions. The state has changed by then, but when the subscriber was
watching `Transitioned`, subscribers to `States` miss that change until the next one. Catch
exceptions inside a subscriber that should not have this power.
See [Subscribers that throw](error-handling.md#subscribers-that-throw).

### Why did my source stop after one bad trigger?

Nobody was subscribed to `Errors`, so the exception was thrown back into the source, and that usually ends it. Subscribe
to `Errors` before you connect the source. The [PaymentMessages sample](../../samples/PaymentMessages/README.md) shows
both. See [With nobody subscribed](error-handling.md#with-nobody-subscribed).

### Why does nothing happen when a source's trigger is blocked?

A blocked trigger is not a failure, so it is not on `Errors`, and with `FireFrom` there is no caller to return the result to.
Subscribe to `Blocked`, which reports it with the guards that failed. The
[BlockedTriggers sample](../../samples/BlockedTriggers/README.md) logs refusals this way.
See [When a trigger is refused](introspection.md#when-a-trigger-is-refused).

### Why is my button still enabled after the data changed?

`TriggerEvaluations` reports after a trigger has run, and the machine cannot see your data change. Ask again with
`EvaluateTrigger` when you know that it did. See [When the list is out of date](introspection.md#when-the-list-is-out-of-date).

### Why did `Fire` throw although its transition succeeded?

A guard threw while the list for `TriggerEvaluations` was being made, or a trigger queued behind yours failed. The state shows
where the machine is. See [A guard that throws while the list is made](introspection.md#a-guard-that-throws-while-the-list-is-made)
and [A queued trigger fails](error-handling.md#a-queued-trigger-fails).

### Why is my failure not on `Errors`?

It came from a call to `Fire`, which throws to its caller. `Errors` is only for triggers that have no caller.
See [With a subscriber to Errors](error-handling.md#with-a-subscriber-to-errors).

### Why does `Transitioned` report a transition when the state did not change?

It was a reentry: the machine left the state and entered it again. Filter with `IsReentry`, or subscribe to `States`, which
reports only changes.
See [The streams](observable-surface.md#the-streams).

### Why do some triggers fail when they arrive on several threads?

The machine does not queue triggers from other threads, and one that overlaps another, or a question such as
`EvaluateTriggers()`, fails. Give every source the same
lock with `Synchronize(gate)`, or combine them with `Merge`, or move them to one thread with `ObserveOn`. `Synchronize()`
without an argument is not enough, because each source then gets a lock of its own. The
[VenueEntry sample](../../samples/VenueEntry/README.md) uses a shared lock.
See [Sources that emit on several threads](observable-surface.md#sources-that-emit-on-several-threads).

### Why does `ToList` or `LastAsync` never finish?

They wait for the stream to complete, and that happens only when the machine is disposed. Use `Take` or `FirstAsync` for
an earlier end. See [Disposal](observable-surface.md#disposal).

### Why have the streams not completed when `Dispose` returns?

Another thread was firing a trigger. `Dispose` does not wait for it, and the streams complete on that thread when the
trigger finishes. The same happens when you dispose the machine from one of its own actions. The
[AuditLog sample](../../samples/AuditLog/README.md) does that. See [Disposal](observable-surface.md#disposal).

### Why did `Fire` return before my `async` action finished?

An action is not awaited, so an `async` one is on its own once it has to wait, and an exception in it usually ends the
program. Give the waiting a state of its own, and fire another trigger when the work is done.
See [Actions that need to wait](transitions.md#actions-that-need-to-wait).

### Why is `State` not the destination that `Fire` returned?

An action or a subscriber fired another trigger, which ran before `Fire` returned. The result is about your trigger only.
See [Triggers fired from actions](transitions.md#triggers-fired-from-actions).

### Why is my trigger unhandled although I configured the state?

The state you configured may not be equal to the one the machine is in. A string that differs in upper or lower case is another
state, and so is another instance of a class that does not define equality.
See [Which types can be a state](transitions.md#which-types-can-be-a-state).

### Why is `Fire` slow?

Actions and subscribers run inside it. Move a slow subscriber to another thread with `ObserveOn`, as the
[SlowDisplay sample](../../samples/SlowDisplay/README.md) does.
See [Slow subscribers](observable-surface.md#slow-subscribers).
