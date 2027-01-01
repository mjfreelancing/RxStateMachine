namespace RxStateMachine.Streams;

/// <summary>
/// A hot stream that replays nothing: a subscriber receives only the values notified after it subscribes.
/// </summary>
/// <typeparam name="TValue">The type of the stream's values.</typeparam>
internal sealed class NotificationStream<TValue> : IObservable<TValue>
{
    private readonly SubscriptionList<TValue> _subscriptions = new();

    /// <inheritdoc />
    public IDisposable Subscribe(IObserver<TValue> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        return _subscriptions.Add(observer);
    }

    /// <summary>
    /// Notifies every subscriber, in the order they subscribed, on the calling thread. An exception a subscriber
    /// throws propagates, and the subscribers after it are not notified.
    /// </summary>
    /// <param name="value">The value to notify the subscribers of.</param>
    internal void Notify(TValue value)
    {
        SubscriptionList<TValue>.Notify(_subscriptions.Current, value);
    }

    /// <summary>
    /// Completes every subscriber, and accepts no more. Never throws.
    /// </summary>
    internal void Complete()
    {
        SubscriptionList<TValue>.Complete(_subscriptions.Close());
    }
}
