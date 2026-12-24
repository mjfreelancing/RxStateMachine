# Allocation history

Allocated bytes per operation for every benchmark in
[benchmarks/RxStateMachine.Benchmarks](../benchmarks/RxStateMachine.Benchmarks/), recorded at the end of
delivering each PRD that touches a hot path ([testing.md](standards/testing.md) rule 26). Newest entry
first. It is kept for reference, never a baseline or a gate.

Run the benchmarks from the repository root, once per target framework:

```
dotnet run -c Release --project benchmarks/RxStateMachine.Benchmarks --framework net10.0 -- --filter *
```

## 2026-12-23 — Core transitions

The first transition engine ([PRD-0002](prd/PRD-0002-core-transitions.md)): fixed, guarded, dynamic,
internal and reentrant transitions, actions, payloads and run to completion. Every firing allocates its
`Transition` result; a payload of a value type is also boxed.

| Benchmark             | .NET 10.0 | .NET 11.0 |
| --------------------- | --------: | --------: |
| SimpleTransition      |      48 B |      48 B |
| GuardedTransition     |      48 B |      48 B |
| TransitionWithPayload |      72 B |      72 B |
