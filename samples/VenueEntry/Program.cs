// People enter a venue through several turnstiles at once, each on its own thread, and the venue never lets in
// more than it can hold. A machine handles one trigger at a time and does not wait its turn: a trigger that
// arrives while another thread is firing fails. The turnstiles therefore take turns, by sharing a lock.
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using RxStateMachine;
using VenueEntry;

const int Capacity = 2_500;
const int TurnstileCount = 4;
const int ArrivalsPerTurnstile = 1_000;

// Changed only by the actions below, which run one at a time because the turnstiles take turns.
var admitted = 0;

using var venue = new StateMachine<VenueState, VenueTrigger>(VenueState.Open);

venue.Configure(VenueState.Open)
    // While at least one more person will still fit afterwards, let this one in and stay Open.
    .InternalTransitionIf(VenueTrigger.Enter, () => admitted < Capacity - 1, () => admitted++, "more than one space must be left")
    // Otherwise this person takes the last space.
    .PermitOtherwise(VenueTrigger.Enter, VenueState.Full, () => admitted++);

// Once Full, everyone else is refused. The guard says so on purpose: a blocked trigger is an expected outcome,
// while a trigger the state does not mention at all would be reported on Errors as a failure.
venue.Configure(VenueState.Full).InternalTransitionIf(VenueTrigger.Enter, () => false, "a space must be left");

// An entry that failed, because two turnstiles overlapped, would be counted here. There should be none.
var failures = 0;
using var watching = venue.Errors.Subscribe(_ => Interlocked.Increment(ref failures));

// One lock for every turnstile. Synchronize holds it while an entry is being processed, so an entry from another
// turnstile waits. Calling Synchronize() without an argument would not be enough: each turnstile would then get a
// lock of its own, which stops it from overlapping itself but not the others.
//
// Merging the turnstiles into one source and connecting that also works, because Merge takes turns too:
//     venue.FireFrom(turnstiles.Merge());
var gate = new object();

// Counts down as each turnstile finishes, so the program knows when everyone has arrived.
using var arriving = new CountdownEvent(TurnstileCount);

for (var i = 0; i < TurnstileCount; i++)
{
    // NewThreadScheduler gives each turnstile its own thread, and the arrivals start as soon as it is connected.
    var turnstile = Enumerable.Repeat(VenueTrigger.Enter, ArrivalsPerTurnstile)
        .ToObservable(NewThreadScheduler.Default)
        .Synchronize(gate)
        .Finally(() => arriving.Signal());

    // The result is not kept: a source that completes ends its own input, and disposing the venue ends any other.
    venue.FireFrom(turnstile);
}

// The time limit is only there so that a mistake fails the sample instead of leaving it waiting forever.
var isFinished = arriving.Wait(TimeSpan.FromSeconds(30));

Console.WriteLine($"{TurnstileCount * ArrivalsPerTurnstile} people arrived at {TurnstileCount} turnstiles.");
Console.WriteLine($"{admitted} were admitted, and the venue holds {Capacity}.");
Console.WriteLine($"The venue is {venue.State}, and {failures} entries failed.");

// The exit code tells the build whether the sample worked: 0 when the venue is exactly full and nothing failed.
return isFinished && admitted == Capacity && venue.State == VenueState.Full && failures == 0 ? 0 : 1;
