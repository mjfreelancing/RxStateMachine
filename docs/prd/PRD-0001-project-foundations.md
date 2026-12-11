# Project Foundations PRD

**Status:** Complete
**Priority:** High
**Last Updated:** 2026-12-11
<!-- **Amended:** <yyyy-mm-dd> — <count> amendments, see [Amendments](#amendments). Uncomment only once the document is Complete and a later change has overtaken it. -->
**Feature ID:** 0001
**Discovery:** complete
**Builds on:** nothing
**Scope:** An empty but complete library. Foundations creates the library and test projects, the
repository-wide build files, the build and coverage scripts, the CI workflow, the package metadata,
readme and icon, `CHANGELOG.md`, `SECURITY.md` and the repository settings, so the agreed conventions are
checked mechanically from the first change, on Ubuntu and Windows. It ships no state machine type and no
public API: those start with Core transitions. It does not create the release workflow (made when the
first release is prepared), the samples area (made with the first sample), the benchmark project (made
by the first PRD that touches a hot path), or any test library beyond the agreed stack, and it publishes
nothing to nuget.org.

## Problem Statement

Every engineering convention for the library is agreed, but none of it exists outside prose. There is no
project to build, so nothing enforces the rules: warnings as errors, the analyzer set, public API
tracking, XML documentation completeness, formatting, vulnerable-dependency checks, package validation and
the test stack are all promises that only review can keep. `docs-check` is in the definition of done, yet
nothing runs it unless a person remembers to.

If the first behaviour feature also had to create the build, CI and packaging, its review would mix engine
design with plumbing, and the first time a rule was mechanically checked would be on the code it was
meant to govern.

## Actors

| Actor        | Definition                                                     | What it can do or cause                                          |
| ------------ | -------------------------------------------------------------- | ---------------------------------------------------------------- |
| Maintainer   | The repository owner                                           | Merges pull requests, changes repository settings, approves the icon |
| Contributor  | Anyone changing the repository, a person or an agent           | Runs the build and coverage scripts locally; opens pull requests |
| CI           | The GitHub Actions workflow                                    | Runs the build script on every push to `main` and pull request; reports the build, coverage and audit |

## Terms

- **Build check** — the CI jobs that run the build script on Ubuntu and Windows. The `main` ruleset requires them.
- **Audit check** — the CI job that runs the build script's audit mode, where NuGet Audit's warnings are errors. Not required to merge (build.md rule 10).
- **Empty library** — the library project with no types, so its public API files list nothing.

## Requirements

### A. Layout

- **A1.** The library lives in `src/RxStateMachine/` and its tests in `tests/RxStateMachine.Tests/`. Every top-level folder name is lowercase (`docs/` and `resources/` already are); folders added later, such as `samples/` and `benchmarks/`, follow suit.
- **A2.** A solution file `RxStateMachine.slnx` at the repository root holds both projects.

### B. The library project

- **B1.** The library targets `net10.0;net11.0` ([ADR-0001](../adr/ADR-0001-the-library-targets-net10-and-above.md)).
- **B2.** It contains no types. `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` exist and list no members (apart from any header the analyzer requires), and the public API analyzer runs on the library (packaging.md rule 3).
- **B3.** It references System.Reactive with 7.0.0 as the minimum version (packaging.md rule 2), although no code uses it yet.
- **B4.** It grants `InternalsVisibleTo` to `RxStateMachine.Tests` (testing.md rule 16).
- **B5.** It sets `IsAotCompatible` (packaging.md rule 7).
- **B6.** It is not strong-name signed.
- **B7.** Implicit usings are enabled and `LangVersion` is not set, so each target compiles with its default C# version; the `net10.0` build rejects syntax newer than C# 14.

### C. The package

- **C1.** Packing produces `RxStateMachine` version `0.1.0` with: the MIT license expression; `Authors` and `Copyright` `Malcolm Smith`; the description "A generic, type-safe, observable-first state machine library for .NET, built on System.Reactive."; the tags `state-machine fsm reactive rx observable`; the repository URL as both project and repository URL; the package readme; and the icon.
- **C2.** The package readme is `src/RxStateMachine/README.md`. It says what the library is, that it is in development with no API yet, how to install it, and links elsewhere, every link absolute (packaging.md rule 1). It has no quick start; the first PRD that ships public API adds one, taken from a sample (testing.md rule 27).
- **C3.** The icon is `resources/icon.png`: a square 128×128 PNG under 1 MB, made by an agent from `resources/RSM-SOURCE.png` and approved by the maintainer before the PRD completes.
- **C4.** Builds are deterministic; CI builds set `ContinuousIntegrationBuild`; SourceLink links the binaries to their commit; each pack also produces a `.snupkg` (packaging.md rule 4).
- **C5.** Every pack runs package validation. There is no baseline version yet, and the pack says so (packaging.md rule 5).

### D. Repository-wide build files

- **D1.** `Directory.Build.props` sets, once for every project: `AnalysisLevel` `latest-recommended`, `Nullable`, `TreatWarningsAsErrors`, `WarningsNotAsErrors` (the style tier and NuGet Audit's `NU1900`–`NU1905`), `EnforceCodeStyleInBuild`, `ImplicitUsings` and the single `Version`. The library also generates its XML documentation file. No project sets its own analysis level (build.md rule 11).
- **D2.** `Directory.Packages.props` sets the version of every package used by any project; project files list packages without versions (packaging.md rule 6).
- **D3.** `global.json` pins the .NET SDK to the 11.0 line with `rollForward: latestFeature` (build.md rule 12).
- **D4.** `.editorconfig` gains the test-project block of testing.md rule 17, carrying those relaxations and nothing else.

### E. The test project

- **E1.** `tests/RxStateMachine.Tests` targets the same frameworks as the library, uses the agreed stack (`xunit.v3.mtp-off`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, Shouldly, Microsoft.Reactive.Testing) and sets `OutputType` `Exe` (testing.md rules 1–2).
- **E2.** It contains no tests, and a test run with no tests passes.

### F. The build script

- **F1.** `build.ps1` at the repository root, run with no arguments, performs in order: restore; build of every target with warnings as errors; the test suite on every target; the formatting check (`dotnet format --verify-no-changes`); `docs-check` and its Pester tests; pack with package validation.
- **F2.** Every step uses the `Release` configuration, tests included.
- **F3.** `build.ps1 -Audit` performs only the audit: a restore in which NuGet Audit's warnings (`NU1900`–`NU1905`) are errors. In an ordinary run they stay warnings (build.md rule 10).
- **F4.** The script takes no other options.
- **F5.** When a step fails, the script exits with a non-zero code and its output says which step failed.
- **F6.** Before running the Pester tests the script checks that Pester 5 is installed. If it is not, the script fails with a message saying how to install it. It never installs anything itself.

### G. Coverage

- **G1.** `coverage.ps1` at the repository root runs the suite with coverage on every target, merges the results and writes the report to `CoverageReport/`, which git ignores; `-NoOpen` skips opening the report (testing.md rule 23).
- **G2.** Only the `RxStateMachine` assembly is measured, through a committed `.runsettings` file; ReportGenerator is pinned in `.config/dotnet-tools.json`; a VS Code task runs the same script.

### H. Continuous integration

- **H1.** One workflow runs on every push to `main`, every pull request targeting `main` and on demand (build.md rule 5).
- **H2.** The build check runs `build.ps1` on Ubuntu and on Windows, each on a pinned runner image version (the newest available when the workflow is written).
- **H3.** The Ubuntu build job also runs `coverage.ps1 -NoOpen`, writes the line and branch summary to the job summary and uploads the HTML report as an artifact (build.md rule 3). The Windows job does not run coverage.
- **H4.** A separate audit job runs `build.ps1 -Audit` on Ubuntu only.
- **H5.** CI installs the SDK from `global.json` and the runtime of every other target, so each test leg runs (build.md rule 12).
- **H6.** The workflow follows build.md rules 7–9: a plain-language comment at the top, a readable name for every step, only GitHub-owned actions pinned to full commit SHAs, `permissions: contents: read`, superseded pull request runs cancelled, NuGet packages cached through `actions/setup-dotnet`.
- **H7.** The workflow uses no secrets and uploads no package. No automated dependency updates (such as Dependabot) are configured.

### I. Repository files and settings

- **I1.** `CHANGELOG.md` exists in Keep a Changelog format with an empty `Unreleased` section (release.md rule 3).
- **I2.** `SECURITY.md` says to report vulnerabilities privately through GitHub's private vulnerability reporting, and that only the latest published version receives security fixes (release.md rule 4).
- **I3.** Private vulnerability reporting is turned on for the repository.
- **I4.** A ruleset on `main` requires a pull request and both build-check jobs to pass before merging, requires no approving review, does not require the audit check, blocks direct pushes, and allows squash as the only merge method (build.md rule 6, workflow.md rule 1).
- **I5.** The root `README.md` shows a CI status badge, a NuGet version badge (which shows "not found" until the first release) and the license badge, and its status says "in development" rather than "in planning".
- **I6.** build.md gains a "Repository settings" section listing each setting that cannot live in a file (the `main` ruleset, private vulnerability reporting and, later, trusted publishing) and the rule that needs it.
- **I7.** The documents that describe running or finding things are brought up to date; see [Effect on Earlier Documents](#effect-on-earlier-documents).

### J. Acceptance

- **J1.** One documented command builds and tests every target on a fresh clone.
- **J2.** The first CI run on the empty library is green on every target.
- **J3.** Each of these turns the build check red on its own: an undocumented public member, a public API change not recorded in the public API files, a formatting violation, an analyzer warning and a broken documentation link. A vulnerable dependency turns only the audit check red (build.md rule 10).

## Edge Cases

- **K1.** The first run on the empty library, locally and in CI — green.
- **K2.** A pull request from a fork — builds and tests without any secret.
- **K3.** A machine missing the runtime of a target framework — the test step fails with a message naming the missing runtime.
- **K4.** An undocumented public member, or a public member missing from the public API files — the build fails.
- **K5.** A build with no network access to the vulnerability source — the build still passes; `NU1900` is reported as a warning, and only `-Audit` fails (build.md rule 10).
- **K6.** A machine without Pester 5 — the build script fails before the Pester step with the install message of F6.

## Requirement Coverage

The feature delivers no library behaviour, so it is proven by running the scripts and CI, and by the
gate checks of the Manual Test Plan.

| Requirement | Met by | Verified by |
| ----------- | ------ | ----------- |
| A1, A2 | `src/RxStateMachine/`, `tests/RxStateMachine.Tests/`, `RxStateMachine.slnx` | Inspection; MT A1 |
| B1–B7 | `src/RxStateMachine/RxStateMachine.csproj`, the empty `PublicAPI.*.txt`, `Directory.Build.props` | Inspection; MT A1, B1, B2 |
| C1, C2, C4, C5 | The package properties in the library project and `Directory.Build.props`; `src/RxStateMachine/README.md` | MT C1 |
| C3 | `resources/icon.png` | MT C2 |
| D1–D4 | `Directory.Build.props`, `Directory.Packages.props`, `global.json`, the `.editorconfig` test-project block | Inspection; MT A1, B4 |
| E1, E2 | `tests/RxStateMachine.Tests/RxStateMachine.Tests.csproj` | MT A1 |
| F1–F6 | `build.ps1` | MT A1, A2, A5, B3, B5, B6; F4 by inspection |
| G1, G2 | `coverage.ps1`, `coverage.runsettings`, `.config/dotnet-tools.json`, `.vscode/tasks.json`, `.gitignore` | MT A3 |
| H1–H7 | `.github/workflows/ci.yml` | MT A4; inspection of the workflow |
| I1, I2 | `CHANGELOG.md`, `SECURITY.md` | Inspection |
| I3, I4 | Repository settings, listed in build.md rule 14 | MT C3, C4 |
| I5–I7 | `README.md`; build.md rule 14; the documents in [Effect on Earlier Documents](#effect-on-earlier-documents) | Inspection; `docs-check` |
| J1, K1 | `build.ps1` | MT A1 |
| J2 | `.github/workflows/ci.yml` | MT A4 |
| J3, K4 | The build settings, the public API analyzer, the formatting and `docs-check` steps, the audit mode | MT B1–B6 |
| K2 | `.github/workflows/ci.yml` references no secret | Inspection |
| K3 | The test step | MT A6 |
| K5 | `WarningsNotAsErrors` with `NU1900`–`NU1905`; the audit mode | MT A7 |
| K6 | The prerequisite check in `build.ps1` | MT A5 |

## Out of Scope

- Any state machine type, behaviour or public API — Core transitions and the feature briefs after it.
- The release workflow, trusted publishing and the release dry run — created when the first release is prepared (release.md rule 5).
- Publishing to nuget.org, including reserving the package ID — the first release.
- The quick start in the package readme — the first PRD that ships public API.
- The samples area and its build-script step — the PRD that ships the first sample (testing.md rule 27).
- The benchmark project — the first PRD that touches a hot path (testing.md rule 26).
- NSubstitute, FsCheck and Verify — the feature that first needs each (testing.md rules 3–4).
- Any runtime dependency other than System.Reactive, including dependency-injection helpers — the PRD that needs it (packaging.md rule 2).
- Automated dependency updates — not agreed; actions and packages are updated by hand (build.md rule 8).
- Uploading the package from CI — the release workflow.

## Known Risks and Accepted Limitations

- **The test and coverage steps check nothing yet** — the test project is empty until Core transitions adds code. Accepted so every step exists and runs from the first change, as decided in discovery.
- **A failing audit check can go unnoticed** — it never blocks a merge and does not make `main` red. Accepted so a new advisory never blocks unrelated work (build.md rule 10).
- **The NuGet badge shows "not found"** until the first release. Accepted so it cannot be forgotten.
- **Pinned runner images retire** — when GitHub retires a pinned image, CI fails until the workflow names a newer one. Accepted, as with the pinned SDK: images change only by a deliberate edit.
- **`net11.0` is a standard-term release** and leaves support 18 months after release, when the target list must change (ADR-0001).

## Assumptions

- The .NET 11 SDK and runtime are released and installable by `actions/setup-dotnet` on GitHub's runners.
- System.Reactive 7.x and Microsoft.Reactive.Testing 7.x are published and support `net10.0` and `net11.0`.
- A VSTest run of an xUnit v3 project with no tests exits successfully, and the coverage collector produces a (empty) report for an assembly with no executed code. If either is false, delivery stops and asks rather than adding a placeholder test.

## Decisions Carried Into This Document

No decision here passes the ADR significance test: none constrains the engine or the public contract,
and the packaging and build conventions are recorded in rule documents, as agreed for this repository.

| Decision | Resolution | ADR |
| -------- | ---------- | --- |
| When the test project and coverage tooling are created | With the foundations, empty | — |
| Package ID | `RxStateMachine` is free on nuget.org (checked 2026-12-09) | — |
| Folder layout and casing | `src/`, `tests/`, and every top-level folder lowercase, `docs/` and `resources/` renamed before delivery. Rejected: PascalCase everywhere, which is unusual for .NET; mixed casing, which is easy to misspell on case-sensitive Linux | — |
| Solution format | `.slnx` | — |
| Package references before code uses them | All added now | — |
| Implicit usings | Enabled | — |
| C# language version | `LangVersion` unset | — |
| Strong-name signing | Not signed | — |
| Starting version | `0.1.0` | — |
| Package metadata | As in C1 | — |
| Package readme location and content | `src/RxStateMachine/README.md`; no quick start until there is an API | — |
| Package icon | Agent-made from `RSM-SOURCE.png`, maintainer-approved. Rejected: maintainer-supplied, as the maintainer preferred to review an agent-made icon; cropped from `RSM.png`, a wide logo that does not read at icon size | — |
| Script names and location | `build.ps1` and `coverage.ps1` at the root | — |
| Build script options | `-Audit` only | — |
| `docs-check` in the build | A step, with its Pester tests | — |
| Missing Pester | Fail with install instructions | — |
| Build configuration | `Release` throughout | — |
| Runner images | Pinned versions | — |
| Where coverage and audit run in CI | Ubuntu only | — |
| Package upload from CI | None | — |
| Automated dependency updates | None | — |
| First changelog entry | Empty `Unreleased` | — |
| Supported versions in `SECURITY.md` | Latest published version only | — |
| README badges and status | CI, NuGet and license badges; "in development". Rejected: the NuGet badge left to the first release, as it could be forgotten; no change until the first release | — |
| Where repository settings are recorded | A section in build.md | — |
| Merge method | Squash only, enforced by the `main` ruleset. Rejected: repository-wide merge settings, which apply to every branch; review only, which a wrong merge-button choice slips past | — |
| How each gate is proven | The Manual Test Plan, run locally by an agent, each violation reverted | — |
| Edge cases and acceptance criteria from the original brief | Adopted as K1–K4 and J1–J3 | — |

## Effect on Earlier Documents

No PRD is Complete and ADR-0001 stays true; its Confirmation is met by B1 and E1. These rule documents
and guides change, written during delivery:

| Document | What changes | Amendment |
| -------- | ------------ | --------- |
| [build.md](../standards/build.md) | Rule 1: the script is `build.ps1` at the root, runs in `Release`, gains the `docs-check` and Pester step and the Pester 5 check. Rule 2: pinned runner image versions. Rules 3 and 10: coverage and the audit run on Ubuntu only. Rule 9: the NuGet cache key hashes `Directory.Packages.props` and `global.json`, as there are no lock files. Rule 12: the Visual Studio version the pinned SDK needs, since an older one cannot load it. Rule 13: samples and benchmarks generate their documentation file in `obj/` only, as the test project does, so unused usings are still reported. A new "Repository settings" section (I6) | (rewrite) |
| [packaging.md](../standards/packaging.md) | The package is not strong-name signed; the package readme and icon locations | (rewrite) |
| [csharp.md](../standards/csharp.md) | The build-settings paragraph under "Enforcement tags" gains `ImplicitUsings`, and its "Until then" sentence goes once the settings exist | (rewrite) |
| [testing.md](../standards/testing.md) | Rule 2: the test project imports `Xunit` globally. Rule 23 says coverage runs in `Release` and names `coverage.ps1` | (rewrite) |
| [workflow.md](../standards/workflow.md) | Rule 3's "Until the build script exists" sentence goes | (rewrite) |
| [AGENTS.md](../../AGENTS.md) | The layout paragraph, "Running things" and "Quality gates" describe the real commands | (rewrite) |
| [docs/README.md](../README.md) | A row for the package readme | (rewrite) |
| [.github/AGENT-GUIDE.md](../../.github/AGENT-GUIDE.md) (formerly `.github/README.md`) and the instruction files' `applyTo` globs | Reviewed against the real layout, as `.github/README.md` says. The file is renamed to `.github/AGENT-GUIDE.md`, because GitHub shows a README there to visitors in place of the root `README.md` | (rewrite) |
| [README.md](../../README.md) | Badges and status (I5) | (rewrite) |
| [docs-check README](../../.github/scripts/docs-check/README.md) | Its "no CI yet, so it is run by hand" sentence becomes: the build script and CI run it | (rewrite) |

## Open Questions

- **Does CA2200 already enforce part of csharp.md rule 38?** Rule 38's "`throw;`, never `throw ex;`" is
  tagged `[review]`, but analyzer CA2200 reports `throw ex;` and is believed to be on as a warning by
  default, which `TreatWarningsAsErrors` makes an error. Closed in delivery by MT B7: if the build fails,
  that part of rule 38 is retagged `[error]` CA2200.
  **Answered:** yes. `throw exception;` in a catch block fails the build with `CA2200` on both targets
  (MT B7), and csharp.md rule 38 is retagged `[error]` CA2200 for `throw ex;`.

## Manual Test Plan

Run by an agent at the end of delivery, locally, and reported to the maintainer, as decided in
discovery. Each violation is made in the working tree, checked, and reverted before the next; nothing is
pushed. CI runs the same script, so a local failure is the CI failure. The steps that need the GitHub
web interface (C3, C4) and the icon approval (C2) are the maintainer's.

### Setup

1. Install the .NET 11 SDK and the .NET 10 runtime; confirm Pester 5 is installed.
2. Make a fresh clone of the delivery branch into a temporary folder, named **the clone** below.

### A. Green runs

- **A1 — Build from a fresh clone.** In the clone, run `./build.ps1`.
  Expected: every step runs (restore, build, tests on both targets with no tests found, formatting, `docs-check` and Pester, pack) and the script exits 0.
- **A2 — Audit.** Run `./build.ps1 -Audit`.
  Expected: exits 0 with no advisory reported.
- **A3 — Coverage.** Run `./coverage.ps1 -NoOpen`.
  Expected: `CoverageReport/` holds `Summary.txt` and an HTML report covering only `RxStateMachine`; `git status` shows the folder ignored.
- **A4 — First CI run.** Open the delivery pull request.
  Expected: both build jobs and the audit job pass; the Ubuntu job summary shows the coverage summary and the report artifact is attached; the Windows job runs no coverage.
- **A5 — Pester missing.** Run `./build.ps1` with Pester 5 hidden from the session (for example, `PSModulePath` limited to a folder without it).
  Expected: the script fails before the Pester step with a message saying how to install Pester 5, and installs nothing.
- **A6 — Missing target runtime.** Run the test step where the .NET 10 runtime cannot be found (for example, with `DOTNET_ROOT` pointing at an install that lacks it).
  Expected: the script fails and the output names the missing runtime.
- **A7 — No vulnerability source.** Run `./build.ps1` with the vulnerability source unreachable (for example, an `auditSources` entry pointing at an unreachable address in a temporary `NuGet.config`).
  Expected: the build passes with `NU1900` as a warning; `./build.ps1 -Audit` fails.

### B. Each gate fails on its own

- **B1 — Undocumented public member.** Add a public type with no XML documentation (recorded in the public API files).
  Expected: the build step fails with `CS1591`.
- **B2 — Unrecorded public API.** Add a documented public type without updating the public API files.
  Expected: the build step fails with the public API analyzer's error.
- **B3 — Formatting.** Mis-indent a line in a file that otherwise builds.
  Expected: the formatting step fails.
- **B4 — Analyzer warning.** Add an unused private parameter or another rule csharp.md marks `[error]`.
  Expected: the build step fails.
- **B5 — Vulnerable dependency.** Reference a package version with a known advisory.
  Expected: `./build.ps1` passes with the advisory as a warning; `./build.ps1 -Audit` fails.
- **B6 — Broken documentation link.** Add a relative link to a missing file in a document under `docs/`.
  Expected: the `docs-check` step fails.
- **B7 — `throw ex;`.** Add an internal method that catches and rethrows with `throw ex;`.
  Expected: recorded either way; if the build fails with `CA2200`, retag that part of csharp.md rule 38.

### C. Package and repository

- **C1 — Package contents.** Open the `.nupkg` from A1.
  Expected: the metadata of C1, the readme, the icon, the license expression and a dependency on System.Reactive (≥ 7.0.0) for both targets; a matching `.snupkg` beside it.
- **C2 — Icon.** The maintainer views `resources/icon.png` at full size.
  Expected: approved.
- **C3 — Security reporting.** On the repository's Security tab.
  Expected: "Report a vulnerability" is offered.
- **C4 — Ruleset.** Review the `main` ruleset; try a direct push to `main` from a scratch commit, if the maintainer wants it proven.
  Expected: the settings match I4; a direct push is rejected.

### Cleanup

- Delete the clone and any temporary `NuGet.config`; confirm every violation from B1–B7 was reverted.

### Results

Run on 2026-12-11 against `645b076`, the head of pull request #2, in a fresh clone of the delivery
branch, on Windows with the .NET 11.0.101 SDK and Pester 5.9.1. Each violation was reverted before the
next, and the clone was deleted after.

| ID    | Scenario                          | Result | Notes |
| ----- | --------------------------------- | ------ | ----- |
| A1–A7 | Green runs and environment checks | Pass   | A1: every step, exit 0. A2: audit passed. A3: report with 0 assemblies, folder ignored. A4: CI run 48667111397 green on all three jobs, the coverage table on the run's page, the Windows coverage steps skipped, the `coverage-report` artifact attached (maintainer). A5: fails at "Check prerequisites" with the install command. A6: the test step fails naming `Microsoft.NETCore.App` 10.0.0, run directly with `dotnet test --no-build` against an install holding only the .NET 11 runtime. A7: the build passes with `NU1900` and `NU1905` as warnings; `-Audit` fails on both |
| B1–B7 | Each gate fails on its own        | Pass   | B1 `CS1591`, B2 `RS0016`, B4 `IDE0060`, B7 `CA2200`, each at "Build"; B3 at "Check formatting"; B5 passes with `NU1903` as a warning and `-Audit` fails; B6 at "Check documentation" |
| C1–C4 | Package and repository            | Pass   | C1: the `.nupkg` from the final build carries every C1 field, the readme, the icon, the MIT expression and System.Reactive 7.0.0 for both targets, with a `.snupkg` holding both PDBs. C2: icon approved 2026-12-10. C3: "Report a vulnerability" offered (maintainer). C4: the ruleset matches build.md rule 14 (maintainer); the direct-push test was not run, by the maintainer's choice |

## Amendments

Append-only, oldest first. The text above is this document as approved; read it through these entries.
Each entry: `### AM-n — <yyyy-mm-dd> — <Superseded | Obsoleted | Corrected | Clarified>`, then what
changed, which requirement IDs it affects, and the PRD or ADR that caused it.

None.

## Verification Evidence

Each fault was injected on 2026-12-11 against the finished change (`645b076`), one at a time, in a
fresh clone, and `build.ps1` was run; each was reverted and the clone checked clean before the next.
The same faults were first proven while each stage was delivered.

### Deliberately broken, one at a time

| Fault introduced | What the suite answered | Verdict |
| ---------------- | ----------------------- | ------- |
| A public type with no XML documentation, recorded in the public API files | Fails at "Build" with `CS1591` | Proved (B1, K4) |
| A documented public type missing from the public API files | Fails at "Build" with `RS0016` | Proved (B2, K4) |
| A mis-indented line in a class that otherwise builds | Fails at "Check formatting" (`WHITESPACE`) | Proved (B3) |
| An unused parameter in an internal method | Fails at "Build" with `IDE0060` | Proved (B4) |
| `throw exception;` in a catch block | Fails at "Build" with `CA2200` | Proved (B7) |
| Newtonsoft.Json 12.0.1, which has a known advisory, in the test project | `build.ps1` passes with `NU1903` as a warning; `build.ps1 -Audit` fails at "Audit" with `NU1903` | Proved (B5, F3) |
| A broken relative link in a document under `docs/` | Fails at "Check documentation" | Proved (B6) |
| Pester 5 hidden from the session, Pester 3.4 still visible | Fails at "Check prerequisites" with the install command; nothing installed | Proved (A5, F6, K6) |
| The vulnerability source unreachable (a temporary `NuGet.config`) | `build.ps1` passes with `NU1900` and `NU1905` as warnings; `-Audit` fails on both | Proved (A7, K5) |
| The .NET 10 runtime missing | The test step fails naming `Microsoft.NETCore.App` 10.0.0 | Proved (A6, K3) |
| `resources/icon.png` removed | Fails at "Pack" with `NU5019` | Proved (C3) |
| The test-project block of `.editorconfig` disabled, with a scratch test using `Should_` names, no XML docs and no `ConfigureAwait` | `CA1707`, `CA2007` and `CS1591` reported; with the block in place they are not, and an unused `using` still fails with `IDE0005` | Proved while delivering, not repeated (D4) |

### What the evidence cannot show

- The faults were run on Windows only. CI runs the same script on Ubuntu, but no fault was injected there; the first CI run shows only the green path on both systems.
- The missing-runtime check (A6) ran the build script's test command directly, `dotnet test --no-build`, against a trimmed install, because that install lacked the targeting packs a full `build.ps1` run needs. It shows the test step's answer, not the whole script's.
- A pull request from a fork (K2) was not opened. That it needs no secret is shown by inspection of the workflow only.
- A direct push to `main` was not attempted; the ruleset is shown by the maintainer's review of its settings (C4).
- The library has no code, so the test and coverage steps prove only that they run: the coverage report lists 0 assemblies and no test is found.
- The `.editorconfig` test-project relaxations were proven while delivering and not repeated against the finished change.
- The `/_/` source paths of a CI build (`ContinuousIntegrationBuild`) and the SourceLink map in the symbols were proven while delivering, with `GITHUB_ACTIONS` set locally; they were not inspected in a package built by CI, which uploads none.
