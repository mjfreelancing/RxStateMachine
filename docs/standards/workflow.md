# Working practice

How a change is made, recorded and reviewed. Which feature comes next and how it is planned is in
[docs/prd/README.md](../prd/README.md).

## 1. Every change reaches `main` through a pull request

Work happens in small, focused changes on short-lived branches. Every change reaches `main` through a
pull request whose CI run has passed; nothing is pushed to `main` directly ([build.md](build.md)
rule 6). Pull requests are squash-merged, so each lands on `main` as one commit; the `main` ruleset
allows no other merge method.

## 2. Commit messages say what and why

A commit holds one focused change. Its summary line is in the imperative ("Add the trigger queue"), at
most about 72 characters. A body explains why when the summary does not. These rules apply to the
squash commit a pull request becomes on `main` (rule 1); commits on a branch are not held to them.

## 3. Definition of done

A change is done when:

- the build script passes: build, tests on every target, formatting, samples and pack
  ([build.md](build.md) rule 1);
- the public API files and XML documentation are updated for any public change
  ([packaging.md](packaging.md) rule 3, [csharp.md](csharp.md) rule 39);
- `CHANGELOG.md` is updated ([release.md](release.md) rule 3);
- `docs-check` passes;
- deferred work is recorded in the PRD's Out of Scope or deferred list, never in code
  ([csharp.md](csharp.md) rule 41).

Until the build script exists, the build, the test suite and `docs-check` passing stand in for the
first item.

## 4. Review

The maintainer reviews every change against the standards. A deviation is either fixed or kept
as a recorded exception: a justified suppression in code ([csharp.md](csharp.md) rule 1), or an
ADR for anything architectural.
