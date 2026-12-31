# OrderLifecycle

An order goes from draft to shipped. An empty order is refused, a payment that is too small is declined, and a
full payment is accepted.

## Why it exists

It is the place to start: the getting-started example in the repository's readme is taken from it. It
demonstrates:

- states, triggers and the permits that connect them;
- a guard, and how a refused trigger comes back as a result that says which guard failed;
- a fallback, for when no guard passes;
- a trigger that carries data, here a payment;
- actions that run when a state is entered or left.

## What to look for

The first line says `Blocked`, with the reason in words. That is an ordinary result, not an exception. The two
payments use the same trigger and end in different states, because the guard looks at the amount.

## Run it

From the repository root:

```
dotnet run --project samples/OrderLifecycle
```

## Read more

- [How transitions work](../../docs/explanation/transitions.md)
- [How failures surface](../../docs/explanation/error-handling.md#calling-fire), for blocked triggers and other outcomes
- [All samples](../README.md)
