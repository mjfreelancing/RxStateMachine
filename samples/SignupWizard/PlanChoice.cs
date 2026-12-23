namespace SignupWizard;

// The data the ChoosePlan trigger carries (its payload): the plan, and whether the terms are accepted.
internal sealed record PlanChoice(string Plan, bool AcceptsTerms);
