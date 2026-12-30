namespace RxStateMachine;

/// <summary>
/// The subscriptions to a stream, in the order they were made. Subscribing and unsubscribing are safe from any
/// thread, and never change an array already returned by <see cref="Current" />.
/// </summary>
/// <typeparam name="TValue">The type of the stream's values.</typeparam>
internal sealed class SubscriptionList<TValue>
{
    private readonly Lock _gate = new();

    // Replaced, never modified, so a notification in progress keeps the subscriptions it started with and needs no lock.
    private Subscription<TValue>[] _subscriptions = [];

    /// <summary>
    /// Gets the subscriptions held at this moment.
    /// </summary>
    internal Subscription<TValue>[] Current => Volatile.Read(ref _subscriptions);

    /// <summary>
    /// Notifies each subscription in turn. An exception an observer throws propagates, and the subscriptions
    /// after it are not notified.
    /// </summary>
    /// <param name="subscriptions">The subscriptions to notify.</param>
    /// <param name="value">The value to notify them of.</param>
    internal static void Notify(Subscription<TValue>[] subscriptions, TValue value)
    {
        foreach (var subscription in subscriptions)
        {
            subscription.Notify(value);
        }
    }

    /// <summary>
    /// Adds a subscription for an observer.
    /// </summary>
    /// <param name="observer">The observer to notify.</param>
    /// <returns>The subscription, which removes itself when it is disposed.</returns>
    internal Subscription<TValue> Add(IObserver<TValue> observer)
    {
        var subscription = new Subscription<TValue>(this, observer);

        lock (_gate)
        {
            _subscriptions = [.. _subscriptions, subscription];
        }

        return subscription;
    }

    /// <summary>
    /// Removes a subscription.
    /// </summary>
    /// <param name="subscription">The subscription to remove.</param>
    internal void Remove(Subscription<TValue> subscription)
    {
        lock (_gate)
        {
            _subscriptions = [.. _subscriptions.Where(existing => existing != subscription)];
        }
    }
}
