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
    /// Gets the function that receives the source and the trigger's payload, or <see langword="null" /> when it has
    /// none, and returns the state the machine moves to.
    /// </summary>
    public Func<TState, object?, TState> SelectDestination { get; }

    /// <summary>
    /// Gets a value indicating whether the registration handles the trigger without leaving the state, so no
    /// exit or entry action runs.
    /// </summary>
    public bool IsInternal { get; }

    /// <summary>
    /// Gets the guard the registration must pass to apply, or <see langword="null" /> when it is unguarded.
    /// </summary>
    public TransitionGuard? Guard { get; }

    /// <summary>
    /// Gets the action run between the source's exit actions and the commit, or for an internal registration the
    /// action run in place of a transition; <see langword="null" /> when there is none.
    /// </summary>
    public Action<Transition<TState, TTrigger>>? TransitionAction { get; }

    /// <summary>
    /// Gets the states <see cref="SelectDestination" /> is limited to, each listed once, or <see langword="null" />
    /// when it is not limited.
    /// </summary>
    public IReadOnlyList<TState>? PossibleDestinations { get; }

    /// <summary>
    /// Creates a registration.
    /// </summary>
    /// <param name="selectDestination">The function that receives the source and the payload and returns the destination.</param>
    /// <param name="isInternal">Whether the registration handles the trigger without leaving the state.</param>
    /// <param name="guard">The guard the registration must pass, or <see langword="null" /> for none.</param>
    /// <param name="transitionAction">The action, or <see langword="null" /> for none.</param>
    /// <param name="possibleDestinations">The states the destination is limited to, or <see langword="null" /> for no limit.</param>
    public TriggerRegistration(Func<TState, object?, TState> selectDestination, bool isInternal, TransitionGuard? guard,
        Action<Transition<TState, TTrigger>>? transitionAction, IReadOnlyList<TState>? possibleDestinations = null)
    {
        SelectDestination = selectDestination;
        IsInternal = isInternal;
        Guard = guard;
        TransitionAction = transitionAction;
        PossibleDestinations = possibleDestinations;
    }
}
