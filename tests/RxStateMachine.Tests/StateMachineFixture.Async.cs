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
}
