using System.Diagnostics.CodeAnalysis;
using RxStateMachine.Triggers;

namespace RxStateMachine.Streams;

/// <summary>
/// The hot stream of what a machine would do with each trigger: a new subscriber receives the current list, then each
/// list that differs from the last one it received.
/// </summary>
/// <remarks>
/// Evaluating runs guards, so the machine does it: it subscribes each observer, and evaluates each list only while it
/// holds the machine. That also keeps the notifications to one observer from overlapping.
/// </remarks>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
internal sealed class TriggerEvaluationStream<TTrigger> : IObservable<IReadOnlyList<TriggerEvaluation<TTrigger>>>
    where TTrigger : notnull
{
    // Remembers the last list its observer received, because each subscriber can have started from a different one.
    private sealed class ChangeObserver : IObserver<IReadOnlyList<TriggerEvaluation<TTrigger>>>
    {
        private readonly IObserver<IReadOnlyList<TriggerEvaluation<TTrigger>>> _observer;
        private IReadOnlyList<TriggerEvaluation<TTrigger>>? _lastEvaluations;

        public ChangeObserver(IObserver<IReadOnlyList<TriggerEvaluation<TTrigger>>> observer)
        {
            _observer = observer;
        }

        public void OnNext(IReadOnlyList<TriggerEvaluation<TTrigger>> value)
        {
            if (_lastEvaluations is not null && _lastEvaluations.SequenceEqual(value))
            {
                return;
            }

            _lastEvaluations = value;
            _observer.OnNext(value);
        }

        [ExcludeFromCodeCoverage(Justification = "A machine's streams never call OnError.")]
        public void OnError(Exception error)
        {
            _observer.OnError(error);
        }

        public void OnCompleted()
        {
            _observer.OnCompleted();
        }
    }

    private readonly SubscriptionList<IReadOnlyList<TriggerEvaluation<TTrigger>>> _subscriptions = new();
    private readonly Func<IObserver<IReadOnlyList<TriggerEvaluation<TTrigger>>>, IDisposable> _subscribe;

    /// <summary>
    /// Gets whether anybody is subscribed. While nobody is, no list needs to be evaluated.
    /// </summary>
    internal bool HasSubscribers => _subscriptions.Current.Length > 0;

    /// <summary>
    /// Gets the subscriptions held at this moment.
    /// </summary>
    internal Subscription<IReadOnlyList<TriggerEvaluation<TTrigger>>>[] CurrentSubscriptions => _subscriptions.Current;

    /// <summary>
    /// Creates the stream.
    /// </summary>
    /// <param name="subscribe">
    /// Subscribes an observer while holding the machine: evaluates its first list, and calls <see cref="Add" /> with it.
    /// </param>
    internal TriggerEvaluationStream(Func<IObserver<IReadOnlyList<TriggerEvaluation<TTrigger>>>, IDisposable> subscribe)
    {
        _subscribe = subscribe;
    }

    /// <inheritdoc />
    public IDisposable Subscribe(IObserver<IReadOnlyList<TriggerEvaluation<TTrigger>>> observer)
    {
        ArgumentNullException.ThrowIfNull(observer);

        return _subscribe.Invoke(observer);
    }

    /// <summary>
    /// Adds a subscription for an observer, which is notified of nothing yet.
    /// </summary>
    /// <param name="observer">The observer to notify.</param>
    /// <returns>The subscription, which removes itself when it is disposed.</returns>
    internal Subscription<IReadOnlyList<TriggerEvaluation<TTrigger>>> Add(
        IObserver<IReadOnlyList<TriggerEvaluation<TTrigger>>> observer)
    {
        var changeObserver = new ChangeObserver(observer);

        return _subscriptions.Add(changeObserver);
    }

    /// <summary>
    /// Notifies every subscriber whose last list differs, in the order they subscribed, on the calling thread. An
    /// exception a subscriber throws propagates, and the subscribers after it are not notified.
    /// </summary>
    /// <param name="evaluations">The list to notify the subscribers of.</param>
    internal void Notify(IReadOnlyList<TriggerEvaluation<TTrigger>> evaluations)
    {
        SubscriptionList<IReadOnlyList<TriggerEvaluation<TTrigger>>>.Notify(_subscriptions.Current, evaluations);
    }

    /// <summary>
    /// Completes every subscriber, and accepts no more. Never throws.
    /// </summary>
    internal void Complete()
    {
        SubscriptionList<IReadOnlyList<TriggerEvaluation<TTrigger>>>.Complete(_subscriptions.Close());
    }
}
