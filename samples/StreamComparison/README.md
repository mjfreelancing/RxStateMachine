# StreamComparison

Fires one trigger of each kind at a document and prints a table: what `Fire` returned, beside what each stream
reported.

## Why it exists

`Fire` returns a result for every trigger, but the streams carry only some of them. Which stream to subscribe to
is easier to see in a table than to read about. It demonstrates:

- a move to another state, which every stream except `Errors` reports;
- a reentry, which the transition streams report and `States` does not, because the state did not change;
- an internal transition and a blocked trigger, which only the caller of `Fire` sees;
- a late subscriber, which gets the current state from `States` and nothing from the others.

## What to look for

Compare the rows for `Publish` and `Republish`: only the `States` column differs in whether something was
reported. The `Errors` column stays empty, because a blocked trigger is not a failure, and because a failure of
`Fire` is thrown to its caller.

## Run it

From the repository root:

```
dotnet run --project samples/StreamComparison
```

## Read more

- [How the observable surface works](../../docs/explanation/observable-surface.md#the-four-streams), for what each stream carries
- [OrderProgress](../OrderProgress/README.md), for a first example of the streams
- [DeviceConnection](../DeviceConnection/README.md), for an example of `Errors`
- [All samples](../README.md)
