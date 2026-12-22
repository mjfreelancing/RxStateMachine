namespace RxStateMachine;

/// <summary>
/// One configured reaction of a state to a trigger.
/// </summary>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
internal sealed class TriggerRegistration<TState>
    where TState : notnull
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
    /// Creates a registration that moves the machine to a fixed state.
    /// </summary>
    /// <param name="destination">The state the machine moves to.</param>
    /// <param name="guard">The guard the registration must pass, or <see langword="null" /> for none.</param>
    public TriggerRegistration(TState destination, TransitionGuard? guard)
    {
        Destination = destination;
        Guard = guard;
    }
}
