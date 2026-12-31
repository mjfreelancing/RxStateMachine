// An order moves from draft to shipped. It shows permits, a guard with a written description, a blocked
// trigger, the fallback used when no guard passes, entry and exit actions, and a trigger that carries a
// payment as its payload.
//
// A state machine is always in exactly one state (here, an OrderState such as Draft or Paid). It moves to
// another state only when a trigger is fired (an OrderTrigger such as Submit or Pay), and only if the
// current state has been configured to accept that trigger. Everything below is either configuration
// (which triggers each state accepts, and what runs along the way) or firing triggers to see it work.
using OrderLifecycle;
using RxStateMachine;

// The price of the order, and the items in it. Neither belongs to the machine: guards and actions read
// and change ordinary application data like this.
const decimal OrderTotal = 25m;
var items = new List<string>();

// Create the machine. The type arguments are the state and trigger types; the argument is the state it
// starts in. Until a trigger is fired, the order is a Draft.
var order = new StateMachine<OrderState, OrderTrigger>(OrderState.Draft);

// Declare that the Pay trigger carries data: a Payment. The returned value stands for "Pay with a
// Payment"; it is used below to configure and fire Pay, so guards and actions receive the payment typed.
var pay = order.SetTriggerPayload<Payment>(OrderTrigger.Pay);

// Configure(state) starts the rules that apply while the machine is in that state. Each call after it
// adds one rule, so this block reads: "while the order is a Draft...".
order.Configure(OrderState.Draft)
    // ...an exit action runs every time the machine leaves Draft, whichever trigger caused it.
    .OnExit(() => Console.WriteLine($"The order is locked with {items.Count} item(s)."))
    // ...Submit moves the order to Submitted, but only if the guard (the condition) returns true. The text
    // describes the guard; when it fails, the result lists this text so the caller can say why.
    .PermitIf(OrderTrigger.Submit, OrderState.Submitted, () => items.Count > 0, "the order must have at least one item");

// While the order is Submitted, Pay has two possible outcomes. The guards are checked in the order they
// were added, and the first that passes decides where the machine goes.
order.Configure(OrderState.Submitted)
    // A payment that covers the total moves the order to Paid. The guard receives the Payment itself.
    .PermitIf(pay, OrderState.Paid, payment => payment.Amount >= OrderTotal, "the payment must cover the total")
    // The fallback: when no guard for Pay passes, go to PaymentDeclined instead of being blocked. Its action
    // runs during that transition, and also receives the payment.
    .PermitOtherwise(pay, OrderState.PaymentDeclined, payment => Console.WriteLine($"A payment of {payment.Amount} was declined."));

// After a declined payment, the customer can pay again. This state has no fallback, so a second short
// payment would be blocked rather than declined.
order.Configure(OrderState.PaymentDeclined)
    .PermitIf(pay, OrderState.Paid, payment => payment.Amount >= OrderTotal, "the payment must cover the total");

order.Configure(OrderState.Paid)
    // An entry action that runs only when Paid is entered through Pay; it receives the payment that got
    // the order here. (A plain OnEntry would run however the state was entered.)
    .OnEntryFrom(pay, payment => Console.WriteLine($"Received {payment.Amount}; the order is paid."))
    // A permit with no guard: Ship always moves a paid order to Shipped.
    .Permit(OrderTrigger.Ship, OrderState.Shipped);

// An entry action that runs every time Shipped is entered. Each action can receive the transition, which
// says which trigger was fired, the state it came from and the state it went to.
order.Configure(OrderState.Shipped).OnEntry(transition => Console.WriteLine($"Shipped after {transition.Trigger}."));

// The configuration is finished. From here on the program fires triggers; each Fire returns a result
// saying what happened. The first Fire also closes the configuration, so no more rules can be added.

// An empty order cannot be submitted: the trigger is blocked, and the result says which guard failed.
// A blocked trigger is an expected outcome, so it is returned rather than thrown, and nothing runs.
var blocked = order.Fire(OrderTrigger.Submit);
Console.WriteLine($"{blocked.Kind}: {string.Join(", ", blocked.FailedGuards)}");

// With an item in the order, the guard passes: Draft's exit action runs and the order is Submitted.
items.Add("Lamp");
order.Fire(OrderTrigger.Submit);

// The first payment is short, so no guard passes and the fallback applies.
// The order moves to PaymentDeclined, and the fallback's action reports the declined amount.
var shortPayment = new Payment(10m);
order.Fire(pay, shortPayment);

// A payment of the full total passes PaymentDeclined's guard: the order is Paid, and the entry action
// for Pay prints the amount received.
var fullPayment = new Payment(OrderTotal);
order.Fire(pay, fullPayment);

// Ship has no guard, so it always succeeds from Paid. The State property is the machine's current state.
order.Fire(OrderTrigger.Ship);
Console.WriteLine($"The order is {order.State}.");
