# Samples

Small console apps that show RxStateMachine at work. Each references the library by project reference, runs
to completion and exits with code 0 when it worked. The build script runs every one of them
([testing.md](../docs/standards/testing.md) rule 27); the behaviour they show is proven by the test suite,
not here. Each has its own readme, a short overview to read before the source.

Run one from the repository root:

```
dotnet run --project samples/OrderLifecycle
```

| Sample | What it does | What it demonstrates |
| ------ | ------------ | -------------------- |
| [OrderLifecycle](OrderLifecycle/README.md) | Takes an order from draft to shipped: an empty order is refused, a short payment is declined, a full one is accepted. | Permits, a guard with a written description, a blocked result and its failed guards, the fallback (`PermitOtherwise`), entry and exit actions, a payment carried as a trigger's payload. |
| [ConnectionLifecycle](ConnectionLifecycle/README.md) | Connects, retrying a failed handshake, then exchanges heartbeats, refreshes the session and disconnects. | A trigger fired from an entry action and its `Queued` result, a dynamic destination that retries by re-entering a state, an explicit reentry, an internal transition with an action, and one with no action that ignores a trigger. |
| [SignupWizard](SignupWizard/README.md) | Walks a user through account, profile and plan steps, rejecting an invalid email address first. | A payload per step, guards between steps, transition actions that keep each step's data, trigger-specific entry actions (`OnEntryFrom`), including one that receives the payload and the transition. |
| [OrderProgress](OrderProgress/README.md) | Packs, ships and delivers an order while a progress bar and a log follow it. | Subscribing to `States` and `Transitioned`, the current state given to a new subscriber, and the order of the notifications. |
| [DeviceConnection](DeviceConnection/README.md) | Takes a device online and offline from an observable of connection events, one of which arrives at the wrong time. | Triggers from an observable (`FireFrom`), a failure reported on `Errors`, and a source that stays connected after it. |
| [StreamComparison](StreamComparison/README.md) | Prints what `Fire` returns beside what each stream reports, for one trigger of each kind. | What each stream carries for a move, a reentry, an internal transition and a blocked trigger, and what a late subscriber receives. |
