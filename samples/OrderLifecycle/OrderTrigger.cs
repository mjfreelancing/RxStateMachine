namespace OrderLifecycle;

// The events that can happen to an order. Firing one asks the current state what to do next.
internal enum OrderTrigger
{
    Submit,
    Pay,
    Ship
}
