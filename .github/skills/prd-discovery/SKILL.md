---
name: prd-discovery
description: "Turn a feature idea into a reviewed PRD by discovery: claim the next PRD number, write a discovery document with a draft problem statement, clarify unknowns one at a time, gather requirements in numbered rounds, then produce the PRD with a verification plan. Use when a new PRD is needed or an idea needs requirements gathering. Discovers one feature at a time. Never stages or commits."
argument-hint: "[feature idea, problem statement, or path to notes]"
---

# PRD Discovery

Discovery first, documentation second. The output is a PRD that was argued over in writing, not a
document generated from a single prompt. Every requirement in it traces to an answer the human gave.

Two files are involved:

- **Discovery document** — `docs/prd/PRD-NNNN-<slug>-discovery.md`. Holds the captured input, the draft problem statement, the scope sketch, every question round and any open questions. It is scratch: delete it once the PRD is written.
- **PRD** — `docs/prd/PRD-NNNN-<slug>.md`. The durable document that `prd-delivery` consumes.

The number comes from `docs/prd/README.md`, never from guessing: read the `Next free PRD number` line and
bump it when the number is claimed.

## Project conventions this skill assumes

- PRDs live in `docs/prd/`; the index is the Markdown table in `docs/prd/README.md`, which also carries the `Next free PRD number:` line.
- The PRD template lives beside this skill at `references/prd.template.md`.
- Delivery plans live beside the PRD as `TASKS-PRD-NNNN.md`, because the `prd-delivery` skill looks for them.
- `docs/design-backlog.md`, while it exists, holds unsettled planning notes (vision, design decisions `DD-nn`, standards, feature briefs). It is a source of candidate questions, never of answers.

## Hard rules

- **Never stage or commit.** Make working-tree edits only. Offer a commit message instead; the human stages and commits.
- **One feature at a time.** Discover only the feature in hand. Do not write requirements for later features; an idea that belongs to one goes under Out of Scope with the feature it belongs to, or into `docs/design-backlog.md` while that exists.
- **Ask, do not assume.** Where a requirement is not stated, ask. A recommended answer is a proposal, not a decision, and the human may always supply their own. A recommendation becomes a requirement only when the human answers with it or with `your call`.
- **No unagreed rules or gates.** A `MUST`, a quality gate, a performance target, a dependency or a convention enters the PRD only if the human agreed it in a round. Material in `docs/design-backlog.md` is input to a question, never a pre-filled answer.
- **Keep it proportionate.** Ask what changes behaviour or the public API. Do not ask a question whose every answer would produce the same PRD.
- **Clarify one question at a time.** During clarification, ask a single question per `ask_user` call and wait. This is not a requirement round.
- **No cap on requirement questions.** Cover the whole feature in ROUND 1 so the human reviews one complete round rather than a drip feed.
- **Number questions continuously across rounds** (1, 2, 3, …). A ROUND 2 follow-up continues the sequence so any item can be referenced later ("answer 27").
- **`unknown` is a valid answer.** Record it under Open Questions in the discovery document and carry on. When an answer is `unknown` because the human does not understand the question, explain it plainly and offer a rephrasing instead of recording a meaningless unknown.
- **Do not invent requirements.** Anything the human has not answered belongs in Open Questions, not in the requirements list.
- **`Not required` is a decision, not an omission.** A PRD may mark its Manual Test Plan `Not required` only when the automated suites cover every behaviour it would check, and it must name them. Otherwise the plan is written.
- **The discovery document is scratch.** Delete it once the PRD exists and has been approved.
- **Offer a commit message at the end of every stage.**

## Procedure

### Stage 1 — Claim the number and open the discovery document

1. Read `docs/prd/README.md` and take the number from the `Next free PRD number` line.
2. Derive a short kebab-case slug from the feature, matching the existing file names.
3. If `docs/design-backlog.md` exists, read the sections relevant to this feature. Treat what is there as candidate ideas to question, not as settled.
4. Create `docs/prd/PRD-NNNN-<slug>-discovery.md` from the [discovery document template](./references/discovery-document.template.md), filling in:
   - the input exactly as the human supplied it, or the notes from the interview, and a list of the design-backlog items this discovery draws on (by section and ID);
   - a draft problem statement — what is wrong today and why it matters — written for the human to correct;
   - a scope sketch listing what appears to be in scope and out of scope.
5. Add a `docs/prd/README.md` row with status `Planning`, the current date, a link to the discovery document, and a one-line summary. Bump `Next free PRD number` and the index-update date on the last line of that file.
6. Summarize what you understood in a short paragraph and **stop**. Offer a commit message for the index change.

### Stage 2 — Clarify unknowns (chat, one at a time)

Ask only about things that lack clarity and that would change what you ask later — not feature
decisions, which belong in the rounds.

1. Ask one question per `ask_user` call, with a single field.
2. On `unknown`, append it to Open Questions in the discovery document.
3. Stop when nothing is left that would change the requirement questions, and say so.

### Stage 3 — ROUND 1: requirements

Append `## ROUND 1 — Requirements` to the discovery document.

- Place each question under a short heading, numbered continuously.
- Offer options `(a)`, `(b)`, `(c)` with an `Other:` escape, and mark a recommended option where you have one, stating briefly why. Where the design backlog proposes an answer, say so in the option ("proposed in DD-11") so the human can see where it came from.
- Give every question an `Answer:` line for inline responses.
- Cover the feature from every angle that changes behaviour or the public API. For this library that usually means: the public surface a consumer writes against (shape, naming, generics); the behaviour and its ordering; what is an outcome and what is a failure, and how each surfaces (return value, exception, stream); threading and reentrancy; async and cancellation; observable semantics (hot or cold, replay, completion, which scheduler); time and determinism; configuration-time validation; performance or allocation expectations, if any; target frameworks and compatibility; what consumers must be able to test; samples and documentation, including whether the feature extends an existing sample or adds a new one (favour small samples that each show one thing in isolation); and what is deliberately excluded.
- Ask about quality gates and conventions only when this feature introduces the thing they would govern, and present each as a choice, never as a given.
- Say plainly at the top of the round that the human may answer `unknown`, `n/a`, or `your call`.

Then **ask the human to review the discovery document and answer inline**, and stop. Do not answer on
their behalf.

### Stage 4 — Review the answers and run follow-up rounds

Read every answer and check for:

- contradictions between answers;
- answers that contradict the draft problem statement or scope sketch;
- answers that imply a scenario nobody has decided yet;
- answers that over-specify (for example a question expecting dozens of checks where a behaviour statement would do);
- `unknown` answers, which may need rephrasing rather than recording.

Append `## ROUND N — Clarifications` with follow-ups, continuing the numbering, and each with its own
`Answer:` line. Then ask again and stop.

Repeat until nothing material is unanswered.

### Stage 5 — Produce the PRD

When the rounds are done, **ask the human whether to produce the PRD now or wait**, because some open
questions become answerable as the work progresses. Then:

1. Create `docs/prd/PRD-NNNN-<slug>.md` from the [PRD template](./references/prd.template.md), which
   defines the whole shape. Keep every section the template defines; delete a section only when the
   template says it may be omitted.
2. **Classify the decisions, and raise an ADR for each architectural one.** Take every row of
   "Decisions Carried Into This Document" and apply the significance test in the "When to write one"
   section of [the ADR guide](../../../docs/adr/README.md): does it constrain features beyond this one,
   cost a lot to reverse, define the public contract or the dependency set, or invite "why is it like
   this?" later? A product rule stays in the PRD, and so does behaviour specific to this feature: never
   raise an ADR that only restates this PRD's requirements. An architectural decision gets a `proposed`
   ADR written from [the ADR template](../adr/references/adr.template.md), named in the table's `ADR`
   column, and its `status` stays `proposed` while the PRD is not Complete. **Ask before raising each
   one.**
3. **Harvest the rejected alternatives before the discovery document goes.** The alternatives weighed
   and dropped are the most valuable part of the discovery transcript, and they exist nowhere else. An
   alternative was weighed only when the maintainer discussed it, chose against the recommendation or
   changed an answer; an option merely listed beside an accepted recommendation was not rejected, and is
   not recorded as if it were. Put them in the `Considered Options` and `Pros and Cons of the Options`
   sections of the ADR that replaced them. If there is no ADR, keep each, with a one-line reason, in the
   PRD's decisions table instead.
4. **Fill in "Effect on Earlier Documents".** List every Complete PRD, accepted ADR or rule document this
   feature makes wrong, what it will say wrongly, and the amendment entry that will record the change.
   An empty table is a claim worth stating explicitly.
5. **Settle the design backlog.** In `docs/design-backlog.md`, mark each item this PRD settled,
   superseded or dropped with the PRD number, so the capture shrinks toward deletion.
6. Rewrite the `docs/prd/README.md` row to link to the PRD, keep status `Planning`, refresh the date
   and the one-line summary.
7. Complete the **Manual Test Plan** section: what a person checks by hand against the built package
   or samples that the automated suites cannot (for example consuming the packed package from a fresh
   project, reading IntelliSense documentation, or rendering an exported diagram). If the automated
   suites cover every behaviour the plan would check, write
   `**Not required** — <the suites and tests that cover it>` instead.
8. Delete the discovery document when the PRD is approved.
9. Report what was produced and offer a commit message.

### Stage 6 — Refine, then hand off

1. Iterate on the PRD as the human reviews it. Keep every requirement numbered and stable so discussion can reference them.
2. When the human is satisfied, tell them the PRD is `Planning` and that `prd-delivery` needs it at `Planned`; set it to `Planned` only when they say so.
3. If the PRD changes what the root `README.md` can truthfully say about the product, offer the README update.
4. Point them at the next step: ask for a TASKS plan to start delivery with the `prd-delivery` skill.
5. Say plainly: "Do not merge yet: the PRD, its ADRs and the approved TASKS plan reach `main` in one pull request."

## Notes

- The PRD records decisions; the discovery document records how they were reached. Once the PRD exists, the second is noise.
- Never reference the PRD number, requirement IDs or this process in code, tests, comments or test names. Those identifiers live only in `docs/`.
- The Manual Test Plan is executed at the end of delivery — `prd-delivery` pauses for it before completing a PRD — unless the PRD marks it `Not required`, in which case the automated suites named there are the completion gate.
