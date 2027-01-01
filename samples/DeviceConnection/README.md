# DeviceConnection

A device goes online and offline as connection events arrive from an observable. One event arrives when it
makes no sense: it is reported, and the events after it are still processed.

## Why it exists

Triggers often come from somewhere else, such as a message queue, a timer or a user interface. This sample
connects such a source to a machine instead of calling `Fire` for each element. It demonstrates:

- `FireFrom`, which fires every element of an observable as a trigger, in order;
- `Errors`, which reports a trigger that failed when there is no caller to throw to;
- that a source stays connected after a failure, as long as something is subscribed to `Errors`.

The events come from an array turned into an observable, so the sample does the same thing on every run and
never waits.

## What to look for

It prints:

```text
The device is Offline.
The device is Online.
The device is Offline.
Dropped could not be processed while Offline.
The device is Online.
```

- **Line 1** is printed by subscribing to `States`, before any event arrives.
- **Line 4:** the second `Dropped` arrives while the device is already `Offline`, which does not accept it. It is reported on
  `Errors`, and the device does not change, so no "The device is" line goes with it.
- **Line 5** is the important one: the event after the failure is still processed. Without a subscriber to `Errors`, the
  input would have ended at line 4.
- **No call to `Fire`:** the program only connects the events. All four are processed before `FireFrom` returns, because
  this source emits everything at once.

## Run it

From the repository root:

```
dotnet run --project samples/DeviceConnection
```

## Read more

- [Triggers from observables](../../docs/explanation/observable-surface.md#triggers-from-observables)
- [How failures surface](../../docs/explanation/error-handling.md#triggers-from-observables), for what `Errors` reports
- [StreamComparison](../StreamComparison/README.md), for what each stream reports
- [All samples](../README.md)
