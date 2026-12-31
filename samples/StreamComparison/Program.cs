// Prints, side by side, what Fire returns and what each stream reports for the same trigger. A document is
// published, republished, viewed and refused an archive, which covers a move, a reentry, an internal transition
// and a blocked trigger; then a late subscriber shows which stream replays.
using RxStateMachine;
using StreamComparison;

using var document = new StateMachine<DocumentState, DocumentTrigger>(DocumentState.Draft);

// Publishing moves the document to another state.
document.Configure(DocumentState.Draft).Permit(DocumentTrigger.Publish, DocumentState.Published);

document.Configure(DocumentState.Published)
    // Republishing leaves Published and enters it again: a reentry.
    .PermitReentry(DocumentTrigger.Republish)
    // Viewing is handled without leaving the state: an internal transition, here with nothing to run.
    .InternalTransition(DocumentTrigger.View)
    // The guard always fails, so archiving is always refused: the trigger is blocked.
    .PermitIf(DocumentTrigger.Archive, DocumentState.Archived, () => false, "the document must be old enough to archive");

var rows = new List<ReportRow>();

// The recorder subscribes to every stream. States is the only one that gives it something at once.
using var recorder = new StreamRecorder(document);
rows.Add(recorder.TakeRow("Subscribe", "-"));

// Fire each trigger and collect what the streams reported while it ran. Subscribers are notified before Fire
// returns, so there is nothing to wait for.
foreach (var trigger in new[] { DocumentTrigger.Publish, DocumentTrigger.Republish, DocumentTrigger.View, DocumentTrigger.Archive })
{
    var result = document.Fire(trigger);
    rows.Add(recorder.TakeRow($"Fire {trigger}", result.Kind.ToString()));
}

// A subscriber that arrives now gets the current state, and nothing about the transitions it missed.
using var lateRecorder = new StreamRecorder(document);
rows.Add(lateRecorder.TakeRow("Late subscriber", "-"));

Console.WriteLine($"{"Step",-16} {"Fire returned",-14} {"States",-10} {"Transitioned",-13} {"TransitionCompleted",-20} Errors");

foreach (var row in rows)
{
    Console.WriteLine($"{row.Step,-16} {row.Returned,-14} {row.States,-10} {row.Transitioned,-13} {row.TransitionCompleted,-20} {row.Errors}");
}

// What the table should say. The exit code tells the build whether it does: 0 when every row matches.
ReportRow[] expected =
[
    new("Subscribe", "-", "Draft", "-", "-", "-"),
    new("Fire Publish", "Transitioned", "Published", "Transitioned", "Transitioned", "-"),
    new("Fire Republish", "Reentered", "-", "Reentered", "Reentered", "-"),
    new("Fire View", "Internal", "-", "-", "-", "-"),
    new("Fire Archive", "Blocked", "-", "-", "-", "-"),
    new("Late subscriber", "-", "Published", "-", "-", "-")
];

return rows.SequenceEqual(expected) ? 0 : 1;
