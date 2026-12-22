namespace RxStateMachine;

/// <summary>
/// A state machine: it holds a current state, and moves between states when triggers are fired, as each
/// state's configuration permits.
/// </summary>
/// <remarks>
/// <para>
/// Each state is configured through <see cref="Configure(TState)" />. Configuration closes when the first
/// trigger is fired, after which any configuration call throws <see cref="InvalidOperationException" />.
/// </para>
/// <para>
/// States and triggers are compared with <see cref="EqualityComparer{T}.Default" />, so a state or trigger type
/// needs stable equality: an enum, a string, a number or a record are suitable; a class without its own
/// equality is compared by reference. Mutating a state object the machine holds is unsafe, because the
/// machine may no longer find its configuration.
/// </para>
/// </remarks>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed class StateMachine<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    private readonly Dictionary<TState, StateConfiguration<TState, TTrigger>> _configurations = [];
    private bool _isConfigurationClosed;

    /// <summary>
    /// Gets the current state.
    /// </summary>
    public TState State { get; private set; }

    /// <summary>
    /// Creates a machine in its initial state. Creating it runs no action.
    /// </summary>
    /// <param name="initialState">The state the machine starts in.</param>
    /// <exception cref="ArgumentNullException"><paramref name="initialState" /> is <see langword="null" />.</exception>
    public StateMachine(TState initialState)
    {
        ArgumentNullException.ThrowIfNull(initialState);

        State = initialState;
    }

    /// <summary>
    /// Gets the configuration of a state, creating it the first time the state is configured. Configuring a
    /// state again adds to its existing configuration.
    /// </summary>
    /// <param name="state">The state to configure.</param>
    /// <returns>The state's configuration.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="state" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">The configuration is closed because a trigger has been fired.</exception>
    public StateConfiguration<TState, TTrigger> Configure(TState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        ThrowIfConfigurationClosed(state);

        if (!_configurations.TryGetValue(state, out var configuration))
        {
            configuration = new StateConfiguration<TState, TTrigger>(this, state);
            _configurations.Add(state, configuration);
        }

        return configuration;
    }

    /// <summary>
    /// Fires a trigger in the current state, and returns what happened. The first call closes the
    /// configuration.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The state's guards for the trigger are evaluated first, one at a time in registration order, before
    /// any action runs. When none passes and there is no fallback, the trigger is blocked: the result's kind
    /// is <see cref="TransitionKind.Blocked" />, it lists the guards that did not pass, no action runs and the
    /// state is unchanged. A blocked trigger is returned, not thrown.
    /// </para>
    /// <para>
    /// When the trigger is permitted, the machine runs, in order: the source's exit actions; the transition
    /// action; the commit, when <see cref="State" /> becomes the destination; the destination's entry actions;
    /// and its entry actions for this trigger. Every action receives the same transition this method returns.
    /// </para>
    /// <para>
    /// An exception thrown by a guard or an action propagates unchanged, and the rest of the firing is skipped.
    /// Nothing that already ran is undone. When a guard, an exit action or the transition action throws, the
    /// state is unchanged; when an entry action throws, the machine stays in the destination.
    /// </para>
    /// </remarks>
    /// <param name="trigger">The trigger to fire.</param>
    /// <returns>The transition the trigger caused, or the blocked result.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="trigger" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    /// The current state has no registration for the trigger. The state is unchanged.
    /// </exception>
    public Transition<TState, TTrigger> Fire(TTrigger trigger)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        _isConfigurationClosed = true;

        var source = State;

        if (!_configurations.TryGetValue(source, out var sourceConfiguration) ||
            sourceConfiguration.FindRegistrationsOrDefault(trigger) is not { } registrations)
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' is not handled in state '{source}': the state has no registration for it. " +
                $"Permit it with Configure({source}).Permit({trigger}, destination), or another registration for the trigger.");
        }

        var registration = registrations.FindApplicableRegistrationOrDefault(out var failedGuards);

        if (registration is null)
        {
            return new Transition<TState, TTrigger>(source, source, trigger, TransitionKind.Blocked, null, failedGuards);
        }

        var destination = registration.Destination;
        var transition = new Transition<TState, TTrigger>(source, destination, trigger, TransitionKind.Transitioned, null, failedGuards);

        sourceConfiguration.RunExitActions(transition);
        registration.TransitionAction?.Invoke(transition);

        State = destination;

        if (_configurations.TryGetValue(destination, out var destinationConfiguration))
        {
            destinationConfiguration.RunEntryActions(transition);
        }

        return transition;
    }

    /// <summary>
    /// Throws when the configuration is closed.
    /// </summary>
    /// <param name="state">The state whose configuration was being changed.</param>
    /// <exception cref="InvalidOperationException">The configuration is closed.</exception>
    internal void ThrowIfConfigurationClosed(TState state)
    {
        if (_isConfigurationClosed)
        {
            throw new InvalidOperationException(
                $"State '{state}' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }
    }
}
