using System.Reactive.Linq;
using System.Reactive.Subjects;
using RxStateMachine.Configuration;
using RxStateMachine.Transitions;
using RxStateMachine.Triggers;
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

        internal static Task Fail(Exception failure, FailurePoint point)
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

    public class AsyncTransitionActions : StateMachineFixture
    {
        // Each registers a reaction to Dim in Off. The action passes on what it received.
        private static readonly Dictionary<string, Registration> Cases = new()
        {
            ["PermitAsync"] = (configuration, _, run) =>
                configuration.PermitAsync(LightTrigger.Dim, LightState.On, cancellationToken => run.Invoke([cancellationToken])),
            ["PermitAsync receiving the transition"] = (configuration, _, run) =>
                configuration.PermitAsync(LightTrigger.Dim, LightState.On,
                    (transition, cancellationToken) => run.Invoke([transition, cancellationToken])),
            ["PermitAsync receiving the payload"] = (configuration, dim, run) =>
                configuration.PermitAsync(dim, LightState.On, (level, cancellationToken) => run.Invoke([level, cancellationToken])),
            ["PermitAsync receiving the payload and transition"] = (configuration, dim, run) =>
                configuration.PermitAsync(dim, LightState.On,
                    (level, transition, cancellationToken) => run.Invoke([level, transition, cancellationToken])),
            ["PermitOtherwiseAsync"] = (configuration, _, run) =>
                configuration.PermitOtherwiseAsync(LightTrigger.Dim, LightState.On, cancellationToken => run.Invoke([cancellationToken])),
            ["PermitOtherwiseAsync receiving the transition"] = (configuration, _, run) =>
                configuration.PermitOtherwiseAsync(LightTrigger.Dim, LightState.On,
                    (transition, cancellationToken) => run.Invoke([transition, cancellationToken])),
            ["PermitOtherwiseAsync receiving the payload"] = (configuration, dim, run) =>
                configuration.PermitOtherwiseAsync(dim, LightState.On,
                    (level, cancellationToken) => run.Invoke([level, cancellationToken])),
            ["PermitOtherwiseAsync receiving the payload and transition"] = (configuration, dim, run) =>
                configuration.PermitOtherwiseAsync(dim, LightState.On,
                    (level, transition, cancellationToken) => run.Invoke([level, transition, cancellationToken])),
            ["PermitDynamicAsync"] = (configuration, _, run) =>
                configuration.PermitDynamicAsync(LightTrigger.Dim, () => LightState.On,
                    cancellationToken => run.Invoke([cancellationToken])),
            ["PermitDynamicAsync receiving the transition"] = (configuration, _, run) =>
                configuration.PermitDynamicAsync(LightTrigger.Dim, () => LightState.On,
                    (transition, cancellationToken) => run.Invoke([transition, cancellationToken])),
            ["PermitDynamicAsync receiving the payload"] = (configuration, dim, run) =>
                configuration.PermitDynamicAsync(dim, _ => LightState.On,
                    (level, cancellationToken) => run.Invoke([level, cancellationToken])),
            ["PermitDynamicAsync receiving the payload and transition"] = (configuration, dim, run) =>
                configuration.PermitDynamicAsync(dim, _ => LightState.On,
                    (level, transition, cancellationToken) => run.Invoke([level, transition, cancellationToken])),
            ["InternalTransitionAsync"] = (configuration, _, run) =>
                configuration.InternalTransitionAsync(LightTrigger.Dim, cancellationToken => run.Invoke([cancellationToken])),
            ["InternalTransitionAsync receiving the transition"] = (configuration, _, run) =>
                configuration.InternalTransitionAsync(LightTrigger.Dim,
                    (transition, cancellationToken) => run.Invoke([transition, cancellationToken])),
            ["InternalTransitionAsync receiving the payload"] = (configuration, dim, run) =>
                configuration.InternalTransitionAsync(dim, (level, cancellationToken) => run.Invoke([level, cancellationToken])),
            ["InternalTransitionAsync receiving the payload and transition"] = (configuration, dim, run) =>
                configuration.InternalTransitionAsync(dim,
                    (level, transition, cancellationToken) => run.Invoke([level, transition, cancellationToken])),
        };

        public static TheoryData<string> MethodsThatMove =>
            [.. Cases.Keys.Where(method => !method.StartsWith("Internal", StringComparison.Ordinal))];

        public static TheoryData<string> InternalMethods =>
            [.. Cases.Keys.Where(method => method.StartsWith("Internal", StringComparison.Ordinal))];

        [Theory]
        [InlineData("PermitAsync")]
        [InlineData("PermitOtherwiseAsync")]
        [InlineData("PermitDynamicAsync")]
        [InlineData("InternalTransitionAsync")]
        public async Task Should_Receive_The_Token_After_What_Their_Synchronous_Form_Receives(string method)
        {
            using var cancellation = new CancellationTokenSource();

            var (_, token) = await FireAndRecord(method, cancellation.Token);
            var (transition, withTransition) = await FireAndRecord($"{method} receiving the transition", cancellation.Token);
            var (_, withPayload) = await FireAndRecord($"{method} receiving the payload", cancellation.Token);
            var (last, withBoth) = await FireAndRecord($"{method} receiving the payload and transition", cancellation.Token);

            token.ShouldBe([cancellation.Token]);
            withTransition.ShouldBe([transition, cancellation.Token]);
            withPayload.ShouldBe([40, cancellation.Token]);
            withBoth.ShouldBe([40, last, cancellation.Token]);
        }

        [Theory]
        [MemberData(nameof(MethodsThatMove))]
        public async Task Should_Finish_Between_The_Exit_Actions_And_The_Commit(string method)
        {
            var log = new List<string>();
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var (machine, dim) = CreateLight(method, log, _ => waiting.Task);

            var firing = machine.FireAsync(dim, 40, TestContext.Current.CancellationToken);
            log.Add($"call returned, state {machine.State}, completed {firing.IsCompleted}");
            waiting.SetResult();
            var transition = await firing;

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            log.ShouldBe(
            [
                "exit",
                "action starts",
                "call returned, state Off, completed False",
                "action ends, state Off",
                "entry, state On"
            ]);
        }

        [Theory]
        [MemberData(nameof(InternalMethods))]
        public async Task Should_Finish_Before_The_Task_Completes_When_The_Transition_Is_Internal(string method)
        {
            var log = new List<string>();
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var (machine, dim) = CreateLight(method, log, _ => waiting.Task);

            var firing = machine.FireAsync(dim, 40, TestContext.Current.CancellationToken);
            log.Add($"call returned, state {machine.State}, completed {firing.IsCompleted}");
            waiting.SetResult();
            var transition = await firing;

            transition.Kind.ShouldBe(TransitionKind.Internal);
            log.ShouldBe(["action starts", "call returned, state Off, completed False", "action ends, state Off"]);
        }

        [Theory]
        [InlineData("PermitAsync", AsyncActions.FailurePoint.BeforeATaskExists)]
        [InlineData("PermitAsync", AsyncActions.FailurePoint.BeforeWaiting)]
        [InlineData("PermitAsync", AsyncActions.FailurePoint.AfterWaiting)]
        [InlineData("PermitOtherwiseAsync", AsyncActions.FailurePoint.AfterWaiting)]
        [InlineData("PermitDynamicAsync", AsyncActions.FailurePoint.AfterWaiting)]
        [InlineData("InternalTransitionAsync", AsyncActions.FailurePoint.BeforeATaskExists)]
        [InlineData("InternalTransitionAsync", AsyncActions.FailurePoint.BeforeWaiting)]
        [InlineData("InternalTransitionAsync", AsyncActions.FailurePoint.AfterWaiting)]
        public async Task Should_Stay_In_The_Source_And_Discard_The_Queue_When_One_Fails(string method, AsyncActions.FailurePoint point)
        {
            var failure = new TimeoutException();
            var entries = new List<LightState>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.Break, LightState.Broken);
            machine.Configure(LightState.On).OnEntry(() => entries.Add(LightState.On));
            machine.Configure(LightState.Broken).OnEntry(() => entries.Add(LightState.Broken));

            Cases[method].Invoke(configuration, dim, _ =>
            {
                machine.Fire(LightTrigger.Break);

                return AsyncActions.Fail(failure, point);
            });

            var firing = machine.FireAsync(dim, 40, TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<TimeoutException>(() => firing)).ShouldBeSameAs(failure);
            machine.State.ShouldBe(LightState.Off);
            entries.ShouldBeEmpty();
        }

        [Theory]
        [MemberData(nameof(MethodsThatMove))]
        public void Should_Stop_Fire_Before_Any_Action(string method)
        {
            var log = new List<string>();
            var (machine, dim) = CreateLight(method, log, _ => Task.CompletedTask);

            var fire = () => machine.Fire(dim, 40);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Dim' needs async work in state 'Off', so Fire cannot run it: its transition action is async. " +
                "No action has run and the state is unchanged. Use FireAsync instead.");

            machine.State.ShouldBe(LightState.Off);
            log.ShouldBeEmpty();
        }

        [Theory]
        [MemberData(nameof(InternalMethods))]
        public void Should_Stop_Fire_When_The_Internal_Action_Is_Async(string method)
        {
            var log = new List<string>();
            var (machine, dim) = CreateLight(method, log, _ => Task.CompletedTask);

            var fire = () => machine.Fire(dim, 40);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Dim' needs async work in state 'Off', so Fire cannot run it: its internal action is async. " +
                "No action has run and the state is unchanged. Use FireAsync instead.");

            machine.State.ShouldBe(LightState.Off);
            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Stop_Fire_After_The_Destination_Is_Selected()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .PermitDynamicAsync(LightTrigger.Toggle, () =>
                {
                    log.Add("destination selected");

                    return LightState.On;
                }, _ => Task.CompletedTask);

            Should.Throw<InvalidOperationException>(() => machine.Fire(LightTrigger.Toggle));

            log.ShouldBe(["destination selected"]);
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public async Task Should_Not_Run_When_The_Destination_Is_Not_A_Possible_One()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitDynamicAsync(LightTrigger.Toggle, () => LightState.Broken, _ =>
            {
                log.Add("action");

                return Task.CompletedTask;
            }, possibleDestinations: [LightState.On]);

            var firing = machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<InvalidOperationException>(() => firing)).Message.ShouldBe(
                "Trigger 'Toggle' cannot leave state 'Off': its destination function returned 'Broken', " +
                "which is not one of its possible destinations. Add 'Broken' to possibleDestinations, or correct the function.");

            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Stop_Fire_Only_When_Its_Registration_Is_The_One_That_Applies()
        {
            var isPermitted = true;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Toggle, LightState.On, () => isPermitted)
                .PermitOtherwiseAsync(LightTrigger.Toggle, LightState.Broken, _ => Task.CompletedTask);

            machine.Configure(LightState.On).Permit(LightTrigger.SwitchOff, LightState.Off);

            machine.Fire(LightTrigger.Toggle).Destination.ShouldBe(LightState.On);
            machine.Fire(LightTrigger.SwitchOff);
            isPermitted = false;

            Should.Throw<InvalidOperationException>(() => machine.Fire(LightTrigger.Toggle));
            machine.State.ShouldBe(LightState.Off);
        }

        private delegate void Registration(StateConfiguration<LightState, LightTrigger> configuration,
            TriggerWithPayload<LightTrigger, int> dim, Func<object[], Task> run);

        private static async Task<(Transition<LightState, LightTrigger> Transition, object[] Received)> FireAndRecord(string method,
            CancellationToken cancellationToken)
        {
            var received = new List<object[]>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            Cases[method].Invoke(machine.Configure(LightState.Off), dim, arguments =>
            {
                received.Add(arguments);

                return Task.CompletedTask;
            });

            var transition = await machine.FireAsync(dim, 40, cancellationToken);

            return (transition, received.ShouldHaveSingleItem());
        }

        // Logs every step, with the registration's action around the given wait.
        private static (StateMachine<LightState, LightTrigger> Machine, TriggerWithPayload<LightTrigger, int> Dim) CreateLight(
            string method, List<string> log, Func<object[], Task> wait)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            Cases[method].Invoke(machine.Configure(LightState.Off).OnExit(() => log.Add("exit")), dim, async arguments =>
            {
                log.Add("action starts");
                await wait.Invoke(arguments);
                log.Add($"action ends, state {machine.State}");
            });

            machine.Configure(LightState.On).OnEntry(() => log.Add($"entry, state {machine.State}"));

            return (machine, dim);
        }
    }

    public class WaitingFirings : StateMachineFixture
    {
        private const string FiringRefused =
            "Trigger 'SwitchOff' cannot be fired: a call to FireAsync on this machine has not finished. " +
            "Await it before the next call, or fire the trigger from one of its actions, where it is queued.";

        private const string QueryRefused =
            "Triggers cannot be evaluated: a call to FireAsync on this machine has not finished. Await it before the next call.";

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Queue_A_Trigger_An_Action_Fires_After_Resuming_On_Another_Thread(FiringMember member)
        {
            var log = new List<string>();
            var threads = new HashSet<int> { Environment.CurrentManagedThreadId };
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntryAsync(async _ =>
                {
                    await new NewThread();
                    threads.Add(Environment.CurrentManagedThreadId);
                    var result = await FireThrough(member, machine, LightTrigger.Break);
                    log.Add($"{result.Kind} in {result.Source}");
                })
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Broken).OnEntry(() => log.Add("entry Broken"));

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            threads.Count.ShouldBe(2);
            log.ShouldBe(["Queued in On", "entry Broken"]);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public async Task Should_Queue_A_Trigger_A_Subscriber_Fires_After_An_Action_Resumed_On_Another_Thread()
        {
            var kinds = new List<TransitionKind>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExitAsync(async _ => await new NewThread())
                .Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On).Permit(LightTrigger.Break, LightState.Broken);

            using var breaking = machine.States.Where(state => state == LightState.On)
                .Subscribe(_ => kinds.Add(machine.Fire(LightTrigger.Break).Kind));

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            kinds.ShouldBe([TransitionKind.Queued]);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public async Task Should_Queue_A_Trigger_A_Source_Emits_There_Although_It_Needs_Async_Work()
        {
            var log = new List<string>();
            using var buttons = new Subject<LightTrigger>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntryAsync(async _ =>
                {
                    await new NewThread();
                    buttons.OnNext(LightTrigger.Break);
                    log.Add($"entry On ends in {machine.State}");
                })
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Broken).OnEntryAsync(async _ =>
            {
                await new NewThread();
                log.Add("entry Broken");
            });

            using var failures = machine.Errors.Subscribe(error => log.Add(error.Exception.Message));
            using var input = machine.FireFrom(buttons);

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            log.ShouldBe(["entry On ends in On", "entry Broken"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Run_A_Queued_Trigger_That_Needs_Async_Work_Whoever_Queued_It(FiringMember member)
        {
            var log = new List<string>();
            var machine = CreateLightThatBreaksWithAsyncWork(log, member);

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            log.ShouldBe(["entry Broken"]);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public void Should_Fail_The_Outermost_Fire_With_Its_Own_Move_Done_When_A_Queued_Trigger_Needs_Async_Work(FiringMember member)
        {
            var log = new List<string>();
            var machine = CreateLightThatBreaksWithAsyncWork(log, member);

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Break' needs async work in state 'On', so Fire cannot run it: an entry action of state 'Broken' is async. " +
                "No action has run and the state is unchanged. Use FireAsync instead.");

            machine.State.ShouldBe(LightState.On);
            log.ShouldBeEmpty();
        }

        [Theory]
        [InlineData(CallerThread.TheOneThatStartedTheFiring)]
        [InlineData(CallerThread.Another)]
        public async Task Should_Refuse_Fire_From_Outside(CallerThread thread)
        {
            await CallWhileWaiting(thread, machine =>
            {
                var fire = () => machine.Fire(LightTrigger.SwitchOff);

                fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(FiringRefused);
            });
        }

        [Theory]
        [InlineData(CallerThread.TheOneThatStartedTheFiring)]
        [InlineData(CallerThread.Another)]
        public async Task Should_Refuse_FireAsync_From_Outside_At_The_Call(CallerThread thread)
        {
            await CallWhileWaiting(thread, machine =>
            {
                Action fire = () => _ = machine.FireAsync(LightTrigger.SwitchOff, TestContext.Current.CancellationToken);

                fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(FiringRefused);
            });
        }

        [Theory]
        [InlineData(CallerThread.TheOneThatStartedTheFiring)]
        [InlineData(CallerThread.Another)]
        public async Task Should_Report_A_Trigger_A_Source_Emits_From_Outside(CallerThread thread)
        {
            await CallWhileWaiting(thread, machine =>
            {
                var failures = new List<StateMachineError<LightState, LightTrigger>>();
                using var watching = machine.Errors.Subscribe(failures.Add);
                using var input = machine.FireFrom(Observable.Return(LightTrigger.SwitchOff));

                failures.ShouldHaveSingleItem().Exception.Message.ShouldBe(FiringRefused);
            });
        }

        [Theory]
        [InlineData(CallerThread.TheOneThatStartedTheFiring)]
        [InlineData(CallerThread.Another)]
        public async Task Should_Refuse_Synchronous_Queries_From_Outside(CallerThread thread)
        {
            await CallWhileWaiting(thread, machine =>
            {
                Action evaluateOne = () => machine.EvaluateTrigger(LightTrigger.SwitchOff);
                Action evaluateAll = () => machine.EvaluateTriggers();
                Action subscribe = () => machine.TriggerEvaluations.Subscribe(_ => { });

                evaluateOne.ShouldThrow<InvalidOperationException>().Message.ShouldBe(QueryRefused);
                evaluateAll.ShouldThrow<InvalidOperationException>().Message.ShouldBe(QueryRefused);
                subscribe.ShouldThrow<InvalidOperationException>().Message.ShouldBe(QueryRefused);
            });
        }

        [Theory]
        [InlineData(CallerThread.TheOneThatStartedTheFiring)]
        [InlineData(CallerThread.Another)]
        public async Task Should_Allow_Reading_And_Subscribing_From_Outside(CallerThread thread)
        {
            await CallWhileWaiting(thread, machine =>
            {
                var states = new List<LightState>();
                using var watchingStates = machine.States.Subscribe(states.Add);
                using var watchingTransitioned = machine.Transitioned.Subscribe(_ => { });
                using var watchingCompleted = machine.TransitionCompleted.Subscribe(_ => { });
                using var watchingBlocked = machine.Blocked.Subscribe(_ => { });
                using var watchingErrors = machine.Errors.Subscribe(_ => { });

                machine.State.ShouldBe(LightState.On);
                machine.IsInState(LightState.On).ShouldBeTrue();
                machine.GetDefinition().States.Count.ShouldBe(2);
                states.ShouldBe([LightState.On]);
            });
        }

        [Theory]
        [InlineData(CallerThread.TheOneThatStartedTheFiring)]
        [InlineData(CallerThread.Another)]
        public async Task Should_Finish_The_Trigger_And_Cancel_Nothing_When_Disposed_From_Outside(CallerThread thread)
        {
            var log = new List<string>();
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => machine.Fire(LightTrigger.Break))
                .OnEntryAsync(async cancellationToken =>
                {
                    await waiting.Task;
                    log.Add($"cancelled {cancellationToken.IsCancellationRequested}");
                })
                .Permit(LightTrigger.Break, LightState.Broken);

            using var completed = machine.TransitionCompleted.Subscribe(
                transition => log.Add($"{transition.Trigger} completed"), () => log.Add("stream completed"));

            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);
            await CallFrom(thread, machine.Dispose);
            log.Add("Dispose returned");
            waiting.SetResult();
            var transition = await firing;

            transition.Destination.ShouldBe(LightState.On);
            log.ShouldBe(["Dispose returned", "cancelled False", "SwitchOn completed", "stream completed"]);
            Should.Throw<ObjectDisposedException>(() => machine.State);
        }

        [Fact]
        public async Task Should_Complete_The_Streams_Before_The_Task_When_Disposed_By_An_Action_That_Waited()
        {
            var log = new List<string>();
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntryAsync(async _ =>
                {
                    await waiting.Task;
                    machine.Dispose();
                    log.Add($"{machine.Fire(LightTrigger.Break).Kind} after Dispose");
                })
                .OnEntry(() => log.Add("second entry"))
                .Permit(LightTrigger.Break, LightState.Broken);

            Task<Transition<LightState, LightTrigger>>? firing = null;

            using var states = machine.States.Skip(1).Subscribe(state => log.Add($"States {state}"),
                () => log.Add($"stream completed, task completed {firing?.IsCompleted}"));

            firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);
            waiting.SetResult();
            await firing;

            log.ShouldBe(["States On", "Queued after Dispose", "second entry", "stream completed, task completed False"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Queue_A_Trigger_Fired_By_Work_That_Was_Not_Awaited_While_The_Firing_Runs(FiringMember member)
        {
            var work = new List<Task<Transition<LightState, LightTrigger>>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            // The second action waits for the work, which only keeps the firing running until the work has called the machine.
            machine.Configure(LightState.On)
                .OnEntry(() => work.Add(Task.Run(() => FireThrough(member, machine, LightTrigger.Break))))
                .OnEntryAsync(_ => work[0])
                .Permit(LightTrigger.Break, LightState.Broken);

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            (await work[0]).Kind.ShouldBe(TransitionKind.Queued);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public async Task Should_Run_A_Trigger_Fired_By_Work_That_Outlived_The_Firing_As_An_Ordinary_Call()
        {
            var ended = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var (machine, work) = CreateLightThatStartsWork(ended.Task);

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);
            ended.SetResult();
            var transition = await work.ShouldHaveSingleItem();

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public async Task Should_Refuse_A_Trigger_Fired_By_Work_From_An_Earlier_Firing_While_Another_Waits()
        {
            var earlierEnded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var (machine, work) = CreateLightThatStartsWork(earlierEnded.Task, waiting.Task);
            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            var firing = machine.FireAsync(LightTrigger.SwitchOff, TestContext.Current.CancellationToken);
            earlierEnded.SetResult();

            (await Should.ThrowAsync<InvalidOperationException>(() => work.ShouldHaveSingleItem())).Message.ShouldBe(
                "Trigger 'Break' cannot be fired: a call to FireAsync on this machine has not finished. " +
                "Await it before the next call, or fire the trigger from one of its actions, where it is queued.");

            waiting.SetResult();
            await firing;

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public async Task Should_Refuse_A_Trigger_Fired_By_Work_While_A_Guard_Runs()
        {
            Exception? failure = null;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () =>
            {
                var work = new Thread(() => failure = Record.Exception(() => machine.Fire(LightTrigger.Break)));
                work.Start();
                work.Join();

                return true;
            });

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            failure.ShouldBeOfType<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Break' cannot be fired from a guard or a destination function: they decide what a trigger does " +
                "and must not fire one. Fire it from an action, where it is queued.");

            machine.State.ShouldBe(LightState.On);
        }

        // Real threads, because the guarantee is about work that fires while the machine is taking triggers from its queue:
        // none is lost or run twice, and no two run at once. The seed is written out so that a failure can be repeated with it.
        [Fact]
        public async Task Should_Run_Every_Trigger_Once_And_One_At_A_Time_When_Work_That_Was_Not_Awaited_Fires_Them()
        {
            const int workerCount = 4;
            const int triggersPerWorker = 2_500;

            var seed = Random.Shared.Next();
            TestContext.Current.TestOutputHelper?.WriteLine($"Seed: {seed}");

            var received = new List<int>();
            var work = Task.CompletedTask;
            var running = 0;
            var overlaps = 0;
            var ownTriggers = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntryFrom(LightTrigger.SwitchOn, () =>
                {
                    work = Task.WhenAll(Enumerable.Range(0, workerCount).Select(worker => Task.Run(() => FireAll(worker))));
                    machine.Fire(LightTrigger.Reset);
                })
                .OnEntryFromAsync(LightTrigger.Reset, async _ =>
                {
                    // Fires itself until the work has finished, so that the firing cannot end first and the queue is used from
                    // both sides all the time.
                    if (!work.IsCompleted)
                    {
                        ownTriggers++;
                        machine.Fire(LightTrigger.Reset);
                        await Task.Yield();
                    }
                })
                .PermitReentry(LightTrigger.Reset)
                .InternalTransition(dim, Receive);

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);
            await work;

            TestContext.Current.TestOutputHelper?.WriteLine($"Triggers the action fired itself: {ownTriggers}");
            overlaps.ShouldBe(0);
            received.Count.ShouldBe(workerCount * triggersPerWorker);

            // Each worker's own triggers also keep their order.
            foreach (var worker in Enumerable.Range(0, workerCount))
            {
                received.Where(item => item / triggersPerWorker == worker)
                    .ShouldBe(Enumerable.Range(worker * triggersPerWorker, triggersPerWorker));
            }

            async Task FireAll(int worker)
            {
                var random = new Random(seed + worker);

                foreach (var index in Enumerable.Range(worker * triggersPerWorker, triggersPerWorker))
                {
                    var transition = random.Next(2) == 0
                        ? machine.Fire(dim, index)
                        : await machine.FireAsync(dim, index);

                    transition.Kind.ShouldBe(TransitionKind.Queued);
                    Thread.SpinWait(random.Next(100));
                }
            }

            void Receive(int index)
            {
                if (Interlocked.Increment(ref running) > 1)
                {
                    Interlocked.Increment(ref overlaps);
                }

                received.Add(index);
                Interlocked.Decrement(ref running);
            }
        }

        // Makes a call from outside while an entry action of On waits, then lets the firing finish.
        private static async Task CallWhileWaiting(CallerThread thread, Action<StateMachine<LightState, LightTrigger>> call)
        {
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var machine = CreateSwitchableLight();
            machine.Configure(LightState.On).OnEntryAsync(_ => waiting.Task);
            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            try
            {
                await CallFrom(thread, () => call.Invoke(machine));
            }
            finally
            {
                waiting.SetResult();
            }

            // The call left the firing, and the machine, as they were.
            (await firing).Destination.ShouldBe(LightState.On);
            machine.Fire(LightTrigger.SwitchOff).Kind.ShouldBe(TransitionKind.Transitioned);
        }

        private static Task CallFrom(CallerThread thread, Action call)
        {
            return thread switch
            {
                CallerThread.TheOneThatStartedTheFiring => CallHere(call),
                CallerThread.Another => Task.Factory.StartNew(call, TestContext.Current.CancellationToken,
                    TaskCreationOptions.LongRunning, TaskScheduler.Default)
            };
        }

        private static Task CallHere(Action call)
        {
            call.Invoke();

            return Task.CompletedTask;
        }

        // Entering On queues Break, whose entry action is async.
        private static StateMachine<LightState, LightTrigger> CreateLightThatBreaksWithAsyncWork(List<string> log, FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => FireThrough(member, machine, LightTrigger.Break).IsCompletedSuccessfully.ShouldBeTrue())
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Broken).OnEntryAsync(async _ =>
            {
                await new NewThread();
                log.Add("entry Broken");
            });

            return machine;
        }

        // Entering On starts work, which the action does not await, that fires Break once it is told to. Entering Off can wait.
        private static (StateMachine<LightState, LightTrigger> Machine, List<Task<Transition<LightState, LightTrigger>>> Work)
            CreateLightThatStartsWork(Task start, Task? entryOff = null)
        {
            var work = new List<Task<Transition<LightState, LightTrigger>>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => work.Add(FireBreakAfterStart()))
                .Permit(LightTrigger.SwitchOff, LightState.Off)
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Off).OnEntryAsync(_ => entryOff ?? Task.CompletedTask);

            return (machine, work);

            async Task<Transition<LightState, LightTrigger>> FireBreakAfterStart()
            {
                await start;

                return machine.Fire(LightTrigger.Break);
            }
        }
    }
}
