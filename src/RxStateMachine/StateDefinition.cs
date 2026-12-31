namespace RxStateMachine;

/// <summary>
/// One state of a machine and what is configured for it, as part of a
/// <see cref="StateMachineDefinition{TState, TTrigger}" />.
/// </summary>
/// <remarks>
/// Two are equal when their content is equal, the transitions compared in order.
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
    /// Creates the definition of a state.
    /// </summary>
    /// <param name="state">The state.</param>
    /// <param name="transitions">The state's transitions.</param>
    internal StateDefinition(TState state, IReadOnlyList<TransitionDefinition<TState, TTrigger>> transitions)
    {
        State = state;
        Transitions = transitions;
    }

    // Written out because the generated members would compare the list by reference.

    /// <inheritdoc />
    public bool Equals(StateDefinition<TState, TTrigger>? other)
    {
        return other is not null &&
            EqualityComparer<TState>.Default.Equals(State, other.State) &&
            Transitions.SequenceEqual(other.Transitions);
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

        return hashCode.ToHashCode();
    }
}
