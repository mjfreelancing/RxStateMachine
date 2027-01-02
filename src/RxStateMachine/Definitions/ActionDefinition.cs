namespace RxStateMachine.Definitions;

/// <summary>
/// An action of a configured state or transition, as part of a
/// <see cref="StateMachineDefinition{TState, TTrigger}" />.
/// </summary>
/// <remarks>
/// Two are equal when their content is equal, the triggers compared in order.
/// </remarks>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed record ActionDefinition<TTrigger>
    where TTrigger : notnull
{
    /// <summary>
    /// Gets the action's description: the one it was given, or its source text.
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// Gets whether the action is async, so that only <c>FireAsync</c> can run it.
    /// </summary>
    public bool IsAsync { get; }

    /// <summary>
    /// Gets the triggers an entry action is limited to. The list is empty for an entry action that runs for every
    /// trigger, and for every exit action and transition action.
    /// </summary>
    public IReadOnlyList<TTrigger> Triggers { get; }

    /// <summary>
    /// Creates the definition of an action.
    /// </summary>
    /// <param name="description">The action's description.</param>
    /// <param name="isAsync">Whether the action is async.</param>
    /// <param name="triggers">The triggers an entry action is limited to, or none.</param>
    internal ActionDefinition(string description, bool isAsync, IReadOnlyList<TTrigger> triggers)
    {
        Description = description;
        IsAsync = isAsync;
        Triggers = triggers;
    }

    // Written out because the generated members would compare the list by reference.

    /// <inheritdoc />
    public bool Equals(ActionDefinition<TTrigger>? other)
    {
        return other is not null && Description == other.Description && IsAsync == other.IsAsync && Triggers.SequenceEqual(other.Triggers);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hashCode = new HashCode();
        hashCode.Add(Description);
        hashCode.Add(IsAsync);

        foreach (var trigger in Triggers)
        {
            hashCode.Add(trigger);
        }

        return hashCode.ToHashCode();
    }
}
