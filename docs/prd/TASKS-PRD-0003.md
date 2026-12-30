# TASKS — PRD-0003 Observable surface and trigger input

> Temporary delivery plan. Merged into `main` once approved, so its history keeps the plan as approved;
> deleted when the PRD is Complete.

- PRD: `docs/prd/PRD-0003-observable-surface.md`
- Status: In Progress
- Started: 2026-12-30
- Progress: 49/60

## Settled for delivery

Agreed before the plan was written, and recorded in the PRD:

- **A throwing `Transitioned` subscriber** stops `States` from being notified of that change (C1).
- **A new `States` subscriber that throws on the current state** is removed, and the exception leaves
  `Subscribe`, because the caller has nothing to dispose the subscription with (C1, I15).
- **A source that throws while it is being subscribed to** ends its input, and the exception leaves `FireFrom`,
  for the same reason (E1, I16).
- **Queued triggers of mixed origin.** A failure goes to `Errors` when the failed trigger came from an
  input or the outermost call is an input (D2, D5).
- **Elements `Fire` rejects before running them** are input failures; a `null` trigger is always rethrown (D1).
- **The stress test for C3** runs in the default test run: 10,000 transitions, four subscribing threads, seeded.
- **A subscriber that throws while completing** is ignored, and the remaining subscribers still complete (F3).
  The code says why in a comment ([csharp.md](../standards/csharp.md) rule 38).
- **Other libraries are a reference, not the design.** Where behaviour differs from Rx, the machine follows the
  PRD, and the FAQ page lists the difference (H6).

Design notes, from the PRD's requirements and a probe of System.Reactive 7.0.0. They are internal, and
review can change them:

- **Streams are thin internal types, not `Subject.AsObservable()`**, which detaches a subscriber that throws,
  where C1 keeps it subscribed.
- **`States` is not a plain `BehaviorSubject`.** `Transitioned` is notified before `States`, so a consumer
  who subscribes to `States` from a `Transitioned` notification would receive the old state and then the new
  one. The commit sets the stream's value and captures its subscribers together, so that consumer receives
  the new state once (C3, I2).
- **A new `States` subscriber gets its first value under the stream's lock**, so a commit on another thread
  waits for it. `Errors` is serialised with a lock too, because inputs can fail on several threads at once (A3).
- **An `Errors` subscriber can fire a recovery trigger.** The error is published inside the firing, after the
  queue is discarded, so the trigger is queued and runs (C2). For an overlap failure another thread owns the
  firing, so firing from that notification throws, as any overlapping `Fire` does.
- **`FireFrom(trigger, payloads)` checks the declared payload type when it connects**, with the
  `ArgumentException` that `Fire` throws. Connecting does not close configuration; the first element does.
- **`StateMachineError` has an internal constructor**, as `Transition` does.

Every stage that changes the library also updates `PublicAPI.Unshipped.txt`, the XML documentation of what
it adds, and the `[Unreleased]` section of `CHANGELOG.md`. Library types live in the root `RxStateMachine`
namespace, one per file. Test classes named below are nested in `StateMachineFixture`.

## Try-it checkpoints

| After   | What can be tried, and how |
| ------- | -------------------------- |
| Stage 1 | A scratch console app: subscribe to `States`, `Transitioned` and `TransitionCompleted`, call `Fire` and read the order; or step through the `Notifications` tests |
| Stage 2 | Throw or fire from a subscriber in the same app; run the stress test and read its seed in the output |
| Stage 3 | `machine.FireFrom(new[] { … }.ToObservable())` drives the machine; dispose the result to stop one input |
| Stage 4 | Subscribe to `Errors`, push a trigger the state does not handle, and see the input carry on; remove the subscription and see it throw |
| Stage 5 | Dispose the machine and watch the streams complete; the API is complete |
| Stage 6 | `dotnet run -c Release --project benchmarks/RxStateMachine.Benchmarks --framework net10.0 -- --filter *` and `docs/allocation-history.md` |
| Stage 7 | `dotnet run --project samples/OrderProgress`, and the same for `DeviceConnection` and `StreamComparison`; each readme says what to look for |
| Stage 8 | The same for `VenueEntry`, `PaymentMessages`, `AuditLog` and `SlowDisplay` |
| Stage 9 | Read the two explanation pages, with their diagrams rendered, and the FAQ page |
| Stage 10 | Both readmes and IntelliSense on the new members; then the Manual Test Plan |

## Stage 1 — The state and transition streams

- Goal: subscribers see the current state and each transition, at fixed points, before `Fire` returns.
- Requirements: A1–A3, A5, B1–B8; I1, I3, I4, I5.
- Touches: `src/RxStateMachine/` (`StateMachine.cs`, `Transition.cs`, new internal stream types);
  `tests/RxStateMachine.Tests/StateMachineFixture.cs`.
- Validation: `dotnet test RxStateMachine.slnx --filter "FullyQualifiedName~StateMachineFixture"`
- Progress: 5/5 complete
- Notes: 1.1 comes first because the engine changes here, and the before/after comparison
  ([testing.md](../standards/testing.md) rule 26) needs the old engine on the same machine.

  Baseline (2026-12-30, before any engine change; AMD Ryzen 5 220, Windows 11, SDK 11.0.101, BenchmarkDotNet
  0.16.0-preview.2):

  | Benchmark             | .NET 10.0 mean | .NET 10.0 allocated | .NET 11.0 mean | .NET 11.0 allocated |
  | --------------------- | -------------: | ------------------: | -------------: | ------------------: |
  | SimpleTransition      |       36.85 ns |                48 B |       37.65 ns |                48 B |
  | GuardedTransition     |       36.83 ns |                48 B |       37.71 ns |                48 B |
  | TransitionWithPayload |       33.58 ns |                72 B |       32.34 ns |                72 B |

  26 tests were added. 20 started red against streams that never emit; 6 started green against the same stubs
  (`IsReentry` false for the four other kinds, and the two null-observer checks).

- [x] 1.1 **Baseline** — run the existing benchmarks on both targets before any engine change, and record the results in this stage's notes
- [x] 1.2 **Tests (red)** — `States`: current state on subscribing, then each change, silent on reentry, blocked, internal and queued results; `Transitioned` and `TransitionCompleted`: no replay, `Transitioned` and `Reentered` results only; `Notifications`: delivered on the firing thread before `Fire` returns, `Transitioned` then `States` between the transition action and the entry actions, completed after the last trigger-specific entry action, queued triggers in firing order, a slow subscriber leaves the order unchanged, action faults before and after the commit; `IsReentry` for every kind; standard Rx operators compose
- [x] 1.3 **Green** — the stream types, the three properties, `IsReentry`, and the notifications in the firing pipeline
- [x] 1.4 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 1.5 Run the targeted tests and format the changed files

## Stage 2 — Subscribers that throw, fire, and come and go

- Goal: a subscriber behaves as an action does, and subscribing is safe from any thread.
- Requirements: C1–C3; I2, I7, I15.
- Touches: `StateMachine.cs`, the stream types; `StateMachineFixture.cs`.
- Validation: as Stage 1.
- Progress: 5/5 complete
- Notes: much of this may already hold after Stage 1. A test that passes at once is a coverage test, and
  the stage report lists it as already green.
  - Of 17 new tests, one started red: a new `States` subscriber that throws on the current state. The other 16
    were already green.
  - The stress test makes about 4,000 subscriptions a run. It passed 20 of 20 runs on each target. In scratch
    copies it failed 10 of 10 runs without the `States` lock, and 8 of 10 without the subscription list's lock.

- [x] 2.1 **Tests (red where behaviour changes, otherwise already green)** — `Subscribers`: an exception reaches the caller of `Fire` as the same instance, for each stream, with the new state kept, later subscribers and remaining actions skipped, and completed not notified; a throwing `Transitioned` subscriber leaves `States` un-notified while `State` and a new subscriber give the new state; the subscriber that threw gets the next notification; a new `States` subscriber that throws on the current state makes `Subscribe` throw the same instance and receives nothing more; a trigger fired from a notification returns `Queued` and runs next, and is discarded when a later subscriber throws; subscribing to `States` from a `Transitioned` notification gives the new state once; unsubscribing from inside a notification
- [x] 2.2 **Concurrency tests (as 2.1)** — subscribing and unsubscribing from another thread while an action holds the firing open, using signals; the stress test: 10,000 transitions over numbered states on one thread, four threads subscribing and unsubscribing, every subscription's states consecutive, at least one subscription seeing a change, seed written to the output
- [x] 2.3 **Green** — whatever 2.1 and 2.2 show is missing
- [x] 2.4 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 2.5 Run the targeted tests on both targets, the stress test 20 times, and format the changed files

## Stage 3 — Triggers from observables

- Goal: an observable of triggers or payloads drives the machine as `Fire` would.
- Requirements: E1–E3, E5, E7–E9; I9, I11, I16.
- Touches: `StateMachine.cs`, a new internal input type; `StateMachineFixture.cs`.
- Validation: as Stage 1.
- Progress: 4/4 complete
- Notes: until Stage 4 adds `Errors`, every input failure is rethrown into the source, which is the
  behaviour with no subscriber (D3).
  - All 21 new tests started red, against stub methods that connected nothing.

- [x] 3.1 **Tests (red)** — `FireFrom`: null arguments; an undeclared or different payload type throws when connecting; plain and payload elements processed synchronously in order, with the same notifications as `Fire`; connecting leaves configuration open and the first element closes it; blocked and internal results are not reported; a source that emits while it is being subscribed to, and one whose trigger then fails, which ends the input; a long source processed in full; a source error rethrown as the same instance with its stack trace, ending that input only; completion silent; disposing one input leaves the others; disposing during its own trigger finishes that trigger and what it queued, then takes nothing more; two sources on one thread in arrival order; a trigger pushed from an action is queued
- [x] 3.2 **Green** — both `FireFrom` overloads and the input subscription
- [x] 3.3 Public API file, XML documentation (`Do`, `Catch` and `Retry` for recovery) and `CHANGELOG.md` updated
- [x] 3.4 Run the targeted tests and format the changed files

## Stage 4 — The errors stream

- Goal: a watched input survives a bad trigger, and an unwatched failure is loud.
- Requirements: D1–D5, E4, E6; I6, I8, I10, I14; A2 and A3 for `Errors`.
- Touches: new `StateMachineError.cs`, `StateMachine.cs`, the input and stream types; `StateMachineFixture.cs`.
- Validation: as Stage 1.
- Progress: 5/5 complete
- Notes: of 26 new tests, 22 started red. Already green: the two unwatched rethrows, and the two tests of
  sources that share a `Synchronize` lock or are merged.
  - A payload of the wrong type has no test of its own, because it cannot reach the machine: `FireFrom` checks
    the type when it connects, and a declared type cannot change.
  - The overlap test failed 10 of 10 runs in a scratch copy without the lock in the errors stream.

- [x] 4.1 **Tests (red for publishing, already green for the unwatched rethrow)** — `Errors`: one test per kind of input failure (unhandled; a guard, an action and a destination function that throw; a throwing subscriber; overlap with another thread; a missing, wrong or null payload; a push from inside a guard), each checking the trigger, payload, state and same exception instance; the input continues afterwards; no replay; nothing published for a failing `Fire`; with no subscriber, the same instance with its original stack trace reaches the source; a `null` trigger is always rethrown; a throwing `Errors` subscriber reaches the source and is not published again; a recovery trigger fired from `Errors` runs
- [x] 4.2 **Mixed-origin tests (red)** — an input trigger queued during a `Fire` fails: watched, it is published and `Fire` returns its own transition; unwatched, it leaves the outermost call; a trigger an action fires during an input trigger fails: published, naming that trigger; the rest of the queue is discarded in each case; failures on two threads reach one subscriber without overlapping; **already green:** inputs on two threads that share a `Synchronize` lock, or are merged, have every trigger processed with no failure
- [x] 4.3 **Green** — `StateMachineError`, `Errors`, the origin of queued triggers, and publish or rethrow
- [x] 4.4 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 4.5 Run the targeted tests and format the changed files

## Stage 5 — Disposal

- Goal: disposing the machine completes its streams and ends its inputs, whenever it is called.
- Requirements: F1–F3, A4; I12, I13.
- Touches: `StateMachine.cs`, the stream and input types; `StateMachineFixture.cs`.
- Validation: as Stage 1.
- Progress: 4/4 complete
- Notes: F2 names the machine's members. A `StateConfiguration` kept from before disposal is not covered and
  is left unchanged.
  - Of 30 new tests, 27 started red against an empty `Dispose`. A review of the first implementation added three
    more: two failed until it was fixed (completing subscribers under a stream's lock, and a trigger arriving
    during disposal reported as an overlap), and one was already green.
  - Two tests race firing against disposal on 20,000 machines each. In scratch copies without each of the four
    guards against that race, they failed 5, 4, 5 and 5 of 5 runs.
  - The benchmark class now owns disposable machines, so it is disposable too.

- [x] 5.1 **Tests (red)** — `Disposal`: every stream completes, with no further value; every input ends, and a later element is ignored; a second `Dispose` does nothing; `Fire`, `FireFrom`, `Configure`, `SetTriggerPayload`, `State` and subscribing to each stream throw `ObjectDisposedException`; disposing from an action, a subscriber and another thread during a firing takes effect when the current trigger finishes, with `TransitionCompleted` delivered first and queued triggers discarded; a throwing `OnCompleted` neither escapes `Dispose` nor stops the others completing; an operator chain sees completion
- [x] 5.2 **Green** — `IDisposable`, the deferred disposal and the disposed checks
- [x] 5.3 Public API file, XML documentation and `CHANGELOG.md` updated
- [x] 5.4 Run the targeted tests on both targets and format the changed files

## Stage 6 — Benchmarks and the allocation history

- Goal: the cost of an observed transition, and the before/after comparison.
- Requirements: G1.
- Touches: `benchmarks/RxStateMachine.Benchmarks/`, `docs/allocation-history.md`.
- Validation: `dotnet run -c Release --project benchmarks/RxStateMachine.Benchmarks --framework <each target> -- --filter *`
- Progress: 4/4 complete
- Notes: no tests; the benchmarks are infrastructure. If engine code changes after this stage, the entry is
  re-run before close-out.

  Mean times, 2026-12-30, on the machine of the 1.1 baseline. Timings from different runs are not comparable, so
  the engine from before this PRD was timed again, back to back with the new one:

  | Benchmark                            | .NET 10.0 before | .NET 10.0 after | .NET 11.0 before | .NET 11.0 after |
  | ------------------------------------ | ---------------: | --------------: | ---------------: | --------------: |
  | SimpleTransition                     |         35.80 ns |        46.23 ns |         36.40 ns |        46.15 ns |
  | GuardedTransition                    |         39.06 ns |        49.18 ns |         37.13 ns |        49.07 ns |
  | TransitionWithPayload                |         33.31 ns |        38.76 ns |         32.14 ns |        38.02 ns |
  | TransitionWithStatesSubscriber       |                — |        46.37 ns |                — |        45.94 ns |
  | TransitionWithSubscriberToEachStream |                — |        51.37 ns |                — |        51.54 ns |

  Allocated bytes did not change.

- [x] 6.1 **Benchmarks** — a transition with one subscriber to `States`, and one with a subscriber to each of `States`, `Transitioned` and `TransitionCompleted`, reporting allocated bytes
- [x] 6.2 **Compare** — run on both targets, and report the existing benchmarks against the baseline from 1.1
- [x] 6.3 **History** — a new entry at the top of `docs/allocation-history.md`
- [x] 6.4 Run `pwsh ./build.ps1` and format the changed files

## Stage 7 — Samples: the basics

- Goal: three small samples of the streams and of trigger input, and readmes for the samples that already exist.
- Requirements: H1 (OrderProgress, DeviceConnection, StreamComparison), H7.
- Touches: `samples/OrderProgress/`, `samples/DeviceConnection/`, `samples/StreamComparison/` (new); a
  `README.md` in the three existing sample folders; `samples/README.md`, `docs/standards/testing.md`
  (rule 27), `RxStateMachine.slnx`.
- Validation: `pwsh ./build.ps1`, which builds and runs every sample.
- Progress: 6/6 complete
- Notes: Stages 1–5 already cover every behaviour shown, so no new tests. The code the root and package
  readmes will excerpt is kept in blocks that can be lifted whole, because `docs-check` matches readme code
  to samples line for line. Each sample is written with its own readme: what it does, why it exists, how to
  run it and where to read more, without repeating the code or its comments. Links to the pages Stage 9
  creates are added in 9.4.
  - Each new sample was broken in a scratch copy, and each then exited with code 1.

- [x] 7.1 **OrderProgress** and its readme — `States` drives a printed progress line and `Transitioned` logs each step
- [x] 7.2 **DeviceConnection** and its readme — connection events from `ToObservable` drive the device, with no waiting; a failing input trigger is seen on `Errors` and the input carries on
- [x] 7.3 **StreamComparison** and its readme — what `Fire` returns and what each stream reports for a move, a reentry, an internal transition, a blocked trigger and a late subscriber
- [x] 7.4 **Existing samples** — readmes for OrderLifecycle, ConnectionLifecycle and SignupWizard; rule 27 of [testing.md](../standards/testing.md) says that a sample has a readme
- [x] 7.5 **Index** — the three new samples added to the solution and to `samples/README.md`, whose rows all link to the sample's readme
- [x] 7.6 Run `pwsh ./build.ps1` and format the changed files

## Stage 8 — Samples: threads, failures and disposal

- Goal: four small samples of the edge cases a reader would meet in practice.
- Requirements: H1 (VenueEntry, PaymentMessages, AuditLog, SlowDisplay), H7.
- Touches: `samples/VenueEntry/`, `samples/PaymentMessages/`, `samples/AuditLog/`, `samples/SlowDisplay/`
  (new); `samples/README.md`, `RxStateMachine.slnx`.
- Validation: `pwsh ./build.ps1`, which builds and runs every sample; VenueEntry and SlowDisplay 20 times each,
  because they use threads.
- Progress: 6/6 complete
- Notes: as Stage 7: no new tests, and each sample is written with its own readme.
  - VenueEntry and SlowDisplay each passed 20 of 20 runs.
  - In scratch copies, each sample exited non-zero when broken. In VenueEntry, hundreds of entries failed with no
    `Synchronize`, and with a separate one on each turnstile; `Merge` instead of the shared lock worked.

- [x] 8.1 **VenueEntry** and its readme — turnstiles on several threads feed one machine through a shared lock; the number admitted always equals the capacity, and later arrivals are blocked; a comment says why a separate `Synchronize()` on each input is not enough, and that `Merge` also works
- [x] 8.2 **PaymentMessages** and its readme — a payload input; the same bad message with and without a subscriber to `Errors`; a source that fails and is recovered with `Retry`
- [x] 8.3 **AuditLog** and its readme — transitions saved in batches with `Buffer`; disposal from an entry action delivers the last partial batch, whose handler catches its own failure; using the machine afterwards throws
- [x] 8.4 **SlowDisplay** and its readme — a slow subscriber holds up `Fire`, then the same one behind `ObserveOn` does not; the order is forced with signals rather than delays, and no timings are printed
- [x] 8.5 **Index** — all four added to the solution and to `samples/README.md`
- [x] 8.6 Run `pwsh ./build.ps1` and format the changed files

## Stage 9 — Explanation pages

- Goal: a reader can learn how the streams and inputs behave, every way a failure surfaces, and what may surprise them.
- Requirements: H3, H4, H6.
- Touches: `docs/explanation/observable-surface.md`, `docs/explanation/error-handling.md`,
  `docs/explanation/faq.md` (new), `docs/explanation/transitions.md`, `docs/README.md`, `README.md` and the sample readmes (links),
  `docs/standards/documentation.md`.
- Validation: `pwsh ./.github/scripts/docs-check/docs-check.ps1`
- Progress: 5/5 complete
- Notes: each statement about Stateless and Rx.NET was checked against its source on GitHub, and each about ReactiveUI
  against its documentation; all were confirmed. The behaviour described for this library, and for Rx's subjects, was
  also run in a scratch program, and every C# example in the three pages was compiled against the library.

- [x] 9.1 **Observable surface** — when each stream is notified, the thread, what a subscriber may do, inputs with a shared `Synchronize` lock, `Merge` and `ObserveOn`, disposal, the comparison with Rx's subjects; Mermaid sequence diagrams of a transition with its notifications and of an input with its failure paths
- [x] 9.2 **Error handling** — every way a failure surfaces, each with a short example, including a handler that throws on completion after `Buffer` or `ToList`, with Mermaid diagrams where they help
- [x] 9.3 **FAQ and known differences** — every entry H6 lists, each short and linking to the page that explains it, and to a sample where one shows it; check each statement about Stateless, Rx.NET and ReactiveUI against its documentation or source, and report any that cannot be confirmed
- [x] 9.4 **Links** — `transitions.md` links to the new pages rather than repeating them, and what it says about failures and threading still holds; `docs/README.md` and the root README link all three; each sample's readme links to the page that explains what it shows; rule 1 of [documentation.md](../standards/documentation.md) gains a row giving a common question, or a known difference from another library, its home in `docs/explanation/faq.md`
- [x] 9.5 Run `docs-check`

## Stage 10 — Readmes and API documentation

- Goal: the readmes show the observable surface, and IntelliSense answers a consumer's questions.
- Requirements: H2, H5.
- Touches: `README.md`, `src/RxStateMachine/README.md`, XML documentation in `src/RxStateMachine/`, `CHANGELOG.md`.
- Validation: `pwsh ./build.ps1` (`docs-check` included).
- Progress: 5/5 complete
- Notes: both excerpts come from DeviceConnection, so that together they make one program a reader can run.

- [x] 10.1 **Readmes** — after the `Fire` example, a short subsection in each with the same two sample excerpts: a state subscription and observable trigger input
- [x] 10.2 **Status text** — both readmes stop describing the observable streams as still to come
- [x] 10.3 **XML documentation review** — every new member against H5: hot or cold, replay, completion, thread and exceptions; what `States` carries, and that the `Transitioned` stream includes reentries
- [x] 10.4 **Changelog** — read the `[Unreleased]` entries through as a whole
- [x] 10.5 Run `pwsh ./build.ps1` and format the changed files

## Completion

- [ ] C.1 Cross-reference every PRD requirement and edge case and record where each is met
- [ ] C.2 Full build of every target framework with warnings cleared in touched code
- [ ] C.3 Full test suite on every target framework
- [ ] C.4 Every agreed quality gate in `AGENTS.md`
- [ ] C.5 Coverage of every new or changed line and branch
- [ ] C.6 Decisions taken in delivery: ADR raised, or the reason none is needed
- [ ] C.7 Manual test plan (A1, A2, B1, B2), run by the human
- [ ] C.8 PRD bookkeeping: requirement table, verification evidence, `Complete`, index row
- [ ] C.9 Flip ADR-0007 and ADR-0008 to `accepted`, add the dated clarification to ADR-0004, run `docs-check -Update`
- [ ] C.10 Representative timings: run every benchmark on both targets on the final engine, add the section to the top of `docs/allocation-history.md` as rule 26 of [testing.md](../standards/testing.md) describes, and update that page's introduction and its row in [documentation.md](../standards/documentation.md) to mention it
- [ ] C.11 Offer any remaining README update, including a link to the timings, then delete this file

## Deferred / follow-up

- None yet.
