using System.Reactive.Linq;
using RxStateMachine.Transitions;
using Shouldly;

namespace RxStateMachine.Tests;

// The tests of the async members. A rule that FireAsync shares with Fire is a theory over both, beside the other tests of Fire.
public partial class StateMachineFixture
{
    public class FireAsync : StateMachineFixture
    {
        [Fact]
        public void Should_Throw_At_The_Call_When_The_Trigger_Is_Null()
        {
            var machine = new StateMachine<string, string>("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            Action fire = () => _ = machine.FireAsync(null, TestContext.Current.CancellationToken);
#pragma warning restore CS8625

            fire.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_At_The_Call_When_The_Descriptor_Is_Null()
        {
            var machine = new StateMachine<string, string>("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            Action fire = () => _ = machine.FireAsync<int>(null, 40, TestContext.Current.CancellationToken);
#pragma warning restore CS8625

            fire.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_At_The_Call_When_The_Payload_Is_Null()
        {
            var machine = new StateMachine<string, string>("off");
            var rename = machine.SetTriggerPayload<string>("rename");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            Action fire = () => _ = machine.FireAsync<string>(rename, null, TestContext.Current.CancellationToken);
#pragma warning restore CS8625

            fire.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("payload");
        }

        [Fact]
        public void Should_Throw_At_The_Call_And_Leave_Configuration_Open_When_The_Payload_Is_Missing()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            Action fire = () => _ = machine.FireAsync(LightTrigger.Dim, TestContext.Current.CancellationToken);

            fire.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' was fired without a payload, but its payload type on this machine is 'Int32'. " +
                "Fire it with the descriptor SetTriggerPayload<Int32>(Dim) returned. (Parameter 'trigger')");

            Should.NotThrow(() => machine.Configure(LightState.Off));
        }

        [Fact]
        public void Should_Throw_At_The_Call_And_Leave_Configuration_Open_When_The_Payload_Type_Differs()
        {
            var otherMachine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dimByName = otherMachine.SetTriggerPayload<string>(LightTrigger.Dim);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            Action fire = () => _ = machine.FireAsync(dimByName, "low", TestContext.Current.CancellationToken);

            fire.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' was fired with a payload of type 'String', but its payload type on this machine is 'Int32'. " +
                "Fire it with the descriptor SetTriggerPayload<Int32>(Dim) returned. (Parameter 'trigger')");

            Should.NotThrow(() => machine.Configure(LightState.Off));
        }

        [Fact]
        public void Should_Throw_At_The_Call_When_The_Machine_Is_Disposed()
        {
            var machine = CreateSwitchableLight();
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Dispose();

            Action fire = () => _ = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);
            Action fireWithPayload = () => _ = machine.FireAsync(dim, 40, TestContext.Current.CancellationToken);

            fire.ShouldThrow<ObjectDisposedException>();
            fireWithPayload.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public async Task Should_Throw_At_The_Call_When_Another_Thread_Is_Firing()
        {
            using var gate = new FiringGate();
            var machine = CreateLightHeldByItsGuard(gate);

            var transition = await gate.FireAndRunWhileHeld(machine, () =>
            {
                Action fire = () => _ = machine.FireAsync(LightTrigger.Break, TestContext.Current.CancellationToken);

                fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                    "Trigger 'Break' cannot be fired: another thread is firing a trigger or running a query on this machine. " +
                    "The calls must not overlap; serialise them.");
            });

            transition.Destination.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Throw_At_The_Call_From_A_Guard()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            // Discards the task, so the guard throws only if the call itself does.
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () =>
            {
                _ = machine.FireAsync(LightTrigger.Break, TestContext.Current.CancellationToken);

                return true;
            });

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Break' cannot be fired from a guard or a destination function: they decide what a trigger does " +
                "and must not fire one. Fire it from an action, where it is queued.");

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Throw_For_A_Mistake_In_The_Call_Although_The_Token_Is_Cancelled()
        {
            var cancelled = new CancellationToken(canceled: true);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            Action fire = () => _ = machine.FireAsync(LightTrigger.Dim, cancelled);

            fire.ShouldThrow<ArgumentException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public async Task Should_Cancel_The_Task_And_Run_Nothing_When_The_Token_Is_Already_Cancelled()
        {
            var log = new List<string>();
            var cancelled = new CancellationToken(canceled: true);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () =>
                {
                    log.Add("guard");

                    return true;
                });

            var firing = machine.FireAsync(LightTrigger.SwitchOn, cancelled);

            firing.IsCanceled.ShouldBeTrue();

            var exception = await Should.ThrowAsync<OperationCanceledException>(() => firing);

            exception.CancellationToken.ShouldBe(cancelled);
            log.ShouldBeEmpty();
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Leave_Configuration_Open_When_The_Token_Is_Already_Cancelled()
        {
            var cancelled = new CancellationToken(canceled: true);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.FireAsync(LightTrigger.SwitchOn, cancelled).IsCanceled.ShouldBeTrue();
            machine.FireAsync(dim, 40, cancelled).IsCanceled.ShouldBeTrue();

            Should.NotThrow(() => machine.Configure(LightState.Off));
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Not_Queue_A_Trigger_Fired_From_An_Action_When_Its_Token_Is_Already_Cancelled(FiringMember member)
        {
            var wasCancelled = new List<bool>();
            var cancelled = new CancellationToken(canceled: true);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => wasCancelled.Add(machine.FireAsync(LightTrigger.Break, cancelled).IsCanceled))
                .Permit(LightTrigger.Break, LightState.Broken);

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            wasCancelled.ShouldBe([true]);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Not_Affect_A_Later_Call_When_The_Token_Is_Cancelled_After_The_Firing_Ended()
        {
            using var cancellation = new CancellationTokenSource();
            var machine = CreateSwitchableLight();
            await machine.FireAsync(LightTrigger.SwitchOn, cancellation.Token);

            await cancellation.CancelAsync();
            var transition = await machine.FireAsync(LightTrigger.SwitchOff, TestContext.Current.CancellationToken);

            transition.Destination.ShouldBe(LightState.Off);
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Return_A_Completed_Task_When_Nothing_Waits()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => machine.Fire(LightTrigger.Break))
                .Permit(LightTrigger.Break, LightState.Broken);

            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            firing.IsCompletedSuccessfully.ShouldBeTrue();
            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public async Task Should_Give_A_Failure_Of_The_Firing_Through_The_Task()
        {
            var failure = new TimeoutException();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, () => throw failure);

            // Not awaited here, so an exception thrown by the call itself would fail the test.
            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<TimeoutException>(() => firing)).ShouldBeSameAs(failure);
        }

        [Fact]
        public async Task Should_Give_An_Unhandled_Trigger_Through_The_Task_And_Close_Configuration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            // Not awaited here, so an exception thrown by the call itself would fail the test.
            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            await Should.ThrowAsync<InvalidOperationException>(() => firing);
            Should.Throw<InvalidOperationException>(() => machine.Configure(LightState.Off));
        }

        [Fact]
        public async Task Should_Pass_The_Payload_To_The_Guard_And_The_Action_And_Carry_It_In_The_Result()
        {
            var received = new List<int>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).PermitIf(dim, LightState.On, level => level > 30, received.Add, "the level must be over 30");

            var blocked = await machine.FireAsync(dim, 20, TestContext.Current.CancellationToken);
            var transition = await machine.FireAsync(dim, 40, TestContext.Current.CancellationToken);

            blocked.Kind.ShouldBe(TransitionKind.Blocked);
            blocked.Payload.ShouldBe(20);
            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.Payload.ShouldBe(40);
            received.ShouldBe([40]);
        }

        [Theory]
        [InlineData(FiringMember.Fire, FiringMember.Fire)]
        [InlineData(FiringMember.Fire, FiringMember.FireAsync)]
        [InlineData(FiringMember.FireAsync, FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync, FiringMember.FireAsync)]
        public async Task Should_Return_A_Queued_Result_At_Once_From_Inside_An_Action(FiringMember outer, FiringMember inner)
        {
            var log = new List<string>();
            var queued = new List<Task<Transition<LightState, LightTrigger>>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    queued.Add(FireThrough(inner, machine, LightTrigger.Break));
                    log.Add($"queued {queued[0].IsCompletedSuccessfully}");
                })
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Broken).OnEntry(() => log.Add("entry Broken"));

            await FireThrough(outer, machine, LightTrigger.SwitchOn);

            var result = await queued.ShouldHaveSingleItem();
            result.Kind.ShouldBe(TransitionKind.Queued);
            result.Source.ShouldBe(LightState.On);
            result.Destination.ShouldBe(LightState.On);
            result.Trigger.ShouldBe(LightTrigger.Break);
            log.ShouldBe(["queued True", "entry Broken"]);
        }
    }

    public class AsyncActions : StateMachineFixture
    {
        [Fact]
        public async Task Should_Receive_The_Token_After_What_Their_Synchronous_Form_Receives()
        {
            using var cancellation = new CancellationTokenSource();
            var received = new List<object[]>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .OnExitAsync(cancellationToken => Record(cancellationToken))
                .OnExitAsync((transition, cancellationToken) => Record(transition, cancellationToken))
                .Permit(LightTrigger.Dim, LightState.On);

            machine.Configure(LightState.On)
                .OnEntryAsync(cancellationToken => Record(cancellationToken))
                .OnEntryAsync((transition, cancellationToken) => Record(transition, cancellationToken))
                .OnEntryFromAsync(LightTrigger.Dim, cancellationToken => Record(cancellationToken))
                .OnEntryFromAsync(LightTrigger.Dim, (transition, cancellationToken) => Record(transition, cancellationToken))
                .OnEntryFromAsync(dim, (level, cancellationToken) => Record(level, cancellationToken))
                .OnEntryFromAsync(dim, (level, transition, cancellationToken) => Record(level, transition, cancellationToken));

            var result = await machine.FireAsync(dim, 40, cancellation.Token);

            received.ShouldBe(
            [
                [cancellation.Token],
                [result, cancellation.Token],
                [cancellation.Token],
                [result, cancellation.Token],
                [cancellation.Token],
                [result, cancellation.Token],
                [40, cancellation.Token],
                [40, result, cancellation.Token]
            ]);

            Task Record(params object[] arguments)
            {
                received.Add(arguments);

                return Task.CompletedTask;
            }
        }

        [Fact]
        public async Task Should_Run_With_Synchronous_Ones_In_Registration_Order_Each_Finished_Before_The_Next()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExitAsync(_ => LogAroundAWait(log, "first exit"))
                .OnExit(() => log.Add("second exit"))
                .OnExitAsync(_ => LogAroundAWait(log, "third exit"))
                .Permit(LightTrigger.SwitchOn, LightState.On, () => log.Add($"transition action, state {machine.State}"));

            machine.Configure(LightState.On)
                .OnEntryFromAsync(LightTrigger.SwitchOn, _ => LogAroundAWait(log, "entry from SwitchOn"))
                .OnEntryFromAsync(LightTrigger.Reset, _ => LogAroundAWait(log, "entry from Reset"))
                .OnEntry(() => log.Add($"first entry, state {machine.State}"))
                .OnEntryAsync(_ => LogAroundAWait(log, "second entry"))
                .OnEntry(() => log.Add("third entry"));

            var transition = await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);

            log.ShouldBe(
            [
                "first exit starts",
                "first exit ends",
                "second exit",
                "third exit starts",
                "third exit ends",
                "transition action, state Off",
                "first entry, state On",
                "second entry starts",
                "second entry ends",
                "third entry",
                "entry from SwitchOn starts",
                "entry from SwitchOn ends"
            ]);
        }

        [Fact]
        public async Task Should_Hold_Back_The_Commit_While_An_Exit_Action_Waits()
        {
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).OnExitAsync(_ => waiting.Task).Permit(LightTrigger.SwitchOn, LightState.On);

            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            firing.IsCompleted.ShouldBeFalse();
            machine.State.ShouldBe(LightState.Off);

            waiting.SetResult();
            await firing;

            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Hold_Back_The_Task_But_Not_The_Commit_While_An_Entry_Action_Waits()
        {
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Configure(LightState.On).OnEntryAsync(_ => waiting.Task);

            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            firing.IsCompleted.ShouldBeFalse();
            machine.State.ShouldBe(LightState.On);

            waiting.SetResult();
            var transition = await firing;

            transition.Destination.ShouldBe(LightState.On);
        }

        [Theory]
        [InlineData(FailurePoint.BeforeATaskExists)]
        [InlineData(FailurePoint.BeforeWaiting)]
        [InlineData(FailurePoint.AfterWaiting)]
        public async Task Should_Stay_In_The_Source_And_Skip_The_Rest_When_An_Exit_Action_Fails(FailurePoint point)
        {
            var failure = new TimeoutException();
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("first exit"))
                .OnExitAsync(_ => Fail(failure, point))
                .OnExit(() => log.Add("third exit"))
                .Permit(LightTrigger.SwitchOn, LightState.On, () => log.Add("transition action"));

            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<TimeoutException>(() => firing)).ShouldBeSameAs(failure);
            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(["first exit"]);
        }

        [Theory]
        [InlineData(FailurePoint.BeforeATaskExists)]
        [InlineData(FailurePoint.BeforeWaiting)]
        [InlineData(FailurePoint.AfterWaiting)]
        public async Task Should_Keep_The_Destination_And_Discard_The_Queue_When_An_Entry_Action_Fails(FailurePoint point)
        {
            var failure = new TimeoutException();
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => machine.Fire(LightTrigger.Break))
                .OnEntryAsync(_ => Fail(failure, point))
                .OnEntry(() => log.Add("third entry"))
                .Permit(LightTrigger.Break, LightState.Broken);

            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<TimeoutException>(() => firing)).ShouldBeSameAs(failure);
            machine.State.ShouldBe(LightState.On);
            log.ShouldBeEmpty();
        }

        [Fact]
        public async Task Should_Leave_An_Unrelated_Cancellation_Unchanged()
        {
            // The caller cancelled nothing: this stands for a request of the action's own that timed out.
            var failure = new OperationCanceledException("The request timed out.");
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Configure(LightState.On).OnEntryAsync(_ => Fail(failure, FailurePoint.AfterWaiting));

            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            // Shouldly replaces the exception of a cancelled task with one of its own, so xUnit catches it here.
            var exception = await Record.ExceptionAsync(() => firing);

            exception.ShouldBeSameAs(failure);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Fail_The_Firing_When_An_Action_Returns_Null_Instead_Of_A_Task()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            // Returns null deliberately: the null check is the behaviour under test.
            machine.Configure(LightState.Off)
                .OnExitAsync(_ => null!, "save the light")
                .Permit(LightTrigger.SwitchOn, LightState.On);

            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<InvalidOperationException>(() => firing)).Message.ShouldBe(
                "Trigger 'SwitchOn' failed in state 'Off': the async action 'save the light' returned null instead of a task. " +
                "Return the task to wait for, or Task.CompletedTask when there is none.");

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Stop_Fire_Before_Any_Action_When_An_Exit_Action_Is_Async()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            // The async action never has to wait, which does not matter: the configuration decides.
            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("first exit"))
                .OnExitAsync(_ => Task.CompletedTask)
                .Permit(LightTrigger.SwitchOn, LightState.On);

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOn' needs async work in state 'Off', so Fire cannot run it: an exit action of state 'Off' is async. " +
                "No action has run and the state is unchanged. Use FireAsync instead.");

            machine.State.ShouldBe(LightState.Off);
            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Stop_Fire_Before_Any_Action_When_An_Entry_Action_Is_Async()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .Permit(LightTrigger.SwitchOn, LightState.On, () => log.Add("transition action"));

            machine.Configure(LightState.On).OnEntryAsync(_ => Task.CompletedTask);

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOn' needs async work in state 'Off', so Fire cannot run it: an entry action of state 'On' is async. " +
                "No action has run and the state is unchanged. Use FireAsync instead.");

            machine.State.ShouldBe(LightState.Off);
            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Stop_Fire_When_An_Entry_Action_For_The_Trigger_Is_Async()
        {
            var machine = CreateLightWithAnAsyncEntryActionForSwitchOn();

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOn' needs async work in state 'Off', so Fire cannot run it: an entry action of state 'On' is async. " +
                "No action has run and the state is unchanged. Use FireAsync instead.");

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Not_Stop_Fire_When_The_Async_Entry_Action_Is_For_Another_Trigger()
        {
            var machine = CreateLightWithAnAsyncEntryActionForSwitchOn();

            var transition = machine.Fire(LightTrigger.Toggle);

            transition.Destination.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Not_Stop_Fire_When_The_Trigger_Does_Not_Run_The_Async_Actions()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnEntryAsync(_ => Task.CompletedTask)
                .Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnExitAsync(_ => Task.CompletedTask)
                .InternalTransition(LightTrigger.Flicker)
                .PermitIf(LightTrigger.Break, LightState.Broken, () => false);

            machine.Fire(LightTrigger.SwitchOn).Kind.ShouldBe(TransitionKind.Transitioned);
            machine.Fire(LightTrigger.Flicker).Kind.ShouldBe(TransitionKind.Internal);
            machine.Fire(LightTrigger.Break).Kind.ShouldBe(TransitionKind.Blocked);
        }

        [Fact]
        public async Task Should_Close_Configuration_And_Leave_The_Machine_Usable_When_Fire_Is_Stopped()
        {
            var machine = CreateLightWithAnAsyncEntryActionForSwitchOn();

            Should.Throw<InvalidOperationException>(() => machine.Fire(LightTrigger.SwitchOn));
            Should.Throw<InvalidOperationException>(() => machine.Configure(LightState.Off));
            var transition = await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            transition.Destination.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Keep_The_Order_Of_Notifications_After_A_Wait()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExitAsync(_ => LogAroundAWait(log, "exit"))
                .Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntryAsync(_ => LogAroundAWait(log, "entry"))
                .Permit(LightTrigger.Break, LightState.Broken);

            // Subscribed in the reverse of the order they are notified in, so the order cannot come from subscribing.
            using var evaluated = machine.TriggerEvaluations.Skip(1).Subscribe(_ => log.Add("TriggerEvaluations"));
            using var completed = machine.TransitionCompleted.Subscribe(_ => log.Add("TransitionCompleted"));
            using var states = machine.States.Skip(1).Subscribe(state => log.Add($"States {state}"));
            using var transitioned = machine.Transitioned.Subscribe(_ => log.Add("Transitioned"));

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            log.ShouldBe(
            [
                "exit starts",
                "exit ends",
                "Transitioned",
                "States On",
                "entry starts",
                "entry ends",
                "TransitionCompleted",
                "TriggerEvaluations"
            ]);
        }

        [Fact]
        public async Task Should_Not_Resume_The_Firing_On_The_Callers_Synchronization_Context()
        {
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var contexts = new List<SynchronizationContext?>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).OnExitAsync(_ => waiting.Task).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Configure(LightState.On).OnEntry(() => contexts.Add(SynchronizationContext.Current));
            var callersContext = new CountingSynchronizationContext();

            var firing = FireWithContext(callersContext, machine);
            waiting.SetResult();
            await firing;

            callersContext.PostCount.ShouldBe(0);
            contexts.ShouldBe([null]);
        }

        // Where an async action fails: an exception it throws itself, or one that its task carries.
        public enum FailurePoint
        {
            BeforeATaskExists,
            BeforeWaiting,
            AfterWaiting
        }

        private sealed class CountingSynchronizationContext : SynchronizationContext
        {
            private int _postCount;

            public int PostCount => Volatile.Read(ref _postCount);

            public override void Post(SendOrPostCallback d, object? state)
            {
                Interlocked.Increment(ref _postCount);

                base.Post(d, state);
            }
        }

        // Not async, so that the context is installed only while the call is made.
        private static Task<Transition<LightState, LightTrigger>> FireWithContext(SynchronizationContext context,
            StateMachine<LightState, LightTrigger> machine)
        {
            var previousContext = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(context);

            try
            {
                return machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(previousContext);
            }
        }

        private static Task Fail(Exception failure, FailurePoint point)
        {
            return point switch
            {
                FailurePoint.BeforeATaskExists => throw failure,
                FailurePoint.BeforeWaiting => Task.FromException(failure),
                FailurePoint.AfterWaiting => FailAfterWaiting(failure)
            };
        }

        private static async Task FailAfterWaiting(Exception failure)
        {
            await Task.Yield();

            throw failure;
        }

        private static async Task LogAroundAWait(List<string> log, string action)
        {
            log.Add($"{action} starts");
            await Task.Yield();
            log.Add($"{action} ends");
        }

        private static StateMachine<LightState, LightTrigger> CreateLightWithAnAsyncEntryActionForSwitchOn()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.SwitchOn, LightState.On)
                .Permit(LightTrigger.Toggle, LightState.On);

            machine.Configure(LightState.On).OnEntryFromAsync(LightTrigger.SwitchOn, _ => Task.CompletedTask);

            return machine;
        }
    }
}
