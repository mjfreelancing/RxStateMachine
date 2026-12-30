namespace RxStateMachine;

/// <summary>
/// The failure of a trigger that has no caller to throw to, because it came from a source connected with
/// <see cref="StateMachine{TState, TTrigger}.FireFrom(IObservable{TTrigger})" />, or because an action or a
/// subscriber fired it and a source's trigger started it all.
/// </summary>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed record StateMachineError<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    /// <summary>
    /// Gets the trigger that failed.
    /// </summary>
    public TTrigger Trigger { get; }

    /// <summary>
    /// Gets the value the trigger carried, or <see langword="null" /> when it carried none.
    /// </summary>
    public object? Payload { get; }

    /// <summary>
    /// Gets the machine's state when the failure surfaced: the destination when the failure came after the state
    /// changed, such as from an entry action, and otherwise the state the trigger was fired in.
    /// </summary>
    public TState State { get; }

    /// <summary>
    /// Gets the exception that was thrown, not wrapped in another.
    /// </summary>
    public Exception Exception { get; }

    /// <summary>
    /// Creates an error.
    /// </summary>
    /// <param name="trigger">The trigger that failed.</param>
    /// <param name="payload">The value the trigger carried, or <see langword="null" /> when it carried none.</param>
    /// <param name="state">The machine's state when the failure surfaced.</param>
    /// <param name="exception">The exception that was thrown.</param>
    internal StateMachineError(TTrigger trigger, object? payload, TState state, Exception exception)
    {
        Trigger = trigger;
        Payload = payload;
        State = state;
        Exception = exception;
    }
}
