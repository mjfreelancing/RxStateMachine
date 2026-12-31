# FAQ and known differences

Short answers to common questions, and the places where RxStateMachine may not do what you expect if you know another
library. Each answer links to the page that explains it in full. The other libraries made choices that suit what they
are for; this page only says where ours differ, and why.

- [Coming from Stateless](#coming-from-stateless)
- [Coming from Rx.NET](#coming-from-rxnet)
- [Coming from ReactiveUI](#coming-from-reactiveui)
- [Things that may surprise anyone](#things-that-may-surprise-anyone)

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
in Stateless. See [The four streams](observable-surface.md#the-four-streams).

### Where is `FiringMode.Queued`?

It is how the machine always works. A trigger fired from an action waits until the current one has finished, as with
`FiringMode.Queued`, which is also the default in Stateless; there is no immediate mode. `Fire` returns a result of kind
`Queued`, and when a trigger fails, the ones queued behind it are discarded. It does not make the machine safe to fire
from several threads at once. See [Triggers fired from actions](transitions.md#triggers-fired-from-actions).

### Is `States` the list of states?

No. It is a stream of the state the machine is in: the current one, then each change. In Stateless, `GetInfo().States`
describes the configured states. There is no equivalent of that here yet.
See [The four streams](observable-surface.md#the-four-streams).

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

### What if a subscriber throws on the first value of `States`?

The exception leaves `Subscribe`, and it is not subscribed. A `BehaviorSubject` keeps it, although the caller never
received a subscription to dispose. We remove it, because nobody could.
See [Subscribers that throw](error-handling.md#subscribers-that-throw).

### Which streams replay?

Only `States`, and only the current state. The others start with whatever happens next, because an old transition or
failure would look like a new one. See [The four streams](observable-surface.md#the-four-streams).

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

### Is `FireFrom` like `InvokeCommand`?

Very much so. Both return an `IDisposable` that stops the connection, both drop a refused value without a trace, and both
rethrow a source's error on the thread that raised it. The difference is what happens to a value that arrives too soon.
A command cannot run again while it is running, so `InvokeCommand` drops the value. The machine finishes each trigger
before the source continues, so one source never loses any; a value from another thread that overlaps is a failure, not a
silent drop. See [Triggers from observables](observable-surface.md#triggers-from-observables).

## Things that may surprise anyone

### Can a subscriber stop a transition?

Yes, by throwing: the exception leaves `Fire`, and the entry actions do not run. The state has changed by then, but when
the subscriber was watching `Transitioned`, subscribers to `States` miss that change until the next one. Catch
exceptions inside a subscriber that should not have this power.
See [Subscribers that throw](error-handling.md#subscribers-that-throw).

### Why did my source stop after one bad trigger?

Nobody was subscribed to `Errors`, so the exception was thrown back into the source, and that usually ends it. Subscribe
to `Errors` before you connect the source. The [PaymentMessages sample](../../samples/PaymentMessages/README.md) shows
both. See [With nobody subscribed](error-handling.md#with-nobody-subscribed).

### Why does nothing happen when a source's trigger is blocked?

A blocked trigger is not a failure, and with `FireFrom` there is no caller to return the result to, so it leaves no trace.
To find out about it, subscribe to the source yourself, call `Fire` and look at the result. The
[StreamComparison sample](../../samples/StreamComparison/README.md) shows what each stream reports.
See [Triggers from observables](observable-surface.md#triggers-from-observables).

### Why is my failure not on `Errors`?

It came from a call to `Fire`, which throws to its caller. `Errors` is only for triggers that have no caller.
See [With a subscriber to Errors](error-handling.md#with-a-subscriber-to-errors).

### Why does `Transitioned` report a transition when the state did not change?

It was a reentry: the machine left the state and entered it again. Filter with `IsReentry`, or subscribe to `States`, which
reports only changes.
See [The four streams](observable-surface.md#the-four-streams).

### Why do some triggers fail when they arrive on several threads?

The machine does not queue triggers from other threads, and one that overlaps another fails. Give every source the same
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

### Why is `Fire` slow?

Actions and subscribers run inside it. Move a slow subscriber to another thread with `ObserveOn`, as the
[SlowDisplay sample](../../samples/SlowDisplay/README.md) does.
See [Slow subscribers](observable-surface.md#slow-subscribers).
