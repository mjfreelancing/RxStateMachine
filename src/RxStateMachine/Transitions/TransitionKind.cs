namespace RxStateMachine.Transitions;

/// <summary>
/// What firing a trigger did.
/// </summary>
public enum TransitionKind
{
    /// <summary>
    /// The machine left its state and entered a different one: the source's exit actions, the transition
    /// action and the destination's entry actions ran.
    /// </summary>
    Transitioned,

    /// <summary>
    /// The machine left its state and entered it again: the state's exit actions and then its entry actions
    /// ran. The destination equals the source.
    /// </summary>
    Reentered,

    /// <summary>
    /// The machine handled the trigger without leaving its state: only the internal transition's action, if it
    /// has one, ran; no exit or entry action did. The destination equals the source.
    /// </summary>
    Internal,

    /// <summary>
    /// The current state has registrations for the trigger, none of their guards passed and there is no
    /// fallback. Nothing ran and the state is unchanged; <see cref="Transition{TState, TTrigger}.FailedGuards" />
    /// lists every guard that did not pass. A blocked trigger is an expected outcome, so it is returned, not
    /// thrown.
    /// </summary>
    Blocked,

    /// <summary>
    /// The trigger was fired from inside an action or a subscriber while another trigger was being processed, so it
    /// was queued to run after the current firing's last entry action, before the outermost fire returns. Nothing has run
    /// for it yet; the destination equals the source.
    /// </summary>
    Queued
}
