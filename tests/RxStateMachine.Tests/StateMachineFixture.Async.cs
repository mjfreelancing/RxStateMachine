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
            using var cts = new CancellationTokenSource();
            var machine = CreateSwitchableLight();
            await machine.FireAsync(LightTrigger.SwitchOn, cts.Token);

            await cts.CancelAsync();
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
            using var cts = new CancellationTokenSource();
            var received = new List<object[]>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .OnExitAsync(token => Record(token))
                .OnExitAsync((transition, token) => Record(transition, token))
                .Permit(LightTrigger.Dim, LightState.On);

            machine.Configure(LightState.On)
                .OnEntryAsync(token => Record(token))
                .OnEntryAsync((transition, token) => Record(transition, token))
                .OnEntryFromAsync(LightTrigger.Dim, token => Record(token))
                .OnEntryFromAsync(LightTrigger.Dim, (transition, token) => Record(transition, token))
                .OnEntryFromAsync(dim, (level, token) => Record(level, token))
                .OnEntryFromAsync(dim, (level, transition, token) => Record(level, transition, token));

            var result = await machine.FireAsync(dim, 40, cts.Token);

            received.ShouldBe(
            [
                [cts.Token],
                [result, cts.Token],
                [cts.Token],
                [result, cts.Token],
                [cts.Token],
                [result, cts.Token],
                [40, cts.Token],
                [40, result, cts.Token]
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
                configuration.PermitAsync(LightTrigger.Dim, LightState.On, token => run.Invoke([token])),
            ["PermitAsync receiving the transition"] = (configuration, _, run) =>
                configuration.PermitAsync(LightTrigger.Dim, LightState.On,
                    (transition, token) => run.Invoke([transition, token])),
            ["PermitAsync receiving the payload"] = (configuration, dim, run) =>
                configuration.PermitAsync(dim, LightState.On, (level, token) => run.Invoke([level, token])),
            ["PermitAsync receiving the payload and transition"] = (configuration, dim, run) =>
                configuration.PermitAsync(dim, LightState.On,
                    (level, transition, token) => run.Invoke([level, transition, token])),
            ["PermitOtherwiseAsync"] = (configuration, _, run) =>
                configuration.PermitOtherwiseAsync(LightTrigger.Dim, LightState.On, token => run.Invoke([token])),
            ["PermitOtherwiseAsync receiving the transition"] = (configuration, _, run) =>
                configuration.PermitOtherwiseAsync(LightTrigger.Dim, LightState.On,
                    (transition, token) => run.Invoke([transition, token])),
            ["PermitOtherwiseAsync receiving the payload"] = (configuration, dim, run) =>
                configuration.PermitOtherwiseAsync(dim, LightState.On,
                    (level, token) => run.Invoke([level, token])),
            ["PermitOtherwiseAsync receiving the payload and transition"] = (configuration, dim, run) =>
                configuration.PermitOtherwiseAsync(dim, LightState.On,
                    (level, transition, token) => run.Invoke([level, transition, token])),
            ["PermitDynamicAsync"] = (configuration, _, run) =>
                configuration.PermitDynamicAsync(LightTrigger.Dim, () => LightState.On,
                    token => run.Invoke([token])),
            ["PermitDynamicAsync receiving the transition"] = (configuration, _, run) =>
                configuration.PermitDynamicAsync(LightTrigger.Dim, () => LightState.On,
                    (transition, token) => run.Invoke([transition, token])),
            ["PermitDynamicAsync receiving the payload"] = (configuration, dim, run) =>
                configuration.PermitDynamicAsync(dim, _ => LightState.On,
                    (level, token) => run.Invoke([level, token])),
            ["PermitDynamicAsync receiving the payload and transition"] = (configuration, dim, run) =>
                configuration.PermitDynamicAsync(dim, _ => LightState.On,
                    (level, transition, token) => run.Invoke([level, transition, token])),
            ["InternalTransitionAsync"] = (configuration, _, run) =>
                configuration.InternalTransitionAsync(LightTrigger.Dim, token => run.Invoke([token])),
            ["InternalTransitionAsync receiving the transition"] = (configuration, _, run) =>
                configuration.InternalTransitionAsync(LightTrigger.Dim,
                    (transition, token) => run.Invoke([transition, token])),
            ["InternalTransitionAsync receiving the payload"] = (configuration, dim, run) =>
                configuration.InternalTransitionAsync(dim, (level, token) => run.Invoke([level, token])),
            ["InternalTransitionAsync receiving the payload and transition"] = (configuration, dim, run) =>
                configuration.InternalTransitionAsync(dim,
                    (level, transition, token) => run.Invoke([level, transition, token])),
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
            using var cts = new CancellationTokenSource();

            var (_, withTokenOnly) = await FireAndRecord(method, cts.Token);
            var (transition, withTransition) = await FireAndRecord($"{method} receiving the transition", cts.Token);
            var (_, withPayload) = await FireAndRecord($"{method} receiving the payload", cts.Token);
            var (last, withBoth) = await FireAndRecord($"{method} receiving the payload and transition", cts.Token);

            withTokenOnly.ShouldBe([cts.Token]);
            withTransition.ShouldBe([transition, cts.Token]);
            withPayload.ShouldBe([40, cts.Token]);
            withBoth.ShouldBe([40, last, cts.Token]);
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

    public class AsyncGuards : StateMachineFixture
    {
        // Each registers a guarded reaction to Dim in Off, and says what its guard and its action should receive, and what
        // Fire names when it refuses the trigger.
        private static readonly Dictionary<string, GuardedCase> Cases = new()
        {
            ["PermitIfAsync, async guard"] = new(
                "token", null, "one of its guards",
                (configuration, _, guard, _) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, token => Task.FromResult(guard.Invoke([token])))),
            ["PermitIfAsync, async guard, sync action"] = new(
                "token", "", "one of its guards",
                (configuration, _, guard, action) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, token => Task.FromResult(guard.Invoke([token])),
                        () => action.Invoke([]))),
            ["PermitIfAsync, async guard, async action"] = new(
                "token", "token", "one of its guards",
                (configuration, _, guard, action) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, token => Task.FromResult(guard.Invoke([token])),
                        token => RunAsync(action, [token]))),
            ["PermitIfAsync, sync guard, async action"] = new(
                "", "token", "its transition action",
                (configuration, _, guard, action) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, () => guard.Invoke([]),
                        token => RunAsync(action, [token]))),
            ["PermitIfAsync, async guard, sync action, with transition"] = new(
                "token", "transition", "one of its guards",
                (configuration, _, guard, action) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, token => Task.FromResult(guard.Invoke([token])),
                        transition => action.Invoke([transition]))),
            ["PermitIfAsync, async guard, async action, with transition"] = new(
                "token", "transition, token", "one of its guards",
                (configuration, _, guard, action) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, token => Task.FromResult(guard.Invoke([token])),
                        (transition, token) => RunAsync(action, [transition, token]))),
            ["PermitIfAsync, sync guard, async action, with transition"] = new(
                "", "transition, token", "its transition action",
                (configuration, _, guard, action) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, () => guard.Invoke([]),
                        (transition, token) => RunAsync(action, [transition, token]))),
            ["PermitIfAsync, async guard, with payload"] = new(
                "payload, token", null, "one of its guards",
                (configuration, dim, guard, _) =>
                    configuration.PermitIfAsync(dim, LightState.On, (level, token) => Task.FromResult(guard.Invoke([level, token])))),
            ["PermitIfAsync, async guard, sync action, with payload"] = new(
                "payload, token", "payload", "one of its guards",
                (configuration, dim, guard, action) =>
                    configuration.PermitIfAsync(dim, LightState.On, (level, token) => Task.FromResult(guard.Invoke([level, token])),
                        level => action.Invoke([level]))),
            ["PermitIfAsync, async guard, async action, with payload"] = new(
                "payload, token", "payload, token", "one of its guards",
                (configuration, dim, guard, action) =>
                    configuration.PermitIfAsync(dim, LightState.On, (level, token) => Task.FromResult(guard.Invoke([level, token])),
                        (level, token) => RunAsync(action, [level, token]))),
            ["PermitIfAsync, sync guard, async action, with payload"] = new(
                "payload", "payload, token", "its transition action",
                (configuration, dim, guard, action) =>
                    configuration.PermitIfAsync(dim, LightState.On, level => guard.Invoke([level]),
                        (level, token) => RunAsync(action, [level, token]))),
            ["PermitIfAsync, async guard, sync action, with payload and transition"] = new(
                "payload, token", "payload, transition", "one of its guards",
                (configuration, dim, guard, action) =>
                    configuration.PermitIfAsync(dim, LightState.On, (level, token) => Task.FromResult(guard.Invoke([level, token])),
                        (level, transition) => action.Invoke([level, transition]))),
            ["PermitIfAsync, async guard, async action, with payload and transition"] = new(
                "payload, token", "payload, transition, token", "one of its guards",
                (configuration, dim, guard, action) =>
                    configuration.PermitIfAsync(dim, LightState.On, (level, token) => Task.FromResult(guard.Invoke([level, token])),
                        (level, transition, token) => RunAsync(action, [level, transition, token]))),
            ["PermitIfAsync, sync guard, async action, with payload and transition"] = new(
                "payload", "payload, transition, token", "its transition action",
                (configuration, dim, guard, action) =>
                    configuration.PermitIfAsync(dim, LightState.On, level => guard.Invoke([level]),
                        (level, transition, token) => RunAsync(action, [level, transition, token]))),
            ["PermitReentryIfAsync, async guard"] = new(
                "token", null, "one of its guards",
                (configuration, _, guard, _) =>
                    configuration.PermitReentryIfAsync(LightTrigger.Dim, token => Task.FromResult(guard.Invoke([token])))),
            ["PermitReentryIfAsync, async guard, with payload"] = new(
                "payload, token", null, "one of its guards",
                (configuration, dim, guard, _) =>
                    configuration.PermitReentryIfAsync(dim, (level, token) => Task.FromResult(guard.Invoke([level, token])))),
            ["InternalTransitionIfAsync, async guard"] = new(
                "token", null, "one of its guards",
                (configuration, _, guard, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, token => Task.FromResult(guard.Invoke([token])))),
            ["InternalTransitionIfAsync, async guard, sync action"] = new(
                "token", "", "one of its guards",
                (configuration, _, guard, action) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, token => Task.FromResult(guard.Invoke([token])),
                        () => action.Invoke([]))),
            ["InternalTransitionIfAsync, async guard, async action"] = new(
                "token", "token", "one of its guards",
                (configuration, _, guard, action) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, token => Task.FromResult(guard.Invoke([token])),
                        token => RunAsync(action, [token]))),
            ["InternalTransitionIfAsync, sync guard, async action"] = new(
                "", "token", "its internal action",
                (configuration, _, guard, action) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, () => guard.Invoke([]),
                        token => RunAsync(action, [token]))),
            ["InternalTransitionIfAsync, async guard, sync action, with transition"] = new(
                "token", "transition", "one of its guards",
                (configuration, _, guard, action) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, token => Task.FromResult(guard.Invoke([token])),
                        transition => action.Invoke([transition]))),
            ["InternalTransitionIfAsync, async guard, async action, with transition"] = new(
                "token", "transition, token", "one of its guards",
                (configuration, _, guard, action) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, token => Task.FromResult(guard.Invoke([token])),
                        (transition, token) => RunAsync(action, [transition, token]))),
            ["InternalTransitionIfAsync, sync guard, async action, with transition"] = new(
                "", "transition, token", "its internal action",
                (configuration, _, guard, action) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, () => guard.Invoke([]),
                        (transition, token) => RunAsync(action, [transition, token]))),
            ["InternalTransitionIfAsync, async guard, with payload"] = new(
                "payload, token", null, "one of its guards",
                (configuration, dim, guard, _) =>
                    configuration.InternalTransitionIfAsync(dim, (level, token) => Task.FromResult(guard.Invoke([level, token])))),
            ["InternalTransitionIfAsync, async guard, sync action, with payload"] = new(
                "payload, token", "payload", "one of its guards",
                (configuration, dim, guard, action) =>
                    configuration.InternalTransitionIfAsync(dim, (level, token) => Task.FromResult(guard.Invoke([level, token])),
                        level => action.Invoke([level]))),
            ["InternalTransitionIfAsync, async guard, async action, with payload"] = new(
                "payload, token", "payload, token", "one of its guards",
                (configuration, dim, guard, action) =>
                    configuration.InternalTransitionIfAsync(dim, (level, token) => Task.FromResult(guard.Invoke([level, token])),
                        (level, token) => RunAsync(action, [level, token]))),
            ["InternalTransitionIfAsync, sync guard, async action, with payload"] = new(
                "payload", "payload, token", "its internal action",
                (configuration, dim, guard, action) =>
                    configuration.InternalTransitionIfAsync(dim, level => guard.Invoke([level]),
                        (level, token) => RunAsync(action, [level, token]))),
            ["InternalTransitionIfAsync, async guard, sync action, with payload and transition"] = new(
                "payload, token", "payload, transition", "one of its guards",
                (configuration, dim, guard, action) =>
                    configuration.InternalTransitionIfAsync(dim, (level, token) => Task.FromResult(guard.Invoke([level, token])),
                        (level, transition) => action.Invoke([level, transition]))),
            ["InternalTransitionIfAsync, async guard, async action, with payload and transition"] = new(
                "payload, token", "payload, transition, token", "one of its guards",
                (configuration, dim, guard, action) =>
                    configuration.InternalTransitionIfAsync(dim, (level, token) => Task.FromResult(guard.Invoke([level, token])),
                        (level, transition, token) => RunAsync(action, [level, transition, token]))),
            ["InternalTransitionIfAsync, sync guard, async action, with payload and transition"] = new(
                "payload", "payload, transition, token", "its internal action",
                (configuration, dim, guard, action) =>
                    configuration.InternalTransitionIfAsync(dim, level => guard.Invoke([level]),
                        (level, transition, token) => RunAsync(action, [level, transition, token]))),
        };

        public static TheoryData<string> Methods => [.. Cases.Keys];

        [Theory]
        [MemberData(nameof(Methods))]
        public async Task Should_Give_The_Guard_And_The_Action_What_Their_Kind_Receives(string method)
        {
            using var cts = new CancellationTokenSource();
            var (machine, dim, guards, actions) = CreateGuardedLight(method, isPermitted: true);

            var transition = await machine.FireAsync(dim, 40, cts.Token);

            Describe(guards.ShouldHaveSingleItem(), transition, cts.Token).ShouldBe(Cases[method].GuardReceives);
            actions.Select(arguments => Describe(arguments, transition, cts.Token)).SingleOrDefault().ShouldBe(Cases[method].ActionReceives);
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public async Task Should_Run_No_Action_When_The_Guard_Fails(string method)
        {
            var (machine, dim, guards, actions) = CreateGuardedLight(method, isPermitted: false);

            var transition = await machine.FireAsync(dim, 40, TestContext.Current.CancellationToken);

            transition.Kind.ShouldBe(TransitionKind.Blocked);
            guards.Count.ShouldBe(1);
            actions.ShouldBeEmpty();
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Stop_Fire_And_Name_What_Is_Async(string method)
        {
            var (machine, dim, _, actions) = CreateGuardedLight(method, isPermitted: true);

            var fire = () => machine.Fire(dim, 40);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                $"Trigger 'Dim' needs async work in state 'Off', so Fire cannot run it: {Cases[method].AsyncPart} is async. " +
                "No action has run and the state is unchanged. Use FireAsync instead.");

            machine.State.ShouldBe(LightState.Off);
            actions.ShouldBeEmpty();
        }

        [Fact]
        public async Task Should_Run_With_Synchronous_Ones_In_Registration_Order_Until_One_Passes()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .PermitIfAsync(LightTrigger.Toggle, LightState.Broken, _ => LogAroundAWait(log, "first", false))
                .PermitIf(LightTrigger.Toggle, LightState.Broken, () => Log(log, "second", false))
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => LogAroundAWait(log, "third", true))
                .PermitIfAsync(LightTrigger.Toggle, LightState.Broken, _ => LogAroundAWait(log, "fourth", true));

            var transition = await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            transition.Destination.ShouldBe(LightState.On);
            transition.FailedGuards.ShouldBeEmpty();
            log.ShouldBe(["first starts", "first ends", "second", "third starts", "third ends", "exit"]);
        }

        [Fact]
        public async Task Should_Not_Run_When_An_Earlier_Synchronous_Guard_Passes()
        {
            var log = new List<string>();
            var machine = CreateLightWithASynchronousGuardBeforeAnAsyncOne(log);

            var transition = await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            transition.Destination.ShouldBe(LightState.On);
            log.ShouldBe(["synchronous guard"]);
        }

        [Fact]
        public async Task Should_Hold_Back_The_Firing_While_One_Waits()
        {
            var waiting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var exits = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).OnExit(() => exits++).PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => waiting.Task);

            var firing = machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            firing.IsCompleted.ShouldBeFalse();
            exits.ShouldBe(0);

            waiting.SetResult(true);
            await firing;

            exits.ShouldBe(1);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Block_The_Trigger_And_Notify_It_When_None_Passes()
        {
            var blocked = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => LogAroundAWait([], "", false), "the bulb must be fitted")
                .PermitReentryIf(LightTrigger.Toggle, () => false, "the switch must be reset")
                .InternalTransitionIfAsync(LightTrigger.Toggle, _ => LogAroundAWait([], "", false), "the power must be on");

            using var subscription = machine.Blocked.Subscribe(blocked.Add);

            var transition = await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            transition.Kind.ShouldBe(TransitionKind.Blocked);
            transition.FailedGuards.ShouldBe(["the bulb must be fitted", "the switch must be reset", "the power must be on"]);
            blocked.ShouldHaveSingleItem().ShouldBeSameAs(transition);
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public async Task Should_Use_The_Fallback_When_None_Passes()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitOtherwise(LightTrigger.Toggle, LightState.Broken)
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => LogAroundAWait([], "", false));

            var transition = await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            transition.Destination.ShouldBe(LightState.Broken);
        }

        [Theory]
        [InlineData(AsyncActions.FailurePoint.BeforeATaskExists)]
        [InlineData(AsyncActions.FailurePoint.BeforeWaiting)]
        [InlineData(AsyncActions.FailurePoint.AfterWaiting)]
        public async Task Should_Leave_The_State_Unchanged_And_Run_Nothing_Else_When_One_Fails(AsyncActions.FailurePoint point)
        {
            var failure = new TimeoutException();
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => FailToDecide(failure, point))
                .PermitIf(LightTrigger.Toggle, LightState.Broken, () => Log(log, "second guard", true))
                .Permit(LightTrigger.Break, LightState.Broken);

            var firing = machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<TimeoutException>(() => firing)).ShouldBeSameAs(failure);
            machine.State.ShouldBe(LightState.Off);
            log.ShouldBeEmpty();
            machine.Fire(LightTrigger.Break).Kind.ShouldBe(TransitionKind.Transitioned);
        }

        [Fact]
        public async Task Should_Fail_The_Firing_When_One_Returns_Null_Instead_Of_A_Task()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            // Returns null deliberately: the null check is the behaviour under test.
            machine.Configure(LightState.Off).PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => null!, "the bulb must be fitted");

            var firing = machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<InvalidOperationException>(() => firing)).Message.ShouldBe(
                "Trigger 'Toggle' failed in state 'Off': the async guard 'the bulb must be fitted' returned null instead of a task. " +
                "Return the task to wait for, or Task.FromResult when there is none.");

            machine.State.ShouldBe(LightState.Off);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Not_Fire_A_Trigger_Before_Or_After_Waiting(FiringMember member)
        {
            var failures = new List<string?>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.Break, LightState.Broken)
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, async _ =>
                {
                    failures.Add((await Record.ExceptionAsync(() => FireThrough(member, machine, LightTrigger.Break)))?.Message);
                    await new NewThread();
                    failures.Add((await Record.ExceptionAsync(() => FireThrough(member, machine, LightTrigger.Break)))?.Message);

                    return true;
                });

            await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            const string refused = "Trigger 'Break' cannot be fired from a guard or a destination function: " +
                "they decide what a trigger does and must not fire one. Fire it from an action, where it is queued.";

            failures.ShouldBe([refused, refused]);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Not_Run_A_Query_Before_Or_After_Waiting()
        {
            var failures = new List<string?>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.Break, LightState.Broken)
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, async _ =>
                {
                    failures.Add(Record.Exception(() => machine.EvaluateTrigger(LightTrigger.Break))?.Message);
                    await new NewThread();
                    failures.Add(Record.Exception(() => machine.EvaluateTrigger(LightTrigger.Break))?.Message);

                    return true;
                });

            await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            const string refused = "Triggers cannot be evaluated from a guard or a destination function: " +
                "they decide what a trigger does and must not ask about one. Evaluate triggers from an action or a subscriber.";

            failures.ShouldBe([refused, refused]);
        }

        [Fact]
        public async Task Should_Refuse_Triggers_From_Work_That_Was_Not_Awaited_Only_Until_The_Guards_Finish()
        {
            var results = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var work = Task.CompletedTask;
            var guardFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var refused = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            machine.Configure(LightState.Off)
                .OnExitAsync(async _ =>
                {
                    guardFinished.SetResult();
                    await work;
                })
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, async token =>
                {
                    work = Task.Run(FireTwice, token);
                    await refused.Task;

                    return true;
                });

            machine.Configure(LightState.On).Permit(LightTrigger.Break, LightState.Broken);

            await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            results.ShouldBe(["InvalidOperationException", "Queued"]);
            machine.State.ShouldBe(LightState.Broken);

            async Task FireTwice()
            {
                results.Add(Record.Exception(() => machine.Fire(LightTrigger.Break))?.GetType().Name ?? "accepted");
                refused.SetResult();
                await guardFinished.Task;
                results.Add(machine.Fire(LightTrigger.Break).Kind.ToString());
            }
        }

        [Fact]
        public void Should_Stop_Fire_Before_Any_Guard_Even_When_An_Earlier_One_Would_Pass()
        {
            var log = new List<string>();
            var machine = CreateLightWithASynchronousGuardBeforeAnAsyncOne(log);

            var fire = () => machine.Fire(LightTrigger.Toggle);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Toggle' needs async work in state 'Off', so Fire cannot run it: one of its guards is async. " +
                "No action has run and the state is unchanged. Use FireAsync instead.");

            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Stop_EvaluateTrigger_Before_Any_Guard_Even_When_An_Earlier_One_Would_Pass()
        {
            var log = new List<string>();
            var machine = CreateLightWithASynchronousGuardBeforeAnAsyncOne(log);

            var evaluate = () => machine.EvaluateTrigger(LightTrigger.Toggle);

            evaluate.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Toggle' cannot be evaluated without waiting in state 'Off': one of its guards is async. " +
                "Use EvaluateTriggerAsync instead.");

            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Stop_EvaluateTrigger_With_A_Payload()
        {
            var (machine, dim, guards, _) =
                CreateGuardedLight("PermitIfAsync, async guard, with payload", isPermitted: true);

            var evaluate = () => machine.EvaluateTrigger(dim, 40);

            evaluate.ShouldThrow<InvalidOperationException>().Message.ShouldStartWith(
                "Trigger 'Dim' cannot be evaluated without waiting in state 'Off'");

            guards.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Stop_EvaluateTriggers_Before_Any_Guard_When_One_Trigger_Of_The_State_Has_One()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => Log(log, "synchronous guard", true))
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => LogAroundAWait(log, "async guard", true));

            var evaluate = () => machine.EvaluateTriggers();

            evaluate.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Toggle' cannot be evaluated without waiting in state 'Off': one of its guards is async. " +
                "Use EvaluateTriggersAsync instead.");

            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Not_Stop_What_Runs_No_Async_Guard()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.SwitchOn, LightState.On)
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true));

            machine.Configure(LightState.On)
                .OnExitAsync(_ => Task.CompletedTask)
                .PermitIfAsync(LightTrigger.Break, LightState.Broken, () => true, _ => Task.CompletedTask);

            machine.EvaluateTrigger(LightTrigger.SwitchOn).Status.ShouldBe(TriggerStatus.Permitted);
            machine.Fire(LightTrigger.SwitchOn).Kind.ShouldBe(TransitionKind.Transitioned);
            machine.EvaluateTriggers().ShouldHaveSingleItem().Status.ShouldBe(TriggerStatus.Permitted);
        }

        [Fact]
        public void Should_Report_A_Trigger_From_A_Source_On_Errors()
        {
            var failures = new List<StateMachineError<LightState, LightTrigger>>();
            var machine = CreateLightWithASynchronousGuardBeforeAnAsyncOne([]);
            using var watching = machine.Errors.Subscribe(failures.Add);

            using var input = machine.FireFrom(Observable.Return(LightTrigger.Toggle));

            failures.ShouldHaveSingleItem().Exception.Message.ShouldBe(
                "Trigger 'Toggle' needs async work in state 'Off', so Fire cannot run it: one of its guards is async. " +
                "No action has run and the state is unchanged. Use FireAsync instead.");
        }

        [Theory]
        [InlineData(LightState.Off)]
        [InlineData(LightState.Broken)]
        public void Should_Stop_Subscribing_To_Trigger_Evaluations_In_Whichever_State_It_Is(LightState state)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(state).PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true));

            Action subscribe = () => machine.TriggerEvaluations.Subscribe(_ => { });

            subscribe.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "TriggerEvaluations cannot be subscribed to: this machine has an async guard, " +
                "and the stream runs guards without waiting for them. Call EvaluateTriggersAsync after FireAsync instead.");
        }

        private delegate void GuardedRegistration(StateConfiguration<LightState, LightTrigger> configuration,
            TriggerWithPayload<LightTrigger, int> dim, Func<object[], bool> guard, Action<object[]> action);

        private sealed record GuardedCase(string GuardReceives, string? ActionReceives, string AsyncPart, GuardedRegistration Register);

        private static (StateMachine<LightState, LightTrigger> Machine, TriggerWithPayload<LightTrigger, int> Dim, List<object[]> Guards,
            List<object[]> Actions) CreateGuardedLight(string method, bool isPermitted)
        {
            var guards = new List<object[]>();
            var actions = new List<object[]>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            Cases[method].Register.Invoke(machine.Configure(LightState.Off), dim, arguments =>
            {
                guards.Add(arguments);

                return isPermitted;
            }, actions.Add);

            return (machine, dim, guards, actions);
        }

        private static StateMachine<LightState, LightTrigger> CreateLightWithASynchronousGuardBeforeAnAsyncOne(List<string> log)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Toggle, LightState.On, () => Log(log, "synchronous guard", true))
                .PermitIfAsync(LightTrigger.Toggle, LightState.Broken, _ => LogAroundAWait(log, "async guard", true));

            return machine;
        }

        // Names each argument, and the value itself when it is not the one expected.
        internal static string Describe(object[] arguments, Transition<LightState, LightTrigger> transition, CancellationToken token)
        {
            return string.Join(", ", arguments.Select(argument => argument switch
            {
                40 => "payload",
                CancellationToken received when received == token => "token",
                _ when ReferenceEquals(argument, transition) => "transition",
                _ => $"unexpected {argument}"
            }));
        }

        private static Task RunAsync(Action<object[]> action, object[] arguments)
        {
            action.Invoke(arguments);

            return Task.CompletedTask;
        }

        internal static bool Log(List<string> log, string guard, bool result)
        {
            log.Add(guard);

            return result;
        }

        internal static async Task<bool> LogAroundAWait(List<string> log, string guard, bool result)
        {
            log.Add($"{guard} starts");
            await Task.Yield();
            log.Add($"{guard} ends");

            return result;
        }

        private static async Task<bool> FailToDecideAfter(Task failing)
        {
            await failing;

            return true;
        }

        // Not async, so that an exception thrown before a task exists leaves the guard itself.
        private static Task<bool> FailToDecide(Exception failure, AsyncActions.FailurePoint point)
        {
            return FailToDecideAfter(AsyncActions.Fail(failure, point));
        }
    }

    public class AsyncDestinations : StateMachineFixture
    {
        [Fact]
        public async Task Should_Run_One_Once_After_The_Guards_And_Before_Any_Action()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .PermitDynamicIfAsync(LightTrigger.Toggle, _ => SelectAfterAWait(log, "first", LightState.Broken),
                    () => AsyncGuards.Log(log, "first guard", false))
                .PermitDynamicIfAsync(LightTrigger.Toggle, _ => SelectAfterAWait(log, "second", LightState.On),
                    _ => AsyncGuards.LogAroundAWait(log, "second guard", true), () => log.Add("transition action"));

            machine.Configure(LightState.On).OnEntry(() => log.Add("entry"));

            var transition = await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            transition.Destination.ShouldBe(LightState.On);
            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            log.ShouldBe(
            [
                "first guard", "second guard starts", "second guard ends", "second starts", "second ends", "exit", "transition action",
                "entry"
            ]);
        }

        [Fact]
        public async Task Should_Hold_Back_The_Firing_While_One_Waits()
        {
            var waiting = new TaskCompletionSource<LightState>(TaskCreationOptions.RunContinuationsAsynchronously);
            var exits = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).OnExit(() => exits++).PermitDynamicAsync(LightTrigger.Toggle, _ => waiting.Task);

            var firing = machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            firing.IsCompleted.ShouldBeFalse();
            exits.ShouldBe(0);

            waiting.SetResult(LightState.On);
            await firing;

            exits.ShouldBe(1);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Reenter_The_State_When_One_Selects_It()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitDynamicAsync(LightTrigger.Toggle, _ => Task.FromResult(LightState.Off));

            var transition = await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            transition.Kind.ShouldBe(TransitionKind.Reentered);
        }

        [Fact]
        public async Task Should_Accept_A_State_That_Is_Listed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitDynamicAsync(LightTrigger.Toggle, _ => Task.FromResult(LightState.On),
                possibleDestinations: [LightState.On, LightState.Broken]);

            await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Fail_The_Firing_Before_Any_Action_When_One_Selects_A_State_That_Is_Not_Listed()
        {
            var exits = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).OnExit(() => exits++).PermitDynamicAsync(LightTrigger.Toggle,
                _ => Task.FromResult(LightState.Broken), possibleDestinations: [LightState.On]);

            var firing = machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<InvalidOperationException>(() => firing)).Message.ShouldBe(
                "Trigger 'Toggle' cannot leave state 'Off': its destination function returned 'Broken', " +
                "which is not one of its possible destinations. Add 'Broken' to possibleDestinations, or correct the function.");

            machine.State.ShouldBe(LightState.Off);
            exits.ShouldBe(0);
        }

        [Fact]
        public async Task Should_Fail_The_Firing_Before_Any_Action_When_One_Selects_Null()
        {
            var exits = 0;
            var machine = new StateMachine<string, string>("off");

            // Selects null deliberately: the null check is the behaviour under test.
            machine.Configure("off").OnExit(() => exits++).PermitDynamicAsync("toggle", _ => Task.FromResult<string>(null!));

            var firing = machine.FireAsync("toggle", TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<InvalidOperationException>(() => firing)).Message.ShouldBe(
                "Trigger 'toggle' cannot leave state 'off': its destination function returned null. " +
                "Return a state from the function, or guard the registration with PermitDynamicIf so the trigger is blocked " +
                "when there is no destination.");

            machine.State.ShouldBe("off");
            exits.ShouldBe(0);
        }

        [Fact]
        public async Task Should_Fail_The_Firing_When_One_Returns_Null_Instead_Of_A_Task()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            // Returns null deliberately: the null check is the behaviour under test.
            machine.Configure(LightState.Off).PermitDynamicAsync(LightTrigger.Toggle, _ => null!);

            var firing = machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<InvalidOperationException>(() => firing)).Message.ShouldBe(
                "Trigger 'Toggle' failed in state 'Off': the async destination function returned null instead of a task. " +
                "Return the task to wait for, or Task.FromResult when there is none.");

            machine.State.ShouldBe(LightState.Off);
        }

        [Theory]
        [InlineData(AsyncActions.FailurePoint.BeforeATaskExists)]
        [InlineData(AsyncActions.FailurePoint.BeforeWaiting)]
        [InlineData(AsyncActions.FailurePoint.AfterWaiting)]
        public async Task Should_Leave_The_State_Unchanged_And_Run_No_Action_When_One_Fails(AsyncActions.FailurePoint point)
        {
            var failure = new TimeoutException();
            var exits = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => exits++)
                .PermitDynamicAsync(LightTrigger.Toggle, _ => FailToSelect(failure, point))
                .Permit(LightTrigger.Break, LightState.Broken);

            var firing = machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<TimeoutException>(() => firing)).ShouldBeSameAs(failure);
            machine.State.ShouldBe(LightState.Off);
            exits.ShouldBe(0);
            machine.Fire(LightTrigger.Break).Kind.ShouldBe(TransitionKind.Transitioned);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Not_Fire_A_Trigger_Before_Or_After_Waiting(FiringMember member)
        {
            var failures = new List<string?>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.Break, LightState.Broken)
                .PermitDynamicAsync(LightTrigger.Toggle, async _ =>
                {
                    failures.Add((await Record.ExceptionAsync(() => FireThrough(member, machine, LightTrigger.Break)))?.Message);
                    await new NewThread();
                    failures.Add((await Record.ExceptionAsync(() => FireThrough(member, machine, LightTrigger.Break)))?.Message);

                    return LightState.On;
                });

            await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            const string refused = "Trigger 'Break' cannot be fired from a guard or a destination function: " +
                "they decide what a trigger does and must not fire one. Fire it from an action, where it is queued.";

            failures.ShouldBe([refused, refused]);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Not_Run_A_Query_Before_Or_After_Waiting()
        {
            var failures = new List<string?>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.Break, LightState.Broken)
                .PermitDynamicAsync(LightTrigger.Toggle, async _ =>
                {
                    failures.Add(Record.Exception(() => machine.EvaluateTrigger(LightTrigger.Break))?.Message);
                    await new NewThread();
                    failures.Add(Record.Exception(() => machine.EvaluateTrigger(LightTrigger.Break))?.Message);

                    return LightState.On;
                });

            await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            const string refused = "Triggers cannot be evaluated from a guard or a destination function: " +
                "they decide what a trigger does and must not ask about one. Evaluate triggers from an action or a subscriber.";

            failures.ShouldBe([refused, refused]);
        }

        [Fact]
        public async Task Should_Let_An_Action_Fire_A_Trigger_After_One_Has_Waited()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => machine.Fire(LightTrigger.Break))
                .PermitDynamicAsync(LightTrigger.Toggle, _ => SelectAfterAWait([], "", LightState.On));

            machine.Configure(LightState.On).Permit(LightTrigger.Break, LightState.Broken);

            await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public void Should_Stop_Fire_Before_Any_Guard_Even_When_An_Earlier_Registration_Would_Apply()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Toggle, LightState.On, () => AsyncGuards.Log(log, "first guard", true))
                .PermitDynamicIfAsync(LightTrigger.Toggle, _ => SelectAfterAWait(log, "destination", LightState.Broken),
                    () => AsyncGuards.Log(log, "second guard", true));

            var fire = () => machine.Fire(LightTrigger.Toggle);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Toggle' needs async work in state 'Off', so Fire cannot run it: one of its destination functions is async. " +
                "No action has run and the state is unchanged. Use FireAsync instead.");

            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Not_Stop_Fire_For_Another_Trigger_Of_The_State()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamicAsync(LightTrigger.Toggle, _ => Task.FromResult(LightState.On))
                .PermitDynamic(LightTrigger.Break, () => LightState.Broken);

            machine.Fire(LightTrigger.Break);

            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public void Should_Not_Run_One_Or_Be_Stopped_When_Triggers_Are_Evaluated()
        {
            var log = new List<string>();
            var evaluations = new List<IReadOnlyList<TriggerEvaluation<LightTrigger>>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamicIfAsync(LightTrigger.Toggle, _ => SelectAfterAWait(log, "destination", LightState.On), () => true);

            using var subscription = machine.TriggerEvaluations.Subscribe(evaluations.Add);

            machine.EvaluateTrigger(LightTrigger.Toggle).Status.ShouldBe(TriggerStatus.Permitted);
            machine.EvaluateTriggers().ShouldHaveSingleItem().Status.ShouldBe(TriggerStatus.Permitted);
            evaluations.ShouldHaveSingleItem().ShouldHaveSingleItem().Status.ShouldBe(TriggerStatus.Permitted);
            log.ShouldBeEmpty();
        }

        private static async Task<LightState> SelectAfterAWait(List<string> log, string function, LightState destination)
        {
            log.Add($"{function} starts");
            await Task.Yield();
            log.Add($"{function} ends");

            return destination;
        }

        private static async Task<LightState> FailToSelectAfter(Task failing)
        {
            await failing;

            return LightState.On;
        }

        // Not async, so that an exception thrown before a task exists leaves the function itself.
        private static Task<LightState> FailToSelect(Exception failure, AsyncActions.FailurePoint point)
        {
            return FailToSelectAfter(AsyncActions.Fail(failure, point));
        }
    }

    public class Cancellation : StateMachineFixture
    {
        // Every function of the machine CreateLight makes, in the order they run. The first guard fails and the second passes.
        private static readonly string[] Steps =
            ["first guard", "second guard", "destination", "first exit", "second exit", "transition action", "first entry", "second entry"];

        public static TheoryData<string> StepsBeforeTheCommit => [.. Steps.TakeWhile(step => step != "first entry")];

        [Theory]
        [MemberData(nameof(StepsBeforeTheCommit))]
        public async Task Should_Leave_The_State_Unchanged_When_Cancelled_During_An_Async_Step_That_Stops(string step)
        {
            using var cts = new CancellationTokenSource();
            var log = new List<string>();
            var machine = CreateLight((name, token) => RunStepAsync(log, name, step, cts, token));

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Toggle, cts.Token));

            failure.ShouldBeOfType<OperationCanceledException>().CancellationToken.ShouldBe(cts.Token);
            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(StepsUpTo(step));
        }

        [Theory]
        [MemberData(nameof(StepsBeforeTheCommit))]
        public async Task Should_Leave_The_State_Unchanged_When_Cancelled_During_An_Async_Step_That_Ignores_It(string step)
        {
            using var cts = new CancellationTokenSource();
            var log = new List<string>();
            var machine = CreateLight((name, _) => RunStepAsync(log, name, step, cts, CancellationToken.None));

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Toggle, cts.Token));

            failure.ShouldBeOfType<OperationCanceledException>().CancellationToken.ShouldBe(cts.Token);
            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(StepsUpTo(step));
        }

        [Theory]
        [MemberData(nameof(StepsBeforeTheCommit))]
        public async Task Should_Leave_The_State_Unchanged_When_Cancelled_During_A_Synchronous_Step(string step)
        {
            using var cts = new CancellationTokenSource();
            var log = new List<string>();
            var machine = CreateSynchronousLight(name => RunStep(log, name, step, cts));

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Toggle, cts.Token));

            failure.ShouldBeOfType<OperationCanceledException>().CancellationToken.ShouldBe(cts.Token);
            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(StepsUpTo(step));
        }

        [Fact]
        public async Task Should_Stay_In_The_Destination_When_Cancelled_During_An_Entry_Action_That_Stops()
        {
            using var cts = new CancellationTokenSource();
            var log = new List<string>();
            var machine = CreateLight((name, token) => RunStepAsync(log, name, "first entry", cts, token));

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Toggle, cts.Token));

            failure.ShouldBeOfType<OperationCanceledException>();
            machine.State.ShouldBe(LightState.On);
            log.ShouldBe(StepsUpTo("first entry"));
        }

        [Fact]
        public async Task Should_Finish_As_Normal_When_Cancelled_During_An_Entry_Action_That_Ignores_It()
        {
            using var cts = new CancellationTokenSource();
            var log = new List<string>();
            var machine = CreateLight((name, _) => RunStepAsync(log, name, "first entry", cts, CancellationToken.None));

            var transition = await machine.FireAsync(LightTrigger.Toggle, cts.Token);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            machine.State.ShouldBe(LightState.On);
            log.ShouldBe(Steps);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Not_Run_A_Queued_Trigger_When_Cancelled_During_An_Entry_Action_That_Ignores_It(FiringMember member)
        {
            using var cts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntryAsync(_ => FireThrough(member, machine, LightTrigger.Break))
                .OnEntryAsync(_ => cts.CancelAsync())
                .Permit(LightTrigger.Break, LightState.Broken);

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.SwitchOn, cts.Token));

            failure.ShouldBeOfType<OperationCanceledException>().CancellationToken.ShouldBe(cts.Token);
            machine.State.ShouldBe(LightState.On);
            machine.Fire(LightTrigger.Break).Kind.ShouldBe(TransitionKind.Transitioned);
        }

        [Fact]
        public async Task Should_Cancel_The_Call_When_The_Trigger_Not_Started_Came_From_A_Source()
        {
            using var cts = new CancellationTokenSource();
            using var buttons = new Subject<LightTrigger>();
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => buttons.OnNext(LightTrigger.Break))
                .OnEntry(cts.Cancel)
                .Permit(LightTrigger.Break, LightState.Broken);

            using var watching = machine.Errors.Subscribe(errors.Add);
            using var input = machine.FireFrom(buttons);

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.SwitchOn, cts.Token));

            failure.ShouldBeOfType<OperationCanceledException>();
            errors.ShouldBeEmpty();
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Report_The_Failure_When_Cancelled_While_A_Trigger_From_A_Source_Runs()
        {
            using var cts = new CancellationTokenSource();
            using var buttons = new Subject<LightTrigger>();
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => buttons.OnNext(LightTrigger.Break))
                .OnExit(cts.Cancel)
                .Permit(LightTrigger.Break, LightState.Broken);

            using var watching = machine.Errors.Subscribe(errors.Add);
            using var input = machine.FireFrom(buttons);

            var transition = await machine.FireAsync(LightTrigger.SwitchOn, cts.Token);

            transition.Destination.ShouldBe(LightState.On);
            errors.ShouldHaveSingleItem().Exception.ShouldBeOfType<OperationCanceledException>();
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Not_Run_An_Internal_Action_When_Cancelled_During_The_Guard()
        {
            using var cts = new CancellationTokenSource();
            var runs = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).InternalTransitionIf(LightTrigger.Flicker, () => CancelAnd(cts, true), () => runs++);

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Flicker, cts.Token));

            failure.ShouldBeOfType<OperationCanceledException>();
            runs.ShouldBe(0);
        }

        [Fact]
        public async Task Should_Cancel_An_Internal_Transition_Without_An_Action_When_Cancelled_During_The_Guard()
        {
            using var cts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).InternalTransitionIf(LightTrigger.Flicker, () => CancelAnd(cts, true));

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Flicker, cts.Token));

            failure.ShouldBeOfType<OperationCanceledException>();
        }

        [Fact]
        public async Task Should_Finish_An_Internal_Transition_When_Its_Action_Ignores_The_Cancellation()
        {
            using var cts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).InternalTransitionAsync(LightTrigger.Flicker, _ => cts.CancelAsync());

            var transition = await machine.FireAsync(LightTrigger.Flicker, cts.Token);

            transition.Kind.ShouldBe(TransitionKind.Internal);
        }

        [Fact]
        public async Task Should_Block_The_Trigger_When_The_Last_Guard_Ignores_The_Cancellation_And_Fails()
        {
            using var cts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.Toggle, LightState.On, () => CancelAnd(cts, false), "the power is on");

            var transition = await machine.FireAsync(LightTrigger.Toggle, cts.Token);

            transition.Kind.ShouldBe(TransitionKind.Blocked);
            transition.FailedGuards.ShouldBe(["the power is on"]);
        }

        [Fact]
        public async Task Should_Not_Use_The_Fallback_When_The_Last_Guard_Ignores_The_Cancellation_And_Fails()
        {
            using var cts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Toggle, LightState.On, () => CancelAnd(cts, false))
                .PermitOtherwise(LightTrigger.Toggle, LightState.Broken);

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Toggle, cts.Token));

            failure.ShouldBeOfType<OperationCanceledException>();
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public async Task Should_Report_The_Cancellation_Rather_Than_A_State_That_Is_Not_Listed()
        {
            using var cts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.Toggle, () => CancelAnd(cts, LightState.Broken),
                possibleDestinations: [LightState.On]);

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Toggle, cts.Token));

            failure.ShouldBeOfType<OperationCanceledException>();
        }

        [Fact]
        public async Task Should_Throw_The_Same_Exception_That_An_Action_Threw()
        {
            using var cts = new CancellationTokenSource();
            OperationCanceledException? thrown = null;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.Toggle, LightState.On)
                .OnExitAsync(async token =>
                {
                    await cts.CancelAsync();
                    thrown = new OperationCanceledException("The save was abandoned.", token);

                    throw thrown;
                });

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Toggle, cts.Token));

            failure.ShouldNotBeNull();
            failure.ShouldBeSameAs(thrown);
        }

        [Fact]
        public async Task Should_Accept_The_Next_Call_After_A_Cancelled_One()
        {
            using var cts = new CancellationTokenSource();
            var log = new List<string>();
            var machine = CreateSynchronousLight(name => RunStep(log, name, "first exit", cts));
            await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Toggle, cts.Token));

            var transition = await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Fail_The_Outermost_Call_When_The_Token_Of_A_Queued_Trigger_Is_Cancelled_Before_Its_Turn(
            FiringMember outermost)
        {
            using var queuedCts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => machine.FireAsync(LightTrigger.Break, queuedCts.Token))
                .OnEntry(() => machine.Fire(LightTrigger.SwitchOff))
                .OnEntry(queuedCts.Cancel)
                .Permit(LightTrigger.Break, LightState.Broken)
                .Permit(LightTrigger.SwitchOff, LightState.Off);

            var failure = await Record.ExceptionAsync(() => FireThrough(outermost, machine, LightTrigger.SwitchOn));

            failure.ShouldBeOfType<OperationCanceledException>().CancellationToken.ShouldBe(queuedCts.Token);
            machine.State.ShouldBe(LightState.On);
        }

        [Theory]
        [MemberData(nameof(StepsBeforeTheCommit))]
        public void Should_Fail_The_Outermost_Fire_When_The_Token_Of_A_Queued_Trigger_Is_Cancelled_During_It(string step)
        {
            using var queuedCts = new CancellationTokenSource();
            var log = new List<string>();
            var machine = CreateSynchronousLight(name => RunStep(log, name, step, queuedCts));
            QueueToggleBehindReset(machine, queuedCts.Token);

            var failure = Record.Exception(() => machine.Fire(LightTrigger.Reset));

            failure.ShouldBeOfType<OperationCanceledException>().CancellationToken.ShouldBe(queuedCts.Token);
            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(StepsUpTo(step));
        }

        [Theory]
        [MemberData(nameof(StepsBeforeTheCommit))]
        public async Task Should_Fail_The_Outermost_FireAsync_When_The_Token_Of_A_Queued_Trigger_Is_Cancelled_During_It(string step)
        {
            using var outerCts = new CancellationTokenSource();
            using var queuedCts = new CancellationTokenSource();
            var log = new List<string>();
            var machine = CreateLight((name, token) => RunStepAsync(log, name, step, queuedCts, token));
            QueueToggleBehindReset(machine, queuedCts.Token);

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Reset, outerCts.Token));

            failure.ShouldBeOfType<OperationCanceledException>();
            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(StepsUpTo(step));
        }

        [Theory]
        [MemberData(nameof(StepsBeforeTheCommit))]
        public async Task Should_Stop_A_Queued_Trigger_With_Its_Own_Token_When_The_Outer_One_Is_Cancelled(string step)
        {
            using var outerCts = new CancellationTokenSource();
            using var queuedCts = new CancellationTokenSource();
            var log = new List<string>();
            var machine = CreateLight((name, token) => RunStepAsync(log, name, step, outerCts, token));
            QueueToggleBehindReset(machine, queuedCts.Token);

            var failure = await Record.ExceptionAsync(() => machine.FireAsync(LightTrigger.Reset, outerCts.Token));

            failure.ShouldBeOfType<OperationCanceledException>();
            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(StepsUpTo(step));
        }

        [Fact]
        public async Task Should_Give_A_Queued_Trigger_The_Only_Token_There_Is()
        {
            using var cts = new CancellationTokenSource();

            (await GetTokenOfQueuedTrigger(cts.Token, CancellationToken.None)).ShouldBe(cts.Token);
            (await GetTokenOfQueuedTrigger(CancellationToken.None, cts.Token)).ShouldBe(cts.Token);
            (await GetTokenOfQueuedTrigger(cts.Token, cts.Token)).ShouldBe(cts.Token);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Run_The_Triggers_Behind_When_The_Token_Of_A_Queued_Trigger_Is_Cancelled_After_Its_Commit(
            FiringMember outermost)
        {
            using var queuedCts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => machine.FireAsync(LightTrigger.Break, queuedCts.Token))
                .OnEntry(() => machine.Fire(LightTrigger.Reset))
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Broken).OnEntry(queuedCts.Cancel).Permit(LightTrigger.Reset, LightState.Off);

            await FireThrough(outermost, machine, LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Report_The_Failure_When_The_Outermost_Trigger_Came_From_A_Source()
        {
            using var queuedCts = new CancellationTokenSource();
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => machine.FireAsync(LightTrigger.Break, queuedCts.Token))
                .OnEntry(queuedCts.Cancel)
                .Permit(LightTrigger.Break, LightState.Broken);

            using var watching = machine.Errors.Subscribe(errors.Add);
            using var input = machine.FireFrom(Observable.Return(LightTrigger.SwitchOn));

            var error = errors.ShouldHaveSingleItem();
            error.Trigger.ShouldBe(LightTrigger.Break);
            error.Exception.ShouldBeOfType<OperationCanceledException>();
            machine.State.ShouldBe(LightState.On);
        }

        private static IEnumerable<string> StepsUpTo(string step)
        {
            return Steps.Take(Array.IndexOf(Steps, step) + 1);
        }

        private static StateMachine<LightState, LightTrigger> CreateLight(Func<string, CancellationToken, Task> runStep)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExitAsync(token => runStep.Invoke("first exit", token))
                .OnExitAsync(token => runStep.Invoke("second exit", token))
                .PermitIfAsync(LightTrigger.Toggle, LightState.Broken, token => After(runStep.Invoke("first guard", token), false))
                .PermitDynamicIfAsync(LightTrigger.Toggle, token => After(runStep.Invoke("destination", token), LightState.On),
                    token => After(runStep.Invoke("second guard", token), true),
                    token => runStep.Invoke("transition action", token));

            machine.Configure(LightState.On)
                .OnEntryAsync(token => runStep.Invoke("first entry", token))
                .OnEntryAsync(token => runStep.Invoke("second entry", token));

            return machine;
        }

        private static StateMachine<LightState, LightTrigger> CreateSynchronousLight(Action<string> runStep)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => runStep.Invoke("first exit"))
                .OnExit(() => runStep.Invoke("second exit"))
                .PermitIf(LightTrigger.Toggle, LightState.Broken, () => Decide("first guard", false))
                .PermitDynamicIf(LightTrigger.Toggle, () => Decide("destination", LightState.On), () => Decide("second guard", true),
                    () => runStep.Invoke("transition action"));

            machine.Configure(LightState.On)
                .OnEntry(() => runStep.Invoke("first entry"))
                .OnEntry(() => runStep.Invoke("second entry"));

            return machine;

            TResult Decide<TResult>(string step, TResult result)
            {
                runStep.Invoke(step);

                return result;
            }
        }

        // Reset is handled without leaving Off, so only the steps of Toggle are logged.
        private static void QueueToggleBehindReset(StateMachine<LightState, LightTrigger> machine, CancellationToken token)
        {
            machine.Configure(LightState.Off)
                .InternalTransition(LightTrigger.Reset, () => _ = machine.FireAsync(LightTrigger.Toggle, token));
        }

        private static async Task<CancellationToken> GetTokenOfQueuedTrigger(CancellationToken outer, CancellationToken queued)
        {
            var received = CancellationToken.None;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .InternalTransition(LightTrigger.Reset, () => _ = machine.FireAsync(LightTrigger.Toggle, queued))
                .InternalTransitionAsync(LightTrigger.Toggle, token =>
                {
                    received = token;

                    return Task.CompletedTask;
                });

            await machine.FireAsync(LightTrigger.Reset, outer);

            return received;
        }

        // Cancels during the step named. The step stops if it was given a token that is then cancelled.
        private static async Task RunStepAsync(List<string> log, string step, string cancelledStep, CancellationTokenSource cts,
            CancellationToken token)
        {
            log.Add(step);
            await Task.Yield();

            if (step == cancelledStep)
            {
                await cts.CancelAsync();
                token.ThrowIfCancellationRequested();
            }
        }

        private static void RunStep(List<string> log, string step, string cancelledStep, CancellationTokenSource cts)
        {
            log.Add(step);

            if (step == cancelledStep)
            {
                cts.Cancel();
            }
        }

        private static async Task<TResult> After<TResult>(Task step, TResult result)
        {
            await step;

            return result;
        }

        private static TResult CancelAnd<TResult>(CancellationTokenSource cts, TResult result)
        {
            cts.Cancel();

            return result;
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
                .OnEntryAsync(async token =>
                {
                    await waiting.Task;
                    log.Add($"cancelled {token.IsCancellationRequested}");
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

        internal static Task CallFrom(CallerThread thread, Action call)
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

    public class AsyncQueries : StateMachineFixture
    {
        // What starts a query without awaiting it.
        public enum QueryStarter
        {
            ExitAction,
            TransitionAction,
            TransitionedSubscriber,
            EntryAction,
            EntryActionForTheTrigger,
            CompletedSubscriber,
            BlockedSubscriber,
            InternalAction
        }

        private const string FiringRefusedByQuery =
            "Trigger 'Break' cannot be fired: an async query on this machine has not finished. Await it before the next call.";

        private const string QueryRefusedByQuery =
            "Triggers cannot be evaluated: an async query on this machine has not finished. Await it before the next call.";

        private const string QueryRefusedByFiring =
            "Triggers cannot be evaluated: a call to FireAsync on this machine has not finished. Await it before the next call.";

        private const string QueryRefusedByQueryInFiring =
            "Triggers cannot be evaluated: another query during this firing has not finished. Await each query before the next one, " +
            "or call EvaluateTriggersAsync, which asks about every trigger at once.";

        private const string QueryNotAwaited =
            "An action or a subscriber returned while a query that it, or work it started, had begun was still running. " +
            "Await the query, or that work, before returning.";

        [Fact]
        public void Should_Throw_At_The_Call_When_The_Trigger_Is_Null()
        {
            var machine = new StateMachine<string, string>("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            Action evaluate = () => _ = machine.EvaluateTriggerAsync(null, TestContext.Current.CancellationToken);
#pragma warning restore CS8625

            evaluate.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_At_The_Call_When_The_Descriptor_Is_Null()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            Action evaluate = () => _ = machine.EvaluateTriggerAsync<int>(null, 40, TestContext.Current.CancellationToken);
#pragma warning restore CS8625

            evaluate.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_At_The_Call_When_The_Payload_Is_Null()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<string>(LightTrigger.Dim);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            Action evaluate = () => _ = machine.EvaluateTriggerAsync<string>(dim, null, TestContext.Current.CancellationToken);
#pragma warning restore CS8625

            evaluate.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("payload");
        }

        [Fact]
        public void Should_Throw_At_The_Call_When_The_Payload_Type_Differs_From_The_Declared_One()
        {
            var otherMachine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dimByName = otherMachine.SetTriggerPayload<string>(LightTrigger.Dim);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            Action evaluate = () => _ = machine.EvaluateTriggerAsync(dimByName, "low", TestContext.Current.CancellationToken);

            evaluate.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' was evaluated with a payload of type 'String', but its payload type on this machine is 'Int32'. " +
                "Evaluate it with the descriptor SetTriggerPayload<Int32>(Dim) returned. (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Throw_At_The_Call_After_Disposal()
        {
            var machine = CreateSwitchableLight();
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Dispose();

            Action evaluateAll = () => _ = machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken);
            Action evaluateOne = () => _ = machine.EvaluateTriggerAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);
            Action evaluateWithPayload = () => _ = machine.EvaluateTriggerAsync(dim, 40, TestContext.Current.CancellationToken);

            evaluateAll.ShouldThrow<ObjectDisposedException>();
            evaluateOne.ShouldThrow<ObjectDisposedException>();
            evaluateWithPayload.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public async Task Should_Cancel_The_Task_And_Run_No_Guard_When_The_Token_Is_Already_Cancelled()
        {
            var guardRuns = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(++guardRuns > 0));

            var cancelled = new CancellationToken(canceled: true);

            var all = machine.EvaluateTriggersAsync(cancelled);
            var one = machine.EvaluateTriggerAsync(LightTrigger.Dim, cancelled);
            var withPayload = machine.EvaluateTriggerAsync(dim, 40, cancelled);

            all.IsCanceled.ShouldBeTrue();
            one.IsCanceled.ShouldBeTrue();
            withPayload.IsCanceled.ShouldBeTrue();
            guardRuns.ShouldBe(0);

            await machine.EvaluateTriggerAsync(dim, 40, TestContext.Current.CancellationToken);

            guardRuns.ShouldBe(1);
        }

        [Fact]
        public void Should_Return_A_Completed_Task_When_Nothing_Waits()
        {
            var machine = CreateSwitchableLight();

            machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken).IsCompletedSuccessfully.ShouldBeTrue();

            machine.EvaluateTriggerAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken).IsCompletedSuccessfully
                .ShouldBeTrue();
        }

        [Fact]
        public async Task Should_Give_Every_Status_When_Guards_Are_Async()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitIfAsync(LightTrigger.SwitchOn, LightState.On, _ => PassAfterWaiting(true))
                .PermitIf(LightTrigger.Break, LightState.Broken, () => false, "the bulb must be old")
                .PermitIfAsync(LightTrigger.Break, LightState.Broken, _ => PassAfterWaiting(false), "the bulb must have failed")
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => PassAfterWaiting(false))
                .PermitOtherwise(LightTrigger.Toggle, LightState.Broken)
                .PermitIfAsync(dim, LightState.On, (_, _) => PassAfterWaiting(true))
                .Permit(LightTrigger.Reset, LightState.On);

            var evaluations = await machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken);

            var unhandled = await machine.EvaluateTriggerAsync(LightTrigger.Flicker, TestContext.Current.CancellationToken);

            evaluations.ShouldBe(
            [
                new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Permitted, []),
                new TriggerEvaluation<LightTrigger>(LightTrigger.Break, TriggerStatus.Blocked,
                    ["the bulb must be old", "the bulb must have failed"]),
                new TriggerEvaluation<LightTrigger>(LightTrigger.Toggle, TriggerStatus.Permitted, []),
                new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.DependsOnPayload, []),
                new TriggerEvaluation<LightTrigger>(LightTrigger.Reset, TriggerStatus.Permitted, [])
            ]);

            unhandled.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.Flicker, TriggerStatus.Unhandled, []));
        }

        [Fact]
        public async Task Should_Give_An_Async_Guard_The_Payload_And_The_Token_And_Skip_It_Without_A_Payload()
        {
            var received = new List<(int Brightness, CancellationToken Token)>();
            using var cts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off).PermitIfAsync(dim, LightState.On, (brightness, token) =>
            {
                received.Add((brightness, token));

                return PassAfterWaiting(brightness > 50);
            }, "the level must be over 50");

            var without = await machine.EvaluateTriggerAsync(LightTrigger.Dim, cts.Token);
            var low = await machine.EvaluateTriggerAsync(dim, 40, cts.Token);
            var high = await machine.EvaluateTriggerAsync(dim, 60, cts.Token);

            without.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.DependsOnPayload, []));

            low.ShouldBe(
                new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.Blocked, ["the level must be over 50"]));

            high.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.Permitted, []));
            received.ShouldBe([(40, cts.Token), (60, cts.Token)]);
        }

        [Fact]
        public async Task Should_Be_Permitted_Without_The_Payload_When_A_Later_Async_Guard_That_Needs_None_Passes()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitIfAsync(dim, LightState.On, (_, _) => PassAfterWaiting(false))
                .PermitIfAsync(LightTrigger.Dim, LightState.Broken, _ => PassAfterWaiting(true));

            var evaluation = await machine.EvaluateTriggerAsync(LightTrigger.Dim, TestContext.Current.CancellationToken);

            evaluation.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.Permitted, []));
        }

        [Fact]
        public async Task Should_Finish_Each_Guard_Before_The_Next_And_Stop_At_The_First_That_Passes()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Log("first", false))
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Log("second", true))
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Log("third", true))
                .PermitIfAsync(LightTrigger.Break, LightState.Broken, _ => Log("fourth", true));

            await machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken);

            log.ShouldBe(["first starts", "first ends", "second starts", "second ends", "fourth starts", "fourth ends"]);

            async Task<bool> Log(string guard, bool passes)
            {
                log.Add($"{guard} starts");
                await new NewThread();
                log.Add($"{guard} ends");

                return passes;
            }
        }

        [Theory]
        [InlineData(AsyncActions.FailurePoint.BeforeWaiting)]
        [InlineData(AsyncActions.FailurePoint.AfterWaiting)]
        public async Task Should_Give_The_Same_Exception_Through_The_Task_And_Accept_The_Next_Call(AsyncActions.FailurePoint point)
        {
            var fault = new TimeoutException("the meter did not answer");
            var machine = CreateSwitchableLight();
            machine.Configure(LightState.Off).PermitIfAsync(LightTrigger.Break, LightState.Broken, _ => FailAt(point, fault));

            var all = machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken);
            (await Should.ThrowAsync<TimeoutException>(() => all)).ShouldBeSameAs(fault);

            var one = machine.EvaluateTriggerAsync(LightTrigger.Break, TestContext.Current.CancellationToken);
            (await Should.ThrowAsync<TimeoutException>(() => one)).ShouldBeSameAs(fault);

            machine.Configure(LightState.On).Permit(LightTrigger.Break, LightState.Broken);

            machine.Fire(LightTrigger.SwitchOn).Kind.ShouldBe(TransitionKind.Transitioned);
        }

        [Fact]
        public async Task Should_Fail_When_A_Guard_Returns_Null_Instead_Of_A_Task()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            // Returns null deliberately: the null check is the behaviour under test.
            machine.Configure(LightState.Off).PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => null!, "the bulb must be fitted");

            var query = machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken);

            (await Should.ThrowAsync<InvalidOperationException>(() => query)).Message.ShouldBe(
                "Trigger 'Toggle' failed in state 'Off': the async guard 'the bulb must be fitted' returned null instead of a task. " +
                "Return the task to wait for, or Task.FromResult when there is none.");
        }

        [Fact]
        public async Task Should_Give_The_Same_Cancellation_That_A_Guard_Threw()
        {
            Exception? thrown = null;
            using var cts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitIfAsync(LightTrigger.Toggle, LightState.On, async token =>
            {
                await cts.CancelAsync();
                thrown = new OperationCanceledException(token);

                throw thrown;
            });

            var failure = await Record.ExceptionAsync(() => machine.EvaluateTriggersAsync(cts.Token));

            failure.ShouldNotBeNull().ShouldBeSameAs(thrown);
        }

        [Theory]
        [InlineData(LightTrigger.Toggle)]
        [InlineData(LightTrigger.Break)]
        public async Task Should_Not_Run_The_Next_Guard_When_A_Guard_Ignores_The_Cancellation(LightTrigger next)
        {
            var guardRuns = 0;
            using var cts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, async _ =>
                {
                    await cts.CancelAsync();

                    return false;
                })
                .PermitIf(next, LightState.On, () => ++guardRuns > 0);

            var failure = await Record.ExceptionAsync(() => machine.EvaluateTriggersAsync(cts.Token));

            failure.ShouldBeOfType<OperationCanceledException>().CancellationToken.ShouldBe(cts.Token);
            guardRuns.ShouldBe(0);

            await machine.EvaluateTriggerAsync(next, TestContext.Current.CancellationToken);

            guardRuns.ShouldBe(1);
        }

        [Fact]
        public async Task Should_Answer_When_The_Last_Guard_Ignores_The_Cancellation()
        {
            using var cts = new CancellationTokenSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitIfAsync(LightTrigger.Toggle, LightState.On, async _ =>
            {
                await cts.CancelAsync();

                return true;
            });

            var evaluations = await machine.EvaluateTriggersAsync(cts.Token);

            evaluations.ShouldBe([new TriggerEvaluation<LightTrigger>(LightTrigger.Toggle, TriggerStatus.Permitted, [])]);
        }

        [Theory]
        [InlineData(CallerThread.TheOneThatStartedTheFiring)]
        [InlineData(CallerThread.Another)]
        public async Task Should_Refuse_Firing_From_Outside_While_One_Waits(CallerThread thread)
        {
            await CallWhileAQueryWaits(thread, machine =>
            {
                Action fire = () => machine.Fire(LightTrigger.Break);
                Action fireAsync = () => _ = machine.FireAsync(LightTrigger.Break, TestContext.Current.CancellationToken);

                fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(FiringRefusedByQuery);
                fireAsync.ShouldThrow<InvalidOperationException>().Message.ShouldBe(FiringRefusedByQuery);
            });
        }

        [Theory]
        [InlineData(CallerThread.TheOneThatStartedTheFiring)]
        [InlineData(CallerThread.Another)]
        public async Task Should_Report_A_Trigger_A_Source_Emits_From_Outside_While_One_Waits(CallerThread thread)
        {
            await CallWhileAQueryWaits(thread, machine =>
            {
                var failures = new List<StateMachineError<LightState, LightTrigger>>();
                using var watching = machine.Errors.Subscribe(failures.Add);
                using var input = machine.FireFrom(Observable.Return(LightTrigger.Break));

                failures.ShouldHaveSingleItem().Exception.Message.ShouldBe(FiringRefusedByQuery);
            });
        }

        [Theory]
        [InlineData(CallerThread.TheOneThatStartedTheFiring)]
        [InlineData(CallerThread.Another)]
        public async Task Should_Refuse_Another_Query_From_Outside_While_One_Waits(CallerThread thread)
        {
            await CallWhileAQueryWaits(thread, machine => ShouldRefuseEveryQuery(machine, QueryRefusedByQuery));
        }

        [Theory]
        [InlineData(CallerThread.TheOneThatStartedTheFiring)]
        [InlineData(CallerThread.Another)]
        public async Task Should_Refuse_Configuring_While_One_Waits(CallerThread thread)
        {
            await CallWhileAQueryWaits(thread, machine =>
            {
                Action configure = () => machine.Configure(LightState.On);
                Action declare = () => machine.SetTriggerPayload<int>(LightTrigger.Dim);

                configure.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                    "State 'On' cannot be configured while a query is evaluating triggers. Configure it before the query or after it.");

                declare.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                    "Trigger 'Dim' cannot have its payload type declared while a query is evaluating triggers. " +
                    "Declare it before the query or after it.");
            });
        }

        [Fact]
        public async Task Should_Be_Refused_From_Outside_While_A_Firing_Waits()
        {
            var waiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var machine = CreateSwitchableLight();
            machine.Configure(LightState.On).OnEntryAsync(_ => waiting.Task);
            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            ShouldRefuseEveryQuery(machine, QueryRefusedByFiring);

            waiting.SetResult();
            await firing;

            (await machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken)).Single().Trigger.ShouldBe(LightTrigger.SwitchOff);
        }

        [Fact]
        public async Task Should_Finish_Before_A_Disposal_Takes_Effect()
        {
            var isCompleted = false;
            var waiting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => waiting.Task);
            using var subscription = machine.States.Subscribe(_ => { }, () => isCompleted = true);

            var query = machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken);
            machine.Dispose();

            isCompleted.ShouldBeFalse();

            waiting.SetResult(true);

            (await query).Single().Status.ShouldBe(TriggerStatus.Permitted);
            isCompleted.ShouldBeTrue();
            Should.Throw<ObjectDisposedException>(() => machine.State);
        }

        [Fact]
        public async Task Should_Not_Let_Its_Guards_Call_The_Machine_Before_Or_After_Waiting()
        {
            var failures = new List<string?>();
            var machine = CreateSwitchableLight();

            machine.Configure(LightState.Off).PermitIfAsync(LightTrigger.Toggle, LightState.On, async _ =>
            {
                CallTheMachine();
                await new NewThread();
                CallTheMachine();

                return true;
            });

            await machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken);

            const string firing = "Trigger 'SwitchOn' cannot be fired from a guard or a destination function: " +
                "they decide what a trigger does and must not fire one. Fire it from an action, where it is queued.";

            const string configuring = "State 'On' cannot be configured while a query is evaluating triggers. " +
                "Configure it before the query or after it.";

            string[] refused = [firing, QueryWhileDecidingMessage, QueryWhileDecidingMessage, configuring];
            failures.ShouldBe([.. refused, .. refused]);
            machine.State.ShouldBe(LightState.Off);

            void CallTheMachine()
            {
                failures.Add(Record.Exception(() => machine.Fire(LightTrigger.SwitchOn))?.Message);
                failures.Add(Record.Exception(() => machine.EvaluateTriggers())?.Message);
                failures.Add(Record.Exception(() => StartQuery(machine))?.Message);
                failures.Add(Record.Exception(() => machine.Configure(LightState.On))?.Message);
            }
        }

        [Fact]
        public async Task Should_Be_Refused_From_A_Guard_Of_A_Firing_Before_And_After_Waiting()
        {
            var failures = new List<string?>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitIfAsync(LightTrigger.Toggle, LightState.On, async _ =>
            {
                failures.Add(Record.Exception(() => StartQuery(machine))?.Message);
                await new NewThread();
                failures.Add(Record.Exception(() => StartQuery(machine))?.Message);

                return true;
            });

            await machine.FireAsync(LightTrigger.Toggle, TestContext.Current.CancellationToken);

            failures.ShouldBe([QueryWhileDecidingMessage, QueryWhileDecidingMessage]);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Answer_For_The_State_At_That_Moment_When_Async_Actions_Await_Them()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExitAsync(_ => Ask("exit"))
                .PermitIfAsync(LightTrigger.SwitchOn, LightState.On, _ => PassAfterWaiting(true));

            machine.Configure(LightState.On)
                .OnEntryAsync(_ => Ask("entry"))
                .PermitIfAsync(LightTrigger.Break, LightState.Broken, _ => PassAfterWaiting(true));

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            log.ShouldBe(["exit: SwitchOn", "exit: SwitchOn", "entry: Break", "entry: Break"]);
            machine.State.ShouldBe(LightState.On);

            async Task Ask(string action)
            {
                var first = await machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken);
                log.Add($"{action}: {first.Single().Trigger}");
                var second = await machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken);
                log.Add($"{action}: {second.Single().Trigger}");
            }
        }

        [Fact]
        public async Task Should_Let_An_Action_Fire_A_Trigger_After_Awaiting_One()
        {
            var machine = CreateLightWithAsyncGuards(_ => PassAfterWaiting(true));

            machine.Configure(LightState.On).OnEntryAsync(async token =>
            {
                await machine.EvaluateTriggersAsync(token);
                machine.Fire(LightTrigger.Break).Kind.ShouldBe(TransitionKind.Queued);
            });

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public async Task Should_Refuse_A_Second_One_During_A_Firing_And_Wait_For_The_First()
        {
            var waiting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var machine = CreateLightWithAsyncGuards(_ => waiting.Task);

            machine.Configure(LightState.On).OnEntryAsync(token => Task.WhenAll(
                machine.EvaluateTriggerAsync(LightTrigger.Break, token),
                machine.EvaluateTriggerAsync(LightTrigger.Break, token)));

            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);
            firing.IsCompleted.ShouldBeFalse();

            waiting.SetResult(true);

            (await Should.ThrowAsync<InvalidOperationException>(() => firing)).Message.ShouldBe(QueryRefusedByQueryInFiring);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Refuse_A_Trigger_That_An_Action_Fires_Before_Awaiting_Its_Query()
        {
            string? failure = null;
            var waiting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var machine = CreateLightWithAsyncGuards(_ => waiting.Task);

            machine.Configure(LightState.On).OnEntryAsync(async token =>
            {
                var query = machine.EvaluateTriggersAsync(token);
                failure = Record.Exception(() => machine.Fire(LightTrigger.Break))?.Message;
                waiting.SetResult(true);
                await query;
            });

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            failure.ShouldBe("Trigger 'Break' cannot be fired while a query is evaluating triggers. Await the query first.");
            machine.State.ShouldBe(LightState.On);
        }

        [Theory]
        [InlineData(QueryStarter.ExitAction, LightState.Off)]
        [InlineData(QueryStarter.TransitionAction, LightState.Off)]
        [InlineData(QueryStarter.TransitionedSubscriber, LightState.On)]
        [InlineData(QueryStarter.EntryAction, LightState.On)]
        [InlineData(QueryStarter.EntryActionForTheTrigger, LightState.On)]
        [InlineData(QueryStarter.CompletedSubscriber, LightState.On)]
        [InlineData(QueryStarter.BlockedSubscriber, LightState.Off)]
        [InlineData(QueryStarter.InternalAction, LightState.Off)]
        public async Task Should_Fail_The_Firing_After_The_Query_Ends_When_It_Was_Not_Awaited(QueryStarter starter, LightState expected)
        {
            var waiting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var queries = new List<Task<TriggerEvaluation<LightTrigger>>>();
            var (machine, trigger) = CreateLightThatStartsAQuery(starter, waiting.Task, queries);

            var firing = machine.FireAsync(trigger, TestContext.Current.CancellationToken);

            firing.IsCompleted.ShouldBeFalse();
            machine.State.ShouldBe(expected);

            waiting.SetResult(true);

            (await Should.ThrowAsync<InvalidOperationException>(() => firing)).Message.ShouldBe(QueryNotAwaited);
            (await queries.ShouldHaveSingleItem()).Status.ShouldBe(TriggerStatus.Permitted);
            machine.State.ShouldBe(expected);

            // The machine accepts the next call.
            (await machine.EvaluateTriggerAsync(LightTrigger.Reset, TestContext.Current.CancellationToken)).Status
                .ShouldBe(TriggerStatus.Permitted);
        }

        [Fact]
        public async Task Should_Throw_The_Exception_Of_The_Action_After_The_Query_It_Did_Not_Await_Ends()
        {
            var fault = new TimeoutException("the meter did not answer");
            var waiting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var machine = CreateLightWithAsyncGuards(_ => waiting.Task);

            machine.Configure(LightState.On).OnEntry(() =>
            {
                StartQuery(machine);

                throw fault;
            });

            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);
            firing.IsCompleted.ShouldBeFalse();

            waiting.SetResult(true);

            (await Should.ThrowAsync<TimeoutException>(() => firing)).ShouldBeSameAs(fault);
        }

        [Fact]
        public async Task Should_Report_The_Failure_When_A_Trigger_From_A_Source_Did_Not_Await_One()
        {
            var failures = new List<string>();
            var waiting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var buttons = new Subject<LightTrigger>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.SwitchOn, LightState.On)
                .OnExit(() => buttons.OnNext(LightTrigger.Flicker));

            machine.Configure(LightState.On)
                .InternalTransition(LightTrigger.Flicker, () => StartQuery(machine))
                .PermitIfAsync(LightTrigger.Break, LightState.Broken, _ => waiting.Task);

            using var watching = machine.Errors.Subscribe(error => failures.Add(error.Exception.Message));
            using var input = machine.FireFrom(buttons);

            var firing = machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);
            failures.ShouldBeEmpty();

            waiting.SetResult(true);

            (await firing).Trigger.ShouldBe(LightTrigger.SwitchOn);
            failures.ShouldBe([QueryNotAwaited]);
        }

        [Fact]
        public void Should_Answer_Without_Waiting_During_Fire()
        {
            var answers = new List<Task<IReadOnlyList<TriggerEvaluation<LightTrigger>>>>();
            var machine = CreateSwitchableLight();

            machine.Configure(LightState.On)
                .OnEntry(() => answers.Add(machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken)))
                .OnEntry(() => answers.ShouldHaveSingleItem().IsCompletedSuccessfully.ShouldBeTrue());

            machine.Fire(LightTrigger.SwitchOn).Kind.ShouldBe(TransitionKind.Transitioned);
        }

        [Fact]
        public void Should_Throw_At_The_Call_During_Fire_When_A_Guard_It_Asks_About_Is_Async()
        {
            var guardRuns = 0;
            var failures = new List<string?>();
            var cancellationToken = TestContext.Current.CancellationToken;

            var machine = CreateLightWithAsyncGuards(_ => Task.FromResult(++guardRuns > 0));

            machine.Configure(LightState.On)
                .OnEntry(() => failures.Add(Record.Exception(() => StartQuery(machine))?.Message))
                .OnEntry(() => failures.Add(
                    Record.Exception(() => { _ = machine.EvaluateTriggersAsync(cancellationToken); })?.Message))
                .OnEntry(() => machine.EvaluateTriggerAsync(LightTrigger.SwitchOff, cancellationToken).IsCompletedSuccessfully
                    .ShouldBeTrue());

            machine.Fire(LightTrigger.SwitchOn);

            const string refused = "Trigger 'Break' cannot be evaluated during Fire in state 'On': one of its guards is async, " +
                "and Fire does not wait. Fire the trigger that led here with FireAsync instead.";

            failures.ShouldBe([refused, refused]);
            guardRuns.ShouldBe(0);
        }

        [Fact]
        public async Task Should_Give_A_Failure_Of_A_Guard_Through_The_Task_During_Fire()
        {
            var fault = new TimeoutException("the meter did not answer");
            var answers = new List<Task<TriggerEvaluation<LightTrigger>>>();
            var machine = CreateSwitchableLight();

            machine.Configure(LightState.On)
                .PermitIf(LightTrigger.Break, LightState.Broken, () => throw fault)
                .OnEntry(() => answers.Add(
                    machine.EvaluateTriggerAsync(LightTrigger.Break, TestContext.Current.CancellationToken)));

            machine.Fire(LightTrigger.SwitchOn);

            (await Should.ThrowAsync<TimeoutException>(() => answers.ShouldHaveSingleItem())).ShouldBeSameAs(fault);
        }

        [Fact]
        public async Task Should_Let_An_Observer_Ask_While_It_Subscribes_To_Trigger_Evaluations_During_A_Firing()
        {
            var triggers = new List<LightTrigger>();
            var machine = CreateSwitchableLight();

            machine.Configure(LightState.On).OnEntry(() =>
            {
                using var subscription = machine.TriggerEvaluations.Subscribe(_ =>
                    triggers.AddRange(machine.EvaluateTriggers().Select(evaluation => evaluation.Trigger)));
            });

            await machine.FireAsync(LightTrigger.SwitchOn, TestContext.Current.CancellationToken);

            triggers.ShouldBe([LightTrigger.SwitchOff]);
        }

        [Fact]
        public async Task Should_Fail_The_Firing_When_Work_Is_Still_Subscribing_To_Trigger_Evaluations()
        {
            using var subscribing = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            var work = Task.CompletedTask;
            var cancellationToken = TestContext.Current.CancellationToken;
            var machine = CreateSwitchableLight();

            // Blocks until the observer has its first list, so that the call returns only once the firing waits for the work.
            machine.Configure(LightState.On).OnEntry(() =>
            {
                work = Task.Factory.StartNew(Subscribe, cancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);
                subscribing.Wait(cancellationToken);
            });

            var firing = machine.FireAsync(LightTrigger.SwitchOn, cancellationToken);
            firing.IsCompleted.ShouldBeFalse();

            release.Set();
            await work;

            (await Should.ThrowAsync<InvalidOperationException>(() => firing)).Message.ShouldBe(QueryNotAwaited);
            machine.Fire(LightTrigger.SwitchOff).Kind.ShouldBe(TransitionKind.Transitioned);

            void Subscribe()
            {
                machine.TriggerEvaluations.Subscribe(_ =>
                {
                    subscribing.Set();
                    release.Wait(cancellationToken);
                }).Dispose();
            }
        }

        // Real threads, because the guarantee is about them: no two guards run at once, although work that the actions did not
        // await asks about triggers all the time. The seed is written out so that a failure can be repeated with it.
        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Never_Run_Two_Guards_At_Once_When_Work_That_Was_Not_Awaited_Asks(QueryKind guardKind)
        {
            const int workerCount = 3;
            const int firingCount = 2_000;

            var cancellationToken = TestContext.Current.CancellationToken;
            var seed = Random.Shared.Next();
            TestContext.Current.TestOutputHelper?.WriteLine($"Seed: {seed}");

            var running = 0;
            var overlaps = 0;
            var answers = 0;
            var refusals = new List<string>();
            var work = new List<Task>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            var configuration = machine.Configure(LightState.Off).InternalTransition(LightTrigger.SwitchOn, StartWork);
            AddGuard(configuration, LightTrigger.Toggle);
            AddGuard(configuration, LightTrigger.Flicker);

            foreach (var _ in Enumerable.Range(0, firingCount))
            {
                await CallAndRecordRefusal(() => machine.FireAsync(LightTrigger.SwitchOn, cancellationToken), refusals);
                await Task.WhenAll(work);
                work.Clear();
            }

            TestContext.Current.TestOutputHelper?.WriteLine($"Answers: {answers}; refused firings: {refusals.Count}");
            overlaps.ShouldBe(0);
            answers.ShouldBeGreaterThan(0);
            machine.State.ShouldBe(LightState.Off);

            refusals.Distinct().ShouldBeSubsetOf([QueryNotAwaited, QueryRefusedByQueryInFiring]);

            void StartWork()
            {
                machine.Fire(LightTrigger.Toggle);
                machine.Fire(LightTrigger.Flicker);
                work.AddRange(Enumerable.Range(0, workerCount).Select(worker => Task.Run(() => AskRepeatedly(worker))));
            }

            // A refused query is expected here: another worker's query or a guard of the firing is running.
            async Task AskRepeatedly(int worker)
            {
                var random = new Random(seed + worker);

                foreach (var _ in Enumerable.Range(0, 4))
                {
                    var failure = await Record.ExceptionAsync(() => machine.EvaluateTriggersAsync(cancellationToken));
                    Interlocked.Add(ref answers, failure is null ? 1 : 0);
                    (failure is null or InvalidOperationException).ShouldBeTrue(failure?.ToString());
                    Thread.SpinWait(random.Next(200));
                }
            }

            void AddGuard(StateConfiguration<LightState, LightTrigger> configuration, LightTrigger trigger)
            {
                _ = guardKind switch
                {
                    QueryKind.Synchronous => configuration.InternalTransitionIf(trigger, Guard),
                    QueryKind.Async => configuration.InternalTransitionIfAsync(trigger, async _ =>
                    {
                        Enter();
                        await Task.Yield();
                        Interlocked.Decrement(ref running);

                        return true;
                    })
                };
            }

            bool Guard()
            {
                Enter();
                Thread.SpinWait(50);
                Interlocked.Decrement(ref running);

                return true;
            }

            void Enter()
            {
                if (Interlocked.Increment(ref running) > 1)
                {
                    Interlocked.Increment(ref overlaps);
                }
            }
        }

        private static async Task CallAndRecordRefusal(Func<Task> call, List<string> refusals)
        {
            try
            {
                await call.Invoke();
            }
            catch (InvalidOperationException exception)
            {
                refusals.Add(exception.Message);
            }
        }

        private static async Task<bool> PassAfterWaiting(bool passes)
        {
            await new NewThread();

            return passes;
        }

        private static async Task<bool> FailAt(AsyncActions.FailurePoint point, Exception fault)
        {
            if (point is AsyncActions.FailurePoint.AfterWaiting)
            {
                await new NewThread();
            }

            throw fault;
        }

        // Starts a query and does not wait for it, so that only what the call itself throws is seen.
        private static void StartQuery(StateMachine<LightState, LightTrigger> machine)
        {
            _ = machine.EvaluateTriggerAsync(LightTrigger.Break, TestContext.Current.CancellationToken);
        }

        private static void ShouldRefuseEveryQuery(StateMachine<LightState, LightTrigger> machine, string message)
        {
            Action all = () => machine.EvaluateTriggers();
            Action one = () => machine.EvaluateTrigger(LightTrigger.Break);
            Action allAsync = () => _ = machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken);
            Action oneAsync = () => StartQuery(machine);

            all.ShouldThrow<InvalidOperationException>().Message.ShouldBe(message);
            one.ShouldThrow<InvalidOperationException>().Message.ShouldBe(message);
            allAsync.ShouldThrow<InvalidOperationException>().Message.ShouldBe(message);
            oneAsync.ShouldThrow<InvalidOperationException>().Message.ShouldBe(message);
        }

        // Makes a call from outside while a guard that a query runs waits, then lets the query finish.
        private static async Task CallWhileAQueryWaits(CallerThread thread, Action<StateMachine<LightState, LightTrigger>> call)
        {
            var waiting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => waiting.Task)
                .Permit(LightTrigger.Break, LightState.Broken);

            var query = machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken);

            try
            {
                await WaitingFirings.CallFrom(thread, () => call.Invoke(machine));
            }
            finally
            {
                waiting.SetResult(true);
            }

            // The call left the query, and the machine, as they were.
            (await query).Count.ShouldBe(2);
            machine.Configure(LightState.On).Permit(LightTrigger.SwitchOff, LightState.Off);
            machine.Fire(LightTrigger.Break).Kind.ShouldBe(TransitionKind.Transitioned);
        }

        // SwitchOn moves from Off to On, where the guard of Break is the one given.
        private static StateMachine<LightState, LightTrigger> CreateLightWithAsyncGuards(Func<CancellationToken, Task<bool>> guard)
        {
            var machine = CreateSwitchableLight();
            machine.Configure(LightState.On).PermitIfAsync(LightTrigger.Break, LightState.Broken, guard);

            return machine;
        }

        // Firing the trigger starts one query, which waits for a guard of Reset.
        private static (StateMachine<LightState, LightTrigger> Machine, LightTrigger Trigger) CreateLightThatStartsAQuery(
            QueryStarter starter, Task<bool> guard, List<Task<TriggerEvaluation<LightTrigger>>> queries)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.SwitchOn, LightState.On, () => StartWhen(QueryStarter.TransitionAction))
                .OnExit(() => StartWhen(QueryStarter.ExitAction))
                .PermitIf(LightTrigger.Break, LightState.Broken, () => false)
                .InternalTransition(LightTrigger.Flicker, () => StartWhen(QueryStarter.InternalAction))
                .PermitReentryIfAsync(LightTrigger.Reset, _ => guard);

            machine.Configure(LightState.On)
                .OnEntry(() => StartWhen(QueryStarter.EntryAction))
                .OnEntryFrom(LightTrigger.SwitchOn, () => StartWhen(QueryStarter.EntryActionForTheTrigger))
                .PermitReentryIfAsync(LightTrigger.Reset, _ => guard);

            // The subscriptions need no disposal, because the machine they belong to lives no longer than they do.
            machine.Transitioned.Subscribe(_ => StartWhen(QueryStarter.TransitionedSubscriber));
            machine.TransitionCompleted.Subscribe(_ => StartWhen(QueryStarter.CompletedSubscriber));
            machine.Blocked.Subscribe(_ => StartWhen(QueryStarter.BlockedSubscriber));

            var trigger = starter switch
            {
                QueryStarter.BlockedSubscriber => LightTrigger.Break,
                QueryStarter.InternalAction => LightTrigger.Flicker,
                QueryStarter.ExitAction or QueryStarter.TransitionAction or QueryStarter.TransitionedSubscriber or
                    QueryStarter.EntryAction or QueryStarter.EntryActionForTheTrigger or QueryStarter.CompletedSubscriber =>
                    LightTrigger.SwitchOn
            };

            return (machine, trigger);

            void StartWhen(QueryStarter current)
            {
                if (current == starter)
                {
                    queries.Add(machine.EvaluateTriggerAsync(LightTrigger.Reset, TestContext.Current.CancellationToken));
                }
            }
        }
    }
}
