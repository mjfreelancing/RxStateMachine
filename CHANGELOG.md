# Changelog

All notable changes to RxStateMachine are recorded in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project
adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added

- `StateMachine<TState, TTrigger>`, created in an initial state, with `State`, `Configure` and `Fire`. Any
  non-nullable type can be a state or a trigger; both are compared with their default equality.
- `StateConfiguration<TState, TTrigger>.Permit`, which moves the machine to a fixed state when a trigger is
  fired. A permit to the state's own source, or a second permit for the same trigger, throws when it is
  configured.
- `Fire` returns a `Transition<TState, TTrigger>` with the source, destination, trigger, kind
  (`TransitionKind.Transitioned`), payload and failed guards. A trigger the current state has no
  registration for throws `InvalidOperationException` and leaves the state unchanged.
- Configuration closes when the first trigger is fired; configuring after that throws.

[Unreleased]: https://github.com/mjfreelancing/RxStateMachine/commits/main/
