// A connection retries its handshake until it succeeds. It shows a trigger fired from an entry action and
// its Queued result, a dynamic destination that retries by re-entering a state, an explicit reentry, an
// internal transition with an action, and one with no action that ignores a trigger.
//
// A state machine is always in exactly one state (here, a ConnectionState). Firing a trigger (a
// ConnectionTrigger) asks the current state what to do with it: move to another state, leave and re-enter
// the same state, or handle it without leaving at all. This sample shows each of those.
using ConnectionLifecycle;
using RxStateMachine;

// The first handshake fails and the second succeeds; at most three attempts are made.
const int FailedHandshakes = 1;
const int MaxAttempts = 3;

// Counters kept by the application, not the machine; the actions below update them.
var attempts = 0;
var heartbeats = 0;

// The connection starts Disconnected.
var connection = new StateMachine<ConnectionState, ConnectionTrigger>(ConnectionState.Disconnected);

// While Disconnected, the only trigger accepted is Connect, which moves to Connecting. Firing any other
// trigger in this state throws, because nothing is configured to handle it.
connection.Configure(ConnectionState.Disconnected).Permit(ConnectionTrigger.Connect, ConnectionState.Connecting);

// The handshake's outcome is fired from the entry action, so it is queued and runs once this entry ends.
connection.Configure(ConnectionState.Connecting)
    // The entry action runs every time Connecting is entered: on the first attempt, and again on each retry.
    .OnEntry(transition =>
    {
        // Count the attempt and decide how the handshake went.
        attempts++;
        var outcome = attempts > FailedHandshakes ? ConnectionTrigger.HandshakeSucceeded : ConnectionTrigger.HandshakeFailed;

        // A machine finishes one trigger before it starts the next. Firing from inside an action therefore
        // does not run the trigger now: it is queued, and this call returns at once with the kind Queued.
        // The machine runs the queued trigger as soon as this entry action ends.
        var queued = connection.Fire(outcome);

        // transition.Kind says how Connecting was entered: Transitioned from Disconnected the first time,
        // Reentered when a failed handshake brings the machine back here.
        Console.WriteLine($"Attempt {attempts} ({transition.Kind}): {outcome} is {queued.Kind}.");
    })
    // A dynamic destination: instead of a fixed state, a function chooses where HandshakeFailed goes, at the
    // moment it is fired. While attempts remain it chooses Connecting again, which re-enters the state and
    // so runs the entry action above once more (a retry); after that it gives up and disconnects.
    .PermitDynamic(ConnectionTrigger.HandshakeFailed,
        () => attempts < MaxAttempts ? ConnectionState.Connecting : ConnectionState.Disconnected)
    // A successful handshake moves to Connected.
    .Permit(ConnectionTrigger.HandshakeSucceeded, ConnectionState.Connected);

connection.Configure(ConnectionState.Connected)
    // Announce the session each time Connected is entered, saying how it was entered.
    .OnEntry(transition => Console.WriteLine($"Session started ({transition.Kind})."))
    // An internal transition handles a trigger without leaving the state: no exit or entry action runs,
    // only the action given here. Each heartbeat just counts.
    .InternalTransition(ConnectionTrigger.Heartbeat, () => heartbeats++)
    // An internal transition with no action: Ping is accepted (so firing it does not throw) and then
    // ignored. Nothing runs and the state does not change.
    .InternalTransition(ConnectionTrigger.Ping)
    // Reentry: Refresh leaves Connected and enters it again, so its exit and entry actions run. Here that
    // prints "Session started" a second time, as a refreshed session would.
    .PermitReentry(ConnectionTrigger.Refresh)
    // Disconnect is an ordinary move back to Disconnected.
    .Permit(ConnectionTrigger.Disconnect, ConnectionState.Disconnected);

// Connect. This one call runs the whole handshake: Connecting's entry action queues HandshakeFailed, which
// re-enters Connecting; the entry action then queues HandshakeSucceeded, which moves to Connected. All of
// the queued triggers run before this Fire returns.
connection.Fire(ConnectionTrigger.Connect);

// Two heartbeats, handled inside Connected: the counter rises, and the state stays Connected.
connection.Fire(ConnectionTrigger.Heartbeat);
connection.Fire(ConnectionTrigger.Heartbeat);
Console.WriteLine($"{heartbeats} heartbeat(s) while {connection.State}.");

// A ping is accepted and ignored: no action runs and the state does not change.
// The result's kind is Internal, and its destination is the state the machine is still in.
var ping = connection.Fire(ConnectionTrigger.Ping);
Console.WriteLine($"Ping: {ping.Kind}, still {ping.Destination}.");

// Refresh re-enters Connected, so "Session started (Reentered)." is printed; then disconnect.
connection.Fire(ConnectionTrigger.Refresh);
connection.Fire(ConnectionTrigger.Disconnect);
Console.WriteLine($"The connection is {connection.State}.");
