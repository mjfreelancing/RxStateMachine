# How failures surface

This page lists every way something can go wrong with a machine, where you will see it, and where it leaves the
machine. It builds on [How transitions work](transitions.md) and
[How the observable surface works](observable-surface.md).

One idea runs through all of it: a failure goes to whoever can act on it. Code that calls `Fire` gets an
exception. A trigger that came from an observable has no such caller, so its failure is reported on `Errors`, or
thrown back into the source when nobody is subscribed. Nothing is swallowed, with one exception that is
[described below](#a-subscriber-that-throws-while-completing).

```mermaid
flowchart TD
    Failure[A trigger fails] --> Origin{"Where did the trigger come from?"}
    Origin -- "an observable" --> Watched{"Does Errors have a subscriber?"}
    Origin -- "an action or a subscriber fired it" --> First["Ask the same about the trigger that started it all"]
    First --> Origin
    Watched -- yes --> Errors["It is reported on Errors, and the source stays connected"]
    Watched -- no --> Queued{"Was a call to Fire already running?"}
    Queued -- no --> Source["The exception is thrown back into the source"]
    Queued -- yes --> Caller["The exception leaves the outermost Fire"]
    Origin -- "a call to Fire" --> Caller
```

| What went wrong | Where you see it |
| --------------- | ---------------- |
| [No guard passed](#a-blocked-trigger) | A result of kind `Blocked`; not a failure |
| [The state does not handle the trigger](#an-unhandled-trigger) | `InvalidOperationException` |
| [Your guard, action or destination function threw](#your-code-throws) | Your exception, unchanged |
| [A subscriber threw](#subscribers-that-throw) | Your exception, unchanged |
| [The call itself was wrong](#a-call-the-machine-rejects) | `ArgumentException` or `InvalidOperationException` |
| [A trigger from an observable failed](#triggers-from-observables) | `Errors`, or the source |
| [A source failed](#a-source-that-fails) | The source's exception, on the thread that raised it |
| [A subscriber threw while completing](#a-subscriber-that-throws-while-completing) | Nowhere: it is ignored |
| [The machine is disposed](#after-disposal) | `ObjectDisposedException` |

## Calling Fire

### A blocked trigger

When a trigger's guards all fail and there is no fallback, `Fire` returns a result. It does not throw, because
being refused is something your program should expect:

```csharp
var result = order.Fire(OrderTrigger.Submit);

if (result.Kind == TransitionKind.Blocked)
{
    Console.WriteLine($"Not yet: {string.Join(", ", result.FailedGuards)}");
}
```

Nothing ran, and the state is unchanged. A trigger from an observable has no caller to return the result to, so subscribe to
`Blocked`, which reports every refusal wherever the trigger came from
([When a trigger is refused](introspection.md#when-a-trigger-is-refused)).

### An unhandled trigger

When the current state has no registration at all for the trigger, `Fire` throws `InvalidOperationException`. The
message names the state and the trigger, and says how to permit it. This is usually a gap in the configuration:

```csharp
order.Fire(OrderTrigger.Ship); // throws: a draft order has no registration for Ship
```

To accept a trigger and do nothing, [register an internal transition](transitions.md#ignoring-a-trigger).

### Your code throws

An exception from a guard, a destination function or an action leaves `Fire` unchanged: the same instance, not
wrapped. The rest of the firing is skipped, and nothing that already ran is undone. Where the machine is left
depends on whether it had reached the destination:

| What threw | `State` | `Transitioned` and `States` | `TransitionCompleted` |
| ---------- | ------- | --------------------------- | --------------------- |
| A guard, a destination function, an exit action or the transition action | The source | Not notified | Not notified |
| An entry action | The destination | Already notified | Not notified |

A destination function that returns `null`, or a state missing from the possible destinations it was given, counts as one that
threw: `Fire` throws `InvalidOperationException`, and the state is the source
([A dynamic destination](transitions.md#a-dynamic-destination)).

```csharp
try
{
    order.Fire(OrderTrigger.Submit);
}
catch (TimeoutException)
{
    Console.WriteLine($"The order is {order.State}.");
}
```

[The state after a fault](transitions.md#the-state-after-a-fault) has diagrams of both. The machine is ready for the
next trigger either way.

### A queued trigger fails

A trigger fired from an action or a subscriber runs after the current one, so the call that queued it has already
returned. Its failure leaves the outermost `Fire`, and any triggers queued behind it are discarded. What the
triggers before it did stays done, so `Fire` can throw although its own trigger succeeded.

### A call the machine rejects

These are mistakes in the calling code. The rejected call runs nothing, and leaves the state as it was:

| The call | What it throws |
| -------- | -------------- |
| A `null` trigger or payload | `ArgumentNullException` |
| A payload that is missing, was not declared or has the wrong type | `ArgumentException` |
| `Fire` from inside a guard or a destination function | `InvalidOperationException` |
| `Fire` while another thread is firing, or asking what a trigger would do | `InvalidOperationException` |
| Configuring after the first trigger, or while the machine is answering a question | `InvalidOperationException` |

For the fourth, make the threads
[take turns](observable-surface.md#sources-that-emit-on-several-threads). Asking has the same rules as firing;
[Where you can ask from](introspection.md#where-you-can-ask-from) lists them.

## Subscribers that throw

A subscriber that throws has the same effect as an action that throws: the exception leaves `Fire` unchanged, and
the rest of the firing is skipped. `State` is already the destination, except for a subscriber to `Blocked`: nothing moved, so
it is unchanged.

```csharp
using var saving = order.Transitioned.Subscribe(transition => Save(transition)); // if Save throws, Fire throws
```

- The subscribers after it are not told about that transition. When it was watching `Transitioned` or `States`, the entry
  actions do not run either; subscribers to `TransitionCompleted` and `TriggerEvaluations` are notified after them.
- `Transitioned` is notified before `States`, so when a subscriber to `Transitioned` throws, subscribers to
  `States` miss that change. They receive the next one; `State`, and a new subscriber to `States`, are correct
  throughout.
- The subscriber that threw stays subscribed. One behind an operator such as `Where` or `Select` does not, because
  Rx ends a chain of operators when its subscriber throws.

When a subscriber should not be able to stop the machine, catch the exception inside it:

```csharp
using var saving = order.Transitioned.Subscribe(transition =>
{
    try
    {
        Save(transition);
    }
    catch (IOException exception)
    {
        Log(exception);
    }
});
```

A new subscriber to `States` or `TriggerEvaluations` is given a value while it subscribes. If it throws then, the exception
leaves `Subscribe`, and it is not subscribed: you never received a subscription that you could dispose.

While `TriggerEvaluations` has a subscriber, a guard can also throw after a transition has finished, and `Fire` then throws
although its own trigger succeeded
([A guard that throws while the list is made](introspection.md#a-guard-that-throws-while-the-list-is-made)).

## Triggers from observables

### With a subscriber to Errors

A trigger that fails is reported with everything needed to log it or set it aside: the trigger, its payload, the
state the machine was in, and the exception. The source stays connected, and its next value is processed as usual.

```csharp
using var failures = order.Errors.Subscribe(error =>
    Console.WriteLine($"{error.Trigger} failed in {error.State}: {error.Exception.Message}"));

using var input = order.FireFrom(triggers);
```

`Errors` reports every failure described under [Calling Fire](#calling-fire), and a subscriber that throws, when
the trigger came from a source. When an action fires a trigger of its own, that one is reported
too if a source's trigger started it all. `Errors` does not report:

- a blocked trigger, which is not a failure and is reported on `Blocked`;
- a failure of a call to `Fire`, which is thrown to its caller;
- an error of the source itself ([below](#a-source-that-fails)).

Triggers queued behind the failed one are discarded before it is reported. A subscriber to `Errors` can therefore
fire a trigger to recover, and it runs next:

```csharp
using var recovery = order.Errors.Subscribe(_ => order.Fire(OrderTrigger.Cancel));
```

There is one case where it cannot: when the failure was that another thread is using the machine, `Fire` throws for the
same reason.

An exception thrown by a subscriber to `Errors` is thrown into the source, and is not reported again.

### With nobody subscribed

The exception is thrown back into the source instead, with its original stack trace, so that a failure is never lost.
For most sources that is the end: Rx ends a chain of operators when its subscriber throws, and later values never
arrive. A plain `Subject` connected directly is an exception; its caller gets the exception, and it stays connected.

When a source emits while it is being connected, the exception leaves `FireFrom`, and that input ends:

```csharp
try
{
    order.FireFrom(pay, payments);
}
catch (FormatException exception)
{
    Log(exception);
}
```

A trigger that a source queued from inside a call to `Fire` is the other special case. By the time it fails the source
has moved on, so the exception leaves that `Fire`.

For anything that should keep running, subscribe to `Errors` before connecting the source. The
[PaymentMessages sample](../../samples/PaymentMessages/README.md) sends the same bad message both ways.

A `null` trigger is always thrown back into the source, because an error could not say which trigger failed.

### A source that fails

When the source itself fails, its error is thrown on the thread that raised it, with its original stack trace, and that
input ends. It does not appear on `Errors`: no trigger failed, and the machine cannot reconnect a source it did not
create. Other inputs carry on.

Handle it on the source, before connecting it:

```csharp
using var logged = order.FireFrom(triggers.Do(_ => { }, error => Log(error))); // logs the error, which is still thrown
using var replaced = order.FireFrom(triggers.Catch(fallbackTriggers));         // continues with another source
using var retried = order.FireFrom(triggers.Retry(3));                         // subscribes again, three attempts in all
```

## A subscriber that throws while completing

Disposing a machine completes its streams, and an exception thrown by a subscriber at that moment is ignored. The
remaining subscribers still complete.

It is the only failure the machine keeps to itself, and there is a reason. `Dispose` often runs at the end of a `using`
block, where a second exception would replace the one that is already on its way. It may also take effect at the end of
a `Fire` that succeeded, and that call should not fail because of it.

This matters most for operators that do their work on completion. `Buffer` passes on its last batch then, and `ToList`
its only result, so a handler that throws there fails without a trace. Catch the exception in the handler:

```csharp
using var auditing = order.Transitioned.Buffer(10).Subscribe(batch =>
{
    try
    {
        SaveAll(batch);
    }
    catch (IOException exception)
    {
        Log(exception); // the last batch arrives while the machine is disposed, so nobody else would see this
    }
});
```

The [AuditLog sample](../../samples/AuditLog/README.md) fails to save its last batch at exactly that point.

An exception thrown by a source while the machine disconnects it is ignored for the same reason.

## After disposal

A disposed machine cannot be used. Firing a trigger, connecting a source, configuring, reading `State`, asking about
triggers or the definition, and subscribing to a stream all throw `ObjectDisposedException`:

```csharp
order.Dispose();
order.Fire(OrderTrigger.Submit); // throws ObjectDisposedException
```

`Dispose` itself never throws. A value that arrives late from a source is ignored.

## Where the rules are decided

- [ADR-0004](../adr/ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md): blocked is a result; unhandled
  triggers and faults throw.
- [ADR-0007](../adr/ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md): a subscriber's exception
  propagates as an action's does.
- [ADR-0008](../adr/ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md): where the failures of
  triggers from observables go.
