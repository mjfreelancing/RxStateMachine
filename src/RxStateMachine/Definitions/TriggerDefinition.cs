namespace RxStateMachine.Definitions;

/// <summary>
/// A trigger a machine's configuration names, as part of a <see cref="StateMachineDefinition{TState, TTrigger}" />.
/// </summary>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed record TriggerDefinition<TTrigger>
    where TTrigger : notnull
{
    /// <summary>
    /// Gets the trigger.
    /// </summary>
    public TTrigger Trigger { get; }

    /// <summary>
    /// Gets the type of the trigger's payload, or <see langword="null" /> when it carries none.
    /// </summary>
    public Type? PayloadType { get; }

    /// <summary>
    /// Creates the definition of a trigger.
    /// </summary>
    /// <param name="trigger">The trigger.</param>
    /// <param name="payloadType">The type of its payload, or <see langword="null" /> for none.</param>
    internal TriggerDefinition(TTrigger trigger, Type? payloadType)
    {
        Trigger = trigger;
        PayloadType = payloadType;
    }
}
