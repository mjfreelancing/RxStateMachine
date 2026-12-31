# RxStateMachine

A generic, type-safe, observable-first state machine library for .NET, built on System.Reactive.

RxStateMachine keeps the familiar fluent configuration style of .NET state machine libraries, but makes
the machine natively observable: its state, transitions and errors are reactive streams, and triggers
can be fired directly or wired from any other observable.

## Status

**In development.** This version provides core transitions (states, triggers, guards, entry, exit and
transition actions, and typed payloads), streams of the state, transitions and errors, triggers from
observables, and introspection: what each trigger would do, why one was refused, and what the machine is
configured to do. Follow the [repository](https://github.com/mjfreelancing/RxStateMachine) for progress.

## Install

```shell
dotnet add package RxStateMachine
```

RxStateMachine targets .NET 10 and later and depends on
[System.Reactive](https://www.nuget.org/packages/System.Reactive).

## Getting started

This example, from the
[OrderLifecycle sample](https://github.com/mjfreelancing/RxStateMachine/blob/main/samples/OrderLifecycle/Program.cs),
takes an order from draft to shipped.

```csharp
using RxStateMachine;

const decimal OrderTotal = 25m;
var items = new List<string>();

// An order starts as a draft. Pay carries a Payment, declared once.
var order = new StateMachine<OrderState, OrderTrigger>(OrderState.Draft);
var pay = order.SetTriggerPayload<Payment>(OrderTrigger.Pay);

// Each state says which triggers it accepts, under which guards, and what runs on the way.
order.Configure(OrderState.Draft)
    .OnExit(() => Console.WriteLine($"The order is locked with {items.Count} item(s)."))
    .PermitIf(OrderTrigger.Submit, OrderState.Submitted, () => items.Count > 0, "the order must have at least one item");

order.Configure(OrderState.Submitted)
    .PermitIf(pay, OrderState.Paid, payment => payment.Amount >= OrderTotal, "the payment must cover the total")
    .PermitOtherwise(pay, OrderState.PaymentDeclined, payment => Console.WriteLine($"A payment of {payment.Amount} was declined."));

order.Configure(OrderState.PaymentDeclined)
    .PermitIf(pay, OrderState.Paid, payment => payment.Amount >= OrderTotal, "the payment must cover the total");

order.Configure(OrderState.Paid)
    .OnEntryFrom(pay, payment => Console.WriteLine($"Received {payment.Amount}; the order is paid."))
    .Permit(OrderTrigger.Ship, OrderState.Shipped);

order.Configure(OrderState.Shipped).OnEntry(transition => Console.WriteLine($"Shipped after {transition.Trigger}."));

// A failed guard is an expected outcome: the trigger is blocked, and the result says why.
var blocked = order.Fire(OrderTrigger.Submit);
Console.WriteLine($"{blocked.Kind}: {string.Join(", ", blocked.FailedGuards)}");

items.Add("Lamp");
order.Fire(OrderTrigger.Submit);

// A short payment fails the guard, so the fallback declines it; a full one is accepted.
var shortPayment = new Payment(10m);
order.Fire(pay, shortPayment);

var fullPayment = new Payment(OrderTotal);
order.Fire(pay, fullPayment);

order.Fire(OrderTrigger.Ship);
Console.WriteLine($"The order is {order.State}.");
```

The types it uses come from the same sample. Paste them below the program, in the same `Program.cs`:

```csharp
internal enum OrderState
{
    Draft,
    Submitted,
    PaymentDeclined,
    Paid,
    Shipped
}

internal enum OrderTrigger
{
    Submit,
    Pay,
    Ship
}

internal sealed record Payment(decimal Amount);
```

It prints:

```text
Blocked: the order must have at least one item
The order is locked with 1 item(s).
A payment of 10 was declined.
Received 25; the order is paid.
Shipped after Ship.
The order is Shipped.
```

### Watching a machine, and driving it from an observable

A machine's state is a stream you can subscribe to. This example, from the
[DeviceConnection sample](https://github.com/mjfreelancing/RxStateMachine/blob/main/samples/DeviceConnection/Program.cs), prints each state a device is in:

```csharp
using System.Reactive.Linq;

using RxStateMachine;

using var device = new StateMachine<DeviceState, DeviceEvent>(DeviceState.Offline);

device.Configure(DeviceState.Offline).Permit(DeviceEvent.Connected, DeviceState.Online);
device.Configure(DeviceState.Online).Permit(DeviceEvent.Dropped, DeviceState.Offline);

// A new subscriber receives the current state at once, and then every change.
using var status = device.States.Subscribe(state => Console.WriteLine($"The device is {state}."));
```

Triggers can come from any observable. Here it is an array; it could as well be a message queue or a timer. A trigger
that fails is reported on `Errors`, and the ones after it are still processed:

```csharp
var events = new[]
{
    DeviceEvent.Connected,
    DeviceEvent.Dropped,
    DeviceEvent.Dropped,
    DeviceEvent.Connected
}.ToObservable();

// The second Dropped makes no sense while the device is Offline. Subscribe before connecting the events.
using var failures = device.Errors.Subscribe(error =>
    Console.WriteLine($"{error.Trigger} could not be processed while {error.State}."));

// Every event is fired as a trigger, in order.
using var input = device.FireFrom(events);
```

These are the types it uses:

```csharp
internal enum DeviceState
{
    Offline,
    Online
}

internal enum DeviceEvent
{
    Connected,
    Dropped
}
```

It prints:

```text
The device is Offline.
The device is Online.
The device is Offline.
Dropped could not be processed while Offline.
The device is Online.
```

### Asking what is allowed

A machine can say what it would do with a trigger before you fire it, so a user interface does not have to repeat its rules.
This example, from the
[WizardButtons sample](https://github.com/mjfreelancing/RxStateMachine/blob/main/samples/WizardButtons/Program.cs), asks why the Next button of a
wizard is disabled:

```csharp
using RxStateMachine;

var form = new DetailsForm("");
var isTermsAccepted = false;

using var wizard = new StateMachine<WizardStep, WizardTrigger>(WizardStep.Details);

// Next carries the form, so whether it is allowed depends on what the user has typed.
var next = wizard.SetTriggerPayload<DetailsForm>(WizardTrigger.Next);

wizard.Configure(WizardStep.Details)
    .PermitIf(next, WizardStep.Review, details => details.Name.Length > 0, guardDescription: "a name must be given");

wizard.Configure(WizardStep.Review)
    .Permit(WizardTrigger.Back, WizardStep.Details)
    .InternalTransition(WizardTrigger.AcceptTerms, () => isTermsAccepted = true)
    .PermitIf(WizardTrigger.Submit, WizardStep.Submitted, () => isTermsAccepted, guardDescription: "the terms must be accepted");

// Next is disabled, and the machine can say why. This asks about one trigger, with its payload.
var refusal = wizard.EvaluateTrigger(next, form);
Console.WriteLine($"          Next is disabled because {string.Join(", ", refusal.FailedGuards)}.");
```

These are the types it uses:

```csharp
internal enum WizardStep
{
    Details,
    Review,
    Submitted
}

internal enum WizardTrigger
{
    Back,
    Next,
    Submit,
    AcceptTerms
}

internal sealed record DetailsForm(string Name);
```

It prints:

```text
          Next is disabled because a name must be given.
```

To keep every button up to date, the sample subscribes to `TriggerEvaluations`. It delivers what the machine would
do with each trigger, once now and again after each trigger that changes it:

```csharp
using var watching = wizard.TriggerEvaluations.Subscribe(evaluations =>
{
    foreach (var button in buttons.Keys)
    {
        // A trigger the step does not handle is not in the list, so its button has to be disabled too.
        var evaluation = evaluations.FirstOrDefault(item => item.Trigger == button);
        buttons[button] = evaluation is not null && IsEnabled(evaluation);
    }

    Draw();
});
```

A machine also reports the triggers it refused, on `Blocked`, and describes its whole configuration, with `GetDefinition()`.
[How to ask a machine about itself](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/introspection.md) covers all of it, with tables of cases.

[How transitions work](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/transitions.md) explains what runs when a
trigger is fired, in what order, and where the machine is left when your code throws.
[How the observable surface works](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/observable-surface.md) covers the
streams and triggers from observables, [How failures surface](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/error-handling.md)
every way something can go wrong, and the [FAQ](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/faq.md)
what may surprise you if you know another library. The
[samples](https://github.com/mjfreelancing/RxStateMachine/tree/main/samples) are complete programs, each with comments for a reader new to state
machines.

## Links

- [Source code and documentation](https://github.com/mjfreelancing/RxStateMachine)
- [Changelog](https://github.com/mjfreelancing/RxStateMachine/blob/main/CHANGELOG.md)
- [Report a security vulnerability](https://github.com/mjfreelancing/RxStateMachine/security/policy)
- [License (MIT)](https://github.com/mjfreelancing/RxStateMachine/blob/main/LICENSE)
