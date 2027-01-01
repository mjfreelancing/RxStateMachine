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

In this example, from the
[OrderProgress sample](https://github.com/mjfreelancing/RxStateMachine/blob/main/samples/OrderProgress/Program.cs),
an order is packed, shipped and delivered. A log and a progress bar follow it by subscribing to the machine.

```csharp
using RxStateMachine;

using var order = new StateMachine<OrderState, OrderTrigger>(OrderState.Placed);

// Each state says which triggers it accepts, and where they lead.
order.Configure(OrderState.Placed).Permit(OrderTrigger.Pack, OrderState.Packed);
order.Configure(OrderState.Packed).Permit(OrderTrigger.Ship, OrderState.Shipped);
order.Configure(OrderState.Shipped).Permit(OrderTrigger.Deliver, OrderState.Delivered);

// Transitioned gives each move.
using var log = order.Transitioned.Subscribe(transition =>
    Console.WriteLine($"{transition.Trigger}: {transition.Source} -> {transition.Destination}"));

// States gives the current state at once, and then each change.
using var display = order.States.Subscribe(state => ShowProgress(state));

order.Fire(OrderTrigger.Pack);
order.Fire(OrderTrigger.Ship);
order.Fire(OrderTrigger.Deliver);

// Draws one mark for each step reached and a dot for each still to come.
void ShowProgress(OrderState state)
{
    var stepCount = Enum.GetValues<OrderState>().Length;
    var stepsReached = (int)state + 1;
    var bar = new string('#', stepsReached).PadRight(stepCount, '.');

    Console.WriteLine($"[{bar}] {state}");
}
```

Paste the types it uses below it, in the same `Program.cs`:

```csharp
internal enum OrderState
{
    Placed,
    Packed,
    Shipped,
    Delivered
}

internal enum OrderTrigger
{
    Pack,
    Ship,
    Deliver
}
```

It prints:

```text
[#...] Placed
Pack: Placed -> Packed
[##..] Packed
Ship: Packed -> Shipped
[###.] Shipped
Deliver: Shipped -> Delivered
[####] Delivered
```

The first line is printed before any trigger is fired, because a new subscriber to `States` receives the current state. You do
not have to subscribe to anything: `Fire` also returns what happened.

### What else it can do

| To do this | See the sample | Explained in |
| ---------- | -------------- | ------------ |
| Guard a trigger, or send data with it | [OrderLifecycle](https://github.com/mjfreelancing/RxStateMachine/blob/main/samples/OrderLifecycle/README.md) | [How transitions work](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/transitions.md) |
| Retry, re-enter a state, or choose the destination as the trigger fires | [ConnectionLifecycle](https://github.com/mjfreelancing/RxStateMachine/blob/main/samples/ConnectionLifecycle/README.md) | [How transitions work](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/transitions.md) |
| Fire triggers from an observable | [DeviceConnection](https://github.com/mjfreelancing/RxStateMachine/blob/main/samples/DeviceConnection/README.md) | [How the observable surface works](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/observable-surface.md) |
| Keep buttons up to date, or say why one is disabled | [WizardButtons](https://github.com/mjfreelancing/RxStateMachine/blob/main/samples/WizardButtons/README.md) | [How to ask a machine about itself](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/introspection.md) |
| List what a machine is configured to do | [MachineReport](https://github.com/mjfreelancing/RxStateMachine/blob/main/samples/MachineReport/README.md) | [How to ask a machine about itself](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/introspection.md) |
| Handle failures | [PaymentMessages](https://github.com/mjfreelancing/RxStateMachine/blob/main/samples/PaymentMessages/README.md) | [How failures surface](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/error-handling.md) |

The [FAQ](https://github.com/mjfreelancing/RxStateMachine/blob/main/docs/explanation/faq.md) covers what may surprise you if you know another library. All the
[samples](https://github.com/mjfreelancing/RxStateMachine/blob/main/samples/README.md) are complete programs, each with comments for a reader new to state machines.

## Links

- [Source code and documentation](https://github.com/mjfreelancing/RxStateMachine)
- [Changelog](https://github.com/mjfreelancing/RxStateMachine/blob/main/CHANGELOG.md)
- [Report a security vulnerability](https://github.com/mjfreelancing/RxStateMachine/security/policy)
- [License (MIT)](https://github.com/mjfreelancing/RxStateMachine/blob/main/LICENSE)
