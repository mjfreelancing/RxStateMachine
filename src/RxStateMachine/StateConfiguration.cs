namespace RxStateMachine;

/// <summary>
/// The configuration of one state of a <see cref="StateMachine{TState, TTrigger}" />: which triggers the state
/// reacts to, and how. Obtained from <see cref="StateMachine{TState, TTrigger}.Configure(TState)" />.
/// </summary>
/// <remarks>
/// Configuration closes when the machine's first trigger is fired; every configuration method throws
/// <see cref="InvalidOperationException" /> after that.
/// </remarks>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed class StateConfiguration<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    private readonly StateMachine<TState, TTrigger> _machine;
    private readonly Dictionary<TTrigger, TriggerRegistration<TState>> _registrations = [];

    /// <summary>
    /// Gets the state being configured.
    /// </summary>
    internal TState State { get; }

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
    /// The trigger is already permitted in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> Permit(TTrigger trigger, TState destinationState)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);

        _machine.ThrowIfConfigurationClosed(State);

        if (EqualityComparer<TState>.Default.Equals(destinationState, State))
        {
            throw new ArgumentException(
                $"State '{State}' cannot permit trigger '{trigger}' to itself. " +
                $"To leave and re-enter the state, use Configure({State}).PermitReentry({trigger}).",
                nameof(destinationState));
        }

        if (_registrations.ContainsKey(trigger))
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' is already permitted in state '{State}'. " +
                "Remove one of the registrations, or give each a guard.");
        }

        var registration = new TriggerRegistration<TState>(destinationState);
        _registrations.Add(trigger, registration);

        return this;
    }

    /// <summary>
    /// Finds the registration for a trigger in this state.
    /// </summary>
    /// <param name="trigger">The trigger that was fired.</param>
    /// <returns>The registration, or <see langword="null" /> when the trigger is not registered in this state.</returns>
    internal TriggerRegistration<TState>? FindRegistrationOrDefault(TTrigger trigger)
    {
        return _registrations.GetValueOrDefault(trigger);
    }
}
