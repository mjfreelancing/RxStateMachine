// A lift's display is slow to draw. Subscribed directly, it holds up the lift: Fire does not return until the
// display has finished. Moved to a thread of its own with ObserveOn, it does not. The sample prints the order in
// which things happen, never how long they take.
using System.Reactive.Concurrency;
using System.Reactive.Linq;
using RxStateMachine;
using SlowDisplay;

// The time limit is only there so that a mistake fails the sample instead of leaving it waiting forever.
var limit = TimeSpan.FromSeconds(30);

// What happened, in order.
var events = new List<string>();

using var lift = new StateMachine<LiftState, LiftTrigger>(LiftState.Ground);

lift.Configure(LiftState.Ground).Permit(LiftTrigger.GoUp, LiftState.Upstairs);
lift.Configure(LiftState.Upstairs).Permit(LiftTrigger.GoDown, LiftState.Ground);

Console.WriteLine("Subscribed directly:");

// Subscribers run on the thread that fires, so everything this one does happens inside Fire.
using (lift.Transitioned.Subscribe(_ =>
{
    Log("The display starts drawing.");
    Log("The display finishes drawing.");
}))
{
    lift.Fire(LiftTrigger.GoUp);
    Log("Fire returned.");
}

Console.WriteLine("Behind ObserveOn:");

// A thread for the display, which handles one transition at a time, in order.
using var displayThread = new EventLoopScheduler();

// These signals stand in for slow work. The display cannot finish until it is told that Fire has returned, so the
// order below is the same on every run. If Fire waited for the display, as it did above, neither could go on.
using var started = new ManualResetEventSlim();
using var fireReturned = new ManualResetEventSlim();
using var finished = new ManualResetEventSlim();

using var display = lift.Transitioned.ObserveOn(displayThread).Subscribe(_ =>
{
    Log("The display starts drawing.");
    started.Set();

    fireReturned.Wait(limit);
    Log("The display finishes drawing.");
    finished.Set();
});

lift.Fire(LiftTrigger.GoDown);

// Fire has already returned here. Waiting for the display to start only fixes the order of the lines.
var isStarted = started.Wait(limit);
Log("Fire returned.");
fireReturned.Set();
var isFinished = finished.Wait(limit);

// The exit code tells the build whether the sample worked: 0 when Fire waited for the display the first time and
// returned before it had finished the second time.
string[] expected =
[
    "The display starts drawing.", "The display finishes drawing.", "Fire returned.",
    "The display starts drawing.", "Fire returned.", "The display finishes drawing."
];

return isStarted && isFinished && events.SequenceEqual(expected) ? 0 : 1;

void Log(string text)
{
    events.Add(text);
    Console.WriteLine($"  {text}");
}
