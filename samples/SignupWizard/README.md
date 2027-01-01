# SignupWizard

Walks a user through a signup in three steps: account, profile and plan. An invalid email address is rejected
first.

## Why it exists

A form with several steps is a common use of a state machine: the machine makes sure that no step is skipped and
that nobody moves on with invalid data. It demonstrates:

- a different payload for each trigger, which guards and actions receive typed;
- guards that check the data between steps;
- transition actions that keep the data on the way to the next step;
- entry actions that run only when a state is entered through a particular trigger.

## What to look for

It prints:

```text
Blocked: the email address must contain @
Account created for ada@example.com.
Choose a plan, Ada.
Ada <ada@example.com> signed up for Pro, moving from Plan.
The wizard is at Confirmed.
```

- **Line 1:** the address has no `@`, so the guard fails and the wizard stays at `Account`. The next line is the valid
  attempt at the same step.
- **Lines 2 and 3** are entry actions that receive the data just submitted, so they can use it directly.
- **Line 4** also uses the name and the address, which came with earlier triggers. The machine does not keep a payload;
  transition actions stored them on the way. `Plan`, the step it came from, is read from the transition.
- **Line 5:** `Confirmed` accepts no triggers, so the wizard ends there.

## Run it

From the repository root:

```
dotnet run --project samples/SignupWizard
```

## Read more

- [How transitions work](../../docs/explanation/transitions.md)
- [All samples](../README.md)
