namespace RxStateMachine.Collections;

/// <summary>
/// Distinct values in the order each was first added.
/// </summary>
/// <typeparam name="TValue">The type of the values.</typeparam>
internal sealed class OrderedSet<TValue>
{
    private readonly HashSet<TValue> _distinctValues = [];

    // Kept beside the set, which does not promise an order.
    private readonly List<TValue> _values = [];

    /// <summary>
    /// Gets the values in the order each was first added.
    /// </summary>
    public IReadOnlyList<TValue> Values => _values;

    /// <summary>
    /// Adds a value after those already added, unless it is one of them.
    /// </summary>
    /// <param name="value">The value to add.</param>
    public void Add(TValue value)
    {
        if (_distinctValues.Add(value))
        {
            _values.Add(value);
        }
    }
}
