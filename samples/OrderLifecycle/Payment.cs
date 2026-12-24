namespace OrderLifecycle;

// The data the Pay trigger carries (its payload): how much was paid.
internal sealed record Payment(decimal Amount);
