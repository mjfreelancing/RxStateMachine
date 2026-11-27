<table>
  <tr>
    <td width="340" valign="top">
      <img src="Resources/RSM.png" alt="RxStateMachine" width="320"/>
    </td>
    <td valign="top">

# RxStateMachine

![Status](https://img.shields.io/badge/status-in%20planning-yellow)
![License](https://img.shields.io/badge/license-MIT-green)

> **Define your state machines in a few lines of type-safe C#; subscribe to state and transitions
> like any other reactive stream; and wire triggers from anything that emits values — or just call
> `Fire()` when that's simpler.**

**RxStateMachine** is a generic, type-safe, **observable-first** state machine library for .NET 10
and later, built on System.Reactive (Rx.NET).

</td>
</tr>
</table>

> **Status: in planning.** There is no code yet. Requirements are being worked out one feature at a
> time (see [How the project is planned](#how-the-project-is-planned)), so everything below describes
> intent, not a shipped API. This README is updated as each feature is agreed and delivered.

## What it is

Order lifecycles, payment flows, approval workflows, device connections, background jobs and UI
wizards are all finite-state processes. Hand-rolled `enum` + `switch` code becomes hard to maintain
and test as guards, side effects and async steps accumulate.

The established .NET state machine libraries are built around events and imperative `Fire()` calls.
RxStateMachine keeps their familiar fluent configuration style, but makes the machine **natively
observable**:

- **Producer.** The machine exposes its current state, transitions, guard results, permitted triggers
  and errors as observable streams, so UI binding, telemetry and persistence are plain LINQ over a
  stream.
- **Consumer.** Triggers can be pushed imperatively with `Fire(...)`, or wired straight from any other
  observable — a message bus, UI events, timers, webhooks — with no adapters.

Underneath, the transition engine is a classic imperative state machine (guards, entry/exit actions,
async work, validation), so business logic stays readable and debuggable while every outcome is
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

## A quick look

Illustrative only — the API is designed feature by feature and these names may change.

```csharp
var machine = new StateMachine<OrderState, OrderTrigger>(OrderState.Draft);

machine.Configure(OrderState.Draft)
    .Permit(OrderTrigger.Submit, OrderState.Submitted);

machine.Configure(OrderState.Submitted)
    .PermitIf(OrderTrigger.Pay, OrderState.Paid, () => _payment.Succeeded, "payment confirmed")
    .Permit(OrderTrigger.Cancel, OrderState.Cancelled);

// Producer: LINQ over state drives a UI, telemetry or persistence
machine
    .Where(state => state is OrderState.Paid or OrderState.Cancelled)
    .Subscribe(_ => NotifyAccounting());

// Consumer: fire directly, or wire in any observable
machine.Fire(OrderTrigger.Submit);
```

## How the project is planned

Each feature goes through **discovery**: numbered question rounds that produce a PRD (product
requirements document) in which every requirement traces back to an agreed answer. The PRD is then
**delivered** in small, test-first stages. Technical decisions that outlive a single feature are
recorded as ADRs (architecture decision records). Features are discovered one at a time, as each
becomes next, rather than specified up front.

| Where                                                   | What                                                                                   |
| ------------------------------------------------------- | -------------------------------------------------------------------------------------- |
| [Docs/prd/](Docs/prd/README.md)                         | Feature index and PRDs                                                                 |
| [Docs/adr/](Docs/adr/README.md)                         | Architecture decision records                                                          |
| [Docs/standards/](Docs/standards/README.md)             | Agreed coding and engineering conventions                                              |
| [Docs/README.md](Docs/README.md)                        | Map of the documentation and where each kind of document goes                          |

The capabilities expected to be covered, in no committed order: project foundations (build, packaging,
CI), core transitions, the observable surface and trigger input, introspection, async and error
policies, timers and external state storage, hierarchical states, snapshot persistence, diagram export
(Mermaid and D2), and an opt-in thread-safe queued mode.

## Repository layout

```
.github/      Agent instructions, skills and the docs-check script
Docs/         PRDs, ADRs, standards and the documentation map
Resources/    Logo and artwork
```

Source, test, sample and benchmark folders arrive with the first feature that delivers code.

## Building

Nothing to build yet. Build, test and packaging commands will be documented here once the project
foundations are delivered. Until then, the documentation can be checked with:

```powershell
pwsh ./.github/scripts/docs-check/docs-check.ps1
```

## License

[MIT](./LICENSE) © 2026 Malcolm Smith
