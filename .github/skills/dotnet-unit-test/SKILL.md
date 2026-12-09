---
name: dotnet-unit-test
description: Create or update .NET unit tests for RxStateMachine library code with deterministic setup and behaviour-focused assertions, including virtual-time tests for timed and stream-ordering behaviour. Use when adding tests for a change, closing a coverage gap, or writing a regression test for a bug.
argument-hint: "[class or file under test]"
---

# .NET Unit Test

Conventions: `.github/instructions/dotnet-tests.instructions.md` and any rule document it cites in
`docs/standards/`.

**Before the conventions are settled.** If that instruction file still says no conventions are settled,
the test framework, assertion and mocking libraries, project layout and naming have not been chosen.
Stop and ask the human; do not pick a framework or add a package on their behalf. The candidates are
listed in `docs/planning-capture.md`.

## Procedure

1. Identify the code under test and the test project that owns it. If no suitable test project exists, ask where it should go.
2. Follow the fixture, naming and assertion conventions in the rule file.
3. Assert behaviour a consumer can observe — returned transitions, stream emissions and their order, exceptions and their messages — not private state or call counts on internals.
4. Use deterministic setup. Timed behaviour, scheduling and stream ordering run in virtual time (an Rx `TestScheduler` or equivalent): no real delays, no wall-clock time, no reliance on thread timing.
5. For changed behaviour, run the new test before implementing and confirm it fails for the expected reason. For a coverage gap in behaviour that already holds, confirm it passes and say so.
6. Run the smallest scope first, then broaden — the `run-tests` skill has the commands.
7. Never cite a PRD, ADR, requirement ID or stage in a test name, comment or file.
