---
name: prd-delivery
description: "Deliver a discovered PRD as a staged plan of testable increments. Use when the human asks to plan, start or continue delivery of a PRD under docs/prd: write the TASKS plan, then implement one stage at a time — tests first (red for changed behaviour, already green for a coverage gap), then code to green — run the targeted tests, say how the result can be tried, offer a commit message, and stop for review. Never stages or commits."
argument-hint: "<PRD file or number under docs/prd>"
---

# PRD Delivery

Take a discovered PRD through implementation in stages. Each stage is a self-contained, testable
increment that leaves the build green. The agent implements one stage, runs the targeted tests, then
stops and waits for the human to review and commit. It never stages or commits, but it does offer a
commit message. It never starts the next stage without explicit approval.

A PRD reaches this skill from `prd-discovery`, which writes the durable PRD and either a Manual Test Plan
or a recorded `Not required` decision. If the PRD was not produced that way, stop and say so rather than
planning around a document with no agreed requirements.

Every stage and sub-task is numbered (Stage 1 holds tasks `1.1`, `1.2`, …; Stage 2 holds `2.1`, `2.2`,
…) so work can be referenced precisely — the human can say "do task 2.3". Each sub-task carries a
checkbox the agent ticks as it implements it, and each stage reports its progress.

Use this skill only for PRDs under `docs/prd/`. For work with no PRD, use the `feature-implementation`
skill.

## Hard rules

- **Never stage or commit.** No `git add`, `git commit`, `git stash`, `git restore`, or any write git command. Make working-tree edits only; the human stages and commits each stage.
- **Offer a commit message at the end of every stage.** Written for the staged change set, so the human can commit without composing one.
- **Start only from a discovered PRD.** The PRD must carry `**Discovery:** complete`. Without it, the requirements were never agreed — report that and stop.
- **Block unless approved.** Start only when the PRD `Status` is `Planned` (approved and ready) or `In Progress` (resuming). When it is anything else — `Proposed`, `Planning`, `Blocked` or `Complete` — **block**: do not write the plan or touch code, report the status and what is required, and stop. Also block when a PRD named on its `Builds on` line is not `Complete`.
- **One stage at a time.** After a stage is implemented and validated, stop and summarize. Do not begin the next stage until the human explicitly approves it ("approved", "continue", "go").
- **Two pause points up front:** wait for approval of the staged plan before implementing anything, then wait after every stage.
- **Tests first per stage.** Write the tests that describe the stage's behaviour before the implementation. A test for behaviour the stage changes starts red for the expected reason and goes green; a test that fills a coverage gap in behaviour that already holds starts green and stays green. The stage report says which case applied, and the plan's sub-tasks must say so.
- **Decide nothing the PRD did not.** A choice the PRD leaves open — a name, a dependency, a tool, a convention — is put to the human as a question with a recommendation. Do not add a quality gate, dependency or convention the human has not agreed.
- **The Manual Test Plan is required unless the PRD says `Not required`.** For such a PRD, skip the Manual Test Plan step when closing and record that the automated suites were the gate.
- **The PRD stays editable during delivery.** While its `Status` is `Planned` or `In Progress`, the human may edit the PRD. Re-read it at the start of each stage and reconcile the TASKS plan if it changed.
- **Track progress in the plan.** Tick each sub-task's checkbox (`- [x]`) as it is implemented and keep each stage's `Progress: n/total complete` line accurate. Reference work by task number (e.g. `2.3`) in summaries and questions.
- **Stay inside PRD scope.** Do not refactor unrelated code or change public API shape beyond what the PRD specifies; ask if scope is unclear.
- **Never reference PRDs, ADRs, task lists, stage numbers or requirement IDs in code, tests, comments or test names.** Those belong only inside `docs/` (the plan file lives in `docs/prd/`, so references to the PRD are fine in it).
- Obey `AGENTS.md` and the scoped `.github/instructions/` file for every area the stage touches.

## Procedure

### 1. Create the staged plan

1. Read the PRD in full, then check the discovery line, the status and the `Builds on` line as the hard rules require. If any check fails, **block** — report what is missing and stop.
2. Split the work into testable increments. Each stage must:
   - deliver one coherent behaviour a consumer could observe, or one piece of build infrastructure the PRD requires;
   - be independently testable and leave the build green;
   - order its sub-tasks **tests first**, marked **red** where the behaviour changes and **already green** where they only fill a coverage gap;
   - name the projects and files it touches, and the targeted validation command(s);
   - be small enough to review and commit as one unit;
   - be broken into numbered sub-tasks (`1.1`, `1.2`, …) that each carry a checkbox.
3. Write the plan to `docs/prd/TASKS-PRD-NNNN.md`, beside the PRD (`NNNN` taken from the PRD filename), using the [stage plan template](./references/stage-plan.template.md). Once approved, the plan reaches `main` before the first stage starts (step 7), so `main`'s history keeps the plan as approved. On the delivery branch it may be committed again as it is ticked, so delivery can continue over several sessions. It is deleted when the PRD closes (step 7 of "Close the PRD"), and the delivery branch is squash-merged ([workflow.md](../../../docs/standards/workflow.md) rule 1), so the ticked plan never reaches `main`. The PRD, not the plan, is the record of what was delivered.
4. Do the start-of-work bookkeeping: set the PRD `Status` to `In Progress`, update `Last Updated`, and update the matching `docs/prd/README.md` row (`Status`, `Last Updated`) plus the index-update date.
5. Add a **Try-it checkpoints** table near the top of the plan: which stage first produces something the human can exercise by hand (a sample, a scratch console app, a test they can step through), and what they can try after each later stage. A human should never have to guess when something is ready to try.
6. Present the plan and **stop.** Wait for the plan to be approved. If the human changes it, edit the TASKS file in place; do not create another.
7. **Once approved, the plan reaches `main` first.** Offer a commit message for the approved plan and the start-of-work bookkeeping. The human commits them and merges them into `main` through a pull request, as every change to `main` is ([workflow.md](../../../docs/standards/workflow.md) rule 1), then starts the delivery branch from `main`. Do not begin Stage 1 until the human confirms the plan is in `main`. In the same reply:
   - tell the human that now is the time to open the pull request, and why: the plan is deleted when the PRD closes, so merging it now is what keeps the approved plan in `main`'s history;
   - offer the pull request's title and description. The pull request is squash-merged, so the title is the commit summary and the description its body, both following [workflow.md](../../../docs/standards/workflow.md) rule 2. The title ends with the PRD's number, such as `Plan introspection and diagnostics (PRD-0004)`. The description covers everything on the branch that `main` lacks, such as the PRD and its ADRs when they are not yet in `main`;
   - say that after the squash merge the delivery branch is a new branch from `main`, not the planning branch reused, because the planning branch's history no longer matches `main`.

### 2. Implement one stage

For the approved stage only:

1. **Tests first (red or already green).** Write the tests that describe the stage's behaviour, using the `dotnet-unit-test` skill. Run them before implementing. A test for behaviour the stage changes must fail for the expected reason — a test that passes while claiming to cover changed behaviour proves nothing. A test that only fills a coverage gap is expected to pass, and the stage notes say so.
2. **Green.** Work through the stage's numbered sub-tasks in order, with minimal, targeted edits (public contracts and types, then engine logic, then the observable surface or other wiring), until the tests pass. Tick each sub-task's checkbox as it is implemented.
3. Run the **targeted** tests for the changed code and fix failures before stopping. The `run-tests` skill has the commands and scoping.
4. Update the TASKS file: every sub-task in the stage is ticked, the stage's `Progress` line reads full, and anything deferred is recorded.
5. Summarize: the files changed, the behaviour and public-API impact, the exact tests run with their result, and any follow-up. Reference the tasks by number.
6. **Say how the human can try it.** Name the sample, test or snippet that exercises the stage, or say plainly that the stage has nothing to try by hand yet.
7. **Offer a commit message** for the stage's change set.
8. **Stop.** Do not stage or commit. Wait for the human to review and commit the stage, then approve continuing.

### 3. Resume after approval

On "approved" / "continue", resume at the next unticked task in the TASKS file. Do not re-do ticked tasks
or re-edit already-committed code unless the human asks. Repeat step 2 until every stage is complete.

### 4. Verify before final approval

After the last stage is implemented and reviewed, and before the PRD is marked Complete, prove the
delivery holds as a whole. Run every check below, report each result, then **stop** for final approval.
A failing check is reported and paused on — never worked around.

1. **Cross-reference the requirements.** For each numbered requirement and edge case in the PRD, name the code and the test that satisfy it. Put the result in the report as a requirement table. An unaccounted requirement is a blocker: implement it or have the human amend the PRD — never close a PRD with a requirement unaccounted for. A requirement the PRD marks out of scope is listed as out of scope, not as a gap.
2. **Full build, warnings cleared.** Build every target framework with the build command in `AGENTS.md` (`Running things`). Fix every warning in code this PRD touched in the code itself — not with a `#pragma` or a blanket `NoWarn`. A warning that predates the PRD is reported, not fixed, unless the human asks.
3. **Full test suite**, on every target framework the build produces.
4. **Every agreed quality gate.** Run each gate listed under `Quality gates` in `AGENTS.md` and report each result. Do not invent gates that are not listed; if one seems missing, say so and ask whether to raise it.
5. **Coverage of the new code.** Run the `code-coverage` skill over the code this PRD added or changed and check that every new or changed line and branch is exercised. Report what is uncovered together with the reason a line cannot be reached — unreachable code is a defect, not a coverage gap.
6. **List the decisions delivery took that no ADR covers.** Re-read the work: a shape chosen because the first attempt failed, a contract detail settled in a stage, a constraint discovered late. For each one, decide whether it meets the significance test in the "When to write one" section of [the ADR guide](../../../docs/adr/README.md). Ask, and if approved, raise a `proposed` ADR for each that does, and name it in the report. For each that does not, say in one line why it is a rule or a product detail instead. A delivery that reports "no ADR needed" without listing what it considered has not done this check.
7. **Report and stop.** Summarize the requirement table, the build and warning results, the suite and gate results, the coverage outcome and the ADRs raised, then stop for final approval. No bookkeeping happens before the human approves.

### 5. Close the PRD

After final approval:

1. **Run the PRD's Manual Test Plan — unless it is `Not required`.** When it is `Not required`, skip this step and state in the completion summary that the automated suites named by the PRD were the gate. Otherwise ask the human to execute it and report the results, and **wait** — the run is theirs to perform. Record the outcome in the PRD's results table. If the human defers it, say so explicitly and do not record it as passed.
2. **Record the evidence the plan holds, before the plan goes.** Move into the PRD's `## Verification Evidence`:
   - **The deliberately-broken checks**, one row per fault — what was broken, what the suite answered, and the verdict. Inject each fault again against the finished change rather than copying the stage record, and if the loop was not repeated or covers only part of the surface, say so in the limits.
   - **The limits of the evidence**, so a number is not read as covering more than it does.
     Leave the stage plan out: the commit messages and the PRD already record what happened.
3. Do the completion bookkeeping: PRD `Status` to `Complete`, update `Last Updated`, adjust the `Scope` line if needed, copy the requirement table from the final verification report into `## Requirement Coverage`, rewrite the `docs/prd/README.md` row summary to state what the feature **is**, and bump the index-update date.
4. **Amend what this delivery made wrong.** For every row of the PRD's "Effect on Earlier Documents" — and for any other Complete PRD this delivery contradicted, even if the row was missed — append an `AM-n` entry to that document, add or update its `**Amended:**` header line, and leave the body text alone. Use the type that fits: `Superseded`, `Obsoleted`, `Corrected` or `Clarified`. An accepted ADR whose decision still stands gets a dated clarification line instead, as the [ADR guide](../../../docs/adr/README.md) describes.
5. **Flip the ADRs this PRD raised to `accepted`.** Every ADR named in the PRD's decisions table, and any raised during delivery, moves from `proposed` to `accepted`; one whose work was abandoned moves to `rejected` instead. Run `docs-check` with `-Update` and then without, because the status change alters the index.
6. **Offer the README update.** If the delivered feature changes what the root `README.md` can truthfully say (status, capabilities, the quick look, how to build), propose the change.
7. Delete `docs/prd/TASKS-PRD-NNNN.md`. It is already in `main`'s history from planning, so state in the summary that its removal is staged with the rest of the close.
8. Summarize the whole delivery, offer a final commit message and the delivery pull request's title and description, which become its squash commit's summary and body (they follow [workflow.md](../../../docs/standards/workflow.md) rule 2; the title has no PRD or ADR number, and the description names the PRD and its ADRs), tell the human the pull request can be opened once they have reviewed the close, and **stop** for final review.
