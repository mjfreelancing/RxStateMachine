using RxStateMachine.Definitions;


namespace MachineReport;

// Turns the definition of any machine into lines of text. A definition holds data and no wording, so what it looks
// like is decided here: another report, or a diagram, would read the same definition.
internal static class DefinitionReport
{
    public static IEnumerable<string> CreateLines<TState, TTrigger>(StateMachineDefinition<TState, TTrigger> definition)
        where TState : notnull
        where TTrigger : notnull
    {
        yield return $"Starts in {definition.InitialState}.";

        foreach (var state in definition.States)
        {
            yield return "";
            yield return $"{state.State}";

            foreach (var entryAction in state.EntryActions)
            {
                // An action added with OnEntryFrom is limited to one trigger; one added with OnEntry has none here.
                var limit = entryAction.Triggers.Count == 0 ? "" : $" from {string.Join(", ", entryAction.Triggers)}";
                yield return $"  on entry{limit}: {entryAction.Description}";
            }

            foreach (var transition in state.Transitions)
            {
                yield return $"  {transition.Trigger} {DescribeDestination(transition)}";

                if (transition.Guard is not null)
                {
                    yield return $"    only if: {transition.Guard.Description}";
                }

                if (transition.IsFallback)
                {
                    yield return "    otherwise";
                }

                if (transition.Action is not null)
                {
                    yield return $"    action: {transition.Action.Description}";
                }
            }

            foreach (var exitAction in state.ExitActions)
            {
                yield return $"  on exit: {exitAction.Description}";
            }
        }

        yield return "";
        yield return "Triggers";

        foreach (var trigger in definition.Triggers)
        {
            yield return trigger.PayloadType is null ? $"  {trigger.Trigger}" : $"  {trigger.Trigger}, carrying {trigger.PayloadType.Name}";
        }
    }

    private static string DescribeDestination<TState, TTrigger>(TransitionDefinition<TState, TTrigger> transition)
        where TState : notnull
        where TTrigger : notnull
    {
        var destinations = string.Join(" or ", transition.Destinations);

        return (transition.Kind, transition.IsDynamic, transition.Destinations.Count) switch
        {
            (TransitionDefinitionKind.Internal, _, _) => $"is handled without leaving {destinations}",
            (TransitionDefinitionKind.Reentry, _, _) => $"leaves and re-enters {destinations}",
            (_, true, 0) => "-> chosen when it is fired",
            (_, true, _) => $"-> {destinations}, chosen when it is fired",
            (_, false, _) => $"-> {destinations}"
        };
    }
}
