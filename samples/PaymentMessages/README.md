# PaymentMessages

An invoice is paid by messages from outside. One message cannot be read, and one connection drops; the sample
shows what happens to the invoice each time.

## Why it exists

A source of triggers can fail in two different ways, and they are handled in different places. It demonstrates:

- `FireFrom` with a payload, so that each message arrives with its trigger;
- a bad message when nothing is subscribed to `Errors`: it is thrown back into the source and the input ends;
- the same message when something is subscribed: it is reported and the input carries on;
- a source that fails itself, recovered with `Retry` before it is connected.

## What to look for

The first two parts receive exactly the same messages. The first invoice is left `Owing`, because the payment
after the bad one never arrives; the second is `Settled`. In the third part, the connection opens twice and no
payment is lost.

## Run it

From the repository root:

```
dotnet run --project samples/PaymentMessages
```

## Read more

- [How failures surface](../../docs/explanation/error-handling.md#triggers-from-observables), for triggers that fail and sources that fail
- [DeviceConnection](../DeviceConnection/README.md), for a first example of `FireFrom` and `Errors`
- [All samples](../README.md)
