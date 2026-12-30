namespace RxStateMachine;

/// <summary>
/// One observer's subscription to a stream. Disposing it stops the notifications to that observer, at once and
/// from any thread; disposing it again does nothing.
/// </summary>
/// <typeparam name="TValue">The type of the stream's values.</typeparam>
internal sealed class Subscription<TValue> : IDisposable
{
    private readonly SubscriptionList<TValue> _subscriptions;
    private IObserver<TValue>? _observer;

    /// <summary>
    /// Creates a subscription for an observer.
    /// </summary>
    /// <param name="subscriptions">The list that holds the subscription until it is disposed.</param>
    /// <param name="observer">The observer to notify.</param>
    internal Subscription(SubscriptionList<TValue> subscriptions, IObserver<TValue> observer)
    {
        _subscriptions = subscriptions;
        _observer = observer;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _observer, null) is not null)
        {
            _subscriptions.Remove(this);
        }
    }

    /// <summary>
    /// Notifies the observer, unless the subscription is disposed. An exception the observer throws propagates,
    /// and the observer stays subscribed.
    /// </summary>
    /// <param name="value">The value to notify the observer of.</param>
    internal void Notify(TValue value)
    {
        Volatile.Read(ref _observer)?.OnNext(value);
    }
}
