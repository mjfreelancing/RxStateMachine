namespace RxStateMachine.Triggers;

/// <summary>
/// The inputs connected to a machine, so that disposing the machine can end them. Safe to use from any thread.
/// </summary>
internal sealed class TriggerInputList
{
    private readonly Lock _gate = new();
    private readonly HashSet<IDisposable> _inputs = [];
    private bool _isEnded;

    /// <summary>
    /// Adds an input.
    /// </summary>
    /// <param name="input">The input, which removes itself when it ends.</param>
    /// <exception cref="ObjectDisposedException">The machine is disposed.</exception>
    internal void Add(IDisposable input)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_isEnded, typeof(StateMachine<,>));

            _inputs.Add(input);
        }
    }

    /// <summary>
    /// Removes an input that has ended.
    /// </summary>
    /// <param name="input">The input to remove.</param>
    internal void Remove(IDisposable input)
    {
        lock (_gate)
        {
            _inputs.Remove(input);
        }
    }

    /// <summary>
    /// Ends every input, and accepts no more. Never throws.
    /// </summary>
    internal void EndAll()
    {
        IDisposable[] inputs;

        lock (_gate)
        {
            _isEnded = true;
            inputs = [.. _inputs];
        }

        foreach (var input in inputs)
        {
            try
            {
                input.Dispose();
            }
            catch (Exception)
            {
                // Ignored, because disposing a machine never throws: the input takes nothing more, whatever its source
                // threw while it was unsubscribed, and the remaining inputs still have to end.
            }
        }
    }
}
