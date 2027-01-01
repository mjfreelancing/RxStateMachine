using RxStateMachine.Configuration;
using RxStateMachine.Definitions;
using RxStateMachine.Transitions;
using RxStateMachine.Triggers;


namespace RxStateMachine;

// The path that FireAsync takes. It repeats the sequence of steps in RunTrigger, and shares with it everything that decides an
// outcome. Fire does not use this path, because what its actions put in an AsyncLocal would then be lost when it returns.
public sealed partial class StateMachine<TState, TTrigger>
{
    // Work that an async firing started can queue a trigger while the firing takes one, so both use the queue under this lock.
    // It is not needed during a synchronous firing, whose queue only its own thread uses.
    private readonly Lock _asyncQueueLock = new();

    // Which async firing the running code belongs to. Each firing creates its own object and stores it here, and the value flows
    // with everything the firing runs or starts, on any thread. A call is from inside the firing in progress when this is the
    // same object as _activeAsyncFiring.
    private readonly AsyncLocal<object?> _currentAsyncFiring = new();

    // Which async firing is in progress, or null when none is accepting triggers. It becomes null just before the firing
    // releases the machine.
    //
    // A flag would not be enough. An action can start work without awaiting it, and that work can still be running when its
    // firing has ended and another has begun. It keeps the value it started with, so with flags it would appear to belong to the
    // new firing, and its triggers would be queued there. Its object is the old firing's, so it does not match and is refused.
    private volatile object? _activeAsyncFiring;

    // RS0026 objects to several overloads with optional parameters. The cancellation token is optional by convention, and
    // the overloads differ by a required parameter, so a call is never ambiguous.
#pragma warning disable RS0026

    /// <summary>
    /// Fires a trigger in the current state, and returns a task that gives what happened. The trigger is processed as
    /// <see cref="Fire(TTrigger)" /> describes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A mistake in the call itself is thrown by the call, before there is a task. Everything else, such as an exception
    /// from a guard or an action, or a trigger the state does not handle, arrives when the task is awaited. The task completes when
    /// the trigger, and every trigger queued behind it, have been processed; it is already complete when the call returns if
    /// nothing had to wait.
    /// </para>
    /// <para>
    /// Called from inside an action or a subscriber, it queues the trigger as <see cref="Fire(TTrigger)" /> does, and its
    /// task is already complete. That holds on whichever thread an action resumes after an <see langword="await" />. A queued
    /// trigger may need async work, whichever method queued it.
    /// </para>
    /// <para>
    /// A token given to such a call covers only the trigger it queues. Cancelling it makes that trigger fail, so the outermost call
    /// throws and the triggers behind it are discarded.
    /// </para>
    /// <para>
    /// The machine is busy until the task completes. Another call to fire or evaluate a trigger from outside the firing throws,
    /// even on the thread that started it. Work that an action started and did not await, such as <see cref="Task.Run(Action)" />,
    /// counts as inside until then: a trigger it fires is queued, or refused while a guard is running.
    /// </para>
    /// </remarks>
    /// <param name="trigger">The trigger to fire.</param>
    /// <param name="cancellationToken">
    /// A token for this call only, which every async guard, destination function and action receives. Cancelling it before the state
    /// changes leaves the state unchanged, even when they ignore it, and discards the queued triggers that have not started. When it
    /// is already cancelled the task is cancelled, nothing runs, no trigger is queued and configuration stays open.
    /// </param>
    /// <returns>
    /// A task that gives the transition the trigger caused, the blocked result, or a result of kind
    /// <see cref="TransitionKind.Queued" /> when the trigger was fired from inside an action or a subscriber.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="trigger" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">
    /// The machine declares a payload type for the trigger, so it must be fired with a payload.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The call was made from a guard or a destination function, another thread is firing or evaluating a trigger on this
    /// machine, or an earlier call to this method has not finished.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when the task is awaited, if the firing was cancelled. <see cref="State" /> says whether the state had changed by then.
    /// </exception>
    public Task<Transition<TState, TTrigger>> FireAsync(TTrigger trigger, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        ThrowIfDisposed();
        ThrowIfPayloadTypeDiffers(trigger, null, "was fired", "Fire it");

        return FireTriggerAsync(trigger, null, cancellationToken);
    }

    /// <summary>
    /// Fires a trigger with its payload in the current state, and returns a task that gives what happened. It is
    /// <see cref="FireAsync(TTrigger, CancellationToken)" /> with a payload, which every payload-aware guard, action and
    /// destination function receives.
    /// </summary>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">The trigger, as the descriptor <see cref="SetTriggerPayload{TPayload}(TTrigger)" /> returned.</param>
    /// <param name="payload">The payload.</param>
    /// <param name="cancellationToken">
    /// A token for this call only, which every async guard, destination function and action receives. Cancelling it before the state
    /// changes leaves the state unchanged, even when they ignore it, and discards the queued triggers that have not started. When it
    /// is already cancelled the task is cancelled, nothing runs, no trigger is queued and configuration stays open.
    /// </param>
    /// <returns>
    /// A task that gives the transition the trigger caused, the blocked result, or a result of kind
    /// <see cref="TransitionKind.Queued" /> when the trigger was fired from inside an action or a subscriber; each carries
    /// the payload.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" /> or <paramref name="payload" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// The machine does not declare <typeparamref name="TPayload" /> as the trigger's payload type.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The call was made from a guard or a destination function, another thread is firing or evaluating a trigger on this
    /// machine, or an earlier call to this method has not finished.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when the task is awaited, if the firing was cancelled. <see cref="State" /> says whether the state had changed by then.
    /// </exception>
    public Task<Transition<TState, TTrigger>> FireAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger, TPayload payload,
        CancellationToken cancellationToken = default)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(payload);

        ThrowIfDisposed();
        ThrowIfPayloadTypeDiffers(trigger.Trigger, typeof(TPayload), "was fired", "Fire it");

        return FireTriggerAsync(trigger.Trigger, payload, cancellationToken);
    }

#pragma warning restore RS0026

    // Not an async method, so that an overlapping call throws here instead of through the task.
    private Task<Transition<TState, TTrigger>> FireTriggerAsync(TTrigger trigger, object? payload, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<Transition<TState, TTrigger>>(cancellationToken);
        }

        if (!TryStartFiring(trigger, payload, isInput: false, isAsync: true, cancellationToken))
        {
            return Task.FromResult(CreateQueuedTransition(trigger, payload));
        }

        return RunFiringAsync(trigger, payload, cancellationToken);
    }

    // The caller has started the firing, and this ends it.
    private async Task<Transition<TState, TTrigger>> RunFiringAsync(TTrigger trigger, object? payload,
        CancellationToken cancellationToken)
    {
        try
        {
            // Set inside an async method, so the caller does not see the value when this returns to it.
            var firing = new object();
            _currentAsyncFiring.Value = firing;
            _activeAsyncFiring = firing;

            var transition = await RunTriggerAsync(trigger, payload, cancellationToken).ConfigureAwait(false);
            await RunQueuedTriggersAsync(cancellationToken).ConfigureAwait(false);

            return transition;
        }
        finally
        {
            EndAsyncFiring();
            ReleaseMachine();
        }
    }

    // Returns false when the firing in progress takes no more triggers.
    private bool TryQueueInAsyncFiring(TTrigger trigger, object? payload, bool isInput, CancellationToken cancellationToken)
    {
        lock (_asyncQueueLock)
        {
            var activeFiring = _activeAsyncFiring;

            if (activeFiring is null)
            {
                return false;
            }

            if (_currentAsyncFiring.Value != activeFiring)
            {
                throw new InvalidOperationException(
                    $"Trigger '{trigger}' cannot be fired: a call to FireAsync on this machine has not finished. " +
                    "Await it before the next call, or fire the trigger from one of its actions, where it is queued.");
            }

            EnqueueUnlessDeciding(trigger, payload, isInput, cancellationToken);

            return true;
        }
    }

    // Returns false when the firing in progress has finished, and throws when the call is from outside it.
    private bool IsInsideAsyncFiring()
    {
        var activeFiring = _activeAsyncFiring;

        if (activeFiring is null)
        {
            return false;
        }

        return _currentAsyncFiring.Value == activeFiring
            ? true
            : throw new InvalidOperationException(
                "Triggers cannot be evaluated: a call to FireAsync on this machine has not finished. Await it before the next call.");
    }

    // Ends the firing when there is nothing left to run. Doing both under the lock means that this firing
    // runs every trigger it accepted: a later one is an ordinary call.
    private bool TryTakeQueuedTrigger(
        out (TTrigger Trigger, object? Payload, bool IsInput, CancellationToken CancellationToken) queued)
    {
        lock (_asyncQueueLock)
        {
            if (!_isDisposeRequested && _queuedTriggers.TryDequeue(out queued))
            {
                return true;
            }

            _activeAsyncFiring = null;
            queued = default;

            return false;
        }
    }

    private void DiscardQueuedTriggers()
    {
        lock (_asyncQueueLock)
        {
            _queuedTriggers.Clear();
        }
    }

    // Needed when the firing failed, because nothing has ended it then.
    private void EndAsyncFiring()
    {
        lock (_asyncQueueLock)
        {
            _activeAsyncFiring = null;
        }
    }

    private async ValueTask RunQueuedTriggersAsync(CancellationToken cancellationToken)
    {
        // A loop, not recursion, for the reason RunQueuedTriggers gives.
        while (TryTakeQueuedTrigger(out var queued))
        {
            // Outside the handling of input failures, because it is the call that was cancelled and not the trigger that failed.
            cancellationToken.ThrowIfCancellationRequested();

            if (queued.IsInput)
            {
                await RunInputTriggerAsync(queued.Trigger, queued.Payload, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await RunTriggerWithItsTokenAsync(queued.Trigger, queued.Payload, queued.CancellationToken, cancellationToken)
                    .ConfigureAwait(false);
            }
        }
    }

    // A trigger fired from inside the firing may have been given a token of its own. Either token then cancels it.
    private async ValueTask RunTriggerWithItsTokenAsync(TTrigger trigger, object? payload, CancellationToken triggerToken,
        CancellationToken firingToken)
    {
        if (!triggerToken.CanBeCanceled || triggerToken == firingToken)
        {
            await RunTriggerAsync(trigger, payload, firingToken).ConfigureAwait(false);

            return;
        }

        // Checked here so that the exception carries the caller's token and not the linked one.
        triggerToken.ThrowIfCancellationRequested();

        if (!firingToken.CanBeCanceled)
        {
            await RunTriggerAsync(trigger, payload, triggerToken).ConfigureAwait(false);

            return;
        }

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(triggerToken, firingToken);

        await RunTriggerAsync(trigger, payload, cts.Token).ConfigureAwait(false);
    }

    private async ValueTask RunInputTriggerAsync(TTrigger trigger, object? payload, CancellationToken cancellationToken)
    {
        try
        {
            await RunTriggerAsync(trigger, payload, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            // Discarded before the failure is reported, so a trigger fired from that notification is kept and runs.
            DiscardQueuedTriggers();

            if (!TryReportFailure(trigger, payload, exception))
            {
                throw;
            }
        }
    }

    private async ValueTask<Transition<TState, TTrigger>> RunTriggerAsync(TTrigger trigger, object? payload,
        CancellationToken cancellationToken)
    {
        var source = State;
        var registrations = GetRegistrations(trigger, source, out var sourceConfiguration);
        var (registration, failedGuards) = registrations.HasAsyncGuards
            ? await FindApplicableRegistrationAsync(registrations, trigger, source, payload, cancellationToken).ConfigureAwait(false)
            : (FindApplicableRegistration(registrations, payload, cancellationToken, out var failedSynchronousGuards, out _),
                failedSynchronousGuards);

        if (registration is null)
        {
            return ReportBlocked(trigger, source, payload, failedGuards);
        }

        // The machine checks the token before each step, because consumer code may ignore it.
        cancellationToken.ThrowIfCancellationRequested();

        if (registration.Kind is TransitionDefinitionKind.Internal)
        {
            var internalTransition = new Transition<TState, TTrigger>(source, source, trigger, TransitionKind.Internal, payload,
                failedGuards);

            await RunTransitionActionAsync(registration, internalTransition, cancellationToken).ConfigureAwait(false);
            NotifyTriggerEvaluations();

            return internalTransition;
        }

        var destination = registration.SelectDestinationAsync is null
            ? SelectDestination(registration, source, payload)
            : await SelectDestinationAsync(registration.SelectDestinationAsync, trigger, source, payload, cancellationToken)
                .ConfigureAwait(false);

        cancellationToken.ThrowIfCancellationRequested();

        var transition = CreateTransition(registration, trigger, source, destination, payload, failedGuards);

        await sourceConfiguration.RunExitActionsAsync(transition, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
        await RunTransitionActionAsync(registration, transition, cancellationToken).ConfigureAwait(false);

        // The last check. Once the state has changed, only an action can stop the rest.
        cancellationToken.ThrowIfCancellationRequested();
        Commit(transition);

        if (_configurations.TryGetValue(destination, out var destinationConfiguration))
        {
            await destinationConfiguration.RunEntryActionsAsync(transition, cancellationToken).ConfigureAwait(false);
        }

        _transitionCompleted.Notify(transition);
        NotifyTriggerEvaluations();

        return transition;
    }

    // The flag stays set while a guard waits, because the guards are still deciding.
    private async ValueTask<(TriggerRegistration<TState, TTrigger>? Registration, IReadOnlyList<string> FailedGuards)>
        FindApplicableRegistrationAsync(TriggerRegistrations<TState, TTrigger> registrations, TTrigger trigger, TState source,
            object? payload, CancellationToken cancellationToken)
    {
        _isDeciding = true;

        try
        {
            return await registrations.FindApplicableRegistrationOrDefaultAsync(trigger, source, payload, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            _isDeciding = false;
        }
    }

    // The flag stays set while the function waits, because it is still deciding.
    private async ValueTask<TState> SelectDestinationAsync(Func<object?, CancellationToken, Task<TState>> selectDestination,
        TTrigger trigger, TState source, object? payload, CancellationToken cancellationToken)
    {
        _isDeciding = true;

        try
        {
            var task = selectDestination.Invoke(payload, cancellationToken) ??
                throw new InvalidOperationException(
                    $"Trigger '{trigger}' failed in state '{source}': the async destination function returned null instead of a task. " +
                    "Return the task to wait for, or Task.FromResult when there is none.");

            return await task.ConfigureAwait(false);
        }
        finally
        {
            _isDeciding = false;
        }
    }

    private static ValueTask RunTransitionActionAsync(TriggerRegistration<TState, TTrigger> registration,
        Transition<TState, TTrigger> transition, CancellationToken cancellationToken)
    {
        return registration.TransitionAction is null
            ? ValueTask.CompletedTask
            : registration.TransitionAction.RunAsync(transition, cancellationToken);
    }
}
