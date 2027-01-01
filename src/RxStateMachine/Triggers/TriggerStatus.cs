namespace RxStateMachine.Triggers;

/// <summary>
/// What a machine would do with a trigger in its current state.
/// </summary>
/// <remarks>
/// Later versions may add a value, so a <see langword="switch" /> over it needs a default.
/// </remarks>
public enum TriggerStatus
{
    /// <summary>
    /// The machine would accept the trigger. A trigger with a payload type still has to be fired with its payload,
    /// which may decide the destination.
    /// </summary>
    Permitted,

    /// <summary>
    /// The state has registrations for the trigger, every guard failed and there is no fallback.
    /// </summary>
    Blocked,

    /// <summary>
    /// The trigger was evaluated without its payload, and a guard that needs the payload would decide.
    /// </summary>
    DependsOnPayload,

    /// <summary>
    /// The state has no registration for the trigger, so firing it would throw.
    /// </summary>
    Unhandled
}
