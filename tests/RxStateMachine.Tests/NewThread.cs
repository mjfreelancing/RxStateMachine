using System.Runtime.CompilerServices;

namespace RxStateMachine.Tests;

// Awaiting this always resumes on a thread that has run nothing else. An ordinary await may resume on the same thread.
internal sealed class NewThread : INotifyCompletion
{
    public bool IsCompleted => false;

    public NewThread GetAwaiter()
    {
        return this;
    }

    public void GetResult()
    {
    }

    public void OnCompleted(Action continuation)
    {
        new Thread(continuation.Invoke).Start();
    }
}
