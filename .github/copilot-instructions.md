# RxStateMachine

RxStateMachine is a generic, type-safe, observable-first state machine library for .NET, built on
System.Reactive. The product overview is in the root `README.md`.

Layout: there is no source code yet. Requirements live in `Docs/prd/`, decisions in `Docs/adr/`, binding
conventions in `Docs/standards/`, and the map of every document in `Docs/README.md`. Scoped rules live in
`.github/instructions/` (applied by `applyTo` glob) and multi-step workflows in `.github/skills/`. The
source layout, build and test commands are settled by the first PRD that delivers code; until then,
`Running things` below says so.

## Working agreement

- Stay within the requested scope; do not make unrelated changes. If scope is unclear, ask or recommend before touching anything outside the request.
- **Ask, do not decide.** When a choice is not already settled by a PRD, ADR or rule document, put it to the user as a question with a recommendation. A recommendation is not a decision until the user accepts it.
- **No unagreed rules.** Do not add a `MUST`, a quality gate, a dependency or a convention that the user has not agreed. Propose it instead.
- When troubleshooting, present options and ask the user to choose; do not pick one automatically.
- Search for existing code to reuse before writing new code.
- Before creating or moving code into shared helpers or a shared project (production or test), ask the user where it should go when the decision is not obvious.
- Preserve public API shape unless a change is explicitly requested or approved. The public API is the product.
- Never reference PRDs, ADRs, task lists, stage numbers or requirement IDs (e.g. `PRD-0002`, `A3`, `Stage 2`) in code, tests, comments or test names. Describe the behaviour itself. Task lists are temporary; PRDs and ADRs are permanent but are cited from docs and instruction files only — code states the rule itself.
- Before an architectural change, read `Docs/adr/README.md`. Do not contradict an accepted ADR without asking. A change that makes a new architectural decision adds a proposed ADR in the same change.
- Never remove existing comments. If one looks out of date, ask before changing it (spelling fixes are fine).
- Never run a git command that changes the repository or working tree (including `git mv`, `git rm`, `git add`, `git stash`, `git checkout`, `git restore`, `git reset`, `git commit` and `git push`) without the user's explicit approval. Read-only commands (`git status`, `git diff`, `git log`, `git show`, `git blame`) are fine. The user reviews changes and stages/commits themselves; make edits in the working tree only. Rename or delete files with ordinary file operations rather than their git equivalents, and ask first if a git write is genuinely needed.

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
| Build, test, pack           | A build script, created with the project foundations (`Docs/standards/build.md`). Not available yet. |
| Coverage                    | A script and VS Code task, created with the first test project (`Docs/standards/testing.md`, rule 23). Not available yet. |
| Check the documentation     | `pwsh ./.github/scripts/docs-check/docs-check.ps1` from the repository root |
| Regenerate the ADR index    | `pwsh ./.github/scripts/docs-check/docs-check.ps1 -Update`                  |

## Quality gates

The checks every delivered change must pass. A gate is added here only when a PRD, ADR or rule document
the user has agreed introduces it, with a citation.

The definition of done is in `Docs/standards/workflow.md` (rule 3):

- The build script passes: build, tests on every target, formatting, samples and pack. Until the script
  exists: the solution builds without warnings and the test suite passes.
- Public API files and XML documentation are updated for any public change.
- `CHANGELOG.md` is updated.
- `docs-check` passes.
- Deferred work is recorded in the PRD, never as a `TODO` in code.

## References

- Docs map and where each kind of document goes: `Docs/README.md`
- Decisions (ADRs): `Docs/adr/README.md`
- Coding conventions: `Docs/standards/` (C#: `Docs/standards/csharp.md`; tool-checked rules in `.editorconfig`; tests: `Docs/standards/testing.md`; build and CI: `Docs/standards/build.md`; packaging: `Docs/standards/packaging.md`; releases: `Docs/standards/release.md`; working practice: `Docs/standards/workflow.md`)
- PRDs: `Docs/prd/README.md`
- Unsettled planning notes: `Docs/planning-capture.md` (scratch; nothing in it is agreed)
