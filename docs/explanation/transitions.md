# How transitions work

This page explains what a state machine is, and then exactly what RxStateMachine does when a trigger is
fired: what runs, in what order, what you get back, and where the machine is left when your code
throws. The API reference is the XML documentation on each type; the
[samples](../../samples/README.md) show the same ideas as programs you can run. Watching a machine, and driving it
from an observable, are explained in [How the observable surface works](observable-surface.md). Asking what a trigger would do
before you fire it is explained in [How to ask a machine about itself](introspection.md).

## A short primer

A **state machine** models something that is always in exactly one of a fixed set of situations, and
moves between them only in permitted ways. An order is a draft, then submitted, then paid, then shipped;
it is never "paid" and "draft" at once, and it cannot be shipped before it is paid.

- A **state** is one of those situations. In RxStateMachine it is any non-nullable type: usually an
  enum, but a record, string or number works too.
- A **trigger** is something that happens and may move the machine: `Submit`, `Pay`, `Ship`. Firing a
  trigger asks the **current** state what to do with it. The same trigger can mean different things in
  different states, or nothing at all.
- A **registration** is one configured answer to that question, made with `Configure(state)`: move to
  another state (`Permit`), leave and re-enter this one (`PermitReentry`), handle the trigger without
  leaving (`InternalTransition`), or move to a state chosen when the trigger fires (`PermitDynamic`).
- A **guard** is a condition on a registration: it applies only when the guard returns `true`. A guard
  can carry a description, which is what a blocked result reports when it fails. A **fallback**
  (`PermitOtherwise`) applies when none of a trigger's guards passes.
- An **action** is code that runs as the machine moves. **Exit** actions (`OnExit`) run whenever it leaves a
  state, and a **transition action** runs on the way. There are two kinds of **entry** action: `OnEntry` runs
  every time a state is entered, whichever trigger caused it, and `OnEntryFrom` runs only when the state is
  entered by the trigger it names.
- A **payload** is one typed value a trigger carries, such as the payment that came with `Pay`. Its
  type is declared once with `SetTriggerPayload<TPayload>(trigger)`.

```csharp
var order = new StateMachine<OrderState, OrderTrigger>(OrderState.Draft);

order.Configure(OrderState.Draft)
    .OnExit(() => Console.WriteLine("Leaving Draft"))
    .PermitIf(OrderTrigger.Submit, OrderState.Submitted, () => items.Count > 0, "the order must have at least one item");

var result = order.Fire(OrderTrigger.Submit); // result.Kind is Transitioned, or Blocked when the order is empty
```

### Which types can be a state

The machine compares states with their default equality, and looks up what you configured the same way. Two values that are
equal are the same state, so what matters is how the type decides that two values are equal:

| Type | Two values are the same state when | Suitable |
| ---- | ---------------------------------- | -------- |
| An `enum` or a number | They have the same value | Yes; an `enum` is the usual choice |
| A `string` | They have the same characters, including upper and lower case | Yes, but a typing mistake is a different state |
| A `record`, a struct or a tuple | Every member is equal | Yes, when every member is suitable and never changes |
| A class that does not define equality | They are the same instance | Only when you keep one instance for each state |
| An array or a `List<T>`, or a `record` that has one as a member | The array or list is the same instance | No |

A class looks as if it should work, and does not:

```csharp
var room = new StateMachine<Floor, string>(new Floor(1));
room.Configure(new Floor(1)).Permit("Up", new Floor(2));

try
{
    room.Fire("Up");
}
catch (InvalidOperationException)
{
    Console.WriteLine("Up is not handled.");
}

class Floor(int number)
{
    public int Number => number;
}
```

```text
Up is not handled.
```

The two `new Floor(1)` are different states, so the one that was configured is not the one the machine is in. Declared as
`record Floor(int Number);`, they would be equal and `Up` would work.

Do not change a state after giving it to a machine: the machine would no longer find what you configured for it. Triggers are
compared in the same way. To send data with a trigger, use a payload rather than a trigger that holds the data.

## What a firing can do

Every call to `Fire` returns a `Transition` saying what happened: the source (the state when `Fire` was
called), the destination, the trigger, the payload and the **kind**:

| Kind           | What happened                                                                     | Destination      |
| -------------- | --------------------------------------------------------------------------------- | ---------------- |
| `Transitioned` | The machine left its state and entered a different one                            | the new state    |
| `Reentered`    | The machine left its state and entered it again: exit, then entry actions ran     | the source       |
| `Internal`     | The trigger was handled without leaving the state: no exit or entry action ran    | the source       |
| `Blocked`      | The trigger has registrations here, but no guard passed and there is no fallback  | the source       |
| `Queued`       | Fired from inside an action or a subscriber, it runs once the current firing ends | the source       |

For `Blocked`, `FailedGuards` lists every guard that failed, in the order they were evaluated, each by its
description. A guard registered without one is described by its own source text, so
`() => items.Count > 0` reads back as `items.Count > 0`. The list is empty for every other kind.

## Outcomes and failures

RxStateMachine separates what your program should expect from what is a mistake.
[How failures surface](error-handling.md) covers every case, with examples:

- **A blocked trigger is an outcome.** It is returned, not thrown: nothing runs, the state is unchanged,
  and the result says which guards failed so you can tell the user why.
- **An unhandled trigger is a failure.** When the current state has no registration for the trigger,
  `Fire` throws `InvalidOperationException`, naming the state and the trigger and saying how to permit
  it. A state with no configuration at all has no outgoing triggers, so every trigger is unhandled there.
- **A fault is a failure.** When a guard, an action or a dynamic-destination function throws, the
  exception propagates out of `Fire` unchanged: not wrapped, with its type and stack trace intact.
- **A configuration mistake fails at the call that made it.** A permit to its own source, a second
  unguarded registration for the same trigger, an unguarded registration beside guarded ones, a payload
  type declared twice with different types, or a `null` argument throws when it is configured, not when
  the trigger is first fired.
- **A payload mistake fails before anything runs.** Firing a trigger without the payload it was declared
  with, with a payload of another type, or with a payload it was never declared to carry throws
  `ArgumentException` before any guard runs. A payload is never `null`.

Configuration closes at the first `Fire` whose arguments are valid. After that, every configuration call
throws `InvalidOperationException`, so the machine cannot change shape while it runs. Asking what a trigger would do leaves
configuration open.

### Ignoring a trigger

There is no `Ignore` registration. To accept a trigger in a state and do nothing, register an internal
transition with no action:

```csharp
connection.Configure(ConnectionState.Connected)
    .InternalTransition(ConnectionTrigger.Ping);
```

Firing `Ping` while connected returns a result of kind `Internal` and changes nothing. Without that
registration, firing it would throw, because the trigger would be unhandled.

## Which registration applies

One trigger can have several registrations in the same state, each with its own guard. These are the combinations you can
configure:

| Registrations for one trigger in one state | Allowed |
| ------------------------------------------ | ------- |
| One without a guard, of any kind | Yes |
| One without a guard, and any other | No: the second call throws `InvalidOperationException` |
| Several with guards, of any mix of kinds | Yes |
| Several with guards, and one fallback (`PermitOtherwise`) | Yes, whichever is written first |
| Only a fallback | Yes: it always applies, as `Permit` would |
| Two fallbacks | No: the second call throws `InvalidOperationException` |

Different states never affect each other: each can register the same trigger in its own way.

When the trigger is fired, the guards run in the order they were registered:

| What the guards return | What applies |
| ---------------------- | ------------ |
| The first returns `true` | Its registration. The other guards do not run |
| The first returns `false`, and a later one `true` | The registration of the first guard that returned `true` |
| All return `false`, and there is a fallback | The fallback |
| All return `false`, and there is no fallback | Nothing: the trigger is blocked, and `FailedGuards` lists every guard |
| One throws before any returned `true` | Nothing: `Fire` throws. The later guards do not run, and the fallback is not used |

So the order matters when more than one guard can pass:

```csharp
foreach (var score in new[] { 720, 550, 300 })
{
    var loan = new StateMachine<string, string>("Applied");
    loan.Configure("Applied")
        .PermitOtherwise("Assess", "Declined")
        .PermitIf("Assess", "Approved", () => score >= 700)
        .PermitIf("Assess", "InReview", () => score >= 500);

    Console.WriteLine($"{score}: {loan.Fire("Assess").Destination}");
}
```

```text
720: Approved
550: InReview
300: Declined
```

- 720 passes both guards. `Approved` wins because its guard was registered first; with the two swapped, 720 would be
  `InReview`.
- The fallback is written first and still considered last.

A fallback always moves to a different state. To stay in the state when nothing else applies, register `PermitReentryIf` or
`InternalTransitionIf` last, with a guard that returns `true`.

## The order of operations

When a trigger is fired, the machine:

1. **Evaluates the guards** for the trigger in the current state, one at a time in registration order.
   The first that passes decides what happens, and later guards are not evaluated. When none passes, the
   fallback applies; with no fallback, the trigger is blocked and `Fire` returns.
2. **Selects the destination**, when the registration that applied is dynamic: its function is called
   once, so every action below sees the same destination.
3. Runs the **source's exit actions** (`OnExit`).
4. Runs the **transition action**, if the registration has one.
5. **Commits**: `State` becomes the destination, and subscribers to `Transitioned` and then, if the state changed, `States`
   are notified.
6. Runs the **destination's entry actions** (`OnEntry`), which run whichever trigger was fired.
7. Runs the destination's **entry actions for this trigger** (`OnEntryFrom`). Those registered for other triggers
   are skipped. Subscribers to `TransitionCompleted` are then notified.

Steps 6 and 7 are not two entries. The destination is entered once, at the commit, and both steps run code for
that one entry. For example, an order can be paid for or have its payment waived:

```csharp
order.Configure(OrderState.Paid)
    .OnEntry(() => Console.WriteLine("The order is paid."))
    .OnEntryFrom(OrderTrigger.Pay, () => Console.WriteLine("Send a receipt."))
    .OnEntryFrom(OrderTrigger.WaivePayment, () => Console.WriteLine("Tell accounts."));
```

| Entered by     | What runs, in order                       |
| -------------- | ----------------------------------------- |
| `Pay`          | "The order is paid.", "Send a receipt."   |
| `WaivePayment` | "The order is paid.", "Tell accounts."    |

Several actions of one kind run in the order they were registered. Every action that takes a
`Transition` receives the same instance `Fire` returns. Creating a machine runs no entry action: the
initial state is simply where the machine starts. The diagrams on this page leave out the subscribers;
[When subscribers are notified](observable-surface.md#when-subscribers-are-notified) shows them.

### A permitted transition

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant Source as Source state
    participant Destination as Destination state
    Caller->>Machine: Fire(trigger)
    Machine->>Source: evaluate guards, in registration order
    Source-->>Machine: the first that passes applies
    Machine->>Source: run its OnExit actions
    Machine->>Machine: transition action
    Note over Machine: commit: State = destination
    Machine->>Destination: run its OnEntry actions
    Machine->>Destination: run its OnEntryFrom actions for this trigger
    Machine-->>Caller: Transition (Transitioned)
```

### A blocked trigger, and the fallback

Without a fallback, a trigger whose guards all fail is blocked. Nothing runs, and the result lists the
failed guards:

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant Source as Source state
    Caller->>Machine: Fire(trigger)
    Machine->>Source: evaluate guards, in registration order
    Source-->>Machine: none passes, and there is no fallback
    Note over Machine: no action runs, and State is unchanged
    Machine-->>Caller: Transition (Blocked, FailedGuards)
```

With a fallback, the same failure becomes an ordinary transition to the fallback's destination, running
the same steps as a permitted transition:

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant Source as Source state
    participant Fallback as Fallback destination
    Caller->>Machine: Fire(trigger)
    Machine->>Source: evaluate guards, in registration order
    Source-->>Machine: none passes, so the fallback applies
    Machine->>Source: run its OnExit actions
    Machine->>Machine: the fallback's transition action
    Note over Machine: commit: State = fallback destination
    Machine->>Fallback: run its OnEntry actions, then its OnEntryFrom actions for this trigger
    Machine-->>Caller: Transition (Transitioned)
```

A guard that throws is a fault, not a failed guard: the exception propagates and the fallback is not
used.

## The state after a fault

When your code throws, the exception leaves `Fire` at once, and the rest of the firing is skipped.
Nothing that already ran is undone. Where the machine is left depends on which side of the commit the
fault happened:

- **Before the commit** (a guard, a dynamic-destination function, an exit action or the transition
  action): the state is unchanged, still the source.
- **After the commit** (an entry action, or a [subscriber](error-handling.md#subscribers-that-throw)): the machine
  stays in the destination, because it has already arrived. A subscriber to `Blocked` is the exception: nothing moved, so
  the state is unchanged.

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant Source as Source state
    Caller->>Machine: Fire(trigger)
    Machine->>Source: evaluate guards
    Machine->>Source: run its OnExit actions
    Source--xMachine: an exit action throws
    Note over Machine: no commit: State is still the source
    Machine--xCaller: the exception, unchanged
```

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant Source as Source state
    participant Destination as Destination state
    Caller->>Machine: Fire(trigger)
    Machine->>Source: evaluate guards
    Machine->>Source: run its OnExit actions
    Machine->>Machine: transition action
    Note over Machine: commit: State = destination
    Machine->>Destination: run its OnEntry actions
    Destination--xMachine: an entry action throws
    Note over Machine: State stays the destination, and later entry actions are skipped
    Machine--xCaller: the exception, unchanged
```

## Reentry

A reentry leaves a state and enters it again. Its exit actions run, then its `OnEntry` actions, then its
`OnEntryFrom` actions for the reentry trigger. Use it when arriving should happen again: restarting a timer,
refreshing a session, retrying an attempt.

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant State as The current state
    Caller->>Machine: Fire(trigger)
    Machine->>State: evaluate guards
    Machine->>State: run its OnExit actions
    Machine->>Machine: transition action
    Note over Machine: commit: State is the same state
    Machine->>State: run its OnEntry actions, then its OnEntryFrom actions for this trigger
    Machine-->>Caller: Transition (Reentered)
```

A permit to its own source is a configuration error whose message points to `PermitReentry`, so a
reentry is always deliberate.

## An internal transition

An internal transition handles a trigger without leaving the state. Only its own action runs, if it has
one; no exit or entry action does, and the state does not change. With no action, it ignores the
trigger ([Ignoring a trigger](#ignoring-a-trigger)).

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant State as The current state
    Caller->>Machine: Fire(trigger)
    Machine->>State: evaluate guards
    Machine->>Machine: the internal transition's action, if any
    Note over Machine: no exit, entry or commit, and State is unchanged
    Machine-->>Caller: Transition (Internal)
```

## A dynamic destination

`PermitDynamic` chooses the destination with a function when the trigger fires, rather than fixing it
when the machine is configured. The function is called once, after the guards and only for the
registration that applied, before any action runs; so every action, exit actions included, receives the
destination it chose. When it chooses the current state, the machine re-enters it, and the kind is
`Reentered`. When it returns `null`, `Fire` throws `InvalidOperationException` before any action and the
state is unchanged.

A machine cannot see inside the function. `possibleDestinations` lists the states it can return, and the machine then holds it
to that list:

```csharp
loan.Configure(LoanState.Draft)
    .PermitDynamic(LoanTrigger.Assess, () => score >= 700 ? LoanState.Approved : LoanState.Declined,
        possibleDestinations: [LoanState.Approved, LoanState.Declined]);
```

If the function returns any other state, `Fire` throws as it does for `null`. The list also appears in the
[machine's definition](introspection.md#where-a-dynamic-permit-leads), which otherwise cannot say where the transition leads.

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant Source as Source state
    participant Destination as Chosen destination
    Caller->>Machine: Fire(trigger)
    Machine->>Source: evaluate guards
    Machine->>Machine: call the destination function, once
    Machine->>Source: run its OnExit actions
    Machine->>Machine: transition action
    Note over Machine: commit: State = chosen destination
    Machine->>Destination: run its OnEntry actions, then its OnEntryFrom actions for this trigger
    Machine-->>Caller: Transition (Transitioned, or Reentered when it chose the source)
```

## Triggers fired from actions

Actions often need to fire another trigger: an entry action that starts a handshake and reports how it
went, for example. RxStateMachine **runs each trigger to completion** before the next starts, so a
trigger fired from inside an action, or from a subscriber, is not run at once:

- The inner `Fire` checks its arguments, queues the trigger and returns at once with the kind `Queued`.
  Its destination is the current state, because nothing has happened yet.
- The current firing finishes, up to its last entry action.
- The queued triggers then run in the order they were fired, each completely, before the outermost
  `Fire` returns. A queued trigger may queue more; they run in a loop, not by recursion, so a long chain
  cannot overflow the stack.
- The outermost `Fire` returns the transition for its own trigger.

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant Connecting as Connecting state
    participant Connected as Connected state
    Caller->>Machine: Fire(Connect)
    Note over Machine: commit: State = Connecting
    Machine->>Connecting: run its OnEntry actions
    Connecting->>Machine: Fire(HandshakeSucceeded)
    Machine-->>Connecting: Transition (Queued)
    Note over Machine: Connect's firing finishes, then the queue runs
    Machine->>Connecting: run its OnExit actions
    Note over Machine: commit: State = Connected
    Machine->>Connected: run its OnEntry actions
    Machine-->>Caller: Transition for Connect (Transitioned)
```

The transition that `Fire` returns is therefore not always where the machine is when it returns:

```csharp
var order = new StateMachine<string, string>("Draft");
order.Configure("Draft").Permit("Submit", "Submitted");
order.Configure("Submitted")
    .OnEntry(() =>
    {
        var approval = order.Fire("Approve");
        Console.WriteLine($"Approve is {approval.Kind}, and the order is {order.State}.");
    })
    .Permit("Approve", "Approved");

var result = order.Fire("Submit");
Console.WriteLine($"{result.Trigger} led to {result.Destination}.");
Console.WriteLine($"The order is {order.State}.");
```

```text
Approve is Queued, and the order is Submitted.
Submit led to Submitted.
The order is Approved.
```

- Inside the entry action, `Approve` has not run yet, so its result cannot say where it will lead.
- `Submit` did lead to `Submitted`. `Approve` then ran, before `Fire("Submit")` returned.
- Use the result to learn what happened to your trigger, and `State` to learn where the machine is now.

When a queued trigger fails, because it is unhandled or a fault, its exception propagates out of the
outermost `Fire`, with the state settled as described in [The state after a fault](#the-state-after-a-fault),
and any triggers still queued behind it are discarded. A trigger that came from an observable may be reported on
`Errors` instead ([Triggers from observables](error-handling.md#triggers-from-observables)).

Two places cannot fire a trigger: a guard and a dynamic-destination function. They decide what a firing
does, so firing from one throws `InvalidOperationException`.

## Actions that need to wait

There are no asynchronous actions yet; they are planned. Today an action is finished when it returns. The compiler does accept an `async` lambda as an
action, but **the machine does not wait for it**. The action returns at the first `await` that has to wait, and the machine
carries on:

```csharp
var printer = new TaskCompletionSource();

var order = new StateMachine<string, string>("Draft");
order.Configure("Draft").Permit("Submit", "Submitted");
order.Configure("Submitted").OnEntry(async () =>
{
    Console.WriteLine("Printing.");
    await printer.Task; // do not do this: the machine does not wait here
    Console.WriteLine("Printed.");
});

order.Fire("Submit");
Console.WriteLine("Fire returned.");
printer.SetResult();
```

```text
Printing.
Fire returned.
Printed.
```

The order of the lines is the smaller problem:

| In an `async` action | What happens |
| -------------------- | ------------ |
| Code after an `await` | It runs later, when the machine may have moved on or been disposed |
| A trigger fired after an `await` | It is not queued behind the current one. It may arrive on another thread, and throws if the machine is busy |
| An exception, before or after an `await` | It does not leave `Fire` or appear on `Errors`, and a `catch` around `Fire` does not see it. It usually ends the program |

The same is true of an `async` lambda given to `Subscribe`. Guards and destination functions cannot be `async`: the compiler
rejects them.

Give the waiting a state of its own instead, and fire another trigger when the work is done:

```csharp
var order = new StateMachine<string, string>("Draft");
order.Configure("Draft").Permit("Submit", "Submitting");
order.Configure("Submitting")
    .Permit("Accepted", "Submitted")
    .Permit("Failed", "Draft");

using var log = order.Transitioned.Subscribe(transition =>
    Console.WriteLine($"{transition.Source} to {transition.Destination}"));

order.Fire("Submit");

var outcome = "Accepted";

try
{
    await SendAsync();
}
catch (TimeoutException)
{
    outcome = "Failed";
}

order.Fire(outcome);

static async Task SendAsync()
{
    await Task.Delay(10);
    throw new TimeoutException("The server did not answer.");
}
```

```text
Draft to Submitting
Submitting to Draft
```

- While the order is being sent it is `Submitting`, which a user interface can show. A second `Submit` is
  unhandled there and throws, so the order cannot be sent twice.
- The failure is caught where the work is awaited, and becomes an ordinary trigger.
- The second `Fire` may run on another thread than the first. That is allowed, because the calls do not overlap
  ([Threading](#threading)).

This is more than a way around a missing feature. Prefer it whenever the wait is part of what you are modelling:

- the wait is long enough that somebody should see it;
- success and failure lead to different states;
- other triggers, such as `Cancel`, must work during the wait. The machine is idle while the work runs, so it can process
  them. The work may still finish after a `Cancel`, so the state you cancel to has to accept `Accepted` and `Failed`, for
  example by [ignoring them](#ignoring-a-trigger).

## Threading

A machine is not thread-safe; the caller serialises access to it. Calls from different threads that do
not overlap are allowed. A `Fire` from another thread while a firing is in progress is detected and
throws `InvalidOperationException`, rather than corrupting the machine. Asking what a trigger would do runs guards, so it
follows the same rule. Subscribing and unsubscribing are safe from any thread, except that subscribing to
`TriggerEvaluations` counts as asking ([Where you can ask from](introspection.md#where-you-can-ask-from)).
[Sources that emit on several threads](observable-surface.md#sources-that-emit-on-several-threads)
shows how to make threads take turns.

## Where the rules are decided

The reasoning behind each rule on this page is recorded in the decision records:

- [ADR-0002](../adr/ADR-0002-a-machine-is-configured-on-itself.md): configuration lives on the machine and
  closes at the first trigger.
- [ADR-0003](../adr/ADR-0003-transitions-run-in-a-fixed-order-around-the-commit.md): the order of
  operations, and the state after a fault.
- [ADR-0004](../adr/ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md): blocked is a result;
  unhandled triggers and faults throw.
- [ADR-0005](../adr/ADR-0005-triggers-run-to-completion.md): triggers run to completion, and overlapping
  calls are rejected.
- [ADR-0006](../adr/ADR-0006-a-triggers-payload-type-is-declared-once.md): a trigger's payload type is
  declared once.
- [ADR-0007](../adr/ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md): when subscribers are
  notified.
