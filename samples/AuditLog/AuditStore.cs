using RxStateMachine.Transitions;

namespace AuditLog;

// Stands in for a database that has room for one batch and then fails, so that every run shows a failed save.
internal sealed class AuditStore
{
    private readonly List<Transition<TicketState, TicketTrigger>> _saved = [];

    public IReadOnlyList<Transition<TicketState, TicketTrigger>> Saved => _saved;

    public void Save(IList<Transition<TicketState, TicketTrigger>> batch)
    {
        if (_saved.Count > 0)
        {
            throw new IOException("The audit store is not available.");
        }

        _saved.AddRange(batch);
    }
}
