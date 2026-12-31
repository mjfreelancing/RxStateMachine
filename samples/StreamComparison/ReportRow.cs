namespace StreamComparison;

// One line of the table: a step, what Fire returned for it and what each stream reported, or "-" for nothing.
internal sealed record ReportRow(string Step, string Returned, string States, string Transitioned, string TransitionCompleted,
    string Blocked, string Permitted, string Errors);
