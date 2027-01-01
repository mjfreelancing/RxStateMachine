namespace RxStateMachine.Definitions;

/// <summary>
/// One state of a machine and what is configured for it, as part of a
/// <see cref="StateMachineDefinition{TState, TTrigger}" />.
/// </summary>
/// <remarks>
/// Two are equal when their content is equal, the transitions and the actions compared in order.
/// </remarks>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed record StateDefinition<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    /// <summary>
    /// Gets the state.
    /// </summary>
    public TState State { get; }

    /// <summary>
    /// Gets the state's transitions, grouped by trigger in the order each trigger was first registered. A trigger's
    /// transitions are in the order the machine considers them, so its fallback is last.
    /// </summary>
    public IReadOnlyList<TransitionDefinition<TState, TTrigger>> Transitions { get; }

    /// <summary>
    /// Gets the actions run when the machine enters the state, in registration order. When it does, those for every
    /// trigger run before those limited to the trigger that caused it.
    /// </summary>
    public IReadOnlyList<ActionDefinition<TTrigger>> EntryActions { get; }

    /// <summary>
    /// Gets the actions run when the machine leaves the state, in registration order.
    /// </summary>
    public IReadOnlyList<ActionDefinition<TTrigger>> ExitActions { get; }

    /// <summary>
    /// Creates the definition of a state.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <param name="transitions">The state's transitions.</param>
    /// <param name="entryActions">The state's entry actions.</param>
    /// <param name="exitActions">The state's exit actions.</param>
    internal StateDefinition(TState state, IReadOnlyList<TransitionDefinition<TState, TTrigger>> transitions,
        IReadOnlyList<ActionDefinition<TTrigger>> entryActions, IReadOnlyList<ActionDefinition<TTrigger>> exitActions)
    {
        State = state;
        Transitions = transitions;
        EntryActions = entryActions;
        ExitActions = exitActions;
    }

    // Written out because the generated members would compare the list by reference.

    /// <inheritdoc />
    public bool Equals(StateDefinition<TState, TTrigger>? other)
    {
        return other is not null &&
            EqualityComparer<TState>.Default.Equals(State, other.State) &&
            Transitions.SequenceEqual(other.Transitions) &&
            EntryActions.SequenceEqual(other.EntryActions) &&
            ExitActions.SequenceEqual(other.ExitActions);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hashCode = new HashCode();
        hashCode.Add(State);

        foreach (var transition in Transitions)
        {
            hashCode.Add(transition);
        }

        foreach (var entryAction in EntryActions)
        {
            hashCode.Add(entryAction);
        }

        // Keeps the hash code from being the same when an action is an exit action instead of an entry action.
        hashCode.Add(EntryActions.Count);

        foreach (var exitAction in ExitActions)
        {
            hashCode.Add(exitAction);
        }

        return hashCode.ToHashCode();
    }
}
