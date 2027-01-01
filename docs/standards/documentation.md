# Documentation conventions

Where each kind of document goes, how it is written and how the set is checked. The reader's map of the
documentation is [docs/README.md](../README.md).

## 1. Every kind of document has exactly one home

Place a document by this table before writing it. A document that fits no row is a reason to ask, not
to invent a folder. A new document outside `docs/prd/`, `docs/adr/` and `docs/standards/` also gets a
line in the map, [docs/README.md](../README.md), in the same change; a document inside those folders is
listed in its folder's index instead.

| If you are writing…                                       | It goes in                                                                                         |
| --------------------------------------------------------- | -------------------------------------------------------------------------------------------------- |
| What the library is and why, for a first-time reader      | the root [README.md](../../README.md)                                                               |
| What a package consumer reads on nuget.org                | the package readme, [src/RxStateMachine/README.md](../../src/RxStateMachine/README.md); every link in it absolute ([packaging.md](packaging.md) rule 1) |
| What a feature must do, and for whom                      | `docs/prd/` — see [prd/README.md](../prd/README.md)                                                 |
| A later change to a Complete PRD                          | that PRD's `## Amendments`                                                                          |
| A significant technical decision, and why                 | `docs/adr/` — see [adr/README.md](../adr/README.md)                                                 |
| A binding coding or engineering convention                | `docs/standards/` — see [standards/README.md](README.md)                                            |
| How a concept works as a whole (the observable model, …)  | `docs/explanation/`, such as [transitions.md](../explanation/transitions.md)                       |
| A common question, or a known difference from another library | [explanation/faq.md](../explanation/faq.md), linking to the page that explains it |
| Allocated bytes per benchmark at the end of each hot-path PRD, and one set of representative timings | [allocation-history.md](../allocation-history.md) ([testing.md](testing.md) rule 26)          |
| A runnable example of the library                         | `samples/` — one console project per sample, indexed in [samples/README.md](../../samples/README.md) |
| A rule an agent must follow                               | `.github/instructions/` — the condensed rule plus a citation of its ADR or rule document            |
| A term with a precise meaning                             | the Terms section of the PRD that introduces it; a shared glossary is created when terms repeat     |

API reference is the XML documentation in the code; there is no separate reference folder.

## 2. Never restate

Never restate what the code, a project file or a package manifest already says. Version numbers belong
in the manifests.

## 3. Rationale lives once

Rationale lives once, in an ADR. Every other document links to it.

## 4. How a document is written

- **A requirement** → the `prd-discovery` skill produces a PRD; a later change is an amendment, not an edit.
- **A decision** → the `adr` skill, following [adr/README.md](../adr/README.md).
- **A convention** → a rule document under [standards/](README.md), agreed with the maintainer before it is written.
- **A document you touch for another reason** → correct it as part of that change. There is no separate documentation pass.

## 5. Checking the set

`.github/scripts/docs-check/docs-check.ps1` validates ADR front matter, regenerates the ADR index, fails on
a broken relative link, checks that instruction files cite only accepted ADRs, rejects `PRD-`/`ADR-`
identifiers in code, and checks that every C# example in the root and package readmes is taken from a
sample. The build script runs it on every build, locally and in CI. Run it on its own from the repository
root; add `-Update` to regenerate the ADR index.

## 6. Getting started stays short

Getting started, in the root README and in the package readme, is one example and one table. A feature that a
reader should know about adds a row to the table: what they can do with it, the sample that shows it and the
page that explains it. It does not add another example.
