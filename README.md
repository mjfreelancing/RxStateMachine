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

In this example, from the
[OrderProgress sample](samples/OrderProgress/Program.cs),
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
| Guard a trigger, or send data with it | [OrderLifecycle](samples/OrderLifecycle/README.md) | [How transitions work](docs/explanation/transitions.md) |
| Retry, re-enter a state, or choose the destination as the trigger fires | [ConnectionLifecycle](samples/ConnectionLifecycle/README.md) | [How transitions work](docs/explanation/transitions.md) |
| Fire triggers from an observable | [DeviceConnection](samples/DeviceConnection/README.md) | [How the observable surface works](docs/explanation/observable-surface.md) |
| Keep buttons up to date, or say why one is disabled | [WizardButtons](samples/WizardButtons/README.md) | [How to ask a machine about itself](docs/explanation/introspection.md) |
| List what a machine is configured to do | [MachineReport](samples/MachineReport/README.md) | [How to ask a machine about itself](docs/explanation/introspection.md) |
| Handle failures | [PaymentMessages](samples/PaymentMessages/README.md) | [How failures surface](docs/explanation/error-handling.md) |

The [FAQ](docs/explanation/faq.md) covers what may surprise you if you know another library. All the
[samples](samples/README.md) are complete programs, each with comments for a reader new to state machines.
To run the one above, use this command from the repository root:

```shell
dotnet run --project samples/OrderProgress
```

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
