// A support ticket's transitions are saved two at a time. The ticket ends itself: entering Closed disposes the
// machine, which completes its streams. That is what delivers the last batch, even though it is only half full.
using System.Reactive.Linq;
using AuditLog;
using RxStateMachine;
using RxStateMachine.Transitions;

const int BatchSize = 2;

var store = new AuditStore();

// Transitions that could not be saved. An application might write them to a file, or try again later.
var unsaved = new List<Transition<TicketState, TicketTrigger>>();

// Disposing a machine twice does nothing, so using is safe although the ticket normally disposes itself.
using var ticket = new StateMachine<TicketState, TicketTrigger>(TicketState.New);

ticket.Configure(TicketState.New).Permit(TicketTrigger.Assign, TicketState.Assigned);
ticket.Configure(TicketState.Assigned).Permit(TicketTrigger.Resolve, TicketState.Resolved);
ticket.Configure(TicketState.Resolved).Permit(TicketTrigger.Close, TicketState.Closed);

// Closed is the end, so entering it disposes the machine. Disposing from an action does not cut the transition
// short: it takes effect when the trigger has finished.
ticket.Configure(TicketState.Closed).OnEntry(() =>
{
    ticket.Dispose();
    Console.WriteLine("Closing the ticket.");
});

// Buffer collects transitions and passes them on in twos. When the stream completes, it passes on whatever is left.
using var auditing = ticket.Transitioned.Buffer(BatchSize).Subscribe(SaveBatch);

// Two transitions fill the first batch, which is saved during the second Fire.
ticket.Fire(TicketTrigger.Assign);
ticket.Fire(TicketTrigger.Resolve);

// The third starts a new batch. It is delivered as the machine is disposed, before this call returns.
var closing = ticket.Fire(TicketTrigger.Close);
Console.WriteLine($"{closing.Trigger} finished normally: {closing.Kind}.");
Console.WriteLine($"{store.Saved.Count} transition(s) saved, {unsaved.Count} kept to save later.");

// The machine is disposed, so it cannot be used again.
var isRefused = false;

try
{
    ticket.Fire(TicketTrigger.Assign);
}
catch (ObjectDisposedException)
{
    isRefused = true;
    Console.WriteLine("The ticket can no longer be used.");
}

// The exit code tells the build whether the sample worked: 0 when no transition was lost and the ticket refused to
// be used afterwards.
return store.Saved.Count == 2 && unsaved is [{ Trigger: TicketTrigger.Close }] && isRefused ? 0 : 1;

// Handles its own failure, and has to: a machine that is being disposed ignores an exception thrown by a subscriber
// that is completing, so without this catch the last batch would disappear without a trace.
void SaveBatch(IList<Transition<TicketState, TicketTrigger>> batch)
{
    try
    {
        store.Save(batch);
        Console.WriteLine($"Saved a batch of {batch.Count}.");
    }
    catch (IOException exception)
    {
        unsaved.AddRange(batch);
        Console.WriteLine($"Could not save a batch of {batch.Count}: {exception.Message}");
    }
}
