---
name: run-tests
description: Run the RxStateMachine test suite — all target frameworks, one framework, one project or a filter — and summarize failures. Use when asked to run tests, check the build is green, or verify a change.
argument-hint: "[all | <project>] [framework] [filter]"
---

# Run Tests

Start with the smallest relevant scope, then broaden. Scope from the user input if given; otherwise run
the full suite.

## Commands

The solution name, test projects and any repository script are defined in `Running things` in
`.github/copilot-instructions.md`. Use those first. If that section still says the commands are not
defined, there is no solution yet: say so and stop.

These `dotnet` CLI forms apply once a solution exists. Run them from the repository root unless
`Running things` says otherwise.

| Scope                   | Command                                                                              |
| ----------------------- | ------------------------------------------------------------------------------------ |
| Full suite, all targets | `dotnet test <solution> -c Debug --nologo --verbosity minimal`                       |
| One target framework    | add `-f <tfm>` (for example `-f net10.0`) to a project command                        |
| One test project        | `dotnet test <path>/<Project>.csproj -c Debug --nologo --verbosity minimal`          |
| Targeted                | add `--filter "FullyQualifiedName~<FixtureOrTestName>"` to a project command          |

A multi-targeted test project runs once per target framework. A failure on only one target is a
compatibility defect, not a flaky test — report which target failed.

## Rules

1. If tests fail, summarize the failing tests, the target framework and the root messages before proposing or applying fixes.
2. If the user asked for fixes, proceed right after that summary.
3. If tests pass, return concise totals per target framework and stop.
4. A test that fails intermittently is reported as flaky with its evidence; it is never retried until green or skipped.
