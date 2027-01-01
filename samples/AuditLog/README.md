# AuditLog

Saves a support ticket's transitions in batches of two. Closing the ticket disposes its machine, which delivers
the last batch, and that batch fails to save.

## Why it exists

Disposing a machine is more than cleaning up: it completes the streams, and some operators do their last piece of
work only then. It demonstrates:

- `Buffer`, which passes on a batch that is only partly full when the stream completes;
- disposing the machine from one of its own actions, which lets the current transition finish;
- a handler that catches its own failure, because an exception thrown while a subscriber is completing is ignored;
- that a disposed machine throws when it is used.

## What to look for

It prints:

```text
Saved a batch of 2.
Closing the ticket.
Could not save a batch of 1: The audit store is not available.
Close finished normally: Transitioned.
2 transition(s) saved, 1 kept to save later.
The ticket can no longer be used.
```

- **Line 1** is printed during the second `Fire`, which fills the batch of two.
- **Lines 2 and 3:** the entry action calls `Dispose` and then prints line 2. The last batch comes after that, because disposal
  waits for the transition to finish. It holds one transition and is delivered only because the stream completed.
- **Line 3** comes from the handler, which catches its own failure. Without that `catch`, the exception would be ignored
  and the transition lost without a trace.
- **Line 4:** `Fire` still returns normally, although the machine was disposed and a batch failed to save inside it.
- **Line 6:** the disposed machine throws `ObjectDisposedException`, which the program catches.

## Run it

From the repository root:

```
dotnet run --project samples/AuditLog
```

## Read more

- [Disposal](../../docs/explanation/observable-surface.md#disposal)
- [How failures surface](../../docs/explanation/error-handling.md#a-subscriber-that-throws-while-completing), for a subscriber that throws while completing
- [OrderProgress](../OrderProgress/README.md), for a first example of the streams
- [All samples](../README.md)
