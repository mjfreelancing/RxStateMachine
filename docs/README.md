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
| What a package consumer reads on nuget.org                | the package readme, [src/RxStateMachine/README.md](../src/RxStateMachine/README.md); every link in it absolute ([packaging.md](standards/packaging.md) rule 1) |
| What a feature must do, and for whom                      | `docs/prd/` — see [prd/README.md](prd/README.md)                                                    |
| A later change to a Complete PRD                          | that PRD's `## Amendments`                                                                          |
| A significant technical decision, and why                 | `docs/adr/` — see [adr/README.md](adr/README.md)                                                    |
| A binding coding or engineering convention                | `docs/standards/` — see [standards/README.md](standards/README.md)                                  |
| How a concept works as a whole (the observable model, …)  | `docs/explanation/`, such as [transitions.md](explanation/transitions.md)                          |
| Allocated bytes per benchmark, at the end of each hot-path PRD | [allocation-history.md](allocation-history.md) ([testing.md](standards/testing.md) rule 26) |
| A runnable example of the library                         | `samples/` — one console project per sample, indexed in [samples/README.md](../samples/README.md) |
| A rule an agent must follow                               | `.github/instructions/` — the condensed rule plus a citation of its ADR or rule document            |
| A term with a precise meaning                             | the Terms section of the PRD that introduces it; a shared glossary is created when terms repeat     |

API reference is the XML documentation in the code; there is no separate reference folder.

## How to write a document

- **A requirement** → the `prd-discovery` skill produces a PRD; a later change is an amendment, not an edit.
- **A decision** → the `adr` skill, following [adr/README.md](adr/README.md).
- **A convention** → a rule document under [standards/](standards/README.md), agreed with the maintainer before it is written.
- **A document you touch for another reason** → correct it as part of that change. There is no separate documentation pass.

## Checking the set

`.github/scripts/docs-check/docs-check.ps1` validates ADR front matter, regenerates the ADR index, fails on
a broken relative link, checks that instruction files cite only accepted ADRs, rejects `PRD-`/`ADR-`
identifiers in code, and checks that every C# example in the root and package readmes is taken from a
sample. The build script runs it on every build, locally and in CI. Run it on its own from the repository
root; add `-Update` to regenerate the ADR index.
