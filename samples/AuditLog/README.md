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

"Closing the ticket." is printed after the call to `Dispose`, and the last batch comes after that: disposal waited
for the transition to finish. The failed save is reported by the handler itself, and `Fire` still returns normally.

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
