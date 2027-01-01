# OrderProgress

An order is packed, shipped and delivered. A progress bar and a log follow it by subscribing to the machine;
the code that fires the triggers does not know they exist.

## Why it exists

It is the smallest useful example of observing a machine, and the getting-started example in the repository's readme is taken
from it. Without the streams, every place that fires a trigger
would also have to update the display and write the log. It demonstrates:

- `States`, which gives a new subscriber the current state and then each change, so the display is right from the
  start;
- `Transitioned`, which says where the order came from, where it went and which trigger moved it;
- that both are notified before `Fire` returns, `Transitioned` first.

## What to look for

It prints:

```text
[#...] Placed
Pack: Placed -> Packed
[##..] Packed
Ship: Packed -> Shipped
[###.] Shipped
Deliver: Shipped -> Delivered
[####] Delivered
```

- **Line 1** is drawn before any trigger is fired, because `States` gives a new subscriber the current state. It has no log
  line, because nothing has moved yet.
- **Lines 2 and 3**, and each pair after them, come from one call to `Fire`. The log line is first, because `Transitioned`
  is notified before `States`.
- **No line comes from the code that fires.** It calls `Fire` three times and prints nothing.

## Run it

From the repository root:

```
dotnet run --project samples/OrderProgress
```

## Read more

- [How the observable surface works](../../docs/explanation/observable-surface.md)
- [All samples](../README.md)
