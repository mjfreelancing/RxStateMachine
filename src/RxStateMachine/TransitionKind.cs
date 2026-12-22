namespace RxStateMachine;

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
    /// The current state has registrations for the trigger, none of their guards passed and there is no
    /// fallback. Nothing ran and the state is unchanged; <see cref="Transition{TState, TTrigger}.FailedGuards" />
    /// lists every guard that did not pass. A blocked trigger is an expected outcome, so it is returned, not
    /// thrown.
    /// </summary>
    Blocked
}
