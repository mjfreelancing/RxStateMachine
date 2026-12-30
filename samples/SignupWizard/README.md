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

The invalid address is `Blocked` and the wizard stays where it is, so the next line is the valid attempt. The
summary at the end uses the name and address that earlier transitions kept.

## Run it

From the repository root:

```
dotnet run --project samples/SignupWizard
```

## Read more

- [How transitions work](../../docs/explanation/transitions.md)
- [All samples](../README.md)
