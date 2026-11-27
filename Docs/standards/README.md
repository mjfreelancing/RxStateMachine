# Standards

Binding conventions the library is built by: how code is written, tested, documented, built and released.
A rule document states the rule, how it is enforced (an analyzer, a build setting, a test, a review rule)
and where it came from (the PRD or ADR that agreed it). The rationale for a rule that follows from a
decision lives in that ADR, not here.

## Rule documents

| Document                 | Covers                                                                                   |
| ------------------------ | ---------------------------------------------------------------------------------------- |
| [csharp.md](csharp.md)   | How C# is written: enforcement tiers, files, types, nullability, naming, async, exceptions, XML docs, design and hygiene |
| [testing.md](testing.md) | How tests are written: stack, layout, fixtures and names, determinism, streams, coverage  |
| [build.md](build.md)     | How the repository is checked: the build script, CI on GitHub Actions, coverage in CI     |
| [packaging.md](packaging.md) | What ships: the package, its dependencies, the tracked public API, versioning, validation |
| [release.md](release.md) | How a release is published, the changelog, the security policy                              |
| [workflow.md](workflow.md) | How a change is made: pull requests, commit messages, definition of done, review          |

Conventions are agreed one topic at a time, when the work that needs them arrives. Planning proposed a full set of engineering
standards; those not yet settled are kept in
[planning-capture.md](../planning-capture.md#engineering-standards) as candidates to argue, not rules to
apply.

## Adding one

- Agree the rule with the maintainer first; never add a rule on an agent's initiative.
- One topic per file, named for the topic (for example `testing.md`, `public-api.md`).
- Rules a tool can decide go in `.editorconfig` (or the build settings) as well; the matching
  `.github/instructions/` file condenses only the rules review enforces, citing the rule document.
