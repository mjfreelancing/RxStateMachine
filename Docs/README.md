# Documentation

This file is the map, and the rule that keeps the documentation from sprawling: **every kind of document
has exactly one home.** Place a document by this table before writing it. A document that fits no row is
a reason to ask, not to invent a folder.

## The rule

- **Never restate** what the code, a project file or a package manifest already says. Version numbers belong in the manifests.
- **Rationale lives once**, in an ADR. Every other document links to it.

## Where does X go?

| If you are writing…                                       | It goes in                                                                                         |
| --------------------------------------------------------- | -------------------------------------------------------------------------------------------------- |
| What the library is and why, for a first-time reader      | the root [README.md](../README.md)                                                                  |
| What a feature must do, and for whom                      | `Docs/prd/` — see [prd/README.md](prd/README.md)                                                    |
| A later change to a Complete PRD                          | that PRD's `## Amendments`                                                                          |
| A significant technical decision, and why                 | `Docs/adr/` — see [adr/README.md](adr/README.md)                                                    |
| A binding coding or engineering convention                | `Docs/standards/` — see [standards/README.md](standards/README.md)                                  |
| How a concept works as a whole (the observable model, …)  | `Docs/explanation/` (created when the first page is written)                                        |
| A rule an agent must follow                               | `.github/instructions/` — the condensed rule plus a citation of its ADR or rule document            |
| A term with a precise meaning                             | the Terms section of the PRD that introduces it; a shared glossary is created when terms repeat     |

API reference is the XML documentation in the code; there is no separate reference folder.

## Scratch

[planning-capture.md](planning-capture.md) holds the planning notes worth keeping
(the original documents remain in git history), none of it agreed. Discovery draws on it and marks items off as PRDs, ADRs and
rule documents settle them. It is deleted when nothing in it is left unsettled.

[handover.md](handover.md) gives an agent starting a new session the current state of the work and how
the maintainer wants it done. It is a snapshot, deleted once it no longer describes the work.

## How to write a document

- **A requirement** → the `prd-discovery` skill produces a PRD; a later change is an amendment, not an edit.
- **A decision** → the `adr` skill, following [adr/README.md](adr/README.md).
- **A convention** → a rule document under [standards/](standards/README.md), agreed with the maintainer before it is written.
- **A document you touch for another reason** → correct it as part of that change. There is no separate documentation pass.

## Checking the set

`.github/scripts/docs-check/docs-check.ps1` validates ADR front matter, regenerates the ADR index, fails on
a broken relative link, checks that instruction files cite only accepted ADRs, and rejects `PRD-`/`ADR-`
identifiers in code. Run it from the repository root; add `-Update` to regenerate the ADR index.
