# Test conventions

How tests are written in this repository. The enforcement tags are the ones defined in
[csharp.md](csharp.md#enforcement-tags).
Everything in [csharp.md](csharp.md) applies to test code too, except the relaxations in
[rule 17](#17-where-test-code-differs-from-the-c-rules).

`.github/instructions/dotnet-tests.instructions.md` condenses the review-only rules for agents. A
convention not listed here is not agreed: ask before adopting one.

**Not decided here, left to the work that needs them:** the shape of stress tests (rule 25), whether any
path must be allocation-free and how that is tested. How CI shows coverage is in [build.md](build.md).

## Quick reference

| #   | Rule                                                                                 | Enforcement                  |
| --- | ------------------------------------------------------------------------------------ | ---------------------------- |
| 1   | [The stack](#1-the-stack)                                                             | `[review]`                   |
| 2   | [xUnit v3 on VSTest](#2-xunit-v3-on-vstest)                                           | build                        |
| 3   | [No mocking library until a seam needs one](#3-no-mocking-library-until-a-seam-needs-one) | `[review]`               |
| 4   | [Property and snapshot testing arrive with the feature that needs them](#4-property-and-snapshot-testing-arrive-with-the-feature-that-needs-them) | `[review]` |
| 5   | [One test project, mirroring the library](#5-one-test-project-mirroring-the-library) | `[review]`                   |
| 6   | [Fixtures and nested classes](#6-fixtures-and-nested-classes)                         | `[review]`                   |
| 7   | [Test names](#7-test-names)                                                           | `[review]`                   |
| 8   | [Test order follows the code](#8-test-order-follows-the-code)                         | `[review]`                   |
| 9   | [Arrange, act, assert](#9-arrange-act-assert)                                         | `[review]`                   |
| 10  | [One behaviour per test; theories for input sets](#10-one-behaviour-per-test-theories-for-input-sets) | `[review]`   |
| 11  | [Pass the test's cancellation token](#11-pass-the-tests-cancellation-token)           | `[error]` xUnit1051          |
| 12  | [Deterministic and parallel-safe](#12-deterministic-and-parallel-safe)                | `[review]`                   |
| 13  | [Asserting on streams](#13-asserting-on-streams)                                      | `[review]`                   |
| 14  | [Assert behaviour, not interactions](#14-assert-behaviour-not-interactions)           | `[review]`                   |
| 15  | [Mock only at seams](#15-mock-only-at-seams)                                          | `[review]`                   |
| 16  | [`InternalsVisibleTo`, never `public`](#16-internalsvisibleto-never-public)           | `[review]`                   |
| 17  | [Where test code differs from the C# rules](#17-where-test-code-differs-from-the-c-rules) | `.editorconfig`; `[review]` |
| 18  | [Fixture member order](#18-fixture-member-order)                                      | `[review]`                   |
| 19  | [Shared helpers on the third use](#19-shared-helpers-on-the-third-use)                | `[review]`                   |
| 20  | [Shouldly pitfalls](#20-shouldly-pitfalls)                                            | `[review]`                   |
| 21  | [Coverage: no floor, review judges](#21-coverage-no-floor-review-judges)              | `[review]`                   |
| 22  | [Tests come first](#22-tests-come-first)                                              | `[review]`                   |
| 23  | [How coverage is collected and read](#23-how-coverage-is-collected-and-read)          | script, runsettings          |
| 24  | [A flaky test is fixed, never worked around](#24-a-flaky-test-is-fixed-never-worked-around) | `[review]`    |
| 25  | [A concurrency guarantee ships with a stress test](#25-a-concurrency-guarantee-ships-with-a-stress-test) | `[review]` |
| 26  | [Benchmarks compare before and after, locally](#26-benchmarks-compare-before-and-after-locally) | `[review]`   |
| 27  | [Samples run as smoke checks, never as the only test](#27-samples-run-as-smoke-checks-never-as-the-only-test) | build; `[review]` |
| 28  | [Assert the whole exception message](#28-assert-the-whole-exception-message)          | `[review]`                   |

## Stack and layout

### 1. The stack

| Purpose            | Package                                                                     |
| ------------------ | --------------------------------------------------------------------------- |
| Test framework     | `xunit.v3.mtp-off`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`  |
| Assertions         | `Shouldly`                                                                  |
| Virtual time, Rx   | `Microsoft.Reactive.Testing` (`TestScheduler`, testable observers)          |

One assertion library; no mixing of assertion styles. Shouldly is permissively licensed and its failure
messages quote the asserted expression.

### 2. xUnit v3 on VSTest

- Reference `xunit.v3.mtp-off`, never plain `xunit.v3` or v2's `xunit`. xUnit v3 defaults to Microsoft
  Testing Platform, and an MTP-enabled project cannot run through the VSTest target that
  `dotnet test --filter`, `--collect` and `--settings` use.
- A v3 test project sets `<OutputType>Exe</OutputType>`, or the build fails.
- The test project imports `Xunit` globally (`<Using Include="Xunit" />` in its project file), since
  xUnit adds no global using and every test file needs it. Other namespaces, Shouldly included, are
  imported in the file that uses them.
- `IAsyncLifetime.InitializeAsync` returns `ValueTask`. Disposal comes from `IAsyncDisposable`,
  implemented explicitly: `async ValueTask IAsyncDisposable.DisposeAsync()`.

### 3. No mocking library until a seam needs one

Guards, actions and observers are delegates or Rx types a test can supply directly, so tests use real
collaborators, lambdas and Rx's testable observers. When a seam genuinely needs a mock, the library is
**NSubstitute**, added to the test project at that point.

### 4. Property and snapshot testing arrive with the feature that needs them

- **Property-based tests** are not part of the baseline. The PRD whose invariants call for them (for
  example "never transition to an unconfigured state") decides; **FsCheck** is the first option to consider.
- **Snapshot tests** use **Verify**, added with the first feature that generates output (diagram export).
  Once in use: prefer one `await Verifier.Verify(content)` over several string assertions; never mix the
  two in one test; snapshots live in a `Snapshots` folder configured in a `[ModuleInitializer]` with
  `Verifier.UseProjectRelativeDirectory("Snapshots")`; machine-specific content is scrubbed there; approve
  by renaming `.received.txt` to `.verified.txt` and commit the verified files.

### 5. One test project, mirroring the library

A single `RxStateMachine.Tests` project, created with the project foundations, before there is code to
test, so the build script's test step runs from the first change. Its folders mirror the library's. A second project is added only when a different kind of test (stress tests, samples) needs its
own setup.

## Naming and structure

### 6. Fixtures and nested classes

The outer class is `<TypeUnderTest>Fixture` in `<TypeUnderTest>Fixture.cs`. Nested classes group the
tests by the method or scenario under test and inherit the outer fixture, which holds the shared setup.

```csharp
public class StateMachineFixture
{
    public class Fire : StateMachineFixture
    {
        [Fact]
        public void Should_Transition_To_Destination_When_Guard_Passes()
        {
        }

        [Fact]
        public void Should_Throw_When_Trigger_Is_Not_Permitted()
        {
        }
    }

    public class CanFire : StateMachineFixture
    {
    }
}
```

**Why.** A failure reads `StateMachineFixture+Fire.Should_Throw_When_Trigger_Is_Not_Permitted`: the type,
the member and the expectation without opening a file. Test Explorer groups each member's tests under one
node.

### 7. Test names

`Should_` followed by sentence-style words separated by underscores, stating the expected outcome and
the scenario. A test name never cites a PRD, ADR, requirement ID or stage. Keep `[Fact]` and `[Theory]`.

### 8. Test order follows the code

Tests within a nested class follow the implementation's logic: guard clauses first, then the branches in
the order they appear.

## Writing a test

### 9. Arrange, act, assert

The three phases are separated by blank lines and never labelled with `// Arrange`, `// Act`,
`// Assert`. A comment in a test explains why the test exists. A test that needs the labels to be
readable is too long: extract a helper or split it.

A blank line separates an assertion from any line that is not an assertion, wherever it appears in the
test. Consecutive single-line assertions may sit together; an assertion that spans lines is separated
from its neighbours by a blank line.

### 10. One behaviour per test; theories for input sets

- Several assertions about one outcome are fine; two behaviours are two tests.
- No conditionals in a test; a test that branches tests different things depending on its input.
- The same behaviour across many inputs is a `[Theory]` with `[InlineData]` or `[MemberData]`, never a
  loop inside one test: a theory reports which case failed.

### 11. Pass the test's cancellation token

`TestContext.Current.CancellationToken` goes to every awaited call that accepts a token (analyzer
xUnit1051). If a fixture declares its own nested `TestContext`, qualify it as
`Xunit.TestContext.Current.CancellationToken`.

### 12. Deterministic and parallel-safe

A test produces the same result on every run, on every machine, in any order. The one exception is a
stress test of a concurrency guarantee ([rule 25](#25-a-concurrency-guarantee-ships-with-a-stress-test)).

- Timed behaviour runs in virtual time on a `TestScheduler`, never with real delays or the wall clock.
- No `Thread.Sleep` or `Task.Delay` to wait for something: await it, or use a deterministic signal.
- No shared mutable or static test state; tests run in parallel and in arbitrary order.
- No real network, file system or other external system.
- Random data is seeded, or avoided.

### 13. Asserting on streams

- **When timing or completion matters**, drive the stream with a `TestScheduler`, record it with
  `scheduler.CreateObserver<T>()`, and compare the recorded notifications:

  ```csharp
  observer.Messages.ShouldBe([OnNext(200, OrderState.Submitted), OnCompleted<OrderState>(300)]);
  ```

- **When only the values matter**, subscribe into a list and assert the values with Shouldly.

### 14. Assert behaviour, not interactions

Assert the outcome a consumer can observe. Verify an interaction (a call received, a callback invoked)
only when the interaction is the behaviour, or its absence is. A negative assertion passes when its
matcher is wrong as well as when the code is right, so pair it with a positive assertion that the same
capture saw something.

### 15. Mock only at seams

When a mock is needed (rule 3): never substitute the type under test, a type the library does not own,
or a pure collaborator, which is used for real. Never add an interface to production code only so a mock
can exist. A subject that needs several mocks to construct is a design finding.

### 16. `InternalsVisibleTo`, never `public`

Tests reach internal types through `InternalsVisibleTo` in the library's project file, never by widening
a type to `public`. `DynamicProxyGenAssembly2` is added only when something internal is first mocked.

## Test code style

### 17. Where test code differs from the C# rules

| Rule in [csharp.md](csharp.md)            | In tests                                           | Mechanism                         |
| ----------------------------------------- | -------------------------------------------------- | --------------------------------- |
| XML documentation (rule 39)               | Not required; a helper gets docs only when its logic is not obvious | `CS1591` off              |
| `ConfigureAwait(false)` (rule 33)         | Not used                                           | `CA2007` off                      |
| `Async` suffix (rule 31)                  | Not used on test methods                           | `[review]`                        |
| Identifier casing (rule 26)               | `Should_` names allowed                            | `IDE1006`, `CA1707` off           |
| `sealed` by default (rule 5)              | Fixture classes, outer and nested, are not sealed; other helpers are | `[review]`        |
| Nested public types                       | Nested fixture classes are the convention          | `CA1034` off                      |

The `.editorconfig` block for test projects carries these and nothing else. Any other analyzer objection
in a test is taken seriously rather than suppressed.

### 18. Fixture member order

A fixture follows the production order ([csharp.md](csharp.md) rule 24), so the nested test classes come
first, before everything else: then shared constants and fields, the constructor and disposal, and last
the shared helpers a test chooses to call. The constructor and disposal stay together.

### 19. Shared helpers on the third use

When setup or assertions repeat a third time, extend a shared helper in the test project instead of
duplicating. A little duplication that keeps a test readable is fine; a reader should not have to
reassemble the scenario from several helper calls to see what broke.

### 20. Shouldly pitfalls

- `ShouldBe` on a collection is order-sensitive; pass `ignoreOrder: true` where order is not the
  behaviour.
- Assert a throw through a lambda, then `ShouldThrow<T>()` (or `ShouldThrowAsync<T>()`), which returns
  the exception for follow-up assertions: `var act = () => machine.Fire(trigger);`.
- `ShouldAllBe` passes on an empty collection; assert the count first where empty would be a false pass.

## Coverage, regressions and flaky tests

### 21. Coverage: no floor, review judges

No coverage number fails the build. Coverage is measured and read for the code a change touched; the aim
is every behaviour and every branch that encodes a decision, including error paths.

Mutation testing is not used. Tests written first (rule 22) and coverage read in review are the checks
on test quality.

### 22. Tests come first

Every change that adds or changes behaviour starts with the tests that describe it, run before the code
is written:

- A test for new or changed behaviour must fail, for the expected reason, before the code makes it pass.
  A test that passes before the change proves nothing about it.
- A bug fix begins with a test that fails for the reason the bug exists.
- A test that fills a coverage gap in behaviour that already holds starts green, and the change says so.

Review cannot see the order code was written in, so a change's description (or its stage report) says
which tests started red and which started green.

### 23. How coverage is collected and read

- **Collector:** Microsoft.CodeCoverage, which `Microsoft.NET.Test.Sdk` already brings in, run as
  `dotnet test --collect "Code Coverage;Format=cobertura"`. It is the engine behind the IDE's "Run with
  coverage", so the IDE and command-line numbers agree. No Coverlet.
- **Report:** ReportGenerator, pinned as a local tool in `.config/dotnet-tools.json` (`dotnet tool
  restore`, no global install). It writes `Summary.txt` (line and branch coverage per class), the same
  summary as Markdown tables in `SummaryGithub.md` (shown by CI, [build.md](build.md) rule 3), an HTML
  report and the merged Cobertura file used to find exact gaps.
- **Entry point:** `coverage.ps1` at the repository root runs the suite with coverage on every target
  framework, merges the results and writes the report to a git-ignored `CoverageReport/` folder;
  `-NoOpen` skips opening the report, for agents and headless shells. The **Coverage** task in
  `.vscode/tasks.json` runs the same script.
- **Configuration:** the coverage run uses `Release`, as the build script does, so it measures the code
  that ships.
- **Scope:** only the `RxStateMachine` assembly is measured, never tests, samples or benchmarks;
  compiler-generated code is excluded, by `coverage.runsettings`. `[ExcludeFromCodeCoverage]` is allowed
  only with a `Justification`, for code that cannot be reached by design.

### 24. A flaky test is fixed, never worked around

A test that passes and fails without a code change is a bug, in the library or in the test, and it is
fixed before other work continues. It is never retried, skipped or deleted to get a green run. Every test
is deterministic (rule 12), so a flaky test most often points to a real race, which a retry or a skip
would hide.

## Stress tests

### 25. A concurrency guarantee ships with a stress test

A feature that makes a concurrency guarantee (for example, that triggers fired from many threads are
processed without lost updates) ships with a stress test that exercises the guarantee on real threads.
It is the one stated exception to rule 12, and only for that purpose:

- Its randomness is seeded, and the seed is written to the test output, so any failure can be replayed.
- A failure is a bug under rule 24, never noise to rerun.

The shape (worker counts, duration, what is asserted, and whether it runs in the default test run) is
decided by the PRD that introduces the concurrent behaviour.

## Benchmarks

### 26. Benchmarks compare before and after, locally

A BenchmarkDotNet project is created by the first PRD that touches a hot path: the transition engine,
guard evaluation or the observable surface. Benchmarks run locally only. A change to a hot path records
a before/after comparison taken on the same machine, in its description or stage report. There is no
stored baseline and no CI threshold, because timings from different machines or runs are not
comparable.

The allocation history, [docs/allocation-history.md](../allocation-history.md), records the allocated bytes of
every benchmark at the end of delivering each PRD that touches a hot path. Entries are newest first: a
dated section saying what changed that may affect the results, then a table of allocated bytes per
benchmark with one column per runtime tested that day. It is kept for reference, never a baseline or a
gate.

The same page opens with one set of representative timings: the mean time of every benchmark, with the
processor, operating system, SDK and date. It is replaced, never added to, whenever an entry is recorded,
because timings from different runs are not comparable. It shows the order of magnitude only, is never a
baseline or a gate, and tells readers to run the benchmarks themselves, because results depend on the
hardware, the runtime and the load.

## Samples

### 27. Samples run as smoke checks, never as the only test

Each sample is a small console app that runs to completion and exits with code 0 when it worked. Every
sample is built and run by the build script, locally and in CI ([build.md](build.md)), so a sample cannot
silently stop working. A sample is not where behaviour is proven: everything a sample shows is also
covered by the test suite.

Each sample has its own `README.md`, a short overview to read before the source: what the sample does, why it
exists (what it demonstrates), its real output with notes on the lines that matter, how to run it and where
to read more. It does not repeat the code or its comments.

The samples area is created with the first sample, by the PRD that ships it, together with the step
that runs it. There is no empty placeholder before then. Each PRD says which samples it ships, if any;
there is no rule that every use case gets one. The samples are indexed in
[samples/README.md](../../samples/README.md): what each does, what it demonstrates and how to run it.

Once the API exists, every code example in a README (the repository's or the package's) is taken from
a sample, so a README never shows code that does not compile and run. Until then, examples are marked
as illustrative. The documentation check fails when a part of a C# example in either readme (the lines
between blank lines) is not found, line for line, in a sample; whole-line comments are ignored, so an
excerpt may be commented for its readme.

## Assertions

### 28. Assert the whole exception message

When an exception's message is deterministic, the test asserts the whole message with `ShouldBe`, never
fragments of it with `ShouldContain`:

```csharp
exception.Message.ShouldBe(
    "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
    "Configure every state before firing.");
```

A message the BCL completes keeps its suffix, such as ` (Parameter 'destinationState')` on an
`ArgumentException`. Only a message with a part the test does not control is asserted in fragments, and
the test says which part that is.

**Why.** The test shows the reader exactly what a consumer will see, and it fails when any part of the
message changes, not only the words it happened to pick out.
