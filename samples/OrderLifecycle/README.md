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

It prints:

```text
Blocked: the order must have at least one item
The order is locked with 1 item(s).
A payment of 10 was declined.
Received 25; the order is paid.
Shipped after Ship.
The order is Shipped.
```

- **Line 1** is an ordinary result, not an exception. The order has no items, so the guard fails, and its description is the
  reason that is printed. The order is still a draft.
- **Line 2:** with an item added, the same trigger works. Leaving `Draft` runs its exit action.
- **Lines 3 and 4** come from the same trigger, `Pay`, with different amounts. 10 is less than the total, so no guard passes
  and the fallback applies. 25 covers it, so the guard passes.
- **Line 5** is printed by the entry action of `Shipped`, which receives the transition and so knows the trigger.

## Run it

From the repository root:

```
dotnet run --project samples/OrderLifecycle
```

## Read more

- [How transitions work](../../docs/explanation/transitions.md)
- [How failures surface](../../docs/explanation/error-handling.md#calling-fire), for blocked triggers and other outcomes
- [All samples](../README.md)
