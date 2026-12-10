# TASKS — PRD-0001 Project foundations

> Temporary delivery plan. Merged into `main` once approved, so its history keeps the plan as approved;
> deleted when the PRD is Complete.

- PRD: `docs/prd/PRD-0001-project-foundations.md`
- Status: In Progress
- Started: 2026-12-09
- Progress: 33/43
- Package versions: each package the PRD does not pin takes its latest stable version when its stage starts, named in the stage report. System.Reactive stays at 7.0.0 (B3).

## How "tests first" applies here

This PRD delivers build infrastructure, not library behaviour, and its test project stays empty (E2).
Each stage therefore starts with a **Checks** sub-task that writes down, before any file is created,
the results that prove the stage: the green run it must produce and the faults that must turn it red.
After the stage is green, each fault is injected one at a time in the working tree, its result is
recorded in the stage notes, and it is reverted. Those records feed the PRD's Verification Evidence at
close. A check that cannot run until the change is pushed (the first CI run) is named, and left to the
Manual Test Plan.

## Try-it checkpoints

| After   | What can be tried, and how |
| ------- | -------------------------- |
| Stage 1 | `dotnet build RxStateMachine.slnx -c Release` builds the empty library for `net10.0` and `net11.0` with no warnings. Add a public class to see the documentation and public API gates fail. |
| Stage 2 | `dotnet test RxStateMachine.slnx -c Release` runs the empty test project on both targets and passes. |
| Stage 3 | `dotnet pack src/RxStateMachine -c Release` produces `RxStateMachine.0.1.0.nupkg` and `.snupkg`; open the `.nupkg` to see the metadata, readme and icon. |
| Stage 4 | `./build.ps1` runs every step and exits 0; `./build.ps1 -Audit` runs the audit alone. |
| Stage 5 | `./coverage.ps1` (or the VS Code task) opens a report covering only `RxStateMachine`. |
| Stage 6 | Nothing runs locally. The workflow can be read; it first runs when the branch is pushed and a pull request is opened. |
| Stage 7 | The documents describe the real commands; `docs-check` passes. |

## Stage 1 — Library project and repository-wide build settings

- Goal: the empty library builds on both targets with every agreed build setting, and the compiler and analyzer gates fail when broken.
- Touches: `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `src/RxStateMachine/RxStateMachine.csproj`, `src/RxStateMachine/PublicAPI.Shipped.txt`, `src/RxStateMachine/PublicAPI.Unshipped.txt`, `RxStateMachine.slnx`
- Validation: `dotnet build RxStateMachine.slnx -c Release` (green, no warnings), then the injected faults below
- Progress: 7/7 complete
- Notes: The style tier in `WarningsNotAsErrors` is the set of rules csharp.md tags `[warning]`, plus `NU1900`–`NU1905`. System.Reactive is pinned at 7.0.0, its minimum (B3). The public API analyzer is a build-time package, `PrivateAssets="all"`.
- Versions: SDK 11.0.101 under `global.json` 11.0.100 (`latestFeature`); System.Reactive 7.0.0; Microsoft.CodeAnalysis.PublicApiAnalyzers 5.6.0 (latest stable). The public API files hold only `#nullable enable`, which the analyzer needs to track nullability; it finds them without an explicit `AdditionalFiles` entry.
- Results (2026-12-09, each fault in a scratch `src/RxStateMachine/Fault.cs`, reverted after):

  | Fault | Build answered | Verdict |
  | ----- | -------------- | ------- |
  | None: the empty library | Green on `net10.0` and `net11.0`, 0 warnings; `dotnet format --verify-no-changes` exit 0; `docs-check` OK | Proved |
  | Documented public type, not in the public API files (MT B2) | `RS0016` for the type and its constructor, both targets | Proved |
  | The same type recorded in `PublicAPI.Unshipped.txt` | Green, so the files are read | Proved |
  | Recorded public type with no XML docs (MT B1) | `CS1591`, both targets | Proved |
  | Unused parameter in an internal method (MT B4) | `IDE0060`, both targets | Proved |
  | `throw exception;` in a catch block (MT B7) | `CA2200`, both targets | Open question answered: the build enforces it |
  | Explicit type instead of `var`, a style-tier rule | `IDE0007` warning, build green | Style tier works |

- Follow-up: the CA2200 result means csharp.md rule 38's "`throw;`, never `throw ex;`" is retagged `[error]` CA2200, as the PRD's open question says. Proposed for Stage 7 with the other csharp.md changes (7.4).
- Not checked by a fault: B7's "the `net10.0` build rejects syntax newer than C# 14" holds by inspection (`LangVersion` is not set anywhere), not by a compiled example.

- [x] 1.1 **Checks** — green: the empty library builds for both targets, no warnings. Red, one at a time: a public type with no XML docs → `CS1591` (MT B1); a documented public type missing from the public API files → the public API analyzer's error (MT B2); an unused private parameter → `IDE0060` (MT B4); `throw ex;` in an internal method → result recorded for the CA2200 open question (MT B7)
- [x] 1.2 **Green** — `global.json`: SDK 11.0 line, `rollForward: latestFeature` (D3)
- [x] 1.3 **Green** — `Directory.Build.props`: `AnalysisLevel`, `Nullable`, `TreatWarningsAsErrors`, `WarningsNotAsErrors`, `EnforceCodeStyleInBuild`, `ImplicitUsings`, `Version` 0.1.0; no `LangVersion` (D1, B7)
- [x] 1.4 **Green** — `Directory.Packages.props` with central package management: System.Reactive 7.0.0 and the public API analyzer (D2)
- [x] 1.5 **Green** — `src/RxStateMachine/RxStateMachine.csproj`: `net10.0;net11.0`, XML documentation file, `IsAotCompatible`, `InternalsVisibleTo` `RxStateMachine.Tests`, no signing; empty `PublicAPI.*.txt` (A1, B1–B6)
- [x] 1.6 **Green** — `RxStateMachine.slnx` holding the library (A2)
- [x] 1.7 Build, inject each fault from 1.1 and revert it, record the results and the CA2200 answer in these notes

## Stage 2 — Test project

- Goal: the empty test project builds and runs on both targets, and a test run with no tests passes.
- Touches: `Directory.Packages.props`, `tests/RxStateMachine.Tests/RxStateMachine.Tests.csproj`, `RxStateMachine.slnx`, `.editorconfig`
- Validation: `dotnet test RxStateMachine.slnx -c Release`
- Progress: 5/5 complete
- Notes: The PRD assumes a VSTest run of an xUnit v3 project with no tests exits 0. If it does not, delivery stops and asks rather than adding a placeholder test. Found in Stage 1: `.editorconfig` already holds a test-project block (`[**/*.Tests/**.cs]`) with the five rule 17 relaxations, so 2.4 checks it against the real project path rather than writing it.
- Versions: xunit.v3.mtp-off 4.0.4, xunit.runner.visualstudio 4.0.2, Microsoft.NET.Test.Sdk 18.13.0, Shouldly 4.3.0, Microsoft.Reactive.Testing 7.0.0 (latest stable).
- Found in delivery:
  - The test project generates a documentation file: without one the build stops with `EnableGenerateDocumentationFile`, because `IDE0005` is reported only when a documentation file is generated. With `CS1591` off for tests (rule 17) it requires no docs. You chose to keep the file in `obj/` only (`CopyDocumentationFileToOutputDirectory` `false`), so it is never in the test output. Considered and rejected: no documentation file, with unused usings caught only by `dotnet format` (tested: it does catch them), because the build's `EnableGenerateDocumentationFile` error can then only be silenced project-wide, which csharp.md rule 1 forbids; leaving that error a warning, which shows on every test build. No pre-commit hook: the editor, `build.ps1` before committing and CI at merge cover it. The same will hold for samples and benchmarks, which build.md rule 13 says generate no documentation file; you had rule 13 reworded in this stage to say they generate the file in `obj/` only.
  - `IsPackable` is `false`, so packing the solution never packs the tests.
  - `dotnet sln add` refused the test project because it also adds referenced projects; the `.slnx` was edited by hand.
  - xUnit adds no global `using Xunit;`. You chose a global using in the test project file (`<Using Include="Xunit" />`); Shouldly stays per file. testing.md rule 2 records it (done in this stage). Checked: a scratch test with no `using Xunit;` builds and passes on both targets, and the empty project stays green.
- Results (2026-12-09, scratch `tests/RxStateMachine.Tests/ScratchFixture.cs`, deleted after):

  | Check | Answered | Verdict |
  | ----- | -------- | ------- |
  | Empty test project | `dotnet test` exit 0 on `net10.0` and `net11.0`, "No test is available" | Assumption holds |
  | Scratch fixture: `Should_` names, nested public class, no XML docs, `await` with no `ConfigureAwait` | Builds; 1 test passes on each target | The adapter runs tests; relaxations work |
  | The same with the `.editorconfig` test block disabled | `CA1707` ×8, `CA2007` ×4, `CS1591` ×12 | Proved: the block is what relaxes them |
  | Unused `using` in the scratch fixture | `IDE0005` | Proved: only the agreed rules are relaxed |
  | `IDE1006`, `CA1034` with the block disabled | Not reported for this code; `IDE1006` does fail a lowercase method in the library, and `Should_x` names pass PascalCase anyway | Relaxations harmless; noted |
  | Formatting | `dotnet format --verify-no-changes` exit 0 | Proved |

- [x] 2.1 **Checks** — green: `dotnet test` exits 0 on `net10.0` and `net11.0` with no tests found. Relaxations: a scratch test class with a `Should_` method name, no XML docs, a nested public fixture class and no `ConfigureAwait` builds clean, then is deleted; an unused `using` in it still fails (`IDE0005`), so only the agreed rules are relaxed
- [x] 2.2 **Green** — test package versions in `Directory.Packages.props`: `xunit.v3.mtp-off`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`, Shouldly, Microsoft.Reactive.Testing (E1)
- [x] 2.3 **Green** — `tests/RxStateMachine.Tests/RxStateMachine.Tests.csproj`: both targets, `OutputType` `Exe`, project reference to the library; added to the solution (A1, E1)
- [x] 2.4 **Green** — `.editorconfig` test-project block with the testing.md rule 17 relaxations and nothing else (D4)
- [x] 2.5 Run the tests and the checks from 2.1, delete the scratch class, record the results

## Stage 3 — The package

- Goal: packing produces the agreed `RxStateMachine` 0.1.0 package and its symbol package, validated.
- Touches: `Directory.Build.props` or the library project file, `src/RxStateMachine/README.md`, `resources/icon.png`
- Validation: `dotnet pack src/RxStateMachine -c Release`, then inspection of the `.nupkg`
- Progress: 5/5 complete
- Notes: The icon needs your approval before the PRD completes (C3, MT C2). `RSM-SOURCE.png` is 1408×768, so the square icon is composed from it rather than scaled.
- Where things live: package metadata, readme and icon items, and the no-baseline message are in the library project file; `Deterministic` and `ContinuousIntegrationBuild` (when `GITHUB_ACTIONS` is `true`) are in `Directory.Build.props`, so they apply to every project. SourceLink comes from the SDK; no package was added.
- Icon: a 128×128 crop of the central gear (source square 300 px at 553,172), 54 KB, scaled with high-quality bicubic sampling by a scratch PowerShell script using System.Drawing. Two other crops were rejected: the whole ring with its title, whose text is unreadable at 128 px, and a wider gear crop, which cut a "READY" label in half. Your review found white dashes along the bottom edge: the tops of the "REACTIVE" title, which starts at source row 476 while the first crop ended at row 479. The crop moved up 8 source rows to end at row 471; the bottom icon rows now hold no near-white pixels. Copyright stays `Malcolm Smith`, as C1 says (your choice). **Icon approved by you on 2026-12-10 (MT C2).**
- Results (2026-12-10):

  | Check | Answered | Verdict |
  | ----- | -------- | ------- |
  | `dotnet pack src/RxStateMachine -c Release` | `RxStateMachine.0.1.0.nupkg` and `.snupkg`; "Package validation: no baseline version yet…" printed | Proved |
  | `.nuspec` | id, version 0.1.0, authors and copyright Malcolm Smith, MIT expression, icon, readme, project URL, description, tags, repository with commit, System.Reactive 7.0.0 for `net10.0` and `net11.0` | Proved (C1) |
  | Package files | `README.md`, `icon.png`, `lib/net10.0` and `lib/net11.0` (dll and xml) | Proved |
  | `.snupkg` | PDBs for both targets; the PDB carries a SourceLink map to `raw.githubusercontent.com/mjfreelancing/RxStateMachine` | Proved (C4) |
  | Detailed pack log | `RunPackageValidation` ran | Proved (C5) |
  | `GITHUB_ACTIONS=true` build | PDB paths become `/_/`, with no machine path; without it they are machine paths | Proved (C4) |
  | `dotnet pack RxStateMachine.slnx` | Only the library's package; the tests are not packed | Proved |
  | Fault: `resources/icon.png` removed | `NU5019` File not found, pack fails | Proved |
  | Formatting, `docs-check` | Exit 0, OK | Proved |

- [x] 3.1 **Checks** — green: the `.nupkg` carries every C1 field, the readme, the icon, the MIT expression and a System.Reactive (≥ 7.0.0) dependency for both targets; a `.snupkg` sits beside it; the pack log shows package validation ran with no baseline. Red: removing the icon file fails the pack
- [x] 3.2 **Green** — package metadata, deterministic build, `ContinuousIntegrationBuild` when CI is set, `.snupkg`, `EnablePackageValidation` (C1, C4, C5)
- [x] 3.3 **Green** — `src/RxStateMachine/README.md`: what it is, in development with no API yet, how to install, absolute links only, no quick start (C2)
- [x] 3.4 **Green** — `resources/icon.png`: square 128×128 PNG under 1 MB made from `RSM-SOURCE.png`; shown to you for approval (C3)
- [x] 3.5 Pack, inspect the package against 3.1, inject the missing-icon fault and revert it, record the results

## Stage 4 — The build script

- Goal: `build.ps1` runs every agreed step in `Release`, names the step that failed, and runs the audit on its own with `-Audit`.
- Touches: `build.ps1`
- Validation: `./build.ps1`; `./build.ps1 -Audit`; the injected faults below
- Progress: 3/3 complete
- Notes: The steps are restore, build, test, format check, `docs-check` with its Pester tests, pack (F1). No samples step yet.
- How it is built: each step runs through one function that names it and, on any failure, prints `build: step '<name>' failed.` with the reason and exits 1 (F5). The Pester 5 check runs as the first step, "Check prerequisites", so a missing Pester fails before any work rather than after the pack-ready build (F6 asks only that it come before the Pester tests). `docs-check` runs as its own step and its Pester tests as the next, so each failure is named separately. `-Audit` restores with `--force` and clears `WarningsNotAsErrors` on the command line, which makes NuGet Audit's warnings errors under `TreatWarningsAsErrors` (F3).
- Found in delivery: on Windows, a C# file saved with LF line endings fails the formatting check until it has CRLF, because `.editorconfig` sets no `end_of_line` and checkouts get the platform's endings (csharp.md rule 2). Committed files are normalised by `.gitattributes`; a new file written with LF on Windows is not, until it is converted or checked out again.
- Results (2026-12-10; each fault reverted after):

  | Check | Answered | Verdict |
  | ----- | -------- | ------- |
  | `./build.ps1` | Every step in order; tests: none found on either target; docs-check OK; Pester 28 passed; both packages created with the no-baseline message; "all steps passed", exit 0 | Proved (F1, F2, E2) |
  | `./build.ps1 -Audit` | Only the audit restore runs; "audit passed", exit 0 | Proved (F3) |
  | Newtonsoft.Json 12.0.1 added to the test project (MT B5) | `./build.ps1` passes with `warning NU1903`; `./build.ps1 -Audit` fails at "Audit" with `error NU1903` | Proved (F3, J3) |
  | A mis-indented line in a scratch class (MT B3) | Fails at "Check formatting" with `WHITESPACE`, exit 1; the same file indented correctly passes | Proved (F5, J3) |
  | A broken relative link in a scratch document under `docs/` (MT B6) | Fails at "Check documentation": "broken relative link 'missing-page.md'", exit 1 | Proved (F5, J3) |
  | Pester 5 hidden from the session, Pester 3.4 still visible (MT A5) | Fails at "Check prerequisites" with the install command; nothing installed | Proved (F6, K6) |

- [x] 4.1 **Checks** — green: `./build.ps1` exits 0 after every step; `./build.ps1 -Audit` exits 0. Red, one at a time, each naming its step: a mis-indented line → the format step (MT B3); a broken relative link under `docs/` → the `docs-check` step (MT B6); Pester 5 hidden from the session → fails before the Pester step with the install message, installing nothing (F6, MT A5)
- [x] 4.2 **Green** — `build.ps1`: the steps of F1 in order, `Release` throughout, `-Audit` as the only option, a non-zero exit and the step name on failure, the Pester 5 check (F1–F6)
- [x] 4.3 Run both modes, inject each fault from 4.1 and revert it, record the results

## Stage 5 — Coverage

- Goal: one command produces a coverage report for the `RxStateMachine` assembly only, from a script and from a VS Code task.
- Touches: `coverage.ps1`, `coverage.runsettings`, `.config/dotnet-tools.json`, `.vscode/tasks.json`, `.gitignore`
- Validation: `./coverage.ps1 -NoOpen`
- Progress: 3/3 complete
- Notes: The PRD assumes the collector writes an empty report for an assembly with no executed code. If it does not, delivery stops and asks.
- Decisions: you named the settings file `coverage.runsettings`. ReportGenerator 5.6.3 (latest stable). The script runs the tests in `Release`, like the build script; you chose that, and testing.md rule 23 records it (done in this stage). Raw results go to `CoverageReport/TestResults/`, so one ignored folder holds everything and each run starts clean.
- Found in delivery:
  - `dotnet new tool-manifest` on this SDK writes `dotnet-tools.json` at the root; it was moved to `.config/` as G2 says, and the SDK still finds the tool there. Its missing final newline was added.
  - VSTest merges the coverage of both target runs into one Cobertura attachment, so ReportGenerator receives one file. Shown with a scratch method whose body differs by target (`#if NET11_0_OR_GREATER`): both target-only lines are reported covered.
  - Not exercised: opening the report (without `-NoOpen`) and the VS Code task, which would open a browser here. Both run the same script; the task is checked by inspection.
- Results (2026-12-10; scratch class and test deleted after):

  | Check | Answered | Verdict |
  | ----- | -------- | ------- |
  | `./coverage.ps1 -NoOpen`, empty test project | Exit 0; `CoverageReport/` holds `index.html`, `Summary.txt` and `Cobertura.xml`; summary shows 0 assemblies; nothing opened | Assumption holds (G1) |
  | A scratch internal class with two methods, one exercised by a scratch test | `Summary.txt`: 1 assembly, `RxStateMachine` only, 50% line and method coverage; no test assembly in `Cobertura.xml` | Proved (G2 scope) |
  | A scratch method with a different line per target | Both lines covered, 100% | Proved: both targets merged (G1) |
  | `git check-ignore CoverageReport/index.html` | Matched by `.gitignore` | Proved (G1) |
  | Formatting, `docs-check` | Exit 0, OK | Proved |

- [x] 5.1 **Checks** — green: `CoverageReport/` holds `Summary.txt` and an HTML report listing only `RxStateMachine`; `git status` shows the folder ignored; nothing opens with `-NoOpen` (MT A3)
- [x] 5.2 **Green** — the `.runsettings` file, ReportGenerator pinned in the tool manifest, `coverage.ps1`, the VS Code task, `CoverageReport/` in `.gitignore` (G1, G2)
- [x] 5.3 Run the script and record the results

## Stage 6 — The CI workflow

- Goal: one workflow that runs the build script on Ubuntu and Windows, coverage on Ubuntu, and the audit as its own job.
- Touches: `.github/workflows/ci.yml`
- Validation: `docs-check` (it scans `.yml` files) and inspection against H1–H7 and K2; the run itself is MT A4 once you push the branch and open the pull request
- Progress: 4/4 complete
- Notes: Runner image versions and action SHAs are looked up when the stage starts, and named in the stage report.
- Versions (looked up 2026-12-11): `ubuntu-26.04` and `windows-2025`, the newest Ubuntu and Windows Server images in the runner-images table; `actions/checkout` v7.0.1 (`3d3c42e…`), `actions/setup-dotnet` v6.1.0 (`0f4a354…`), `actions/upload-artifact` v7.0.2 (`cf430e0…`), each SHA checked against its tag with `git ls-remote`. Both images carry PowerShell 7.6.10 and Pester 5.9.0.
- Decisions: you chose a NuGet cache key that hashes `Directory.Packages.props` and `global.json`, because `setup-dotnet` otherwise looks for `packages.lock.json` and fails without one (its source confirms `cache-dependency-path` accepts any file); the coverage summary in the job summary as Markdown tables, so `coverage.ps1` now also asks ReportGenerator for `SummaryGithub.md`; build jobs named by operating system, `Build (Ubuntu)` and `Build (Windows)`, so a newer image never renames a required check.
- Found in delivery:
  - `docs-check` does not scan `.github/`, so it never reads `ci.yml`, despite this stage's validation line. The workflow was checked with `grep` for document references instead (none).
  - `setup-dotnet` installs SDKs, not runtimes alone, so the .NET 10 runtime comes from installing the .NET 10 SDK; `global.json` still selects the .NET 11 SDK.
  - `windows-2025` is used rather than `windows-2025-vs2026`: the image readme announces that the Visual Studio 2026 labels begin deprecation in December.
  - ReportGenerator's Markdown summary shows a "Feature is only available for sponsors" link in its method-coverage row; line and branch coverage are complete.
  - actionlint was not run: downloading and running it was denied here. The first CI run (MT A4) is the check that GitHub accepts the file.
  - testing.md rule 23 lists the files the coverage script writes; it gains `SummaryGithub.md` in 7.4.
- Results (2026-12-11, inspection of `ci.yml`):

  | Check | Answered | Verdict |
  | ----- | -------- | ------- |
  | H1 triggers | `push` and `pull_request` on `main`, `workflow_dispatch` | Met |
  | H2 build jobs | `Build (Ubuntu)` on `ubuntu-26.04`, `Build (Windows)` on `windows-2025`, each `./build.ps1`; `fail-fast: false` | Met |
  | H3 coverage | Ubuntu only (`matrix.coverage`): `./coverage.ps1 -NoOpen`, `SummaryGithub.md` appended to the job summary (run locally against a scratch summary file), `CoverageReport/` uploaded without `TestResults/` | Met |
  | H4 audit | Separate `Audit` job on `ubuntu-26.04` running `./build.ps1 -Audit` | Met |
  | H5 SDK and runtime | `global-json-file: global.json` plus `dotnet-version: 10.0.x` in the build jobs | Met |
  | H6 reader and safety | Top comment (what, when, needs); every step named; only `actions/*`, pinned to full SHAs with version comments; `permissions: contents: read`; pull request runs grouped and cancelled, every other run in its own group; `cache: true` | Met |
  | H7, K2 | No `secrets.` reference, no package upload, no Dependabot file | Met |
  | `docs-check`, `./coverage.ps1 -NoOpen` | OK; exit 0 with `SummaryGithub.md` written | Proved |

- [x] 6.1 **Checks** — inspection list: triggers (H1); both build jobs on pinned images (H2); coverage, job summary and artifact on Ubuntu only (H3); audit job on Ubuntu (H4); SDK from `global.json` plus the .NET 10 runtime (H5); top comment, step names, GitHub-owned actions pinned to SHAs, `contents: read`, pull request runs cancelled, NuGet cache (H6); no secrets, no upload of the package, no Dependabot (H7, K2)
- [x] 6.2 **Green** — look up the newest Ubuntu and Windows runner image versions and the current release SHAs of `actions/checkout`, `actions/setup-dotnet` and `actions/upload-artifact`
- [x] 6.3 **Green** — `.github/workflows/ci.yml` (H1–H7)
- [x] 6.4 Run `docs-check` and check the workflow against the 6.1 list

## Stage 7 — Repository files and documents

- Goal: the repository files exist and every document that describes running or finding things matches what now exists.
- Touches: `CHANGELOG.md`, `SECURITY.md`, `README.md`, `docs/standards/build.md`, `docs/standards/packaging.md`, `docs/standards/csharp.md`, `docs/standards/testing.md`, `docs/standards/workflow.md`, `AGENTS.md`, `docs/README.md`, `.github/README.md` (renamed `.github/AGENT-GUIDE.md`), `.github/instructions/*.instructions.md`, `.github/scripts/docs-check/README.md`
- Validation: `./build.ps1` (its `docs-check` step covers the documents)
- Progress: 6/6 complete
- Notes: I3 and I4 are repository settings: you make them in the GitHub web interface, after the first CI run so the build check names exist to require.
- Decisions: you chose that the `main` ruleset also restricts deletions and blocks force pushes (GitHub's defaults for a new ruleset), and requires a branch to be up to date with `main` before merging. Both are in build.md rule 14, the new "Repository settings" section; rule 6 points to it.
- Found in delivery:
  - The root `README.md` also had a "Repository layout" and a "Building" section that described no code; both were rewritten under I7, beyond the badges and status the PRD row names.
  - `dotnet-tests.instructions.md` still said the coverage script is "created with the first test project"; it now names `coverage.ps1`.
  - The PRD's own link to `.github/README.md` in "Effect on Earlier Documents" now points to `.github/AGENT-GUIDE.md`.
  - csharp.md rule 38 is retagged `[error]` CA2200 for `throw ex;`, as the PRD's open question provided once MT B7 (Stage 1) showed the build fails. The open question itself is closed in the PRD at C.8.
  - The pinned SDK's `minimumMSBuildVersion` is 18.11.0: build.md rule 12 names Visual Studio 2026 version 18.11 or later.
  - ADR-0001's Confirmation says the targets are "set when the project foundations are delivered". It stays as written: an accepted ADR's body is not edited, and the PRD already records that B1 and E1 meet it.
- Results (2026-12-11):

  | Check | Answered | Verdict |
  | ----- | -------- | ------- |
  | `./build.ps1` with every change in place | Every step ran; `docs-check` OK (104 links); Pester 28 passed; exit 0 | Proved |
  | Each row of "Effect on Earlier Documents" | build.md, packaging.md, csharp.md, testing.md, workflow.md, `AGENTS.md`, `docs/README.md`, `.github/AGENT-GUIDE.md` and the globs, `README.md`, the docs-check README: each changed as its row says | Accounted for |
  | Line endings of every changed or new file | CRLF throughout | Proved |

- [x] 7.1 **Checks** — green: `./build.ps1` exits 0 with every document change in place; every row of the PRD's "Effect on Earlier Documents" is accounted for
- [x] 7.2 **Green** — `CHANGELOG.md` (Keep a Changelog, empty `Unreleased`) and `SECURITY.md` (I1, I2)
- [x] 7.3 **Green** — root `README.md`: CI, NuGet and license badges; status "in development" (I5)
- [x] 7.4 **Green** — the standards rewrites: build.md (rules 1, 2, 3, 10; rule 9 says the NuGet cache key hashes `Directory.Packages.props` and `global.json`, as there are no lock files; rule 12 names the Visual Studio version the pinned SDK needs, from the SDK's `minimumMSBuildVersion`; the new "Repository settings" section, which lists the ruleset's squash-only merge method), packaging.md, csharp.md, testing.md rule 23 (names `coverage.ps1` and lists `SummaryGithub.md` among its outputs), workflow.md rule 3 (I6, I7)
- [x] 7.5 **Green** — `AGENTS.md` (layout, Running things, Quality gates), `docs/README.md` (package readme row), `.github/README.md` renamed to `.github/AGENT-GUIDE.md` so GitHub shows the root `README.md` to visitors, with its references updated, then reviewed with the instruction files' `applyTo` globs against the real layout; the docs-check README says the build script and CI run it, rather than that there is no CI (I7)
- [x] 7.6 Run `./build.ps1`; hand you the exact settings for private vulnerability reporting and the `main` ruleset, squash as its only merge method included (I3, I4)

## Completion

- [ ] C.1 Cross-reference every PRD requirement and edge case and record where each is met
- [ ] C.2 Full build of every target framework with warnings cleared in touched code
- [ ] C.3 Full test suite on every target framework
- [ ] C.4 Every agreed quality gate in `AGENTS.md`
- [ ] C.5 Coverage of every new or changed line and branch
- [ ] C.6 Decisions taken in delivery: ADR raised, or the reason none is needed
- [ ] C.7 Manual test plan, or record `Not required` and name the automated coverage
- [ ] C.8 PRD bookkeeping: requirement table, verification evidence, `Complete`, index row
- [ ] C.9 Flip the PRD's ADRs to `accepted`, amend the documents it made wrong, run `docs-check -Update`
- [ ] C.10 Offer the README update, then delete this file

## Deferred / follow-up

- None yet.
