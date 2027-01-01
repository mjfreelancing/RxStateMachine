using System.Globalization;
using RxStateMachine;
using RxStateMachine.Triggers;

namespace PaymentMessages;

// An invoice for 100 that is settled by one or more payments. Each part of the sample starts with a new one.
internal sealed class Invoice : IDisposable
{
    private const decimal Total = 100m;

    public StateMachine<InvoiceState, InvoiceTrigger> Machine { get; } = new(InvoiceState.Owing);

    // Stands for "ReceivePayment with a PaymentMessage". Connecting a source of messages needs it.
    public TriggerWithPayload<InvoiceTrigger, PaymentMessage> ReceivePayment { get; }

    public decimal Paid { get; private set; }

    public Invoice()
    {
        ReceivePayment = Machine.SetTriggerPayload<PaymentMessage>(InvoiceTrigger.ReceivePayment);

        Machine.Configure(InvoiceState.Owing)
            // A part payment is added up, and the invoice is still owing. The guard reads the amount first, so a
            // message whose amount is not a number throws here, before anything has changed.
            .InternalTransitionIf(ReceivePayment, message => Paid + ReadAmount(message) < Total, AddPayment,
                "an amount must still be owing")
            // Otherwise this payment covers the rest.
            .PermitOtherwise(ReceivePayment, InvoiceState.Settled, AddPayment);
    }

    public void Dispose()
    {
        Machine.Dispose();
    }

    private void AddPayment(PaymentMessage message)
    {
        Paid += ReadAmount(message);
        Console.WriteLine($"  Received {message.Amount}; {Paid} of {Total} is paid.");
    }

    private static decimal ReadAmount(PaymentMessage message)
    {
        return decimal.Parse(message.Amount, CultureInfo.InvariantCulture);
    }
}
