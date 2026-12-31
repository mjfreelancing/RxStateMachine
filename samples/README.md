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
| [AuditLog](AuditLog/README.md) | Saves a ticket's transitions in batches until the ticket closes and disposes its machine. | `Buffer` and its last partial batch, disposing from an entry action, a handler that catches its own failure, and use after disposal. |
| [BlockedTriggers](BlockedTriggers/README.md) | Works a garage door from a stream of signals, two of which are refused because the door is locked or something is in the way. | The `Blocked` stream and the reasons it gives, for triggers that came from an observable, and a source that carries on after a refusal. |
| [ConnectionLifecycle](ConnectionLifecycle/README.md) | Connects, retrying a failed handshake, then exchanges heartbeats, refreshes the session and disconnects. | A trigger fired from an entry action and its `Queued` result, a dynamic destination that retries by re-entering a state, an explicit reentry, an internal transition with an action, and one with no action that ignores a trigger. |
| [DeviceConnection](DeviceConnection/README.md) | Takes a device online and offline from an observable of connection events, one of which arrives at the wrong time. | Triggers from an observable (`FireFrom`), a failure reported on `Errors`, and a source that stays connected after it. |
| [MachineReport](MachineReport/README.md) | Prints what a loan application's machine is configured to do, without firing a trigger. | `GetDefinition`, descriptions of guards and actions, and the possible destinations of a dynamic permit. |
| [OrderLifecycle](OrderLifecycle/README.md) | Takes an order from draft to shipped: an empty order is refused, a short payment is declined, a full one is accepted. | Permits, a guard with a written description, a blocked result and its failed guards, the fallback (`PermitOtherwise`), entry and exit actions, a payment carried as a trigger's payload. |
| [OrderProgress](OrderProgress/README.md) | Packs, ships and delivers an order while a progress bar and a log follow it. | Subscribing to `States` and `Transitioned`, the current state given to a new subscriber, and the order of the notifications. |
| [PaymentMessages](PaymentMessages/README.md) | Pays an invoice from messages, one of which cannot be read, over a connection that drops. | A payload from an observable, the same failure with and without a subscriber to `Errors`, and a failing source recovered with `Retry`. |
| [SignupWizard](SignupWizard/README.md) | Walks a user through account, profile and plan steps, rejecting an invalid email address first. | A payload per step, guards between steps, transition actions that keep each step's data, trigger-specific entry actions (`OnEntryFrom`), including one that receives the payload and the transition. |
| [SlowDisplay](SlowDisplay/README.md) | Moves a lift twice while a slow display draws, once holding up the lift and once not. | A subscriber that delays `Fire`, and `ObserveOn`, which moves its work to another thread. |
| [StreamComparison](StreamComparison/README.md) | Prints what `Fire` returns beside what each stream reports, for one trigger of each kind. | What each stream carries for a move, a reentry, an internal transition and a blocked trigger, and what a late subscriber receives. |
| [VenueEntry](VenueEntry/README.md) | Lets people in through turnstiles on several threads, and always admits exactly as many as the venue holds. | Several sources feeding one machine, and one `Synchronize` lock shared by all of them. |
| [WizardButtons](WizardButtons/README.md) | Enables and disables the buttons of a wizard as the user moves through it, types and accepts the terms. | `TriggerEvaluations`, which says what each trigger would do whenever that changes, and `EvaluateTrigger`, which asks about one trigger with its payload. |
