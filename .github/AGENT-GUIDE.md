# GitHub Copilot configuration (VS Code)

Instructions for GitHub Copilot in this repository.

## Where guidance lives

| Location                                 | Loaded                                       | Contents                                                 |
| ---------------------------------------- | -------------------------------------------- | -------------------------------------------------------- |
| `AGENTS.md` (repository root)            | Always                                       | Working agreement, cross-language style, commands, gates |
| `.github/instructions/*.instructions.md` | When a file matching `applyTo` is in context | Language rules (table below)                             |
| `.github/skills/<name>/SKILL.md`         | On demand, or via `/<name>`                  | Workflows (PRDs, ADRs, tests, coverage, docs)            |
| `.github/scripts/`                       | By the build script and CI, by hand, or by a skill | `docs-check` documentation validator               |
| `.github/workflows/ci.yml`               | By GitHub Actions                            | The CI workflow, which runs the build script             |

## Scoped instructions

| File                            | `applyTo`              |
| ------------------------------- | ---------------------- |
| `csharp.instructions.md`        | `**/*.cs`              |
| `dotnet-tests.instructions.md`  | `**/*Tests*/**/*.cs`   |

Both condense the review-only rules of `docs/standards/csharp.md` and `docs/standards/testing.md`. The
globs match the layout: `**/*.cs` covers the library in `src/` and the tests, and `**/*Tests*/**/*.cs`
covers the test project in `tests/RxStateMachine.Tests/`, which therefore gets both files.

This guide is named `AGENT-GUIDE.md` rather than `README.md` because GitHub shows a `README.md` in
`.github/` to visitors in place of the root `README.md`.

`AGENTS.md` is read by Copilot and by other agents such as Claude Code. Those other agents do not apply
the `applyTo` globs or discover `.github/skills/`, so `AGENTS.md` tells every agent which file to read
before which task.

## Required setting

Set `github.copilot.chat.codeGeneration.useInstructionFiles: true` in `.vscode/settings.json`; without it
Copilot may not reliably load the scoped instruction files.

## Adding things

- **A rule for one area or glob**: add `.github/instructions/<topic>.instructions.md` with `description` and `applyTo` front matter. Avoid `applyTo: "**/*"`; always-on guidance belongs in `AGENTS.md`. Add the new file to the "Scoped rules and workflows" table in `AGENTS.md` too.
- **A multi-step workflow**: add a skill (see `skills/README.md`).
- Keep each file concise and state rules concretely. A rule cites the ADR or rule document it comes from, never the rationale.
