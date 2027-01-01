namespace RxStateMachine.Triggers;

/// <summary>
/// A trigger whose payload type a machine has declared. Fire it with a payload through
/// <see cref="StateMachine{TState, TTrigger}.Fire{TPayload}(TriggerWithPayload{TTrigger, TPayload}, TPayload)" />, and
/// use it to register guards, actions and destination functions that receive the payload typed.
/// </summary>
/// <remarks>
/// A descriptor is obtained only from <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />.
/// Two descriptors for the same trigger and payload type are equal.
/// </remarks>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
/// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
public sealed record TriggerWithPayload<TTrigger, TPayload>
    where TTrigger : notnull
    where TPayload : notnull
{
    /// <summary>
    /// Gets the trigger.
    /// </summary>
    public TTrigger Trigger { get; }

    /// <summary>
    /// Creates a descriptor for a trigger.
    /// </summary>
    /// <param name="trigger">The trigger.</param>
    internal TriggerWithPayload(TTrigger trigger)
    {
        Trigger = trigger;
    }
}
