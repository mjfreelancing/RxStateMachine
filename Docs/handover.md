# Handover

Context for an agent picking up this work in a new session (GitHub Copilot Chat in VS Code, agent
mode). Start a session with:

> Read #file:Docs/handover.md and continue from where it leaves off.

This is a snapshot, written on 2026-11-27 at commit `58e9342` on branch `planning`. Where it disagrees
with the repository, the repository wins. Delete it once it no longer describes the state of the work.

## Read first

1. [AGENTS.md](../AGENTS.md): the working agreement, and which scoped rule or workflow to read before
   which task. Copilot loads it automatically; follow it exactly.
2. [Docs/README.md](README.md): where each kind of document goes.
3. [Docs/standards/README.md](standards/README.md) and the rule documents it lists.
4. [Docs/adr/README.md](adr/README.md): when an ADR is needed, and the accepted ADRs.
5. The "Settlement progress" table at the top of [planning-capture.md](planning-capture.md).

The scoped rules in `.github/instructions/` apply automatically by file glob. The workflows in
`.github/skills/` (`prd-discovery`, `prd-delivery`, `adr`, `feature-implementation`, `dotnet-unit-test`,
`code-coverage`, `run-tests`, `document-csharp`) are followed when the task matches; if one is not picked
up automatically, read its `SKILL.md` and follow it.

## Where things stand

There is no source code yet. Agreed and committed:

| Document                                  | What it settles                                                                 |
| ----------------------------------------- | ------------------------------------------------------------------------------- |
| [ADR-0001](adr/ADR-0001-the-library-targets-net10-and-above.md) | The library targets `net10.0` and above; no `netstandard2.0`   |
| [csharp.md](standards/csharp.md)          | 42 C# rules, with `.editorconfig` holding every tool-checked one                 |
| [testing.md](standards/testing.md)        | 27 test rules: xUnit v3, Shouldly, Rx testing, coverage, stress tests, samples   |
| [build.md](standards/build.md)            | The build script, CI on GitHub Actions (Ubuntu and Windows), analyzers, SDK pin |
| [packaging.md](standards/packaging.md)    | One MIT package, System.Reactive 7.x, tracked public API, SemVer, validation     |
| [release.md](standards/release.md)        | Tag-triggered publishing with trusted publishing, `CHANGELOG.md`, `SECURITY.md`  |
| [workflow.md](standards/workflow.md)      | Pull requests only, commit messages, definition of done, review                 |

Still open, by design:

- **Engine design.** Everything left unsettled in `planning-capture.md` is product and engine design:
  the hybrid engine and observable model, the threading model, error handling, configuration
  validation, allocation goals, non-goals, and the feature briefs. These are settled through ADRs and
  PRDs, one feature at a time.
- **Dependency-injection helpers.** Whether the library ever takes a runtime dependency beyond
  System.Reactive is decided by the PRD that needs it. ES-1.6 in the capture ("no dependency on any
  application framework") must be reconciled with that when it comes up.
- **Left to later work, as recorded in the rule documents:** the shape of stress tests, whether any
  path must be allocation-free.

## What comes next

The maintainer chooses. The two candidates:

- **Discover the Foundations PRD** with the `prd-discovery` skill (recommended). Every convention it
  must deliver is already agreed: the library and test projects, `Directory.Build.props`,
  `Directory.Packages.props`, `global.json`, the public API files, the build and coverage scripts, the
  CI workflow and branch ruleset, the package readme, `CHANGELOG.md` and `SECURITY.md`. Its feature
  brief is the FND section of the capture, much of it already marked settled.
- **Raise the engine-design ADRs** (for example the hybrid architecture) with the `adr` skill.

If `planning` has not been merged into `main` yet, it reaches `main` through a pull request
([workflow.md](standards/workflow.md) rule 1).

## How the maintainer wants to work

These are on top of the working agreement in `AGENTS.md`.

- **One topic at a time.** Put each decision as a question with two to four options, the recommended
  one first and marked, each with a one-line trade-off. Group closely related questions, never more
  than four at once.
- **Read answers literally.** "Undecided", "defer", "I don't know" or a request to discuss means
  record nothing and explain first. Never fill a gap with a rule the maintainer did not choose; when
  writing a rule exposes an unanswered detail, leave it out and ask.
- **Flag conflicts.** When an answer contradicts an existing rule, say so and ask how to resolve it
  before writing either.
- **Plain explanations when asked.** When the maintainer needs to understand something before deciding
  (as with CI cost), explain it with sources before asking again.

## Recording a decision

1. Write the rule in the matching `Docs/standards/*.md`: numbered, with its enforcement where the
   document uses tags, its quick-reference row where there is a table, and the document's "Not agreed
   yet" line updated.
2. A rule a tool can decide also goes in `.editorconfig` or the build settings. A rule only review can
   enforce is condensed into the matching `.github/instructions/*.instructions.md`.
3. Mark each item it settles in `planning-capture.md`, in the format the file's "How to use this
   document" section gives (`— **settled:** …`, `— **dropped:** …`, or `— **deferred:** …`).
4. Keep the indexes current: the table in `Docs/standards/README.md` and the References and "Running
   things" sections of `AGENTS.md`. A new instruction file or skill also gets a row in the "Scoped rules
   and workflows" table in `AGENTS.md`.
5. Run `pwsh ./.github/scripts/docs-check/docs-check.ps1` from the repository root and report the
   result. Add `-Update` after adding or retitling an ADR.

The maintainer chose to record packaging and release decisions in rule documents rather than ADRs;
follow the ADR guide for decisions about architecture and the public contract.

## Wording rules

- Never describe the planning as an "earlier" or previous phase. Say "the planning capture" for
  `Docs/planning-capture.md`, or "the original planning documents" for the git-history sources.
- Never name or refer to other repositories in any file.
- Never cite a PRD, ADR or requirement ID in code, tests or comments.

## Git

Make edits in the working tree only. Never stage, commit or push. When a piece of work is ready,
offer a commit message ([workflow.md](standards/workflow.md) rule 2) for the maintainer to approve; the
maintainer commits and pushes.
