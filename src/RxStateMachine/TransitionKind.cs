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
    Transitioned
}
