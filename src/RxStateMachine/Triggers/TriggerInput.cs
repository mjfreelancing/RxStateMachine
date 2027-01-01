using System.Reactive.Disposables;
using System.Runtime.ExceptionServices;

namespace RxStateMachine.Triggers;

/// <summary>
/// One connection between a source observable and a machine: it fires a trigger for each element, inside the
/// source's own call. Disposing it stops the input, at once and from any thread; an element already being
/// processed finishes.
/// </summary>
/// <typeparam name="TElement">The type of the source's elements.</typeparam>
internal sealed class TriggerInput<TElement> : IObserver<TElement>, IDisposable
{
    private readonly TriggerInputList _inputs;
    private readonly Action<TElement> _fire;

    // Also records whether the input has ended, because a source may keep emitting after it is unsubscribed.
    private readonly SingleAssignmentDisposable _subscription = new();

    /// <summary>
    /// Creates an input that is not yet connected.
    /// </summary>
    /// <param name="inputs">The list that holds the input until it ends.</param>
    /// <param name="fire">Fires the trigger for an element.</param>
    internal TriggerInput(TriggerInputList inputs, Action<TElement> fire)
    {
        _inputs = inputs;
        _fire = fire;
    }

    /// <summary>
    /// Subscribes to the source. An exception it throws propagates, and the input ends.
    /// </summary>
    /// <param name="source">The source to take elements from.</param>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    internal void Connect(IObservable<TElement> source)
    {
        // Added first, because the source may emit a trigger that disposes the machine while it is being subscribed to.
        _inputs.Add(this);

        try
        {
            _subscription.Disposable = source.Subscribe(this);
        }
        catch
        {
            // The caller receives the exception instead of the input, so nobody else could end it.
            Dispose();

            throw;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // Removed first, because unsubscribing runs the source's code, which may throw.
        _inputs.Remove(this);
        _subscription.Dispose();
    }

    /// <inheritdoc />
    public void OnNext(TElement value)
    {
        if (!_subscription.IsDisposed)
        {
            _fire.Invoke(value);
        }
    }

    /// <inheritdoc />
    public void OnError(Exception error)
    {
        if (_subscription.IsDisposed)
        {
            return;
        }

        Dispose();

        // Rethrown rather than dropped, because a source that dies without a trace looks like a stuck machine.
        ExceptionDispatchInfo.Throw(error);
    }

    /// <inheritdoc />
    public void OnCompleted()
    {
        Dispose();
    }
}
