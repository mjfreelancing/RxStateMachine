namespace SignupWizard;

// The steps of the wizard, each a state. The machine is always on exactly one of them.
internal enum SignupStep
{
    Account,
    Profile,
    Plan,
    Confirmed
}
