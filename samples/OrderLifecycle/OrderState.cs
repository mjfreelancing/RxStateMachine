namespace OrderLifecycle;

// The states an order can be in. The machine is always in exactly one of them.
internal enum OrderState
{
    Draft,
    Submitted,
    PaymentDeclined,
    Paid,
    Shipped
}
