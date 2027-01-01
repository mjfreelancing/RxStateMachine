namespace RxStateMachine.Streams;

/// <summary>
/// A hot stream of failures that replays nothing, and tells its caller when nobody is subscribed. Failures on
/// several threads are notified one at a time.
/// </summary>
/// <typeparam name="TError">The type of the failures.</typeparam>
internal sealed class ErrorStream<TError> : IObservable<TError>
{
    private readonly Lock _gate = new();
    private readonly SubscriptionList<TError> _subscriptions = new();

    /// <inheritdoc />
    public IDisposable Subscribe(IObserver<TError> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        return _subscriptions.Add(observer);
    }

    /// <summary>
    /// Notifies every subscriber, in the order they subscribed, on the calling thread. An exception a subscriber
    /// throws propagates, and the subscribers after it are not notified.
    /// </summary>
    /// <param name="error">The failure to notify the subscribers of.</param>
    /// <returns><see langword="false" /> when there is no subscriber.</returns>
    internal bool TryNotify(TError error)
    {
        // Triggers can fail on several threads at once, and notifications to one subscriber must not overlap.
        lock (_gate)
        {
            var subscriptions = _subscriptions.Current;
            SubscriptionList<TError>.Notify(subscriptions, error);

            return subscriptions.Length > 0;
        }
    }

    /// <summary>
    /// Completes every subscriber, and accepts no more. Never throws.
    /// </summary>
    internal void Complete()
    {
        Subscription<TError>[] subscriptions;

        // Waits for a failure being notified on another thread, so that completion does not overlap it.
        lock (_gate)
        {
            subscriptions = _subscriptions.Close();
        }

        // Outside the lock, so a subscriber that waits for another thread while it completes cannot block that thread.
        SubscriptionList<TError>.Complete(subscriptions);
    }
}
