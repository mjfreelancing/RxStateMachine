using RxStateMachine.Transitions;

namespace RxStateMachine.Configuration;

public sealed partial class StateConfiguration<TState, TTrigger>
{
    /// <summary>
    /// Runs this state's exit actions in registration order, each finished before the next starts. An exception propagates
    /// and skips the rest.
    /// </summary>
    /// <param name="transition">The transition in progress.</param>
    internal async ValueTask RunExitActionsAsync(Transition<TState, TTrigger> transition)
    {
        foreach (var exitAction in _exitActions)
        {
            await exitAction.RunAsync(transition).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Runs this state's entry actions, then its entry actions for the transition's trigger, each in registration
    /// order and finished before the next starts. An exception propagates and skips the rest.
    /// </summary>
    /// <param name="transition">The transition in progress.</param>
    internal async ValueTask RunEntryActionsAsync(Transition<TState, TTrigger> transition)
    {
        foreach (var entryAction in _entryActions)
        {
            await entryAction.RunAsync(transition).ConfigureAwait(false);
        }

        if (_entryActionsByTrigger.TryGetValue(transition.Trigger, out var entryActionsForTrigger))
        {
            foreach (var entryAction in entryActionsForTrigger)
            {
                await entryAction.RunAsync(transition).ConfigureAwait(false);
            }
        }
    }
}
