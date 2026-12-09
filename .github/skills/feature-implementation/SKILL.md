---
name: feature-implementation
description: "Implement a change that has no PRD — a small behaviour change, a fix, build or tooling work: scope it, ask whether it should be staged, record any architectural decision, write tests first, and validate the smallest relevant scope. Use prd-delivery when a PRD exists, and prd-discovery when the change needs requirements agreed first. Never stages or commits."
argument-hint: "[the change to make]"
---

# Feature Implementation

Implement the change with minimal, targeted edits and root-cause focus. This is the path for work that
has no PRD; `prd-delivery` covers a discovered PRD.

## First, check it does not need a PRD

A new feature, or any change to behaviour a consumer can observe through the public API, needs agreed
requirements: suggest `prd-discovery` and stop unless the human says to proceed without one. A bug fix
that restores documented behaviour, internal refactoring, tests, samples, build and tooling work do not.

## Order of work

1. **Scope it.** Name what is involved — public API, the engine, the observable surface, tests, samples, build or CI — and say what is out of scope.
2. **Ask whether it is one pass or several.** When the work splits into increments that can each be reviewed and validated on their own, say so and **ask whether the human wants a staged plan**. Never impose one on a small change, and never start a multi-stage change without that answer.
   - **Staged.** Write the plan to `TASKS-<slug>.md` in the repository root, present it, and **stop** for approval before implementing anything. Take the shape from [the stage-plan template](../prd-delivery/references/stage-plan.template.md): numbered stages, numbered sub-tasks with checkboxes, tests first, and the command that validates each stage. Its PRD header lines do not apply. Once approved, the human commits the plan and merges it into `main` through a pull request before the work starts on its own branch, so `main`'s history keeps the plan as approved; do not begin the first stage until the human confirms it is there. On the work branch it may be committed again as it is ticked, so the work can continue over several sessions. It is deleted when the work is complete, and the work branch is squash-merged ([workflow.md](../../../docs/standards/workflow.md) rule 1), so the ticked plan never reaches `main`.
   - **One pass.** Implement it as a single change, and say in the summary that no plan was needed.
3. **Ask, do not decide.** A choice not already settled by a PRD, ADR or rule document — a name, a dependency, a tool, a convention — goes to the human as a question with a recommendation.
4. **Record a decision if there is one.** When the work constrains other features, is costly to reverse, defines the public contract or the dependency set, or invites "why is it like this?", use the `adr` skill and raise a `proposed` ADR in the same change — in a staged plan, as its first sub-task. A coding convention belongs in `docs/standards/`, not in an ADR.
5. **Public contracts and types first**, then engine logic, then the observable surface or other wiring.
6. **Follow the scoped instructions** for every area the change touches (`.github/instructions/`).
7. **Tests before the behaviour**, using the `dotnet-unit-test` skill; a bug fix starts with a test that fails for the reason the bug exists. In a staged plan, for each stage.

## Validate

- Run the smallest scope that proves the change, then broaden only when the result is unclear. `run-tests` has the commands.
- Run every gate listed under `Quality gates` in `AGENTS.md` that the change could affect.
- New or changed lines and branches should be exercised; `code-coverage` measures it when the work deserves the run.

## Stop

- **One stage at a time.** In a staged plan, implement the approved stage, validate it, and stop; never begin the next stage until the human approves it.
- Obey the working agreement in `AGENTS.md`: no unrelated refactors, no unapproved public API changes, no PRD or ADR IDs in code.
- Never stage or commit. Summarize the changed files, behaviour and public-API impact and any follow-up, offer a commit message, and stop.
