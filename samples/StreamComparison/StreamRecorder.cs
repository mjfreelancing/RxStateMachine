using RxStateMachine;

namespace StreamComparison;

// Subscribes to every stream of a machine and remembers what each reported since it was last asked.
internal sealed class StreamRecorder : IDisposable
{
    private readonly List<string> _states = [];
    private readonly List<string> _transitioned = [];
    private readonly List<string> _transitionCompleted = [];
    private readonly List<string> _errors = [];
    private readonly IDisposable[] _subscriptions;

    public StreamRecorder(StateMachine<DocumentState, DocumentTrigger> document)
    {
        _subscriptions =
        [
            document.States.Subscribe(state => _states.Add(state.ToString())),
            document.Transitioned.Subscribe(transition => _transitioned.Add(transition.Kind.ToString())),
            document.TransitionCompleted.Subscribe(transition => _transitionCompleted.Add(transition.Kind.ToString())),
            document.Errors.Subscribe(error => _errors.Add(error.Trigger.ToString()))
        ];
    }

    public void Dispose()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }
    }

    // Returns what was reported since the last call, and starts again.
    public ReportRow TakeRow(string step, string returned)
    {
        return new ReportRow(step, returned, Take(_states), Take(_transitioned), Take(_transitionCompleted), Take(_errors));
    }

    private static string Take(List<string> reported)
    {
        var text = reported.Count == 0 ? "-" : string.Join(", ", reported);
        reported.Clear();

        return text;
    }
}
