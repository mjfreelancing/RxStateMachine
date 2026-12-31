# Allocation history

Allocated bytes per operation for every benchmark in
[benchmarks/RxStateMachine.Benchmarks](../benchmarks/RxStateMachine.Benchmarks/), recorded at the end of
delivering each PRD that touches a hot path ([testing.md](standards/testing.md) rule 26). Newest entry
first. The page opens with one set of timings, replaced whenever an entry is added. Everything here is kept for
reference, never a baseline or a gate.

Run the benchmarks from the repository root, once per target framework:

```
dotnet run -c Release --project benchmarks/RxStateMachine.Benchmarks --framework net10.0 -- --filter *
```

## Representative timings

The mean time of one operation: one fired trigger, or for `EvaluateTriggers` one query. They show the order of magnitude
only: **run the benchmarks yourself** before relying on a number, because results depend on the hardware, the runtime and
what else the computer is doing. Timings from different runs are not comparable, so small differences between rows or
columns mean little.

| Benchmark                                  | .NET 10.0 | .NET 11.0 |
| ------------------------------------------ | --------: | --------: |
| SimpleTransition                           |   39.5 ns |   35.5 ns |
| GuardedTransition                          |   39.7 ns |   37.6 ns |
| TransitionWithPayload                      |   42.4 ns |   40.9 ns |
| TransitionWithStatesSubscriber             |   38.3 ns |   36.6 ns |
| TransitionWithSubscriberToEachStream       |   46.1 ns |   43.4 ns |
| EvaluateTriggers                           |   73.3 ns |   72.3 ns |
| TransitionWithTriggerEvaluationsSubscriber |  129.1 ns |  126.5 ns |

Measured on 2027-01-01 on an AMD Ryzen 5 220 (6 cores, 12 threads) with Windows 11, .NET SDK 11.0.101, and the
.NET 10.0.16 and 11.0.1 runtimes.

## 2027-01-01 — Introspection and diagnostics

Queries that evaluate triggers, streams of evaluations and of blocked triggers, and a definition of the configuration
([PRD-0004](prd/PRD-0004-introspection.md)). Firing allocates what it did before. Two benchmarks are new, each on a
machine with two guarded triggers in every state: a query, and a transition observed by one subscriber to
`TriggerEvaluations`. A query allocates its list and one evaluation for each trigger, so its cost grows with the number of
triggers the state registers. The observed transition allocates that and its `Transition`; without a subscriber to
`TriggerEvaluations`, no list is made.

| Benchmark                                  | .NET 10.0 | .NET 11.0 |
| ------------------------------------------ | --------: | --------: |
| SimpleTransition                           |      48 B |      48 B |
| GuardedTransition                          |      48 B |      48 B |
| TransitionWithPayload                      |      72 B |      72 B |
| TransitionWithStatesSubscriber             |      48 B |      48 B |
| TransitionWithSubscriberToEachStream       |      48 B |      48 B |
| EvaluateTriggers                           |     312 B |     304 B |
| TransitionWithTriggerEvaluationsSubscriber |     360 B |     352 B |

## 2026-12-30 — Observable surface and trigger input

The state, transition and error streams, triggers from observables, and disposal
([PRD-0003](prd/PRD-0003-observable-surface.md)). Two benchmarks are new: a transition observed by one
subscriber to `States`, and one observed by a subscriber to each of `States`, `Transitioned` and
`TransitionCompleted`. Notifying a subscriber allocates nothing: every subscriber receives the `Transition` that
`Fire` returns.

| Benchmark                            | .NET 10.0 | .NET 11.0 |
| ------------------------------------ | --------: | --------: |
| SimpleTransition                     |      48 B |      48 B |
| GuardedTransition                    |      48 B |      48 B |
| TransitionWithPayload                |      72 B |      72 B |
| TransitionWithStatesSubscriber       |      48 B |      48 B |
| TransitionWithSubscriberToEachStream |      48 B |      48 B |

## 2026-12-23 — Core transitions

The first transition engine ([PRD-0002](prd/PRD-0002-core-transitions.md)): fixed, guarded, dynamic,
internal and reentrant transitions, actions, payloads and run to completion. Every firing allocates its
`Transition` result; a payload of a value type is also boxed.

| Benchmark             | .NET 10.0 | .NET 11.0 |
| --------------------- | --------: | --------: |
| SimpleTransition      |      48 B |      48 B |
| GuardedTransition     |      48 B |      48 B |
| TransitionWithPayload |      72 B |      72 B |
