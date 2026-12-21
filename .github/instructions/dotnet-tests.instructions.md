---
description: ".NET test conventions (xUnit v3, Shouldly, Microsoft.Reactive.Testing)"
applyTo: "**/*Tests*/**/*.cs"
---

# .NET test conventions

The conventions are stated once, with their reasons, in
[`docs/standards/testing.md`](../../docs/standards/testing.md). The C# rules in
`csharp.instructions.md` apply to tests too, with the relaxations listed below. A convention not in the
rule document is not agreed: ask before adopting one.

## Stack

- xUnit v3 via `xunit.v3.mtp-off` + `xunit.runner.visualstudio` + `Microsoft.NET.Test.Sdk`, never plain `xunit.v3`; the project sets `<OutputType>Exe</OutputType>`. `IAsyncLifetime.InitializeAsync` returns `ValueTask`; disposal is an explicit `async ValueTask IAsyncDisposable.DisposeAsync()`.
- `Xunit` is a global using in the test project; import other namespaces, Shouldly included, in the file that uses them.
- Shouldly for every assertion. `Microsoft.Reactive.Testing` for `TestScheduler` and testable observers.
- No mocking library until a seam genuinely needs one; then NSubstitute. Property-based tests (FsCheck is the first option) and snapshot tests (Verify) arrive only with the feature that needs them; ask first.
- One `RxStateMachine.Tests` project whose folders mirror the library's.

## Review-only rules

- Outer class `<TypeUnderTest>Fixture` in `<TypeUnderTest>Fixture.cs`; nested classes per method or scenario, inheriting the outer fixture.
- Test methods: `Should_` plus sentence-style underscores, stating the outcome and scenario; never a PRD, ADR, requirement ID or stage. Keep `[Fact]` / `[Theory]`.
- Order tests as the implementation's logic: guard clauses first, then branches in the order they appear.
- Separate arrange, act and assert with blank lines; never label them. A comment says why the test exists.
- A blank line separates an assertion from any non-assertion line. Single-line assertions may sit together; a multi-line assertion gets a blank line on each side where it has a neighbour.
- One behaviour per test; no conditionals; the same behaviour over many inputs is a `[Theory]`, never a loop.
- Pass `TestContext.Current.CancellationToken` to every awaited call that accepts a token.
- Deterministic and parallel-safe: timed behaviour on a `TestScheduler`; no `Thread.Sleep`/`Task.Delay` to wait; no shared mutable or static state; no real network or file system; seeded randomness.
- Streams: when timing or completion matters, record with `scheduler.CreateObserver<T>()` and compare `observer.Messages`; when only values matter, collect into a list and assert with Shouldly.
- Assert observable behaviour; verify an interaction only when it (or its absence) is the behaviour, and pair a negative assertion with a positive one.
- When mocking: never the type under test, a type the library doesn't own, or a pure collaborator; never add an interface just for a mock.
- Reach internals through `InternalsVisibleTo`, never by making a type public; add `DynamicProxyGenAssembly2` only when something internal is first mocked.
- Fixture member order follows production order: nested test classes first; then shared constants and fields, constructor and disposal (kept together); private helpers last.
- Extend a shared helper on the third repetition; a little duplication that keeps a test readable is fine.
- Shouldly: `ignoreOrder: true` when collection order isn't the behaviour; assert throws through a lambda and `ShouldThrow<T>()`; assert the count before `ShouldAllBe`.
- Assert a deterministic exception message whole with `ShouldBe`, never in `ShouldContain` fragments; keep the BCL's suffix (` (Parameter 'name')`). Fragments only for a message with a part the test does not control, and say which part.
- No coverage floor; read coverage for the code you touched and cover every behaviour and decision branch, error paths included. Coverage is Microsoft.CodeCoverage plus ReportGenerator through `coverage.ps1` at the repository root; never add Coverlet. Mutation testing is not used. `[ExcludeFromCodeCoverage]` only with a `Justification`, for code unreachable by design.
- Tests come first: a test for new or changed behaviour is run before the code and fails for the expected reason; a bug fix starts with a test that fails for the reason the bug exists; a test filling a coverage gap starts green. Say which tests started red and which green.
- A flaky test is a bug: fix it before other work. Never retry, skip or delete it to get a green run.
- A feature that makes a concurrency guarantee ships with a stress test on real threads (the only exception to determinism): seeded, seed written to the output, a failure is a bug. Its shape comes from the feature's PRD; ask if it doesn't say.
- A change to a hot path (transition engine, guard evaluation, observable surface) records a before/after BenchmarkDotNet comparison from the same machine. No stored baseline, no CI threshold. Allocation tests are not agreed: ask.
- A sample is a console app that exits 0 when it worked and is built and run with the build; it is never the only test of a behaviour. The samples area is created with the first sample, not before. Each PRD says which samples it ships. Once the API exists, README code examples are taken from a sample.

## Relaxed in tests

No XML documentation (a helper only when non-obvious), no `ConfigureAwait(false)`, no `Async` suffix on test methods, `Should_` names exempt from naming rules, and fixture classes are unsealed nested public types. Other helpers are sealed as usual.
