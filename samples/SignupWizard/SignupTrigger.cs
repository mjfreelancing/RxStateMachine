namespace SignupWizard;

// What the user can do: submit a step. Firing one asks the current step whether to move on.
internal enum SignupTrigger
{
    SubmitAccount,
    SubmitProfile,
    ChoosePlan
}
