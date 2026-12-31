<table>
  <tr>
    <td width="340" valign="top">
      <img src="resources/RSM.png" alt="RxStateMachine" width="320"/>
    </td>
    <td valign="top">

# RxStateMachine

[![CI](https://github.com/mjfreelancing/RxStateMachine/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/mjfreelancing/RxStateMachine/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/v/RxStateMachine)](https://www.nuget.org/packages/RxStateMachine)
![Status](https://img.shields.io/badge/status-in%20development-yellow)
![License](https://img.shields.io/badge/license-MIT-green)

> **Define your state machines in a few lines of type-safe C#; subscribe to state and transitions
> like any other reactive stream; and wire triggers from anything that emits values — or just call
> `Fire()` when that's simpler.**

**RxStateMachine** is a generic, type-safe, **observable-first** state machine library for .NET 10
and later, built on System.Reactive (Rx.NET).

</td>
</tr>
</table>

> **Status: in development.** Core transitions (states, triggers, guards, actions and typed payloads),
> the observable surface (streams of the state, transitions and errors, and triggers from observables) and
> introspection (what each trigger would do, why one was refused, and what the machine is configured to do) are
> available ([Getting started](#getting-started)). The other capabilities below are still being worked out
> one feature at a time (see [How the project is planned](#how-the-project-is-planned)), so where this
> README describes them it describes intent, not a shipped API. This README is updated as each feature is
> agreed and delivered.

## What it is

Order lifecycles, payment flows, approval workflows, device connections, background jobs and UI
wizards are all finite-state processes. Hand-rolled `enum` + `switch` code becomes hard to maintain
and test as guards, side effects and async steps accumulate.

The established .NET state machine libraries are built around events and imperative `Fire()` calls.
RxStateMachine keeps their familiar fluent configuration style, but makes the machine **natively
observable**:

- **Producer.** The machine exposes its current state, its transitions and the failures of triggers it
  receives from observables as observable streams, so UI binding, telemetry and persistence are plain
  LINQ over a stream.
- **Consumer.** Triggers can be pushed imperatively with `Fire(...)`, or wired straight from any other
  observable — a message bus, UI events, timers, webhooks — with no adapters.

Underneath, the transition engine is a classic imperative state machine (guards, entry/exit actions,
async work, validation), so business logic stays readable and debuggable while every transition is
available to reactive consumers. A caller who only ever uses `Fire()` should not need to know Rx.

## Goals

These are the draft goals the planning works toward; each is confirmed or revised as the feature that
delivers it goes through discovery.

- **Reusable anywhere.** One framework-agnostic package with no dependency on any UI, DI, messaging or
  storage framework, used the same way in console apps, services, desktop and mobile clients, and IoT
  gateways.
- **Observable-first.** The machine composes with Rx directly, as both a producer and a consumer.
- **Type-safe.** Generic states and triggers, typed trigger payloads, and configuration mistakes caught
  at compile time or at startup rather than in production.
- **Familiar.** Covers the constructs people use most in existing state machine libraries: guards,
  entry/exit/transition actions, internal and reentrant transitions, parameterized triggers, async,
  introspection, hierarchical states and persistence hooks.
- **Low friction.** A small fluent API, thorough XML documentation, and runnable samples for common
  scenarios.
- **Production-grade.** Deterministic and testable (including virtual time), with a documented
  threading model and explicit error handling.

**Not planned:** a visual designer (diagram _export_ is in scope), a long-running workflow or saga
orchestration engine, ties to any DI container, ORM or messaging framework, source generation, or a
replacement for Rx itself.

## Getting started

Core transitions are available today. This example, from the
[OrderLifecycle sample](samples/OrderLifecycle/Program.cs), takes an order from draft to shipped.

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
[DeviceConnection sample](samples/DeviceConnection/Program.cs), prints each state a device is in:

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
This example, from the [WizardButtons sample](samples/WizardButtons/Program.cs), asks why the Next button of a wizard is
disabled:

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
[How to ask a machine about itself](docs/explanation/introspection.md) covers all of it, with tables of cases.

[How transitions work](docs/explanation/transitions.md) explains what runs when a trigger is fired, in
what order, and where the machine is left when your code throws.
[How the observable surface works](docs/explanation/observable-surface.md) covers the streams and triggers from
observables, [How failures surface](docs/explanation/error-handling.md) every way something can go wrong, and the
[FAQ](docs/explanation/faq.md) what may surprise you if you know another library. The [samples](samples/README.md) are
complete programs, each with comments for a reader new to state machines; run one with
`dotnet run --project samples/OrderLifecycle`.

## How the project is planned

Each feature goes through **discovery**: numbered question rounds that produce a PRD (product
requirements document) in which every requirement traces back to an agreed answer. The PRD is then
**delivered** in small, test-first stages. Technical decisions that outlive a single feature are
recorded as ADRs (architecture decision records). Features are discovered one at a time, as each
becomes next, rather than specified up front.

| Where                                                   | What                                                                                   |
| ------------------------------------------------------- | -------------------------------------------------------------------------------------- |
| [docs/adr/](docs/adr/README.md)                         | Architecture decision records                                                          |
| [docs/prd/](docs/prd/README.md)                         | Feature index and PRDs                                                                 |
| [docs/standards/](docs/standards/README.md)             | Agreed coding and engineering conventions                                              |
| [docs/README.md](docs/README.md)                        | Map of all the documentation                                                           |

Project foundations (build, packaging, CI), core transitions, the observable surface and trigger input, and
introspection are in place. The capabilities still to come, in no committed order: async and error policies,
timers and external state storage, hierarchical states, snapshot persistence, diagram export (Mermaid and D2),
and an opt-in thread-safe queued mode.

## Repository layout

```
.config/      Local .NET tools (ReportGenerator, for coverage reports)
.github/      The CI workflow, agent instructions, skills and the docs-check script
.vscode/      The VS Code task that runs coverage
benchmarks/   The BenchmarkDotNet project for the transition engine
docs/         PRDs, ADRs, standards, explanation pages and the documentation map
resources/    Logo, artwork and the package icon
samples/      Runnable console samples, indexed in samples/README.md
src/          The RxStateMachine library and its package readme
tests/        The unit tests
```


## Building

You need the .NET SDK version pinned in [global.json](global.json), the .NET 10 runtime, PowerShell 7
and [Pester](https://pester.dev/) 5 (not 6: [build.md](docs/standards/build.md) rule 1 says why). From the
repository root:

```powershell
./build.ps1          # restore, build, test every target, check formatting and documentation, pack
./build.ps1 -Audit   # check every package for known vulnerabilities
./coverage.ps1       # write a coverage report to CoverageReport/ and open it
./consumer.ps1       # build, then create a console project that uses the local package
```

`build.ps1` is the same check CI runs on every pull request. In VS Code, the **Coverage** task runs
`coverage.ps1`. Visual Studio needs a version that can load the pinned SDK
([build.md](docs/standards/build.md) rule 12).

Use `consumer.ps1` to try a change by hand as a user of the package would. It asks for the cached version to
delete, and for the folder and name of the new project ([packaging.md](docs/standards/packaging.md) rule 10).

The [allocation history](docs/allocation-history.md) gives representative timings and allocated bytes for a
transition, and the command that runs the benchmarks on your own hardware.

## License

[MIT](./LICENSE) © 2026 Malcolm Smith
