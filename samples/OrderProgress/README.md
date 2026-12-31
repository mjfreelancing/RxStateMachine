# OrderProgress

An order is packed, shipped and delivered. A progress bar and a log follow it by subscribing to the machine;
the code that fires the triggers does not know they exist.

## Why it exists

It is the smallest useful example of observing a machine. Without the streams, every place that fires a trigger
would also have to update the display and write the log. It demonstrates:

- `States`, which gives a new subscriber the current state and then each change, so the display is right from the
  start;
- `Transitioned`, which says where the order came from, where it went and which trigger moved it;
- that both are notified before `Fire` returns, `Transitioned` first.

## What to look for

The bar for `Placed` is drawn before any trigger is fired, and has no log line, because nothing has moved yet.
After that, each log line comes just before the bar it belongs to.

## Run it

From the repository root:

```
dotnet run --project samples/OrderProgress
```

## Read more

- [How the observable surface works](../../docs/explanation/observable-surface.md)
- [All samples](../README.md)
