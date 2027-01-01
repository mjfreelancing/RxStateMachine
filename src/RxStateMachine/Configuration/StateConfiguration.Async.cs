using System.Runtime.CompilerServices;
using RxStateMachine.Transitions;
using RxStateMachine.Triggers;

namespace RxStateMachine.Configuration;

// The async configuration methods, and how a state runs its actions in an async firing.
public sealed partial class StateConfiguration<TState, TTrigger>
{
    // Worked out as the actions are added, so that Fire only has to read them.
    private readonly HashSet<TTrigger> _triggersWithAsyncEntryActions = [];
    private bool _hasAsyncEntryActionForEveryTrigger;

    /// <summary>
    /// Gets whether one of this state's exit actions is async.
    /// </summary>
    internal bool HasAsyncExitActions { get; private set; }

    /// <summary>
    /// Gets whether one of this state's entry actions is async, whichever trigger it is for.
    /// </summary>
    internal bool HasAsyncEntryActions { get; private set; }

    // RS0026 objects to several overloads with optional parameters. The action description has to be optional for
    // [CallerArgumentExpression] to fill it in, and the overloads differ by a required parameter, so a call is never ambiguous.
#pragma warning disable RS0026

    /// <summary>
    /// Adds an async action run whenever the machine enters this state. It is
    /// <see cref="OnEntry(Action, string)" /> with an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="entryAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entryAction" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="actionDescription" /> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntryAsync(Func<CancellationToken, Task> entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(entryAction, actionDescription);

        return AddEntryAction(action);
    }

    /// <summary>
    /// Adds an async action, which receives the transition in progress, run whenever the machine enters this state. It is
    /// <see cref="OnEntry(Action{Transition{TState, TTrigger}}, string)" /> with an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="entryAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entryAction" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="actionDescription" /> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntryAsync(Func<Transition<TState, TTrigger>, CancellationToken, Task> entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(entryAction, actionDescription);

        return AddEntryAction(action);
    }

    /// <summary>
    /// Adds an async action run when the machine enters this state because of one trigger. It is
    /// <see cref="OnEntryFrom(TTrigger, Action, string)" /> with an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger the action is for.</param>
    /// <param name="entryAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="entryAction" /> or <paramref name="actionDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="actionDescription" /> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntryFromAsync(TTrigger trigger,
        Func<CancellationToken, Task> entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(entryAction, actionDescription);

        return AddEntryActionForTrigger(trigger, action);
    }

    /// <summary>
    /// Adds an async action, which receives the transition in progress, run when the machine enters this state because of one
    /// trigger. It is <see cref="OnEntryFrom(TTrigger, Action{Transition{TState, TTrigger}}, string)" /> with an action the
    /// machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger the action is for.</param>
    /// <param name="entryAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="entryAction" /> or <paramref name="actionDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="actionDescription" /> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntryFromAsync(TTrigger trigger,
        Func<Transition<TState, TTrigger>, CancellationToken, Task> entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(entryAction, actionDescription);

        return AddEntryActionForTrigger(trigger, action);
    }

    /// <summary>
    /// Adds an async action, which receives the payload, run when the machine enters this state through a trigger that carries
    /// one. It is <see cref="OnEntryFrom{TPayload}(TriggerWithPayload{TTrigger, TPayload}, Action{TPayload}, string)" /> with
    /// an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="entryAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="entryAction" /> or <paramref name="actionDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntryFromAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task> entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(entryAction, actionDescription);

        return AddEntryActionForTrigger(GetDeclaredTrigger(trigger), action);
    }

    /// <summary>
    /// Adds an async action, which receives the payload and the transition in progress, run when the machine enters this state
    /// through a trigger that carries a payload. It is
    /// <see cref="OnEntryFrom{TPayload}(TriggerWithPayload{TTrigger, TPayload}, Action{TPayload, Transition{TState, TTrigger}}, string)" />
    /// with an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="entryAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="entryAction" /> or <paramref name="actionDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntryFromAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(entryAction, actionDescription);

        return AddEntryActionForTrigger(GetDeclaredTrigger(trigger), action);
    }

    /// <summary>
    /// Adds an async action run whenever the machine leaves this state. It is
    /// <see cref="OnExit(Action, string)" /> with an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="exitAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="exitAction" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="actionDescription" /> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnExitAsync(Func<CancellationToken, Task> exitAction,
        [CallerArgumentExpression(nameof(exitAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(exitAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(exitAction, actionDescription);

        return AddExitAction(action);
    }

    /// <summary>
    /// Adds an async action, which receives the transition in progress, run whenever the machine leaves this state. It is
    /// <see cref="OnExit(Action{Transition{TState, TTrigger}}, string)" /> with an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="exitAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="exitAction" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="actionDescription" /> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnExitAsync(Func<Transition<TState, TTrigger>, CancellationToken, Task> exitAction,
        [CallerArgumentExpression(nameof(exitAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(exitAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(exitAction, actionDescription);

        return AddExitAction(action);
    }

#pragma warning restore RS0026

    /// <summary>
    /// Says whether entering this state because of a trigger runs an async action.
    /// </summary>
    /// <param name="trigger">The trigger that causes the transition.</param>
    /// <returns><see langword="true" /> when an entry action for every trigger, or one for this trigger, is async.</returns>
    internal bool RunsAsyncEntryActionsFor(TTrigger trigger)
    {
        return _hasAsyncEntryActionForEveryTrigger || _triggersWithAsyncEntryActions.Contains(trigger);
    }

    /// <summary>
    /// Runs this state's exit actions in registration order, each finished before the next starts. An exception propagates
    /// and skips the rest.
    /// </summary>
    /// <param name="transition">The transition in progress.</param>
    /// <param name="cancellationToken">The firing's cancellation token, given to each async action.</param>
    internal async ValueTask RunExitActionsAsync(Transition<TState, TTrigger> transition, CancellationToken cancellationToken)
    {
        foreach (var exitAction in _exitActions)
        {
            await exitAction.RunAsync(transition, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Runs this state's entry actions, then its entry actions for the transition's trigger, each in registration
    /// order and finished before the next starts. An exception propagates and skips the rest.
    /// </summary>
    /// <param name="transition">The transition in progress.</param>
    /// <param name="cancellationToken">The firing's cancellation token, given to each async action.</param>
    internal async ValueTask RunEntryActionsAsync(Transition<TState, TTrigger> transition, CancellationToken cancellationToken)
    {
        foreach (var entryAction in _entryActions)
        {
            await entryAction.RunAsync(transition, cancellationToken).ConfigureAwait(false);
        }

        if (_entryActionsByTrigger.TryGetValue(transition.Trigger, out var entryActionsForTrigger))
        {
            foreach (var entryAction in entryActionsForTrigger)
            {
                await entryAction.RunAsync(transition, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static ConfiguredAction<TState, TTrigger> CreateAsyncAction(Func<CancellationToken, Task> action, string actionDescription)
    {
        return new ConfiguredAction<TState, TTrigger>((_, cancellationToken) => action.Invoke(cancellationToken), actionDescription);
    }

    private static ConfiguredAction<TState, TTrigger> CreateAsyncAction(Func<Transition<TState, TTrigger>, CancellationToken, Task> action,
        string actionDescription)
    {
        return new ConfiguredAction<TState, TTrigger>(action, actionDescription);
    }

    private static ConfiguredAction<TState, TTrigger> CreateAsyncAction<TPayload>(Func<TPayload, CancellationToken, Task> action,
        string actionDescription)
        where TPayload : notnull
    {
        return new ConfiguredAction<TState, TTrigger>(
            (transition, cancellationToken) => action.Invoke((TPayload)transition.Payload!, cancellationToken), actionDescription);
    }

    private static ConfiguredAction<TState, TTrigger> CreateAsyncAction<TPayload>(
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> action, string actionDescription)
        where TPayload : notnull
    {
        return new ConfiguredAction<TState, TTrigger>(
            (transition, cancellationToken) => action.Invoke((TPayload)transition.Payload!, transition, cancellationToken),
            actionDescription);
    }
}
