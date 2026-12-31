# WizardButtons

A wizard has three buttons: Back, Next and Submit. Each is enabled only while pressing it would do something, and
the machine decides when that is.

## Why it exists

A user interface has to know what is allowed before the user presses anything. The machine already holds those
rules, so the buttons ask it instead of repeating them. It demonstrates:

- `TriggerEvaluations`, which delivers what the machine would do with each trigger, once on subscribing and again
  whenever a trigger changes it;
- a button whose trigger the current step does not handle, which is missing from that list;
- `EvaluateTrigger` with a payload, which checks what the user has typed without pressing Next, and gives the reason
  when it is refused;
- an internal transition, for the tick box, which changes what is allowed without leaving the step.

## What to look for

It prints one line each time the buttons are drawn, and once the reason that Next is off:

```text
Details   Back: off  Next: off  Submit: off
          Next is disabled because a name must be given.
Details   Back: off  Next: on   Submit: off
Review    Back: on   Next: off  Submit: off
Details   Back: off  Next: on   Submit: off
Review    Back: on   Next: off  Submit: off
Review    Back: on   Next: off  Submit: on
Submitted Back: off  Next: off  Submit: off
```

- **Line 1:** Back and Submit are off because Details does not handle them. Next is off because no name was typed.
- **Line 3:** Next turned on when a name was typed. Typing fires no trigger, so no new list arrived: the form asked
  about Next itself.
- **Line 5:** after going back, Next is on at once, because the name is still there.
- **Lines 6 and 7:** the wizard stays on Review, and accepting the terms turns Submit on.
- **Last line:** Submitted handles no trigger, so the list is empty and every button is off.

## Run it

From the repository root:

```
dotnet run --project samples/WizardButtons
```

## Read more

- [Watching what is allowed](../../docs/explanation/introspection.md#watching-what-is-allowed), for when the list arrives and
  when it is out of date
- [SignupWizard](../SignupWizard/README.md), for a wizard whose steps carry data
- [Observing a machine](../../docs/explanation/observable-surface.md)
- [All samples](../README.md)
