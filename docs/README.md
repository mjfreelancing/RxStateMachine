# Documentation

Everything written about RxStateMachine, grouped by what you want to do.

## Use the library

| Document                                                        | What it gives you                                                       |
| --------------------------------------------------------------- | ----------------------------------------------------------------------- |
| [Repository readme](../README.md)                               | What the library is, a getting-started example and how to build it      |
| [Package readme](../src/RxStateMachine/README.md)               | The page shown on nuget.org: how to install the package, and the same getting-started example |
| [How transitions work](explanation/transitions.md)              | The concepts, the kinds of transition, the order of operations, failures and threading, with diagrams |
| [How the observable surface works](explanation/observable-surface.md) | The streams, when subscribers are notified, triggers from observables, sources on several threads and disposal, with diagrams |
| [How to ask a machine about itself](explanation/introspection.md) | What each trigger would do and why one was refused, keeping buttons up to date, and reading back the configuration, with tables of cases and a diagram |
| [How failures surface](explanation/error-handling.md)           | Every way something can go wrong, where you see it and where it leaves the machine |
| [FAQ and known differences](explanation/faq.md)                 | Short answers, and what may surprise you coming from Stateless, Rx.NET or ReactiveUI |
| [Samples](../samples/README.md)                                 | Small runnable programs, each showing one thing                          |
| [Changelog](../CHANGELOG.md)                                    | What changed in each release                                            |
| [Security policy](../SECURITY.md)                               | How to report a vulnerability, and which versions receive fixes         |

The API reference is the XML documentation in the code: your editor shows it on hover.

## Understand the design

| Document                                         | What it gives you                                                         |
| ------------------------------------------------ | ------------------------------------------------------------------------- |
| [Decisions (ADRs)](adr/README.md)                | The significant technical decisions and why they were made                 |
| [Features (PRDs)](prd/README.md)                 | What each feature must do and for whom, and its status                     |
| [Allocation history](allocation-history.md)      | Allocated bytes per benchmark, recorded as the engine changes, and representative timings |

## Contribute

| Document                                         | What it gives you                                                         |
| ------------------------------------------------ | ------------------------------------------------------------------------- |
| [Standards](standards/README.md)                 | The agreed coding, testing, build, packaging, release and workflow conventions |
| [Documentation conventions](standards/documentation.md) | Where each kind of document goes, how it is written and how it is checked |
