using System.Runtime.CompilerServices;
using RxStateMachine.Definitions;
using RxStateMachine.Transitions;
using RxStateMachine.Triggers;

namespace RxStateMachine.Configuration;

/// <summary>
/// The configuration of one state of a <see cref="StateMachine{TState, TTrigger}" />: which triggers the state
/// reacts to, how, and the actions it runs on entry and exit. Obtained from
/// <see cref="StateMachine{TState, TTrigger}.Configure(TState)" />.
/// </summary>
/// <remarks>
/// <para>
/// A trigger has either one unguarded registration, or any number of guarded registrations with an optional
/// fallback. When the trigger is fired, the guards are evaluated one at a time in registration order and the
/// first that passes decides what happens; later guards are not evaluated. When none passes, the fallback
/// applies; without one, the trigger is blocked.
/// </para>
/// <para>
/// When a trigger is permitted, the machine runs, in order: the source's exit actions; the transition action of
/// the registration that applied; the commit, when the current state becomes the destination; the destination's
/// entry actions; and its entry actions for that trigger. Several actions of one kind run in registration
/// order. Every action can take no arguments or receive the <see cref="Transition{TState, TTrigger}" /> in
/// progress.
/// </para>
/// <para>
/// A method whose name ends in <c>Async</c> adds async work, which the machine waits for before its next step. Synchronous and
/// async actions can be mixed. A trigger that needs async work is fired with
/// <see cref="StateMachine{TState, TTrigger}.FireAsync(TTrigger, CancellationToken)" />.
/// </para>
/// <para>
/// Configuration closes at the machine's first call to fire a trigger that passes its argument checks; every
/// configuration method throws <see cref="InvalidOperationException" /> after that, and while the machine's triggers are
/// being evaluated.
/// </para>
/// </remarks>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed partial class StateConfiguration<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    private readonly StateMachine<TState, TTrigger> _machine;
    private readonly Dictionary<TTrigger, TriggerRegistrations<TState, TTrigger>> _registrations = [];

    // Kept beside the dictionary, which does not promise an order.
    private readonly List<TTrigger> _registeredTriggers = [];
    private readonly List<ConfiguredAction<TState, TTrigger>> _entryActions = [];
    private readonly Dictionary<TTrigger, List<ConfiguredAction<TState, TTrigger>>> _entryActionsByTrigger = [];

    // Both kinds of entry action in one registration order, which the two collections above do not keep.
    private readonly List<ActionDefinition<TTrigger>> _entryActionDefinitions = [];
    private readonly List<ConfiguredAction<TState, TTrigger>> _exitActions = [];

    /// <summary>
    /// Gets the state being configured.
    /// </summary>
    internal TState State { get; }

    /// <summary>
    /// Gets the triggers this state has a registration for, in the order each was first registered.
    /// </summary>
    internal IReadOnlyList<TTrigger> RegisteredTriggers => _registeredTriggers;

    /// <summary>
    /// Creates the configuration of a state.
    /// </summary>
    /// <param name="machine">The machine the state belongs to.</param>
    /// <param name="state">The state being configured.</param>
    internal StateConfiguration(StateMachine<TState, TTrigger> machine, TState state)
    {
        _machine = machine;
        State = state;
    }

    // RS0026 objects to several overloads with optional parameters. The guard description has to be optional
    // for [CallerArgumentExpression] to fill it in, and so has the action description; the overloads differ by a
    // required parameter, so a call is never ambiguous. The possible destinations are optional because a machine works
    // without them. A bare null after the guard is ambiguous; it was never a valid description.
#pragma warning disable RS0026

    /// <summary>
    /// Permits a trigger, moving the machine to a fixed destination when it is fired in this state.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" /> or <paramref name="destinationState" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="destinationState" /> is the state being configured.</exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> Permit(TTrigger trigger, TState destinationState)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);

        return AddPermit(trigger, destinationState, null);
    }

    /// <summary>
    /// Permits a trigger, moving the machine to a fixed destination when it is fired in this state and running a
    /// transition action after the source's exit actions and before the commit.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way.</param>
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
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, or <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> Permit(TTrigger trigger, TState destinationState, Action transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);

        return AddPermit(trigger, destinationState, action);
    }

    /// <summary>
    /// Permits a trigger, moving the machine to a fixed destination when it is fired in this state and running a
    /// transition action, which receives the transition in progress, after the source's exit actions and before
    /// the commit.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way.</param>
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
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, or <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> Permit(TTrigger trigger, TState destinationState,
        Action<Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);

        return AddPermit(trigger, destinationState, action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to a fixed state and running a transition
    /// action, which receives the payload, after the source's exit actions and before the commit.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way.</param>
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
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> Permit<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger, TState destinationState,
        Action<TPayload> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);

        return AddPermit(GetDeclaredTrigger(trigger), destinationState, action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to a fixed state and running a transition
    /// action, which receives the payload and the transition in progress, after the source's exit actions and
    /// before the commit.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way.</param>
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
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> Permit<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger, TState destinationState,
        Action<TPayload, Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);

        return AddPermit(GetDeclaredTrigger(trigger), destinationState, action);
    }

    /// <summary>
    /// Permits a trigger when a guard passes, moving the machine to a fixed destination. A trigger can have
    /// several guarded registrations; they are evaluated in the order they were registered.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIf(TTrigger trigger, TState destinationState, Func<bool> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        return AddGuardedPermit(trigger, destinationState, CreateGuard(guard, guardDescription), null);
    }

    /// <summary>
    /// Permits a trigger when a guard passes, moving the machine to a fixed destination and running a transition
    /// action after the source's exit actions and before the commit. A trigger can have several guarded
    /// registrations; they are evaluated in the order they were registered.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIf(TTrigger trigger, TState destinationState, Func<bool> guard,
        Action transitionAction, [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);

        return AddGuardedPermit(trigger, destinationState, CreateGuard(guard, guardDescription), action);
    }

    /// <summary>
    /// Permits a trigger when a guard passes, moving the machine to a fixed destination and running a transition
    /// action, which receives the transition in progress, after the source's exit actions and before the commit.
    /// A trigger can have several guarded registrations; they are evaluated in the order they were registered.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIf(TTrigger trigger, TState destinationState, Func<bool> guard,
        Action<Transition<TState, TTrigger>> transitionAction, [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);

        return AddGuardedPermit(trigger, destinationState, CreateGuard(guard, guardDescription), action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to a fixed state when a guard, given the
    /// payload, passes. The guard takes its place among the trigger's guarded registrations in registration
    /// order.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIf<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger, TState destinationState,
        Func<TPayload, bool> guard, [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        return AddGuardedPermit(GetDeclaredTrigger(trigger), destinationState, CreateGuard(guard, guardDescription), null);
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to a fixed state when a guard, given the
    /// payload, passes, and running a transition action, which receives the payload, after the source's exit
    /// actions and before the commit.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIf<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger, TState destinationState,
        Func<TPayload, bool> guard, Action<TPayload> transitionAction,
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

        return AddGuardedPermit(GetDeclaredTrigger(trigger), destinationState, CreateGuard(guard, guardDescription),
            action);
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to a fixed state when a guard, given the
    /// payload, passes, and running a transition action, which receives the payload and the transition in
    /// progress, after the source's exit actions and before the commit.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitIf<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger, TState destinationState,
        Func<TPayload, bool> guard, Action<TPayload, Transition<TState, TTrigger>> transitionAction,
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

        return AddGuardedPermit(GetDeclaredTrigger(trigger), destinationState, CreateGuard(guard, guardDescription),
            action);
    }

    /// <summary>
    /// Registers the fallback for a trigger: the machine moves to a fixed destination when none of the trigger's
    /// guarded registrations in this state passes. The guards are always evaluated first, whatever order the
    /// registrations were made in.
    /// </summary>
    /// <param name="trigger">The trigger the fallback is for.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" /> or <paramref name="destinationState" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException"><paramref name="destinationState" /> is the state being configured.</exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a fallback or an unguarded registration in this state, or the machine's
    /// configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitOtherwise(TTrigger trigger, TState destinationState)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);

        return AddFallback(trigger, destinationState, null);
    }

    /// <summary>
    /// Registers the fallback for a trigger: the machine moves to a fixed destination when none of the trigger's
    /// guarded registrations in this state passes, running a transition action after the source's exit actions
    /// and before the commit. The guards are always evaluated first, whatever order the registrations were made
    /// in.
    /// </summary>
    /// <param name="trigger">The trigger the fallback is for.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way.</param>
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
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, or <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a fallback or an unguarded registration in this state, or the machine's
    /// configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitOtherwise(TTrigger trigger, TState destinationState, Action transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);

        return AddFallback(trigger, destinationState, action);
    }

    /// <summary>
    /// Registers the fallback for a trigger: the machine moves to a fixed destination when none of the trigger's
    /// guarded registrations in this state passes, running a transition action, which receives the transition in
    /// progress, after the source's exit actions and before the commit. The guards are always evaluated first,
    /// whatever order the registrations were made in.
    /// </summary>
    /// <param name="trigger">The trigger the fallback is for.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way.</param>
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
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, or <paramref name="actionDescription" /> is empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a fallback or an unguarded registration in this state, or the machine's
    /// configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitOtherwise(TTrigger trigger, TState destinationState,
        Action<Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, transitionAction, actionDescription);

        return AddFallback(trigger, destinationState, action);
    }

    /// <summary>
    /// Sets the fallback for a trigger that carries a payload: the machine moves to a fixed state when none
    /// of the trigger's guards passes, running a transition action, which receives the payload, after the
    /// source's exit actions and before the commit.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way.</param>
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
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a fallback or an unguarded registration in this state, or the machine's
    /// configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitOtherwise<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Action<TPayload> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);

        return AddFallback(GetDeclaredTrigger(trigger), destinationState, action);
    }

    /// <summary>
    /// Sets the fallback for a trigger that carries a payload: the machine moves to a fixed state when none
    /// of the trigger's guards passes, running a transition action, which receives the payload and the
    /// transition in progress, after the source's exit actions and before the commit.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="transitionAction">The action to run on the way.</param>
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
    /// <paramref name="transitionAction" /> is an <see langword="async" /> lambda or method, <paramref name="destinationState" /> is
    /// the state being configured, <paramref name="actionDescription" /> is empty or white space, or the machine does not declare
    /// <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a fallback or an unguarded registration in this state, or the machine's
    /// configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitOtherwise<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TState destinationState, Action<TPayload, Transition<TState, TTrigger>> transitionAction,
        [CallerArgumentExpression(nameof(transitionAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);
        ArgumentNullException.ThrowIfNull(transitionAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, transitionAction, actionDescription);

        return AddFallback(GetDeclaredTrigger(trigger), destinationState, action);
    }

    /// <summary>
    /// Permits a trigger to leave this state and enter it again: the state's exit actions run, then its entry
    /// actions, including its entry actions for this trigger. The result's kind is
    /// <see cref="TransitionKind.Reentered" />.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="trigger" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitReentry(TTrigger trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        return AddUnguardedRegistration(trigger, CreateReentryRegistration(null));
    }

    /// <summary>
    /// Permits a trigger to leave this state and enter it again when a guard passes: the state's exit actions
    /// run, then its entry actions, including its entry actions for this trigger. The guard takes its place
    /// among the trigger's guarded registrations in registration order.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitReentryIf(TTrigger trigger, Func<bool> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        var transitionGuard = CreateGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateReentryRegistration(transitionGuard));
    }

    /// <summary>
    /// Permits a trigger that carries a payload to leave this state and enter it again when a guard, given
    /// the payload, passes: the state's exit actions run, then its entry actions, including its entry actions
    /// for this trigger.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> PermitReentryIf<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, bool> guard, [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger),
            CreateReentryRegistration(CreateGuard(guard, guardDescription)));
    }

    /// <summary>
    /// Accepts a trigger without leaving this state: no exit or entry action runs. With no action, the trigger
    /// is accepted and ignored. The result's kind is <see cref="TransitionKind.Internal" />.
    /// </summary>
    /// <param name="trigger">The trigger to accept.</param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="trigger" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransition(TTrigger trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        return AddUnguardedRegistration(trigger, CreateInternalRegistration(null, null));
    }

    /// <summary>
    /// Handles a trigger without leaving this state, running an action and no exit or entry action. The
    /// result's kind is <see cref="TransitionKind.Internal" />.
    /// </summary>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="internalAction">The action to run.</param>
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
    /// <paramref name="internalAction" /> is an <see langword="async" /> lambda or method, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransition(TTrigger trigger, Action internalAction,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, internalAction, actionDescription);

        return AddUnguardedRegistration(trigger, CreateInternalRegistration(null, action));
    }

    /// <summary>
    /// Handles a trigger without leaving this state, running an action, which receives the transition in
    /// progress, and no exit or entry action. The result's kind is <see cref="TransitionKind.Internal" />.
    /// </summary>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="internalAction">The action to run.</param>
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
    /// <paramref name="internalAction" /> is an <see langword="async" /> lambda or method, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransition(TTrigger trigger, Action<Transition<TState, TTrigger>> internalAction,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, internalAction, actionDescription);

        return AddUnguardedRegistration(trigger, CreateInternalRegistration(null, action));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state, running an action, which receives
    /// the payload, and no exit or entry action.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="internalAction">The action to run.</param>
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
    /// <paramref name="internalAction" /> is an <see langword="async" /> lambda or method, <paramref name="actionDescription" /> is
    /// empty or white space, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransition<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Action<TPayload> internalAction,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, internalAction, actionDescription);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger), CreateInternalRegistration(null, action));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state, running an action, which receives
    /// the payload and the transition in progress, and no exit or entry action.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="internalAction">The action to run.</param>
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
    /// <paramref name="internalAction" /> is an <see langword="async" /> lambda or method, <paramref name="actionDescription" /> is
    /// empty or white space, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransition<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Action<TPayload, Transition<TState, TTrigger>> internalAction,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, internalAction, actionDescription);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger), CreateInternalRegistration(null, action));
    }

    /// <summary>
    /// Accepts a trigger without leaving this state when a guard passes: no exit or entry action runs, and the
    /// trigger is accepted and ignored.
    /// </summary>
    /// <param name="trigger">The trigger to accept.</param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIf(TTrigger trigger, Func<bool> guard,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        var transitionGuard = CreateGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateInternalRegistration(transitionGuard, null));
    }

    /// <summary>
    /// Handles a trigger without leaving this state when a guard passes, running an action and no exit or entry
    /// action.
    /// </summary>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIf(TTrigger trigger, Func<bool> guard, Action internalAction,
        [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, internalAction, actionDescription);
        var transitionGuard = CreateGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateInternalRegistration(transitionGuard, action));
    }

    /// <summary>
    /// Handles a trigger without leaving this state when a guard passes, running an action, which receives the
    /// transition in progress, and no exit or entry action.
    /// </summary>
    /// <param name="trigger">The trigger to handle.</param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIf(TTrigger trigger, Func<bool> guard,
        Action<Transition<TState, TTrigger>> internalAction, [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
        [CallerArgumentExpression(nameof(internalAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentNullException.ThrowIfNull(internalAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, internalAction, actionDescription);
        var transitionGuard = CreateGuard(guard, guardDescription);

        return AddGuardedRegistration(trigger, CreateInternalRegistration(transitionGuard, action));
    }

    /// <summary>
    /// Accepts a trigger that carries a payload without leaving this state when a guard, given the payload,
    /// passes: no exit or entry action runs, and the trigger is accepted and ignored.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIf<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, bool> guard, [CallerArgumentExpression(nameof(guard))] string? guardDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(guard);
        ArgumentException.ThrowIfNullOrWhiteSpace(guardDescription);

        return AddGuardedRegistration(GetDeclaredTrigger(trigger), CreateInternalRegistration(CreateGuard(guard, guardDescription), null));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state when a guard, given the payload,
    /// passes, running an action, which receives the payload, and no exit or entry action.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIf<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, bool> guard, Action<TPayload> internalAction,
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
            CreateInternalRegistration(CreateGuard(guard, guardDescription), action));
    }

    /// <summary>
    /// Handles a trigger that carries a payload without leaving this state when a guard, given the payload,
    /// passes, running an action, which receives the payload and the transition in progress, and no exit or
    /// entry action.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="guard">
    /// The condition, given the payload, that must return <see langword="true" /> for this registration to apply.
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
    /// The trigger has an unguarded registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> InternalTransitionIf<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, bool> guard, Action<TPayload, Transition<TState, TTrigger>> internalAction,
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
            CreateInternalRegistration(CreateGuard(guard, guardDescription), action));
    }

    /// <summary>
    /// Permits a trigger, moving the machine to the state a function selects when the trigger is fired. The
    /// function runs after the guards and before any action, so every action receives the selected state. When
    /// it selects this state, the machine re-enters it, as <see cref="PermitReentry(TTrigger)" /> does.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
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
    public StateConfiguration<TState, TTrigger> PermitDynamic(TTrigger trigger, Func<TState> destinationSelector,
        IEnumerable<TState>? possibleDestinations = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);

        var destinations = CopyPossibleDestinations(trigger, possibleDestinations);

        return AddUnguardedRegistration(trigger,
            CreateDynamicRegistration(destinationSelector, null, null, destinations));
    }

    /// <summary>
    /// Permits a trigger, moving the machine to the state a function selects when the trigger is fired and
    /// running a transition action after the source's exit actions and before the commit.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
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
    public StateConfiguration<TState, TTrigger> PermitDynamic(TTrigger trigger, Func<TState> destinationSelector, Action transitionAction,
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
            CreateDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger, moving the machine to the state a function selects when the trigger is fired and
    /// running a transition action, which receives the transition in progress, after the source's exit actions
    /// and before the commit.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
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
    public StateConfiguration<TState, TTrigger> PermitDynamic(TTrigger trigger, Func<TState> destinationSelector,
        Action<Transition<TState, TTrigger>> transitionAction,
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
            CreateDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to the state a function selects from the
    /// payload when the trigger is fired. When it selects this state, the machine re-enters it.
    /// </summary>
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
    public StateConfiguration<TState, TTrigger> PermitDynamic<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector,
        IEnumerable<TState>? possibleDestinations = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationSelector);

        var destinations = CopyPossibleDestinations(trigger.Trigger, possibleDestinations);

        return AddUnguardedRegistration(GetDeclaredTrigger(trigger),
            CreateDynamicRegistration(destinationSelector, null, null, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to the state a function selects from the
    /// payload and running a transition action, which receives the payload, after the source's exit actions
    /// and before the commit.
    /// </summary>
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
    public StateConfiguration<TState, TTrigger> PermitDynamic<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Action<TPayload> transitionAction,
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
            CreateDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload, moving the machine to the state a function selects from the
    /// payload and running a transition action, which receives the payload and the transition in progress,
    /// after the source's exit actions and before the commit.
    /// </summary>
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
    public StateConfiguration<TState, TTrigger> PermitDynamic<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Action<TPayload, Transition<TState, TTrigger>> transitionAction,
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
            CreateDynamicRegistration(destinationSelector, null, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when a guard passes, moving the machine to the state a function selects. The function
    /// is called only when the guard passes.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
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
    public StateConfiguration<TState, TTrigger> PermitDynamicIf(TTrigger trigger, Func<TState> destinationSelector, Func<bool> guard,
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
            CreateDynamicRegistration(destinationSelector, transitionGuard, null, destinations));
    }

    /// <summary>
    /// Permits a trigger when a guard passes, moving the machine to the state a function selects and running a
    /// transition action after the source's exit actions and before the commit.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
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
    public StateConfiguration<TState, TTrigger> PermitDynamicIf(TTrigger trigger, Func<TState> destinationSelector, Func<bool> guard,
        Action transitionAction, [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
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
            CreateDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger when a guard passes, moving the machine to the state a function selects and running a
    /// transition action, which receives the transition in progress, after the source's exit actions and before
    /// the commit.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationSelector">
    /// The function that selects the destination, called once per firing and only when this registration
    /// applies. It must not return <see langword="null" />: a null destination throws when the trigger is fired.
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
    public StateConfiguration<TState, TTrigger> PermitDynamicIf(TTrigger trigger, Func<TState> destinationSelector, Func<bool> guard,
        Action<Transition<TState, TTrigger>> transitionAction, [CallerArgumentExpression(nameof(guard))] string? guardDescription = null,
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
            CreateDynamicRegistration(destinationSelector, transitionGuard, action, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a guard, given the payload, passes, moving the machine
    /// to the state a function selects from the payload. The function is called only when the guard passes.
    /// </summary>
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
    public StateConfiguration<TState, TTrigger> PermitDynamicIf<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Func<TPayload, bool> guard,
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
            CreateDynamicRegistration(destinationSelector, CreateGuard(guard, guardDescription), null, destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a guard, given the payload, passes, moving the machine
    /// to the state a function selects from the payload and running a transition action, which receives the
    /// payload, after the source's exit actions and before the commit.
    /// </summary>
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
    public StateConfiguration<TState, TTrigger> PermitDynamicIf<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Func<TPayload, bool> guard, Action<TPayload> transitionAction,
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
            CreateDynamicRegistration(destinationSelector, CreateGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Permits a trigger that carries a payload when a guard, given the payload, passes, moving the machine
    /// to the state a function selects from the payload and running a transition action, which receives the
    /// payload and the transition in progress, after the source's exit actions and before the commit.
    /// </summary>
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
    public StateConfiguration<TState, TTrigger> PermitDynamicIf<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Func<TPayload, TState> destinationSelector, Func<TPayload, bool> guard,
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
            CreateDynamicRegistration(destinationSelector, CreateGuard(guard, guardDescription), action,
                destinations));
    }

    /// <summary>
    /// Adds an action run whenever the machine enters this state, after the commit and before the entry actions
    /// for the trigger that caused the transition. Creating the machine does not run it.
    /// </summary>
    /// <param name="entryAction">The action to run.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entryAction" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="entryAction" /> is an <see langword="async" /> lambda or method, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntry(Action entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(null, entryAction, actionDescription);

        return AddEntryAction(action);
    }

    /// <summary>
    /// Adds an action, which receives the transition in progress, run whenever the machine enters this state,
    /// after the commit and before the entry actions for the trigger that caused the transition. Creating the
    /// machine does not run it.
    /// </summary>
    /// <param name="entryAction">The action to run.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entryAction" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="entryAction" /> is an <see langword="async" /> lambda or method, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntry(Action<Transition<TState, TTrigger>> entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(null, entryAction, actionDescription);

        return AddEntryAction(action);
    }

    /// <summary>
    /// Adds an action run when the machine enters this state because of one trigger, after the state's general
    /// entry actions.
    /// </summary>
    /// <param name="trigger">The trigger the action is for.</param>
    /// <param name="entryAction">The action to run.</param>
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
    /// <paramref name="entryAction" /> is an <see langword="async" /> lambda or method, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntryFrom(TTrigger trigger, Action entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, entryAction, actionDescription);

        return AddEntryActionForTrigger(trigger, action);
    }

    /// <summary>
    /// Adds an action, which receives the transition in progress, run when the machine enters this state because
    /// of one trigger, after the state's general entry actions.
    /// </summary>
    /// <param name="trigger">The trigger the action is for.</param>
    /// <param name="entryAction">The action to run.</param>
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
    /// <paramref name="entryAction" /> is an <see langword="async" /> lambda or method, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntryFrom(TTrigger trigger, Action<Transition<TState, TTrigger>> entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger, entryAction, actionDescription);

        return AddEntryActionForTrigger(trigger, action);
    }

    /// <summary>
    /// Adds an action, which receives the payload, run when the machine enters this state through a
    /// trigger that carries a payload, after the state's general entry actions.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="entryAction">The action to run.</param>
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
    /// <paramref name="entryAction" /> is an <see langword="async" /> lambda or method, <paramref name="actionDescription" /> is empty
    /// or white space, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntryFrom<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Action<TPayload> entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, entryAction, actionDescription);

        return AddEntryActionForTrigger(GetDeclaredTrigger(trigger), action);
    }

    /// <summary>
    /// Adds an action, which receives the payload and the transition in progress, run when the machine enters
    /// this state through a trigger that carries a payload, after the state's general entry actions.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">
    /// The trigger, as the descriptor <see cref="StateMachine{TState, TTrigger}.SetTriggerPayload{TPayload}(TTrigger)" />
    /// returned.
    /// </param>
    /// <param name="entryAction">The action to run.</param>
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
    /// <paramref name="entryAction" /> is an <see langword="async" /> lambda or method, <paramref name="actionDescription" /> is empty
    /// or white space, or the machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnEntryFrom<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        Action<TPayload, Transition<TState, TTrigger>> entryAction,
        [CallerArgumentExpression(nameof(entryAction))] string? actionDescription = null)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(entryAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(trigger.Trigger, entryAction, actionDescription);

        return AddEntryActionForTrigger(GetDeclaredTrigger(trigger), action);
    }

    /// <summary>
    /// Adds an action run whenever the machine leaves this state, before the transition action and the commit.
    /// </summary>
    /// <param name="exitAction">The action to run.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="exitAction" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="exitAction" /> is an <see langword="async" /> lambda or method, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnExit(Action exitAction,
        [CallerArgumentExpression(nameof(exitAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(exitAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(null, exitAction, actionDescription);

        return AddExitAction(action);
    }

    /// <summary>
    /// Adds an action, which receives the transition in progress, run whenever the machine leaves this state,
    /// before the transition action and the commit.
    /// </summary>
    /// <param name="exitAction">The action to run.</param>
    /// <param name="actionDescription">
    /// How the machine's definition describes the action. When omitted, the action's own source text is used, as written
    /// at the call site.
    /// </param>
    /// <returns>This configuration, so calls can be chained.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="exitAction" /> or <paramref name="actionDescription" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="exitAction" /> is an <see langword="async" /> lambda or method, or <paramref name="actionDescription" /> is
    /// empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">The machine's configuration is closed.</exception>
    public StateConfiguration<TState, TTrigger> OnExit(Action<Transition<TState, TTrigger>> exitAction,
        [CallerArgumentExpression(nameof(exitAction))] string? actionDescription = null)
    {
        ArgumentNullException.ThrowIfNull(exitAction);
        ArgumentException.ThrowIfNullOrWhiteSpace(actionDescription);

        var action = CreateAction(null, exitAction, actionDescription);

        return AddExitAction(action);
    }

#pragma warning restore RS0026

    /// <summary>
    /// Finds the registrations for a trigger in this state.
    /// </summary>
    /// <param name="trigger">The trigger that was fired.</param>
    /// <returns>The registrations, or <see langword="null" /> when the trigger is not registered in this state.</returns>
    internal TriggerRegistrations<TState, TTrigger>? FindRegistrationsOrDefault(TTrigger trigger)
    {
        return _registrations.GetValueOrDefault(trigger);
    }

    /// <summary>
    /// Describes what is configured for this state.
    /// </summary>
    /// <returns>A snapshot that later configuration does not change.</returns>
    internal StateDefinition<TState, TTrigger> CreateDefinition()
    {
        return new StateDefinition<TState, TTrigger>(State, [.. _registeredTriggers.SelectMany(CreateTransitionDefinitions)],
            [.. _entryActionDefinitions], [.. _exitActions.Select(exitAction => CreateActionDefinition(exitAction, []))]);
    }

    /// <summary>
    /// Runs this state's exit actions in registration order. An exception propagates and skips the rest.
    /// </summary>
    /// <param name="transition">The transition in progress.</param>
    /// <param name="cancellationToken">The firing's cancellation token, checked before each action.</param>
    /// <remarks>An async action has no synchronous form to run: the caller refuses the trigger before it gets here.</remarks>
    internal void RunExitActions(Transition<TState, TTrigger> transition, CancellationToken cancellationToken)
    {
        foreach (var exitAction in _exitActions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            exitAction.Action?.Invoke(transition);
        }
    }

    /// <summary>
    /// Runs this state's entry actions, then its entry actions for the transition's trigger, each in registration
    /// order. An exception propagates and skips the rest.
    /// </summary>
    /// <param name="transition">The transition in progress.</param>
    /// <remarks>An async action has no synchronous form to run: the caller refuses the trigger before it gets here.</remarks>
    internal void RunEntryActions(Transition<TState, TTrigger> transition)
    {
        foreach (var entryAction in _entryActions)
        {
            entryAction.Action?.Invoke(transition);
        }

        if (_entryActionsByTrigger.TryGetValue(transition.Trigger, out var entryActionsForTrigger))
        {
            foreach (var entryAction in entryActionsForTrigger)
            {
                entryAction.Action?.Invoke(transition);
            }
        }
    }

    private IEnumerable<TransitionDefinition<TState, TTrigger>> CreateTransitionDefinitions(TTrigger trigger)
    {
        var registrations = _registrations[trigger];

        foreach (var registration in registrations.GetAllInOrder())
        {
            var guard = registration.Guard is null ? null : CreateGuardDefinition(registration.Guard);
            var action = registration.TransitionAction is null ? null : CreateActionDefinition(registration.TransitionAction, []);
            var isFallback = ReferenceEquals(registration, registrations.Fallback);

            yield return new TransitionDefinition<TState, TTrigger>(trigger, registration.Kind, [.. registration.Destinations],
                registration.IsDynamic, guard, action, isFallback);
        }
    }

    private static GuardDefinition CreateGuardDefinition(TransitionGuard guard)
    {
        return new GuardDefinition(guard.Description, guard.AsyncCondition is not null);
    }

    private static ActionDefinition<TTrigger> CreateActionDefinition(ConfiguredAction<TState, TTrigger> action,
        IReadOnlyList<TTrigger> triggers)
    {
        return new ActionDefinition<TTrigger>(action.Description, action.AsyncAction is not null, triggers);
    }

    private StateConfiguration<TState, TTrigger> AddPermit(TTrigger trigger, TState destinationState,
        ConfiguredAction<TState, TTrigger>? transitionAction)
    {
        _machine.ThrowIfCannotConfigure(State);
        ThrowIfDestinationIsSource(trigger, destinationState);

        var registration = CreateMoveRegistration(destinationState, null, transitionAction);

        return AddUnguardedRegistration(trigger, registration);
    }

    private StateConfiguration<TState, TTrigger> AddGuardedPermit(TTrigger trigger, TState destinationState,
        TransitionGuard transitionGuard, ConfiguredAction<TState, TTrigger>? transitionAction)
    {
        _machine.ThrowIfCannotConfigure(State);
        ThrowIfDestinationIsSource(trigger, destinationState);

        var registration = CreateMoveRegistration(destinationState, transitionGuard, transitionAction);

        return AddGuardedRegistration(trigger, registration);
    }

    private StateConfiguration<TState, TTrigger> AddUnguardedRegistration(TTrigger trigger,
        TriggerRegistration<TState, TTrigger> registration)
    {
        _machine.ThrowIfCannotConfigure(State);

        if (_registrations.ContainsKey(trigger))
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' already has a registration in state '{State}', so it cannot have an unguarded one as well. " +
                "Give each registration a guard, and use PermitOtherwise for the one that applies when no guard passes.");
        }

        GetOrAddRegistrations(trigger).Add(registration);
        _machine.RecordNames(trigger, registration.Destinations);

        return this;
    }

    private StateConfiguration<TState, TTrigger> AddGuardedRegistration(TTrigger trigger,
        TriggerRegistration<TState, TTrigger> registration)
    {
        _machine.ThrowIfCannotConfigure(State);

        if (FindRegistrationsOrDefault(trigger) is { HasUnguardedRegistration: true })
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' has an unguarded registration in state '{State}', so it cannot have a guarded one as well. " +
                "Give that registration a guard, or make it the fallback with PermitOtherwise.");
        }

        if (registration.Guard is { AsyncCondition: not null })
        {
            _machine.RecordAsyncGuard(trigger, State);
        }

        GetOrAddRegistrations(trigger).Add(registration);
        _machine.RecordNames(trigger, registration.Destinations);

        return this;
    }

    private StateConfiguration<TState, TTrigger> AddFallback(TTrigger trigger, TState destinationState,
        ConfiguredAction<TState, TTrigger>? transitionAction)
    {
        _machine.ThrowIfCannotConfigure(State);
        ThrowIfDestinationIsSource(trigger, destinationState);

        var existing = FindRegistrationsOrDefault(trigger);

        if (existing is { Fallback: not null })
        {
            throw new InvalidOperationException($"Trigger '{trigger}' already has a fallback in state '{State}'. Remove one of them.");
        }

        if (existing is { HasUnguardedRegistration: true })
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' has an unguarded registration in state '{State}', so it cannot have a fallback as well. " +
                "Give that registration a guard, or remove the fallback.");
        }

        var fallback = CreateMoveRegistration(destinationState, null, transitionAction);
        GetOrAddRegistrations(trigger).SetFallback(fallback);
        _machine.RecordNames(trigger, fallback.Destinations);

        return this;
    }

    private StateConfiguration<TState, TTrigger> AddEntryAction(ConfiguredAction<TState, TTrigger> entryAction)
    {
        _machine.ThrowIfCannotConfigure(State);

        _entryActions.Add(entryAction);

        if (entryAction.AsyncAction is not null)
        {
            HasAsyncEntryActions = true;
            _hasAsyncEntryActionForEveryTrigger = true;
        }
        _entryActionDefinitions.Add(CreateActionDefinition(entryAction, []));

        return this;
    }

    private StateConfiguration<TState, TTrigger> AddEntryActionForTrigger(TTrigger trigger,
        ConfiguredAction<TState, TTrigger> entryAction)
    {
        _machine.ThrowIfCannotConfigure(State);

        if (!_entryActionsByTrigger.TryGetValue(trigger, out var entryActionsForTrigger))
        {
            entryActionsForTrigger = [];
            _entryActionsByTrigger.Add(trigger, entryActionsForTrigger);
        }

        entryActionsForTrigger.Add(entryAction);
        _entryActionDefinitions.Add(CreateActionDefinition(entryAction, [trigger]));
        _machine.RecordNames(trigger, []);

        if (entryAction.AsyncAction is not null)
        {
            HasAsyncEntryActions = true;
            _triggersWithAsyncEntryActions.Add(trigger);
        }

        return this;
    }

    private StateConfiguration<TState, TTrigger> AddExitAction(ConfiguredAction<TState, TTrigger> exitAction)
    {
        _machine.ThrowIfCannotConfigure(State);

        _exitActions.Add(exitAction);
        HasAsyncExitActions |= exitAction.AsyncAction is not null;

        return this;
    }

    private static TriggerRegistration<TState, TTrigger> CreateMoveRegistration(TState destinationState, TransitionGuard? guard,
        ConfiguredAction<TState, TTrigger>? transitionAction)
    {
        return new TriggerRegistration<TState, TTrigger>((_, _) => destinationState, TransitionDefinitionKind.Move, false,
            [destinationState], guard, transitionAction);
    }

    private TriggerRegistration<TState, TTrigger> CreateReentryRegistration(TransitionGuard? guard)
    {
        return new TriggerRegistration<TState, TTrigger>((source, _) => source, TransitionDefinitionKind.Reentry, false, [State], guard,
            null);
    }

    private TriggerRegistration<TState, TTrigger> CreateInternalRegistration(TransitionGuard? guard,
        ConfiguredAction<TState, TTrigger>? internalAction)
    {
        return new TriggerRegistration<TState, TTrigger>((source, _) => source, TransitionDefinitionKind.Internal, false, [State], guard,
            internalAction);
    }

    private static TriggerRegistration<TState, TTrigger> CreateDynamicRegistration(Func<TState> destinationSelector,
        TransitionGuard? guard, ConfiguredAction<TState, TTrigger>? transitionAction, IReadOnlyList<TState> possibleDestinations)
    {
        return new TriggerRegistration<TState, TTrigger>((_, _) => destinationSelector.Invoke(), TransitionDefinitionKind.Move, true,
            possibleDestinations, guard, transitionAction);
    }

    private static TriggerRegistration<TState, TTrigger> CreateDynamicRegistration<TPayload>(Func<TPayload, TState> destinationSelector,
        TransitionGuard? guard, ConfiguredAction<TState, TTrigger>? transitionAction, IReadOnlyList<TState> possibleDestinations)
        where TPayload : notnull
    {
        return new TriggerRegistration<TState, TTrigger>((_, payload) => destinationSelector.Invoke((TPayload)payload!),
            TransitionDefinitionKind.Move, true, possibleDestinations, guard, transitionAction);
    }

    // The copy keeps a later change to the caller's collection from changing what the machine accepts.
    private List<TState> CopyPossibleDestinations(TTrigger trigger, IEnumerable<TState>? possibleDestinations)
    {
        if (possibleDestinations is null)
        {
            return [];
        }

        var destinations = possibleDestinations.Distinct().ToList();

        if (destinations.Count == 0)
        {
            throw new ArgumentException(
                $"Trigger '{trigger}' is registered in state '{State}' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known.",
                nameof(possibleDestinations));
        }

        if (destinations.Any(destination => destination is null))
        {
            throw new ArgumentException(
                $"Trigger '{trigger}' is registered in state '{State}' with null among its possible destinations. " +
                "List only states: a destination function must not return null.",
                nameof(possibleDestinations));
        }

        return destinations;
    }

    private static TransitionGuard CreateGuard(Func<bool> guard, string guardDescription)
    {
        return new TransitionGuard(_ => guard.Invoke(), guardDescription, false);
    }

    // A payload-aware delegate is registered only for a trigger whose declared payload type is TPayload, and such a
    // trigger cannot be fired without a payload of that type, so the cast cannot fail and the payload is never null.
    // A trigger can be evaluated without its payload, and a guard that requires it is then skipped.
    private static TransitionGuard CreateGuard<TPayload>(Func<TPayload, bool> guard, string guardDescription)
        where TPayload : notnull
    {
        return new TransitionGuard(payload => guard.Invoke((TPayload)payload!), guardDescription, true);
    }

    // The last two parameters are filled in by the compiler, with the caller's parameter and its method.
    private ConfiguredAction<TState, TTrigger> CreateAction(object? trigger, Action action, string actionDescription,
        [CallerArgumentExpression(nameof(action))] string parameterName = "", [CallerMemberName] string methodName = "")
    {
        ThrowIfAsync(trigger, action, actionDescription, parameterName, methodName);

        return new ConfiguredAction<TState, TTrigger>(_ => action.Invoke(), actionDescription);
    }

    private ConfiguredAction<TState, TTrigger> CreateAction(object? trigger, Action<Transition<TState, TTrigger>> action,
        string actionDescription, [CallerArgumentExpression(nameof(action))] string parameterName = "",
        [CallerMemberName] string methodName = "")
    {
        ThrowIfAsync(trigger, action, actionDescription, parameterName, methodName);

        return new ConfiguredAction<TState, TTrigger>(action, actionDescription);
    }

    private ConfiguredAction<TState, TTrigger> CreateAction<TPayload>(object? trigger, Action<TPayload> action, string actionDescription,
        [CallerArgumentExpression(nameof(action))] string parameterName = "", [CallerMemberName] string methodName = "")
        where TPayload : notnull
    {
        ThrowIfAsync(trigger, action, actionDescription, parameterName, methodName);

        return new ConfiguredAction<TState, TTrigger>(transition => action.Invoke((TPayload)transition.Payload!), actionDescription);
    }

    private ConfiguredAction<TState, TTrigger> CreateAction<TPayload>(object? trigger, Action<TPayload, Transition<TState, TTrigger>> action,
        string actionDescription, [CallerArgumentExpression(nameof(action))] string parameterName = "",
        [CallerMemberName] string methodName = "")
        where TPayload : notnull
    {
        ThrowIfAsync(trigger, action, actionDescription, parameterName, methodName);

        return new ConfiguredAction<TState, TTrigger>(transition => action.Invoke((TPayload)transition.Payload!, transition),
            actionDescription);
    }

    // An async lambda fits an Action, but the machine could neither wait for it nor see it fail. The compiler marks async lambdas
    // and methods with an attribute. One that only calls an async method and discards its task carries no mark, so it is accepted.
    private void ThrowIfAsync(object? trigger, Delegate action, string actionDescription, string parameterName, string methodName)
    {
        if (!action.GetInvocationList().Any(item => item.Method.IsDefined(typeof(AsyncStateMachineAttribute), false)))
        {
            return;
        }

        var subject = trigger is null ? $"State '{State}'" : $"Trigger '{trigger}' in state '{State}'";

        // An async method takes a synchronous action beside an async guard or destination function.
        var advice = methodName.EndsWith("Async", StringComparison.Ordinal)
            ? $"Give {methodName} an action that returns a task and takes a CancellationToken as its last parameter, so that it is awaited."
            : $"Use {methodName}Async with an action that takes a CancellationToken and returns a task.";

        throw new ArgumentException(
            $"{subject} was given an async action that would not be awaited: '{actionDescription}'. {advice}", parameterName);
    }

    private TTrigger GetDeclaredTrigger<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger)
        where TPayload : notnull
    {
        _machine.ThrowIfPayloadTypeIsNotDeclared(trigger.Trigger, typeof(TPayload), State);

        return trigger.Trigger;
    }

    private TriggerRegistrations<TState, TTrigger> GetOrAddRegistrations(TTrigger trigger)
    {
        if (!_registrations.TryGetValue(trigger, out var registrations))
        {
            registrations = new TriggerRegistrations<TState, TTrigger>();
            _registrations.Add(trigger, registrations);
            _registeredTriggers.Add(trigger);
        }

        return registrations;
    }

    private void ThrowIfDestinationIsSource(TTrigger trigger, TState destinationState)
    {
        if (EqualityComparer<TState>.Default.Equals(destinationState, State))
        {
            throw new ArgumentException(
                $"State '{State}' cannot permit trigger '{trigger}' to itself. " +
                $"To leave and re-enter the state, use Configure({State}).PermitReentry({trigger}).",
                nameof(destinationState));
        }
    }
}
