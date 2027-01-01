# ConnectionLifecycle

A connection retries a failed handshake until it succeeds, exchanges heartbeats, refreshes its session and
disconnects.

## Why it exists

Not every trigger simply moves a machine to another state. This sample shows the other things a trigger can do,
and what happens when an action fires a trigger of its own. It demonstrates:

- a trigger fired from an entry action, which is queued and runs when the current one finishes;
- a dynamic destination, where a function chooses the next state;
- a reentry, which leaves a state and enters it again so that its actions run;
- an internal transition, which handles a trigger without leaving the state, with an action or without one.

## What to look for

It prints:

```text
Attempt 1 (Transitioned): HandshakeFailed is Queued.
Attempt 2 (Reentered): HandshakeSucceeded is Queued.
Session started (Transitioned).
2 heartbeat(s) while Connected.
Ping: Internal, still Connected.
Session started (Reentered).
The connection is Disconnected.
```

- **Lines 1 to 3** all come from one call to `Fire(Connect)`. It runs the whole handshake, both attempts included, before it
  returns.
- **`Queued`** is what `Fire` returns inside the entry action. The outcome is not processed until that action ends, so the
  line for each attempt is printed before its outcome takes effect.
- **`Transitioned` and `Reentered`:** the first attempt came from `Disconnected`. The second came from `Connecting` itself,
  because the function for `HandshakeFailed` chose the same state again.
- **Lines 4 and 5:** heartbeats and pings are internal transitions, so the session does not start again. A heartbeat has an
  action, which counts it; a ping has none.
- **Line 6:** `Refresh` is a reentry, so the session does start again.

## Run it

From the repository root:

```
dotnet run --project samples/ConnectionLifecycle
```

## Read more

- [How transitions work](../../docs/explanation/transitions.md)
- [All samples](../README.md)
