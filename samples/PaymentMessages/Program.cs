// Payments arrive as messages, and things go wrong in two ways: a message that cannot be read, and a connection
// that drops. The same bad message is sent twice, first with nobody watching for errors and then with somebody;
// after that, a dropped connection is recovered by the source itself.
using System.Reactive.Linq;
using PaymentMessages;

var firstPayment = new PaymentMessage("40");
var badPayment = new PaymentMessage("sixty");
var lastPayment = new PaymentMessage("60");

// Between them, the two good payments settle an invoice. The one in the middle cannot be read.
var messages = new[] { firstPayment, badPayment, lastPayment }.ToObservable();

Console.WriteLine("A bad message, with nobody subscribed to Errors:");
using var unwatched = new Invoice();
var isThrown = false;

try
{
    // Each message is fired as ReceivePayment, with the message as its payload. The failure has nowhere to be
    // reported, so it is thrown back into the source, and that ends the input. This source emits while it is being
    // connected, so the exception comes out of this call; from a live source it would come out wherever that
    // source emits.
    unwatched.Machine.FireFrom(unwatched.ReceivePayment, messages);
}
catch (FormatException)
{
    isThrown = true;
    Console.WriteLine("  The input ended. The payment after the bad one was never processed.");
}

Console.WriteLine($"  The invoice is {unwatched.Machine.State}.");

Console.WriteLine("The same messages, with a subscriber to Errors:");
using var watched = new Invoice();

// The error carries the payload, so the message can be logged or set aside for someone to look at.
using var watching = watched.Machine.Errors.Subscribe(error => Console.WriteLine($"  Set aside: {error.Payload}"));

// The bad message is reported, the input stays connected, and the last payment settles the invoice.
watched.Machine.FireFrom(watched.ReceivePayment, messages);
Console.WriteLine($"  The invoice is {watched.Machine.State}.");

Console.WriteLine("A connection that drops, recovered with Retry:");
using var reconnected = new Invoice();
var connections = 0;

// The first connection delivers one payment and then fails; the second delivers the rest. Defer runs this function
// each time somebody subscribes, which is what makes a second connection possible.
var connection = Observable.Defer(() =>
{
    connections++;
    Console.WriteLine($"  Connection {connections} opened.");

    return connections == 1
        ? Observable.Return(firstPayment).Concat(Observable.Throw<PaymentMessage>(new IOException("The connection dropped.")))
        : Observable.Return(lastPayment);
});

// A source's own error is not reported on Errors: it ends the input and is thrown. Recovering is the source's job,
// so it is done before connecting it. Retry(3) subscribes again when the source fails, three attempts in all.
reconnected.Machine.FireFrom(reconnected.ReceivePayment, connection.Retry(3));
Console.WriteLine($"  The invoice is {reconnected.Machine.State}.");

// The exit code tells the build whether the sample worked: 0 when the first invoice stopped at the bad message and
// the other two were settled.
return isThrown &&
       unwatched is { Paid: 40m, Machine.State: InvoiceState.Owing } &&
       watched is { Paid: 100m, Machine.State: InvoiceState.Settled } &&
       reconnected is { Paid: 100m, Machine.State: InvoiceState.Settled } &&
       connections == 2
    ? 0
    : 1;
