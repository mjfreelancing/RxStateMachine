using RxStateMachine.Definitions;


namespace RxStateMachine.Configuration;

/// <summary>
/// One configured reaction of a state to a trigger.
/// </summary>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
internal sealed class TriggerRegistration<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    /// <summary>
    /// Gets the function that receives the source and the trigger's payload, or <see langword="null" /> when it has
    /// none, and returns the state the machine moves to. It is <see langword="null" /> when the destination function is async.
    /// </summary>
    public Func<TState, object?, TState>? SelectDestination { get; }

    /// <summary>
    /// Gets the async destination function, which receives the trigger's payload, or <see langword="null" /> when it has none, and
    /// the firing's cancellation token. It is <see langword="null" /> when the destination needs no waiting.
    /// </summary>
    public Func<object?, CancellationToken, Task<TState>>? SelectDestinationAsync { get; }

    /// <summary>
    /// Gets what the registration does to the state. An internal one handles the trigger without leaving the state, so no
    /// exit or entry action runs.
    /// </summary>
    public TransitionDefinitionKind Kind { get; }

    /// <summary>
    /// Gets whether a function given by the consumer selects the destination.
    /// </summary>
    public bool IsDynamic { get; }

    /// <summary>
    /// Gets the states <see cref="SelectDestination" /> or <see cref="SelectDestinationAsync" /> can return, each listed once: the
    /// only one of a fixed destination, and those a dynamic one is limited to, or none when it is not limited.
    /// </summary>
    public IReadOnlyList<TState> Destinations { get; }

    /// <summary>
    /// Gets the guard the registration must pass to apply, or <see langword="null" /> when it is unguarded.
    /// </summary>
    public TransitionGuard? Guard { get; }

    /// <summary>
    /// Gets the action run between the source's exit actions and the commit, or for an internal registration the
    /// action run in place of a transition; <see langword="null" /> when there is none.
    /// </summary>
    public ConfiguredAction<TState, TTrigger>? TransitionAction { get; }

    /// <summary>
    /// Creates a registration.
    /// </summary>
    /// <param name="selectDestination">The function that receives the source and the payload and returns the destination.</param>
    /// <param name="kind">What the registration does to the state.</param>
    /// <param name="isDynamic">Whether a function given by the consumer selects the destination.</param>
    /// <param name="destinations">The states the destination can be, or none when a dynamic one is not limited.</param>
    /// <param name="guard">The guard the registration must pass, or <see langword="null" /> for none.</param>
    /// <param name="transitionAction">The action, or <see langword="null" /> for none.</param>
    public TriggerRegistration(Func<TState, object?, TState> selectDestination, TransitionDefinitionKind kind, bool isDynamic,
        IReadOnlyList<TState> destinations, TransitionGuard? guard, ConfiguredAction<TState, TTrigger>? transitionAction)
    {
        SelectDestination = selectDestination;
        Kind = kind;
        IsDynamic = isDynamic;
        Destinations = destinations;
        Guard = guard;
        TransitionAction = transitionAction;
    }

    /// <summary>
    /// Creates a registration whose destination an async function selects.
    /// </summary>
    /// <param name="selectDestinationAsync">
    /// The function that receives the payload and the cancellation token, and whose task gives the destination.
    /// </param>
    /// <param name="destinations">The states the destination can be, or none when it is not limited.</param>
    /// <param name="guard">The guard the registration must pass, or <see langword="null" /> for none.</param>
    /// <param name="transitionAction">The action, or <see langword="null" /> for none.</param>
    public TriggerRegistration(Func<object?, CancellationToken, Task<TState>> selectDestinationAsync, IReadOnlyList<TState> destinations,
        TransitionGuard? guard, ConfiguredAction<TState, TTrigger>? transitionAction)
    {
        SelectDestinationAsync = selectDestinationAsync;
        Kind = TransitionDefinitionKind.Move;
        IsDynamic = true;
        Destinations = destinations;
        Guard = guard;
        TransitionAction = transitionAction;
    }
}
