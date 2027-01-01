using RxStateMachine.Transitions;

namespace RxStateMachine.Configuration;

/// <summary>
/// An action of a state or a registration, with the description the machine's definition gives it.
/// </summary>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
internal sealed class ConfiguredAction<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    /// <summary>
    /// Gets the action, given the transition in progress.
    /// </summary>
    public Action<Transition<TState, TTrigger>> Action { get; }

    /// <summary>
    /// Gets the action's description.
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// Creates an action.
    /// </summary>
    /// <param name="action">The action, given the transition in progress.</param>
    /// <param name="description">The action's description.</param>
    public ConfiguredAction(Action<Transition<TState, TTrigger>> action, string description)
    {
        Action = action;
        Description = description;
    }

    /// <summary>
    /// Runs the action as a step of an async firing.
    /// </summary>
    /// <param name="transition">The transition in progress.</param>
    public ValueTask RunAsync(Transition<TState, TTrigger> transition)
    {
        Action.Invoke(transition);

        return ValueTask.CompletedTask;
    }
}
