# StreamComparison

Fires one trigger of each kind at a document and prints a table: what `Fire` returned, beside what each stream
reported.

## Why it exists

`Fire` returns a result for every trigger, but the streams carry only some of them. Which stream to subscribe to
is easier to see in a table than to read about. It demonstrates:

- a move to another state, which `States` and both transition streams report, and which changes what is allowed;
- a reentry, which the transition streams report and `States` does not, because the state did not change;
- an internal transition, which only the caller of `Fire` sees;
- a blocked trigger, which `Blocked` reports and the transition streams do not;
- a late subscriber, which gets the current state from `States`, what is allowed in it from `TriggerEvaluations`, and nothing
  from the others.

## What to look for

```text
Step             Fire returned  States     Transitioned  TransitionCompleted  Blocked  TriggerEvaluations  Errors
Subscribe        -              Draft      -             -                    -        Publish             -
Fire Publish     Transitioned   Published  Transitioned  Transitioned         -        Republish+View      -
Fire Republish   Reentered      -          Reentered     Reentered            -        -                   -
Fire View        Internal       -          -             -                    -        -                   -
Fire Archive     Blocked        -          -             -                    Archive  -                   -
Late subscriber  -              Published  -             -                    -        Republish+View      -
```

- **`States` and `TriggerEvaluations`** are the only columns filled by subscribing, in the first and last rows.
- **`Republish`:** `States` is empty because the state did not change. `TriggerEvaluations` is empty because the same
  triggers are still allowed.
- **`TriggerEvaluations`** shows only the permitted triggers. The list itself also has `Archive`, with the reason it is refused.
- **`Errors`** stays empty, because a blocked trigger is not a failure, and because a failure of `Fire` is thrown to its
  caller.

## Run it

From the repository root:

```
dotnet run --project samples/StreamComparison
```

## Read more

- [How the observable surface works](../../docs/explanation/observable-surface.md#the-streams), for what each stream carries
- [OrderProgress](../OrderProgress/README.md), for a first example of the streams
- [DeviceConnection](../DeviceConnection/README.md), for an example of `Errors`
- [BlockedTriggers](../BlockedTriggers/README.md), for an example of `Blocked`
- [WizardButtons](../WizardButtons/README.md), for an example of `TriggerEvaluations`
- [All samples](../README.md)
