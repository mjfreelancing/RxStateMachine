# RxStateMachine

A generic, type-safe, observable-first state machine library for .NET, built on System.Reactive.

RxStateMachine keeps the familiar fluent configuration style of .NET state machine libraries, but makes
the machine natively observable: its state, transitions and errors are reactive streams, and triggers
can be fired directly or wired from any other observable.

## Status

**In development.** This version provides core transitions: states, triggers, guards, entry, exit and
transition actions, typed payloads, and triggers fired with `Fire`. The observable streams arrive in a
later version. Follow the [repository](https://github.com/mjfreelancing/RxStateMachine) for progress.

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

[How transitions work](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/transitions.md) explains what runs when a
trigger is fired, in what order, and where the machine is left when your code throws. The
[samples](https://github.com/mjfreelancing/RxStateMachine/tree/main/samples) are complete programs, each with comments for a reader new to state
machines.

## Links

- [Source code and documentation](https://github.com/mjfreelancing/RxStateMachine)
- [Changelog](https://github.com/mjfreelancing/RxStateMachine/blob/main/CHANGELOG.md)
- [Report a security vulnerability](https://github.com/mjfreelancing/RxStateMachine/security/policy)
- [License (MIT)](https://github.com/mjfreelancing/RxStateMachine/blob/main/LICENSE)
