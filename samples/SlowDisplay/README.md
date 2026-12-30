# SlowDisplay

A lift moves twice, and a slow display draws each move. The first time the lift waits for the display; the second
time it does not.

## Why it exists

Subscribers are called on the thread that fires the trigger, before `Fire` returns, so a slow one slows the machine
down. It demonstrates:

- that `Fire` waits for a subscriber to finish;
- `ObserveOn`, which moves a subscriber's work to another thread so that `Fire` does not wait;
- an `EventLoopScheduler`, which gives the display one thread and keeps its work in order.

The slowness is made with signals rather than delays, so the order is the same on every run.

## What to look for

Compare where "Fire returned." appears: last in the first part, and between the display's two lines in the second.

## Run it

From the repository root:

```
dotnet run --project samples/SlowDisplay
```

## Read more

- [Slow subscribers](../../docs/explanation/observable-surface.md#slow-subscribers)
- [OrderProgress](../OrderProgress/README.md), for a first example of the streams
- [All samples](../README.md)
