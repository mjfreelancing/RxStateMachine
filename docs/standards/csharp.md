# C# code conventions

How C# is written in this repository. Each rule says how it is enforced. Where a rule depends on the
target frameworks it cites [ADR-0001](../adr/ADR-0001-the-library-targets-net10-and-above.md).

[`.editorconfig`](../../.editorconfig) holds every rule a tool can decide; this document states each rule
once, with the reason. `.github/instructions/csharp.instructions.md` carries the review-only rules in
condensed form for agents. A convention not listed here is not agreed: ask before adopting one.

## Enforcement tags

| Tag         | Meaning                                                                                                  |
| ----------- | -------------------------------------------------------------------------------------------------------- |
| `[error]`   | Reported by the build and fails it (`warning` severity, promoted by `TreatWarningsAsErrors`).            |
| `[warning]` | The style tier: reported by the build as a warning but never fails it (listed in `WarningsNotAsErrors`). |
| `[format]`  | Checked by `dotnet format`, never by the build.                                                          |
| `[review]`  | No tool can decide it; the reviewer applies it.                                                          |

The build settings that make the first two tiers work (`Nullable`, `ImplicitUsings`,
`TreatWarningsAsErrors`, `WarningsNotAsErrors`, `EnforceCodeStyleInBuild`, `GenerateDocumentationFile`,
and `AnalysisLevel` `latest-recommended` from [build.md](build.md) rule 11) are set in
`Directory.Build.props` and the project files.

## Quick reference

| #   | Rule                                                                                      | Enforcement                         |
| --- | ----------------------------------------------------------------------------------------- | ----------------------------------- |
| 1   | [Warnings are errors, except the style tier](#1-warnings-are-errors-except-the-style-tier) | build settings                      |
| 2   | [Files: spaces, encoding, line endings](#2-files-spaces-encoding-line-endings)            | `[format]`, `.gitattributes`        |
| 3   | [One type per file](#3-one-type-per-file)                                                  | `[review]`                          |
| 4   | [Folders by purpose, with matching namespaces](#4-folders-by-purpose-with-matching-namespaces) | `[review]`; `[warning]` IDE0161, IDE0130 |
| 5   | [`sealed` by default](#5-sealed-by-default)                                                | `[review]`                          |
| 6   | [`internal` by default](#6-internal-by-default)                                            | `[review]`; `[warning]` IDE0040     |
| 7   | [No primary constructors on classes and structs](#7-no-primary-constructors-on-classes-and-structs) | `[review]`                 |
| 8   | [Visible state through properties, never fields](#8-visible-state-through-properties-never-fields) | `[error]` CA1051            |
| 9   | [`const` only for values that never change](#9-const-only-for-values-that-never-change)    | `[review]`                          |
| 10  | [Nullable reference types; no `!`](#10-nullable-reference-types-no-)                        | `[error]` CS86xx; `[review]`        |
| 11  | [`required`, never `= null!`](#11-required-never--null)                                    | `[review]`                          |
| 12  | [Nullability attributes and `notnull`](#12-nullability-attributes-and-notnull)             | `[review]`                          |
| 13  | [`var` by default](#13-var-by-default)                                                     | `[warning]` IDE0007                 |
| 14  | [Braces always](#14-braces-always)                                                         | `[warning]` IDE0011                 |
| 15  | [Expression bodies for properties, not methods](#15-expression-bodies-for-properties-not-methods) | `[warning]` IDE0021–IDE0027, IDE0053, IDE0061 |
| 16  | [Pattern matching](#16-pattern-matching)                                                   | `[warning]`; `[review]`             |
| 17  | [No nested ternaries](#17-no-nested-ternaries)                                             | `[review]`                          |
| 18  | [A switch over an enum has no discard arm](#18-a-switch-over-an-enum-has-no-discard-arm)   | `[error]` CS8509                    |
| 19  | [Small language preferences](#19-small-language-preferences)                               | `[warning]`; `[error]` IDE0005, IDE0060; `[review]` |
| 20  | [No data objects built inside a call argument](#20-no-data-objects-built-inside-a-call-argument) | `[review]`                    |
| 21  | [Extension blocks first](#21-extension-blocks-first)                                       | `[review]`                          |
| 22  | [140-character lines and parameter wrapping](#22-140-character-lines-and-parameter-wrapping) | `[review]`                        |
| 23  | [Boolean operators at the end of the line](#23-boolean-operators-at-the-end-of-the-line)   | `[review]`                          |
| 24  | [Member order](#24-member-order)                                                           | `[review]`                          |
| 25  | [Constructor shape](#25-constructor-shape)                                                 | `[review]`                          |
| 26  | [Identifier casing](#26-identifier-casing)                                                 | `[error]` IDE1006                   |
| 27  | [No cryptic abbreviations](#27-no-cryptic-abbreviations)                                   | `[review]`                          |
| 28  | [Acronyms and abbreviations](#28-acronyms-and-abbreviations)                               | `[review]`                          |
| 29  | [The name says what happens when it is not found](#29-the-name-says-what-happens-when-it-is-not-found) | `[review]`              |
| 30  | [Returning collections](#30-returning-collections)                                         | `[review]`                          |
| 31  | [Async naming and cancellation](#31-async-naming-and-cancellation)                         | `[review]`; `[error]` CA2016        |
| 32  | [No blocking, no `async void`, no `Task.Run` wrapping](#32-no-blocking-no-async-void-no-taskrun-wrapping) | `[review]`           |
| 33  | [`ConfigureAwait(false)` in library code](#33-configureawaitfalse-in-library-code)         | `[error]` CA2007                    |
| 34  | [Lock fields are `System.Threading.Lock`](#34-lock-fields-are-systemthreadinglock)         | `[warning]` IDE0330                 |
| 35  | [Time comes from the scheduler](#35-time-comes-from-the-scheduler)                         | `[review]`                          |
| 36  | [Argument guards](#36-argument-guards)                                                     | `[error]` CA1510–CA1513; `[review]` |
| 37  | [Throwing](#37-throwing)                                                                   | `[review]`                          |
| 38  | [Catching](#38-catching)                                                                   | `[review]`; `[error]` CA2200        |
| 39  | [XML documentation](#39-xml-documentation)                                                 | `[error]` CS1591; `[review]`        |
| 40  | [Design principles](#40-design-principles)                                                 | `[review]`                          |
| 41  | [Comments, dead code and `TODO`](#41-comments-dead-code-and-todo)                          | `[review]`; `[error]` CS0162        |
| 42  | [Trimming- and AOT-safe, no hidden state](#42-trimming--and-aot-safe-no-hidden-state)      | `[error]` IL2xxx/IL3xxx; `[review]` |

## Build and files

### 1. Warnings are errors, except the style tier

Every compiler and analyzer warning fails the build: nullable violations, naming, unused usings and
parameters, and code-quality analyzers. Pure style preferences (the `[warning]` rules below) stay visible
as warnings but never fail it, so a stray `var` or brace choice does not block the edit-compile-test loop.
Whitespace never reaches the build at all (`IDE0055` is off); `dotnet format` checks it.

A suppression is narrow (a scoped `#pragma` or `[SuppressMessage]`) and says why in its justification;
never a project-wide `NoWarn`.

**Why.** A red build then always means something is wrong, and style stays consistent without becoming a
source of build failures.

### 2. Files: spaces, encoding, line endings

`[format]` · `.gitattributes`

- 4 spaces, never tabs; UTF-8 without a BOM; a final newline; trailing whitespace trimmed, except in
  Markdown, where two trailing spaces are a line break.
- `.gitattributes` sets `* text=auto`: Git stores LF and checks out the platform's endings, whatever
  anyone's `core.autocrlf` says. `.editorconfig` deliberately sets no `end_of_line`.
- Pinned exceptions: `*.sh` is always LF (CRLF breaks the shebang); `*.cmd` and `*.bat` are always CRLF.
- Brace placement, indentation and spacing follow the .NET defaults (braces on their own line), written
  out in `.editorconfig` so `dotnet format` applies them the same way everywhere.

**Why.** Line endings in a commit should not depend on machine configuration nobody can review; one
contributor with a different setting otherwise turns the next diff of a file into the whole file.

### 3. One type per file

`[review]`

The file is named for the type it contains, without generic arity (`Transition<TState>` →
`Transition.cs`). Nested types that belong to the enclosing type are exempt.

### 4. Folders by purpose, with matching namespaces

`[review]` for the choice of folder · `[warning]` · IDE0161, IDE0130

```csharp
namespace RxStateMachine.Configuration;
```

Namespaces are file-scoped and match the folder. The library's root holds the machine itself: `StateMachine`, and
`StateMachineError`, which only the machine uses. Every other type goes in a folder:

| Folder           | Holds                                                                                 | Visibility |
| ---------------- | ------------------------------------------------------------------------------------- | ---------- |
| `Collections/`   | General-purpose collections, which know nothing about states or triggers              | Internal   |
| `Configuration/` | Configuring a state, and how its guards, actions and registrations are stored          | Mixed      |
| `Definitions/`   | What `GetDefinition` returns                                                          | Public     |
| `Streams/`       | The observables behind the machine's streams, and their subscriptions                 | Internal   |
| `Transitions/`   | What firing a trigger returns                                                         | Public     |
| `Triggers/`      | Triggers with a payload, triggers from a connected source, and what a query returns    | Mixed      |

- A type is placed by what it does, not by its name: `TriggerRegistration` stores configuration, so it is in
  `Configuration/`, and `TriggerEvaluationStream` is in `Streams/`.
- Folders are one level deep.
- A new folder for public types is agreed first, because its namespace becomes part of the public API.

**Why.** Most names here start with `State`, `Transition` or `Trigger`, so grouping by name would put unrelated types
together. A folder that says what its types are for shows a reader where to look.

## Types

### 5. `sealed` by default

`[review]`

A type is `sealed` unless inheritance is a designed and documented extension point. An unsealed public
class promises that overriding it is supported, a promise nobody wrote or tested; unsealing later is a
non-breaking one-word change, while sealing later is breaking.

### 6. `internal` by default

`[review]` · `[warning]` IDE0040 for explicit modifiers

Start at `internal` and promote to `public` only when a consumer genuinely needs the type or member.
Accessibility modifiers are always written out. In a library every public member is a commitment that
survives until the next major version. Tests are not a reason to promote: they reach internals through
`InternalsVisibleTo` ([testing.md](testing.md) rule 16).

### 7. No primary constructors on classes and structs

`[review]`

Classes and structs use explicit constructors. Two forms are allowed: positional records, and a type that
only passes arguments to its base (`internal sealed class Example() : Base(50)`).

**Why.** A primary constructor's parameters stay mutable and in scope for every member, so any method can
capture or reassign one, and there is no natural place for argument guards. Nothing flags a hand-written
primary constructor; `csharp_style_prefer_primary_constructors = false` only stops the IDE suggesting one.

### 8. Visible state through properties, never fields

`[error]` · CA1051

Public and protected state is a get-only property, never a field. Private and internal fields stay
fields. A field cannot appear in an interface, cannot later gain validation, and changing it to a
property is a binary breaking change.

### 9. `const` only for values that never change

`[review]`

`const` is compiled into every consuming assembly, so changing a public `const` leaves consumers using
the old value until they recompile. Anything that could ever change is `static readonly`.

## Nullability

### 10. Nullable reference types; no `!`

`[error]` CS8600–CS8655 · `[review]` for `!`

`<Nullable>enable</Nullable>` everywhere, and nullable warnings fail the build. Never use the
null-forgiving operator `!` to silence the compiler: restructure so the compiler can prove it, or guard
and handle the null.

### 11. `required`, never `= null!`

`[review]`

A non-nullable member that no constructor assigns is `required`, so omitting it is a compile error at the
construction site. `= string.Empty` (or another default) only where empty is a genuinely valid value.
`= null!` moves the failure to runtime and hides where the null came from.

### 12. Nullability attributes and `notnull`

`[review]`

- Annotate what a signature cannot say on its own: `[NotNullWhen(true)]` on a `Try…` method's `out`
  parameter, `[NotNullWhen(false)]` on an "is it missing" check, `[NotNullIfNotNull(nameof(x))]` on a
  pass-through, and `[DoesNotReturn]` on a method that always throws. Use `nameof`, never a string.
- An attribute is a claim the compiler trusts; the reviewer checks it against the method body.
- Public generic type parameters for which null makes no sense (state, trigger) carry the `notnull`
  constraint.

## Language and expressions

### 13. `var` by default

`[warning]` · IDE0007

Use `var`. Write the type only where it changes what the code means:

1. A bare numeric literal whose type matters: `decimal total = 0;` (or use a suffix: `var rate = 1m;`).
2. The variable must be an interface or base type rather than the concrete type on the right.
3. A nullable-oblivious context (an unannotated dependency), where the compiler cannot warn.

Anonymous types are always `var`. **Why.** "Is the type apparent?" is a judgement made fresh on every
line and argued about in review; "`var` unless one of three cases" is applied the same way by everyone.

### 14. Braces always

`[warning]` · IDE0011

Every `if`, `else`, `for`, `foreach`, `while` and `using` body has braces, even a single statement.

### 15. Expression bodies for properties, not methods

`[warning]` · IDE0021–IDE0027, IDE0053, IDE0061

| Member                          | Expression-bodied |
| ------------------------------- | ----------------- |
| Properties, indexers, accessors | Yes               |
| Lambdas                         | Yes               |
| Methods, constructors           | No                |
| Operators, local functions      | No                |

A property is a value; a method is behaviour, and behaviour grows a guard or a branch.

### 16. Pattern matching

`[warning]` · IDE0019, IDE0020, IDE0038, IDE0041, IDE0066, IDE0078, IDE0083

`is` / `is not` / `is null` and switch expressions, rather than cast-and-check, `as` plus a null check,
`ReferenceEquals` or `== null`.

`[review]` A check through `?.` is a property pattern, never a comparison of the `bool?` it produces:

```csharp
if (existing is { HasUnguardedRegistration: true })   // not: existing?.HasUnguardedRegistration == true
if (existing is { Fallback: not null })               // not: existing?.Fallback is not null
```

The pattern handles the `null` case itself, so the condition reads as what it tests.

### 17. No nested ternaries

`[review]`

One `?:` is fine. With more than two outcomes, use a switch expression, on a tuple when the conditions
test different values:

```csharp
var outcome = (isReentry, guardPassed) switch
{
    (true, _) => TransitionOutcome.Reentered,
    (_, true) => TransitionOutcome.Transitioned,
    _ => TransitionOutcome.Blocked,
};
```

Do not accept the IDE's offer to turn an `if` / `else if` chain into a conditional expression.

### 18. A switch over an enum has no discard arm

`[error]` · CS8509

Without `_`, an enum member that no arm handles is a build error; with `_`, a new member silently takes
the fallback. `CS8524` (an unnamed numeric value is not handled) is turned off for this reason.

### 19. Small language preferences

| Rule                                                                              | Enforcement                |
| --------------------------------------------------------------------------------- | -------------------------- |
| Language keywords over BCL names: `int`, not `Int32`                              | `[warning]` IDE0049        |
| No `this.` qualification                                                          | `[warning]` IDE0003        |
| `using` directives outside the namespace                                          | `[warning]` IDE0065        |
| Parentheses wherever precedence isn't obvious                                     | `[warning]` IDE0047, IDE0048 |
| A field that is never reassigned is `readonly`                                    | `[warning]` IDE0044        |
| No unused `using` directives                                                      | `[error]` IDE0005          |
| No unused parameters; one forced by a delegate shape is named `_`                 | `[error]` IDE0060          |
| A delegate is called with `.Invoke(...)`, never as if it were a method, so a call into a callback is visible at the call site | `[review]` |

### 20. No data objects built inside a call argument

`[review]`

Assign a data-carrying object (options, a snapshot, a parameter object) to a named variable first, then
pass it. A single-argument conversion such as `new Uri(text)` is exempt. The variable gives the object a
name in the debugger and keeps the call readable.

### 21. Extension blocks first

`[review]`

New extension members go in a C# 14 `extension` block, so a computed value can be an extension property
rather than a method named like one. A classic `this`-parameter method is acceptable, but each class uses
one form; converting a class is its own change. The class is named `<ExtendedType>Extensions`, for the
type it extends. Inside a block the other rules still apply: block bodies for methods, one block per
receiver, and the receiver is named as the `this` parameter would have been. Every consumer of a
`net10.0` package compiles with C# 14 by default, so extension properties are usable by all of them
([ADR-0001](../adr/ADR-0001-the-library-targets-net10-and-above.md)).

## Layout

### 22. 140-character lines and parameter wrapping

`[review]`

Lines stay within 140 characters. Parameters start on the method's line and wrap only past 140, after a
comma, with several parameters per continuation line: never one per line, and never at the opening
parenthesis.

```csharp
public IStateConfiguration<TState, TTrigger> PermitIf(TTrigger trigger, TState destination, Func<bool> guard,
    string guardDescription)
```

A configuration chain with more than one registration puts `Configure(state)` on its own line and each
registration on its own line below it, indented once. A single registration that fits stays on one line.

```csharp
machine.Configure(LightState.Off)
    .Permit(LightTrigger.SwitchOn, LightState.On)
    .Permit(LightTrigger.Break, LightState.Broken);

machine.Configure(LightState.On).Permit(LightTrigger.SwitchOff, LightState.Off);
```

### 23. Boolean operators at the end of the line

`[review]` · `dotnet_style_operator_placement_when_wrapping = end_of_line`

```csharp
if (state.IsActive &&
    trigger.IsPermitted &&
    !machine.IsDisposed)
```

The trailing operator says the condition continues before you reach the next line.

### 24. Member order

`[review]`

1. Nested types
2. Constants
3. `static readonly` fields
4. `readonly` dependency fields
5. Other fields
6. Properties
7. Constructors
8. Methods: public, then protected, internal, private

Within a group, related members stay adjacent rather than alphabetical.

### 25. Constructor shape

`[review]`

Chain overloads to one main constructor instead of repeating assignments; repeated assignment lists
drift. Backing fields are declared in the order of the constructor's parameters.

## Naming

### 26. Identifier casing

`[error]` · IDE1006

| Element                                              | Convention                           |
| ---------------------------------------------------- | ------------------------------------ |
| Types, methods, properties, events                   | PascalCase                           |
| Interfaces                                           | PascalCase with an `I` prefix        |
| Type parameters                                      | PascalCase with a `T` prefix         |
| Private and internal instance fields                 | `_camelCase`                         |
| `const` and `static` fields, at any accessibility    | PascalCase (no `s_` prefix)          |
| Parameters and locals                                | camelCase                            |
| Local constants                                      | PascalCase                           |

Instance state is `_camelCase`; anything shared at type level reads like a named value, as the BCL's
`TimeSpan.Zero` does.

### 27. No cryptic abbreviations

`[review]`

Spell words out, lambda parameters included: `transition => transition.Destination`, not
`x => x.Destination`. Use `item` when an element has no better name. Accepted short forms: `config`,
`info`, `max` / `min`, `id`, `kvp` (a `KeyValuePair<,>` in LINQ or `foreach`), `cts` (a
`CancellationTokenSource`), and `i` as a single `for` counter. Anything else is the reviewer's call;
when in doubt, use the full word. Name nested loop counters for what they index.

### 28. Acronyms and abbreviations

`[review]`

A two-letter acronym is uppercase (`IO`, `UI`), and lowercase when it starts a camelCase name (`ioStream`).
An acronym of three or more letters is PascalCase (`Json`, `Http`, `Xml`). An abbreviation of one word is
cased as a word (`Id`, `Db`). Test: expand it and count the words.

The count only decides two-letter forms: two words make an acronym, one word an abbreviation. Three
letters or more are PascalCase either way.

| Short form | Expands to                  | Words | Cased as           | In a name                     |
| ---------- | --------------------------- | ----- | ------------------ | ----------------------------- |
| `IO`       | Input/Output                | 2     | two-letter acronym | `IOException`, `ioStream`     |
| `UI`       | User Interface              | 2     | two-letter acronym | `UIElement`, `uiThread`       |
| `OS`       | Operating System            | 2     | two-letter acronym | `OSVersion`, `osName`         |
| `Id`       | Identifier                  | 1     | a word             | `ManagedThreadId`, `id`       |
| `Db`       | Database                    | 1     | a word             | `DbConnection`, `dbCommand`   |
| `Json`     | JavaScript Object Notation  | 3     | PascalCase         | `JsonSerializer`, `jsonText`  |
| `Http`     | Hypertext Transfer Protocol | 3     | PascalCase         | `HttpClient`, `httpClient`    |

So never `ID`, `DB`, `Ui` or `JSON`.

A product or brand name keeps its own spelling and is not counted: `Rx`, as in `RxStateMachine` and
Rx.NET, stays `Rx` although it stands for two words.

### 29. The name says what happens when it is not found

`[review]`

| Name                    | Returns              | Not found means                    |
| ----------------------- | -------------------- | ---------------------------------- |
| `GetX`                  | `X`                  | Exceptional: throws                |
| `FindXOrDefault`        | `X?`                 | Normal: returns `null`             |
| `TryGetX`               | `bool` + `out X?`    | Normal: `false`, with `[NotNullWhen(true)]` on the `out` |

A `Get…` method never returns `null`.

## API shapes

### 30. Returning collections

`[review]`

- Return `IReadOnlyList<T>` for a materialised result (`IReadOnlyCollection<T>` when indexing is not
  needed). Never `List<T>`, an array, `ICollection<T>` or `IList<T>`; `IEnumerable<T>` only when lazy
  evaluation is the contract.
- A collection-returning member returns an empty collection (`return [];`), never `null`, and its return
  type is not nullable.

## Async, threading and time

### 31. Async naming and cancellation

`[review]` · `[error]` CA2016

- Every method returning `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>` ends in `Async`. Test methods
  are exempt.
- `CancellationToken` is the last parameter (optional in the public API), unless a language constraint
  requires otherwise, and it is passed through every call that accepts one. Never pass
  `CancellationToken.None` to quiet a warning.
- A method names the parameter `cancellationToken`. A lambda names it `token`, so that it cannot be
  confused with the one its method received: `OnEntryAsync(async token => await SaveAsync(token))`. This
  includes examples in documentation.
- A `CancellationTokenSource` is named `cts`.

### 32. No blocking, no `async void`, no `Task.Run` wrapping

`[review]`

- No `.Result`, `.Wait()` or `.GetAwaiter().GetResult()`: blocking on async work deadlocks UI hosts and
  starves the thread pool.
- No `async void`: its exceptions cannot be caught by the caller.
- No `Task.Run` around synchronous work: return `Task.FromResult` or stay synchronous.
- A method containing `using`, `try`/`catch`/`finally` or a lock awaits its call rather than returning the
  task, or the resource is released before the work finishes.

### 33. `ConfigureAwait(false)` in library code

`[error]` · CA2007

Every `await` in library code uses `.ConfigureAwait(false)`, so a consumer's synchronization context (a
UI thread, for example) is never captured and a caller that blocks cannot deadlock it. Tests, samples and
benchmarks are exempt; their projects turn CA2007 off.

### 34. Lock fields are `System.Threading.Lock`

`[warning]` · IDE0330

```csharp
private readonly Lock _gate = new();
```

`lock (_gate)` is written as usual and compiles to `Lock.EnterScope()`. Available on every target
([ADR-0001](../adr/ADR-0001-the-library-targets-net10-and-above.md)).

### 35. Time comes from the scheduler

`[review]`

Every timestamp and timer comes from the injected `IScheduler` (`scheduler.Now`, scheduled work), so a
`TestScheduler` controls all time in tests with no second clock. Library code never calls `DateTime.Now`,
`DateTime.UtcNow` or `DateTimeOffset.UtcNow`.

## Exceptions

### 36. Argument guards

`[error]` CA1510–CA1513 · `[review]` for placement

- Validate arguments at public and internal entry points, first, before any work. Private methods trust
  their callers.
- Use the BCL throw helpers: `ArgumentNullException.ThrowIfNull`,
  `ArgumentException.ThrowIfNullOrEmpty`, `ArgumentOutOfRangeException.ThrowIfNegative` and their
  siblings, `ObjectDisposedException.ThrowIf`. No guard library and no hand-written helper.
- Prefer an early return to a nested `if`.

### 37. Throwing

`[review]`

- Throw the most specific applicable type; prefer BCL exceptions, and add a custom exception only when a
  caller needs to catch that one specifically.
- `ArgumentException` (or a subclass such as `ArgumentNullException`) when an argument is wrong in
  itself; `InvalidOperationException` when the call is valid on its own but conflicts with the object's
  current state or with earlier calls, such as a duplicate registration.
- Never throw `Exception`, `SystemException` or `ApplicationException`.
- The message says what went wrong, naming the state and trigger involved, and how to fix it.

### 38. Catching

`[error]` CA2200 for `throw ex;` · `[review]` for the rest

- Catch only what you can act on. Never catch and ignore; an empty `catch` that is truly safe says why in
  a comment.
- `throw;`, never `throw ex;`. When wrapping, pass the original as the inner exception.
- To rethrow outside the `catch` block (after cleanup, or on the caller's thread), capture the exception
  in the handler with `ExceptionDispatchInfo.Capture(exception)` and call `.Throw()` later, so the
  original stack trace is kept. An exception carried by a `Task` needs neither: `await` keeps the trace.
- Use an exception filter (`catch (X exception) when (…)`) rather than catching and rethrowing after a
  test.
- Do not catch `OperationCanceledException` to hide cancellation; let it propagate.

## Documentation

### 39. XML documentation

`[error]` CS1591 on the public surface · `[review]` for the rest

- Every public and protected type and member is documented; the build fails otherwise. Internal types and
  members also get a `<summary>`, by review. Private members are documented only where intent is not
  obvious. Each enum member gets a `<summary>`. Test projects are exempt.
- `<inheritdoc />` on explicit interface implementations and on members that fully implement or override
  a documented member; add `<remarks>` only when the override meaningfully diverges.
- `<summary>`: one or two sentences saying what, not how; never restate the member name. A `<param>` for
  every parameter; `<returns>` only when the return type does not already say what the value means.
- `<see cref="…" />` for types and members, `<see langword="…" />` for keywords, `<c>…</c>` for
  literals and snippets.
- A member that exposes an observable says whether the stream is hot or cold, whether it replays, and when
  it completes. A member that deliberately throws documents it with `<exception cref="…" />`.
- XML documentation stays short: what the member does, what it throws and any constraint on calling it. A longer
  explanation, a table of cases or a worked example goes in a Markdown page under `docs/explanation/`.
- Do not add documentation only to silence the analyzer on generated code; suppress with a reason instead.

**Why enforcement stops at public.** A compiler check can only ask whether a comment exists; demanding one
everywhere produces summaries that restate the signature. The build enforces the surface consumers depend
on, and review asks whether the rest says anything.

## Design and hygiene

### 40. Design principles

`[review]`

- Each type and method has one clear responsibility.
- Composition over inheritance; inheritance only where it is a designed extension point (rule 5).
- Immutable by default: state changes only where the design needs it to.
- The simplest design that meets the requirement. No abstraction, option or extension point for a
  hypothetical need, and no partial design for a later feature leaking into the public API early.
- Duplication is removed on the third occurrence: a second copy is tolerated, the third is extracted, so
  the abstraction is shaped by three real cases rather than guessed from two. The exception is logic
  that decides one behaviour of the engine (how guards are evaluated, for example): it exists in one
  place from the start, because two copies that drift apart make the library contradict itself. Tests
  follow the same rule ([testing.md](testing.md) rule 19).

**Why.** Every public type and option is a promise to consumers. A seam added for a need that never
arrives still has to be documented, tested and kept compatible.

### 41. Comments, dead code and `TODO`

`[review]`; the compiler already fails on unreachable code (`CS0162`)

- A comment explains why, not what the code already says.
- No commented-out code and no unused code is merged; git history keeps what was removed.
- No `TODO` in merged code. Deferred work is recorded where the work is planned (the Out of Scope or
  deferred list of the PRD in hand), and code never cites a PRD.

### 42. Trimming- and AOT-safe, no hidden state

`[error]` trimming and AOT analyzers (`IL2xxx`, `IL3xxx`) · `[review]` for the rest

The library project sets `IsAotCompatible`, which turns on the trimming and Native AOT analyzers.
Reflection and `dynamic` that cannot be analysed statically are reported and fail the build, so the
package works in trimmed and Native AOT applications. In addition, in library code:

- no static mutable state;
- no dynamic code loading (assembly loading, `Reflection.Emit`, runtime compilation);
- no deserialization of untrusted input.

**Why.** Static state couples every machine in a process and makes tests interfere with each other;
the rest would break consumers who trim or compile ahead of time, or open a route for untrusted data.
