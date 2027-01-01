namespace RxStateMachine.Streams;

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
    private bool _isClosed;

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
    /// Completes each subscription in turn. Never throws.
    /// </summary>
    /// <param name="subscriptions">The subscriptions to complete.</param>
    internal static void Complete(Subscription<TValue>[] subscriptions)
    {
        foreach (var subscription in subscriptions)
        {
            subscription.Complete();
        }
    }

    /// <summary>
    /// Adds a subscription for an observer.
    /// </summary>
    /// <param name="observer">The observer to notify.</param>
    /// <returns>The subscription, which removes itself when it is disposed.</returns>
    /// <exception cref="ObjectDisposedException">The stream has completed, because its machine is disposed.</exception>
    internal Subscription<TValue> Add(IObserver<TValue> observer)
    {
        var subscription = new Subscription<TValue>(this, observer);

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_isClosed, typeof(StateMachine<,>));

            _subscriptions = [.. _subscriptions, subscription];
        }

        return subscription;
    }

    /// <summary>
    /// Empties the list, and accepts no more. Closing and completing are separate steps, so that a stream can close
    /// under its own lock and complete the observers outside it.
    /// </summary>
    /// <returns>The subscriptions still to be completed.</returns>
    internal Subscription<TValue>[] Close()
    {
        lock (_gate)
        {
            var subscriptions = _subscriptions;
            _isClosed = true;
            _subscriptions = [];

            return subscriptions;
        }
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
