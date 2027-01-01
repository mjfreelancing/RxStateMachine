namespace RxStateMachine.Transitions;

/// <summary>
/// What happened when a trigger was fired: where the machine was, where it ended up, and why.
/// </summary>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed record Transition<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    /// <summary>
    /// Gets the state the machine was in when the trigger was fired.
    /// </summary>
    public TState Source { get; }

    /// <summary>
    /// Gets the state the machine is in after the trigger was handled. It equals <see cref="Source" /> when
    /// the state did not change.
    /// </summary>
    public TState Destination { get; }

    /// <summary>
    /// Gets the trigger that was fired.
    /// </summary>
    public TTrigger Trigger { get; }

    /// <summary>
    /// Gets what firing the trigger did.
    /// </summary>
    public TransitionKind Kind { get; }

    /// <summary>
    /// Gets the value the trigger carried, or <see langword="null" /> when it carried none.
    /// </summary>
    public object? Payload { get; }

    /// <summary>
    /// Gets the descriptions of the guards that did not pass, in the order they were evaluated. The list is
    /// empty unless the trigger was blocked.
    /// </summary>
    public IReadOnlyList<string> FailedGuards { get; }

    /// <summary>
    /// Gets whether the machine left its state and entered it again: <see langword="true" /> exactly when
    /// <see cref="Kind" /> is <see cref="TransitionKind.Reentered" />.
    /// </summary>
    /// <remarks>
    /// A reentry runs the state's exit and entry actions without changing the state. The kind
    /// <see cref="TransitionKind.Transitioned" /> means that the state changed, so it excludes a reentry.
    /// </remarks>
    public bool IsReentry => Kind is TransitionKind.Reentered;

    /// <summary>
    /// Creates a result.
    /// </summary>
    /// <param name="source">The state the machine was in when the trigger was fired.</param>
    /// <param name="destination">The state the machine is in after the trigger was handled.</param>
    /// <param name="trigger">The trigger that was fired.</param>
    /// <param name="kind">What firing the trigger did.</param>
    /// <param name="payload">The value the trigger carried, or <see langword="null" /> when it carried none.</param>
    /// <param name="failedGuards">The descriptions of the guards that did not pass, in evaluation order.</param>
    internal Transition(TState source, TState destination, TTrigger trigger, TransitionKind kind, object? payload,
        IReadOnlyList<string> failedGuards)
    {
        Source = source;
        Destination = destination;
        Trigger = trigger;
        Kind = kind;
        Payload = payload;
        FailedGuards = failedGuards;
    }
}
