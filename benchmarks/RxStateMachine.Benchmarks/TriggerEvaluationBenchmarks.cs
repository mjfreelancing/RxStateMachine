using RxStateMachine.Transitions;
using RxStateMachine.Triggers;
using BenchmarkDotNet.Attributes;

namespace RxStateMachine.Benchmarks;

// Both machines have two guarded triggers in each state, so a query runs two guards. The observed machine registers
// them in a different order in each state: every transition then changes the list, and its subscriber is notified.
[MemoryDiagnoser]
public class TriggerEvaluationBenchmarks : IDisposable
{
    private readonly StateMachine<SwitchState, SwitchTrigger> _queriedMachine = CreateMachine();
    private readonly StateMachine<SwitchState, SwitchTrigger> _observedMachine = CreateMachine();

    // Written by the subscriber, which does as little as possible, so the benchmark measures the notification.
    private IReadOnlyList<TriggerEvaluation<SwitchTrigger>>? _lastEvaluations;

    public TriggerEvaluationBenchmarks()
    {
        _observedMachine.TriggerEvaluations.Subscribe(evaluations => _lastEvaluations = evaluations);
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _queriedMachine.Dispose();
        _observedMachine.Dispose();

        GC.SuppressFinalize(this);
    }

    [Benchmark]
    public IReadOnlyList<TriggerEvaluation<SwitchTrigger>> EvaluateTriggers()
    {
        return _queriedMachine.EvaluateTriggers();
    }

    [Benchmark]
    public Transition<SwitchState, SwitchTrigger> TransitionWithTriggerEvaluationsSubscriber()
    {
        return _observedMachine.Fire(SwitchTrigger.Toggle);
    }

    private static StateMachine<SwitchState, SwitchTrigger> CreateMachine()
    {
        var machine = new StateMachine<SwitchState, SwitchTrigger>(SwitchState.Off);

        machine.Configure(SwitchState.Off)
            .PermitIf(SwitchTrigger.Toggle, SwitchState.On, () => true)
            .InternalTransitionIf(SwitchTrigger.Dim, () => true);

        machine.Configure(SwitchState.On)
            .InternalTransitionIf(SwitchTrigger.Dim, () => true)
            .PermitIf(SwitchTrigger.Toggle, SwitchState.Off, () => true);

        return machine;
    }
}
