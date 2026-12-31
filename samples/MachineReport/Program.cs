// Prints what a machine is configured to do: its states, where each trigger leads and under which condition, and what
// runs on the way. The report reads the machine's definition, so it cannot fall out of step with the configuration.
// No trigger is fired, and no guard or action runs.
using MachineReport;
using RxStateMachine;

// What the guards read and the actions change. Nothing here should change while the report is made.
var isComplete = false;
var isIncomeVerified = false;
var noteCount = 0;
var sent = new List<string>();
string? reviewer = null;

using var loan = new StateMachine<LoanState, LoanTrigger>(LoanState.Draft);

// Assess carries the applicant's credit score.
var assess = loan.SetTriggerPayload<int>(LoanTrigger.Assess);

loan.Configure(LoanState.Draft)
    .PermitIf(LoanTrigger.Submit, LoanState.Submitted, () => isComplete, guardDescription: "every question must be answered");

loan.Configure(LoanState.Submitted)
    // An action is code, which the machine cannot explain. A description says what it is for.
    .OnEntry(() => sent.Add("receipt"), actionDescription: "send the applicant a receipt")
    // Without a description, the report shows the action's source text.
    .InternalTransition(LoanTrigger.AddNote, () => noteCount++)
    // Where this leads is decided by a function, which the machine cannot look inside. The list says what it can return,
    // and the machine throws if it ever returns anything else.
    .PermitDynamic(assess, ChooseOutcome, possibleDestinations: [LoanState.Approved, LoanState.InReview, LoanState.Declined]);

loan.Configure(LoanState.InReview)
    .OnEntryFrom(assess, _ => reviewer = "Ada", actionDescription: "assign a reviewer")
    .PermitIf(LoanTrigger.Decide, LoanState.Approved, () => isIncomeVerified, guardDescription: "the income must be verified")
    .PermitOtherwise(LoanTrigger.Decide, LoanState.Declined, () => sent.Add("reasons"),
        actionDescription: "send the applicant the reasons")
    .OnExit(() => reviewer = null, actionDescription: "release the reviewer");

var definition = loan.GetDefinition();

foreach (var line in DefinitionReport.CreateLines(definition))
{
    Console.WriteLine(line);
}

// The exit code tells the build whether the sample worked: 0 when every state is in the definition, in the order the
// configuration first names it, and nothing ran to produce it.
var states = definition.States.Select(state => state.State);
LoanState[] expected = [LoanState.Draft, LoanState.Submitted, LoanState.Approved, LoanState.InReview, LoanState.Declined];

return states.SequenceEqual(expected) && noteCount == 0 && sent.Count == 0 && reviewer is null ? 0 : 1;

static LoanState ChooseOutcome(int score)
{
    return score switch
    {
        >= 700 => LoanState.Approved,
        >= 500 => LoanState.InReview,
        _ => LoanState.Declined
    };
}
