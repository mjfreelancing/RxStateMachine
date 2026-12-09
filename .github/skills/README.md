# Skills

On-demand multi-step workflows. Copilot discovers each skill by its `name` and `description` and loads it
when relevant; each also appears as a `/<name>` slash command in chat.

| Skill                    | Purpose                                                                          |
| ------------------------ | -------------------------------------------------------------------------------- |
| `prd-discovery`          | Turn a feature idea into a reviewed PRD through numbered question rounds.        |
| `prd-delivery`           | Deliver a discovered PRD as a staged plan of testable, test-first increments.    |
| `adr`                    | Record a technical decision as an Architecture Decision Record.                  |
| `feature-implementation` | Implement a change that has no PRD, staged when it warrants it.                  |
| `dotnet-unit-test`       | Create or update unit tests for library code.                                    |
| `run-tests`              | Run the test suite (all targets, one target, or a filter) and summarize failures. |
| `code-coverage`          | Measure coverage of changed code and close the gaps.                             |
| `document-csharp`        | Add or update XML documentation on a C# type and its public API.                 |

The four code skills (`dotnet-unit-test`, `run-tests`, `code-coverage`, `document-csharp`) describe the
procedure only. Their commands and conventions are filled in by the first PRD that delivers code; until
then each one asks rather than assumes.

## Adding a skill

- Create `.github/skills/<name>/SKILL.md`. The folder name must match the `name` field (lowercase letters, numbers, hyphens).
- Make the `description` specific about what the skill does and when to use it; it drives discovery.
- Set `disable-model-invocation: true` for skills that act without asking, so they only run when invoked explicitly. A skill that always pauses for human approval first, such as `prd-discovery` or `prd-delivery`, can stay model-invocable.
- Keep the body concise and link bundled files with relative Markdown links.
