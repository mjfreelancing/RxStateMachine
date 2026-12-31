# MachineReport

Prints what a loan application's machine is configured to do: its states, where each trigger leads and under which
condition, and what runs on the way.

## Why it exists

A machine's configuration is spread over many calls, and a written description of it goes out of date. This one is read
from the machine. It demonstrates:

- `GetDefinition`, a read-only snapshot of the configuration, which fires nothing and runs no guard or action;
- guard and action descriptions, and what is shown for an action without one;
- the possible destinations of a dynamic permit, which the machine cannot work out for itself;
- a report that works for any machine, because the definition holds data and leaves the wording to the reader.

## What to look for

It prints:

```text
Starts in Draft.

Draft
  Submit -> Submitted
    only if: every question must be answered

Submitted
  on entry: send the applicant a receipt
  AddNote is handled without leaving Submitted
    action: () => noteCount++
  Assess -> Approved or InReview or Declined, chosen when it is fired

Approved

InReview
  on entry from Assess: assign a reviewer
  Decide -> Approved
    only if: the income must be verified
  Decide -> Declined
    otherwise
    action: send the applicant the reasons
  on exit: release the reviewer

Declined

Triggers
  Assess, carrying Int32
  Submit
  AddNote
  Decide
```

- **`() => noteCount++`:** this action has no description, so its source text is shown. The exit action of `InReview`
  would read `() => reviewer = null` without its description.
- **Approved and Declined:** nothing is configured for them. They are listed because other states lead to them.
- **Assess:** a function chooses where it leads. The three states are there only because the configuration lists them.
- **Order:** states and triggers are in the order the configuration first names them. Assess comes first because its payload
  type is declared before any state is configured.
- **Decide:** its fallback is last, because the machine tries it last.

## Run it

From the repository root:

```
dotnet run --project samples/MachineReport
```

## Read more

- [What a machine is configured to do](../../docs/explanation/introspection.md#what-a-machine-is-configured-to-do)
- [How transitions work](../../docs/explanation/transitions.md)
- [All samples](../README.md)
