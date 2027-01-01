using System.Diagnostics.CodeAnalysis;
using RxStateMachine.Configuration;
using RxStateMachine.Definitions;
using RxStateMachine.Streams;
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
    // same object as _activeAsyncCall. An async query made from outside a firing does the same, for its guards.
    private readonly AsyncLocal<object?> _currentAsyncCall = new();

    // Which async firing is in progress, or null when none is accepting triggers. It becomes null just before the firing
    // releases the machine. An async query made from outside a firing takes its place, and does the same.
    //
    // A flag would not be enough. An action can start work without awaiting it, and that work can still be running when its
    // firing has ended and another has begun. It keeps the value it started with, so with flags it would appear to belong to the
    // new firing, and its triggers would be queued there. Its object is the old firing's, so it does not match and is refused.
    private volatile object? _activeAsyncCall;

    // Which query the running guard belongs to. It tells a guard that calls the machine from an action that does so while a query
    // it has not awaited is running.
    private readonly AsyncLocal<object?> _currentQuery = new();

    // The query whose guards are running inside an async firing, or the async query that holds the machine, or null. Work that
    // was not awaited can ask about triggers beside the firing, so this and the two fields below are used under the lock above.
    // It keeps two queries, or a query and the firing's own guards, from running guards at once.
    private volatile object? _evaluatingQuery;

    // How many queries inside the firing have not ended. A subscription to TriggerEvaluations counts until its observer has the
    // first list, and that observer may ask about triggers, so there can be more than one.
    private int _unfinishedQueryCount;

    // Set while the firing waits for those queries to end.
    private TaskCompletionSource? _queriesEnded;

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
    /// machine, or an earlier async firing or query has not finished.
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
    /// machine, or an earlier async firing or query has not finished.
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

    /// <summary>
    /// Says what the machine would do with each trigger the current state has a registration for, as
    /// <see cref="EvaluateTriggers" /> does, and waits for async guards.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A mistake in the call itself is thrown by the call; everything else, such as an exception from a guard, arrives when the
    /// task is awaited. The machine is busy until the task completes: another call to fire or evaluate a trigger, or to configure
    /// the machine, throws.
    /// </para>
    /// <para>
    /// An async action of a firing that <see cref="FireAsync(TTrigger, CancellationToken)" /> started may call this, and must await
    /// it. One query runs at a time. When an action or a subscriber returns while a query is still running, the firing waits for
    /// the query to end and then fails with <see cref="InvalidOperationException" />. During <see cref="Fire(TTrigger)" /> this
    /// answers without waiting, and the call throws when a guard it asks about is async.
    /// </para>
    /// </remarks>
    /// <param name="cancellationToken">
    /// A token that every async guard receives. It is also checked before each guard. When it is already cancelled the task is
    /// cancelled and no guard runs.
    /// </param>
    /// <returns>A task that gives one evaluation for each trigger; empty when the state has no registrations.</returns>
    /// <exception cref="InvalidOperationException">
    /// The call was made from a guard or a destination function, another firing or query on this machine has not finished, or the
    /// call was made during <see cref="Fire(TTrigger)" /> and a guard is async.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    /// <exception cref="OperationCanceledException">Thrown when the task is awaited, if the query was cancelled.</exception>
    public Task<IReadOnlyList<TriggerEvaluation<TTrigger>>> EvaluateTriggersAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<IReadOnlyList<TriggerEvaluation<TTrigger>>>(cancellationToken);
        }

        var isOutermost = TryStartQuery(isAsync: true, out var query);

        // Without a query to record, a synchronous firing holds the machine, and it cannot wait.
        if (query is null && FindCurrentConfigurationOrDefault() is { } configuration)
        {
            foreach (var trigger in configuration.RegisteredTriggers)
            {
                ThrowIfFireWouldHaveToWait(configuration, trigger);
            }
        }

        return RunQueryAsync(isOutermost, query, () => EvaluateAllAsync(cancellationToken));
    }

    /// <summary>
    /// Says what the machine would do with a trigger in its current state, as <see cref="EvaluateTrigger(TTrigger)" /> does, and
    /// waits for async guards.
    /// </summary>
    /// <remarks>
    /// The query runs as <see cref="EvaluateTriggersAsync" /> describes. Guards that need the payload are skipped, as
    /// <see cref="EvaluateTrigger(TTrigger)" /> describes.
    /// </remarks>
    /// <param name="trigger">The trigger to evaluate.</param>
    /// <param name="cancellationToken">
    /// A token that every async guard receives. It is also checked before each guard. When it is already cancelled the task is
    /// cancelled and no guard runs.
    /// </param>
    /// <returns>
    /// A task that gives the evaluation. Its status is <see cref="TriggerStatus.Unhandled" /> when the state does not register the
    /// trigger.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="trigger" /> is <see langword="null" />.</exception>
    /// <exception cref="InvalidOperationException">
    /// The call was made from a guard or a destination function, another firing or query on this machine has not finished, or the
    /// call was made during <see cref="Fire(TTrigger)" /> and one of the trigger's guards is async.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    /// <exception cref="OperationCanceledException">Thrown when the task is awaited, if the query was cancelled.</exception>
    public Task<TriggerEvaluation<TTrigger>> EvaluateTriggerAsync(TTrigger trigger, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(trigger);

        ThrowIfDisposed();

        return EvaluateOneAsync(trigger, null, cancellationToken);
    }

    /// <summary>
    /// Says what the machine would do with a trigger and its payload in its current state, as
    /// <see cref="EvaluateTrigger{TPayload}(TriggerWithPayload{TTrigger, TPayload}, TPayload)" /> does, and waits for async guards.
    /// </summary>
    /// <remarks>
    /// The query runs as <see cref="EvaluateTriggersAsync" /> describes, and the guards that need the payload receive it.
    /// </remarks>
    /// <typeparam name="TPayload">The type of the trigger's payload.</typeparam>
    /// <param name="trigger">The descriptor <see cref="SetTriggerPayload{TPayload}(TTrigger)" /> returned for the trigger.</param>
    /// <param name="payload">The payload to evaluate the trigger with.</param>
    /// <param name="cancellationToken">
    /// A token that every async guard receives. It is also checked before each guard. When it is already cancelled the task is
    /// cancelled and no guard runs.
    /// </param>
    /// <returns>
    /// A task that gives the evaluation. Its status is <see cref="TriggerStatus.Unhandled" /> when the state does not register the
    /// trigger.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="trigger" /> or <paramref name="payload" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="ArgumentException">The trigger has a different payload type on this machine, or none.</exception>
    /// <exception cref="InvalidOperationException">
    /// The call was made from a guard or a destination function, another firing or query on this machine has not finished, or the
    /// call was made during <see cref="Fire(TTrigger)" /> and one of the trigger's guards is async.
    /// </exception>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    /// <exception cref="OperationCanceledException">Thrown when the task is awaited, if the query was cancelled.</exception>
    public Task<TriggerEvaluation<TTrigger>> EvaluateTriggerAsync<TPayload>(TriggerWithPayload<TTrigger, TPayload> trigger,
        TPayload payload, CancellationToken cancellationToken = default)
        where TPayload : notnull
    {
        ArgumentNullException.ThrowIfNull(trigger);
        ArgumentNullException.ThrowIfNull(payload);

        ThrowIfDisposed();
        ThrowIfPayloadTypeDiffers(trigger.Trigger, typeof(TPayload), "was evaluated", "Evaluate it");

        return EvaluateOneAsync(trigger.Trigger, payload, cancellationToken);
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
            _currentAsyncCall.Value = firing;
            _activeAsyncCall = firing;

            var transition = await RunTriggerAsync(trigger, payload, cancellationToken).ConfigureAwait(false);
            await RunQueuedTriggersAsync(cancellationToken).ConfigureAwait(false);

            return transition;
        }
        finally
        {
            await EndAsyncFiringAsync().ConfigureAwait(false);
            ReleaseMachine();
        }
    }

    // Returns false when the firing in progress takes no more triggers.
    private bool TryQueueInAsyncFiring(TTrigger trigger, object? payload, bool isInput, CancellationToken cancellationToken)
    {
        lock (_asyncQueueLock)
        {
            var activeFiring = _activeAsyncCall;

            if (activeFiring is null)
            {
                return false;
            }

            if (_currentAsyncCall.Value != activeFiring)
            {
                // Whoever holds the machine clears the active call under this lock before it releases the machine, so the id
                // still says which kind of call that is.
                throw new InvalidOperationException(Volatile.Read(ref _activeThreadId) == AsyncQueryId
                    ? $"Trigger '{trigger}' cannot be fired: an async query on this machine has not finished. " +
                      "Await it before the next call."
                    : $"Trigger '{trigger}' cannot be fired: a call to FireAsync on this machine has not finished. " +
                      "Await it before the next call, or fire the trigger from one of its actions, where it is queued.");
            }

            EnqueueUnlessDeciding(trigger, payload, isInput, cancellationToken);

            return true;
        }
    }

    // Starts a query inside the async firing in progress. Returns false when that firing, or an async query that held the machine,
    // has finished, and throws when the call is from outside it or from a guard.
    private bool TryStartQueryInAsyncFiring(bool isAsync, [NotNullWhen(true)] out object? query)
    {
        query = null;

        lock (_asyncQueueLock)
        {
            var activeCall = _activeAsyncCall;

            if (activeCall is null)
            {
                return false;
            }

            if (_currentAsyncCall.Value != activeCall)
            {
                throw new InvalidOperationException(Volatile.Read(ref _activeThreadId) == AsyncQueryId
                    ? "Triggers cannot be evaluated: an async query on this machine has not finished. Await it before the next call."
                    : "Triggers cannot be evaluated: a call to FireAsync on this machine has not finished. Await it before the next call.");
            }

            if (_evaluatingQuery is { } evaluating && _currentQuery.Value != evaluating)
            {
                throw new InvalidOperationException(
                    "Triggers cannot be evaluated: another query during this firing has not finished. Await each query before the " +
                    "next one, or call EvaluateTriggersAsync, which asks about every trigger at once.");
            }

            if (_evaluatingQuery is not null || _isDeciding)
            {
                throw CreateQueryWhileDecidingException();
            }

            query = new object();
            _evaluatingQuery = query;
            _unfinishedQueryCount++;
        }

        // An async query sets this itself, because what is set here stays set for the caller.
        if (!isAsync)
        {
            _currentQuery.Value = query;
        }

        return true;
    }

    // The caller holds the machine.
    private object StartOutermostAsyncQuery()
    {
        var query = new object();

        lock (_asyncQueueLock)
        {
            _evaluatingQuery = query;
            _activeAsyncCall = query;
        }

        return query;
    }

    // The guards of the query have finished, although the query may not have.
    private void StopEvaluating(object? query)
    {
        if (query is null)
        {
            return;
        }

        lock (_asyncQueueLock)
        {
            if (_evaluatingQuery == query)
            {
                _evaluatingQuery = null;
            }
        }

        _currentQuery.Value = null;
    }

    private void EndQueryInAsyncCall(bool isOutermost, object query)
    {
        StopEvaluating(query);

        TaskCompletionSource? queriesEnded = null;

        lock (_asyncQueueLock)
        {
            if (isOutermost)
            {
                _activeAsyncCall = null;
            }
            else if (--_unfinishedQueryCount == 0)
            {
                queriesEnded = _queriesEnded;
                _queriesEnded = null;
            }
        }

        queriesEnded?.SetResult();
    }

    // Called by a trigger that is about to be queued.
    private void ThrowIfAQueryIsEvaluating(TTrigger trigger)
    {
        if (_evaluatingQuery is not { } evaluating)
        {
            return;
        }

        throw _currentQuery.Value == evaluating
            ? CreateFireWhileDecidingException(trigger)
            : new InvalidOperationException(
                $"Trigger '{trigger}' cannot be fired while a query is evaluating triggers. Await the query first.");
    }

    /// <summary>
    /// Fails the firing in progress when a query inside it has not ended, after waiting for it to end. Called each time an action
    /// or the subscribers return.
    /// </summary>
    /// <exception cref="InvalidOperationException">A query had not ended.</exception>
    internal ValueTask ThrowIfAQueryIsUnfinishedAsync()
    {
        return FindUnfinishedQueriesOrDefault() is { } queriesEnded ? WaitAndThrowAsync(queriesEnded) : ValueTask.CompletedTask;

        static async ValueTask WaitAndThrowAsync(Task queriesEnded)
        {
            await queriesEnded.ConfigureAwait(false);

            throw new InvalidOperationException(
                "An action or a subscriber returned while a query that it, or work it started, had begun was still running. " +
                "Await the query, or that work, before returning.");
        }
    }

    // Returns a task that completes when every query inside the firing has ended, or null when none is running.
    private Task? FindUnfinishedQueriesOrDefault()
    {
        lock (_asyncQueueLock)
        {
            if (_unfinishedQueryCount == 0)
            {
                return null;
            }

            // The firing must not resume inside the query that ends, before whoever awaits that query.
            _queriesEnded ??= new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            return _queriesEnded.Task;
        }
    }

    // For a firing that has failed already, whose own exception is the one to throw.
    private async ValueTask WaitForUnfinishedQueriesAsync()
    {
        while (FindUnfinishedQueriesOrDefault() is { } queriesEnded)
        {
            await queriesEnded.ConfigureAwait(false);
        }
    }

    // Marks that the firing's guards or destination function are deciding. Work that was not awaited can start a query at any
    // moment, so looking for one and setting the flag are one step: after it, a query is refused.
    private async ValueTask StartDecidingAsync()
    {
        while (!TryStartDeciding())
        {
            await ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);
        }
    }

    private bool TryStartDeciding()
    {
        lock (_asyncQueueLock)
        {
            if (_unfinishedQueryCount > 0)
            {
                return false;
            }

            _isDeciding = true;

            return true;
        }
    }

    // What NotifyTriggerEvaluations does, as a query of the firing's own, so that no other query runs guards beside it.
    private async ValueTask NotifyTriggerEvaluationsAsync()
    {
        if (!_triggerEvaluations.HasSubscribers || _isDisposeRequested)
        {
            return;
        }

        var query = new object();
        Subscription<IReadOnlyList<TriggerEvaluation<TTrigger>>>[]? subscriptions;

        while (!TryStartOwnQuery(query, out subscriptions))
        {
            await ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);
        }

        IReadOnlyList<TriggerEvaluation<TTrigger>> evaluations;

        try
        {
            _currentQuery.Value = query;
            evaluations = EvaluateAll();
        }
        finally
        {
            EndQuery(isOutermost: false, query);
        }

        SubscriptionList<IReadOnlyList<TriggerEvaluation<TTrigger>>>.Notify(subscriptions, evaluations);
    }

    // Takes the subscriptions in the same step. An observer that work subscribes after it is still receiving its first list, and
    // must not receive this one at the same time.
    private bool TryStartOwnQuery(object query,
        [NotNullWhen(true)] out Subscription<IReadOnlyList<TriggerEvaluation<TTrigger>>>[]? subscriptions)
    {
        lock (_asyncQueueLock)
        {
            if (_unfinishedQueryCount > 0)
            {
                subscriptions = null;

                return false;
            }

            _evaluatingQuery = query;
            _unfinishedQueryCount++;
            subscriptions = _triggerEvaluations.CurrentSubscriptions;

            return true;
        }
    }

    // Not an async method, so that a call that is refused throws here instead of through the task.
    private Task<TriggerEvaluation<TTrigger>> EvaluateOneAsync(TTrigger trigger, object? payload, CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled<TriggerEvaluation<TTrigger>>(cancellationToken);
        }

        var isOutermost = TryStartQuery(isAsync: true, out var query);

        // Without a query to record, a synchronous firing holds the machine, and it cannot wait.
        if (query is null && FindCurrentConfigurationOrDefault() is { } configuration)
        {
            ThrowIfFireWouldHaveToWait(configuration, trigger);
        }

        return RunQueryAsync(isOutermost, query,
            () => EvaluateAsync(FindCurrentConfigurationOrDefault(), trigger, payload, cancellationToken));
    }

    private static void ThrowIfFireWouldHaveToWait(StateConfiguration<TState, TTrigger> configuration, TTrigger trigger)
    {
        if (configuration.FindRegistrationsOrDefault(trigger) is { HasAsyncGuards: true })
        {
            throw new InvalidOperationException(
                $"Trigger '{trigger}' cannot be evaluated during Fire in state '{configuration.State}': one of its guards is async, " +
                "and Fire does not wait. Fire the trigger that led here with FireAsync instead.");
        }
    }

    // The caller has started the query, and this ends it.
    private async Task<TResult> RunQueryAsync<TResult>(bool isOutermost, object? query, Func<ValueTask<TResult>> evaluate)
    {
        try
        {
            // Set inside an async method, so the caller does not see the values when this returns to it.
            if (query is not null)
            {
                _currentQuery.Value = query;
            }

            if (isOutermost)
            {
                _currentAsyncCall.Value = query;
            }

            return await evaluate.Invoke().ConfigureAwait(false);
        }
        finally
        {
            EndQuery(isOutermost, query);
        }
    }

    private async ValueTask<IReadOnlyList<TriggerEvaluation<TTrigger>>> EvaluateAllAsync(CancellationToken cancellationToken)
    {
        if (FindCurrentConfigurationOrDefault() is not { } configuration)
        {
            return [];
        }

        var evaluations = new List<TriggerEvaluation<TTrigger>>();

        foreach (var trigger in configuration.RegisteredTriggers)
        {
            evaluations.Add(await EvaluateAsync(configuration, trigger, null, cancellationToken).ConfigureAwait(false));
        }

        return evaluations.AsReadOnly();
    }

    private async ValueTask<TriggerEvaluation<TTrigger>> EvaluateAsync(StateConfiguration<TState, TTrigger>? configuration,
        TTrigger trigger, object? payload, CancellationToken cancellationToken)
    {
        if (configuration?.FindRegistrationsOrDefault(trigger) is not { } registrations)
        {
            return new TriggerEvaluation<TTrigger>(trigger, TriggerStatus.Unhandled, []);
        }

        // During Fire only this branch is reached, and it marks that guards are deciding, as Fire expects. Otherwise the query
        // itself is what marks that.
        if (!registrations.HasAsyncGuards)
        {
            var synchronousRegistration = FindApplicableRegistration(registrations, payload, cancellationToken,
                out var failedSynchronousGuards, out var isPayloadMissing);

            return CreateEvaluation(trigger, synchronousRegistration, failedSynchronousGuards, isPayloadMissing);
        }

        var (registration, failedGuards, dependsOnPayload) = await registrations
            .FindApplicableRegistrationOrDefaultAsync(trigger, configuration.State, payload, cancellationToken).ConfigureAwait(false);

        return CreateEvaluation(trigger, registration, failedGuards, dependsOnPayload);
    }

    // Ends the firing when there is nothing left to run. Doing both under the lock means that this firing
    // runs every trigger it accepted: a later one is an ordinary call. It does not end while a query inside it is running.
    private bool TryTakeQueuedTrigger(
        out (TTrigger Trigger, object? Payload, bool IsInput, CancellationToken CancellationToken) queued)
    {
        lock (_asyncQueueLock)
        {
            if (!_isDisposeRequested && _queuedTriggers.TryDequeue(out queued))
            {
                return true;
            }

            if (_unfinishedQueryCount == 0)
            {
                _activeAsyncCall = null;
            }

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
    private async ValueTask EndAsyncFiringAsync()
    {
        while (!TryEndAsyncFiring())
        {
            await WaitForUnfinishedQueriesAsync().ConfigureAwait(false);
        }
    }

    private bool TryEndAsyncFiring()
    {
        lock (_asyncQueueLock)
        {
            if (_unfinishedQueryCount > 0)
            {
                return false;
            }

            _activeAsyncCall = null;

            return true;
        }
    }

    private async ValueTask RunQueuedTriggersAsync(CancellationToken cancellationToken)
    {
        // A loop, not recursion, for the reason RunQueuedTriggers gives.
        while (_activeAsyncCall is not null)
        {
            await ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);

            if (!TryTakeQueuedTrigger(out var queued))
            {
                continue;
            }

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
            await WaitForUnfinishedQueriesAsync().ConfigureAwait(false);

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

        if (registrations.HasGuards)
        {
            await StartDecidingAsync().ConfigureAwait(false);
        }

        var (registration, failedGuards) = registrations.HasAsyncGuards
            ? await FindApplicableRegistrationAsync(registrations, trigger, source, payload, cancellationToken).ConfigureAwait(false)
            : (FindApplicableRegistration(registrations, payload, cancellationToken, out var failedSynchronousGuards, out _),
                failedSynchronousGuards);

        if (registration is null)
        {
            var blockedTransition = ReportBlocked(trigger, source, payload, failedGuards);
            await ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);

            return blockedTransition;
        }

        // The machine checks the token before each step, because consumer code may ignore it.
        cancellationToken.ThrowIfCancellationRequested();

        if (registration.Kind is TransitionDefinitionKind.Internal)
        {
            var internalTransition = new Transition<TState, TTrigger>(source, source, trigger, TransitionKind.Internal, payload,
                failedGuards);

            await RunTransitionActionAsync(registration, internalTransition, cancellationToken).ConfigureAwait(false);
            await NotifyTriggerEvaluationsAsync().ConfigureAwait(false);
            await ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);

            return internalTransition;
        }

        if (registration.IsDynamic)
        {
            await StartDecidingAsync().ConfigureAwait(false);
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
        await ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);

        if (_configurations.TryGetValue(destination, out var destinationConfiguration))
        {
            await destinationConfiguration.RunEntryActionsAsync(transition, cancellationToken).ConfigureAwait(false);
        }

        _transitionCompleted.Notify(transition);
        await ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);
        await NotifyTriggerEvaluationsAsync().ConfigureAwait(false);
        await ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);

        return transition;
    }

    // The flag, which the caller has set, stays set while a guard waits, because the guards are still deciding.
    private async ValueTask<(TriggerRegistration<TState, TTrigger>? Registration, IReadOnlyList<string> FailedGuards)>
        FindApplicableRegistrationAsync(TriggerRegistrations<TState, TTrigger> registrations, TTrigger trigger, TState source,
            object? payload, CancellationToken cancellationToken)
    {
        try
        {
            // The payload is always there when a trigger that needs one is fired.
            var (registration, failedGuards, _) = await registrations
                .FindApplicableRegistrationOrDefaultAsync(trigger, source, payload, cancellationToken).ConfigureAwait(false);

            return (registration, failedGuards);
        }
        finally
        {
            _isDeciding = false;
        }
    }

    // The flag, which the caller has set, stays set while the function waits, because it is still deciding.
    private async ValueTask<TState> SelectDestinationAsync(Func<object?, CancellationToken, Task<TState>> selectDestination,
        TTrigger trigger, TState source, object? payload, CancellationToken cancellationToken)
    {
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

    private async ValueTask RunTransitionActionAsync(TriggerRegistration<TState, TTrigger> registration,
        Transition<TState, TTrigger> transition, CancellationToken cancellationToken)
    {
        if (registration.TransitionAction is null)
        {
            return;
        }

        await registration.TransitionAction.RunAsync(transition, cancellationToken).ConfigureAwait(false);
        await ThrowIfAQueryIsUnfinishedAsync().ConfigureAwait(false);
    }
}
