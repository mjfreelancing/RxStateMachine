# RxStateMachine

A generic, type-safe, observable-first state machine library for .NET, built on System.Reactive.

RxStateMachine keeps the familiar fluent configuration style of .NET state machine libraries, but makes
the machine natively observable: its state, transitions and errors are reactive streams, and triggers
can be fired directly or wired from any other observable.

## Status

**In development.** This version contains no public API yet; it exists so the package, its build and
its checks are in place before the first feature ships. Follow the
[repository](https://github.com/mjfreelancing/RxStateMachine) for progress.

## Install

```shell
dotnet add package RxStateMachine
```

RxStateMachine targets .NET 10 and later and depends on
[System.Reactive](https://www.nuget.org/packages/System.Reactive).

## Links

- [Source code and documentation](https://github.com/mjfreelancing/RxStateMachine)
- [Changelog](https://github.com/mjfreelancing/RxStateMachine/blob/main/CHANGELOG.md)
- [Report a security vulnerability](https://github.com/mjfreelancing/RxStateMachine/security/policy)
- [License (MIT)](https://github.com/mjfreelancing/RxStateMachine/blob/main/LICENSE)
