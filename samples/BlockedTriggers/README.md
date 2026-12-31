# BlockedTriggers

A garage door is worked by signals from a remote control and a sensor. Two of them are refused, and the program logs
which and why.

## Why it exists

`Fire` returns a blocked result to its caller, but a trigger that arrives from an observable has no caller. The
`Blocked` stream reports it instead. It demonstrates:

- `Blocked`, which carries each refused trigger with the state that refused it and the guards that failed;
- guard descriptions worded as requirements, so that they read as the reason;
- that a refusal is an expected outcome: nothing appears on `Errors`, and the source carries on.

## What to look for

It prints:

```text
Refused OpenPressed while Closed: the door must be unlocked.
The door is Open.
Refused ClosePressed while Open: the doorway must be clear.
The door is Closed.
```

- **Lines 1 and 2:** the same button is pressed twice. The first press is refused because the door is locked; the
  second works, because an unlock signal came between them.
- **Lines 3 and 4:** the same happens with closing, while something is in the doorway.
- **What is missing:** the lock and sensor signals print nothing. They are handled without moving the door, so
  they are neither a movement nor a refusal.

## Run it

From the repository root:

```
dotnet run --project samples/BlockedTriggers
```

## Read more

- [When a trigger is refused](../../docs/explanation/introspection.md#when-a-trigger-is-refused), for how a refusal differs
  from a failure
- [DeviceConnection](../DeviceConnection/README.md), for a trigger the state does not handle at all, which is a
  failure and is reported on `Errors`
- [Triggers from observables](../../docs/explanation/observable-surface.md#triggers-from-observables)
- [All samples](../README.md)
