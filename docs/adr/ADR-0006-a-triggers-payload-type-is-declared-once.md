---
id: ADR-0006
title: A trigger's payload type is declared once
status: accepted
date: 2026-12-17
area: api
related-prds: [PRD-0002]
---

# ADR-0006: A trigger's payload type is declared once

**Summary:** In the context of triggers that carry data to guards and actions, facing a choice between
declaring each trigger's payload type and supplying it ad hoc at each call, we decided that a trigger's
payload type is declared once per machine, returning a typed descriptor that firing and payload-aware
registrations use, with exactly one payload value per trigger, to give every guard and action its
payload typed without casting, accepting an extra declaration line per payload-carrying trigger.

## Context and Problem Statement

A payment trigger carries a receipt; a seek trigger carries a position. Guards and actions need that
value with its real type, and a mismatch between what is fired and what is expected must be caught.
Later features carry payloads too: observable trigger input feeds them from a stream, async firing needs
the same overloads, and persisted queued triggers carry them. Each is shaped by how a payload is
described. See [PRD-0002](../prd/PRD-0002-core-transitions.md), group E.

## Considered Options

1. Declare the payload type once per trigger, returning a typed descriptor; one value per trigger.
2. No declaration: generic overloads such as `Fire<TPayload>(trigger, payload)`.
3. A wrapper value pairing trigger and payload, built for each firing.
4. As option 1, but with up to three typed payload values per trigger.
5. As option 1, but a payload's nullability follows its declared type, so a nullable payload type accepts `null`.

## Decision Outcome

Chosen option: 1, because the payload type is fixed in one place, so every guard and action that uses
the descriptor gets the payload typed, and a mismatch is caught at the call that fires. One value keeps
one overload per method; several values are a record or a tuple. A payload is never `null` (option 5
rejected): at run time `string` and `string?` are the same type, so a declared nullability could be
enforced only for value types, and the rule would differ by kind of type.

The rules this imposes:

- A trigger's payload type is declared once per machine; declaring it again with a different type is a configuration error.
- Firing a declared trigger requires its payload, through the descriptor; firing it without one, or an undeclared trigger with one, throws before any guard runs.
- Registrations that do not use the payload may name the trigger by its plain value.
- A trigger carries exactly one payload value, which is never `null`: the payload type is `notnull`, and a `null` payload throws `ArgumentNullException`.
- Later features that carry payloads (observable input, async firing, persistence) take the typed descriptor rather than introducing another payload model.

### Consequences

- Good, because guards and actions receive the payload typed, and mismatches fail early with a clear message.
- Good, because later features have one payload model to build on.
- Bad, because each payload-carrying trigger needs a declaration before it can be fired.
- Bad, because multiple values need a record or tuple.

### Confirmation

- Test: the tests proving a guard and an action receive the typed payload, and a mismatched firing throws before any guard runs.
- Review: a second way to attach a payload to a trigger needs a new ADR.
