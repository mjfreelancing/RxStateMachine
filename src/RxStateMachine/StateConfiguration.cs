using System.Runtime.CompilerServices;

namespace RxStateMachine;

/// <summary>
/// The configuration of one state of a <see cref="StateMachine{TState, TTrigger}" />: which triggers the state
/// reacts to, and how. Obtained from <see cref="StateMachine{TState, TTrigger}.Configure(TState)" />.
/// </summary>
/// <remarks>
/// <para>
/// A trigger has either one unguarded registration, or any number of guarded registrations with an optional
/// fallback. When the trigger is fired, the guards are evaluated one at a time in registration order and the
/// first that passes decides what happens; later guards are not evaluated. When none passes, the fallback
/// applies; without one, the trigger is blocked.
/// </para>
/// <para>
/// Configuration closes when the machine's first trigger is fired; every configuration method throws
/// <see cref="InvalidOperationException" /> after that.
/// </para>
/// </remarks>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed class StateConfiguration<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    private readonly StateMachine<TState, TTrigger> _machine;
    private readonly Dictionary<TTrigger, TriggerRegistrations<TState>> _registrations = [];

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
    /// The trigger already has a registration in this state, or the machine's configuration is closed.
    /// </exception>
    public StateConfiguration<TState, TTrigger> Permit(TTrigger trigger, TState destinationState)
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(destinationState);

        _machine.ThrowIfConfigurationClosed(State);
        ThrowIfDestinationIsSource(trigger, destinationState);

        if (_registrations.ContainsKey(trigger))
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' already has a registration in state '{State}', so it cannot have an unguarded one as well. " +
                "Give each registration a guard, and use PermitOtherwise for the one that applies when no guard passes.");
        }

        var registration = new TriggerRegistration<TState>(destinationState, null);
        GetOrAddRegistrations(trigger).Add(registration);

        return this;
    }

    /// <summary>
    /// Permits a trigger when a guard passes, moving the machine to a fixed destination. A trigger can have
    /// several guarded registrations; they are evaluated in the order they were registered.
    /// </summary>
    /// <param name="trigger">The trigger to permit.</param>
    /// <param name="destinationState">The state the machine moves to.</param>
    /// <param name="guard">The condition that must return <see langword="true" /> for this registration to apply.</param>
    /// <param name="guardDescription">
    /// How a blocked result describes the guard when it does not pass. When omitted, the guard's own source
    /// text is used, as written at the call site.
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

        _machine.ThrowIfConfigurationClosed(State);
        ThrowIfDestinationIsSource(trigger, destinationState);

        if (FindRegistrationsOrDefault(trigger)?.HasUnguardedRegistration == true)
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' has an unguarded registration in state '{State}', so it cannot have a guarded one as well. " +
                "Give that registration a guard, or make it the fallback with PermitOtherwise.");
        }

        var transitionGuard = new TransitionGuard(guard, guardDescription);
        var registration = new TriggerRegistration<TState>(destinationState, transitionGuard);
        GetOrAddRegistrations(trigger).Add(registration);

        return this;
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

        _machine.ThrowIfConfigurationClosed(State);
        ThrowIfDestinationIsSource(trigger, destinationState);

        var existing = FindRegistrationsOrDefault(trigger);

        if (existing?.Fallback is not null)
        {
            throw new InvalidOperationException($"Trigger '{trigger}' already has a fallback in state '{State}'. Remove one of them.");
        }

        if (existing?.HasUnguardedRegistration == true)
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' has an unguarded registration in state '{State}', so it cannot have a fallback as well. " +
                "Give that registration a guard, or remove the fallback.");
        }

        var fallback = new TriggerRegistration<TState>(destinationState, null);
        GetOrAddRegistrations(trigger).SetFallback(fallback);

        return this;
    }

    /// <summary>
    /// Finds the registrations for a trigger in this state.
    /// </summary>
    /// <param name="trigger">The trigger that was fired.</param>
    /// <returns>The registrations, or <see langword="null" /> when the trigger is not registered in this state.</returns>
    internal TriggerRegistrations<TState>? FindRegistrationsOrDefault(TTrigger trigger)
    {
        return _registrations.GetValueOrDefault(trigger);
    }

    private TriggerRegistrations<TState> GetOrAddRegistrations(TTrigger trigger)
    {
        if (!_registrations.TryGetValue(trigger, out var registrations))
        {
            registrations = new TriggerRegistrations<TState>();
            _registrations.Add(trigger, registrations);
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
