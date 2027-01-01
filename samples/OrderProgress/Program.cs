// An order prints its own progress. Nothing below reads the order's state or looks at what Fire returns: the
// display and the log subscribe to the machine, and the machine tells them when something happens.
//
// A stream is a value that arrives over time. Subscribing to one gives it a function to call with each value,
// and returns a subscription; disposing the subscription stops the calls.
using OrderProgress;
using RxStateMachine;

// An order moves forward one step at a time. Disposing the machine at the end of the program completes its
// streams, so nobody is left waiting for another value.
using var order = new StateMachine<OrderState, OrderTrigger>(OrderState.Placed);

order.Configure(OrderState.Placed).Permit(OrderTrigger.Pack, OrderState.Packed);
order.Configure(OrderState.Packed).Permit(OrderTrigger.Ship, OrderState.Shipped);
order.Configure(OrderState.Shipped).Permit(OrderTrigger.Deliver, OrderState.Delivered);

// Transitioned gives each move: where from, where to and which trigger. It replays nothing, so this subscriber
// sees only the moves that happen after it subscribes.
using var log = order.Transitioned.Subscribe(transition =>
    Console.WriteLine($"{transition.Trigger}: {transition.Source} -> {transition.Destination}"));

// States gives the current state as soon as you subscribe, then each change. The display therefore shows
// "Placed" at once, without asking the order for its state first.
using var display = order.States.Subscribe(state => ShowProgress(state));

// The states the display was given, kept so that the program can check itself at the end. A second subscriber to
// States receives the same values.
var displayed = new List<OrderState>();
using var checking = order.States.Subscribe(state => displayed.Add(state));

// From here on, the program only fires triggers. Each subscriber is called before Fire returns, on this
// thread: first the log, because Transitioned is notified before States, and then the display.
order.Fire(OrderTrigger.Pack);
order.Fire(OrderTrigger.Ship);
order.Fire(OrderTrigger.Deliver);

// The exit code tells the build whether the sample worked: 0 when every step was displayed, in order.
return displayed.SequenceEqual([OrderState.Placed, OrderState.Packed, OrderState.Shipped, OrderState.Delivered]) ? 0 : 1;

// Draws one mark for each step reached and a dot for each still to come.
void ShowProgress(OrderState state)
{
    var stepCount = Enum.GetValues<OrderState>().Length;
    var stepsReached = (int)state + 1;
    var bar = new string('#', stepsReached).PadRight(stepCount, '.');

    Console.WriteLine($"[{bar}] {state}");
}
