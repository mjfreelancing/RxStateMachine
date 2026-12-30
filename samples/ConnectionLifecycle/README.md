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

One call to `Fire` runs the whole handshake, both attempts included. Each attempt says how its state was entered:
`Transitioned` the first time and `Reentered` for the retry. Refreshing re-enters a state too, so the session starts a
second time, but a heartbeat never restarts it.

## Run it

From the repository root:

```
dotnet run --project samples/ConnectionLifecycle
```

## Read more

- [How transitions work](../../docs/explanation/transitions.md)
- [All samples](../README.md)
