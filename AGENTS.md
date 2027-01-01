# RxStateMachine

Instructions for any coding agent working in this repository (GitHub Copilot in VS Code, Claude Code or
others). RxStateMachine is a generic, type-safe, observable-first state machine library for .NET, built
on System.Reactive. The product overview is in the root `README.md`.

Layout: the library is in `src/RxStateMachine/` (with its package readme) and its tests in
`tests/RxStateMachine.Tests/`, both in `RxStateMachine.slnx`; repository-wide build settings are in
`Directory.Build.props`, `Directory.Packages.props` and `global.json`. The library's public API is tracked in
`src/RxStateMachine/PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`.
Requirements live in `docs/prd/`, decisions in `docs/adr/`, binding conventions in `docs/standards/`, and
the map of every document in `docs/README.md`. Scoped rules live in `.github/instructions/`, multi-step
workflows in `.github/skills/` and the CI workflow in `.github/workflows/ci.yml`.

## Scoped rules and workflows

GitHub Copilot applies the scoped rules by their `applyTo` glob and offers the workflows on its own.
Other agents may not, so whatever tool you are, read the matching file before you start:

| Before you…                                       | Read                                                    |
| ------------------------------------------------- | ------------------------------------------------------- |
| edit or write any `.cs` file                      | `.github/instructions/csharp.instructions.md`           |
| edit or write a test (`*Tests*/**/*.cs`)          | `.github/instructions/dotnet-tests.instructions.md`, as well |
| turn a feature idea into a PRD                    | `.github/skills/prd-discovery/SKILL.md`                 |
| deliver a discovered PRD                          | `.github/skills/prd-delivery/SKILL.md`                  |
| make a change that has no PRD                     | `.github/skills/feature-implementation/SKILL.md`        |
| record an architectural decision                  | `.github/skills/adr/SKILL.md`                           |
| write or extend unit tests                        | `.github/skills/dotnet-unit-test/SKILL.md`              |
| run tests                                         | `.github/skills/run-tests/SKILL.md`                     |
| measure coverage                                  | `.github/skills/code-coverage/SKILL.md`                 |
| write XML documentation                           | `.github/skills/document-csharp/SKILL.md`               |

The list of workflows is in `.github/skills/README.md`.

## Working agreement

- Stay within the requested scope; do not make unrelated changes. If scope is unclear, ask or recommend before touching anything outside the request.
- **Ask, do not decide.** When a choice is not already settled by a PRD, ADR or rule document, put it to the user as a question with a recommendation. A recommendation is not a decision until the user accepts it.
- **No unagreed rules.** Do not add a `MUST`, a quality gate, a dependency or a convention that the user has not agreed. Propose it instead.
- **One topic at a time.** Put each decision as a question with two to four options, the recommended one first and marked, each with a one-line trade-off. Group closely related questions, never more than four at once.
- **Read answers literally.** "Undecided", "defer", "I don't know" or a request to discuss means record nothing and explain first. Never fill a gap with a rule the user did not choose; when writing a rule exposes an unanswered detail, leave it out and ask.
- **Flag conflicts.** When an answer contradicts an existing rule, say so and ask how to resolve it before writing either.
- **Explain when asked.** When the user needs to understand something before deciding, explain it plainly, with sources, before asking again.
- When troubleshooting, present options and ask the user to choose; do not pick one automatically.
- Search for existing code to reuse before writing new code.
- Before creating or moving code into shared helpers or a shared project (production or test), ask the user where it should go when the decision is not obvious.
- Preserve public API shape unless a change is explicitly requested or approved. The public API is the product.
- Never reference PRDs, ADRs, task lists, stage numbers or requirement IDs (e.g. `PRD-0002`, `A3`, `Stage 2`) in code, tests, comments or test names. Describe the behaviour itself. Task lists are temporary; PRDs and ADRs are permanent but are cited from docs and instruction files only — code states the rule itself.
- Before an architectural change, read `docs/adr/README.md`. Do not contradict an accepted ADR without asking. A change that makes a new architectural decision adds a proposed ADR in the same change.
- Never remove existing comments. If one looks out of date, ask before changing it (spelling fixes are fine).
- Never run a git command that changes the repository or working tree (including `git mv`, `git rm`, `git add`, `git stash`, `git checkout`, `git restore`, `git reset`, `git commit` and `git push`) without the user's explicit approval. Read-only commands (`git status`, `git diff`, `git log`, `git show`, `git blame`) are fine. The user reviews changes and stages/commits themselves; make edits in the working tree only. Rename or delete files with ordinary file operations rather than their git equivalents, and ask first if a git write is genuinely needed.
- In documentation, never describe the planning as an earlier or previous phase. Never name or refer to other repositories in any file.

## Code style (all languages)

- Clear names; no one-letter variables, including lambda parameters (`state => state.IsTerminal`, not `x => ...`). Use `item` when the element meaning is not obvious.
- In multi-line boolean expressions, put `&&` / `||` at the end of the preceding line.
- Do not construct model/request objects inline in call arguments; assign to a named variable first.
- Keep code units focused; avoid unnecessary abstraction, cyclic dependencies and hidden side effects.
- Handle success/failure outcomes explicitly. Keep public contracts stable.
- When a language-specific rule (a scoped file in `.github/instructions/`) conflicts with this section, the specific rule wins.

## Running things

| Task                        | Command                                                                     |
| --------------------------- | --------------------------------------------------------------------------- |
| Build, test, pack           | `pwsh ./build.ps1` from the repository root: restore, build, tests on every target, formatting, `docs-check` and its Pester tests, pack; all in `Release` (`docs/standards/build.md`, rule 1) |
| Audit packages              | `pwsh ./build.ps1 -Audit` (`docs/standards/build.md`, rule 10)               |
| Tests only                  | `dotnet test RxStateMachine.slnx`; scoping is in the `run-tests` skill        |
| Coverage                    | `pwsh ./coverage.ps1 -NoOpen`; the report is in `CoverageReport/` (`Summary.txt` first). The VS Code **Coverage** task runs the same script (`docs/standards/testing.md`, rule 23) |
| Try the built package       | `pwsh ./consumer.ps1`: builds, clears the cached package and creates a console project that uses it. It asks questions, so it is for a person to run (`docs/standards/packaging.md`, rule 10) |
| Check the documentation     | `pwsh ./.github/scripts/docs-check/docs-check.ps1` from the repository root |
| Regenerate the ADR index    | `pwsh ./.github/scripts/docs-check/docs-check.ps1 -Update`                  |

## Quality gates

The checks every delivered change must pass. A gate is added here only when a PRD, ADR or rule document
the user has agreed introduces it, with a citation.

The definition of done is in `docs/standards/workflow.md` (rule 3):

- `pwsh ./build.ps1` passes: build, tests on every target, formatting, `docs-check`, samples and pack.
- Public API files and XML documentation are updated for any public change.
- `CHANGELOG.md` is updated for any change to code or behaviour.
- `docs-check` passes.
- Deferred work is recorded in the PRD, never as a `TODO` in code.

## References

- The documentation map: `docs/README.md`; where each kind of document goes: `docs/standards/documentation.md`
- Decisions (ADRs): `docs/adr/README.md`
- Coding conventions: `docs/standards/` (C#: `docs/standards/csharp.md`; tool-checked rules in `.editorconfig`; tests: `docs/standards/testing.md`; build and CI: `docs/standards/build.md`; packaging: `docs/standards/packaging.md`; releases: `docs/standards/release.md`; working practice: `docs/standards/workflow.md`; documentation: `docs/standards/documentation.md`)
- PRDs: `docs/prd/README.md`
