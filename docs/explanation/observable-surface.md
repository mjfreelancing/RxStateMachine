# How the observable surface works

A machine can be watched and driven through observables. This page explains what each stream carries and when,
what a subscriber may do, how triggers arrive from an observable, and what happens when the machine is
disposed. It builds on [How transitions work](transitions.md). What happens when something throws has a page of
its own, [How failures surface](error-handling.md), and what may surprise you is collected in
[FAQ and known differences](faq.md).

You do not need any of this to use a machine: `Fire` works the same whether or not anybody is watching.

## The streams

| Stream                | What it carries                                              | On subscribing              |
| --------------------- | ------------------------------------------------------------ | --------------------------- |
| `States`              | The machine's state, each time it changes                    | The current state, at once  |
| `Transitioned`        | Each transition or reentry, when the state is reached        | Nothing until the next one  |
| `TransitionCompleted` | The same, once the entry actions have finished               | Nothing until the next one  |
| `Blocked`             | Each trigger that was refused, with the guards that failed   | Nothing until the next one  |
| `TriggerEvaluations`  | What each trigger would do now, each time that changes       | The current list, at once   |
| `Errors`              | Each failure of a trigger that came from an observable       | Nothing until the next one  |

```csharp
using var display = order.States.Subscribe(state => Console.WriteLine($"The order is {state}."));

using var log = order.Transitioned.Subscribe(transition =>
    Console.WriteLine($"{transition.Source} -> {transition.Destination}"));
```

The streams are hot: they report what the machine does, whether or not anybody is subscribed. `States` and
`TriggerEvaluations` start with a value, because a display needs to know where the machine is now and what is allowed;
a transition, a refusal or a failure from the past would look like a new one.

`TriggerEvaluations` differs from the others, because the machine has to run guards to know what to report. No guard
runs for it while nobody is subscribed. [Watching what is allowed](introspection.md#watching-what-is-allowed)
explains it in full, and [When a trigger is refused](introspection.md#when-a-trigger-is-refused) does the same for
`Blocked`.

Not every result of `Fire` is reported:

| Kind           | `States` | `Transitioned` and `TransitionCompleted` | `Blocked` | `TriggerEvaluations` |
| -------------- | -------- | ---------------------------------------- | --------- | -------------------- |
| `Transitioned` | yes      | yes                                      | no        | if the list changed  |
| `Reentered`    | no, because the state did not change | yes          | no        | if the list changed  |
| `Internal`     | no       | no                                       | no        | if the list changed  |
| `Blocked`      | no       | no                                       | yes       | no                   |
| `Queued`       | no       | no; the trigger is reported when it runs | no        | no                   |

`Transitioned` therefore carries reentries as well as moves. Use `IsReentry` to tell them apart:

```csharp
using var moves = order.Transitioned
    .Where(transition => !transition.IsReentry)
    .Subscribe(transition => Console.WriteLine($"Moved to {transition.Destination}."));
```

The [StreamComparison sample](../../samples/StreamComparison/README.md) prints these tables from a running
machine.

## When subscribers are notified

Subscribers are called on the thread that fires the trigger, before `Fire` returns, and always at the same
points in the [order of operations](transitions.md#the-order-of-operations):

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant Actions
    participant Subscribers
    Caller->>Machine: Fire(trigger)
    Machine->>Actions: the source's OnExit actions, then the transition action
    Note over Machine: commit: State = destination
    Machine->>Subscribers: Transitioned
    Machine->>Subscribers: States, if the state changed
    Machine->>Actions: the destination's OnEntry actions, then its OnEntryFrom actions for this trigger
    Machine->>Subscribers: TransitionCompleted
    Machine->>Subscribers: TriggerEvaluations, if the list changed
    Machine-->>Caller: Transition
```

This program prints a line at each of those points. Its entry action also fires a second trigger, `Approve`:

```csharp
var order = new StateMachine<string, string>("Draft");
order.Configure("Draft")
    .OnExit(() => Console.WriteLine($"Exit action, in {order.State}"))
    .Permit("Submit", "Submitted", () => Console.WriteLine($"Transition action, in {order.State}"));
order.Configure("Submitted")
    .OnEntry(() =>
    {
        Console.WriteLine($"Entry action, in {order.State}");
        order.Fire("Approve");
    })
    .Permit("Approve", "Approved");
order.Configure("Approved").Permit("Ship", "Shipped");

using var evaluations = order.TriggerEvaluations.Subscribe(list =>
    Console.WriteLine($"TriggerEvaluations: {string.Join(", ", list.Select(evaluation => evaluation.Trigger))}"));
    
using var completed = order.TransitionCompleted.Subscribe(transition =>
    Console.WriteLine($"TransitionCompleted: {transition.Trigger}"));
    
using var states = order.States.Subscribe(state => Console.WriteLine($"States: {state}"));

using var transitioned = order.Transitioned.Subscribe(transition =>
    Console.WriteLine($"Transitioned: {transition.Trigger}"));

Console.WriteLine("--- Fire(Submit)");
order.Fire("Submit");
Console.WriteLine("--- Fire returned");
```

```text
TriggerEvaluations: Submit
States: Draft
--- Fire(Submit)
Exit action, in Draft
Transition action, in Draft
Transitioned: Submit
States: Submitted
Entry action, in Submitted
TransitionCompleted: Submit
TriggerEvaluations: Approve
Transitioned: Approve
States: Approved
TransitionCompleted: Approve
TriggerEvaluations: Ship
--- Fire returned
```

- The first two lines come from subscribing. The other two streams start with nothing.
- The streams were subscribed to in a different order, and that makes no difference: `Transitioned` still comes before
  `States`, and `TransitionCompleted` before `TriggerEvaluations`.
- The exit and transition actions still see `Draft`. Everything after them sees `Submitted`.
- `Approve` was fired inside the entry action, and all its lines come after the last one for `Submit`. It ran before
  `Fire` returned.

The rules behind that output:

- `State` is already the destination when a subscriber is called.
- A blocked trigger takes none of these steps. Subscribers to `Blocked` are notified once its guards have failed, and
  the state is unchanged.
- `OnEntry` actions run every time the state is entered; `OnEntryFrom` actions only when the trigger they name
  entered it. `TransitionCompleted` comes after both.
- Subscribers to one stream are called in the order they subscribed.
- When an action or a subscriber fires another trigger, that trigger's notifications come when it runs, after
  the current transition has completed.
- `TransitionCompleted` is skipped when an entry action throws, because that transition did not finish.

Because everything happens inside `Fire`, a subscriber that has been told about a change knows that the machine
is there now, and there is nothing to wait for in a test.

### Slow subscribers

The other side of that is that a slow subscriber makes `Fire` slow. Move its work to another thread with
`ObserveOn`:

```csharp
using var displayThread = new EventLoopScheduler();

using var display = order.States
    .ObserveOn(displayThread)
    .Subscribe(state => Redraw(state));
```

`Fire` then returns without waiting. The subscriber still receives everything in order, but by the time it does
the machine may have moved on, so use the value it is given rather than reading `State`. An exception it throws
no longer reaches `Fire`; it is thrown on the scheduler's thread. The
[SlowDisplay sample](../../samples/SlowDisplay/README.md) shows both versions.

## What a subscriber may do

A subscriber behaves as an action does.

- **Fire a trigger.** It is queued, `Fire` returns a result of kind `Queued`, and it runs when the current
  trigger finishes.
- **Throw.** The exception leaves `Fire`, and the rest of the firing is skipped
  ([Subscribers that throw](error-handling.md#subscribers-that-throw)).
- **Subscribe or unsubscribe**, for itself or another. Both are also safe from any other thread, at any time,
  even while a trigger is being fired, with one exception: subscribing to `TriggerEvaluations` runs guards, so it throws
  while another thread is using the machine ([Where you can ask from](introspection.md#where-you-can-ask-from)). A new
  subscriber to `States` receives the current state and then every later change, with none missed or repeated.
- **Ask what is allowed**, with `EvaluateTriggers` or `EvaluateTrigger`. The answer is for the state the machine is in at
  that moment.
- **Dispose the machine.** Disposal waits for the current trigger to finish ([Disposal](#disposal)).

## Triggers from observables

`FireFrom` connects an observable to the machine. Each value it emits is fired, as if you had called `Fire`:

```csharp
using var input = order.FireFrom(triggers);
```

When the trigger carries a payload, connect an observable of payloads instead:

```csharp
using var input = order.FireFrom(pay, payments);
```

- Each value is processed before the source continues, on the thread that emits it, and in order. None is
  dropped, however fast the source is.
- One that arrives from inside an action or a subscriber is queued.
- There is no caller to return the result to, so the streams show what happened: a move on `Transitioned`, and a refusal
  on `Blocked`. An internal transition is not reported.
- Disposing the result disconnects that source only. A trigger that is being processed finishes first, together
  with what it queued.
- When the source completes, the input ends silently.
- Connecting a source leaves the configuration open; its first trigger closes it.

A trigger from an observable has no caller to throw to, so its failures go to `Errors`. While nobody is
subscribed there, they are thrown back into the source:

```mermaid
sequenceDiagram
    autonumber
    participant Source
    participant Machine
    participant Errors as Subscribers to Errors
    Source->>Machine: a trigger
    alt it succeeds
        Machine-->>Source: the source continues
    else it is blocked
        Note over Machine: subscribers to Blocked are notified
        Machine-->>Source: the source continues
    else it fails, and Errors has a subscriber
        Machine->>Errors: the trigger, payload, state and exception
        Machine-->>Source: the source continues
    else it fails, and Errors has no subscriber
        Machine--xSource: the exception, which usually ends the input
    end
```

[Triggers from observables](error-handling.md#triggers-from-observables) covers these paths, and a source that
fails itself. The [DeviceConnection sample](../../samples/DeviceConnection/README.md) is a small example, and the
[BlockedTriggers sample](../../samples/BlockedTriggers/README.md) logs the triggers a source had refused.

### Sources that emit on several threads

A machine handles one trigger at a time and does not wait its turn: a trigger that arrives while another thread
is firing fails. So does one that arrives while another thread is
[asking what a trigger would do](introspection.md#from-another-thread). Sources that emit on different threads, or a source
and code that calls `Fire`, have to take turns. There are three ways to arrange that:

| | Use it when | Does a source wait for the machine? | Your own calls to `Fire` |
| --- | --- | --- | --- |
| Share one lock | Sources come and go, or your code also calls `Fire` | Yes, and for the other sources | Take the same lock |
| Merge the sources | They are all known at the start, and nothing else fires | Yes, and for the other sources | Not covered |
| Use one thread | A source must not be held up | No | Make them on the same scheduler |

**Share one lock.** `Synchronize` holds the lock while a value is processed. Every source needs the same lock, and
so does any call to `Fire` on another thread:

```csharp
var gate = new object();

using var left = order.FireFrom(leftTriggers.Synchronize(gate));
using var right = order.FireFrom(rightTriggers.Synchronize(gate));

lock (gate)
{
    order.Fire(OrderTrigger.Submit);
}
```

`Synchronize()` without an argument is not enough. It gives each source a lock of its own, which stops that source
from overlapping itself but not the other one.

**Merge the sources**, when they are all known at the start. `Merge` passes on one value at a time:

```csharp
using var input = order.FireFrom(leftTriggers.Merge(rightTriggers));
```

**Use one thread.** `ObserveOn` moves the triggers to a scheduler that runs one thing at a time, so the sources do
not wait for the machine. Every source needs the same scheduler:

```csharp
using var machineThread = new EventLoopScheduler();

using var left = order.FireFrom(leftTriggers.ObserveOn(machineThread));
using var right = order.FireFrom(rightTriggers.ObserveOn(machineThread));
```

Subscribe to `Errors` when you do this. Otherwise a failure is thrown on the scheduler's thread, where nothing is
likely to catch it.

The [VenueEntry sample](../../samples/VenueEntry/README.md) feeds one machine from four threads through a shared
lock.

## Disposal

Disposing a machine completes every stream and disconnects every source. A machine that nobody watches, and
that no source feeds, holds nothing that needs disposing.

```csharp
order.Dispose();
```

- Every subscriber receives `OnCompleted`, and nothing after it. The streams complete at no other time.
- Operators that wait for the end do their work then: `Buffer` passes on its last, partly full batch, and
  `ToList` its list.
- Disposing never throws, and disposing again does nothing.
- Afterwards, firing, connecting a source, configuring, reading `State`, asking about triggers or the definition, and
  subscribing all throw `ObjectDisposedException`.

You can dispose a machine from an action, from a subscriber or from another thread. When a trigger is being fired,
`Dispose` returns at once and takes effect when that trigger finishes; triggers still queued are discarded:

| Where `Dispose` is called | When it takes effect |
| ------------------------- | -------------------- |
| Your own code, while the machine is idle | Before `Dispose` returns |
| An action, or a subscriber to any stream | When the current trigger finishes, before `Fire` returns |
| A guard or a destination function | The same: the trigger goes on and finishes |
| Another thread, while a trigger is being fired | When that trigger finishes, on the thread that is firing. `Dispose` has already returned |
| A guard that a query is running, or another thread during a query | When the query has its answer, which it still returns |
| A second time, or from a subscriber's `OnCompleted` | It does nothing |

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant Action as An entry action
    participant Subscribers
    Caller->>Machine: Fire(trigger)
    Machine->>Action: run
    Action->>Machine: Dispose()
    Machine-->>Action: returns at once
    Note over Machine: the transition finishes normally
    Machine->>Subscribers: TransitionCompleted
    Note over Machine: disconnect the sources, discard queued triggers
    Machine->>Subscribers: OnCompleted, on every stream
    Machine-->>Caller: Transition
```

Here an entry action queues a trigger, and then disposes the machine:

```csharp
var order = new StateMachine<string, string>("Draft");
order.Configure("Draft").Permit("Submit", "Submitted");
order.Configure("Submitted")
    .OnEntry(() =>
    {
        order.Fire("Pack");
        order.Dispose();
        Console.WriteLine($"Dispose returned, and the order is {order.State}.");
    })
    .InternalTransition("Pack", () => Console.WriteLine("Packing."));

using var log = order.TransitionCompleted.Subscribe(
    transition => Console.WriteLine($"{transition.Trigger} completed."),
    () => Console.WriteLine("The stream completed."));

order.Fire("Submit");
Console.WriteLine("Fire returned.");

try
{
    order.Fire("Pack");
}
catch (ObjectDisposedException)
{
    Console.WriteLine("The order can no longer be used.");
}
```

```text
Dispose returned, and the order is Submitted.
Submit completed.
The stream completed.
Fire returned.
The order can no longer be used.
```

- `State` still works after `Dispose` returns, because the disposal has not taken effect yet.
- "Packing." is never printed: `Pack` was still queued, so it was discarded. A trigger fired after `Dispose`, but before the
  disposal takes effect, is discarded in the same way, although its result says `Queued`.
- `Submit` finishes and is reported on `TransitionCompleted`. `TriggerEvaluations` is not notified again, because nobody can
  use the list.

The [AuditLog sample](../../samples/AuditLog/README.md) disposes its machine this way.

## Compared with Rx's subjects

If you know Rx, `States` will remind you of a `BehaviorSubject`, and the streams that start with nothing of a `Subject`. They behave
alike in most ways: subscribers are called synchronously on the thread that produces the value, an exception from a
subscriber reaches that thread, and `BehaviorSubject` and `States` both start with the current value. What differs:

| | Rx's subjects | The machine's streams |
| --- | --- | --- |
| Who can send values | Anyone with the subject | Only the machine |
| Failing | `OnError` ends the stream | Never: `OnError` is not called |
| Disposing | Subscribers are released without being told | Subscribers receive `OnCompleted` |
| A subscriber that throws on the first value of `BehaviorSubject` or `States` | Stays subscribed | Is not subscribed |
| A subscriber that throws while completing | The exception reaches the caller, and later subscribers are not completed | The exception is ignored, and the others still complete |

The reasons are in the [FAQ](faq.md#coming-from-rxnet).

## Where the rules are decided

- [ADR-0007](../adr/ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md): notifications are
  delivered synchronously, at fixed points.
- [ADR-0008](../adr/ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md): how triggers
  arrive from observables, and where their failures go.
- [ADR-0009](../adr/ADR-0009-asking-about-a-trigger-runs-its-guards-under-the-rules-of-a-firing.md): why subscribing to
  `TriggerEvaluations` follows the rules of a firing.
