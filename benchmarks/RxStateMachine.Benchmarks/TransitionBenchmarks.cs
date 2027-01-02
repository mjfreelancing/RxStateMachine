using RxStateMachine.Transitions;
using RxStateMachine.Triggers;
using BenchmarkDotNet.Attributes;

namespace RxStateMachine.Benchmarks;

// Each benchmark fires one trigger on a machine that toggles between two states, so every operation is a
// complete transition from a steady state. Allocated bytes are the figures the allocation history records.
[MemoryDiagnoser]
public class TransitionBenchmarks : IDisposable
{
    private readonly StateMachine<SwitchState, SwitchTrigger> _simpleMachine = new(SwitchState.Off);
    private readonly StateMachine<SwitchState, SwitchTrigger> _guardedMachine = new(SwitchState.Off);
    private readonly StateMachine<SwitchState, SwitchTrigger> _payloadMachine = new(SwitchState.Off);
    private readonly StateMachine<SwitchState, SwitchTrigger> _stateObservedMachine = new(SwitchState.Off);
    private readonly StateMachine<SwitchState, SwitchTrigger> _fullyObservedMachine = new(SwitchState.Off);
    private readonly TriggerWithPayload<SwitchTrigger, int> _dim;

    // Written by the subscribers, which do as little as possible, so the benchmarks measure the notifications.
    private SwitchState _lastState;
    private Transition<SwitchState, SwitchTrigger>? _lastTransitioned;
    private Transition<SwitchState, SwitchTrigger>? _lastCompleted;

    public TransitionBenchmarks()
    {
        _simpleMachine.Configure(SwitchState.Off).Permit(SwitchTrigger.Toggle, SwitchState.On);
        _simpleMachine.Configure(SwitchState.On).Permit(SwitchTrigger.Toggle, SwitchState.Off);

        _guardedMachine.Configure(SwitchState.Off).PermitIf(SwitchTrigger.Toggle, SwitchState.On, () => true);
        _guardedMachine.Configure(SwitchState.On).PermitIf(SwitchTrigger.Toggle, SwitchState.Off, () => true);

        _dim = _payloadMachine.SetTriggerPayload<int>(SwitchTrigger.Dim);
        _payloadMachine.Configure(SwitchState.Off).PermitIf(_dim, SwitchState.On, brightness => brightness > 0);
        _payloadMachine.Configure(SwitchState.On).PermitIf(_dim, SwitchState.Off, brightness => brightness > 0);

        _stateObservedMachine.Configure(SwitchState.Off).Permit(SwitchTrigger.Toggle, SwitchState.On);
        _stateObservedMachine.Configure(SwitchState.On).Permit(SwitchTrigger.Toggle, SwitchState.Off);
        _stateObservedMachine.States.Subscribe(state => _lastState = state);

        _fullyObservedMachine.Configure(SwitchState.Off).Permit(SwitchTrigger.Toggle, SwitchState.On);
        _fullyObservedMachine.Configure(SwitchState.On).Permit(SwitchTrigger.Toggle, SwitchState.Off);
        _fullyObservedMachine.States.Subscribe(state => _lastState = state);
        _fullyObservedMachine.Transitioned.Subscribe(transition => _lastTransitioned = transition);
        _fullyObservedMachine.TransitionCompleted.Subscribe(transition => _lastCompleted = transition);
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _simpleMachine.Dispose();
        _guardedMachine.Dispose();
        _payloadMachine.Dispose();
        _stateObservedMachine.Dispose();
        _fullyObservedMachine.Dispose();

        GC.SuppressFinalize(this);
    }

    [Benchmark]
    public Transition<SwitchState, SwitchTrigger> SimpleTransition()
    {
        return _simpleMachine.Fire(SwitchTrigger.Toggle);
    }

    // The same transition as SimpleTransition. Nothing waits, so the task is already complete when it is returned.
    [Benchmark]
    public Task<Transition<SwitchState, SwitchTrigger>> SimpleTransitionAsync()
    {
        return _simpleMachine.FireAsync(SwitchTrigger.Toggle);
    }

    [Benchmark]
    public Transition<SwitchState, SwitchTrigger> GuardedTransition()
    {
        return _guardedMachine.Fire(SwitchTrigger.Toggle);
    }

    [Benchmark]
    public Transition<SwitchState, SwitchTrigger> TransitionWithPayload()
    {
        return _payloadMachine.Fire(_dim, 40);
    }

    [Benchmark]
    public Transition<SwitchState, SwitchTrigger> TransitionWithStatesSubscriber()
    {
        return _stateObservedMachine.Fire(SwitchTrigger.Toggle);
    }

    [Benchmark]
    public Transition<SwitchState, SwitchTrigger> TransitionWithSubscriberToEachStream()
    {
        return _fullyObservedMachine.Fire(SwitchTrigger.Toggle);
    }
}
