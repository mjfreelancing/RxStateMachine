namespace RxStateMachine.Definitions;

/// <summary>
/// One configured reaction of a state to a trigger, as part of a
/// <see cref="StateMachineDefinition{TState, TTrigger}" />.
/// </summary>
/// <remarks>
/// Two are equal when their content is equal, the destinations compared in order.
/// </remarks>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed record TransitionDefinition<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    /// <summary>
    /// Gets the trigger that causes the transition.
    /// </summary>
    public TTrigger Trigger { get; }

    /// <summary>
    /// Gets what the transition does to the machine's state.
    /// </summary>
    public TransitionDefinitionKind Kind { get; }

    /// <summary>
    /// Gets the states the transition can lead to. A fixed transition has one, which for a reentry or an internal
    /// transition is the state itself. A dynamic transition has its possible destinations, or none when they were not
    /// given.
    /// </summary>
    public IReadOnlyList<TState> Destinations { get; }

    /// <summary>
    /// Gets whether a function selects the destination when the trigger is fired.
    /// </summary>
    public bool IsDynamic { get; }

    /// <summary>
    /// Gets the guard that must pass for the transition to apply, or <see langword="null" /> when it has none.
    /// </summary>
    public GuardDefinition? Guard { get; }

    /// <summary>
    /// Gets the action the transition runs, or <see langword="null" /> when it has none.
    /// </summary>
    public ActionDefinition<TTrigger>? Action { get; }

    /// <summary>
    /// Gets whether the transition is the fallback, which applies when none of the trigger's guards passes.
    /// </summary>
    public bool IsFallback { get; }

    /// <summary>
    /// Creates the definition of a transition.
    /// </summary>
    /// <param name="trigger">The trigger that causes the transition.</param>
    /// <param name="kind">What the transition does to the machine's state.</param>
    /// <param name="destinations">The states the transition can lead to.</param>
    /// <param name="isDynamic">Whether a function selects the destination.</param>
    /// <param name="guard">The guard, or <see langword="null" /> for none.</param>
    /// <param name="action">The action, or <see langword="null" /> for none.</param>
    /// <param name="isFallback">Whether the transition is the fallback.</param>
    internal TransitionDefinition(TTrigger trigger, TransitionDefinitionKind kind, IReadOnlyList<TState> destinations, bool isDynamic,
        GuardDefinition? guard, ActionDefinition<TTrigger>? action, bool isFallback)
    {
        Trigger = trigger;
        Kind = kind;
        Destinations = destinations;
        IsDynamic = isDynamic;
        Guard = guard;
        Action = action;
        IsFallback = isFallback;
    }

    // Written out because the generated members would compare the list by reference.

    /// <inheritdoc />
    public bool Equals(TransitionDefinition<TState, TTrigger>? other)
    {
        return other is not null &&
            EqualityComparer<TTrigger>.Default.Equals(Trigger, other.Trigger) &&
            Kind == other.Kind &&
            Destinations.SequenceEqual(other.Destinations) &&
            IsDynamic == other.IsDynamic &&
            Guard == other.Guard &&
            Action == other.Action &&
            IsFallback == other.IsFallback;
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hashCode = new HashCode();
        hashCode.Add(Trigger);
        hashCode.Add(Kind);
        hashCode.Add(IsDynamic);
        hashCode.Add(Guard);
        hashCode.Add(Action);
        hashCode.Add(IsFallback);

        foreach (var destination in Destinations)
        {
            hashCode.Add(destination);
        }

        return hashCode.ToHashCode();
    }
}
