// A wizard with three buttons, each enabled only while pressing it would do something. The machine already knows
// that, so the buttons ask it instead of repeating its rules. No trigger is fired to find out.
using RxStateMachine;
using RxStateMachine.Triggers;
using WizardButtons;

var form = new DetailsForm("");
var isTermsAccepted = false;

using var wizard = new StateMachine<WizardStep, WizardTrigger>(WizardStep.Details);

// Next carries the form, so whether it is allowed depends on what the user has typed.
var next = wizard.SetTriggerPayload<DetailsForm>(WizardTrigger.Next);

wizard.Configure(WizardStep.Details)
    .PermitIf(next, WizardStep.Review, details => details.Name.Length > 0, guardDescription: "a name must be given");

wizard.Configure(WizardStep.Review)
    .Permit(WizardTrigger.Back, WizardStep.Details)
    .InternalTransition(WizardTrigger.AcceptTerms, () => isTermsAccepted = true)
    .PermitIf(WizardTrigger.Submit, WizardStep.Submitted, () => isTermsAccepted, guardDescription: "the terms must be accepted");

// The buttons, all disabled until the machine says otherwise. A user interface would hold real buttons here.
var buttons = new Dictionary<WizardTrigger, bool>
{
    [WizardTrigger.Back] = false,
    [WizardTrigger.Next] = false,
    [WizardTrigger.Submit] = false
};

// Every line drawn, only so that the program can check itself at the end.
var drawn = new List<string>();

// The list says what the machine would do with each trigger the current step handles. It arrives once now, and again
// after each trigger that changes it.
using var watching = wizard.TriggerEvaluations.Subscribe(evaluations =>
{
    foreach (var button in buttons.Keys)
    {
        // A trigger the step does not handle is not in the list, so its button has to be disabled too.
        var evaluation = evaluations.FirstOrDefault(item => item.Trigger == button);
        buttons[button] = evaluation is not null && IsEnabled(evaluation);
    }

    Draw();
});

// Next is still disabled, and the machine can say why. This asks about one trigger, with its payload.
var refusal = wizard.EvaluateTrigger(next, form);
Console.WriteLine($"          Next is disabled because {string.Join(", ", refusal.FailedGuards)}.");

// Typing fires no trigger, so no new list arrives. The form asks about Next itself, each time it changes.
Type("Ada");

// The buttons follow the machine from here on.
wizard.Fire(next, form);
wizard.Fire(WizardTrigger.Back);
wizard.Fire(next, form);
wizard.Fire(WizardTrigger.AcceptTerms);
wizard.Fire(WizardTrigger.Submit);

var expected = new[]
{
    "Details   Back: off  Next: off  Submit: off",
    "Details   Back: off  Next: on   Submit: off",
    "Review    Back: on   Next: off  Submit: off",
    "Details   Back: off  Next: on   Submit: off",
    "Review    Back: on   Next: off  Submit: off",
    "Review    Back: on   Next: off  Submit: on",
    "Submitted Back: off  Next: off  Submit: off"
};

// The exit code tells the build whether the sample worked: 0 when every line was as expected.
return drawn.SequenceEqual(expected) ? 0 : 1;

bool IsEnabled(TriggerEvaluation<WizardTrigger> evaluation)
{
    // The list is evaluated without payloads, so for Next it can only say that the form decides. Ask again with it.
    if (evaluation.Status is TriggerStatus.DependsOnPayload)
    {
        evaluation = wizard.EvaluateTrigger(next, form);
    }

    return evaluation.Status is TriggerStatus.Permitted;
}

void Type(string name)
{
    form = new DetailsForm(name);
    buttons[WizardTrigger.Next] = IsEnabled(wizard.EvaluateTrigger(next, form));
    Draw();
}

void Draw()
{
    var states = buttons.Select(button => $"{button.Key}: {(button.Value ? "on" : "off"),-3}");
    var line = $"{wizard.State,-9} {string.Join("  ", states)}".TrimEnd();
    drawn.Add(line);
    Console.WriteLine(line);
}
