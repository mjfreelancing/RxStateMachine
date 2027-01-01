# VenueEntry

People arrive at four turnstiles at once, each on its own thread. One machine counts them in, and the venue is
always filled exactly to its capacity.

## Why it exists

A machine is not thread-safe, and does not queue triggers from other threads: one that arrives while another
thread is firing fails. Sources that emit on several threads therefore have to take turns. It demonstrates:

- several sources connected to one machine;
- `Synchronize` with one lock shared by every source, and why a lock for each source is not enough;
- a full venue that refuses people as an expected outcome, rather than as a failure.

## What to look for

It prints:

```text
4000 people arrived at 4 turnstiles.
2500 were admitted, and the venue holds 2500.
The venue is Full, and 0 entries failed.
```

- **Line 2:** the number admitted equals the capacity on every run, although the threads interleave differently each time.
  The other 1500 people were refused.
- **Line 3:** those refusals are not failures. A full venue has a guard that always fails, so `Enter` is blocked rather than
  unhandled.
- **Remove the `Synchronize` line** and entries fail, a different number on each run: sometimes one, sometimes a thousand.
  Those people are turned away without anyone checking whether there was room.

## Run it

From the repository root:

```
dotnet run --project samples/VenueEntry
```

## Read more

- [Sources that emit on several threads](../../docs/explanation/observable-surface.md#sources-that-emit-on-several-threads)
- [DeviceConnection](../DeviceConnection/README.md), for a source on a single thread
- [All samples](../README.md)
