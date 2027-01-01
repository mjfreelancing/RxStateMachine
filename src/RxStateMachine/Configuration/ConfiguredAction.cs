using RxStateMachine.Transitions;

namespace RxStateMachine.Configuration;

/// <summary>
/// An action of a state or a registration, with the description the machine's definition gives it. It is either synchronous
/// or async.
/// </summary>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
internal sealed class ConfiguredAction<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    /// <summary>
    /// Gets the action, given the transition in progress, or <see langword="null" /> when it is async.
    /// </summary>
    public Action<Transition<TState, TTrigger>>? Action { get; }

    /// <summary>
    /// Gets the async action, given the transition in progress and the firing's cancellation token, or
    /// <see langword="null" /> when it is synchronous.
    /// </summary>
    public Func<Transition<TState, TTrigger>, CancellationToken, Task>? AsyncAction { get; }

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
        : this(action, null, description)
    {
    }

    /// <summary>
    /// Creates an async action.
    /// </summary>
    /// <param name="asyncAction">The action, given the transition in progress and the firing's cancellation token.</param>
    /// <param name="description">The action's description.</param>
    public ConfiguredAction(Func<Transition<TState, TTrigger>, CancellationToken, Task> asyncAction, string description)
        : this(null, asyncAction, description)
    {
    }

    private ConfiguredAction(Action<Transition<TState, TTrigger>>? action,
        Func<Transition<TState, TTrigger>, CancellationToken, Task>? asyncAction, string description)
    {
        Action = action;
        AsyncAction = asyncAction;
        Description = description;
    }

    /// <summary>
    /// Runs the action as a step of an async firing, whichever kind it is.
    /// </summary>
    /// <param name="transition">The transition in progress.</param>
    /// <param name="cancellationToken">The firing's cancellation token, given to an async action.</param>
    /// <exception cref="InvalidOperationException">The async action returned <see langword="null" />.</exception>
    public ValueTask RunAsync(Transition<TState, TTrigger> transition, CancellationToken cancellationToken)
    {
        if (AsyncAction is null)
        {
            Action?.Invoke(transition);

            return ValueTask.CompletedTask;
        }

        var task = AsyncAction.Invoke(transition, cancellationToken) ??
            throw new InvalidOperationException(
                $"Trigger '{transition.Trigger}' failed in state '{transition.Source}': the async action '{Description}' " +
                "returned null instead of a task. Return the task to wait for, or Task.CompletedTask when there is none.");

        return new ValueTask(task);
    }
}
