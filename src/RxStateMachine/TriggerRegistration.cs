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
    /// Creates a registration that moves the machine to a fixed state.
    /// </summary>
    /// <param name="destination">The state the machine moves to.</param>
    public TriggerRegistration(TState destination)
    {
        Destination = destination;
    }
}
