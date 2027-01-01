namespace RxStateMachine.Configuration;

/// <summary>
/// A condition a registration must meet to apply, with the description a blocked result reports for it.
/// </summary>
internal sealed class TransitionGuard
{
    /// <summary>
    /// Gets the condition, given the trigger's payload or <see langword="null" /> when it has none; the
    /// registration applies only when it returns <see langword="true" />.
    /// </summary>
    public Func<object?, bool> Condition { get; }

    /// <summary>
    /// Gets the description reported when the condition does not pass.
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// Gets whether the condition reads the payload, so that it cannot be decided without one.
    /// </summary>
    public bool RequiresPayload { get; }

    /// <summary>
    /// Creates a guard.
    /// </summary>
    /// <param name="condition">The condition the registration must meet.</param>
    /// <param name="description">The description reported when the condition does not pass.</param>
    /// <param name="requiresPayload">Whether the condition reads the payload.</param>
    public TransitionGuard(Func<object?, bool> condition, string description, bool requiresPayload)
    {
        Condition = condition;
        Description = description;
        RequiresPayload = requiresPayload;
    }
}
