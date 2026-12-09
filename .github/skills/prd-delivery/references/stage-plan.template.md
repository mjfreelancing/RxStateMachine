# TASKS — PRD-NNNN <feature name>

> Temporary delivery plan. Typically not committed, but may be committed to continue delivery over
> several sessions; delete when the PRD is Complete.

- PRD: `docs/prd/PRD-NNNN-<slug>.md`
- Status: <Planned | In Progress | Complete>
- Started: <yyyy-mm-dd>
- Progress: 0/<total>

## Try-it checkpoints

<The human should never have to guess when something is ready to try by hand.>

| After     | What can be tried, and how                         |
| --------- | -------------------------------------------------- |
| Stage <n> | <sample, test or snippet, and what it now shows>   |

## Stage 1 — <short name>

- Goal: <the single behaviour this stage delivers>
- Touches: <projects / files>
- Validation: <targeted test command(s) proving this stage>
- Progress: 0/3 complete
- Notes: <decisions, deferrals and follow-ups>

- [ ] 1.1 **Tests** — <tests that describe this stage's behaviour: red for changed behaviour, already green for a coverage gap>
- [ ] 1.2 **Green** — <the implementation that makes them pass>
- [ ] 1.3 Run the targeted tests and format the changed files

## Stage 2 — <short name>

- Goal: <the single behaviour this stage delivers>
- Touches: <projects / files>
- Validation: <targeted test command(s) proving this stage>
- Progress: 0/2 complete
- Notes: <decisions, deferrals and follow-ups>

- [ ] 2.1 **Tests** — <tests: red for changed behaviour, already green for a coverage gap>
- [ ] 2.2 **Green** — <implementation>

## Completion

- [ ] C.1 Cross-reference every PRD requirement and edge case and record where each is met
- [ ] C.2 Full build of every target framework with warnings cleared in touched code
- [ ] C.3 Full test suite on every target framework
- [ ] C.4 Every agreed quality gate in `AGENTS.md`
- [ ] C.5 Coverage of every new or changed line and branch
- [ ] C.6 Decisions taken in delivery: ADR raised, or the reason none is needed
- [ ] C.7 Manual test plan, or record `Not required` and name the automated coverage
- [ ] C.8 PRD bookkeeping: requirement table, verification evidence, `Complete`, index row
- [ ] C.9 Flip the PRD's ADRs to `accepted`, amend the documents it made wrong, run `docs-check -Update`
- [ ] C.10 Offer the README update, then delete this file

## Deferred / follow-up

- <item> — <why it is deferred, and the PRD or capture item it now belongs to>
