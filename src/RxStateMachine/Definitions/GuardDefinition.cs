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
    /// Gets whether the guard is async, so that only <c>FireAsync</c> and the async queries can evaluate it.
    /// </summary>
    public bool IsAsync { get; }

    /// <summary>
    /// Creates the definition of a guard.
    /// </summary>
    /// <param name="description">The guard's description.</param>
    /// <param name="isAsync">Whether the guard is async.</param>
    internal GuardDefinition(string description, bool isAsync)
    {
        Description = description;
        IsAsync = isAsync;
    }
}
