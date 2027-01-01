# <Feature name> PRD

**Status:** Planning
**Last Updated:** <yyyy-mm-dd>
<!-- **Amended:** <yyyy-mm-dd> — <count> amendments, see [Amendments](#amendments). Uncomment only once the document is Complete and a later change has overtaken it. -->
**Feature ID:** NNNN
**Discovery:** complete
**Builds on:** <PRD-NNNN, … or "nothing">
**Scope:** <One paragraph. What the feature does, who uses it, and — explicitly — what it does not cover
and where those parts live instead. This paragraph is the contract the delivery plan is checked against.>

## Problem Statement

<What is wrong today, who it affects, and why it matters. State the current behaviour with evidence:
what a consumer can do now, and what they are forced to do instead. Do not describe the solution here.>

## Actors

<Include when more than one party interacts with the feature differently — for example the consumer
who configures the machine, consumer code the machine invokes (guards, actions, subscribers), and an
upstream observable that feeds it. Omit when there is only one.>

| Actor   | Definition                              | What it can do or cause |
| ------- | --------------------------------------- | ----------------------- |
| <actor> | <what makes something this actor>       | <its reach>             |

## Terms

<Only words used repeatedly with a specific meaning. Omit the section if there are none.>

- **<term>** — <definition, precise enough that two readers would draw the same line>.

## Public API

<Include when the feature adds or changes public surface. Describe it at the level a consumer writes
against: the types and members, their shape, and the names agreed in discovery. Exact signatures are
settled in delivery and recorded in the code; this section records what was agreed, not a listing.>

## Requirements

<Group by behaviour area. Letter the groups in order, `A`, `B`, `C`, …, taking the next unused letter
for each new group, and number within each group — `A1`, `A2`, `B1` — so any requirement can be
referenced in review and in discussion. State behaviour a consumer can observe. Every requirement traces
to an answer in discovery.

When a rule depends on a combination of conditions, state it as a table of cases, one row for each, rather
than in prose.

When the feature needs an explanation page, give the page a requirement of its own that says what it must
have: a runnable example, its real output, the cases as a table and the rule behind them. The requirement
also says that somebody who does not know the feature reads the page cold before it is finished.>

### A. <behaviour area>

- **A1.** <requirement>
- **A2.** <requirement>

### B. <behaviour area>

- **B1.** <requirement>

## Edge Cases

<Situations the requirements must hold under, each with the agreed behaviour. Edge cases take the next
letter after the last requirement group (here `C`, after groups `A` and `B`) and are numbered `C1`,
`C2`, … so they can be referenced. Omit when the requirements already cover them.>

- **C1.** <situation> — <agreed behaviour>.

## Requirement Coverage

<Every requirement and edge case, and what proves it. Name the test, suite or manual scenario that fails
if the requirement stops holding; a requirement with no row is either untested or not really a
requirement. Fill this in as delivery proceeds, and keep it accurate at completion.>

| Requirement | Verified by                                 |
| ----------- | ------------------------------------------- |
| A1          | <test fixture or suite, or manual scenario> |

## Out of Scope

<Each item left out, labelled as one of two kinds: **deferred** to a named feature that will deliver it, or
**excluded** for good, with the reason. An item without a label is how scope quietly returns.>

- <item> — **deferred** to <the feature that will deliver it>.
- <item> — **excluded**: <why the library will not do it>.

## Known Risks and Accepted Limitations

<Behaviours that are understood, accepted and not being fixed. Omit when there are none.>

- **<risk>** — <what happens, why it is accepted, and what would change the decision>.

## Assumptions

<Things taken as true that, if false, invalidate requirements above. Omit when there are none.>

- <assumption>

## Decisions Carried Into This Document

<The decisions reached during discovery, as a table, so a reader can see what was settled without
reading the discovery transcript. A decision that meets the significance test becomes an ADR, and the
`ADR` column names it; a product rule stays here with no ADR. State each decision in full: never cite
an item ID or section of a secondary source (planning notes, discovery documents, other scratch
material), which may be deleted.>

| Decision   | Resolution   | ADR                |
| ---------- | ------------ | ------------------ |
| <decision> | <resolution> | <ADR-NNNN, or "—"> |

## Effect on Earlier Documents

<Every Complete PRD, accepted ADR or rule document this feature makes wrong, and the amendment entry that
will record it. An accepted ADR whose decision still stands gets a dated clarification instead; one whose
decision changes is superseded. The delivery skill writes the entries at close-out. State "None."
explicitly when there are none.>

| Document                              | What changes               | Amendment                                       |
| ------------------------------------- | -------------------------- | ----------------------------------------------- |
| <PRD-NNNN, ADR-NNNN or rule document> | <what it now says wrongly> | <AM-n, "(dated clarification)", or "(rewrite)"> |

## Open Questions

<Only what genuinely remains open. Each phrased so it makes sense without the discovery conversation,
and each with what is needed to close it. Delete the section when there are none.>

- **<question>** — <why it is still open and what would resolve it>.

## Manual Test Plan

<Executed by a person at the end of delivery, against the built package or the samples. Complements the
automated suites; do not restate what they already assert. If the automated suites cover every behaviour
this plan would check, replace everything below with a single line —
`**Not required** — <the suites and tests that cover it>` — and say why no manual check adds value.>

### Setup

1. <How to build or pack, and where to consume it from. To test the package: "Run `pwsh ./consumer.ps1` on
   the delivery branch and create a project outside the repository, named **the consumer** below." When a
   scenario uses the package readme, add: "The readme that ships in the package is then at
   `~/.nuget/packages/rxstatemachine/<version>/README.md`, where `~` is your user folder. Its source is
   `src/RxStateMachine/README.md`.">
2. <Anything to create before testing, named so scenarios can refer to it.>

### A. <scenario group>

- **A1 — <scenario>.** <Steps. When they use code from a readme or a page, name the heading it is under and
  exactly which code blocks to copy.>
  Expected: <the observable result.>

### Cleanup

- <How to remove anything the plan created.>

### Results

| ID | Scenario         | Result | Notes |
| -- | ---------------- | ------ | ----- |
| A1 | <scenario group> |        |       |

## Amendments

Append-only, oldest first. The text above is this document as approved; read it through these entries.
Each entry: `### AM-n — <yyyy-mm-dd> — <Superseded | Obsoleted | Corrected | Clarified>`, then what
changed, which requirement IDs it affects, and the PRD or ADR that caused it.

None.

## Verification Evidence

<Filled in by the delivery skill at close-out, from the stage plan. This is the part of the plan that
cannot be reconstructed once it is deleted.>

### Deliberately broken, one at a time

<One row per fault deliberately introduced to prove an assertion fires: what was broken, what the suite
answered, and the verdict.>

| Fault introduced | What the suite answered | Verdict  |
| ---------------- | ----------------------- | -------- |
| <fault>          | <failure observed>      | <proved> |

### What the evidence cannot show

<The limits: a test that checks the rule rather than the product, a suite or target that was not run,
a result that holds only on an idle machine.>

- <limit>
