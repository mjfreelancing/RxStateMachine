namespace RxStateMachine;

/// <summary>
/// Every registration of one state for one trigger, and the one place that decides which of them applies.
/// </summary>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
internal sealed class TriggerRegistrations<TState, TTrigger>
    where TState : notnull
    where TTrigger : notnull
{
    private readonly List<TriggerRegistration<TState, TTrigger>> _registrations = [];
    private readonly List<string> _guardDescriptions = [];

    /// <summary>
    /// Gets the registration that applies when no guarded registration passes, or <see langword="null" />
    /// when there is none.
    /// </summary>
    public TriggerRegistration<TState, TTrigger>? Fallback { get; private set; }

    /// <summary>
    /// Gets whether one of the registrations has no guard.
    /// </summary>
    public bool HasUnguardedRegistration => _registrations.Exists(registration => registration.Guard is null);

    /// <summary>
    /// Adds a registration after those already added; guards are evaluated in this order.
    /// </summary>
    /// <param name="registration">The registration to add.</param>
    public void Add(TriggerRegistration<TState, TTrigger> registration)
    {
        _registrations.Add(registration);

        if (registration.Guard is not null)
        {
            _guardDescriptions.Add(registration.Guard.Description);
        }
    }

    /// <summary>
    /// Sets the registration that applies when no guarded registration passes.
    /// </summary>
    /// <param name="fallback">The fallback registration.</param>
    public void SetFallback(TriggerRegistration<TState, TTrigger> fallback)
    {
        Fallback = fallback;
    }

    /// <summary>
    /// Evaluates the guards one at a time in registration order and finds the first registration that applies:
    /// an unguarded one, the first whose guard passes, or else the fallback. Guards after the one that passes
    /// are not evaluated, and an exception from a guard propagates unchanged.
    /// </summary>
    /// <param name="payload">The trigger's payload, given to each guard, or <see langword="null" /> when it has none.</param>
    /// <param name="failedGuards">
    /// The descriptions of the guards that did not pass, in evaluation order, when no registration applies;
    /// otherwise empty.
    /// </param>
    /// <returns>The registration that applies, or <see langword="null" /> when the trigger is blocked.</returns>
    public TriggerRegistration<TState, TTrigger>? FindApplicableRegistrationOrDefault(object? payload,
        out IReadOnlyList<string> failedGuards)
    {
        foreach (var registration in _registrations)
        {
            if (registration.Guard is null || registration.Guard.Condition.Invoke(payload))
            {
                failedGuards = [];
                return registration;
            }
        }

        if (Fallback is not null)
        {
            failedGuards = [];
            return Fallback;
        }

        // Reaching here means every registration is guarded and every guard was evaluated and failed, so the
        // failed guards are all of them, in registration order. The copy keeps the result independent of this list.
        failedGuards = [.. _guardDescriptions];
        return null;
    }
}
