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

The second `Dropped` arrives while the device is already `Offline`, which does not accept it. The line that
reports it is followed by the device going `Online` again: the failure did not stop the input.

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
