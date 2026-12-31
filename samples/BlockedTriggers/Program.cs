// A garage door is worked by signals from a remote control and a sensor, which arrive as an observable. Some are
// refused: the door is locked, or something is in the way. Nobody called Fire, so nobody receives the blocked
// result; the Blocked stream is where it can be seen.
using System.Reactive.Linq;
using BlockedTriggers;
using RxStateMachine;

var isLocked = false;
var isDoorwayClear = true;

using var door = new StateMachine<DoorState, DoorSignal>(DoorState.Closed);

door.Configure(DoorState.Closed)
    .InternalTransition(DoorSignal.Locked, () => isLocked = true)
    .InternalTransition(DoorSignal.Unlocked, () => isLocked = false)
    .PermitIf(DoorSignal.OpenPressed, DoorState.Open, () => !isLocked, guardDescription: "the door must be unlocked");

door.Configure(DoorState.Open)
    .InternalTransition(DoorSignal.DoorwayBlocked, () => isDoorwayClear = false)
    .InternalTransition(DoorSignal.DoorwayCleared, () => isDoorwayClear = true)
    .PermitIf(DoorSignal.ClosePressed, DoorState.Closed, () => isDoorwayClear, guardDescription: "the doorway must be clear");

using var movements = door.Transitioned.Subscribe(transition => Console.WriteLine($"The door is {transition.Destination}."));

// Each refused trigger, with the state that refused it and the guards that failed. The descriptions are written as
// requirements, so they read as the reason.
using var refusals = door.Blocked.Subscribe(transition =>
    Console.WriteLine($"Refused {transition.Trigger} while {transition.Source}: {string.Join(", ", transition.FailedGuards)}."));

// More subscribers, only so that the program can check itself at the end. A refusal is an expected outcome and not
// a failure, so nothing should arrive on Errors.
var refused = new List<DoorSignal>();
using var checkingRefusals = door.Blocked.Subscribe(transition => refused.Add(transition.Trigger));

var failed = new List<DoorSignal>();
using var checkingFailures = door.Errors.Subscribe(error => failed.Add(error.Trigger));

// The signals. In an application they would come from a radio receiver; an array turned into an observable gives the
// same signals every time, with no waiting.
var signals = new[]
{
    DoorSignal.Locked,
    DoorSignal.OpenPressed,
    DoorSignal.Unlocked,
    DoorSignal.OpenPressed,
    DoorSignal.DoorwayBlocked,
    DoorSignal.ClosePressed,
    DoorSignal.DoorwayCleared,
    DoorSignal.ClosePressed
}.ToObservable();

// Every signal is fired as a trigger, in order. The two refusals do not stop the ones behind them.
using var input = door.FireFrom(signals);

// The exit code tells the build whether the sample worked: 0 when the two presses were refused, nothing failed, and
// the last signal still closed the door.
return refused.SequenceEqual([DoorSignal.OpenPressed, DoorSignal.ClosePressed]) &&
       failed.Count == 0 &&
       door.State == DoorState.Closed
    ? 0
    : 1;
