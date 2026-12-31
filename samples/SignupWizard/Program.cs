// A three-step signup. Each step's trigger carries that step's data as its payload; a guard checks the data
// before the wizard moves on, a transition action keeps it, and an entry action for the trigger greets the
// user on the next step.
//
// Each step of the wizard is a state (a SignupStep), and submitting a step is a trigger (a SignupTrigger).
// The machine only moves forward when the current step accepts the trigger and its data is valid, so the
// wizard cannot skip a step or move on with bad data.
using RxStateMachine;
using SignupWizard;

// What the wizard has collected so far. The machine does not store data; the actions below fill these in.
var email = string.Empty;
var name = string.Empty;

// The wizard starts on the Account step.
var wizard = new StateMachine<SignupStep, SignupTrigger>(SignupStep.Account);

// Declare the data each trigger carries. Each returned value stands for "this trigger with this data"; it
// is used below to configure and fire the trigger, so guards and actions receive the data already typed.
var submitAccount = wizard.SetTriggerPayload<AccountDetails>(SignupTrigger.SubmitAccount);
var submitProfile = wizard.SetTriggerPayload<ProfileDetails>(SignupTrigger.SubmitProfile);
var choosePlan = wizard.SetTriggerPayload<PlanChoice>(SignupTrigger.ChoosePlan);

// On the Account step, submitting account details moves to Profile when the guard passes. The arguments
// are, in order: the trigger, the next step, the guard that checks the details, the transition action that
// runs while moving (here it keeps the email), and the text that describes the guard if it fails.
wizard.Configure(SignupStep.Account)
    .PermitIf(submitAccount, SignupStep.Profile, account => account.Email.Contains('@', StringComparison.Ordinal),
        account => email = account.Email, "the email address must contain @");

wizard.Configure(SignupStep.Profile)
    // An entry action for one trigger: it runs when Profile is entered through SubmitAccount, and receives
    // the account details that were submitted.
    .OnEntryFrom(submitAccount, account => Console.WriteLine($"Account created for {account.Email}."))
    // Submitting a profile with a name moves to Plan, keeping the name on the way.
    .PermitIf(submitProfile, SignupStep.Plan, profile => profile.Name.Length > 0, profile => name = profile.Name,
        "a name must be given");

wizard.Configure(SignupStep.Plan)
    // Greet the user by the name they just submitted.
    .OnEntryFrom(submitProfile, profile => Console.WriteLine($"Choose a plan, {profile.Name}."))
    // A plan can only be chosen once the terms are accepted. This permit keeps no data, so it has no action.
    .PermitIf(choosePlan, SignupStep.Confirmed, choice => choice.AcceptsTerms, "the terms must be accepted");

wizard.Configure(SignupStep.Confirmed)
    // This form of entry action receives the transition as well as the data: transition.Source is the step
    // the wizard came from. Confirmed accepts no triggers, so the wizard ends here.
    .OnEntryFrom(choosePlan, (choice, transition) =>
        Console.WriteLine($"{name} <{email}> signed up for {choice.Plan}, moving from {transition.Source}."));

// The configuration is finished; now walk through the wizard as a user would.

// An invalid email fails the guard. The trigger is blocked: the wizard stays on Account, no action runs,
// and the result lists the description of the guard that failed.
var invalidAccount = new AccountDetails("not-an-email");
var rejected = wizard.Fire(submitAccount, invalidAccount);
Console.WriteLine($"{rejected.Kind}: {string.Join(", ", rejected.FailedGuards)}");

// A valid email passes: the email is kept, the wizard moves to Profile, and Profile's entry action prints.
var accountDetails = new AccountDetails("ada@example.com");
wizard.Fire(submitAccount, accountDetails);

// The name is kept, and the wizard moves to Plan and greets the user by name.
var profileDetails = new ProfileDetails("Ada");
wizard.Fire(submitProfile, profileDetails);

// The terms are accepted, so the wizard moves to Confirmed and prints a summary of everything collected.
var planChoice = new PlanChoice("Pro", AcceptsTerms: true);
wizard.Fire(choosePlan, planChoice);
Console.WriteLine($"The wizard is at {wizard.State}.");
