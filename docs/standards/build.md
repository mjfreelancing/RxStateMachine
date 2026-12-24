# Build and CI conventions

How the repository is built and checked, on a developer machine and in CI.

What the package contains is in [packaging.md](packaging.md); how a release is published is in
[release.md](release.md).

## 1. One build script, run locally and in CI

The PowerShell build script, `build.ps1` at the repository root, is the single way to check the
repository. It runs the same steps on a developer machine as in CI, so a run that passes locally passes
in CI on the same OS. Every step uses the `Release` configuration. In order:

1. Restore.
2. Build every target framework, with warnings as errors (the style tier excepted, see
   [csharp.md](csharp.md) rule 1).
3. Run the full test suite on every target framework.
4. Check formatting with `dotnet format --verify-no-changes`, the only place formatting is checked
   (`IDE0055` is off in the build).
5. Check the documentation with `docs-check`, then run `docs-check`'s own Pester tests.
6. Build and run every sample; a sample that exits non-zero fails the run
   ([testing.md](testing.md) rule 27).
7. Pack with package validation, so a packaging problem shows on every change rather than at release.

A step is added when the thing it checks exists: the samples step arrives with the first sample.

The script stops at the first step that fails, names it and exits non-zero. Before the first step it
checks that Pester 5 is installed, and if it is not, fails with the command that installs it; the
script never installs anything itself. Its only option, `-Audit`, runs the audit instead of the steps
above (rule 10).

**Why Pester 5, not 6.** CI uses the Pester that comes preinstalled on the runner images, which is
Pester 5, so the workflow installs nothing; the `docs-check` tests are also written for Pester 5. Pester 6
is released, but moving to it needs an install step in the workflow, a check of the tests against
Pester 6's breaking changes, and changes to the script's version check, this rule and the READMEs that
name Pester 5. Whether to move is reviewed each time a pinned runner image is changed (rule 2): when the
new images provide Pester 6, or the review finds the move worth an install step, it is proposed as a
change of its own.

## 2. CI is GitHub Actions on standard runners

CI is a GitHub Actions workflow, `.github/workflows/ci.yml`, on standard GitHub-hosted runners only
(never larger runners), on Ubuntu and Windows. The workflow calls the build script and adds nothing the
script does not do, apart from the coverage report below.

Each job names a pinned runner image version, such as `ubuntu-26.04`, never a `-latest` label, so an
image changes only by a deliberate edit. When GitHub retires a pinned image, CI fails until the workflow
names a newer one. The build jobs are named by operating system, `Build (Ubuntu)` and
`Build (Windows)`, so moving to a newer image never renames a check the `main` ruleset requires. A
change of pinned image is also when the Pester version is reviewed (rule 1).

## 3. CI shows coverage, never gates on it

CI runs the coverage script ([testing.md](testing.md) rule 23) in the Ubuntu build job only, shows the
line and branch summary in the job summary and uploads the HTML report as an artifact. It is
informational: no coverage number fails the run ([testing.md](testing.md) rule 21).

## 4. Created with the project foundations

The build script and the workflow are created with the project foundations, together with the library
and test projects and before any library code, so every change from the first one is checked on both
operating systems.

## 5. When CI runs

The workflow runs on every push to `main`, on every pull request targeting `main`, and on demand
(`workflow_dispatch`). Pushes to other branches are checked once a pull request is opened for them.

## 6. Changes reach `main` only through a green pull request

A branch ruleset on `main` requires every change to arrive through a pull request, and the CI build
check to pass before it can merge; direct pushes to `main` are blocked, and squash is the only merge
method it allows ([workflow.md](workflow.md) rule 1). The audit check is not required (rule 10). No approving review is required, since the
maintainer cannot approve their own pull request. A red `main` (a failing build check) is fixed before
other work continues. The ruleset lives in the repository settings, not in a file, and is set up when
the workflow is created; its exact settings are in rule 14.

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
never cancelled. NuGet packages are cached through `actions/setup-dotnet`. The repository has no NuGet
lock files, so the cache key hashes `Directory.Packages.props` and `global.json` instead, and changes
whenever a package version or the SDK pin does. A cache miss restores normally, so caching can never
hide a failure.

## 10. Vulnerable dependencies are reported by a separate audit check

NuGet Audit, built into the .NET SDK, checks direct and transitive packages for known vulnerabilities
at restore. A newly disclosed advisory must not block unrelated work, so the audit is kept apart from
the build, as Microsoft's
[auditing guidance](https://learn.microsoft.com/en-us/nuget/concepts/auditing-packages) recommends:

- In an ordinary build, local or in CI, NuGet Audit's warnings stay warnings: the advisories
  (`NU1901`–`NU1904`), a vulnerability source that could not be reached (`NU1900`) and a source with no
  vulnerability data (`NU1905`) are listed in `WarningsNotAsErrors`, so they are reported without
  failing the build. An offline build still passes.
- The build script can also run the audit on its own (`build.ps1 -Audit`), with each of those warnings
  an error. CI runs it as a separate check beside the build, on Ubuntu only. The ruleset on `main`
  does not require it (rule 6), so a failing audit check never blocks a merge, and it does not make
  `main` red: it is resolved when practical, without stopping other work.

When a fixed version exists, the package, or the nearest package that brings it in, is updated. When
none exists, the advisory is checked for mitigating factors and reported to the package's maintainers.
Suppressing it with `NuGetAuditSuppress` is a last resort, used only when analysis shows it does not
apply to this repository. The suppression carries a comment giving that analysis, and is removed once
a fixed version exists.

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

Visual Studio loads the pinned SDK only if its MSBuild is at least the version the SDK names in the
`minimumMSBuildVersion` file of its install folder; an older Visual Studio reports the SDK as not
found. The .NET 11.0.1xx SDK needs MSBuild 18.11, so Visual Studio 2026 version 18.11 or later. This
line changes with `global.json`.

## 13. What samples and benchmarks relax

Sample and benchmark projects are applications, not the library, so:

- `ConfigureAwait(false)` is not used: `CA2007` is off for them.
- XML documentation is not required: `CS1591` is off for them. A documentation file is still
  generated, but kept in `obj/` (`CopyDocumentationFileToOutputDirectory` is `false`), because the
  build reports unused usings (`IDE0005`) only in a project that generates one. The test project does
  the same.
- Benchmark classes are public and unsealed, as BenchmarkDotNet requires.
- A sample's comments may explain what the code does as well as why: a sample teaches a reader who may
  be new to state machines. [csharp.md](csharp.md) rule 41 still applies everywhere else.

Every other C# rule applies, naming included. The `.editorconfig` section for each is added when the
project is created.

## 14. Repository settings

Some settings cannot live in a file. They are made in the repository's settings on GitHub and listed
here, so they can be checked and remade:

| Setting | Value | Needed by |
| ------- | ----- | --------- |
| Branch ruleset on `main` | Active, targeting the default branch, with no bypass list. Restrict deletions; block force pushes. Require a pull request before merging, with no required approvals and squash as the only allowed merge method. Require status checks to pass, with branches up to date before merging: `Build (Ubuntu)` and `Build (Windows)`, not `Audit`. | Rule 6; [workflow.md](workflow.md) rule 1 |
| Private vulnerability reporting | On | [release.md](release.md) rule 4 |
| nuget.org trusted publishing | A policy for the release workflow, added when the first release is prepared | [release.md](release.md) rule 2 |
