namespace RxStateMachine.Definitions;

/// <summary>
/// What a configured transition does to the machine's state.
/// </summary>
public enum TransitionDefinitionKind
{
    /// <summary>
    /// The machine moves to the destination. A dynamic transition is a move, although its function may return the
    /// current state.
    /// </summary>
    Move,

    /// <summary>
    /// The machine leaves the state and enters it again.
    /// </summary>
    Reentry,

    /// <summary>
    /// The trigger is handled without leaving the state.
    /// </summary>
    Internal
}
