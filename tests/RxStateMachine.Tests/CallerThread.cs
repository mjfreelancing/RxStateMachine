namespace RxStateMachine.Tests;

// Where a call is made from while a firing waits.
public enum CallerThread
{
    TheOneThatStartedTheFiring,
    Another
}
