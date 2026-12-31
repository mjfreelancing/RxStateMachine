---
id: ADR-0008
title: Observable trigger input is a subscription made by the machine, and its failures never reach the caller of Fire
status: accepted
date: 2026-12-30
area: api
related-prds: [PRD-0003]
---

# ADR-0008: Observable trigger input is a subscription made by the machine, and its failures never reach the caller of Fire

**Summary:** In the context of triggers that arrive from observables (message buses, UI events, timers),
facing an input that has no caller to return a result or throw to, we decided that the machine
subscribes to a source through `FireFrom`, which returns an `IDisposable`, that a failing input trigger
is published on the errors stream (or rethrown into the source when nobody watches it), that a source's
own error is rethrown on the thread that raised it, and that concurrent input is never serialised
implicitly, to achieve input that behaves like ReactiveUI's `InvokeCommand` and like Rx's own
subscriptions, accepting that consumers serialise multi-threaded sources themselves.

## Context and Problem Statement

`Fire` returns a result and throws to its caller
([ADR-0004](ADR-0004-blocked-is-a-result-unhandled-and-faults-throw.md)). A trigger pushed by an
observable has no such caller: the code that calls `OnNext` is the source's producer, which knows
nothing about the machine. The input surface also has to stop independently of the machine, carry
payloads declared once ([ADR-0006](ADR-0006-a-triggers-payload-type-is-declared-once.md)), and respect
run to completion ([ADR-0005](ADR-0005-triggers-run-to-completion.md)), which rejects overlapping calls.
The nearest familiar precedent is ReactiveUI's `InvokeCommand`: it runs a command for each value, drops
a value the command refuses, rethrows a source error on the thread that raised it, and ignores completion.
See [PRD-0003](../prd/PRD-0003-observable-surface.md), group E.

## Considered Options

1. A `FireFrom` method returning `IDisposable`; input-trigger failures go to the errors stream, or are rethrown into the source when it has no subscriber; a source error is rethrown on its thread; concurrent input is not serialised.
2. The machine implements `IObserver<TTrigger>`, so `source.Subscribe(machine)`.
3. An extension method on the source: `source.FireInto(machine)`.
4. As option 1, but a source's error ends that input silently.
5. As option 1, but the machine serialises input from several threads with a lock.
6. As option 1, but payload input is an observable of a wrapper pairing each trigger with its payload.

## Decision Outcome

Chosen option: 1, because each input is a subscription the consumer can dispose on its own, the machine
never exposes `OnError` or `OnCompleted`, payloads reuse the descriptor, and the failure behaviour is the
one Rx and ReactiveUI users already expect: quiet when someone watches the errors, loud when nobody does.

The rules this imposes:

- `FireFrom(source)` and `FireFrom(descriptor, payloads)` each return an `IDisposable` that stops that input only.
- Each element is processed exactly as `Fire` would process it, synchronously, in order.
- A blocked or internal result from an input is not reported anywhere, as `InvokeCommand` drops a refused value.
- A failing input trigger (unhandled, a fault, a subscriber's exception, overlap with another thread's firing, or an element `Fire` would reject before running it) is published on the errors stream, and the input stays subscribed. When the errors stream has no subscriber, the exception is rethrown into the source's `OnNext` instead, or out of the outermost call when the trigger was queued and that `OnNext` has returned. A `null` trigger, which an error cannot carry, is always rethrown.
- A trigger queued by `Fire` while an input trigger is processed has no caller to throw to, so its failure is handled as an input's.
- A source's error is rethrown on the thread that raised it, as the same exception with its original stack trace, and that input ends. A source's completion ends that input silently.
- Input arriving while another thread is firing is not queued or serialised; it fails like an overlapping `Fire`. Concurrency is only ever enabled explicitly.

**Clarification, 2027-01-01:** a blocked result from an input is now notified on the `Blocked` stream, added by
[PRD-0004](../prd/PRD-0004-introspection.md). It is still not a failure, and still does nothing to the source. The decision is
unchanged.

### Consequences

- Good, because a long-lived source survives a bad trigger when the consumer watches the errors stream, and nothing fails silently when they do not.
- Good, because `InvokeCommand` users recognise the behaviour of refused values, source errors and completion.
- Bad, because a source that emits from several threads at once needs `Synchronize` or `ObserveOn` from the consumer.
- Bad, because an unwatched failure ends the input, which can surprise a consumer who expected it to keep running.

### Confirmation

- Test: the tests proving each input is disposable on its own, that a failing input trigger is published and the input continues, that it is rethrown into the source when the errors stream has no subscriber, that a source error is rethrown with its stack trace and ends the input, and that input from another thread during a firing fails.
- Review: making the machine an `IObserver`, ending an input silently on a source error, or serialising input implicitly needs a new ADR.

## Pros and Cons of the Options

- **Option 2** reads naturally, but it makes the machine expose `OnError` and `OnCompleted` publicly, needs a second observer type for payloads, and gives no handle to stop one input.
- **Option 3** follows the source-first style of `InvokeCommand`, but splits the machine's API across an extension class.
- **Option 4** was chosen first and then rejected when the design was aligned with the libraries users know. It kept the error type simple and left recovery to the source (`Catch`, `Retry`). But both Rx's default subscription and `InvokeCommand` rethrow a source's error, and a dead source that leaves no trace looks like a stuck machine.
- **Option 5** would make concurrency implicit, against ADR-0005; concurrent firing belongs to an explicit mode.
- **Option 6** would bring back the per-firing wrapper ADR-0006 rejected for `Fire`.

## More Information

The method's name was weighed against `Listen` and `Connect`. `Connect` already has a meaning in Rx
(`IConnectableObservable<T>.Connect()` starts a published source), and `Listen` does not say what happens
to the elements; `FireFrom` names the effect and sits beside `Fire`.
