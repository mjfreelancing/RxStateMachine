# Release conventions

How a version of the package reaches nuget.org and how changes are recorded for consumers.

## 1. Releases are published by a tag-triggered workflow

Pushing a `vX.Y.Z` tag, or a pre-release tag such as `vX.Y.Z-beta.1`, runs a release workflow separate
from the CI workflow ([build.md](build.md)). It runs the build script, then packs and pushes the package
and its symbol package to nuget.org. A pre-release goes through the same workflow; nuget.org marks it
as a pre-release from its version.

- A release is never published from a developer machine.
- Re-running a release skips a version already on nuget.org rather than failing or duplicating it.
- The workflow follows [build.md](build.md) rules 7 and 8, with the exception in rule 2 below.

## 2. Trusted publishing, the one exception to the action rules

The release workflow authenticates with nuget.org trusted publishing: the workflow receives a
short-lived token, so no long-lived API key exists anywhere. That needs two things
[build.md](build.md) rule 8 otherwise forbids, allowed here only:

- NuGet's own `NuGet/login` action, pinned to a full commit SHA like every other action;
- `permissions: id-token: write`, declared only on the job that pushes the package.

No secret is ever stored in a file.

## 3. `CHANGELOG.md` records every change to the code

A hand-maintained `CHANGELOG.md` in the repository root, in the [Keep a Changelog](https://keepachangelog.com/)
format, is updated in each change to the library's code or behaviour. A change only to documentation has no
entry. Work goes under the `Unreleased` section, in `Added`, `Changed`, `Deprecated`, `Removed`, `Fixed` or
`Security`; preparing a release renames that section to the version and date. The notes for a release are
written when the work is done, not reconstructed later.

## 4. `SECURITY.md` says how to report a vulnerability

A short `SECURITY.md` tells people how to report a vulnerability privately, through GitHub's private
vulnerability reporting.

## 5. When each is created

`CHANGELOG.md` and `SECURITY.md` are created with the project foundations, so the changelog
records every change from the first one and the security policy exists before anyone can depend on the
code. The release workflow is created, and tried as a dry run, when the first release is prepared.

## 6. No scheduled dependency scan

Dependencies are checked by the audit check whenever CI runs ([build.md](build.md) rule 10). There is
no scheduled workflow; a newly disclosed vulnerability surfaces at the next CI run.
