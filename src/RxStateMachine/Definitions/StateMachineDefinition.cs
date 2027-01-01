namespace RxStateMachine.Definitions;

/// <summary>
/// What a machine was configured to do, as returned by <see cref="StateMachine{TState, TTrigger}.GetDefinition" />.
/// It is a read-only snapshot: later configuration does not change it, and machines are not created from it.
/// </summary>
/// <remarks>
/// Two are equal when their content is equal, the states and triggers compared in order.
/// </remarks>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed record StateMachineDefinition<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    /// <summary>
    /// Gets the state the machine was created in.
    /// </summary>
    public TState InitialState { get; }

    /// <summary>
    /// Gets the initial state, every configured state and every known destination, in the order they were first named.
    /// A state that only a dynamic transition without possible destinations can reach is not known.
    /// </summary>
    public IReadOnlyList<StateDefinition<TState, TTrigger>> States { get; }

    /// <summary>
    /// Gets every trigger that has a transition, an entry action or a payload type, in the order they were first named.
    /// </summary>
    public IReadOnlyList<TriggerDefinition<TTrigger>> Triggers { get; }

    /// <summary>
    /// Creates the definition of a machine.
    /// </summary>
    /// <param name="initialState">The state the machine was created in.</param>
    /// <param name="states">The machine's states.</param>
    /// <param name="triggers">The machine's triggers.</param>
    internal StateMachineDefinition(TState initialState, IReadOnlyList<StateDefinition<TState, TTrigger>> states,
        IReadOnlyList<TriggerDefinition<TTrigger>> triggers)
    {
        InitialState = initialState;
        States = states;
        Triggers = triggers;
    }

    // Written out because the generated members would compare the lists by reference.

    /// <inheritdoc />
    public bool Equals(StateMachineDefinition<TState, TTrigger>? other)
    {
        return other is not null &&
            EqualityComparer<TState>.Default.Equals(InitialState, other.InitialState) &&
            States.SequenceEqual(other.States) &&
            Triggers.SequenceEqual(other.Triggers);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hashCode = new HashCode();
        hashCode.Add(InitialState);

        foreach (var state in States)
        {
            hashCode.Add(state);
        }

        foreach (var trigger in Triggers)
        {
            hashCode.Add(trigger);
        }

        return hashCode.ToHashCode();
    }
}
