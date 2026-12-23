namespace RxStateMachine;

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
    /// Creates a guard.
    /// </summary>
    /// <param name="condition">The condition the registration must meet.</param>
    /// <param name="description">The description reported when the condition does not pass.</param>
    public TransitionGuard(Func<object?, bool> condition, string description)
    {
        Condition = condition;
        Description = description;
    }
}
