# How to ask a machine about itself

A machine can say what it would do with a trigger, why it refused one, and what it was configured to do. This page
shows how to ask, and what each answer means. It builds on [How transitions work](transitions.md); the parts about
streams also build on [How the observable surface works](observable-surface.md).

Most examples are complete, and show what they print. To run one, paste it into the `Program.cs` of a console project that
references the package, below these three lines. They use text for states and triggers to stay short; in an application, use
enums.

```csharp
using System.Reactive.Linq;
using RxStateMachine;
using RxStateMachine.Triggers;
```

## Which member to use

| Your question | Use |
| ------------- | --- |
| What can happen now? | `EvaluateTriggers()` |
| Would this one trigger be accepted, perhaps with this payload? | `EvaluateTrigger(trigger)` or `EvaluateTrigger(trigger, payload)` |
| Which buttons should be enabled, from now on? | `TriggerEvaluations`, a stream of what `EvaluateTriggers()` returns |
| Why was the trigger I fired refused? | The result of `Fire`: its `FailedGuards` |
| Which triggers are being refused, wherever they came from? | `Blocked`, a stream |
| Is the machine in this state? | `IsInState(state)` |
| What was this machine configured to do? | `GetDefinition()` |

Asking never fires a trigger and never runs an action. `EvaluateTriggers`, `EvaluateTrigger` and `TriggerEvaluations` do run
guards, because only a guard can say whether it passes. The [WizardButtons](../../samples/WizardButtons/README.md),
[BlockedTriggers](../../samples/BlockedTriggers/README.md) and [MachineReport](../../samples/MachineReport/README.md)
samples each show one way of asking.

## What a status means

`EvaluateTriggers()` returns one evaluation for each trigger the current state has a registration for, in the order the
state first registered them:

```csharp
var items = new List<string>();
var order = new StateMachine<string, string>("Draft");

order.Configure("Draft")
    .PermitIf("Submit", "Submitted", () => items.Count > 0, guardDescription: "the order must have an item")
    .Permit("Cancel", "Cancelled");

foreach (var evaluation in order.EvaluateTriggers())
{
    Console.WriteLine($"{evaluation.Trigger}: {evaluation.Status} [{string.Join(", ", evaluation.FailedGuards)}]");
}

Console.WriteLine($"Ship: {order.EvaluateTrigger("Ship").Status}");
```

```text
Submit: Blocked [the order must have an item]
Cancel: Permitted []
Ship: Unhandled
```

- **Submit** is blocked, and the failed guard says why. Add an item and ask again, and it is permitted: guards run
  afresh each time.
- **Ship** is not in the list, because a draft order has no registration for it. Only `EvaluateTrigger` can say
  `Unhandled`.

| Status | What it means | What `Fire` would do |
| ------ | ------------- | -------------------- |
| `Permitted` | A guard passed, or there is a fallback or a registration with no guard | Accept the trigger |
| `Blocked` | Every guard failed, and there is no fallback (`PermitOtherwise`) | Return a `Blocked` result |
| `DependsOnPayload` | You asked without the payload, and a guard needs it to decide | Depends on the payload |
| `Unhandled` | The state has no registration for the trigger | Throw `InvalidOperationException` |

`FailedGuards` is empty for every status except `Blocked`. An evaluation does not say where the trigger leads; the
[definition](#what-a-machine-is-configured-to-do) does. Later versions may add a status, so give a `switch` over it a
default.

### Triggers that carry a payload

A list of all triggers is made without payloads, and so is an `EvaluateTrigger` call that is not given one. A guard that
reads the payload then cannot run. To ask with a payload, pass the object that `SetTriggerPayload` returned, not the trigger
itself:

```csharp
var hasAccount = false;
var order = new StateMachine<string, string>("Submitted");
var pay = order.SetTriggerPayload<decimal>("Pay");

order.Configure("Submitted")
    .PermitIf(pay, "Paid", amount => amount >= 25m, guardDescription: "the amount must cover the total")
    .PermitIf("Pay", "OnAccount", () => hasAccount, guardDescription: "the customer must have an account");

Show(order.EvaluateTrigger("Pay"));
Show(order.EvaluateTrigger(pay, 30m));
Show(order.EvaluateTrigger(pay, 10m));

static void Show(TriggerEvaluation<string> evaluation)
{
    Console.WriteLine($"{evaluation.Status} [{string.Join(", ", evaluation.FailedGuards)}]");
}
```

```text
DependsOnPayload []
Permitted []
Blocked [the amount must cover the total, the customer must have an account]
```

The first answer lists no failed guard, although the customer has no account. The trigger is not blocked yet: a large
enough amount would still be accepted.

This table shows every case. "Amount" is a guard that reads the payload and passes for 30 but not for 10. "Account" is
a guard that does not read it.

| Registrations, in order | Asked without a payload | With 30 | With 10 |
| ----------------------- | ----------------------- | ------- | ------- |
| Amount | `DependsOnPayload` | `Permitted` | `Blocked`: amount |
| Amount, then Account, which passes | `Permitted` | `Permitted` | `Permitted` |
| Amount, then Account, which fails | `DependsOnPayload` | `Permitted` | `Blocked`: amount, account |
| Account, which fails | `Blocked`: account | `Blocked`: account | `Blocked`: account |
| Amount, with a fallback | `Permitted` | `Permitted` | `Permitted` |
| No guard | `Permitted` | `Permitted` | `Permitted` |

The rule behind it, for a question without a payload:

1. Guards that need the payload are skipped, and the others run in registration order.
2. If one passes, or there is a fallback or a registration with no guard, the trigger is `Permitted`: whatever the
   payload is, something accepts it.
3. Otherwise, if a guard was skipped, it is `DependsOnPayload`.
4. Otherwise every guard ran and failed, and it is `Blocked`.

With the payload, or for a trigger that has none, the guards run exactly as they do for `Fire`.

### What Permitted does not promise

`Permitted` says that the guards would let the trigger through now. `Fire` can still throw:

- **The trigger carries a payload, and you fire it without one.** When you ask without a payload,
  `Permitted` means that any payload is accepted, but there still has to be one: `Fire("Pay")` throws `ArgumentException`.
  Use `Fire(pay, 30m)`.
- **A function chooses the destination** (a dynamic permit). A query runs guards only, so it does not call the function. If the function
  returns `null`, or a state missing from its [possible destinations](#where-a-dynamic-permit-leads), `Fire` throws.
- **Your code throws** while the trigger runs: an action, a subscriber, or
  [a guard of the new state](#a-guard-that-throws-while-the-list-is-made) while somebody watches `TriggerEvaluations`.

The answer is also only as fresh as the moment you asked: the data a guard reads, or the state, may have changed since.
[How failures surface](error-handling.md) lists everything that can go wrong.

## Where you can ask from

A query answers for the state the machine is in at that moment. You can ask from an action or a subscriber, while a trigger is
running. You cannot ask from inside a guard or a destination function, or while another thread is using the machine: that
throws `InvalidOperationException`, as firing a trigger there does. This table is for `EvaluateTriggers()`,
`EvaluateTrigger(…)` and subscribing to `TriggerEvaluations`:

| Where you ask | What happens |
| ------------- | ------------ |
| Your own code, while the machine is idle | It answers for the current state |
| An exit action or a transition action | It answers for the state being left |
| An entry action | It answers for the state just entered |
| A subscriber to one of the machine's streams | It answers for the state the machine is in at that moment |
| A guard or a destination function | It throws `InvalidOperationException` |
| Another thread, while the machine is firing or answering a query | The call that arrives second throws `InvalidOperationException` |
| Before the first trigger is fired | It answers for the configuration so far, and you can go on configuring |
| After the machine is disposed | It throws `ObjectDisposedException` |

- When a guard throws, the query throws the same exception, not wrapped, and gives no answer.
- A guard that a query is running can neither fire a trigger nor configure the machine: both throw.
- `IsInState` and `GetDefinition` run no guard, so they also work from a guard and while another thread is firing.
  Do not call `GetDefinition` while another thread is configuring the machine.
- Firing the first trigger closes configuration, even when that trigger is blocked or unhandled. Asking does not.

### From an exit action

A query in an exit action answers for the state being left. A trigger fired there waits, and runs in the destination:

```csharp
var order = new StateMachine<string, string>("Draft");

order.Configure("Draft")
    .Permit("Submit", "Submitted")
    .OnExit(() =>
    {
        Console.WriteLine($"Ship is {order.EvaluateTrigger("Ship").Status} in {order.State}.");
        Console.WriteLine($"Firing it anyway: {order.Fire("Ship").Kind}.");
    });

order.Configure("Submitted").Permit("Ship", "Shipped");

order.Fire("Submit");
Console.WriteLine($"The order is {order.State}.");
```

```text
Ship is Unhandled in Draft.
Firing it anyway: Queued.
The order is Shipped.
```

Both answers are right. The query was about Draft; by the time the queued trigger ran, the order was Submitted.

### From another thread

A query throws when it overlaps a trigger on another thread, and a trigger throws when it overlaps a query. The second is
easy to miss: when a source emits on its own thread, a query on yours can make its next trigger fail.

Make them take turns, by sharing one lock:

```csharp
var count = 0;
var counter = new StateMachine<string, string>("Counting");
counter.Configure("Counting").InternalTransition("Count", () => count++);

var gate = new object();
using var finished = new ManualResetEventSlim();

var source = Observable.Range(1, 10_000, System.Reactive.Concurrency.NewThreadScheduler.Default)
    .Select(_ => "Count")
    .Synchronize(gate)
    .Finally(finished.Set);

using var input = counter.FireFrom(source);

while (!finished.IsSet)
{
    lock (gate)
    {
        counter.EvaluateTriggers();
    }
}

Console.WriteLine($"{count} triggers were processed.");
```

```text
10000 triggers were processed.
```

Without the lock, a trigger soon overlaps a query and fails. The machine reports such a failure on its `Errors` stream, but
nobody is subscribed here, so the exception would be thrown on the source's own thread, where nothing catches it and it ends
the program.
[Sources that emit on several threads](observable-surface.md#sources-that-emit-on-several-threads) has other ways to
take turns.

**Finish configuring a machine before other threads use it.** A machine refuses to be configured while a query is running,
but it does not notice the opposite: a query that starts while another thread is in the middle of configuring.

## Watching what is allowed

`TriggerEvaluations` delivers the list that `EvaluateTriggers()` returns: once when you subscribe, and again after each
trigger that ran, if the list is then different. This keeps a set of buttons up to date:

```csharp
var order = new StateMachine<string, string>("Draft");
order.Configure("Draft").Permit("Submit", "Submitted").Permit("Cancel", "Cancelled");
order.Configure("Submitted").Permit("Ship", "Shipped").Permit("Cancel", "Cancelled");

string[] buttons = ["Submit", "Ship", "Cancel"];

using var watching = order.TriggerEvaluations.Subscribe(evaluations =>
{
    var enabled = buttons.Where(button =>
        evaluations.Any(evaluation => evaluation.Trigger == button && evaluation.Status == TriggerStatus.Permitted));

    Console.WriteLine($"{order.State}: {string.Join(", ", enabled)}");
});

order.Fire("Submit");
order.Fire("Ship");
```

```text
Draft: Submit, Cancel
Submitted: Ship, Cancel
Shipped: 
```

- The first line was printed by subscribing, before any trigger was fired.
- In Submitted, the Submit button goes off because its trigger is **missing** from the list, not because it is blocked.
  Start from your buttons and look each one up, as here. A loop over the list would leave Submit enabled.
- Shipped has no registrations, so its list is empty and every button is off.

A button whose trigger carries a payload is `DependsOnPayload` in the list. Ask about it with `EvaluateTrigger` and the
payload, as the [WizardButtons sample](../../samples/WizardButtons/README.md) does.

### When subscribers are notified

A new list is made after the trigger's last action, and before the next queued trigger runs:

```mermaid
sequenceDiagram
    autonumber
    participant Caller
    participant Machine
    participant Actions
    participant Subscribers
    Caller->>Machine: Fire(trigger)
    Machine->>Actions: exit actions, then the transition action
    Note over Machine: commit: State = destination
    Machine->>Subscribers: Transitioned, then States if the state changed
    Machine->>Actions: entry actions
    Machine->>Subscribers: TransitionCompleted
    opt TriggerEvaluations has a subscriber
        Machine->>Machine: run the current state's guards
        Machine->>Subscribers: TriggerEvaluations, if the list differs from their last one
    end
    Note over Machine: run the next queued trigger in the same way, if there is one
    Machine-->>Caller: Transition
```

A trigger that an action fires is queued, so it gets a list of its own: if entering B fires a trigger that moves on to C, a
subscriber receives the list for B and then the list for C. A trigger that is blocked, unhandled or faulted did not run to
the end, so no list is made for it.

| What happens | Is a subscriber notified? |
| ------------ | ------------------------- |
| You subscribe | Yes, with the current list |
| A trigger moves the machine, or re-enters a state | If the list differs from the last one it received |
| An internal transition runs, with or without an action | If the list differs from the last one it received |
| A trigger is blocked | No. Use [`Blocked`](#when-a-trigger-is-refused) |
| Data that a guard reads changes, and no trigger is fired | No. The machine cannot see it |
| The machine is configured after you subscribed | No. The next trigger that runs brings the list up to date |
| An action throws | No, even when the state has already changed |
| A guard throws while the list is being made | No, and [the exception leaves `Fire`](#a-guard-that-throws-while-the-list-is-made) |
| Somebody else subscribes | No. Only the new subscriber receives a list |

Two lists are the same when they hold the same triggers in the same order, with the same statuses and failed guards.

While nobody is subscribed, no list is made and no guard runs for it. With several subscribers, the guards run once for
all of them.

A trigger that a subscriber fires is queued, as on every stream. If it is fired from the list received while subscribing,
it runs after that list has been delivered and before `Subscribe` returns.

### When the list is out of date

The machine cannot see data change. Here an item comes into stock, and nothing is notified until a trigger runs:

```csharp
var stock = 0;
var shop = new StateMachine<string, string>("Open");

shop.Configure("Open")
    .PermitIf("Buy", "Sold", () => stock > 0, guardDescription: "the item must be in stock")
    .InternalTransition("Refresh");

using var watching = shop.TriggerEvaluations.Subscribe(evaluations =>
    Console.WriteLine($"List: {string.Join(", ", evaluations.Select(item => $"{item.Trigger} {item.Status}"))}"));

stock = 1;
Console.WriteLine($"Asked: Buy {shop.EvaluateTrigger("Buy").Status}");

shop.Fire("Refresh");
```

```text
List: Buy Blocked, Refresh Permitted
Asked: Buy Permitted
List: Buy Permitted, Refresh Permitted
```

There are two ways to deal with it:

- **Ask again** when you know the data changed. A query is always current.
- **Fire a trigger that does nothing**, so that every subscriber hears of it. Here it is `Refresh`, an internal transition
  with no action. It has to be registered in every state you fire it in, and it appears in the list like any other trigger.

The list is also out of date after an entry action threw: the machine is in the new state, and no list was made for it. Ask
again once you have caught the exception. An exit or transition action throws before the state changes, so the list you have
is still for the right state.

### A guard that throws while the list is made

Making the list runs the guards of every trigger in the new state, not only those of the trigger you fired. If one throws,
`Fire` throws, although its own transition succeeded:

```csharp
var order = new StateMachine<string, string>("Draft");
order.Configure("Draft").Permit("Submit", "Submitted");
order.Configure("Submitted").PermitIf("Ship", "Shipped", () => throw new TimeoutException("The warehouse did not answer."));

using var watching = order.TriggerEvaluations.Subscribe(evaluations => Console.WriteLine($"{evaluations.Count} trigger(s)"));

try
{
    order.Fire("Submit");
}
catch (TimeoutException exception)
{
    Console.WriteLine($"Fire threw: {exception.Message}");
}

Console.WriteLine($"The order is {order.State}.");
```

```text
1 trigger(s)
Fire threw: The warehouse did not answer.
The order is Submitted.
```

The transition stands, and any triggers queued behind it are discarded. Without the subscriber, `Fire` would have returned
normally. When the trigger came from an observable, the exception goes to `Errors` instead
([Triggers from observables](error-handling.md#triggers-from-observables)). When a guard throws while you subscribe, the
exception leaves `Subscribe` and you are not subscribed.

### In a user interface

Use `ObserveOn` to bring the list to the thread that owns the buttons, and use the list you are given:

```csharp
using var watching = order.TriggerEvaluations
    .ObserveOn(userInterfaceThread)
    .Subscribe(evaluations => UpdateButtons(evaluations));
```

Do not call `EvaluateTriggers()` or `EvaluateTrigger` in that subscriber when triggers are fired on another thread. It runs
after `Fire` has moved on, so the query could overlap the next trigger, and one of the two would throw. When the interface has
to ask, for example about a form the user is typing in, make the two threads [take turns](#from-another-thread), or fire every
trigger on the interface's own thread.

## When a trigger is refused

`Fire` returns a blocked result to its caller. A trigger from an observable has no caller, and `Blocked` reports it:

```csharp
var isLocked = true;
var door = new StateMachine<string, string>("Closed");
door.Configure("Closed").PermitIf("Open", "Opened", () => !isLocked, guardDescription: "the door must be unlocked");

using var refusals = door.Blocked.Subscribe(transition =>
    Console.WriteLine($"Refused {transition.Trigger} in {transition.Source}: {string.Join(", ", transition.FailedGuards)}"));

using var input = door.FireFrom(Observable.Return("Open"));

var result = door.Fire("Open");
Console.WriteLine($"Fire returned {result.Kind}.");
```

```text
Refused Open in Closed: the door must be unlocked
Refused Open in Closed: the door must be unlocked
Fire returned Blocked.
```

The first line came from the observable and the second from `Fire`: `Blocked` reports both. Being blocked is one of several
things that can stop a trigger:

| What happened | `Fire` | A trigger from an observable | On `Blocked`? |
| ------------- | ------ | ---------------------------- | ------------- |
| **Blocked**: every guard failed, no fallback | Returns a `Blocked` result | The source carries on | Yes |
| **Unhandled**: the state has no registration | Throws `InvalidOperationException` | Reported on `Errors` | No |
| **Faulted**: a guard, an action or a destination function threw | Throws that exception | Reported on `Errors` | No |
| **Not refused**: the guards failed, and the fallback applied | Returns the fallback's transition, with no failed guards | The source carries on | No |

- `Errors` reports only triggers that came from an observable. When nobody is subscribed to it, the exception is thrown back
  into the source ([With nobody subscribed](error-handling.md#with-nobody-subscribed)).
- `Blocked` is notified before `Fire` returns, and does not repeat past refusals to a new subscriber.
- A guard that failed is reported only when the trigger was blocked. When a later guard passed or the fallback applied, the
  machine accepted the trigger, and there is nothing to explain.

## What a machine is configured to do

`GetDefinition()` returns everything the machine was told: its states, its triggers, where each trigger leads, and the guards
and actions on the way.

```csharp
var order = new StateMachine<string, string>("Draft");

order.Configure("Draft")
    .PermitOtherwise("Submit", "Rejected", () => Console.WriteLine("Sorry."))
    .PermitIf("Submit", "Submitted", () => true, () => Console.WriteLine("Thanks."),
        guardDescription: "the order must have an item", actionDescription: "thank the customer");

order.Configure("Submitted")
    .OnEntryFrom("Submit", () => Console.WriteLine("Mail."), actionDescription: "email a receipt")
    .OnExit(() => Console.WriteLine("Mail."))
    .InternalTransition("AddNote");

foreach (var state in order.GetDefinition().States)
{
    Console.WriteLine(state.State);

    foreach (var action in state.EntryActions)
    {
        Console.WriteLine($"  entry from [{string.Join(", ", action.Triggers)}]: {action.Description}");
    }

    foreach (var transition in state.Transitions)
    {
        Console.WriteLine($"  {transition.Trigger}: {transition.Kind} to {string.Join(", ", transition.Destinations)}");
        Console.WriteLine($"    guard: {transition.Guard?.Description ?? "none"}");
        Console.WriteLine($"    action: {transition.Action?.Description ?? "none"}");
        Console.WriteLine($"    fallback: {transition.IsFallback}");
    }

    foreach (var action in state.ExitActions)
    {
        Console.WriteLine($"  exit: {action.Description}");
    }
}
```

```text
Draft
  Submit: Move to Submitted
    guard: the order must have an item
    action: thank the customer
    fallback: False
  Submit: Move to Rejected
    guard: none
    action: () => Console.WriteLine("Sorry.")
    fallback: True
Rejected
Submitted
  entry from [Submit]: email a receipt
  AddNote: Internal to Submitted
    guard: none
    action: none
    fallback: False
  exit: () => Console.WriteLine("Mail.")
```

- **Descriptions.** The entry and exit actions of Submitted run the same code. One was given a description; the other is
  described by its source text, exactly as it was written. Guards work the same way.
- **Order.** The fallback comes last although it was registered first, because the machine tries it last. States and triggers
  are in the order the configuration first names them, so Rejected comes before Submitted.
- **Rejected** was never configured. It is listed because a transition leads to it.
- **An internal transition or a reentry** has its own state as its destination.
- **Nothing ran.** `Sorry.`, `Thanks.` and `Mail.` were not printed as messages.

The definition also has `InitialState`, and `Triggers`, which gives each trigger's payload type. What else to know:

- It is a snapshot: one taken before the configuration was finished does not change as you go on.
- It does not say which state the machine is in now. Read `State` for that.
- Machines are not created from it. It is for reading, for example in a report, a diagram or a test.
- Two definitions with the same content are equal, so a test can compare them.

### Where a dynamic permit leads

A function chooses the destination of a dynamic permit, and a machine cannot look inside a function. You can list the states
it can return, and the machine then holds it to that list:

```csharp
var score = 720;
var loan = new StateMachine<string, string>("Draft");

loan.Configure("Draft")
    .PermitDynamic("Assess", () => score >= 700 ? "Approved" : "Referred", possibleDestinations: ["Approved", "Declined"]);

var states = loan.GetDefinition().States.Select(state => state.State);
Console.WriteLine($"States: {string.Join(", ", states)}");

score = 600;

try
{
    loan.Fire("Assess");
}
catch (InvalidOperationException exception)
{
    Console.WriteLine(exception.Message);
}

Console.WriteLine($"The loan is {loan.State}.");
```

```text
States: Draft, Approved, Declined
Trigger 'Assess' cannot leave state 'Draft': its destination function returned 'Referred', which is not one of its possible destinations. Add 'Referred' to possibleDestinations, or correct the function.
The loan is Draft.
```

The list is what makes the definition complete. For a machine that starts in Draft, with one dynamic permit whose function
returns `Approved`:

| `possibleDestinations` | `Fire` | The transition's `Destinations` | States in the definition |
| ---------------------- | ------ | ------------------------------- | ------------------------ |
| Not given | Moves to Approved | An empty list | Draft |
| `["Approved", "Declined"]` | Moves to Approved | Approved, Declined | Draft, Approved, Declined |
| `["Declined"]` | Throws before any action runs, and stays in Draft | Declined | Draft, Declined |

- `IsDynamic` is `true` in all three rows, because a function chooses. When it is `true` and `Destinations` is empty, nobody has
  said where the transition leads. An unlisted state is in the definition only if something else names it.
- The rule includes the current state: a function that returns it to re-enter the state needs it in the list.
- An empty list, or one that contains `null`, throws `ArgumentException` when you configure it.

## Where the rules are decided

- [ADR-0009](../adr/ADR-0009-asking-about-a-trigger-runs-its-guards-under-the-rules-of-a-firing.md): asking about a trigger
  runs its guards, under the rules of a firing.
- [ADR-0010](../adr/ADR-0010-a-machine-describes-its-configuration-as-a-typed-immutable-snapshot.md): the definition is a
  typed, immutable snapshot.
- [ADR-0007](../adr/ADR-0007-notifications-are-delivered-synchronously-at-fixed-points.md): when streams are notified.
