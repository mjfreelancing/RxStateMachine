---
description: "C# and XML documentation rules for the library, samples and benchmarks"
applyTo: "**/*.cs"
---

# C#

The conventions are stated once, with their reasons, in
[`docs/standards/csharp.md`](../../docs/standards/csharp.md). Every rule a tool can decide is in
[`.editorconfig`](../../.editorconfig) and reported by the build: fix every warning in the files you
touch. This file condenses only the rules **no tool checks**, which review enforces. A convention not in
the rule document is not agreed: ask before adopting one.

## Review-only rules

- One type per file, named for the type without generic arity; nested types are exempt.
- A new type goes in the folder for what it does, not for what its name starts with; only the machine itself is in the library root. Folders are one level deep, each is its own namespace, and a new folder for public types is agreed first ([csharp.md](../../docs/standards/csharp.md) rule 4 lists them).
- `sealed` unless inheritance is a designed, documented extension point. `internal` unless a consumer genuinely needs it public; never public so a test can reach it (`InternalsVisibleTo` does that).
- No primary constructors on classes or structs; positional records and the base-call-only form (`class X() : Base(50)`) are allowed.
- `const` only for values that can never change; otherwise `static readonly`.
- Never use the null-forgiving `!`; restructure or guard. Use `required`, never `= null!`. Annotate `Try…` `out` parameters with `[NotNullWhen(true)]`, throw helpers with `[DoesNotReturn]`, and use `nameof` in attributes. Public state/trigger type parameters take `notnull`.
- `var` unless the explicit type changes the meaning: a bare numeric literal, an interface or base type, or a nullable-oblivious source.
- A check through `?.` is a property pattern (`existing is { HasUnguardedRegistration: true }`, `existing is { Fallback: not null }`), never `?.… == true` or `?.… is not null`.
- Call a delegate with `.Invoke(...)` (`exitAction.Invoke(transition)`, `guard.Invoke()`), never as if it were a method.
- No nested ternaries; use a switch expression (on a tuple when the conditions differ). Never add a `_` arm to a switch over an enum.
- Assign a data-carrying object to a named variable before passing it; `new Uri(text)`-style conversions are exempt.
- New extension members go in a C# 14 `extension` block; one form per class; the class is `<ExtendedType>Extensions`.
- Lines within 140 characters. Parameters start on the method's line and wrap only past 140, after a comma, several per line; never one per line or at the opening parenthesis.
- A configuration chain with more than one registration puts `Configure(state)` on its own line and each registration on its own line below it, indented once; a single registration that fits stays on one line.
- In a wrapped condition, `&&` / `||` end the line.
- Member order: nested types, constants, static readonly fields, readonly dependency fields, other fields, properties, constructors, then methods public → protected → internal → private.
- Chain constructor overloads to one main constructor; declare backing fields in parameter order.
- Spell names out, lambda parameters included (`transition => …`, never `x => …`); accepted short forms are `config`, `info`, `max`/`min`, `id`, `kvp`, `cts`, and `i` as a single `for` counter.
- Acronyms: two letters uppercase (`IO`), three or more PascalCase (`Json`); one-word abbreviations as words (`Id`). Expand it and count the words to tell a two-letter acronym from an abbreviation. Product names keep their own spelling (`Rx`).
- `GetX` throws when missing, `FindXOrDefault` returns `null`, `TryGetX` returns `bool` plus an annotated `out`. A `Get…` never returns `null`.
- Return `IReadOnlyList<T>` (or `IReadOnlyCollection<T>`) for materialised results, `IEnumerable<T>` only when laziness is the contract, and an empty collection, never `null`.
- `Async` suffix on every awaitable-returning method except tests. `CancellationToken` last, optional on the public API, passed to every call that accepts one. Name it `cancellationToken` in a method and `token` in a lambda, documentation examples included; name a `CancellationTokenSource` `cts`.
- No `.Result`, `.Wait()` or `.GetAwaiter().GetResult()`; no `async void`; no `Task.Run` around synchronous work; await (never return the task) inside `using`, `try` or a lock.
- `ConfigureAwait(false)` on every `await` in library code (tests, samples and benchmarks exempt).
- Every timestamp and timer comes from the injected `IScheduler`; never `DateTime.Now`, `DateTime.UtcNow` or `DateTimeOffset.UtcNow`.
- Guard arguments first, at public and internal entry points only, with the BCL throw helpers (`ArgumentNullException.ThrowIfNull` and siblings); prefer early returns.
- Throw the most specific BCL exception, never `Exception`/`SystemException`/`ApplicationException`; the message names the state and trigger and says how to fix it.
- `ArgumentException` (or a subclass) for an argument wrong in itself; `InvalidOperationException` for a call that conflicts with the object's state or earlier calls ([csharp.md](../../docs/standards/csharp.md) rule 37).
- Catch only what you can act on; `throw;` not `throw ex;`; to rethrow outside the `catch`, `ExceptionDispatchInfo.Capture` then `.Throw()`; keep the inner exception; use `when` filters; never swallow silently; let `OperationCanceledException` propagate.
- One clear responsibility per type and method; composition over inheritance; immutable by default; the simplest design that meets the requirement, with no abstraction, option or extension point for a hypothetical need.
- Extract duplication on the third occurrence, not the second; but logic that decides one engine behaviour (such as guard evaluation) exists in one place from the start.
- Comments explain why; a sample's may also explain what ([build.md](../../docs/standards/build.md) rule 13). No commented-out or unused code, and no `TODO`: deferred work goes in the PRD's Out of Scope or deferred list, never in code.
- Library code: no static mutable state, no dynamic code loading, no deserialization of untrusted input. The library is `IsAotCompatible`; fix trimming/AOT warnings, never suppress them without a justification.

## XML documentation

The build fails on an undocumented public or protected member. Beyond that:

- Internal types and members get a `<summary>` too; private members only where intent is not obvious; every enum member gets a `<summary>`. Test projects are exempt.
- `<inheritdoc />` for explicit interface implementations and for members that fully implement or override a documented member; add `<remarks>` only when the override meaningfully diverges.
- `<summary>`: one or two sentences saying what, not how; do not restate the member name. Write a `<param>` for every parameter. Write `<returns>` only when the return type does not already say what the value means.
- Use `<see cref="..." />` rather than plain type names, `<see langword="..." />` for keywords, and `<c>...</c>` for literals or snippets.
- For a member that exposes an observable, say whether the stream is hot or cold, whether it replays, and when it completes. For a member that deliberately throws, document the exceptions with `<exception cref="..."/>`.
- Keep it short: what the member does, what it throws and any constraint on calling it. A longer explanation, a table of cases or a worked example goes in a Markdown page under `docs/explanation/`.
- Internal notes are regular code comments that explain why, not what.
