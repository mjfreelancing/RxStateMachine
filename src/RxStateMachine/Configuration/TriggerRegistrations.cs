namespace RxStateMachine.Configuration;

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
    /// Gets whether one of the registrations has a guard.
    /// </summary>
    public bool HasGuards => _guardDescriptions.Count > 0;

    /// <summary>
    /// Gets whether one of the registrations has an async guard.
    /// </summary>
    public bool HasAsyncGuards { get; private set; }

    /// <summary>
    /// Gets whether one of the registrations has an async guard or an async destination function, so that deciding what the trigger
    /// does may have to wait.
    /// </summary>
    public bool DecidesAsync { get; private set; }

    /// <summary>
    /// Lists the registrations in the order they are considered when the trigger is fired, so the fallback is last.
    /// </summary>
    /// <returns>Every registration, the fallback included.</returns>
    public IEnumerable<TriggerRegistration<TState, TTrigger>> GetAllInOrder()
    {
        return Fallback is null ? _registrations : _registrations.Append(Fallback);
    }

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
            HasAsyncGuards |= registration.Guard.AsyncCondition is not null;
        }

        DecidesAsync |= HasAsyncGuards || registration.SelectDestinationAsync is not null;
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
    /// are not evaluated, and an exception from a guard propagates unchanged. Without a payload, a guard that
    /// requires one is skipped. None of the guards may be async.
    /// </summary>
    /// <param name="payload">
    /// The trigger's payload, given to each guard, or <see langword="null" /> when it has none or none was given.
    /// </param>
    /// <param name="cancellationToken">The firing's cancellation token, checked before each guard.</param>
    /// <param name="failedGuards">
    /// The descriptions of the guards that did not pass, in evaluation order, when the trigger is blocked;
    /// otherwise empty.
    /// </param>
    /// <param name="dependsOnPayload">
    /// Whether no registration applies but a guard was skipped, so that the payload would decide. It is never
    /// <see langword="true" /> when a trigger is fired, because a trigger with a payload type is fired with its payload.
    /// </param>
    /// <returns>
    /// The registration that applies, or <see langword="null" /> when the trigger is blocked or depends on its payload.
    /// </returns>
    public TriggerRegistration<TState, TTrigger>? FindApplicableRegistrationOrDefault(object? payload,
        CancellationToken cancellationToken, out IReadOnlyList<string> failedGuards, out bool dependsOnPayload)
    {
        dependsOnPayload = false;

        foreach (var registration in _registrations)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // A payload is never null, so null means that none was given.
            if (payload is null && registration.Guard is { RequiresPayload: true })
            {
                dependsOnPayload = true;
                continue;
            }

            if (registration.Guard is null || registration.Guard.Condition?.Invoke(payload) is true)
            {
                failedGuards = [];
                dependsOnPayload = false;
                return registration;
            }
        }

        (failedGuards, dependsOnPayload) = ConcludeWithoutAPassingGuard(dependsOnPayload);
        return Fallback;
    }

    /// <summary>
    /// Finds the registration that applies, by the rules of <see cref="FindApplicableRegistrationOrDefault" />, where some of the
    /// guards are async. Each guard finishes before the next one starts.
    /// </summary>
    /// <param name="trigger">The trigger being fired or evaluated.</param>
    /// <param name="source">The machine's state.</param>
    /// <param name="payload">
    /// The trigger's payload, given to each guard, or <see langword="null" /> when it has none or none was given.
    /// </param>
    /// <param name="cancellationToken">
    /// The cancellation token of the firing or the query, checked before each guard and given to async ones.
    /// </param>
    /// <returns>
    /// What <see cref="FindApplicableRegistrationOrDefault" /> returns, together with its two <see langword="out" /> values.
    /// </returns>
    /// <exception cref="InvalidOperationException">An async guard returned <see langword="null" />.</exception>
    public async ValueTask<(TriggerRegistration<TState, TTrigger>? Registration, IReadOnlyList<string> FailedGuards,
        bool DependsOnPayload)> FindApplicableRegistrationOrDefaultAsync(TTrigger trigger, TState source, object? payload,
            CancellationToken cancellationToken)
    {
        var isGuardSkipped = false;

        foreach (var registration in _registrations)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // A payload is never null, so null means that none was given.
            if (payload is null && registration.Guard is { RequiresPayload: true })
            {
                isGuardSkipped = true;
                continue;
            }

            if (registration.Guard is null ||
                await PassesAsync(registration.Guard, trigger, source, payload, cancellationToken).ConfigureAwait(false))
            {
                return (registration, [], false);
            }
        }

        var (failedGuards, dependsOnPayload) = ConcludeWithoutAPassingGuard(isGuardSkipped);

        return (Fallback, failedGuards, dependsOnPayload);
    }

    // The fallback applies if there is one. Without it, a guard that was skipped means that the payload would decide, and
    // otherwise the trigger is blocked.
    private (IReadOnlyList<string> FailedGuards, bool DependsOnPayload) ConcludeWithoutAPassingGuard(bool isGuardSkipped)
    {
        return (Fallback, isGuardSkipped) switch
        {
            (not null, _) => ([], false),
            (null, true) => ([], true),
            (null, false) => (CopyGuardDescriptions(), false)
        };
    }

    private static ValueTask<bool> PassesAsync(TransitionGuard guard, TTrigger trigger, TState source, object? payload,
        CancellationToken cancellationToken)
    {
        if (guard.AsyncCondition is null)
        {
            return ValueTask.FromResult(guard.Condition?.Invoke(payload) is true);
        }

        var task = guard.AsyncCondition.Invoke(payload, cancellationToken) ??
            throw new InvalidOperationException(
                $"Trigger '{trigger}' failed in state '{source}': the async guard '{guard.Description}' returned null instead of a task. " +
                "Return the task to wait for, or Task.FromResult when there is none.");

        return new ValueTask<bool>(task);
    }

    // Used when every registration is guarded and every guard was evaluated and failed, so the failed guards are all of them,
    // in registration order. The copy keeps the result independent of this list.
    private IReadOnlyList<string> CopyGuardDescriptions()
    {
        return [.. _guardDescriptions];
    }
}
