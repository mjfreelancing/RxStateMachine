namespace RxStateMachine.Triggers;

/// <summary>
/// What a machine would do with one trigger in its current state, and why it is blocked.
/// </summary>
/// <remarks>
/// Two evaluations are equal when their trigger, status and failed guards are equal, the guards compared by content
/// and order.
/// </remarks>
/// <typeparam name="TTrigger">The type of the machine's triggers.</typeparam>
public sealed record TriggerEvaluation<TTrigger>
    where TTrigger : notnull
{
    /// <summary>
    /// Gets the trigger that was evaluated.
    /// </summary>
    public TTrigger Trigger { get; }

    /// <summary>
    /// Gets what the machine would do with the trigger.
    /// </summary>
    public TriggerStatus Status { get; }

    /// <summary>
    /// Gets the descriptions of the guards that failed, in the order they were evaluated. The list is empty unless
    /// the status is <see cref="TriggerStatus.Blocked" />.
    /// </summary>
    public IReadOnlyList<string> FailedGuards { get; }

    /// <summary>
    /// Creates an evaluation.
    /// </summary>
    /// <param name="trigger">The trigger that was evaluated.</param>
    /// <param name="status">What the machine would do with the trigger.</param>
    /// <param name="failedGuards">The descriptions of the guards that failed, in evaluation order.</param>
    internal TriggerEvaluation(TTrigger trigger, TriggerStatus status, IReadOnlyList<string> failedGuards)
    {
        Trigger = trigger;
        Status = status;
        FailedGuards = failedGuards;
    }

    // Written out because the generated members would compare the list by reference.

    /// <inheritdoc />
    public bool Equals(TriggerEvaluation<TTrigger>? other)
    {
        return other is not null &&
            EqualityComparer<TTrigger>.Default.Equals(Trigger, other.Trigger) &&
            Status == other.Status &&
            FailedGuards.SequenceEqual(other.FailedGuards);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hashCode = new HashCode();
        hashCode.Add(Trigger);
        hashCode.Add(Status);

        foreach (var failedGuard in FailedGuards)
        {
            hashCode.Add(failedGuard);
        }

        return hashCode.ToHashCode();
    }
}
