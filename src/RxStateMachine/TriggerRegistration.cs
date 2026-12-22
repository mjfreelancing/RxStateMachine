namespace RxStateMachine;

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
    /// Gets the state the machine moves to.
    /// </summary>
    public TState Destination { get; }

    /// <summary>
    /// Gets the guard the registration must pass to apply, or <see langword="null" /> when it is unguarded.
    /// </summary>
    public TransitionGuard? Guard { get; }

    /// <summary>
    /// Gets the action run between the source's exit actions and the commit, or <see langword="null" /> when
    /// there is none.
    /// </summary>
    public Action<Transition<TState, TTrigger>>? TransitionAction { get; }

    /// <summary>
    /// Creates a registration that moves the machine to a fixed state.
    /// </summary>
    /// <param name="destination">The state the machine moves to.</param>
    /// <param name="guard">The guard the registration must pass, or <see langword="null" /> for none.</param>
    /// <param name="transitionAction">The transition action, or <see langword="null" /> for none.</param>
    public TriggerRegistration(TState destination, TransitionGuard? guard, Action<Transition<TState, TTrigger>>? transitionAction)
    {
        Destination = destination;
        Guard = guard;
        TransitionAction = transitionAction;
    }
}
