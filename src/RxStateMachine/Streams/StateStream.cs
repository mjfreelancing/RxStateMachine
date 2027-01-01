namespace RxStateMachine.Streams;

/// <summary>
/// The hot stream of a machine's state: a new subscriber receives the current state, then each change.
/// </summary>
/// <remarks>
/// Committing a state and notifying it are separate steps, because other notifications are delivered between
/// them. The commit returns the subscribers that still hold the previous state, and only they are notified; an
/// observer that subscribes after the commit has already received the new state.
/// </remarks>
/// <typeparam name="TState">The type of the machine's states.</typeparam>
internal sealed class StateStream<TState> : IObservable<TState>
    where TState : notnull
{
    private readonly Lock _gate = new();
    private readonly SubscriptionList<TState> _subscriptions = new();
    private TState _state;

    /// <summary>
    /// Gets the state most recently committed. Safe to read from any thread.
    /// </summary>
    internal TState Current
    {
        get
        {
            lock (_gate)
            {
                return _state;
            }
        }
    }

    /// <summary>
    /// Creates a stream that starts at a state.
    /// </summary>
    /// <param name="initialState">The state the machine starts in.</param>
    internal StateStream(TState initialState)
    {
        _state = initialState;
    }

    /// <inheritdoc />
    public IDisposable Subscribe(IObserver<TState> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        // The observer receives the current state under the lock, so a commit on another thread waits for it and the
        // next state can neither overtake this one nor be missed.
        lock (_gate)
        {
            var subscription = _subscriptions.Add(observer);

            try
            {
                subscription.Notify(_state);
            }
            catch
            {
                // The caller receives the exception instead of the subscription, so nobody else could end it.
                subscription.Dispose();

                throw;
            }

            return subscription;
        }
    }

    /// <summary>
    /// Makes a state the current one, without notifying it.
    /// </summary>
    /// <param name="state">The machine's new state.</param>
    /// <returns>The subscribers that have not received the state, and are to be notified of it.</returns>
    internal Subscription<TState>[] Commit(TState state)
    {
        lock (_gate)
        {
            _state = state;

            return _subscriptions.Current;
        }
    }

    /// <summary>
    /// Completes every subscriber, and accepts no more. Never throws.
    /// </summary>
    internal void Complete()
    {
        Subscription<TState>[] subscriptions;

        // Waits for a new subscriber on another thread to receive the current state, so that completion does not
        // overlap it.
        lock (_gate)
        {
            subscriptions = _subscriptions.Close();
        }

        // Outside the lock, so a subscriber that waits for another thread while it completes cannot block that thread.
        SubscriptionList<TState>.Complete(subscriptions);
    }
}
