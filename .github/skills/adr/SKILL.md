---
name: adr
description: "Record a technical decision as an Architecture Decision Record: take the next number, write the front matter and body from the template, cite the evidence, update the instruction files and rule documents that should point at it, and run docs-check. Use when a change makes a decision that outlives its feature, or when asked to document why something is the way it is. Never stages or commits."
argument-hint: "[the decision, or the change that made it]"
---

# Architecture Decision Record

Write one ADR for one decision. The record is short, dated and citable; the reasoning that made it is
what a reader six months from now needs, and the code alone will not carry it.

Read [docs/adr/README.md](../../../docs/adr/README.md) first: it carries the significance test, the
format, the statuses and the amendment rules. This skill is the procedure that applies them.

## Hard rules

- **The human makes the decision.** An ADR records a decision the human has made or accepted. When the decision is still open, put the options to them first; never write an ADR for a choice you made on their behalf.
- **One decision per file.** If the draft covers several, write several ADRs.
- **Related decisions may form a family.** Group them with links from an overview, but do not combine independent decisions in an umbrella ADR.
- **Never rewrite an accepted decision in place.** Supersede it: set the old record to `superseded`, point `superseded-by` at the new one, and give the new one `supersedes`.
- **Never reuse a number.** A withdrawn draft still consumes its number.
- **Decision Outcome states the decision and the rules it imposes, nothing else.** Tuning values, call sites, inventories of current usage and history go in More Information. A second rule that no Considered Option weighs is a second decision, or it belongs somewhere else.
- **Confirmation must name something mechanical** — a test, an analyzer, a build setting, an instruction file or a review rule. A record with no enforcement is prose, and prose drifts. If nothing mechanical exists yet, name the review rule and say what would enforce it.
- **Never stage or commit.** Offer a commit message and stop; the human stages and commits.
- **Never name a PRD, ADR, task list or requirement ID in code, tests, comments or test names.** An ADR may cite them; code may not.

## Procedure

### 1. Decide whether it is an ADR at all

Apply the "When to write one" test. A coding convention belongs in
[docs/standards/](../../../docs/standards/) as a rule document. A product rule, or behaviour specific to
one feature, belongs in the PRD. Ask whether the decision would constrain a feature that does not exist
yet: a record that would only restate one PRD's requirements is not an ADR. An approach tried and dropped
without shipping belongs in the `Considered Options` of the ADR that replaced it.

When the decision comes from the planning capture (`docs/planning-capture.md`), it is not yet a decision:
confirm it with the human, and cite the capture item as where the idea came from, not as evidence that
it was agreed.

Stop and say so when it is not an ADR, naming where it belongs instead.

### 2. Take the next number

List `docs/adr/`, read the highest four-digit number after the `ADR-` prefix, and add one (`ADR-0001`
when there are none). The folder is the authority, not a plan or task list.

### 3. Write the file

Copy [references/adr.template.md](./references/adr.template.md) to
`docs/adr/ADR-NNNN-kebab-case-title.md` and fill it in:

1. **Front matter** — the five required fields, plus `related-prds` when the decision came from a PRD. `date` is when the decision was made, not today.
2. **Heading** — `# ADR-NNNN: <title>`, matching the front matter.
3. **Summary** — one sentence in the form "In the context of …, facing …, we decided …, to achieve …, accepting …".
4. **Context and Problem Statement** — the forces, not the history of the discussion.
5. **Considered Options** — at least two, including the status quo when the decision is already in the code.
6. **Decision Outcome** with **Consequences** (good and bad) and **Confirmation**.
7. **Length** — 40 to 120 lines, ceiling about 150. A longer draft is several decisions, or a design document that belongs in `docs/explanation/`.

### 4. Point the rest of the documentation at it

- An instruction file that states the rule gets the ADR number appended in parentheses, for example `… queued mode is never enabled implicitly (ADR-0004).` Rules stay imperative; the rationale is not copied in. Only an `accepted` ADR may be cited from an instruction file.
- A rule document under `docs/standards/` that restates the decision links to the ADR instead.
- An explanation page that describes the decision links to it rather than repeating it.

### 5. Check, then stop

The front matter drives the generated index, so regenerate it and validate:

```powershell
pwsh ./.github/scripts/docs-check/docs-check.ps1 -Update
pwsh ./.github/scripts/docs-check/docs-check.ps1
```

Run the same two commands again when the record moves from `proposed` to `accepted` (the `prd-delivery`
skill does this at close-out), because the status change alters the index and decides which citations
are valid.

Both runs must pass. Report the file written, the documents you pointed at it, the result of each run,
and offer a commit message. Never stage or commit.

## When the decision came from a PRD

- The ADR stays `proposed` while the PRD is `Planning` or `In Progress`, and becomes `accepted` when the PRD is `Complete`. `prd-delivery` performs that flip at close-out.
- Name the ADR in the PRD's "Decisions Carried Into This Document" table.
- If the ADR replaces a decision an earlier PRD recorded, the PRD that causes the change lists it under "Effect on Earlier Documents", and the earlier PRD receives an `AM-n` entry.

## A standalone decision

An ADR not raised by a PRD (for example a build or process decision) is `accepted` once the human approves
it and it is committed.
