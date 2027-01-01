namespace RxStateMachine.Definitions;

/// <summary>
/// The guard of a configured transition, as part of a <see cref="StateMachineDefinition{TState, TTrigger}" />.
/// </summary>
public sealed record GuardDefinition
{
    /// <summary>
    /// Gets the guard's description: the one it was given, or its source text.
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// Creates the definition of a guard.
    /// </summary>
    /// <param name="description">The guard's description.</param>
    internal GuardDefinition(string description)
    {
        Description = description;
    }
}
