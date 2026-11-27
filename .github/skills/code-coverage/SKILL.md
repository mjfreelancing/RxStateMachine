---
name: code-coverage
description: Measure test coverage of the RxStateMachine library, find uncovered lines and branches in changed code, close them with targeted tests, and summarize. Use when asked to run coverage, find coverage gaps, or after adding tests for a change.
---

# Code Coverage

Use coverage to find gaps in the code that was added or changed, then close them with targeted tests.

## The command

The coverage command, its output location and whether any floor applies are defined in `Running things`
and `Quality gates` in `.github/copilot-instructions.md`. If coverage is not defined there yet, say so
and ask the human how they want it measured; do not add a coverage package or tool on their behalf.

## Procedure

1. Run the coverage command. Coverage runs the whole suite, so it is slow; use targeted `run-tests` runs while iterating.
2. Confirm the run and report generation succeeded. If it fails, report the root cause before proposing fixes.
3. Read the summary for line and branch coverage of the library assembly and of the classes the change touched.
4. For those classes, open the detailed report (Cobertura XML or equivalent) and list lines with no hits and branches below 100%.
5. Add targeted tests for each gap with the `dotnet-unit-test` skill, re-run, and confirm.
6. Report: the artifact location, coverage for the changed classes, any remaining gaps with the reason each cannot be reached, and any warnings or missing artifacts.

Judge coverage of the changed code, not the overall percentage. Do not add assertion-free tests to raise
a number or chase unrelated classes. Code that no test can reach is a defect to report, not a gap to
paper over.
