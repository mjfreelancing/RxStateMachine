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
    /// Permits a trigger, moving the machine to a fixed state and running an async transition action on the way. It is
    /// <see cref="Permit(TTrigger, TState, Action, string)" /> with an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitAsync(TTrigger trigger, TState destinationState,
        Func<CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddPermit(trigger, destinationState, action);
    }

    /// <summary>
    /// Permits a trigger, moving the machine to a fixed state and running an async transition action, which receives the transition in
    /// progress, on the way. It is <see cref="Permit(TTrigger, TState, Action{Transition{TState, TTrigger}}, string)" /> with an
    /// action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitAsync(TTrigger trigger, TState destinationState,
        Func<Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddPermit(trigger, destinationState, action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to a fixed state and running an async transition action, which
    /// receives the payload, on the way. It is
    /// <see cref="Permit{TPayload}(TriggerWithPayload{TTrigger, TPayload}, TState, Action{TPayload}, string)" /> with an action the
    /// machine waits for.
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
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, <paramref name="actionDescription" /> is
    /// empty or white space, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload
    /// type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Func<TPayload, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddPermit(GetDeclaredTrigger(trigger), destinationState, action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to a fixed state and running an async transition action, which
    /// receives the payload and the transition in progress, on the way. It is <c>Permit</c> with an action the machine waits for.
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
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, <paramref name="actionDescription" /> is
    /// empty or white space, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload
    /// type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddPermit(GetDeclaredTrigger(trigger), destinationState, action);
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to a fixed state. It is
    /// <see cref="PermitIf(TTrigger, TState, Func{bool}, string)" /> with a guard the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" /> or
    /// <paramref name="guardDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, or <paramref name="guardDescription" />
    /// is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync(TTrigger trigger, TState destinationState,
        Func<CancellationToken, Task<bool>> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        return AddGuardedPermit(trigger, destinationState, CreateAsyncGuard(guard, guardDescription), null);
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to a fixed state and running a synchronous transition action
    /// on the way. It is <see cref="PermitIf(TTrigger, TState, Func{bool}, Action, string, string)" /> with a guard the machine waits
    /// for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, or <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white
    /// space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync(TTrigger trigger, TState destinationState,
        Func<CancellationToken, Task<bool>> guard, Action transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);

        return AddGuardedPermit(trigger, destinationState, CreateAsyncGuard(guard, guardDescription), action);
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to a fixed state and running an async transition action on the
    /// way. It is <see cref="PermitIf(TTrigger, TState, Func{bool}, Action, string, string)" /> with a guard and an action the machine
    /// waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, or <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync(TTrigger trigger, TState destinationState,
        Func<CancellationToken, Task<bool>> guard, Func<CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddGuardedPermit(trigger, destinationState, CreateAsyncGuard(guard, guardDescription), action);
    }

    /// <summary>
    /// Permits a trigger when a synchronous guard passes, moving the machine to a fixed state and running an async transition action
    /// on the way. It is <see cref="PermitIf(TTrigger, TState, Func{bool}, Action, string, string)" /> with an action the machine
    /// waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, or <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync(TTrigger trigger, TState destinationState,
        Func<bool> guard, Func<CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddGuardedPermit(trigger, destinationState, CreateGuard(guard, guardDescription), action);
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to a fixed state and running a synchronous transition action,
    /// which receives the transition in progress, on the way. It is
    /// <see cref="PermitIf(TTrigger, TState, Func{bool}, Action{Transition{TState, TTrigger}}, string, string)" /> with a guard the
    /// machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, or <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white
    /// space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync(TTrigger trigger, TState destinationState,
        Func<CancellationToken, Task<bool>> guard, Action<Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);

        return AddGuardedPermit(trigger, destinationState, CreateAsyncGuard(guard, guardDescription), action);
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to a fixed state and running an async transition action, which
    /// receives the transition in progress, on the way. It is
    /// <see cref="PermitIf(TTrigger, TState, Func{bool}, Action{Transition{TState, TTrigger}}, string, string)" /> with a guard and an
    /// action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, or <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync(TTrigger trigger, TState destinationState,
        Func<CancellationToken, Task<bool>> guard, Func<Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddGuardedPermit(trigger, destinationState, CreateAsyncGuard(guard, guardDescription), action);
    }

    /// <summary>
    /// Permits a trigger when a synchronous guard passes, moving the machine to a fixed state and running an async transition action,
    /// which receives the transition in progress, on the way. It is
    /// <see cref="PermitIf(TTrigger, TState, Func{bool}, Action{Transition{TState, TTrigger}}, string, string)" /> with an action the
    /// machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, or <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync(TTrigger trigger, TState destinationState,
        Func<bool> guard, Func<Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddGuardedPermit(trigger, destinationState, CreateGuard(guard, guardDescription), action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to a fixed state. It is
    /// <see cref="PermitIf{TPayload}(TriggerWithPayload{TTrigger, TPayload}, TState, Func{TPayload, bool}, string)" /> with a guard
    /// the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" /> or
    /// <paramref name="guardDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, <paramref name="guardDescription" />
    /// is empty or white space, or the machine does not declare <typeparamref name="TPayload" /> as the
    /// trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Func<TPayload, CancellationToken, Task<bool>> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        return AddGuardedPermit(GetDeclaredTrigger(trigger), destinationState, CreateAsyncGuard(guard, guardDescription), null);
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to a fixed state and running a
    /// synchronous transition action, which receives the payload, on the way. It is <c>PermitIf</c> with a guard the machine waits
    /// for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white
    /// space, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Func<TPayload, CancellationToken, Task<bool>> guard, Action<TPayload> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);

        return AddGuardedPermit(GetDeclaredTrigger(trigger), destinationState, CreateAsyncGuard(guard, guardDescription),
            action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to a fixed state and running an async
    /// transition action, which receives the payload, on the way. It is <c>PermitIf</c> with a guard and an action the machine waits
    /// for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Func<TPayload, CancellationToken, Task<bool>> guard,
        Func<TPayload, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddGuardedPermit(GetDeclaredTrigger(trigger), destinationState, CreateAsyncGuard(guard, guardDescription),
            action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a synchronous guard passes, moving the machine to a fixed state and running an
    /// async transition action, which receives the payload, on the way. It is <c>PermitIf</c> with an action the machine waits for.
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
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Func<TPayload, bool> guard, Func<TPayload, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddGuardedPermit(GetDeclaredTrigger(trigger), destinationState, CreateGuard(guard, guardDescription),
            action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to a fixed state and running a
    /// synchronous transition action, which receives the payload and the transition in progress, on the way. It is <c>PermitIf</c>
    /// with a guard the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white
    /// space, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Func<TPayload, CancellationToken, Task<bool>> guard,
        Action<TPayload, Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);

        return AddGuardedPermit(GetDeclaredTrigger(trigger), destinationState, CreateAsyncGuard(guard, guardDescription),
            action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to a fixed state and running an async
    /// transition action, which receives the payload and the transition in progress, on the way. It is <c>PermitIf</c> with a guard
    /// and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Func<TPayload, CancellationToken, Task<bool>> guard,
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddGuardedPermit(GetDeclaredTrigger(trigger), destinationState, CreateAsyncGuard(guard, guardDescription),
            action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a synchronous guard passes, moving the machine to a fixed state and running an
    /// async transition action, which receives the payload and the transition in progress, on the way. It is <c>PermitIf</c> with an
    /// action the machine waits for.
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
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Func<TPayload, bool> guard,
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddGuardedPermit(GetDeclaredTrigger(trigger), destinationState, CreateGuard(guard, guardDescription),
            action);
    }

    /// <summary>
    /// Registers the fallback for a trigger: the machine moves to a fixed state when none of the trigger's guards passes, running an
    /// async transition action on the way. It is <see cref="PermitOtherwise(TTrigger, TState, Action, string)" /> with an action the
    /// machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger the fallback is for.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a fallback or an unguarded registration in this state, or the machine's
    /// configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitOtherwiseAsync(TTrigger trigger, TState destinationState,
        Func<CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddFallback(trigger, destinationState, action);
    }

    /// <summary>
    /// Registers the fallback for a trigger: the machine moves to a fixed state when none of the trigger's guards passes, running an
    /// async transition action, which receives the transition in progress, on the way. It is
    /// <see cref="PermitOtherwise(TTrigger, TState, Action{Transition{TState, TTrigger}}, string)" /> with an action the machine waits
    /// for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger the fallback is for.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a fallback or an unguarded registration in this state, or the machine's
    /// configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitOtherwiseAsync(TTrigger trigger, TState destinationState,
        Func<Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddFallback(trigger, destinationState, action);
    }

    /// <summary>
    /// Registers the fallback for a trigger that carries a payload: the machine moves to a fixed state when none of the trigger's
    /// guards passes, running an async transition action, which receives the payload, on the way. It is
    /// <see cref="PermitOtherwise{TPayload}(TriggerWithPayload{TTrigger, TPayload}, TState, Action{TPayload}, string)" /> with an
    /// action the machine waits for.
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
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, <paramref name="actionDescription" /> is
    /// empty or white space, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload
    /// type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a fallback or an unguarded registration in this state, or the machine's
    /// configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitOtherwiseAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Func<TPayload, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddFallback(GetDeclaredTrigger(trigger), destinationState, action);
    }

    /// <summary>
    /// Registers the fallback for a trigger that carries a payload: the machine moves to a fixed state when none of the trigger's
    /// guards passes, running an async transition action, which receives the payload and the transition in progress, on the way. It is
    /// <c>PermitOtherwise</c> with an action the machine waits for.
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
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationState" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="destinationState" /> is the state being configured, <paramref name="actionDescription" /> is
    /// empty or white space, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload
    /// type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a fallback or an unguarded registration in this state, or the machine's
    /// configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitOtherwiseAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);

        return AddFallback(GetDeclaredTrigger(trigger), destinationState, action);
    }

    /// <summary>
    /// Permits a trigger to leave this state and enter it again when an async guard passes. It is
    /// <see cref="PermitReentryIf(TTrigger, Func{bool}, string)" /> with a guard the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" /> or <paramref name="guardDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="guardDescription" /> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitReentryIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<bool>> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        var transitionGuard = CreateAsyncGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateReentryRegistration(transitionGuard));
    }

    /// <summary>
    /// Permits a trigger that carries a payload to leave this state and enter it again when an async guard passes. It is
    /// <see cref="PermitReentryIf{TPayload}(TriggerWithPayload{TTrigger, TPayload}, Func{TPayload, bool}, string)" /> with a guard the
    /// machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" /> or <paramref name="guardDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitReentryIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<bool>> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateReentryRegistration(CreateAsyncGuard(guard, guardDescription)));
    }

    /// <summary>
    /// Handles a trigger without leaving this state, running an async action and no exit or entry action. It is
    /// <see cref="InternalTransition(TTrigger, Action, string)" /> with an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="internalAction" /> or <paramref name="actionDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="actionDescription" /> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionAsync(TTrigger trigger,
        Func<CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);

        return AddUnguardedRegistration(trigger, CreateInternalRegistration(null, action));
    }

    /// <summary>
    /// Handles a trigger without leaving this state, running an async action, which receives the transition in progress, and no exit
    /// or entry action. It is <see cref="InternalTransition(TTrigger, Action{Transition{TState, TTrigger}}, string)" /> with an action
    /// the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="internalAction" /> or <paramref name="actionDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="actionDescription" /> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionAsync(TTrigger trigger,
        Func<Transition<TState, TTrigger>, CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);

        return AddUnguardedRegistration(trigger, CreateInternalRegistration(null, action));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state, running an async action, which receives the payload, and
    /// no exit or entry action. It is
    /// <see cref="InternalTransition{TPayload}(TriggerWithPayload{TTrigger, TPayload}, Action{TPayload}, string)" /> with an action
    /// the machine waits for.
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
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="internalAction" /> or <paramref name="actionDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger), CreateInternalRegistration(null, action));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state, running an async action, which receives the payload and
    /// the transition in progress, and no exit or entry action. It is <c>InternalTransition</c> with an action the machine waits for.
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
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="internalAction" /> or <paramref name="actionDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger), CreateInternalRegistration(null, action));
    }

    /// <summary>
    /// Accepts a trigger without leaving this state when an async guard passes. It is
    /// <see cref="InternalTransitionIf(TTrigger, Func{bool}, string)" /> with a guard the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to accept.</param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" /> or <paramref name="guardDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="guardDescription" /> is empty or white space.</exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<bool>> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        var transitionGuard = CreateAsyncGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateInternalRegistration(transitionGuard, null));
    }

    /// <summary>
    /// Handles a trigger without leaving this state when an async guard passes, running a synchronous action and no exit or entry
    /// action. It is <see cref="InternalTransitionIf(TTrigger, Func{bool}, Action, string, string)" /> with a guard the machine waits
    /// for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="internalAction">The action to run.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="internalAction" /> is an <see langword="async" /> lambda or method, or <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<bool>> guard, Action internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, internalAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateInternalRegistration(transitionGuard, action));
    }

    /// <summary>
    /// Handles a trigger without leaving this state when an async guard passes, running an async action and no exit or entry action.
    /// It is <see cref="InternalTransitionIf(TTrigger, Func{bool}, Action, string, string)" /> with a guard and an action the machine
    /// waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<bool>> guard, Func<CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateInternalRegistration(transitionGuard, action));
    }

    /// <summary>
    /// Handles a trigger without leaving this state when a synchronous guard passes, running an async action and no exit or entry
    /// action. It is <see cref="InternalTransitionIf(TTrigger, Func{bool}, Action, string, string)" /> with an action the machine
    /// waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync(TTrigger trigger,
        Func<bool> guard, Func<CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);
        var transitionGuard = CreateGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateInternalRegistration(transitionGuard, action));
    }

    /// <summary>
    /// Handles a trigger without leaving this state when an async guard passes, running a synchronous action, which receives the
    /// transition in progress, and no exit or entry action. It is
    /// <see cref="InternalTransitionIf(TTrigger, Func{bool}, Action{Transition{TState, TTrigger}}, string, string)" /> with a guard
    /// the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="internalAction">The action to run.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="internalAction" /> is an <see langword="async" /> lambda or method, or <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<bool>> guard, Action<Transition<TState, TTrigger>> internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, internalAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateInternalRegistration(transitionGuard, action));
    }

    /// <summary>
    /// Handles a trigger without leaving this state when an async guard passes, running an async action, which receives the transition
    /// in progress, and no exit or entry action. It is
    /// <see cref="InternalTransitionIf(TTrigger, Func{bool}, Action{Transition{TState, TTrigger}}, string, string)" /> with a guard
    /// and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<bool>> guard, Func<Transition<TState, TTrigger>, CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateInternalRegistration(transitionGuard, action));
    }

    /// <summary>
    /// Handles a trigger without leaving this state when a synchronous guard passes, running an async action, which receives the
    /// transition in progress, and no exit or entry action. It is
    /// <see cref="InternalTransitionIf(TTrigger, Func{bool}, Action{Transition{TState, TTrigger}}, string, string)" /> with an action
    /// the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync(TTrigger trigger,
        Func<bool> guard, Func<Transition<TState, TTrigger>, CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);
        var transitionGuard = CreateGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateInternalRegistration(transitionGuard, action));
    }

    /// <summary>
    /// Accepts a trigger that carries a payload without leaving this state when an async guard passes. It is
    /// <see cref="InternalTransitionIf{TPayload}(TriggerWithPayload{TTrigger, TPayload}, Func{TPayload, bool}, string)" /> with a
    /// guard the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" /> or <paramref name="guardDescription" /> is
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<bool>> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateInternalRegistration(CreateAsyncGuard(guard, guardDescription), null));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state when an async guard passes, running a synchronous action,
    /// which receives the payload, and no exit or entry action. It is <c>InternalTransitionIf</c> with a guard the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="internalAction">The action to run.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="internalAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or the machine does not declare <typeparamref name="TPayload" />
    /// as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<bool>> guard, Action<TPayload> internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, internalAction, actionDescription);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateInternalRegistration(CreateAsyncGuard(guard, guardDescription), action));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state when an async guard passes, running an async action, which
    /// receives the payload, and no exit or entry action. It is <c>InternalTransitionIf</c> with a guard and an action the machine
    /// waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or the
    /// machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<bool>> guard, Func<TPayload, CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateInternalRegistration(CreateAsyncGuard(guard, guardDescription), action));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state when a synchronous guard passes, running an async action,
    /// which receives the payload, and no exit or entry action. It is <c>InternalTransitionIf</c> with an action the machine waits
    /// for.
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
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
    /// </param>
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or the
    /// machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, bool> guard, Func<TPayload, CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateInternalRegistration(CreateGuard(guard, guardDescription), action));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state when an async guard passes, running a synchronous action,
    /// which receives the payload and the transition in progress, and no exit or entry action. It is <c>InternalTransitionIf</c> with
    /// a guard the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="internalAction">The action to run.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="internalAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or the machine does not declare <typeparamref name="TPayload" />
    /// as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<bool>> guard, Action<TPayload, Transition<TState, TTrigger>> internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, internalAction, actionDescription);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateInternalRegistration(CreateAsyncGuard(guard, guardDescription), action));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state when an async guard passes, running an async action, which
    /// receives the payload and the transition in progress, and no exit or entry action. It is <c>InternalTransitionIf</c> with a
    /// guard and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next guard or action starts when the returned task completes. While a trigger has an async guard in the current state, it
    /// has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> and
    /// <c>EvaluateTrigger</c> throw, and run no guard. <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used
    /// when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or the
    /// machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<bool>> guard,
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateInternalRegistration(CreateAsyncGuard(guard, guardDescription), action));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state when a synchronous guard passes, running an async action,
    /// which receives the payload and the transition in progress, and no exit or entry action. It is <c>InternalTransitionIf</c> with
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
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
    /// </param>
    /// <param name="internalAction">The action to run. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="guard" />, <paramref name="internalAction" />,
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or the
    /// machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, bool> guard, Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(internalAction, actionDescription);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateInternalRegistration(CreateGuard(guard, guardDescription), action));
    }

    /// <summary>
    /// Permits a trigger, moving the machine to the state a synchronous function selects and running an async transition action on the
    /// way. It is <see cref="PermitDynamic(TTrigger, Func{TState}, Action, string, IEnumerable{TState})" /> with an action the machine
    /// waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is
    /// empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync(TTrigger trigger, Func<TState> destinationSelector,
        Func<CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddUnguardedRegistration(trigger,
            CreateDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger, moving the machine to the state a synchronous function selects and running an async transition action, which
    /// receives the transition in progress, on the way. It is
    /// <see cref="PermitDynamic(TTrigger, Func{TState}, Action{Transition{TState, TTrigger}}, string, IEnumerable{TState})" /> with an
    /// action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is
    /// empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync(TTrigger trigger, Func<TState> destinationSelector,
        Func<Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddUnguardedRegistration(trigger,
            CreateDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to the state a synchronous function selects and running an async
    /// transition action, which receives the payload, on the way. It is <c>PermitDynamic</c> with an action the machine waits for.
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
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this
    /// registration applies. It must not return <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty
    /// or contains <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the
    /// trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector,
        Func<TPayload, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger),
            CreateDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to the state a synchronous function selects and running an async
    /// transition action, which receives the payload and the transition in progress, on the way. It is <c>PermitDynamic</c> with an
    /// action the machine waits for.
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
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this
    /// registration applies. It must not return <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty
    /// or contains <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the
    /// trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector,
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger),
            CreateDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger, moving the machine to the state an async function selects. It is
    /// <see cref="PermitDynamic(TTrigger, Func{TState}, IEnumerable{TState})" /> with a destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, before any action. While a trigger has an async destination function in the current state, it has to be
    /// fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs
    /// no guard.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" /> or <paramref name="destinationSelector" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);

        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddUnguardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, null, null, destinations));
    }

    /// <summary>
    /// Permits a trigger, moving the machine to the state an async function selects and running a synchronous transition action on the
    /// way. It is <see cref="PermitDynamic(TTrigger, Func{TState}, Action, string, IEnumerable{TState})" /> with a destination
    /// function the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, before any action. While a trigger has an async destination function in the current state, it has to be
    /// fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs
    /// no guard.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="actionDescription" /> is
    /// empty or white space, or <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Action transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddUnguardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger, moving the machine to the state an async function selects and running an async transition action on the way.
    /// It is <see cref="PermitDynamic(TTrigger, Func{TState}, Action, string, IEnumerable{TState})" /> with a destination function and
    /// an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, before any action. While a trigger has an async destination function in the current state, it has to be
    /// fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs
    /// no guard.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is
    /// empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Func<CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddUnguardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger, moving the machine to the state an async function selects and running a synchronous transition action, which
    /// receives the transition in progress, on the way. It is
    /// <see cref="PermitDynamic(TTrigger, Func{TState}, Action{Transition{TState, TTrigger}}, string, IEnumerable{TState})" /> with a
    /// destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, before any action. While a trigger has an async destination function in the current state, it has to be
    /// fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs
    /// no guard.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="actionDescription" /> is
    /// empty or white space, or <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Action<Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddUnguardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger, moving the machine to the state an async function selects and running an async transition action, which
    /// receives the transition in progress, on the way. It is
    /// <see cref="PermitDynamic(TTrigger, Func{TState}, Action{Transition{TState, TTrigger}}, string, IEnumerable{TState})" /> with a
    /// destination function and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, before any action. While a trigger has an async destination function in the current state, it has to be
    /// fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs
    /// no guard.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is
    /// empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector,
        Func<Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddUnguardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to the state an async function selects. It is
    /// <see cref="PermitDynamic{TPayload}(TriggerWithPayload{TTrigger, TPayload}, Func{TPayload, TState}, IEnumerable{TState})" />
    /// with a destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, before any action. While a trigger has an async destination function in the current state, it has to be
    /// fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs
    /// no guard.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" /> or <paramref name="destinationSelector" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />, or the machine does not
    /// declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);

        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, null, null, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to the state an async function selects and running a synchronous
    /// transition action, which receives the payload, on the way. It is <c>PermitDynamic</c> with a destination function the machine
    /// waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, before any action. While a trigger has an async destination function in the current state, it has to be
    /// fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs
    /// no guard.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="actionDescription" /> is
    /// empty or white space, <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />, or the machine
    /// does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Action<TPayload> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to the state an async function selects and running an async
    /// transition action, which receives the payload, on the way. It is <c>PermitDynamic</c> with a destination function and an action
    /// the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, before any action. While a trigger has an async destination function in the current state, it has to be
    /// fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs
    /// no guard.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty
    /// or contains <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the
    /// trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Func<TPayload, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to the state an async function selects and running a synchronous
    /// transition action, which receives the payload and the transition in progress, on the way. It is <c>PermitDynamic</c> with a
    /// destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, before any action. While a trigger has an async destination function in the current state, it has to be
    /// fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs
    /// no guard.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="actionDescription" /> is
    /// empty or white space, <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />, or the machine
    /// does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector,
        Action<TPayload, Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to the state an async function selects and running an async
    /// transition action, which receives the payload and the transition in progress, on the way. It is <c>PermitDynamic</c> with a
    /// destination function and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, before any action. While a trigger has an async destination function in the current state, it has to be
    /// fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs
    /// no guard.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="transitionAction" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="actionDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty
    /// or contains <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the
    /// trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector,
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to the state an async function selects. It is
    /// <see cref="PermitDynamicIf(TTrigger, Func{TState}, Func{bool}, string, IEnumerable{TState})" /> with a guard and a destination
    /// function the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" /> or
    /// <paramref name="guardDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is empty
    /// or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Func<CancellationToken, Task<bool>> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        var transitionGuard = CreateAsyncGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, transitionGuard, null, destinations));
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to the state a synchronous function selects. It is
    /// <see cref="PermitDynamicIf(TTrigger, Func{TState}, Func{bool}, string, IEnumerable{TState})" /> with a guard the machine waits
    /// for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" /> or
    /// <paramref name="guardDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is empty
    /// or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<TState> destinationSelector, Func<CancellationToken, Task<bool>> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        var transitionGuard = CreateAsyncGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateDynamicRegistration(destinationSelector, transitionGuard, null, destinations));
    }

    /// <summary>
    /// Permits a trigger when a synchronous guard passes, moving the machine to the state an async function selects. It is
    /// <see cref="PermitDynamicIf(TTrigger, Func{TState}, Func{bool}, string, IEnumerable{TState})" /> with a destination function the
    /// machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, after the guards and before any action. While a trigger has an async destination function in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> throws, and runs no guard.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" /> or
    /// <paramref name="guardDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is empty
    /// or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Func<bool> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        var transitionGuard = CreateGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, transitionGuard, null, destinations));
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to the state an async function selects and running a
    /// synchronous transition action on the way. It is
    /// <see cref="PermitDynamicIf(TTrigger, Func{TState}, Func{bool}, Action, string, string, IEnumerable{TState})" /> with a guard
    /// and a destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Func<CancellationToken, Task<bool>> guard, Action transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to the state an async function selects and running an async
    /// transition action on the way. It is
    /// <see cref="PermitDynamicIf(TTrigger, Func{TState}, Func{bool}, Action, string, string, IEnumerable{TState})" /> with a guard, a
    /// destination function and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Func<CancellationToken, Task<bool>> guard,
        Func<CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to the state a synchronous function selects and running a
    /// synchronous transition action on the way. It is
    /// <see cref="PermitDynamicIf(TTrigger, Func{TState}, Func{bool}, Action, string, string, IEnumerable{TState})" /> with a guard
    /// the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<TState> destinationSelector, Func<CancellationToken, Task<bool>> guard, Action transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to the state a synchronous function selects and running an
    /// async transition action on the way. It is
    /// <see cref="PermitDynamicIf(TTrigger, Func{TState}, Func{bool}, Action, string, string, IEnumerable{TState})" /> with a guard
    /// and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<TState> destinationSelector, Func<CancellationToken, Task<bool>> guard, Func<CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when a synchronous guard passes, moving the machine to the state an async function selects and running a
    /// synchronous transition action on the way. It is
    /// <see cref="PermitDynamicIf(TTrigger, Func{TState}, Func{bool}, Action, string, string, IEnumerable{TState})" /> with a
    /// destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, after the guards and before any action. While a trigger has an async destination function in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> throws, and runs no guard.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Func<bool> guard, Action transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);
        var transitionGuard = CreateGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when a synchronous guard passes, moving the machine to the state an async function selects and running an
    /// async transition action on the way. It is
    /// <see cref="PermitDynamicIf(TTrigger, Func{TState}, Func{bool}, Action, string, string, IEnumerable{TState})" /> with a
    /// destination function and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, after the guards and before any action. While a trigger has an async destination function in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> throws, and runs no guard.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Func<bool> guard, Func<CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var transitionGuard = CreateGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when a synchronous guard passes, moving the machine to the state a synchronous function selects and running
    /// an async transition action on the way. It is
    /// <see cref="PermitDynamicIf(TTrigger, Func{TState}, Func{bool}, Action, string, string, IEnumerable{TState})" /> with an action
    /// the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
    /// </param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<TState> destinationSelector, Func<bool> guard, Func<CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var transitionGuard = CreateGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to the state an async function selects and running a
    /// synchronous transition action, which receives the transition in progress, on the way. It is <c>PermitDynamicIf</c> with a guard
    /// and a destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Func<CancellationToken, Task<bool>> guard,
        Action<Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to the state an async function selects and running an async
    /// transition action, which receives the transition in progress, on the way. It is <c>PermitDynamicIf</c> with a guard, a
    /// destination function and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Func<CancellationToken, Task<bool>> guard,
        Func<Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to the state a synchronous function selects and running a
    /// synchronous transition action, which receives the transition in progress, on the way. It is <c>PermitDynamicIf</c> with a guard
    /// the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<TState> destinationSelector, Func<CancellationToken, Task<bool>> guard, Action<Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when an async guard passes, moving the machine to the state a synchronous function selects and running an
    /// async transition action, which receives the transition in progress, on the way. It is <c>PermitDynamicIf</c> with a guard and
    /// an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition whose task must give <see langword="true" /> for this registration to apply. Its last argument is the
    /// cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<TState> destinationSelector, Func<CancellationToken, Task<bool>> guard,
        Func<Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var transitionGuard = CreateAsyncGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when a synchronous guard passes, moving the machine to the state an async function selects and running a
    /// synchronous transition action, which receives the transition in progress, on the way. It is <c>PermitDynamicIf</c> with a
    /// destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, after the guards and before any action. While a trigger has an async destination function in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> throws, and runs no guard.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, or <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Func<bool> guard, Action<Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);
        var transitionGuard = CreateGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when a synchronous guard passes, moving the machine to the state an async function selects and running an
    /// async transition action, which receives the transition in progress, on the way. It is <c>PermitDynamicIf</c> with a destination
    /// function and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, after the guards and before any action. While a trigger has an async destination function in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> throws, and runs no guard.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration applies. Its last argument is
    /// the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<CancellationToken, Task<TState>> destinationSelector, Func<bool> guard,
        Func<Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var transitionGuard = CreateGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateAsyncDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when a synchronous guard passes, moving the machine to the state a synchronous function selects and running
    /// an async transition action, which receives the transition in progress, on the way. It is <c>PermitDynamicIf</c> with an action
    /// the machine waits for.
    /// </summary>
    /// <remarks>
    /// The next step of the firing starts when the returned task completes. A trigger that would run this action has to be fired with
    /// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />: <c>Fire</c> throws, and runs no action.
    /// </remarks>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
    /// </param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space, or
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync(TTrigger trigger,
        Func<TState> destinationSelector, Func<bool> guard, Func<Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var transitionGuard = CreateGuard(guard, guardDescription);
        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddGuardedRegistration(trigger,
            CreateDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to the state an async function selects.
    /// It is <c>PermitDynamicIf</c> with a guard and a destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" /> or
    /// <paramref name="guardDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty or
    /// contains <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the
    /// trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Func<TPayload, CancellationToken, Task<bool>> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, CreateAsyncGuard(guard, guardDescription), null, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to the state a synchronous function
    /// selects. It is <c>PermitDynamicIf</c> with a guard the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this
    /// registration applies. It must not return <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" /> or
    /// <paramref name="guardDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty or
    /// contains <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the
    /// trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Func<TPayload, CancellationToken, Task<bool>> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateDynamicRegistration(destinationSelector, CreateAsyncGuard(guard, guardDescription), null, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a synchronous guard passes, moving the machine to the state an async function
    /// selects. It is <c>PermitDynamicIf</c> with a destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, after the guards and before any action. While a trigger has an async destination function in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> throws, and runs no guard.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
    /// </param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" /> or
    /// <paramref name="guardDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty or
    /// contains <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the
    /// trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Func<TPayload, bool> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, CreateGuard(guard, guardDescription), null, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to the state an async function selects
    /// and running a synchronous transition action, which receives the payload, on the way. It is <c>PermitDynamicIf</c> with a guard
    /// and a destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Func<TPayload, CancellationToken, Task<bool>> guard,
        Action<TPayload> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, CreateAsyncGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to the state an async function selects
    /// and running an async transition action, which receives the payload, on the way. It is <c>PermitDynamicIf</c> with a guard, a
    /// destination function and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space,
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />, or the machine does not
    /// declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Func<TPayload, CancellationToken, Task<bool>> guard,
        Func<TPayload, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, CreateAsyncGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to the state a synchronous function
    /// selects and running a synchronous transition action, which receives the payload, on the way. It is <c>PermitDynamicIf</c> with
    /// a guard the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this
    /// registration applies. It must not return <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Func<TPayload, CancellationToken, Task<bool>> guard, Action<TPayload> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateDynamicRegistration(destinationSelector, CreateAsyncGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to the state a synchronous function
    /// selects and running an async transition action, which receives the payload, on the way. It is <c>PermitDynamicIf</c> with a
    /// guard and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this
    /// registration applies. It must not return <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space,
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />, or the machine does not
    /// declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Func<TPayload, CancellationToken, Task<bool>> guard,
        Func<TPayload, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateDynamicRegistration(destinationSelector, CreateAsyncGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a synchronous guard passes, moving the machine to the state an async function
    /// selects and running a synchronous transition action, which receives the payload, on the way. It is <c>PermitDynamicIf</c> with
    /// a destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, after the guards and before any action. While a trigger has an async destination function in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> throws, and runs no guard.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Func<TPayload, bool> guard, Action<TPayload> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, CreateGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a synchronous guard passes, moving the machine to the state an async function
    /// selects and running an async transition action, which receives the payload, on the way. It is <c>PermitDynamicIf</c> with a
    /// destination function and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, after the guards and before any action. While a trigger has an async destination function in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> throws, and runs no guard.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space,
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />, or the machine does not
    /// declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Func<TPayload, bool> guard,
        Func<TPayload, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, CreateGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a synchronous guard passes, moving the machine to the state a synchronous
    /// function selects and running an async transition action, which receives the payload, on the way. It is <c>PermitDynamicIf</c>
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
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this
    /// registration applies. It must not return <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space,
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />, or the machine does not
    /// declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Func<TPayload, bool> guard, Func<TPayload, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateDynamicRegistration(destinationSelector, CreateGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to the state an async function selects
    /// and running a synchronous transition action, which receives the payload and the transition in progress, on the way. It is
    /// <c>PermitDynamicIf</c> with a guard and a destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Func<TPayload, CancellationToken, Task<bool>> guard,
        Action<TPayload, Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, CreateAsyncGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to the state an async function selects
    /// and running an async transition action, which receives the payload and the transition in progress, on the way. It is
    /// <c>PermitDynamicIf</c> with a guard, a destination function and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space,
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />, or the machine does not
    /// declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Func<TPayload, CancellationToken, Task<bool>> guard,
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, CreateAsyncGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to the state a synchronous function
    /// selects and running a synchronous transition action, which receives the payload and the transition in progress, on the way. It
    /// is <c>PermitDynamicIf</c> with a guard the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this
    /// registration applies. It must not return <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Func<TPayload, CancellationToken, Task<bool>> guard,
        Action<TPayload, Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateDynamicRegistration(destinationSelector, CreateAsyncGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when an async guard passes, moving the machine to the state a synchronous function
    /// selects and running an async transition action, which receives the payload and the transition in progress, on the way. It is
    /// <c>PermitDynamicIf</c> with a guard and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// Each returned task completes before the next guard, function or action starts. While a trigger has an async guard in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> and <c>EvaluateTrigger</c> throw, and run no guard.
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> cannot be used when any guard of the machine is async.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this
    /// registration applies. It must not return <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, whose task must give <see langword="true" /> for this registration to apply. Its last
    /// argument is the cancellation token of the firing.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space,
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />, or the machine does not
    /// declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, the machine's configuration is closed, or
    /// <see cref="StateMachine{TState, TTrigger}.TriggerEvaluations" /> has a subscriber.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Func<TPayload, CancellationToken, Task<bool>> guard,
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateDynamicRegistration(destinationSelector, CreateAsyncGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a synchronous guard passes, moving the machine to the state an async function
    /// selects and running a synchronous transition action, which receives the payload and the transition in progress, on the way. It
    /// is <c>PermitDynamicIf</c> with a destination function the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, after the guards and before any action. While a trigger has an async destination function in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> throws, and runs no guard.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
    /// </param>
    /// <param name="transitionAction">The action to run on the way.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is empty or white space, <paramref name="possibleDestinations" /> is empty or contains
    /// <see langword="null" />, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Func<TPayload, bool> guard,
        Action<TPayload, Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, CreateGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a synchronous guard passes, moving the machine to the state an async function
    /// selects and running an async transition action, which receives the payload and the transition in progress, on the way. It is
    /// <c>PermitDynamicIf</c> with a destination function and an action the machine waits for.
    /// </summary>
    /// <remarks>
    /// The function runs once, after the guards and before any action. While a trigger has an async destination function in the
    /// current state, it has to be fired with <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />:
    /// <c>Fire</c> throws, and runs no guard.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this registration applies. Its
    /// last argument is the cancellation token of the firing. Its task must not give <see langword="null" />: a null destination
    /// throws when the trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space,
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />, or the machine does not
    /// declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, Func<TPayload, bool> guard,
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateAsyncDynamicRegistration(destinationSelector, CreateGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a synchronous guard passes, moving the machine to the state a synchronous
    /// function selects and running an async transition action, which receives the payload and the transition in progress, on the way.
    /// It is <c>PermitDynamicIf</c> with an action the machine waits for.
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
    /// <param name="destinationSelector">
    /// The function that selects the destination from the payload, called once per firing and only when this
    /// registration applies. It must not return <see langword="null" />: a null destination throws when the
    /// trigger is fired.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
    /// </param>
    /// <param name="transitionAction">The action to run on the way. Its last argument is the cancellation token of the firing.</param>
    /// <param name="guardDescription">
    /// How a blocked result and the machine's definition describe the guard. When omitted, the guard's own source
    /// text is used, as written at the call site. Word it as a requirement, because it is read when the guard
    /// did not pass: "the order must have at least one item".
    /// </param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <param name="possibleDestinations">
    /// Every state <paramref name="destinationSelector" /> can return, copied by this call. When it is given, returning
    /// any other state throws when the trigger is fired. When it is omitted, the function can return any state.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" />, <paramref name="destinationSelector" />, <paramref name="guard" />,
    /// <paramref name="transitionAction" />, <paramref name="guardDescription" /> or
    /// <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="guardDescription" /> or <paramref name="actionDescription" /> is empty or white space,
    /// <paramref name="possibleDestinations" /> is empty or contains <see langword="null" />, or the machine does not
    /// declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitDynamicIfAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Func<TPayload, bool> guard,
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> transitionAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAsyncAction(transitionAction, actionDescription);
        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateDynamicRegistration(destinationSelector, CreateGuard(guard, guardDescription), action,
                destinations));
    }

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
    /// <param name="cancellationToken">The firing's cancellation token, checked before each action and given to async ones.</param>
    internal async ValueTask RunExitActionsAsync(Transition<TState, TTrigger> transition, CancellationToken cancellationToken)
    {
        foreach (var exitAction in _exitActions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await exitAction.RunAsync(transition, cancellationToken).ConfigureAwait(false);
            await _machine.ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);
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
            await _machine.ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);
        }

        if (_entryActionsByTrigger.TryGetValue(transition.Trigger, out var entryActionsForTrigger))
        {
            foreach (var entryAction in entryActionsForTrigger)
            {
                await entryAction.RunAsync(transition, cancellationToken).ConfigureAwait(false);
                await _machine.ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);
            }
        }
    }

    private static TriggerRegistration<TState, TTrigger> CreateAsyncDynamicRegistration(
        Func<CancellationToken, Task<TState>> destinationSelector, TransitionGuard? guard,
        ConfiguredAction<TState, TTrigger>? transitionAction, IReadOnlyList<TState> possibleDestinations)
    {
        return new TriggerRegistration<TState, TTrigger>((_, token) => destinationSelector.Invoke(token),
            possibleDestinations, guard, transitionAction);
    }

    private static TriggerRegistration<TState, TTrigger> CreateAsyncDynamicRegistration<TPayload>(
        Func<TPayload, CancellationToken, Task<TState>> destinationSelector, TransitionGuard? guard,
        ConfiguredAction<TState, TTrigger>? transitionAction, IReadOnlyList<TState> possibleDestinations)
        where TPayload : notnull
    {
        return new TriggerRegistration<TState, TTrigger>(
            (payload, token) => destinationSelector.Invoke((TPayload)payload!, token), possibleDestinations, guard, transitionAction);
    }

    private static TransitionGuard CreateAsyncGuard(Func<CancellationToken, Task<bool>> guard, string guardDescription)
    {
        return new TransitionGuard((_, token) => guard.Invoke(token), guardDescription, false);
    }

    private static TransitionGuard CreateAsyncGuard<TPayload>(Func<TPayload, CancellationToken, Task<bool>> guard, string guardDescription)
        where TPayload : notnull
    {
        return new TransitionGuard((payload, token) => guard.Invoke((TPayload)payload!, token), guardDescription, true);
    }

    private static ConfiguredAction<TState, TTrigger> CreateAsyncAction(Func<CancellationToken, Task> action, string actionDescription)
    {
        return new ConfiguredAction<TState, TTrigger>((_, token) => action.Invoke(token), actionDescription);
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
            (transition, token) => action.Invoke((TPayload)transition.Payload!, token), actionDescription);
    }

    private static ConfiguredAction<TState, TTrigger> CreateAsyncAction<TPayload>(
        Func<TPayload, Transition<TState, TTrigger>, CancellationToken, Task> action, string actionDescription)
        where TPayload : notnull
    {
        return new ConfiguredAction<TState, TTrigger>(
            (transition, token) => action.Invoke((TPayload)transition.Payload!, transition, token), actionDescription);
    }
}
