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
