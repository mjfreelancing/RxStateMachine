# Build and CI conventions

How the repository is built and checked, on a developer machine and in CI. The rules were agreed with
the maintainer on 2026-11-27, before any code existed.

What the package contains is in [packaging.md](packaging.md); how a release is published is in
[release.md](release.md).

## 1. One build script, run locally and in CI

A PowerShell build script is the single way to check the repository. It runs the same steps on a
developer machine as in CI, so a run that passes locally passes in CI on the same OS. In order:

1. Restore.
2. Build every target framework, with warnings as errors (the style tier excepted, see
   [csharp.md](csharp.md) rule 1).
3. Run the full test suite on every target framework.
4. Check formatting with `dotnet format --verify-no-changes`, the only place formatting is checked
   (`IDE0055` is off in the build).
5. Build and run every sample; a sample that exits non-zero fails the run
   ([testing.md](testing.md) rule 27).
6. Pack with package validation, so a packaging problem shows on every change rather than at release.

A step is added when the thing it checks exists: the samples step arrives with the first sample.

## 2. CI is GitHub Actions on standard runners

CI is a GitHub Actions workflow on standard GitHub-hosted runners only (never larger runners), on
Ubuntu and Windows. The workflow calls the build script and adds nothing the script does not do, apart
from the coverage report below.

## 3. CI shows coverage, never gates on it

CI runs the coverage script ([testing.md](testing.md) rule 23), shows the line and branch summary in the
job summary and uploads the HTML report as an artifact. It is informational: no coverage number fails
the run ([testing.md](testing.md) rule 21).

## 4. Created with the project foundations

The build script and the workflow are created by the first PRD that delivers code, together with the
library and test projects, so every change from the first one is checked on both operating systems.

## 5. When CI runs

The workflow runs on every push to `main`, on every pull request targeting `main`, and on demand
(`workflow_dispatch`). Pushes to other branches are checked once a pull request is opened for them.

## 6. Changes reach `main` only through a green pull request

A branch ruleset on `main` requires every change to arrive through a pull request, and the CI check to
pass before it can merge; direct pushes to `main` are blocked ([workflow.md](workflow.md) rule 1). No
approving review is required, since the maintainer cannot approve their own pull request. A red `main`
is fixed before other work continues. The ruleset lives in the repository settings, not in a file, and is set up when the workflow
is created.

## 7. Workflow files are written for a reader

Each workflow file starts with a plain-language comment saying what it does, when it runs and what it
needs. Every step has a readable `name:`.

## 8. GitHub-owned actions, pinned, read-only

The workflow uses only GitHub's own actions (`actions/checkout`, `actions/setup-dotnet`,
`actions/upload-artifact` and the like), each pinned to a full commit SHA with its version in a
trailing comment:

```yaml
- name: Check out the repository
  uses: actions/checkout@<full-commit-sha> # vX.Y.Z
```

The workflow declares `permissions: contents: read` and nothing more. Updating an action means
changing its SHA and comment together. The release workflow has one exception, for trusted publishing
([release.md](release.md) rule 2).

## 9. Superseded runs are cancelled; packages are cached

A new push to a pull request cancels that pull request's run still in progress; runs on `main` are
never cancelled. NuGet packages are cached through `actions/setup-dotnet`. A cache miss restores
normally, so caching can never hide a failure.

## 10. Vulnerable dependencies fail the build

NuGet Audit, built into the .NET SDK, checks direct and transitive packages for known vulnerabilities
at restore. Its warnings are errors like any other, so a vulnerable dependency fails the build locally
and in CI without a separate scan step.

## 11. Analyzers at `latest-recommended`, set once

Every project uses `AnalysisLevel` `latest-recommended`, set once in the repository-wide build
properties together with the settings [csharp.md](csharp.md) relies on (`Nullable`,
`TreatWarningsAsErrors`, `WarningsNotAsErrors`, `EnforceCodeStyleInBuild`). The rules csharp.md turns on
by name in `.editorconfig` sit on top of that set. No project sets its own analyzer level.

## 12. The SDK is pinned by `global.json`

A `global.json` pins the .NET SDK's major and minor version with `rollForward: latestFeature`. CI
installs the SDK from it (`global-json-file`), plus the runtime of every other target so each test leg
runs. Local and CI builds use the same SDK line, so new analyzer warnings arrive only when `global.json`
is changed, as a change of its own.

## 13. What samples and benchmarks relax

Sample and benchmark projects are applications, not the library, so:

- `ConfigureAwait(false)` is not used: `CA2007` is off for them.
- No XML documentation file is generated, so `CS1591` does not apply.
- Benchmark classes are public and unsealed, as BenchmarkDotNet requires.

Every other C# rule applies, naming included. The `.editorconfig` section for each is added when the
project is created.
