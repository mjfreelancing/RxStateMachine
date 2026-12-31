---
id: ADR-0004
title: A blocked trigger is a result; an unhandled trigger and a fault throw
status: accepted
date: 2026-12-17
area: core
related-prds: [PRD-0002]
---

# ADR-0004: A blocked trigger is a result; an unhandled trigger and a fault throw

**Summary:** In the context of reporting what happened when a trigger is fired, facing three different
situations (no guard permitted the trigger, no registration exists for it, consumer code threw), we
decided that a blocked trigger is an ordinary result the caller inspects, while an unhandled trigger and
a fault are failures that throw, with the consumer's own exception passed through unwrapped, to keep
expected outcomes out of exception handling and keep consumer errors intact, accepting that a caller
must check the result to notice a blocked trigger.

## Context and Problem Statement

A guard returning `false` is a business rule doing its job; a trigger with no registration usually
means the consumer's code or configuration is wrong; a guard or action that throws is the consumer's own
error. The error-policy feature will add an `Observe` setting that publishes failures instead of
throwing, and triggers arriving from an observable have no caller to throw to; both need the line between
outcome and failure to be fixed first. The observable surface will report blocked triggers on a
guard-result stream, not an errors stream. See [PRD-0002](../prd/PRD-0002-core-transitions.md), groups
F and G.

## Considered Options

1. Blocked is returned; unhandled and faults throw; consumer exceptions are not wrapped.
2. Blocked is thrown as well as unhandled.
3. As option 1, but consumer exceptions are wrapped in a library exception naming the state, trigger and the step that failed.

## Decision Outcome

Chosen option: 1, because a blocked trigger is an expected outcome and a caller can explain it from the
result (it lists the guards that failed), while unhandled triggers and faults are mistakes that should
not pass silently. Passing the consumer's exception through unchanged keeps its type and stack trace,
so the consumer's own `catch` blocks work.

The rules this imposes:

- A blocked trigger is returned with its own result kind, changes nothing, and lists the guards that failed.
- An unhandled trigger throws by default. Only an explicit error policy, added by a later feature, may turn it into a published error or an `Unhandled` result.
- An exception from a guard, an action or a dynamic-destination function reaches the caller unwrapped.
- A caller mistake (a payload of the wrong kind, a null argument) is an argument exception, not a machine outcome.

**Clarification, 2026-12-31:** these rules govern `Fire`, which has a caller to return a result or throw to. A
trigger that arrives from an observable has none, so its failure is published on `Errors`, or rethrown into the
source when nobody is subscribed
([ADR-0008](ADR-0008-observable-trigger-input-is-a-subscription-made-by-the-machine.md)). The decision is unchanged.

### Consequences

- Good, because expected outcomes cost no exception and read naturally in code.
- Good, because consumer exceptions keep their type and stack trace.
- Bad, because a caller who ignores the result will not notice a blocked trigger.
- Bad, because a fault's exception does not say which step of the transition threw; the stack trace does.

### Confirmation

- Test: the tests proving a blocked trigger returns without throwing, an unhandled trigger throws, and a guard's or action's exception propagates as the same instance.
- Review: wrapping consumer exceptions, or throwing on a blocked trigger, needs a new ADR.
