---
id: ADR-0001
title: The library targets net10.0 and above
status: accepted
date: 2026-11-27
area: build
---

# ADR-0001: The library targets net10.0 and above

**Summary:** In the context of choosing the frameworks the package ships assets for, facing the cost of
keeping `netstandard2.0` alive (shims, `#if` gates, a .NET Framework test run and a capped language and
API surface), we decided that `net10.0` is the lowest target and that only `net*` targets from .NET 10
onward are shipped, to build on current C# and BCL features from the first release, accepting that
.NET Framework, Unity (Mono) and out-of-support .NET consumers cannot use the package.

## Context and Problem Statement

The package needs a set of target frameworks before any code is written. Shipping a `netstandard2.0`
asset alongside the modern targets was considered: it is the only route to .NET Framework 4.6.2–4.8.1
and to Unity, but it:

- lacks runtime features the API may want: default interface members, static abstract interface
  members, `allows ref struct` and `System.Threading.Lock`;
- lacks modern BCL members (`ArgumentNullException.ThrowIfNull`, frozen collections, trimming and AOT
  annotations), so they come from shims or from backport packages, adding runtime dependencies the
  library would not otherwise need;
- is only genuinely tested by running the suite on .NET Framework, which is Windows-only;
- leaves consumers on C# 7.3 by default, so newer API shapes (such as extension properties) are
  unusable for them.

.NET 8 and 9 left support on 2026-11-10, and .NET 11 is released. Every host named in the goals (console,
services, MAUI, desktop on modern .NET, Linux and ARM gateways) runs `net10.0` or later.

## Decision Drivers

- Adding a target framework later is a non-breaking change; removing one after release is breaking.
- No compatibility code in the library unless a real consumer needs it.
- One behaviour, tested the same way, on every shipped asset.
- The decision should not go stale each time a .NET release ships.

## Considered Options

1. `netstandard2.0` plus `net10.0` and later.
2. `net10.0` and later `net*` releases only.
3. `net10.0` only. Its asset already runs on later runtimes.

## Decision Outcome

Chosen option: 2, because it reaches every supported .NET runtime without compatibility code, and it
keeps the reversible direction open. `netstandard2.0` (or a `net4x` target) can be added in a minor
release if a real consumer needs it, while dropping it after release would strand users. Later releases
are shipped alongside the LTS `net10.0` so the library can adopt their APIs behind narrow `#if` gates as
they prove useful, and so the suite runs on each runtime. The current list of targets lives in the
library project file, not here; when this decision was made it was `net10.0;net11.0`.

The rules this imposes:

- `net10.0` is the lowest target. No earlier `net*` or `netstandard*` target is added, and the floor is
  not raised, without a new ADR.
- A later `net*` release can be added as a target, or a standard-term target that has left support
  replaced by its successor, without a new ADR.
- No polyfill or shim types for older frameworks. A difference between targets is a narrow, commented
  `#if` gate with identical public behaviour.
- The test suite runs on every target runtime.

### Consequences

- Good, because current C# and BCL features are used directly: throw helpers, `Lock`, `required`,
  nullability attributes and extension blocks, with no shims.
- Good, because the CI matrix and the test project stay small and cross-platform.
- Good, because a new .NET release changes the project file, not this record.
- Bad, because .NET Framework, Unity (Mono) and .NET 8/9 consumers cannot use the package. Reaching them
  later means a new ADR and the costs listed above.
- Bad, because standard-term targets leave support after 18 months, so the target list needs a change
  each time one does.

### Confirmation

- Build: the lowest entry in the library project's `TargetFrameworks` is `net10.0`, and every entry is a
  `net*` target of .NET 10 or later. Set when the project foundations are delivered.
- Test: the test project targets the same frameworks, and every leg runs.
- Review: a target below `net10.0`, a `netstandard*` target, a shim type or a broad `#if` block needs a
  new ADR.

## More Information

- Coding conventions that rely on this decision: [csharp.md](../standards/csharp.md).
- .NET support policy: https://dotnet.microsoft.com/platform/support/policy/dotnet-core
