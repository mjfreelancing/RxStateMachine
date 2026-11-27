# GitHub Copilot configuration (VS Code)

Instructions for GitHub Copilot in this repository.

## Where guidance lives

| Location                                 | Loaded                                       | Contents                                                 |
| ---------------------------------------- | -------------------------------------------- | -------------------------------------------------------- |
| `AGENTS.md` (repository root)            | Always                                       | Working agreement, cross-language style, commands, gates |
| `.github/instructions/*.instructions.md` | When a file matching `applyTo` is in context | Language rules (table below)                             |
| `.github/skills/<name>/SKILL.md`         | On demand, or via `/<name>`                  | Workflows (PRDs, ADRs, tests, coverage, docs)            |
| `.github/scripts/`                       | Run manually, or by a skill                  | `docs-check` documentation validator                     |

## Scoped instructions

| File                            | `applyTo`              |
| ------------------------------- | ---------------------- |
| `csharp.instructions.md`        | `**/*.cs`              |
| `dotnet-tests.instructions.md`  | `**/*Tests*/**/*.cs`   |

Both condense the review-only rules of `Docs/standards/csharp.md` and `Docs/standards/testing.md`. The
globs are revisited once the source layout exists.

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
