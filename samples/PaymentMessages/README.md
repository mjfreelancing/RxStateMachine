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

It prints:

```text
A bad message, with nobody subscribed to Errors:
  Received 40; 40 of 100 is paid.
  The input ended. The payment after the bad one was never processed.
  The invoice is Owing.
The same messages, with a subscriber to Errors:
  Received 40; 40 of 100 is paid.
  Set aside: PaymentMessage { Amount = sixty }
  Received 60; 100 of 100 is paid.
  The invoice is Settled.
A connection that drops, recovered with Retry:
  Connection 1 opened.
  Received 40; 40 of 100 is paid.
  Connection 2 opened.
  Received 60; 100 of 100 is paid.
  The invoice is Settled.
```

- **The first two parts** receive exactly the same three messages: 40, `sixty` and 60.
- **With nobody subscribed**, the bad message ends the input. The payment of 60 never arrives, so the invoice is left
  `Owing`.
- **With a subscriber**, the bad message is set aside with its payload, and the payment of 60 settles the invoice.
- **The bad message changes nothing** in either part. The guard reads the amount first, so it throws before anything is added
  up.
- **In the third part** no message is bad, but the source itself fails after the first payment. `Retry` opens a second
  connection, and no payment is lost. The machine never sees the failure.

## Run it

From the repository root:

```
dotnet run --project samples/PaymentMessages
```

## Read more

- [How failures surface](../../docs/explanation/error-handling.md#triggers-from-observables), for triggers that fail and sources that fail
- [DeviceConnection](../DeviceConnection/README.md), for a first example of `FireFrom` and `Errors`
- [All samples](../README.md)
