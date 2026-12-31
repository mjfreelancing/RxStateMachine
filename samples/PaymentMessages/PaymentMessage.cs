namespace PaymentMessages;

// A payment as it arrives from outside: the amount is still text, and may not be a number.
internal sealed record PaymentMessage(string Amount);
