---
name: document-csharp
description: Add or update XML documentation comments on a C# type and its public API in the RxStateMachine library.
argument-hint: "[file or type]"
---

# Document C#

Document the target type and its public API surface, following the XML documentation rules in
`.github/instructions/csharp.instructions.md`.

- Update the type `<summary>` and public member docs (`<summary>`, `<param>`, `<typeparam>`, `<returns>` where needed, `<exception>` for what a member can throw).
- Prefer interface-first docs: use `<inheritdoc/>` on implementations when the interface docs are authoritative.
- For anything that exposes or accepts an observable, state the stream semantics a consumer relies on: hot or cold, whether it replays, which thread or scheduler delivers notifications, and when it completes.
- For anything consumer code supplies (guards, actions, callbacks), state when it is invoked and what happens if it throws.
- No XML comments on private members; use regular code comments for internal notes.
- Use `<see cref="..."/>` for resolvable symbols, `<c>...</c>` for literals or snippets, `<see langword="..."/>` for keywords.
- Keep wording concise and implementation-safe, and use the terms defined in the PRDs' Terms sections consistently.
- If intent is ambiguous, ask focused questions before writing speculative docs.
