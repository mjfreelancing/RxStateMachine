using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using RxStateMachine.Transitions;
using RxStateMachine.Triggers;
using Shouldly;

namespace RxStateMachine.Tests;

public partial class StateMachineFixture
{
    public class Constructor : StateMachineFixture
    {
        [Fact]
        public void Should_Throw_When_Initial_State_Is_Null()
        {
            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var create = () => new StateMachine<string, string>(null);
#pragma warning restore CS8625

            create.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("initialState");
        }

        [Theory]
        [InlineData(LightState.Off)]
        [InlineData(LightState.On)]
        [InlineData(LightState.Broken)]
        public void Should_Start_In_The_Initial_State(LightState initialState)
        {
            var machine = new StateMachine<LightState, LightTrigger>(initialState);

            machine.State.ShouldBe(initialState);
        }
    }

    public class Configure : StateMachineFixture
    {
        [Fact]
        public void Should_Throw_When_State_Is_Null()
        {
            var machine = new StateMachine<string, string>("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var configure = () => machine.Configure(null);
#pragma warning restore CS8625

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("state");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = CreateSwitchableLight();
            machine.Fire(LightTrigger.SwitchOn);

            var configure = () => machine.Configure(LightState.Broken);

            configure.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Broken' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Close_Configuration_When_A_Fired_Trigger_Is_Unhandled()
        {
            var machine = CreateSwitchableLight();
            Should.Throw<InvalidOperationException>(() => machine.Fire(LightTrigger.Break));

            var configure = () => machine.Configure(LightState.Broken);

            configure.ShouldThrow<InvalidOperationException>();
        }

        [Fact]
        public void Should_Leave_Configuration_Open_When_A_Fire_Is_Rejected_For_A_Null_Trigger()
        {
            var machine = new StateMachine<string, string>("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            Should.Throw<ArgumentNullException>(() => machine.Fire(null));
#pragma warning restore CS8625

            var configure = () => machine.Configure("on");

            configure.ShouldNotThrow();
        }

        [Fact]
        public void Should_Leave_Configuration_Open_When_A_Fire_Is_Rejected_For_Its_Payload()
        {
            var machine = CreateSwitchableLight();
            machine.SetTriggerPayload<int>(LightTrigger.Dim);
            Should.Throw<ArgumentException>(() => machine.Fire(LightTrigger.Dim));

            var configure = () => machine.Configure(LightState.Broken);

            configure.ShouldNotThrow();
        }

        [Fact]
        public void Should_Add_To_The_Existing_Configuration_When_A_State_Is_Configured_Again()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            // Configures the same state a second time, not as one chain: the second call is the behaviour under test.
            machine.Configure(LightState.Off).Permit(LightTrigger.Break, LightState.Broken);

            var transition = machine.Fire(LightTrigger.Break);

            transition.Destination.ShouldBe(LightState.Broken);
        }

        [Fact]
        public void Should_Keep_Earlier_Registrations_When_A_State_Is_Configured_Again()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            // Configures the same state a second time, not as one chain: the second call is the behaviour under test.
            machine.Configure(LightState.Off).Permit(LightTrigger.Break, LightState.Broken);

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Destination.ShouldBe(LightState.On);
        }
    }

    public class Fire : StateMachineFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var machine = new StateMachine<string, string>("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var fire = () => machine.Fire(null);
#pragma warning restore CS8625

            fire.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Throw_When_The_State_Has_No_Configuration(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Broken);

            var fire = () => FireThrough(member, machine, LightTrigger.SwitchOn);

            (await fire.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldBe(
                "Trigger 'SwitchOn' is not handled in state 'Broken': the state has no registration for it. " +
                "Permit it with Configure(Broken).Permit(SwitchOn, destination), or another registration for the trigger.");
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Throw_When_The_Trigger_Is_Not_Registered_In_The_State(FiringMember member)
        {
            var machine = CreateSwitchableLight();

            var fire = () => FireThrough(member, machine, LightTrigger.SwitchOff);

            (await fire.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldBe(
                "Trigger 'SwitchOff' is not handled in state 'Off': the state has no registration for it. " +
                "Permit it with Configure(Off).Permit(SwitchOff, destination), or another registration for the trigger.");
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Leave_The_State_Unchanged_When_The_Trigger_Is_Unhandled(FiringMember member)
        {
            var machine = CreateSwitchableLight();

            await Should.ThrowAsync<InvalidOperationException>(() => FireThrough(member, machine, LightTrigger.SwitchOff));

            machine.State.ShouldBe(LightState.Off);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Move_To_The_Destination_When_The_Trigger_Is_Permitted(FiringMember member)
        {
            var machine = CreateSwitchableLight();

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.On);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Describe_The_Transition_When_The_Trigger_Is_Permitted(FiringMember member)
        {
            var machine = CreateSwitchableLight();

            var transition = await FireThrough(member, machine, LightTrigger.SwitchOn);

            transition.Source.ShouldBe(LightState.Off);
            transition.Destination.ShouldBe(LightState.On);
            transition.Trigger.ShouldBe(LightTrigger.SwitchOn);
            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.Payload.ShouldBeNull();
            transition.FailedGuards.ShouldBeEmpty();
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Move_To_A_State_That_Has_No_Configuration(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.Break, LightState.Broken);

            await FireThrough(member, machine, LightTrigger.Break);

            machine.State.ShouldBe(LightState.Broken);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Fire_Again_From_The_New_State(FiringMember member)
        {
            var machine = CreateSwitchableLight();
            await FireThrough(member, machine, LightTrigger.SwitchOn);

            var transition = await FireThrough(member, machine, LightTrigger.SwitchOff);

            transition.Source.ShouldBe(LightState.On);
            machine.State.ShouldBe(LightState.Off);
        }
    }

    public class Guards : StateMachineFixture
    {
        [Fact]
        public void Should_Move_To_The_Destination_When_The_Guard_Passes()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => true);

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.Destination.ShouldBe(LightState.On);
            transition.FailedGuards.ShouldBeEmpty();
            machine.State.ShouldBe(LightState.On);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Return_A_Blocked_Result_When_The_Guard_Fails(FiringMember member)
        {
            var hasPower = false;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => hasPower);

            var transition = await FireThrough(member, machine, LightTrigger.SwitchOn);

            transition.Source.ShouldBe(LightState.Off);
            transition.Destination.ShouldBe(LightState.Off);
            transition.Trigger.ShouldBe(LightTrigger.SwitchOn);
            transition.Kind.ShouldBe(TransitionKind.Blocked);
            transition.Payload.ShouldBeNull();
            transition.FailedGuards.ShouldBe(["() => hasPower"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Leave_The_State_Unchanged_When_The_Trigger_Is_Blocked(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => false);

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Describe_A_Guard_Passed_As_A_Variable_By_The_Variable_Name()
        {
            Func<bool> hasPower = () => false;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, hasPower);

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.FailedGuards.ShouldBe(["hasPower"]);
        }

        [Fact]
        public void Should_Describe_A_Guard_By_Its_Written_Description()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light must have power");

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.FailedGuards.ShouldBe(["the light must have power"]);
        }

        [Fact]
        public void Should_List_Every_Failed_Guard_In_Evaluation_Order()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light must have power")
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => false, "the bulb must have failed");

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.FailedGuards.ShouldBe(["the light must have power", "the bulb must have failed"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Use_The_First_Registration_Whose_Guard_Passes(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light must have power")
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => true, "the bulb must have failed")
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, "the switch must work");

            var transition = await FireThrough(member, machine, LightTrigger.SwitchOn);

            transition.Destination.ShouldBe(LightState.Broken);
        }

        [Fact]
        public void Should_Leave_The_Failed_Guards_Empty_When_A_Later_Guard_Passes()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => false, "the bulb must have failed")
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, "the light must have power");

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.FailedGuards.ShouldBeEmpty();
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Not_Evaluate_Guards_After_The_One_That_Passes(FiringMember member)
        {
            var evaluated = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => Evaluate(evaluated, "first", false), "first")
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => Evaluate(evaluated, "second", true), "second")
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => Evaluate(evaluated, "third", true), "third");

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            evaluated.ShouldBe(["first", "second"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Propagate_A_Guard_Exception_Unchanged(FiringMember member)
        {
            var failure = new InvalidOperationException("The power sensor is offline.");
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => throw failure,
                "the light must have power");

            var fire = () => FireThrough(member, machine, LightTrigger.SwitchOn);

            (await fire.ShouldThrowAsync<InvalidOperationException>()).ShouldBeSameAs(failure);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Leave_The_State_Unchanged_When_A_Guard_Throws(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => throw new TimeoutException(), "the light must have power");

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.Off);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Not_Evaluate_Later_Guards_When_A_Guard_Throws(FiringMember member)
        {
            var evaluated = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => Evaluate(evaluated, "first", false), "first")
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => throw new TimeoutException(), "second")
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => Evaluate(evaluated, "third", true), "third");

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));

            evaluated.ShouldBe(["first"]);
        }

        private static bool Evaluate(List<string> evaluated, string name, bool result)
        {
            evaluated.Add(name);
            return result;
        }
    }

    public class Fallback : StateMachineFixture
    {
        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Use_The_Fallback_When_No_Guard_Passes(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light must have power")
                .PermitOtherwise(LightTrigger.SwitchOn, LightState.Broken);

            var transition = await FireThrough(member, machine, LightTrigger.SwitchOn);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.Destination.ShouldBe(LightState.Broken);
            transition.FailedGuards.ShouldBeEmpty();
            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public void Should_Not_Use_The_Fallback_When_A_Guard_Passes()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, "the light must have power")
                .PermitOtherwise(LightTrigger.SwitchOn, LightState.Broken);

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Destination.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Evaluate_The_Guards_Before_A_Fallback_Registered_First()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitOtherwise(LightTrigger.SwitchOn, LightState.Broken)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, "the light must have power");

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Destination.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Use_A_Fallback_That_Has_No_Guarded_Registrations()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitOtherwise(LightTrigger.SwitchOn, LightState.On);

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Destination.ShouldBe(LightState.On);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Not_Use_The_Fallback_When_A_Guard_Throws(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => throw new TimeoutException(), "the light must have power")
                .PermitOtherwise(LightTrigger.SwitchOn, LightState.Broken);

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.Off);
        }
    }

    public class Actions : StateMachineFixture
    {
        [Fact]
        public void Should_Run_No_Entry_Action_When_The_Machine_Is_Created()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnEntry(() => log.Add("entry Off"))
                .Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Run_The_Exit_Actions_Of_The_Source()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit Off"))
                .Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["exit Off"]);
        }

        [Fact]
        public void Should_Run_The_Entry_Actions_Of_The_Destination()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Configure(LightState.On).OnEntry(() => log.Add("entry On"));

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["entry On"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Run_Trigger_Specific_Entry_Actions_Only_For_Their_Trigger(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.SwitchOn, LightState.On)
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Broken)
                .OnEntryFrom(LightTrigger.SwitchOn, () => log.Add("entry Broken from SwitchOn"))
                .OnEntryFrom(LightTrigger.Break, () => log.Add("entry Broken from Break"));

            await FireThrough(member, machine, LightTrigger.Break);

            log.ShouldBe(["entry Broken from Break"]);
        }

        [Fact]
        public void Should_Run_The_Transition_Action_Of_A_Permit()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, () => log.Add("switching on"));

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["switching on"]);
        }

        [Fact]
        public void Should_Run_The_Transition_Action_Of_A_Guarded_Permit()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, () => log.Add("switching on"), "the light must have power");

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["switching on"]);
        }

        [Fact]
        public void Should_Run_The_Transition_Action_Of_A_Fallback()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light must have power")
                .PermitOtherwise(LightTrigger.SwitchOn, LightState.Broken, () => log.Add("breaking"));

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["breaking"]);
        }

        [Fact]
        public void Should_Run_Only_The_Transition_Action_Of_The_Registration_That_Applies()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => false, () => log.Add("breaking"), "the bulb must have failed")
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, () => log.Add("switching on"), "the light must have power");

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["switching on"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Pass_The_Transition_In_Progress_To_Every_Action(FiringMember member)
        {
            var received = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(received.Add)
                .Permit(LightTrigger.SwitchOn, LightState.On, received.Add);

            machine.Configure(LightState.On)
                .OnEntry(received.Add)
                .OnEntryFrom(LightTrigger.SwitchOn, received.Add);

            var transition = await FireThrough(member, machine, LightTrigger.SwitchOn);

            received.Count.ShouldBe(4);
            received.ShouldAllBe(item => item == transition);
            transition.Source.ShouldBe(LightState.Off);
            transition.Destination.ShouldBe(LightState.On);
            transition.Trigger.ShouldBe(LightTrigger.SwitchOn);
            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.FailedGuards.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Pass_The_Transition_In_Progress_To_The_Transition_Action_Of_A_Guarded_Permit()
        {
            var received = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, received.Add, "the light must have power");

            var transition = machine.Fire(LightTrigger.SwitchOn);

            received.ShouldBe([transition]);
        }

        [Fact]
        public void Should_Pass_The_Transition_In_Progress_To_The_Transition_Action_Of_A_Fallback()
        {
            var received = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitOtherwise(LightTrigger.SwitchOn, LightState.On, received.Add);

            var transition = machine.Fire(LightTrigger.SwitchOn);

            received.ShouldBe([transition]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Run_The_Actions_In_Order_Around_The_Commit(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add($"exit, state {machine.State}"))
                .Permit(LightTrigger.SwitchOn, LightState.On, () => log.Add($"transition action, state {machine.State}"));

            machine.Configure(LightState.On)
                .OnEntryFrom(LightTrigger.SwitchOn, () => log.Add($"entry from SwitchOn, state {machine.State}"))
                .OnEntry(() => log.Add($"entry, state {machine.State}"));

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            log.ShouldBe(
            [
                "exit, state Off",
                "transition action, state Off",
                "entry, state On",
                "entry from SwitchOn, state On"
            ]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Run_Several_Actions_Of_One_Kind_In_Registration_Order(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("first exit"))
                .OnExit(_ => log.Add("second exit"))
                .Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(_ => log.Add("first entry"))
                .OnEntry(() => log.Add("second entry"))
                .OnEntryFrom(LightTrigger.SwitchOn, () => log.Add("first entry from SwitchOn"))
                .OnEntryFrom(LightTrigger.SwitchOn, _ => log.Add("second entry from SwitchOn"));

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            log.ShouldBe(
            [
                "first exit",
                "second exit",
                "first entry",
                "second entry",
                "first entry from SwitchOn",
                "second entry from SwitchOn"
            ]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Run_No_Action_When_The_Trigger_Is_Blocked(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit Off"))
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, () => log.Add("switching on"), "the light must have power");

            machine.Configure(LightState.On).OnEntry(() => log.Add("entry On"));

            var transition = await FireThrough(member, machine, LightTrigger.SwitchOn);

            transition.Kind.ShouldBe(TransitionKind.Blocked);
            log.ShouldBeEmpty();
        }
    }

    public class ActionFaults : StateMachineFixture
    {
        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Propagate_An_Action_Exception_Unchanged(FiringMember member)
        {
            var failure = new InvalidOperationException("The relay is stuck.");
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, () => throw failure);

            var fire = () => FireThrough(member, machine, LightTrigger.SwitchOn);

            (await fire.ShouldThrowAsync<InvalidOperationException>()).ShouldBeSameAs(failure);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Stay_In_The_Source_And_Skip_The_Rest_When_An_Exit_Action_Throws(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("first exit"))
                .OnExit(() => throw new TimeoutException())
                .OnExit(() => log.Add("third exit"))
                .Permit(LightTrigger.SwitchOn, LightState.On, () => log.Add("transition action"));

            machine.Configure(LightState.On).OnEntry(() => log.Add("entry"));

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(["first exit"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Stay_In_The_Source_And_Skip_The_Rest_When_The_Transition_Action_Throws(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .Permit(LightTrigger.SwitchOn, LightState.On, () => throw new TimeoutException());

            machine.Configure(LightState.On).OnEntry(() => log.Add("entry"));

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(["exit"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Keep_The_Destination_And_Skip_The_Rest_When_An_Entry_Action_Throws(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .Permit(LightTrigger.SwitchOn, LightState.On, () => log.Add("transition action"));

            machine.Configure(LightState.On)
                .OnEntry(() => throw new TimeoutException())
                .OnEntry(() => log.Add("second entry"))
                .OnEntryFrom(LightTrigger.SwitchOn, () => log.Add("entry from SwitchOn"));

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.On);
            log.ShouldBe(["exit", "transition action"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Keep_The_Destination_When_A_Trigger_Specific_Entry_Action_Throws(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => log.Add("entry"))
                .OnEntryFrom(LightTrigger.SwitchOn, () => throw new TimeoutException())
                .OnEntryFrom(LightTrigger.SwitchOn, () => log.Add("second entry from SwitchOn"));

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.On);
            log.ShouldBe(["entry"]);
        }
    }

    public class Reentry : StateMachineFixture
    {
        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Return_A_Reentered_Result(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            machine.Configure(LightState.On).PermitReentry(LightTrigger.Reset);

            var transition = await FireThrough(member, machine, LightTrigger.Reset);

            transition.Source.ShouldBe(LightState.On);
            transition.Destination.ShouldBe(LightState.On);
            transition.Trigger.ShouldBe(LightTrigger.Reset);
            transition.Kind.ShouldBe(TransitionKind.Reentered);
            transition.FailedGuards.ShouldBeEmpty();
            machine.State.ShouldBe(LightState.On);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Run_The_Exit_Actions_Then_The_Entry_Actions(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .OnExit(() => log.Add("exit"))
                .OnEntry(() => log.Add("entry"))
                .OnEntryFrom(LightTrigger.Reset, () => log.Add("entry from Reset"))
                .OnEntryFrom(LightTrigger.SwitchOn, () => log.Add("entry from SwitchOn"))
                .PermitReentry(LightTrigger.Reset);

            await FireThrough(member, machine, LightTrigger.Reset);

            log.ShouldBe(["exit", "entry", "entry from Reset"]);
        }

        [Fact]
        public void Should_Reenter_When_The_Guard_Passes()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            machine.Configure(LightState.On).PermitReentryIf(LightTrigger.Reset, () => true, "a reset must be allowed");

            var transition = machine.Fire(LightTrigger.Reset);

            transition.Kind.ShouldBe(TransitionKind.Reentered);
        }

        [Fact]
        public void Should_Return_A_Blocked_Result_When_The_Guard_Fails()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .OnExit(() => log.Add("exit"))
                .PermitReentryIf(LightTrigger.Reset, () => false, "a reset must be allowed");

            var transition = machine.Fire(LightTrigger.Reset);

            transition.Kind.ShouldBe(TransitionKind.Blocked);
            transition.FailedGuards.ShouldBe(["a reset must be allowed"]);
            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Reenter_When_A_Guarded_Reentry_Passes_Before_A_Guarded_Permit()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .PermitReentryIf(LightTrigger.Reset, () => true, "a reset must be allowed")
                .PermitIf(LightTrigger.Reset, LightState.Off, () => true, "switching off must be allowed");

            var transition = machine.Fire(LightTrigger.Reset);

            transition.Kind.ShouldBe(TransitionKind.Reentered);
        }

        [Fact]
        public void Should_Move_When_A_Guarded_Permit_Passes_Before_A_Guarded_Reentry()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .PermitReentryIf(LightTrigger.Reset, () => false, "a reset must be allowed")
                .PermitIf(LightTrigger.Reset, LightState.Off, () => true, "switching off must be allowed");

            var transition = machine.Fire(LightTrigger.Reset);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.Destination.ShouldBe(LightState.Off);
        }
    }

    public class InternalTransitions : StateMachineFixture
    {
        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Return_An_Internal_Result(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            machine.Configure(LightState.On).InternalTransition(LightTrigger.Flicker, () => { });

            var transition = await FireThrough(member, machine, LightTrigger.Flicker);

            transition.Source.ShouldBe(LightState.On);
            transition.Destination.ShouldBe(LightState.On);
            transition.Trigger.ShouldBe(LightTrigger.Flicker);
            transition.Kind.ShouldBe(TransitionKind.Internal);
            transition.FailedGuards.ShouldBeEmpty();
            machine.State.ShouldBe(LightState.On);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Run_The_Internal_Action_Without_Exit_Or_Entry_Actions(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .OnExit(() => log.Add("exit"))
                .OnEntry(() => log.Add("entry"))
                .OnEntryFrom(LightTrigger.Flicker, () => log.Add("entry from Flicker"))
                .InternalTransition(LightTrigger.Flicker, () => log.Add("flicker"));

            await FireThrough(member, machine, LightTrigger.Flicker);

            log.ShouldBe(["flicker"]);
        }

        [Fact]
        public void Should_Pass_The_Transition_In_Progress_To_The_Internal_Action()
        {
            var received = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            machine.Configure(LightState.On).InternalTransition(LightTrigger.Flicker, received.Add);

            var transition = machine.Fire(LightTrigger.Flicker);

            received.ShouldBe([transition]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Accept_The_Trigger_And_Change_Nothing_When_There_Is_No_Action(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .OnExit(() => log.Add("exit"))
                .OnEntry(() => log.Add("entry"))
                .InternalTransition(LightTrigger.Flicker);

            var transition = await FireThrough(member, machine, LightTrigger.Flicker);

            transition.Kind.ShouldBe(TransitionKind.Internal);
            machine.State.ShouldBe(LightState.On);
            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Run_The_Internal_Action_When_The_Guard_Passes()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .InternalTransitionIf(LightTrigger.Flicker, () => true, () => log.Add("flicker"), "the bulb must be loose");

            var transition = machine.Fire(LightTrigger.Flicker);

            transition.Kind.ShouldBe(TransitionKind.Internal);
            log.ShouldBe(["flicker"]);
        }

        [Fact]
        public void Should_Pass_The_Transition_In_Progress_To_The_Internal_Action_Of_A_Guarded_Registration()
        {
            var received = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            machine.Configure(LightState.On).InternalTransitionIf(LightTrigger.Flicker, () => true, received.Add, "the bulb must be loose");

            var transition = machine.Fire(LightTrigger.Flicker);

            received.ShouldBe([transition]);
        }

        [Fact]
        public void Should_Accept_The_Trigger_When_A_Guarded_Registration_Without_An_Action_Passes()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            machine.Configure(LightState.On).InternalTransitionIf(LightTrigger.Flicker, () => true, "the bulb must be loose");

            var transition = machine.Fire(LightTrigger.Flicker);

            transition.Kind.ShouldBe(TransitionKind.Internal);
        }

        [Fact]
        public void Should_Return_A_Blocked_Result_When_The_Guard_Fails()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .InternalTransitionIf(LightTrigger.Flicker, () => false, () => log.Add("flicker"), "the bulb must be loose");

            var transition = machine.Fire(LightTrigger.Flicker);

            transition.Kind.ShouldBe(TransitionKind.Blocked);
            transition.FailedGuards.ShouldBe(["the bulb must be loose"]);
            log.ShouldBeEmpty();
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Propagate_An_Internal_Action_Exception_And_Leave_The_State_Unchanged(FiringMember member)
        {
            var failure = new InvalidOperationException("The bulb is loose.");
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            machine.Configure(LightState.On).InternalTransition(LightTrigger.Flicker, () => throw failure);

            var fire = () => FireThrough(member, machine, LightTrigger.Flicker);

            (await fire.ShouldThrowAsync<InvalidOperationException>()).ShouldBeSameAs(failure);
            machine.State.ShouldBe(LightState.On);
        }
    }

    public class DynamicDestinations : StateMachineFixture
    {
        [Fact]
        public void Should_Move_To_The_State_The_Function_Selects()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.Toggle, () => LightState.On);

            var transition = machine.Fire(LightTrigger.Toggle);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.Destination.ShouldBe(LightState.On);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Select_The_Destination_When_The_Trigger_Is_Fired()
        {
            var selected = LightState.On;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.Toggle, () => selected);
            selected = LightState.Broken;

            var transition = machine.Fire(LightTrigger.Toggle);

            transition.Destination.ShouldBe(LightState.Broken);
        }

        [Fact]
        public void Should_Move_To_A_Selected_State_That_Has_No_Configuration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.Toggle, () => LightState.Broken);

            machine.Fire(LightTrigger.Toggle);

            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public void Should_Pass_The_Selected_Destination_To_Every_Action()
        {
            var received = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(received.Add)
                .PermitDynamic(LightTrigger.Toggle, () => LightState.On, received.Add);

            machine.Configure(LightState.On).OnEntry(received.Add);

            machine.Fire(LightTrigger.Toggle);

            received.Count.ShouldBe(3);
            received.ShouldAllBe(item => item.Destination == LightState.On);
        }

        [Fact]
        public void Should_Run_The_Transition_Action()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.Toggle, () => LightState.On, () => log.Add("toggling"));

            machine.Fire(LightTrigger.Toggle);

            log.ShouldBe(["toggling"]);
        }

        [Fact]
        public void Should_Reenter_When_The_Function_Selects_The_Current_State()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .OnExit(() => log.Add("exit"))
                .OnEntry(() => log.Add("entry"))
                .OnEntryFrom(LightTrigger.Toggle, () => log.Add("entry from Toggle"))
                .PermitDynamic(LightTrigger.Toggle, () => LightState.On, () => log.Add("transition action"));

            var transition = machine.Fire(LightTrigger.Toggle);

            transition.Kind.ShouldBe(TransitionKind.Reentered);
            transition.Destination.ShouldBe(LightState.On);
            log.ShouldBe(["exit", "transition action", "entry", "entry from Toggle"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Propagate_A_Function_Exception_Unchanged(FiringMember member)
        {
            var failure = new InvalidOperationException("The light sensor is offline.");
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.Toggle, () => throw failure);

            var fire = () => FireThrough(member, machine, LightTrigger.Toggle);

            (await fire.ShouldThrowAsync<InvalidOperationException>()).ShouldBeSameAs(failure);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Leave_The_State_Unchanged_And_Run_No_Action_When_The_Function_Throws(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .PermitDynamic(LightTrigger.Toggle, () => throw new TimeoutException(), () => log.Add("transition action"));

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.Toggle));

            machine.State.ShouldBe(LightState.Off);
            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Move_When_The_Guard_Passes()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true,
                "the light must have power");

            var transition = machine.Fire(LightTrigger.Toggle);

            transition.Destination.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Run_The_Transition_Action_Of_A_Guarded_Registration()
        {
            var log = new List<string>();
            var received = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true, () => log.Add("toggling"),
                    "the light must have power");

            machine.Configure(LightState.On)
                .PermitDynamicIf(LightTrigger.Toggle, () => LightState.Off, () => true, received.Add, "the light must have power");

            machine.Fire(LightTrigger.Toggle);
            var transition = machine.Fire(LightTrigger.Toggle);

            log.ShouldBe(["toggling"]);
            received.ShouldBe([transition]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Not_Call_The_Function_When_The_Guard_Fails(FiringMember member)
        {
            var calls = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamicIf(LightTrigger.Toggle, () => SelectOn(calls), () => false, "the light must have power");

            var transition = await FireThrough(member, machine, LightTrigger.Toggle);

            transition.Kind.ShouldBe(TransitionKind.Blocked);
            calls.ShouldBeEmpty();
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Select_The_Destination_Before_The_Exit_Actions(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .PermitDynamic(LightTrigger.Toggle, () => SelectOn(log), () => log.Add("transition action"));

            machine.Configure(LightState.On).OnEntry(() => log.Add("entry"));

            await FireThrough(member, machine, LightTrigger.Toggle);

            log.ShouldBe(["select", "exit", "transition action", "entry"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Call_The_Function_Once_Per_Firing(FiringMember member)
        {
            var calls = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(_ => { })
                .PermitDynamic(LightTrigger.Toggle, () => SelectOn(calls), _ => { });

            machine.Configure(LightState.On).OnEntry(_ => { });

            await FireThrough(member, machine, LightTrigger.Toggle);

            calls.ShouldBe(["select"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Throw_When_The_Function_Returns_Null(FiringMember member)
        {
            var machine = new StateMachine<string, string>("off");

            // Returns null deliberately: the null check is the behaviour under test.
            machine.Configure("off").PermitDynamic("flip", () => null!);

            var fire = () => FireThrough(member, machine, "flip");

            (await fire.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldBe(
                "Trigger 'flip' cannot leave state 'off': its destination function returned null. " +
                "Return a state from the function, or guard the registration with PermitDynamicIf so the trigger is blocked " +
                "when there is no destination.");
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Leave_The_State_Unchanged_And_Run_No_Action_When_The_Function_Returns_Null(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<string, string>("off");

            // Returns null deliberately: the null check is the behaviour under test.
            machine.Configure("off")
                .OnExit(() => log.Add("exit"))
                .PermitDynamic("flip", () => null!, () => log.Add("transition action"));

            await Should.ThrowAsync<InvalidOperationException>(() => FireThrough(member, machine, "flip"));

            machine.State.ShouldBe("off");
            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Move_To_A_Listed_Destination()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamic(LightTrigger.Toggle, () => LightState.Broken, possibleDestinations: [LightState.On, LightState.Broken]);

            var transition = machine.Fire(LightTrigger.Toggle);

            transition.Destination.ShouldBe(LightState.Broken);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public void Should_Reenter_When_The_Current_State_Is_Listed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamic(LightTrigger.Toggle, () => LightState.Off, possibleDestinations: [LightState.On, LightState.Off]);

            var transition = machine.Fire(LightTrigger.Toggle);

            transition.Kind.ShouldBe(TransitionKind.Reentered);
        }

        [Fact]
        public void Should_Accept_A_Destination_Listed_Twice()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamic(LightTrigger.Toggle, () => LightState.On, possibleDestinations: [LightState.On, LightState.On]);

            machine.Fire(LightTrigger.Toggle);

            machine.State.ShouldBe(LightState.On);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Throw_When_The_Function_Returns_An_Unlisted_State(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamic(LightTrigger.Toggle, () => LightState.Broken, possibleDestinations: [LightState.On]);

            var fire = () => FireThrough(member, machine, LightTrigger.Toggle);

            (await fire.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldBe(
                "Trigger 'Toggle' cannot leave state 'Off': its destination function returned 'Broken', which is not one of its " +
                "possible destinations. Add 'Broken' to possibleDestinations, or correct the function.");
        }

        [Fact]
        public void Should_Throw_When_The_Function_Returns_The_Current_State_And_It_Is_Not_Listed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamic(LightTrigger.Toggle, () => LightState.Off, possibleDestinations: [LightState.On]);

            var fire = () => machine.Fire(LightTrigger.Toggle);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Toggle' cannot leave state 'Off': its destination function returned 'Off', which is not one of its " +
                "possible destinations. Add 'Off' to possibleDestinations, or correct the function.");
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Keep_The_State_And_Run_No_Action_When_The_Function_Returns_An_Unlisted_State(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .PermitDynamic(LightTrigger.Toggle, () => LightState.Broken, () => log.Add("transition action"),
                    possibleDestinations: [LightState.On]);

            machine.Configure(LightState.Broken).OnEntry(() => log.Add("entry"));

            await Should.ThrowAsync<InvalidOperationException>(() => FireThrough(member, machine, LightTrigger.Toggle));

            machine.State.ShouldBe(LightState.Off);
            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Throw_When_A_Function_Given_The_Payload_Returns_An_Unlisted_State()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitDynamicIf(dim, level => level > 100 ? LightState.Broken : LightState.On, level => level > 0,
                    "the level must be above zero", [LightState.On]);

            var fire = () => machine.Fire(dim, 101);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Dim' cannot leave state 'Off': its destination function returned 'Broken', which is not one of its " +
                "possible destinations. Add 'Broken' to possibleDestinations, or correct the function.");
        }

        [Fact]
        public void Should_Evaluate_As_Permitted_When_The_Function_Would_Return_An_Unlisted_State()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamic(LightTrigger.Toggle, () => LightState.Broken, possibleDestinations: [LightState.On]);

            var evaluation = machine.EvaluateTrigger(LightTrigger.Toggle);

            evaluation.Status.ShouldBe(TriggerStatus.Permitted);
        }

        [Fact]
        public void Should_Keep_The_Listed_Destinations_When_The_Collection_Is_Changed_Afterwards()
        {
            var destinations = new List<LightState> { LightState.On };
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamic(LightTrigger.Toggle, () => LightState.Broken, possibleDestinations: destinations);

            destinations.Add(LightState.Broken);

            Should.Throw<InvalidOperationException>(() => machine.Fire(LightTrigger.Toggle));

            machine.State.ShouldBe(LightState.Off);
        }

        private static LightState SelectOn(List<string> calls)
        {
            calls.Add("select");
            return LightState.On;
        }
    }

    public class Payloads : StateMachineFixture
    {
        [Fact]
        public void Should_Return_A_Descriptor_For_The_Trigger()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            dim.Trigger.ShouldBe(LightTrigger.Dim);
        }

        [Fact]
        public void Should_Return_An_Equal_Descriptor_When_The_Same_Payload_Type_Is_Declared_Again()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var first = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            var second = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            second.ShouldBe(first);
        }

        [Fact]
        public void Should_Throw_When_A_Different_Payload_Type_Is_Declared()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            var declare = () => machine.SetTriggerPayload<string>(LightTrigger.Dim);

            declare.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Dim' already has payload type 'Int32', so it cannot have payload type 'String' as well. " +
                "Declare each trigger's payload type once.");
        }

        [Fact]
        public void Should_Throw_When_A_Payload_Type_Is_Declared_After_The_First_Fire()
        {
            var machine = CreateSwitchableLight();
            machine.Fire(LightTrigger.SwitchOn);

            var declare = () => machine.SetTriggerPayload<int>(LightTrigger.Dim);

            declare.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Dim' cannot have its payload type declared: configuration closed when the first trigger was fired. " +
                "Declare payload types before firing.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_To_Declare_Is_Null()
        {
            var machine = new StateMachine<string, string>("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var declare = () => machine.SetTriggerPayload<int>(null);
#pragma warning restore CS8625

            declare.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Carry_The_Payload_In_The_Result()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).Permit(LightTrigger.Dim, LightState.On);

            var transition = machine.Fire(dim, 40);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.Trigger.ShouldBe(LightTrigger.Dim);
            transition.Payload.ShouldBe(40);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Allow_A_Plain_Registration_On_A_Declared_Trigger()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off).PermitIf(LightTrigger.Dim, LightState.On, () => true, () => log.Add("transition action"));

            machine.Fire(dim, 40);

            log.ShouldBe(["transition action"]);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Accept_A_Payload_Type_Declared_After_The_Trigger_Is_Registered()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.Dim, LightState.On);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            var transition = machine.Fire(dim, 40);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.Payload.ShouldBe(40);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Pass_The_Payload_To_The_Guard()
        {
            var received = new List<int>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off).PermitIf(dim, LightState.On, brightness =>
            {
                received.Add(brightness);
                return true;
            });

            machine.Fire(dim, 40);

            received.ShouldBe([40]);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Describe_A_Failed_Payload_Guard_By_Its_Source_Text_And_Carry_The_Payload()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).PermitIf(dim, LightState.On, brightness => brightness > 50);

            var transition = machine.Fire(dim, 40);

            transition.Kind.ShouldBe(TransitionKind.Blocked);
            transition.FailedGuards.ShouldBe(["brightness => brightness > 50"]);
            transition.Payload.ShouldBe(40);
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Pass_The_Payload_To_The_Transition_Action()
        {
            var received = new List<int>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).Permit(dim, LightState.On, received.Add);

            machine.Fire(dim, 40);

            received.ShouldBe([40]);
        }

        [Fact]
        public void Should_Pass_The_Payload_And_The_Transition_To_The_Transition_Action()
        {
            var received = new List<(int Brightness, Transition<LightState, LightTrigger> Transition)>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .Permit(dim, LightState.On, (brightness, transition) => received.Add((brightness, transition)));

            var result = machine.Fire(dim, 40);

            received.ShouldBe([(40, result)]);
        }

        [Fact]
        public void Should_Pass_The_Payload_To_The_Guarded_Transition_Action()
        {
            var received = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitIf(dim, LightState.On, brightness => brightness > 50, brightness => received.Add($"bright {brightness}"))
                .PermitIf(dim, LightState.Broken, brightness => brightness <= 50,
                    (brightness, transition) => received.Add($"dim {brightness} to {transition.Destination}"));

            machine.Fire(dim, 40);

            received.ShouldBe(["dim 40 to Broken"]);
        }

        [Fact]
        public void Should_Pass_The_Payload_To_The_Fallback_Action()
        {
            var received = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitIf(dim, LightState.On, brightness => brightness > 50)
                .PermitOtherwise(dim, LightState.Broken, brightness => received.Add($"fallback {brightness}"));

            machine.Fire(dim, 40);

            received.ShouldBe(["fallback 40"]);
        }

        [Fact]
        public void Should_Pass_The_Payload_And_The_Transition_To_The_Fallback_Action()
        {
            var received = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitIf(dim, LightState.On, brightness => brightness > 50)
                .PermitOtherwise(dim, LightState.Broken,
                    (brightness, transition) => received.Add($"fallback {brightness} to {transition.Destination}"));

            machine.Fire(dim, 40);

            received.ShouldBe(["fallback 40 to Broken"]);
        }

        [Fact]
        public void Should_Pass_The_Payload_To_Entry_Actions_For_The_Trigger()
        {
            var received = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).Permit(LightTrigger.Dim, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(transition => received.Add($"entry {transition.Payload}"))
                .OnEntryFrom(dim, brightness => received.Add($"entry from Dim {brightness}"))
                .OnEntryFrom(dim, (brightness, transition) => received.Add($"entry from Dim {brightness} via {transition.Trigger}"));

            machine.Fire(dim, 40);

            received.ShouldBe(["entry 40", "entry from Dim 40", "entry from Dim 40 via Dim"]);
        }

        [Fact]
        public void Should_Pass_The_Payload_To_The_Internal_Action()
        {
            var received = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.On).InternalTransition(dim, brightness => received.Add($"dim to {brightness}"));

            var transition = machine.Fire(dim, 40);

            transition.Kind.ShouldBe(TransitionKind.Internal);
            transition.Payload.ShouldBe(40);
            received.ShouldBe(["dim to 40"]);
        }

        [Fact]
        public void Should_Pass_The_Payload_And_The_Transition_To_The_Internal_Action()
        {
            var received = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.On)
                .InternalTransition(dim, (brightness, transition) => received.Add($"dim to {brightness} in {transition.Source}"));

            machine.Fire(dim, 40);

            received.ShouldBe(["dim to 40 in On"]);
        }

        [Fact]
        public void Should_Pass_The_Payload_To_A_Guarded_Internal_Transition()
        {
            var received = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.On)
                .InternalTransitionIf(dim, brightness => brightness == 0)
                .InternalTransitionIf(dim, brightness => brightness > 50, brightness => received.Add($"bright {brightness}"))
                .InternalTransitionIf(dim, brightness => brightness > 0,
                    (brightness, transition) => received.Add($"dim {brightness} as {transition.Kind}"));

            machine.Fire(dim, 0);
            machine.Fire(dim, 80);
            machine.Fire(dim, 40);

            received.ShouldBe(["bright 80", "dim 40 as Internal"]);
        }

        [Fact]
        public void Should_Pass_The_Payload_To_A_Reentry_Guard()
        {
            var received = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.On)
                .OnEntry(() => received.Add("entry"))
                .PermitReentryIf(dim, brightness =>
                {
                    received.Add($"guard {brightness}");
                    return true;
                });

            var transition = machine.Fire(dim, 40);

            transition.Kind.ShouldBe(TransitionKind.Reentered);
            received.ShouldBe(["guard 40", "entry"]);
        }

        [Fact]
        public void Should_Pass_The_Payload_To_The_Destination_Function()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).PermitDynamic(dim, brightness => brightness > 0 ? LightState.On : LightState.Off);

            var transition = machine.Fire(dim, 40);

            transition.Destination.ShouldBe(LightState.On);
            transition.Kind.ShouldBe(TransitionKind.Transitioned);
        }

        [Fact]
        public void Should_Pass_The_Payload_To_The_Transition_Action_Of_A_Dynamic_Permit()
        {
            var received = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off).PermitDynamic(dim, _ => LightState.On, brightness => received.Add($"dim to {brightness}"));

            machine.Configure(LightState.On)
                .PermitDynamic(dim, _ => LightState.Off,
                    (brightness, transition) => received.Add($"dim to {brightness} into {transition.Destination}"));

            machine.Fire(dim, 40);
            machine.Fire(dim, 0);

            received.ShouldBe(["dim to 40", "dim to 0 into Off"]);
        }

        [Fact]
        public void Should_Pass_The_Payload_To_A_Guarded_Destination_Function()
        {
            var received = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitDynamicIf(dim, _ => LightState.Broken, brightness => brightness > 100)
                .PermitDynamicIf(dim, _ => LightState.Off, brightness => brightness == 0, brightness => received.Add($"off {brightness}"))
                .PermitDynamicIf(dim, brightness => brightness > 0 ? LightState.On : LightState.Off, brightness => brightness > 0,
                    (brightness, transition) => received.Add($"dim {brightness} into {transition.Destination}"));

            var transition = machine.Fire(dim, 40);

            transition.Destination.ShouldBe(LightState.On);
            received.ShouldBe(["dim 40 into On"]);
        }

        [Fact]
        public void Should_Throw_When_A_Declared_Trigger_Is_Fired_Without_A_Payload()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).Permit(LightTrigger.Dim, LightState.On);

            var fire = () => machine.Fire(LightTrigger.Dim);

            fire.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' was fired without a payload, but its payload type on this machine is 'Int32'. " +
                "Fire it with the descriptor SetTriggerPayload<Int32>(Dim) returned. (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Leave_The_State_Unchanged_And_Run_No_Guard_When_The_Payload_Is_Missing()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off).PermitIf(LightTrigger.Dim, LightState.On, () =>
            {
                log.Add("guard");
                return true;
            });

            Should.Throw<ArgumentException>(() => machine.Fire(LightTrigger.Dim));

            machine.State.ShouldBe(LightState.Off);
            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Throw_When_An_Undeclared_Trigger_Is_Fired_With_A_Payload()
        {
            var dim = new StateMachine<LightState, LightTrigger>(LightState.Off).SetTriggerPayload<int>(LightTrigger.Dim);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.Dim, LightState.On);

            var fire = () => machine.Fire(dim, 40);

            fire.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' was fired with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Throw_When_A_Trigger_Is_Fired_With_A_Payload_Of_Another_Type()
        {
            var dim = new StateMachine<LightState, LightTrigger>(LightState.Off).SetTriggerPayload<string>(LightTrigger.Dim);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).Permit(LightTrigger.Dim, LightState.On);

            var fire = () => machine.Fire(dim, "low");

            fire.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' was fired with a payload of type 'String', but its payload type on this machine is 'Int32'. " +
                "Fire it with the descriptor SetTriggerPayload<Int32>(Dim) returned. (Parameter 'trigger')");

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Throw_When_The_Payload_Is_Null()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<string>(LightTrigger.Dim);
            machine.Configure(LightState.Off).Permit(LightTrigger.Dim, LightState.On);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var fire = () => machine.Fire<string>(dim, null);
#pragma warning restore CS8625

            fire.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("payload");
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Throw_When_The_Descriptor_Is_Null()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var fire = () => machine.Fire(default(TriggerWithPayload<LightTrigger, int>), 40);
#pragma warning restore CS8625

            fire.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }
    }

    public class RunToCompletion : StateMachineFixture
    {
        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Queue_A_Trigger_Fired_From_An_Entry_Action(FiringMember member)
        {
            var log = new List<string>();
            var queued = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    queued.Add(machine.Fire(LightTrigger.Break));
                    log.Add("entry");
                })
                .OnEntryFrom(LightTrigger.SwitchOn, () => log.Add("entry from SwitchOn"))
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Broken).OnEntry(() => log.Add("entry Broken"));

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            queued.Count.ShouldBe(1);
            queued[0].Kind.ShouldBe(TransitionKind.Queued);
            queued[0].Source.ShouldBe(LightState.On);
            queued[0].Destination.ShouldBe(LightState.On);
            queued[0].Trigger.ShouldBe(LightTrigger.Break);
            queued[0].FailedGuards.ShouldBeEmpty();
            log.ShouldBe(["entry", "entry from SwitchOn", "entry Broken"]);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Queue_A_Trigger_Fired_From_An_Exit_Action(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() =>
                {
                    var result = machine.Fire(LightTrigger.Break);
                    log.Add($"exit {result.Kind} in {result.Source}");
                })
                .Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => log.Add("entry On"))
                .Permit(LightTrigger.Break, LightState.Broken);

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            log.ShouldBe(["exit Queued in Off", "entry On"]);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Queue_A_Trigger_Fired_From_A_Transition_Action(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true,
                    () => log.Add($"transition action {machine.Fire(LightTrigger.Break).Kind}"));

            machine.Configure(LightState.On)
                .OnEntry(() => log.Add("entry On"))
                .Permit(LightTrigger.Break, LightState.Broken);

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            log.ShouldBe(["transition action Queued", "entry On"]);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Queue_A_Trigger_Fired_From_An_Internal_Action(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .InternalTransition(LightTrigger.Flicker, () => machine.Fire(LightTrigger.Break))
                .Permit(LightTrigger.Break, LightState.Broken);

            var transition = await FireThrough(member, machine, LightTrigger.Flicker);

            transition.Kind.ShouldBe(TransitionKind.Internal);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Run_Queued_Triggers_In_Firing_Order(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    machine.Fire(LightTrigger.Flicker);
                    machine.Fire(LightTrigger.Break);
                })
                .InternalTransition(LightTrigger.Flicker, () => log.Add("flicker"))
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Broken).OnEntry(() => log.Add("broken"));

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            log.ShouldBe(["flicker", "broken"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Return_The_Transition_For_Its_Own_Trigger_When_Queued_Triggers_Ran(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => machine.Fire(LightTrigger.Break))
                .Permit(LightTrigger.Break, LightState.Broken);

            var transition = await FireThrough(member, machine, LightTrigger.SwitchOn);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.Trigger.ShouldBe(LightTrigger.SwitchOn);
            transition.Destination.ShouldBe(LightState.On);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Carry_The_Payload_In_A_Queued_Result_And_Pass_It_When_The_Trigger_Runs(FiringMember member)
        {
            var received = new List<int>();
            var queued = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntryFrom(LightTrigger.SwitchOn, () => queued.Add(machine.Fire(dim, 40)))
                .InternalTransition(dim, received.Add);

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            queued.Single().Payload.ShouldBe(40);
            received.ShouldBe([40]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Check_The_Arguments_Of_A_Trigger_Fired_From_An_Action_When_It_Is_Fired(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    var fire = () => machine.Fire(LightTrigger.Dim);
                    log.Add(fire.ShouldThrow<ArgumentException>().ParamName ?? "no parameter");
                })
                .Permit(LightTrigger.Dim, LightState.Broken);

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            log.ShouldBe(["trigger"]);
            machine.State.ShouldBe(LightState.On);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Complete_A_Long_Chain_Of_Triggers_Fired_From_Entry_Actions(FiringMember member)
        {
            const int ChainLength = 100_000;
            var entries = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnEntry(() => FireNext(LightTrigger.SwitchOn))
                .Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => FireNext(LightTrigger.SwitchOff))
                .Permit(LightTrigger.SwitchOff, LightState.Off);

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            entries.ShouldBe(ChainLength);

            void FireNext(LightTrigger trigger)
            {
                entries++;

                if (entries < ChainLength)
                {
                    machine.Fire(trigger);
                }
            }
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Throw_From_The_Outermost_Fire_When_A_Queued_Trigger_Is_Unhandled(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    machine.Fire(LightTrigger.Reset);
                    machine.Fire(LightTrigger.Flicker);
                })
                .InternalTransition(LightTrigger.Flicker, () => log.Add("flicker"));

            var fire = () => FireThrough(member, machine, LightTrigger.SwitchOn);

            (await fire.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldBe(
                "Trigger 'Reset' is not handled in state 'On': the state has no registration for it. " +
                "Permit it with Configure(On).Permit(Reset, destination), or another registration for the trigger.");

            machine.State.ShouldBe(LightState.On);
            log.ShouldBeEmpty();
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Throw_From_The_Outermost_Fire_When_A_Queued_Trigger_Faults_And_Discard_The_Rest(FiringMember member)
        {
            var failure = new InvalidOperationException("The bulb blew.");
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    machine.Fire(LightTrigger.Break);
                    machine.Fire(LightTrigger.Reset);
                })
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Broken)
                .OnEntry(() => throw failure)
                .InternalTransition(LightTrigger.Reset, () => log.Add("reset"));

            var fire = () => FireThrough(member, machine, LightTrigger.SwitchOn);

            (await fire.ShouldThrowAsync<InvalidOperationException>()).ShouldBeSameAs(failure);
            machine.State.ShouldBe(LightState.Broken);
            log.ShouldBeEmpty();
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Discard_Queued_Triggers_When_The_Current_Firing_Faults(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => machine.Fire(LightTrigger.Flicker))
                .OnEntry(() => throw new TimeoutException())
                .InternalTransition(LightTrigger.Flicker, () => log.Add("flicker"));

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.On);
            log.ShouldBeEmpty();
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Fire_Again_After_A_Firing_Failed(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntryFrom(LightTrigger.SwitchOn, () =>
                {
                    machine.Fire(LightTrigger.Flicker);
                    throw new TimeoutException();
                })
                .InternalTransition(LightTrigger.Flicker, () => log.Add("flicker"));

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));

            var transition = await FireThrough(member, machine, LightTrigger.Flicker);

            transition.Kind.ShouldBe(TransitionKind.Internal);
            log.ShouldBe(["flicker"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Queue_A_Trigger_Fired_From_An_Action_After_A_Guard_Threw(FiringMember member)
        {
            var guardThrows = true;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => guardThrows ? throw new TimeoutException() : true);

            machine.Configure(LightState.On)
                .OnEntry(() => machine.Fire(LightTrigger.Break))
                .Permit(LightTrigger.Break, LightState.Broken);

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));
            guardThrows = false;

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.Broken);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Throw_When_A_Guard_Fires_A_Trigger(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => machine.Fire(LightTrigger.Break).Kind == TransitionKind.Queued)
                .Permit(LightTrigger.Break, LightState.Broken);

            var fire = () => FireThrough(member, machine, LightTrigger.SwitchOn);

            (await fire.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldBe(
                "Trigger 'Break' cannot be fired from a guard or a destination function: they decide what a trigger does " +
                "and must not fire one. Fire it from an action, where it is queued.");

            machine.State.ShouldBe(LightState.Off);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Throw_When_A_Destination_Function_Fires_A_Trigger(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamic(LightTrigger.Toggle, () => machine.Fire(LightTrigger.Break).Destination)
                .Permit(LightTrigger.Break, LightState.Broken);

            var fire = () => FireThrough(member, machine, LightTrigger.Toggle);

            (await fire.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldBe(
                "Trigger 'Break' cannot be fired from a guard or a destination function: they decide what a trigger does " +
                "and must not fire one. Fire it from an action, where it is queued.");

            machine.State.ShouldBe(LightState.Off);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Queue_A_Trigger_Fired_From_An_Action_After_The_Guards_Passed(FiringMember member)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => machine.Fire(LightTrigger.Break))
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true);

            machine.Configure(LightState.On).Permit(LightTrigger.Break, LightState.Broken);

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public async Task Should_Throw_When_Another_Thread_Fires_While_A_Firing_Is_In_Progress()
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            using var entered = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    entered.Set();
                    release.Wait(cancellationToken);
                })
                .Permit(LightTrigger.SwitchOff, LightState.Off);

            var firing = Task.Run(() => machine.Fire(LightTrigger.SwitchOn), cancellationToken);
            entered.Wait(cancellationToken);

            try
            {
                var overlapping = () => machine.Fire(LightTrigger.SwitchOff);

                overlapping.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                    "Trigger 'SwitchOff' cannot be fired: another thread is firing a trigger or running a query on this machine. " +
                    "The calls must not overlap; serialise them.");
            }
            finally
            {
                release.Set();
            }

            var transition = await firing;

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Allow_Calls_From_Different_Threads_That_Do_Not_Overlap()
        {
            var machine = CreateSwitchableLight();

            await Task.Run(() => machine.Fire(LightTrigger.SwitchOn), TestContext.Current.CancellationToken);
            var transition = machine.Fire(LightTrigger.SwitchOff);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            machine.State.ShouldBe(LightState.Off);
        }
    }

    public class IsReentry : StateMachineFixture
    {
        [Fact]
        public void Should_Be_True_When_The_Machine_Reentered_Its_State()
        {
            var machine = CreateLightWithEveryOutcome();

            var transition = machine.Fire(LightTrigger.Reset);

            transition.Kind.ShouldBe(TransitionKind.Reentered);
            transition.IsReentry.ShouldBeTrue();
        }

        [Fact]
        public void Should_Be_False_When_The_State_Changed()
        {
            var machine = CreateLightWithEveryOutcome();

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.IsReentry.ShouldBeFalse();
        }

        [Fact]
        public void Should_Be_False_For_An_Internal_Transition()
        {
            var machine = CreateLightWithEveryOutcome();

            var transition = machine.Fire(LightTrigger.Flicker);

            transition.Kind.ShouldBe(TransitionKind.Internal);
            transition.IsReentry.ShouldBeFalse();
        }

        [Fact]
        public void Should_Be_False_For_A_Blocked_Trigger()
        {
            var machine = CreateLightWithEveryOutcome();

            var transition = machine.Fire(LightTrigger.Break);

            transition.Kind.ShouldBe(TransitionKind.Blocked);
            transition.IsReentry.ShouldBeFalse();
        }

        [Fact]
        public void Should_Be_False_For_A_Queued_Trigger()
        {
            var queued = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .InternalTransition(LightTrigger.Flicker, () => queued.Add(machine.Fire(LightTrigger.Reset)))
                .PermitReentry(LightTrigger.Reset);

            machine.Fire(LightTrigger.Flicker);

            queued.Count.ShouldBe(1);
            queued[0].Kind.ShouldBe(TransitionKind.Queued);
            queued[0].IsReentry.ShouldBeFalse();
        }
    }

    public class States : StateMachineFixture
    {
        [Fact]
        public void Should_Throw_When_The_Observer_Is_Null()
        {
            var machine = CreateSwitchableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var subscribe = () => machine.States.Subscribe(null);
#pragma warning restore CS8625

            subscribe.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("observer");
        }

        [Fact]
        public void Should_Give_A_New_Subscriber_The_Initial_State()
        {
            var states = new List<LightState>();
            var machine = CreateSwitchableLight();

            using var subscription = machine.States.Subscribe(states.Add);

            states.ShouldBe([LightState.Off]);
        }

        [Fact]
        public void Should_Give_A_Late_Subscriber_Only_The_Current_State()
        {
            var states = new List<LightState>();
            var machine = CreateSwitchableLight();
            machine.Fire(LightTrigger.SwitchOn);
            machine.Fire(LightTrigger.SwitchOff);
            machine.Fire(LightTrigger.SwitchOn);

            using var subscription = machine.States.Subscribe(states.Add);

            states.ShouldBe([LightState.On]);
        }

        [Fact]
        public void Should_Notify_Every_Subscriber_Of_Each_Change()
        {
            var first = new List<LightState>();
            var second = new List<LightState>();
            var machine = CreateSwitchableLight();
            using var firstSubscription = machine.States.Subscribe(first.Add);
            using var secondSubscription = machine.States.Subscribe(second.Add);

            machine.Fire(LightTrigger.SwitchOn);
            machine.Fire(LightTrigger.SwitchOff);

            first.ShouldBe([LightState.Off, LightState.On, LightState.Off]);
            second.ShouldBe([LightState.Off, LightState.On, LightState.Off]);
        }

        [Fact]
        public void Should_Not_Notify_When_The_State_Did_Not_Change()
        {
            var states = new List<LightState>();
            var machine = CreateLightWithEveryOutcome();
            using var subscription = machine.States.Subscribe(states.Add);

            machine.Fire(LightTrigger.Reset);
            machine.Fire(LightTrigger.Flicker);
            machine.Fire(LightTrigger.Break);
            machine.Fire(LightTrigger.SwitchOn);

            // The last trigger changes the state, which proves the subscription was live throughout.
            states.ShouldBe([LightState.Off, LightState.On]);
        }

        [Fact]
        public void Should_Stop_Notifying_When_The_Subscription_Is_Disposed()
        {
            var disposed = new List<LightState>();
            var remaining = new List<LightState>();
            var machine = CreateSwitchableLight();
            var subscription = machine.States.Subscribe(disposed.Add);
            using var remainingSubscription = machine.States.Subscribe(remaining.Add);
            machine.Fire(LightTrigger.SwitchOn);

            subscription.Dispose();
            subscription.Dispose();
            machine.Fire(LightTrigger.SwitchOff);

            disposed.ShouldBe([LightState.Off, LightState.On]);
            remaining.ShouldBe([LightState.Off, LightState.On, LightState.Off]);
        }

        [Fact]
        public void Should_Compose_With_Standard_Operators()
        {
            var descriptions = new List<string>();
            var machine = CreateSwitchableLight();

            using var subscription = machine.States
                .Skip(1)
                .Where(state => state == LightState.On)
                .Select(state => $"now {state}")
                .Subscribe(descriptions.Add);

            machine.Fire(LightTrigger.SwitchOn);
            machine.Fire(LightTrigger.SwitchOff);
            machine.Fire(LightTrigger.SwitchOn);

            descriptions.ShouldBe(["now On", "now On"]);
        }
    }

    public class Transitioned : StateMachineFixture
    {
        [Fact]
        public void Should_Throw_When_The_Observer_Is_Null()
        {
            var machine = CreateSwitchableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var subscribe = () => machine.Transitioned.Subscribe(null);
#pragma warning restore CS8625

            subscribe.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("observer");
        }

        [Fact]
        public void Should_Notify_With_The_Transition_Fire_Returns()
        {
            var transitions = new List<Transition<LightState, LightTrigger>>();
            var machine = CreateSwitchableLight();
            using var subscription = machine.Transitioned.Subscribe(transitions.Add);

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transitions.Count.ShouldBe(1);
            transitions[0].ShouldBeSameAs(transition);
        }

        [Fact]
        public void Should_Not_Replay_Earlier_Transitions()
        {
            var triggers = new List<LightTrigger>();
            var machine = CreateSwitchableLight();
            machine.Fire(LightTrigger.SwitchOn);

            using var subscription = machine.Transitioned.Select(transition => transition.Trigger).Subscribe(triggers.Add);
            machine.Fire(LightTrigger.SwitchOff);

            triggers.ShouldBe([LightTrigger.SwitchOff]);
        }

        [Fact]
        public void Should_Notify_Only_Of_Changes_Of_State_And_Reentries()
        {
            var kinds = new List<TransitionKind>();
            var machine = CreateLightWithEveryOutcome();
            using var subscription = machine.Transitioned.Select(transition => transition.Kind).Subscribe(kinds.Add);

            machine.Fire(LightTrigger.Flicker);
            machine.Fire(LightTrigger.Break);
            machine.Fire(LightTrigger.Reset);
            machine.Fire(LightTrigger.SwitchOn);

            kinds.ShouldBe([TransitionKind.Reentered, TransitionKind.Transitioned]);
        }

        [Fact]
        public void Should_Stop_Notifying_When_The_Subscription_Is_Disposed()
        {
            var triggers = new List<LightTrigger>();
            var machine = CreateSwitchableLight();
            var subscription = machine.Transitioned.Subscribe(transition => triggers.Add(transition.Trigger));
            machine.Fire(LightTrigger.SwitchOn);

            subscription.Dispose();
            machine.Fire(LightTrigger.SwitchOff);

            triggers.ShouldBe([LightTrigger.SwitchOn]);
        }
    }

    public class TransitionCompleted : StateMachineFixture
    {
        [Fact]
        public void Should_Notify_With_The_Transition_Fire_Returns()
        {
            var transitions = new List<Transition<LightState, LightTrigger>>();
            var machine = CreateSwitchableLight();
            using var subscription = machine.TransitionCompleted.Subscribe(transitions.Add);

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transitions.Count.ShouldBe(1);
            transitions[0].ShouldBeSameAs(transition);
        }

        [Fact]
        public void Should_Not_Replay_Earlier_Transitions()
        {
            var triggers = new List<LightTrigger>();
            var machine = CreateSwitchableLight();
            machine.Fire(LightTrigger.SwitchOn);

            using var subscription = machine.TransitionCompleted.Select(transition => transition.Trigger).Subscribe(triggers.Add);
            machine.Fire(LightTrigger.SwitchOff);

            triggers.ShouldBe([LightTrigger.SwitchOff]);
        }

        [Fact]
        public void Should_Notify_Only_Of_Changes_Of_State_And_Reentries()
        {
            var kinds = new List<TransitionKind>();
            var machine = CreateLightWithEveryOutcome();
            using var subscription = machine.TransitionCompleted.Select(transition => transition.Kind).Subscribe(kinds.Add);

            machine.Fire(LightTrigger.Flicker);
            machine.Fire(LightTrigger.Break);
            machine.Fire(LightTrigger.Reset);
            machine.Fire(LightTrigger.SwitchOn);

            kinds.ShouldBe([TransitionKind.Reentered, TransitionKind.Transitioned]);
        }
    }

    public class Notifications : StateMachineFixture
    {
        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Arrive_At_Fixed_Points_In_The_Transition_Order(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .Permit(LightTrigger.SwitchOn, LightState.On, () => log.Add("transition action"));

            machine.Configure(LightState.On)
                .OnEntry(() => log.Add("entry"))
                .OnEntryFrom(LightTrigger.SwitchOn, () => log.Add("entry from SwitchOn"));

            // Subscribed in the reverse of the order they are notified in, so the order cannot come from subscribing.
            using var completed = machine.TransitionCompleted.Subscribe(_ => log.Add("TransitionCompleted"));
            using var states = machine.States.Skip(1).Subscribe(state => log.Add($"States {state}"));
            using var transitioned = machine.Transitioned.Subscribe(_ => log.Add($"Transitioned in {machine.State}"));

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            log.ShouldBe([
                "exit", "transition action", "Transitioned in On", "States On", "entry", "entry from SwitchOn", "TransitionCompleted"]);
        }

        [Fact]
        public void Should_Arrive_On_The_Thread_That_Is_Firing()
        {
            var threadIds = new List<int>();
            var machine = CreateSwitchableLight();
            using var transitioned = machine.Transitioned.Subscribe(_ => threadIds.Add(Environment.CurrentManagedThreadId));
            using var states = machine.States.Skip(1).Subscribe(_ => threadIds.Add(Environment.CurrentManagedThreadId));
            using var completed = machine.TransitionCompleted.Subscribe(_ => threadIds.Add(Environment.CurrentManagedThreadId));

            var firingThreadId = 0;

            var firing = new Thread(() =>
            {
                firingThreadId = Environment.CurrentManagedThreadId;
                machine.Fire(LightTrigger.SwitchOn);
            });

            firing.Start();
            firing.Join();

            firingThreadId.ShouldNotBe(Environment.CurrentManagedThreadId);
            threadIds.ShouldBe([firingThreadId, firingThreadId, firingThreadId]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Follow_The_Firing_Order_Of_Queued_Triggers(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    machine.Fire(LightTrigger.Break);
                    machine.Fire(LightTrigger.Reset);
                })
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Broken).Permit(LightTrigger.Reset, LightState.Off);

            using var transitioned = machine.Transitioned.Subscribe(transition => log.Add($"{transition.Trigger} {transition.Kind}"));
            using var states = machine.States.Skip(1).Subscribe(state => log.Add($"{state}"));
            using var completed = machine.TransitionCompleted.Subscribe(transition => log.Add($"{transition.Trigger} completed"));

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            log.ShouldBe([
                "SwitchOn Transitioned", "On", "SwitchOn completed",
                "Break Transitioned", "Broken", "Break completed",
                "Reset Transitioned", "Off", "Reset completed"]);
        }

        [Fact]
        public async Task Should_Wait_For_A_Slow_Subscriber_Before_Continuing()
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var entered = new TaskCompletionSource();
            using var release = new ManualResetEventSlim();
            var log = new List<string>();
            var machine = CreateSwitchableLight();

            using var slow = machine.Transitioned.Subscribe(_ =>
            {
                entered.SetResult();
                release.Wait(cancellationToken);
                log.Add("slow");
            });

            using var next = machine.Transitioned.Subscribe(_ => log.Add("next"));
            using var states = machine.States.Skip(1).Subscribe(state => log.Add($"{state}"));

            var firing = Task.Run(() => machine.Fire(LightTrigger.SwitchOn), cancellationToken);

            // Waiting for either means a missing notification fails the test instead of hanging it.
            var reached = await Task.WhenAny(entered.Task, firing);

            try
            {
                reached.ShouldBeSameAs(entered.Task);
                firing.IsCompleted.ShouldBeFalse();
                log.ShouldBeEmpty();
            }
            finally
            {
                release.Set();
            }

            await firing;

            log.ShouldBe(["slow", "next", "On"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Not_Arrive_When_An_Action_Throws_Before_The_Commit(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.SwitchOn, LightState.On, () => throw new TimeoutException())
                .Permit(LightTrigger.Break, LightState.Broken);

            using var transitioned = machine.Transitioned.Subscribe(transition => log.Add($"{transition.Trigger}"));
            using var states = machine.States.Skip(1).Subscribe(state => log.Add($"{state}"));
            using var completed = machine.TransitionCompleted.Subscribe(transition => log.Add($"{transition.Trigger} completed"));

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));
            await FireThrough(member, machine, LightTrigger.Break);

            // The second trigger is notified in full, which proves the first one's silence is not a dead subscription.
            log.ShouldBe(["Break", "Broken", "Break completed"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Not_Report_Completion_When_An_Entry_Action_Throws(FiringMember member)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => throw new TimeoutException())
                .Permit(LightTrigger.SwitchOff, LightState.Off);

            using var transitioned = machine.Transitioned.Subscribe(transition => log.Add($"{transition.Trigger}"));
            using var states = machine.States.Skip(1).Subscribe(state => log.Add($"{state}"));
            using var completed = machine.TransitionCompleted.Subscribe(transition => log.Add($"{transition.Trigger} completed"));

            await Should.ThrowAsync<TimeoutException>(() => FireThrough(member, machine, LightTrigger.SwitchOn));
            await FireThrough(member, machine, LightTrigger.SwitchOff);

            log.ShouldBe(["SwitchOn", "On", "SwitchOff", "Off", "SwitchOff completed"]);
        }
    }

    public class Subscribers : StateMachineFixture
    {
        [Fact]
        public void Should_Propagate_An_Exception_From_Transitioned_And_Skip_What_Follows()
        {
            var failure = new TimeoutException();
            var log = new List<string>();
            var machine = CreateLightLoggingEntry(log);
            using var throwing = machine.Transitioned.Subscribe(_ => throw failure);
            using var later = machine.Transitioned.Subscribe(_ => log.Add("later Transitioned"));
            using var states = machine.States.Skip(1).Subscribe(_ => log.Add("States"));
            using var completed = machine.TransitionCompleted.Subscribe(_ => log.Add("TransitionCompleted"));

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<TimeoutException>().ShouldBeSameAs(failure);
            machine.State.ShouldBe(LightState.On);
            log.ShouldBeEmpty();

            // Without the failing subscriber everything is notified, which proves the silence is not a dead subscription.
            throwing.Dispose();
            machine.Fire(LightTrigger.Reset);
            machine.Fire(LightTrigger.SwitchOff);

            log.ShouldBe(["later Transitioned", "entry", "TransitionCompleted", "later Transitioned", "States", "TransitionCompleted"]);
        }

        [Fact]
        public void Should_Propagate_An_Exception_From_States_And_Skip_What_Follows()
        {
            var failure = new TimeoutException();
            var log = new List<string>();
            var machine = CreateLightLoggingEntry(log);
            using var transitioned = machine.Transitioned.Subscribe(_ => log.Add("Transitioned"));
            using var throwing = machine.States.Skip(1).Subscribe(_ => throw failure);
            using var later = machine.States.Skip(1).Subscribe(_ => log.Add("later States"));
            using var completed = machine.TransitionCompleted.Subscribe(_ => log.Add("TransitionCompleted"));

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<TimeoutException>().ShouldBeSameAs(failure);
            machine.State.ShouldBe(LightState.On);
            log.ShouldBe(["Transitioned"]);
        }

        [Fact]
        public void Should_Propagate_An_Exception_From_TransitionCompleted_And_Skip_Later_Subscribers()
        {
            var failure = new TimeoutException();
            var log = new List<string>();
            var machine = CreateLightLoggingEntry(log);
            using var states = machine.States.Skip(1).Subscribe(_ => log.Add("States"));
            using var throwing = machine.TransitionCompleted.Subscribe(_ => throw failure);
            using var later = machine.TransitionCompleted.Subscribe(_ => log.Add("later TransitionCompleted"));

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<TimeoutException>().ShouldBeSameAs(failure);
            machine.State.ShouldBe(LightState.On);
            log.ShouldBe(["States", "entry"]);
        }

        [Fact]
        public void Should_Give_A_New_Subscriber_The_State_That_States_Was_Not_Notified_Of()
        {
            var existing = new List<LightState>();
            var added = new List<LightState>();
            var machine = CreateSwitchableLight();
            using var states = machine.States.Subscribe(existing.Add);
            var throwing = machine.Transitioned.Subscribe(_ => throw new TimeoutException());

            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOn));
            using var newStates = machine.States.Subscribe(added.Add);
            throwing.Dispose();
            machine.Fire(LightTrigger.SwitchOff);

            existing.ShouldBe([LightState.Off, LightState.Off]);
            added.ShouldBe([LightState.On, LightState.Off]);
        }

        [Fact]
        public void Should_Keep_A_Transitioned_Subscriber_That_Threw()
        {
            CountNotificationsOfAThrowingSubscriber((machine, onNotified) => machine.Transitioned.Subscribe(_ => onNotified.Invoke()))
                .ShouldBe(2);
        }

        [Fact]
        public void Should_Keep_A_States_Subscriber_That_Threw()
        {
            var received = new List<LightState>();
            var machine = CreateSwitchableLight();

            using var throwing = machine.States.Subscribe(state =>
            {
                received.Add(state);

                // The current state, received while subscribing, is let through; only the changes throw.
                if (received.Count > 1)
                {
                    throw new TimeoutException();
                }
            });

            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOn));
            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOff));

            received.ShouldBe([LightState.Off, LightState.On, LightState.Off]);
        }

        [Fact]
        public void Should_Keep_A_TransitionCompleted_Subscriber_That_Threw()
        {
            var notifications = CountNotificationsOfAThrowingSubscriber(
                (machine, onNotified) => machine.TransitionCompleted.Subscribe(_ => onNotified.Invoke()));

            notifications.ShouldBe(2);
        }

        [Fact]
        public void Should_Remove_A_States_Subscriber_That_Throws_On_The_Current_State()
        {
            var failure = new TimeoutException();
            var received = new List<LightState>();
            var others = new List<LightState>();
            var machine = CreateSwitchableLight();

            var subscribe = () => machine.States.Subscribe(state =>
            {
                received.Add(state);
                throw failure;
            });

            subscribe.ShouldThrow<TimeoutException>().ShouldBeSameAs(failure);

            using var other = machine.States.Subscribe(others.Add);
            machine.Fire(LightTrigger.SwitchOn);

            received.ShouldBe([LightState.Off]);
            others.ShouldBe([LightState.Off, LightState.On]);
        }

        [Fact]
        public void Should_Queue_A_Trigger_Fired_From_A_Notification()
        {
            var log = new List<string>();
            var machine = CreateLightLoggingEntry(log);

            using var firing = machine.Transitioned.Take(1).Subscribe(_ =>
            {
                var nested = machine.Fire(LightTrigger.SwitchOff);
                log.Add($"nested {nested.Kind}");
            });

            using var states = machine.States.Skip(1).Subscribe(state => log.Add($"{state}"));
            using var completed = machine.TransitionCompleted.Subscribe(transition => log.Add($"{transition.Trigger} completed"));

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Destination.ShouldBe(LightState.On);
            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(["nested Queued", "On", "entry", "SwitchOn completed", "Off", "SwitchOff completed"]);
        }

        [Fact]
        public void Should_Discard_A_Trigger_Fired_From_A_Notification_When_A_Later_Subscriber_Throws()
        {
            var nestedKinds = new List<TransitionKind>();
            var machine = CreateSwitchableLight();

            using var firing = machine.Transitioned.Take(1).Subscribe(_ => nestedKinds.Add(machine.Fire(LightTrigger.SwitchOff).Kind));
            var throwing = machine.Transitioned.Subscribe(_ => throw new TimeoutException());

            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOn));

            nestedKinds.ShouldBe([TransitionKind.Queued]);
            machine.State.ShouldBe(LightState.On);

            // One more trigger returns to Off; a trigger left in the queue would then fail, as Off does not handle it.
            throwing.Dispose();
            machine.Fire(LightTrigger.SwitchOff);

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Receive_The_New_State_Once_When_Subscribing_From_A_Transitioned_Notification()
        {
            var received = new List<LightState>();
            var machine = CreateSwitchableLight();
            using var subscribing = machine.Transitioned.Take(1).Subscribe(_ => machine.States.Subscribe(received.Add));

            machine.Fire(LightTrigger.SwitchOn);
            machine.Fire(LightTrigger.SwitchOff);

            received.ShouldBe([LightState.On, LightState.Off]);
        }

        [Fact]
        public void Should_Not_Notify_A_Later_Subscriber_That_An_Earlier_One_Unsubscribed()
        {
            var log = new List<string>();
            var machine = CreateSwitchableLight();
            IDisposable? second = null;

            using var first = machine.Transitioned.Subscribe(_ =>
            {
                log.Add("first");
                second?.Dispose();
            });

            second = machine.Transitioned.Subscribe(_ => log.Add("second"));
            using var third = machine.Transitioned.Subscribe(_ => log.Add("third"));

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["first", "third"]);
        }

        [Fact]
        public void Should_Stop_After_The_Current_Notification_When_A_Subscriber_Unsubscribes_Itself()
        {
            var log = new List<string>();
            var machine = CreateSwitchableLight();
            IDisposable? own = null;

            own = machine.Transitioned.Subscribe(transition =>
            {
                log.Add($"own {transition.Trigger}");
                own?.Dispose();
            });

            using var other = machine.Transitioned.Subscribe(transition => log.Add($"other {transition.Trigger}"));

            machine.Fire(LightTrigger.SwitchOn);
            machine.Fire(LightTrigger.SwitchOff);

            log.ShouldBe(["own SwitchOn", "other SwitchOn", "other SwitchOff"]);
        }

        [Fact]
        public async Task Should_Receive_The_Old_State_Then_The_New_When_Another_Thread_Subscribes_Before_The_Commit()
        {
            var received = new List<LightState>();
            using var gate = new FiringGate();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, gate.Hold);

            await gate.FireAndRunWhileHeld(machine, () => machine.States.Subscribe(received.Add));

            received.ShouldBe([LightState.Off, LightState.On]);
        }

        [Fact]
        public async Task Should_Receive_The_New_State_Once_When_Another_Thread_Subscribes_After_The_Commit()
        {
            var received = new List<LightState>();
            using var gate = new FiringGate();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Configure(LightState.On).OnEntry(gate.Hold);

            await gate.FireAndRunWhileHeld(machine, () => machine.States.Subscribe(received.Add));

            received.ShouldBe([LightState.On]);
        }

        [Fact]
        public async Task Should_Not_Be_Notified_After_Another_Thread_Unsubscribes_During_A_Firing()
        {
            var log = new List<string>();
            using var gate = new FiringGate();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, gate.Hold);
            var removed = machine.Transitioned.Subscribe(_ => log.Add("removed"));
            using var kept = machine.Transitioned.Subscribe(_ => log.Add("kept"));

            await gate.FireAndRunWhileHeld(machine, removed.Dispose);

            log.ShouldBe(["kept"]);
        }

        // Real threads, because the guarantee is about them: whenever a subscription starts or ends, the states it
        // receives have no gap and no duplicate. The seed is written out so that a failure can be repeated with it.
        [Fact]
        public async Task Should_Receive_Consecutive_States_While_Other_Threads_Subscribe_And_Unsubscribe()
        {
            const int transitionCount = 10_000;
            const int threadCount = 4;

            var cancellationToken = TestContext.Current.CancellationToken;
            var seed = Random.Shared.Next();
            TestContext.Current.TestOutputHelper?.WriteLine($"Seed: {seed}");

            var machine = new StateMachine<int, string>(0);

            foreach (var state in Enumerable.Range(0, transitionCount))
            {
                machine.Configure(state).Permit("next", state + 1);
            }

            using var isFinished = new ManualResetEventSlim();
            using var ready = new CountdownEvent(threadCount);

            var subscribing = Enumerable.Range(0, threadCount)
                .Select(threadIndex => Task.Factory.StartNew(
                    () => SubscribeUntilFinished(machine, new Random(seed + threadIndex), ready, isFinished),
                    cancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default))
                .ToArray();

            // Each thread holds its first subscription before the first transition, so at least one sees a change.
            ready.Wait(cancellationToken);

            var pause = new Random(seed + threadCount);

            try
            {
                foreach (var _ in Enumerable.Range(0, transitionCount))
                {
                    machine.Fire("next");

                    // Without a pause the firing ends before the other threads have subscribed more than a few times.
                    Thread.SpinWait(pause.Next(500));
                }
            }
            finally
            {
                isFinished.Set();
            }

            var subscriptions = (await Task.WhenAll(subscribing)).SelectMany(received => received).ToList();
            var broken = subscriptions.Where(received => !received.SequenceEqual(Enumerable.Range(received[0], received.Count)));

            TestContext.Current.TestOutputHelper?.WriteLine($"Subscriptions: {subscriptions.Count}");
            machine.State.ShouldBe(transitionCount);
            subscriptions.ShouldContain(received => received.Count > 1);
            broken.ShouldBeEmpty();

            // Each subscription waits for a second state, so one that has a single state started at the last one.
            subscriptions.Where(received => received.Count == 1).ShouldAllBe(received => received[0] == transitionCount);
        }

        // Returns what each subscription received. The lists are read only after the firing has finished, because a
        // notification already in progress can still arrive while its subscription is being disposed.
        private static List<List<int>> SubscribeUntilFinished(StateMachine<int, string> machine, Random random, CountdownEvent ready,
            ManualResetEventSlim isFinished)
        {
            var subscriptions = new List<List<int>>();

            do
            {
                var received = new List<int>();
                var receivedCount = 0;
                var wantedCount = random.Next(2, 20);

                using var subscription = machine.States.Subscribe(state =>
                {
                    received.Add(state);
                    Interlocked.Increment(ref receivedCount);
                });

                subscriptions.Add(received);

                if (subscriptions.Count == 1)
                {
                    ready.Signal();
                }

                // Never sleeps while it waits, because a sleep would last longer than many transitions.
                var spinner = new SpinWait();

                while (Volatile.Read(ref receivedCount) < wantedCount && !isFinished.IsSet)
                {
                    spinner.SpinOnce(sleep1Threshold: -1);
                }
            }
            while (!isFinished.IsSet);

            return subscriptions;
        }

        private static int CountNotificationsOfAThrowingSubscriber(
            Func<StateMachine<LightState, LightTrigger>, Action, IDisposable> subscribe)
        {
            var count = 0;
            var machine = CreateSwitchableLight();

            using var subscription = subscribe.Invoke(machine, () =>
            {
                count++;
                throw new TimeoutException();
            });

            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOn));
            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOff));

            return count;
        }

        private static StateMachine<LightState, LightTrigger> CreateLightLoggingEntry(List<string> log)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => log.Add("entry"))
                .PermitReentry(LightTrigger.Reset)
                .Permit(LightTrigger.SwitchOff, LightState.Off);

            return machine;
        }
    }

    public class FireFrom : StateMachineFixture
    {
        // Passes notifications straight on, unlike Rx's own sources, which stop by themselves after an error, a
        // completion or a disposal and would hide whether the input stops.
        private sealed class RawSource : IObservable<LightTrigger>
        {
            private IObserver<LightTrigger>? _observer;

            public bool IsUnsubscribed { get; private set; }

            public IObserver<LightTrigger> Observer => _observer ?? throw new InvalidOperationException("Nothing has subscribed.");

            public IDisposable Subscribe(IObserver<LightTrigger> observer)
            {
                _observer = observer;

                return Disposable.Create(() => IsUnsubscribed = true);
            }
        }

        [Fact]
        public void Should_Throw_When_Source_Is_Null()
        {
            var machine = CreateSwitchableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var connect = () => machine.FireFrom(null);
#pragma warning restore CS8625

            connect.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("source");
        }

        [Fact]
        public void Should_Throw_When_Payload_Trigger_Is_Null()
        {
            var machine = CreateSwitchableLight();
            using var levels = new Subject<int>();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var connect = () => machine.FireFrom(null, levels);
#pragma warning restore CS8625

            connect.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Payloads_Is_Null()
        {
            var machine = CreateSwitchableLight();
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var connect = () => machine.FireFrom(dim, null);
#pragma warning restore CS8625

            connect.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("payloads");
        }

        [Fact]
        public void Should_Throw_When_Payload_Type_Is_Not_Declared()
        {
            var dimOfAnotherMachine = CreateSwitchableLight().SetTriggerPayload<int>(LightTrigger.Dim);
            var machine = CreateSwitchableLight();
            using var levels = new Subject<int>();

            var connect = () => machine.FireFrom(dimOfAnotherMachine, levels);

            connect.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' was connected to an observable with a payload of type 'Int32', " +
                "but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");

            levels.HasObservers.ShouldBeFalse();
        }

        [Fact]
        public void Should_Throw_When_Payload_Type_Differs_From_The_Declared_One()
        {
            var dimOfAnotherMachine = CreateSwitchableLight().SetTriggerPayload<int>(LightTrigger.Dim);
            var machine = CreateSwitchableLight();
            machine.SetTriggerPayload<string>(LightTrigger.Dim);
            using var levels = new Subject<int>();

            var connect = () => machine.FireFrom(dimOfAnotherMachine, levels);

            connect.ShouldThrow<ArgumentException>();
            levels.HasObservers.ShouldBeFalse();
        }

        [Fact]
        public void Should_Process_Each_Trigger_Before_The_Source_Continues()
        {
            var log = new List<string>();
            var machine = CreateSwitchableLight();
            using var states = machine.States.Skip(1).Subscribe(state => log.Add($"{state}"));
            using var completed = machine.TransitionCompleted.Subscribe(transition => log.Add($"{transition.Trigger} completed"));
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.SwitchOn);
            log.Add("source continued");
            buttons.OnNext(LightTrigger.SwitchOff);

            log.ShouldBe(["On", "SwitchOn completed", "source continued", "Off", "SwitchOff completed"]);
        }

        [Fact]
        public void Should_Fire_The_Trigger_With_Each_Payload()
        {
            var received = new List<int>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.On).InternalTransition(dim, received.Add);
            using var levels = new Subject<int>();
            using var input = machine.FireFrom(dim, levels);

            levels.OnNext(30);
            levels.OnNext(70);

            received.ShouldBe([30, 70]);
        }

        [Fact]
        public void Should_Close_Configuration_At_The_First_Trigger_Not_When_Connecting()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            buttons.OnNext(LightTrigger.SwitchOn);
            var configure = () => machine.Configure(LightState.On);

            machine.State.ShouldBe(LightState.On);
            configure.ShouldThrow<InvalidOperationException>();
        }

        [Fact]
        public void Should_Not_Report_Blocked_And_Internal_Results()
        {
            var transitions = new List<LightTrigger>();
            var machine = CreateLightWithEveryOutcome();
            using var transitioned = machine.Transitioned.Subscribe(transition => transitions.Add(transition.Trigger));
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.Break);
            buttons.OnNext(LightTrigger.Flicker);
            buttons.OnNext(LightTrigger.SwitchOn);

            transitions.ShouldBe([LightTrigger.SwitchOn]);
        }

        [Fact]
        public void Should_Process_A_Trigger_The_Source_Emits_While_It_Is_Subscribed_To()
        {
            var machine = CreateSwitchableLight();
            using var buttons = new BehaviorSubject<LightTrigger>(LightTrigger.SwitchOn);

            using var input = machine.FireFrom(buttons);

            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_End_The_Input_When_A_Trigger_Fails_While_The_Source_Is_Subscribed_To()
        {
            var machine = CreateSwitchableLight();
            using var buttons = new BehaviorSubject<LightTrigger>(LightTrigger.SwitchOff);

            var connect = () => machine.FireFrom(buttons);

            connect.ShouldThrow<InvalidOperationException>();

            // The caller has no input to dispose, so a later trigger must not reach the machine through it.
            buttons.OnNext(LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Process_Every_Trigger_Of_A_Long_Source_In_Order()
        {
            var triggers = Enumerable.Repeat<LightTrigger[]>([LightTrigger.SwitchOn, LightTrigger.SwitchOff], 5_000)
                .SelectMany(pair => pair)
                .ToList();

            var processed = new List<LightTrigger>();
            var machine = CreateSwitchableLight();
            using var completed = machine.TransitionCompleted.Subscribe(transition => processed.Add(transition.Trigger));

            using var input = machine.FireFrom(triggers.ToObservable());

            processed.ShouldBe(triggers);
        }

        [Fact]
        public void Should_Process_Two_Sources_In_The_Order_Their_Triggers_Arrive()
        {
            var processed = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.On)
                .InternalTransition(dim, level => processed.Add($"Dim {level}"))
                .InternalTransition(LightTrigger.Flicker, () => processed.Add("Flicker"));

            using var levels = new Subject<int>();
            using var buttons = new Subject<LightTrigger>();
            using var levelInput = machine.FireFrom(dim, levels);
            using var buttonInput = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.Flicker);
            levels.OnNext(30);
            buttons.OnNext(LightTrigger.Flicker);

            processed.ShouldBe(["Flicker", "Dim 30", "Flicker"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Queue_A_Trigger_The_Source_Emits_From_Inside_An_Action(FiringMember member)
        {
            var log = new List<string>();
            using var buttons = new Subject<LightTrigger>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    buttons.OnNext(LightTrigger.SwitchOff);
                    log.Add($"entry ends in {machine.State}");
                })
                .Permit(LightTrigger.SwitchOff, LightState.Off);

            using var completed = machine.TransitionCompleted.Subscribe(transition => log.Add($"{transition.Trigger} completed"));
            using var input = machine.FireFrom(buttons);

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            log.ShouldBe(["entry ends in On", "SwitchOn completed", "SwitchOff completed"]);
        }

        [Fact]
        public void Should_Rethrow_A_Source_Error_With_Its_Stack_Trace()
        {
            var error = Should.Throw<TimeoutException>(FailInTheSource);
            var machine = CreateSwitchableLight();
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            var fail = () => buttons.OnError(error);

            var thrown = fail.ShouldThrow<TimeoutException>();
            thrown.ShouldBeSameAs(error);

            // Only the first frames are the source's own, so the whole trace is not asserted.
            thrown.StackTrace.ShouldNotBeNull().ShouldContain(nameof(FailInTheSource));
        }

        [Fact]
        public void Should_End_Only_The_Input_Whose_Source_Failed()
        {
            var machine = CreateSwitchableLight();
            var failing = new RawSource();
            using var buttons = new Subject<LightTrigger>();
            using var failingInput = machine.FireFrom(failing);
            using var input = machine.FireFrom(buttons);

            Should.Throw<TimeoutException>(() => failing.Observer.OnError(new TimeoutException()));
            failing.Observer.OnNext(LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.Off);
            failing.IsUnsubscribed.ShouldBeTrue();

            buttons.OnNext(LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_End_Only_The_Input_Whose_Source_Completed()
        {
            var machine = CreateSwitchableLight();
            var finishing = new RawSource();
            using var buttons = new Subject<LightTrigger>();
            using var finishingInput = machine.FireFrom(finishing);
            using var input = machine.FireFrom(buttons);

            finishing.Observer.OnCompleted();
            finishing.Observer.OnNext(LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.Off);
            finishing.IsUnsubscribed.ShouldBeTrue();

            buttons.OnNext(LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Not_Notify_Anything_When_A_Source_Completes()
        {
            var log = new List<string>();
            var machine = CreateSwitchableLight();
            using var states = machine.States.Subscribe(state => log.Add($"{state}"), () => log.Add("States completed"));
            using var transitioned = machine.Transitioned.Subscribe(_ => log.Add("Transitioned"), () => log.Add("Transitioned completed"));
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.SwitchOn);
            buttons.OnCompleted();

            log.ShouldBe(["Off", "Transitioned", "On"]);
        }

        [Fact]
        public void Should_Stop_Only_The_Input_That_Is_Disposed()
        {
            var machine = CreateSwitchableLight();
            var removed = new RawSource();
            using var buttons = new Subject<LightTrigger>();
            var removedInput = machine.FireFrom(removed);
            using var input = machine.FireFrom(buttons);

            removedInput.Dispose();
            removedInput.Dispose();
            removed.Observer.OnNext(LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.Off);
            removed.IsUnsubscribed.ShouldBeTrue();

            buttons.OnNext(LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Ignore_A_Source_Error_After_The_Input_Is_Disposed()
        {
            var machine = CreateSwitchableLight();
            var source = new RawSource();
            var connected = new RawSource();
            var input = machine.FireFrom(source);
            using var connectedInput = machine.FireFrom(connected);

            input.Dispose();

            Should.NotThrow(() => source.Observer.OnError(new TimeoutException()));
            Should.Throw<TimeoutException>(() => connected.Observer.OnError(new TimeoutException()));
        }

        [Fact]
        public void Should_Finish_The_Trigger_And_What_It_Queued_When_Its_Input_Is_Disposed_Meanwhile()
        {
            var processed = new List<LightTrigger>();
            var source = new RawSource();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var input = machine.FireFrom(source);

            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, () =>
            {
                machine.Fire(LightTrigger.SwitchOff);
                input.Dispose();
            });

            machine.Configure(LightState.On).Permit(LightTrigger.SwitchOff, LightState.Off);
            using var completed = machine.TransitionCompleted.Subscribe(transition => processed.Add(transition.Trigger));

            source.Observer.OnNext(LightTrigger.SwitchOn);
            source.Observer.OnNext(LightTrigger.SwitchOn);

            processed.ShouldBe([LightTrigger.SwitchOn, LightTrigger.SwitchOff]);
        }

        private static void FailInTheSource()
        {
            throw new TimeoutException();
        }
    }

    public class Errors : StateMachineFixture
    {
        [Fact]
        public void Should_Report_A_Trigger_The_State_Does_Not_Handle()
        {
            var machine = CreateSwitchableLight();
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.SwitchOff);

            var error = errors.ShouldHaveSingleItem();
            error.Trigger.ShouldBe(LightTrigger.SwitchOff);
            error.Payload.ShouldBeNull();
            error.State.ShouldBe(LightState.Off);

            error.Exception.ShouldBeOfType<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOff' is not handled in state 'Off': the state has no registration for it. " +
                "Permit it with Configure(Off).Permit(SwitchOff, destination), or another registration for the trigger.");
        }

        [Fact]
        public void Should_Report_A_Guard_That_Throws()
        {
            var failure = new TimeoutException();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => throw failure);

            var errors = CollectErrors(machine, LightTrigger.SwitchOn);

            errors.ShouldBe([new StateMachineError<LightState, LightTrigger>(LightTrigger.SwitchOn, null, LightState.Off, failure)]);
        }

        [Fact]
        public void Should_Report_A_Destination_Function_That_Throws()
        {
            var failure = new TimeoutException();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.SwitchOn, () => throw failure);

            var errors = CollectErrors(machine, LightTrigger.SwitchOn);

            errors.ShouldBe([new StateMachineError<LightState, LightTrigger>(LightTrigger.SwitchOn, null, LightState.Off, failure)]);
        }

        [Fact]
        public void Should_Report_The_New_State_When_An_Entry_Action_Throws()
        {
            var failure = new TimeoutException();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Configure(LightState.On).OnEntry(() => throw failure);

            var errors = CollectErrors(machine, LightTrigger.SwitchOn);

            errors.ShouldBe([new StateMachineError<LightState, LightTrigger>(LightTrigger.SwitchOn, null, LightState.On, failure)]);
        }

        [Fact]
        public void Should_Report_A_Subscriber_That_Throws()
        {
            var failure = new TimeoutException();
            var machine = CreateSwitchableLight();
            using var throwing = machine.Transitioned.Subscribe(_ => throw failure);

            var errors = CollectErrors(machine, LightTrigger.SwitchOn);

            errors.ShouldBe([new StateMachineError<LightState, LightTrigger>(LightTrigger.SwitchOn, null, LightState.On, failure)]);
        }

        [Fact]
        public void Should_Report_The_Payload_Of_The_Trigger_That_Failed()
        {
            var failure = new TimeoutException();
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.On).InternalTransition(dim, _ => throw failure);
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var levels = new Subject<int>();
            using var input = machine.FireFrom(dim, levels);

            levels.OnNext(30);

            errors.ShouldBe([new StateMachineError<LightState, LightTrigger>(LightTrigger.Dim, 30, LightState.On, failure)]);
        }

        [Fact]
        public async Task Should_Report_A_Trigger_That_Arrives_While_Another_Thread_Is_Firing()
        {
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            using var gate = new FiringGate();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, gate.Hold);
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            await gate.FireAndRunWhileHeld(machine, () => buttons.OnNext(LightTrigger.Flicker));

            var error = errors.ShouldHaveSingleItem();
            error.Trigger.ShouldBe(LightTrigger.Flicker);
            error.State.ShouldBe(LightState.Off);

            error.Exception.ShouldBeOfType<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Flicker' cannot be fired: another thread is firing a trigger or running a query on this machine. " +
                "The calls must not overlap; serialise them.");
        }

        [Fact]
        public void Should_Report_A_Trigger_That_Arrives_Without_Its_Payload()
        {
            var machine = CreateSwitchableLight();
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            var errors = CollectErrors(machine, LightTrigger.Dim);

            var error = errors.ShouldHaveSingleItem();
            error.Trigger.ShouldBe(LightTrigger.Dim);
            error.Exception.ShouldBeOfType<ArgumentException>();
        }

        [Fact]
        public void Should_Report_A_Null_Payload()
        {
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            var machine = CreateSwitchableLight();
            var dim = machine.SetTriggerPayload<string>(LightTrigger.Dim);
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var scenes = new Subject<string>();
            using var input = machine.FireFrom(dim, scenes);

            // Passes null deliberately: a source can emit it whatever its element type says.
#pragma warning disable CS8625
            scenes.OnNext(null);
#pragma warning restore CS8625

            var error = errors.ShouldHaveSingleItem();
            error.Trigger.ShouldBe(LightTrigger.Dim);
            error.Payload.ShouldBeNull();
            error.Exception.ShouldBeOfType<ArgumentNullException>().ParamName.ShouldBe("payload");
        }

        [Fact]
        public void Should_Report_A_Trigger_That_Arrives_From_Inside_A_Guard()
        {
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            using var buttons = new Subject<LightTrigger>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () =>
            {
                buttons.OnNext(LightTrigger.Flicker);
                return true;
            });

            using var watching = machine.Errors.Subscribe(errors.Add);
            using var input = machine.FireFrom(buttons);

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);

            var error = errors.ShouldHaveSingleItem();
            error.Trigger.ShouldBe(LightTrigger.Flicker);
            error.State.ShouldBe(LightState.Off);
            error.Exception.ShouldBeOfType<InvalidOperationException>();
        }

        [Fact]
        public void Should_Report_A_Trigger_That_Arrives_From_Inside_A_Destination_Function()
        {
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            using var buttons = new Subject<LightTrigger>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.SwitchOn, () =>
            {
                buttons.OnNext(LightTrigger.Flicker);
                return LightState.On;
            });

            using var watching = machine.Errors.Subscribe(errors.Add);
            using var input = machine.FireFrom(buttons);

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);

            var error = errors.ShouldHaveSingleItem();
            error.Trigger.ShouldBe(LightTrigger.Flicker);
            error.State.ShouldBe(LightState.Off);
            error.Exception.ShouldBeOfType<InvalidOperationException>();
        }

        [Fact]
        public void Should_Keep_The_Input_Connected_After_A_Reported_Failure()
        {
            var machine = CreateSwitchableLight();
            var source = new Subject<LightTrigger>();

            // The operator would disconnect the machine if the failure reached the source.
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var input = machine.FireFrom(source.Select(trigger => trigger));

            source.OnNext(LightTrigger.SwitchOff);
            source.OnNext(LightTrigger.SwitchOn);

            errors.Count.ShouldBe(1);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Not_Replay_A_Failure_To_A_Late_Subscriber()
        {
            var early = new List<LightTrigger>();
            var late = new List<LightTrigger>();
            var machine = CreateSwitchableLight();
            using var watching = machine.Errors.Subscribe(error => early.Add(error.Trigger));
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.SwitchOff);
            using var watchingLate = machine.Errors.Subscribe(error => late.Add(error.Trigger));
            buttons.OnNext(LightTrigger.Break);

            early.ShouldBe([LightTrigger.SwitchOff, LightTrigger.Break]);
            late.ShouldBe([LightTrigger.Break]);
        }

        [Fact]
        public void Should_Not_Report_A_Failure_Of_Fire()
        {
            var errors = new List<LightTrigger>();
            var machine = CreateSwitchableLight();
            using var watching = machine.Errors.Subscribe(error => errors.Add(error.Trigger));
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            var fire = () => machine.Fire(LightTrigger.SwitchOff);

            fire.ShouldThrow<InvalidOperationException>();

            // The same subscription sees the input's failure, which proves the silence is not a dead subscription.
            buttons.OnNext(LightTrigger.Break);

            errors.ShouldBe([LightTrigger.Break]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Not_Report_A_Failure_Of_A_Trigger_Queued_By_Fire_During_A_Fire(FiringMember member)
        {
            var failure = new TimeoutException();
            var errors = new List<LightTrigger>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => machine.Fire(LightTrigger.Flicker))
                .InternalTransition(LightTrigger.Flicker, () => throw failure);

            using var watching = machine.Errors.Subscribe(error => errors.Add(error.Trigger));
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            var fire = () => FireThrough(member, machine, LightTrigger.SwitchOn);

            (await fire.ShouldThrowAsync<TimeoutException>()).ShouldBeSameAs(failure);

            buttons.OnNext(LightTrigger.Break);

            errors.ShouldBe([LightTrigger.Break]);
        }

        [Fact]
        public void Should_Throw_Into_The_Source_With_The_Original_Stack_Trace_When_Nobody_Is_Subscribed()
        {
            var failure = new TimeoutException();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, () => FailInAnAction(failure));
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            var emit = () => buttons.OnNext(LightTrigger.SwitchOn);

            var thrown = emit.ShouldThrow<TimeoutException>();
            thrown.ShouldBeSameAs(failure);

            // Only the first frame is known to be the action's own, so the whole trace is not asserted.
            thrown.StackTrace.ShouldNotBeNull().ShouldContain(nameof(FailInAnAction));
        }

        [Fact]
        public void Should_Throw_Into_The_Source_Again_When_The_Last_Subscriber_Leaves()
        {
            var errors = new List<LightTrigger>();
            var machine = CreateSwitchableLight();
            var watching = machine.Errors.Subscribe(error => errors.Add(error.Trigger));
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.SwitchOff);
            watching.Dispose();
            var emit = () => buttons.OnNext(LightTrigger.Break);

            emit.ShouldThrow<InvalidOperationException>();
            errors.ShouldBe([LightTrigger.SwitchOff]);
        }

        [Fact]
        public void Should_Throw_A_Null_Trigger_Into_The_Source_Even_When_Errors_Is_Watched()
        {
            var errors = new List<string>();
            var machine = new StateMachine<string, string>("off");
            using var watching = machine.Errors.Subscribe(error => errors.Add(error.Trigger));
            using var buttons = new Subject<string>();
            using var input = machine.FireFrom(buttons);

            // Passes null deliberately: a source can emit it whatever its element type says.
#pragma warning disable CS8625
            var emit = () => buttons.OnNext(null);
#pragma warning restore CS8625

            emit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");

            buttons.OnNext("unhandled");

            errors.ShouldBe(["unhandled"]);
        }

        // One trigger fails while it is processed and the other is rejected before that.
        [Theory]
        [InlineData(LightTrigger.SwitchOff)]
        [InlineData(LightTrigger.Dim)]
        public void Should_Throw_The_Exception_Of_An_Errors_Subscriber_Into_The_Source_Without_Reporting_It(LightTrigger trigger)
        {
            var failure = new TimeoutException();
            var errors = new List<LightTrigger>();
            var machine = CreateSwitchableLight();
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            using var throwing = machine.Errors.Subscribe(error =>
            {
                errors.Add(error.Trigger);
                throw failure;
            });

            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            var emit = () => buttons.OnNext(trigger);

            emit.ShouldThrow<TimeoutException>().ShouldBeSameAs(failure);
            errors.ShouldBe([trigger]);
        }

        [Fact]
        public void Should_Run_A_Recovery_Trigger_Fired_From_A_Notification()
        {
            var kinds = new List<TransitionKind>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => throw new TimeoutException())
                .Permit(LightTrigger.Break, LightState.Broken);

            using var recovering = machine.Errors.Subscribe(_ => kinds.Add(machine.Fire(LightTrigger.Break).Kind));
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.SwitchOn);

            kinds.ShouldBe([TransitionKind.Queued]);
            machine.State.ShouldBe(LightState.Broken);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Report_An_Input_Trigger_Queued_During_A_Fire_And_Discard_The_Rest(FiringMember member)
        {
            var errors = new List<LightTrigger>();
            using var buttons = new Subject<LightTrigger>();
            var machine = CreateLightEmittingOnEntry(buttons, LightTrigger.Break, LightTrigger.SwitchOff);
            using var watching = machine.Errors.Subscribe(error => errors.Add(error.Trigger));
            using var input = machine.FireFrom(buttons);

            var transition = await FireThrough(member, machine, LightTrigger.SwitchOn);

            transition.Trigger.ShouldBe(LightTrigger.SwitchOn);
            transition.Destination.ShouldBe(LightState.On);
            errors.ShouldBe([LightTrigger.Break]);
            machine.State.ShouldBe(LightState.On);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Throw_From_The_Outermost_Fire_When_A_Queued_Input_Trigger_Fails_With_No_Subscriber(FiringMember member)
        {
            using var buttons = new Subject<LightTrigger>();
            var machine = CreateLightEmittingOnEntry(buttons, LightTrigger.Break, LightTrigger.SwitchOff);
            using var input = machine.FireFrom(buttons);

            var fire = () => FireThrough(member, machine, LightTrigger.SwitchOn);

            var exception = await fire.ShouldThrowAsync<InvalidOperationException>();

            exception.Message.ShouldStartWith("Trigger 'Break' is not handled in state 'On'");
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Report_A_Trigger_An_Action_Fired_During_An_Input_Trigger_And_Discard_The_Rest()
        {
            var errors = new List<LightTrigger>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    machine.Fire(LightTrigger.Break);
                    machine.Fire(LightTrigger.SwitchOff);
                })
                .Permit(LightTrigger.SwitchOff, LightState.Off);

            using var watching = machine.Errors.Subscribe(error => errors.Add(error.Trigger));
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.SwitchOn);

            errors.ShouldBe([LightTrigger.Break]);
            machine.State.ShouldBe(LightState.On);
        }

        // Real threads, because the guarantee is about them. Every trigger fails, either because no state handles it
        // or because another thread is firing, so every one is reported.
        [Fact]
        public async Task Should_Not_Overlap_Notifications_When_Triggers_Fail_On_Several_Threads()
        {
            const int threadCount = 4;
            const int triggerCount = 2_000;

            var reported = 0;
            var active = 0;
            var overlaps = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            using var watching = machine.Errors.Subscribe(_ =>
            {
                overlaps += Interlocked.Increment(ref active) - 1;
                Thread.SpinWait(20);
                reported++;
                Interlocked.Decrement(ref active);
            });

            await EmitFromSeveralThreads(threadCount, () =>
            {
                var buttons = new Subject<LightTrigger>();
                machine.FireFrom(buttons);

                return () => buttons.OnNext(LightTrigger.Flicker);
            }, triggerCount);

            overlaps.ShouldBe(0);
            reported.ShouldBe(threadCount * triggerCount);
        }

        [Fact]
        public async Task Should_Not_Fail_When_Inputs_On_Several_Threads_Share_A_Synchronize_Lock()
        {
            const int threadCount = 2;
            const int triggerCount = 5_000;

            var processed = 0;
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            var sourceGate = new object();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).InternalTransition(LightTrigger.Flicker, () => processed++);
            using var watching = machine.Errors.Subscribe(errors.Add);

            await EmitFromSeveralThreads(threadCount, () =>
            {
                var buttons = new Subject<LightTrigger>();
                machine.FireFrom(buttons.Synchronize(sourceGate));

                return () => buttons.OnNext(LightTrigger.Flicker);
            }, triggerCount);

            errors.ShouldBeEmpty();
            processed.ShouldBe(threadCount * triggerCount);
        }

        [Fact]
        public async Task Should_Not_Fail_When_Sources_On_Several_Threads_Are_Merged()
        {
            const int threadCount = 2;
            const int triggerCount = 5_000;

            var processed = 0;
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            using var sources = new Subject<IObservable<LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).InternalTransition(LightTrigger.Flicker, () => processed++);
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var input = machine.FireFrom(sources.Merge());

            await EmitFromSeveralThreads(threadCount, () =>
            {
                var buttons = new Subject<LightTrigger>();
                sources.OnNext(buttons);

                return () => buttons.OnNext(LightTrigger.Flicker);
            }, triggerCount);

            errors.ShouldBeEmpty();
            processed.ShouldBe(threadCount * triggerCount);
        }

        private static List<StateMachineError<LightState, LightTrigger>> CollectErrors(StateMachine<LightState, LightTrigger> machine,
            LightTrigger emitted)
        {
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(emitted);

            return errors;
        }

        // Entering On emits both triggers from the source; On handles only SwitchOff.
        private static StateMachine<LightState, LightTrigger> CreateLightEmittingOnEntry(Subject<LightTrigger> buttons,
            LightTrigger first, LightTrigger second)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    buttons.OnNext(first);
                    buttons.OnNext(second);
                })
                .Permit(LightTrigger.SwitchOff, LightState.Off);

            return machine;
        }

        // Connects one source per thread, then lets every thread emit at once.
        private static async Task EmitFromSeveralThreads(int threadCount, Func<Action> connect, int count)
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var emitters = Enumerable.Range(0, threadCount).Select(_ => connect.Invoke()).ToList();
            using var start = new Barrier(threadCount);

            var emitting = emitters.Select(emit => Task.Factory.StartNew(
                () =>
                {
                    start.SignalAndWait(cancellationToken);

                    foreach (var _ in Enumerable.Range(0, count))
                    {
                        emit.Invoke();
                    }
                },
                cancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default));

            await Task.WhenAll(emitting);
        }

        private static void FailInAnAction(Exception failure)
        {
            throw failure;
        }
    }

    public class EvaluateTriggers : StateMachineFixture
    {
        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Return_An_Empty_List_When_The_State_Is_Not_Configured(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.On).Permit(LightTrigger.SwitchOff, LightState.Off);

            var evaluations = await EvaluateThrough(kind, machine);

            evaluations.ShouldBeEmpty();
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Return_An_Empty_List_When_The_State_Has_Only_Actions(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).OnEntryFrom(LightTrigger.SwitchOff, () => { });

            var evaluations = await EvaluateThrough(kind, machine);

            evaluations.ShouldBeEmpty();
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Return_Each_Trigger_Once_In_The_Order_First_Registered(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Toggle, LightState.On, () => true)
                .Permit(LightTrigger.Break, LightState.Broken)
                .PermitIf(LightTrigger.Toggle, LightState.Broken, () => true)
                .Permit(LightTrigger.SwitchOn, LightState.On);

            var evaluations = await EvaluateThrough(kind, machine);

            evaluations.Select(evaluation => evaluation.Trigger)
                .ShouldBe([LightTrigger.Toggle, LightTrigger.Break, LightTrigger.SwitchOn]);
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Give_The_Status_And_Failed_Guards_Of_Each_Trigger(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.Break, LightState.Broken)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light must have power")
                .PermitIf(dim, LightState.On, brightness => brightness > 50);

            var evaluations = await EvaluateThrough(kind, machine);

            evaluations.ShouldBe(
            [
                new TriggerEvaluation<LightTrigger>(LightTrigger.Break, TriggerStatus.Permitted, []),
                new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Blocked, ["the light must have power"]),
                new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.DependsOnPayload, [])
            ]);
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Evaluate_Every_Kind_Of_Registration(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .InternalTransition(LightTrigger.Flicker)
                .PermitReentry(LightTrigger.Reset)
                .PermitDynamic(LightTrigger.Toggle, () => LightState.On)
                .InternalTransitionIf(LightTrigger.SwitchOff, () => false, "the light must be on")
                .PermitReentryIf(LightTrigger.Break, () => false, "the bulb must be old")
                .PermitDynamicIf(LightTrigger.SwitchOn, () => LightState.On, () => false, "the light must have power");

            var evaluations = await EvaluateThrough(kind, machine);

            evaluations.ShouldBe(
            [
                new TriggerEvaluation<LightTrigger>(LightTrigger.Flicker, TriggerStatus.Permitted, []),
                new TriggerEvaluation<LightTrigger>(LightTrigger.Reset, TriggerStatus.Permitted, []),
                new TriggerEvaluation<LightTrigger>(LightTrigger.Toggle, TriggerStatus.Permitted, []),
                new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOff, TriggerStatus.Blocked, ["the light must be on"]),
                new TriggerEvaluation<LightTrigger>(LightTrigger.Break, TriggerStatus.Blocked, ["the bulb must be old"]),
                new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Blocked, ["the light must have power"])
            ]);
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Evaluate_The_State_The_Machine_Is_In(QueryKind kind)
        {
            var machine = CreateSwitchableLight();
            machine.Fire(LightTrigger.SwitchOn);

            var evaluations = await EvaluateThrough(kind, machine);

            evaluations.ShouldBe([new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOff, TriggerStatus.Permitted, [])]);
        }
    }

    public class EvaluateTrigger : StateMachineFixture
    {
        [Fact]
        public void Should_Throw_When_The_Trigger_Is_Null()
        {
            var machine = new StateMachine<string, string>("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var evaluate = () => machine.EvaluateTrigger(null);
#pragma warning restore CS8625

            evaluate.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_The_Payload_Trigger_Is_Null()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var evaluate = () => machine.EvaluateTrigger<int>(null, 40);
#pragma warning restore CS8625

            evaluate.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_The_Payload_Is_Null()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<string>(LightTrigger.Dim);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var evaluate = () => machine.EvaluateTrigger<string>(dim, null);
#pragma warning restore CS8625

            evaluate.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("payload");
        }

        [Fact]
        public void Should_Throw_When_The_Payload_Type_Differs_From_The_Declared_One()
        {
            var otherMachine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dimByName = otherMachine.SetTriggerPayload<string>(LightTrigger.Dim);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            var evaluate = () => machine.EvaluateTrigger(dimByName, "low");

            evaluate.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' was evaluated with a payload of type 'String', but its payload type on this machine is 'Int32'. " +
                "Evaluate it with the descriptor SetTriggerPayload<Int32>(Dim) returned. (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Has_No_Payload_Type_On_This_Machine()
        {
            var otherMachine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = otherMachine.SetTriggerPayload<int>(LightTrigger.Dim);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            var evaluate = () => machine.EvaluateTrigger(dim, 40);

            evaluate.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' was evaluated with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Be_Unhandled_When_The_State_Is_Not_Configured(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            var evaluation = await EvaluateThrough(kind, machine, LightTrigger.SwitchOn);

            evaluation.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Unhandled, []));
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Be_Unhandled_When_The_State_Does_Not_Register_The_Trigger(QueryKind kind)
        {
            var machine = CreateSwitchableLight();

            var evaluation = await EvaluateThrough(kind, machine, LightTrigger.SwitchOff);

            evaluation.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOff, TriggerStatus.Unhandled, []));
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Be_Unhandled_When_A_Payload_Is_Given_And_The_State_Does_Not_Register_The_Trigger(QueryKind kind)
        {
            var machine = CreateSwitchableLight();
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            var evaluation = await EvaluateThrough(kind, machine, dim, 40);

            evaluation.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.Unhandled, []));
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Be_Permitted_When_The_Registration_Has_No_Guard(QueryKind kind)
        {
            var machine = CreateSwitchableLight();

            var evaluation = await EvaluateThrough(kind, machine, LightTrigger.SwitchOn);

            evaluation.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Permitted, []));
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Stop_At_The_First_Guard_That_Passes_And_Not_List_Those_That_Failed(QueryKind kind)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => Record("first", false))
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => Record("second", true))
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => Record("third", true));

            var evaluation = await EvaluateThrough(kind, machine, LightTrigger.SwitchOn);

            evaluation.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Permitted, []));
            log.ShouldBe(["first", "second"]);

            bool Record(string guard, bool passes)
            {
                log.Add(guard);
                return passes;
            }
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Be_Blocked_With_Every_Failed_Guard_In_Evaluation_Order(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light must have power")
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => false, "the bulb must have failed");

            var evaluation = await EvaluateThrough(kind, machine, LightTrigger.SwitchOn);

            evaluation.Status.ShouldBe(TriggerStatus.Blocked);
            evaluation.FailedGuards.ShouldBe(["the light must have power", "the bulb must have failed"]);
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Be_Permitted_When_Only_The_Fallback_Applies(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false)
                .PermitOtherwise(LightTrigger.SwitchOn, LightState.Broken);

            var evaluation = await EvaluateThrough(kind, machine, LightTrigger.SwitchOn);

            evaluation.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Permitted, []));
        }

        [Theory]
        [InlineData(QueryKind.Synchronous, 40, TriggerStatus.Blocked)]
        [InlineData(QueryKind.Synchronous, 60, TriggerStatus.Permitted)]
        [InlineData(QueryKind.Async, 40, TriggerStatus.Blocked)]
        [InlineData(QueryKind.Async, 60, TriggerStatus.Permitted)]
        public async Task Should_Decide_With_The_Payload_As_Firing_Does(QueryKind kind, int brightness, TriggerStatus expected)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).PermitIf(dim, LightState.On, level => level > 50, "the level must be over 50");

            var evaluation = await EvaluateThrough(kind, machine, dim, brightness);
            var transition = machine.Fire(dim, brightness);

            evaluation.Status.ShouldBe(expected);
            evaluation.FailedGuards.ShouldBe(transition.FailedGuards);
            (transition.Kind is TransitionKind.Blocked).ShouldBe(expected is TriggerStatus.Blocked);
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Depend_On_The_Payload_And_Not_Run_The_Guard_When_The_Only_Guard_Needs_It(QueryKind kind)
        {
            var received = new List<int>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off).PermitIf(dim, LightState.On, brightness =>
            {
                received.Add(brightness);
                return true;
            });

            var withoutPayload = await EvaluateThrough(kind, machine, LightTrigger.Dim);
            var withPayload = await EvaluateThrough(kind, machine, dim, 40);

            withoutPayload.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.DependsOnPayload, []));
            withPayload.Status.ShouldBe(TriggerStatus.Permitted);
            received.ShouldBe([40]);
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Be_Permitted_Without_The_Payload_When_A_Later_Guard_That_Needs_None_Passes(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitIf(dim, LightState.On, brightness => brightness > 50)
                .PermitIf(LightTrigger.Dim, LightState.Broken, () => true);

            var evaluation = await EvaluateThrough(kind, machine, LightTrigger.Dim);

            evaluation.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.Permitted, []));
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Be_Permitted_Without_The_Payload_When_There_Is_A_Fallback(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitIf(dim, LightState.On, brightness => brightness > 50)
                .PermitOtherwise(LightTrigger.Dim, LightState.Broken);

            var evaluation = await EvaluateThrough(kind, machine, LightTrigger.Dim);

            evaluation.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.Permitted, []));
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Be_Permitted_Without_The_Payload_When_The_Registration_Has_No_Guard(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).Permit(LightTrigger.Dim, LightState.On);

            var evaluation = await EvaluateThrough(kind, machine, LightTrigger.Dim);
            var fire = () => machine.Fire(LightTrigger.Dim);

            evaluation.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.Permitted, []));
            fire.ShouldThrow<ArgumentException>();
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Be_Blocked_Without_The_Payload_When_No_Guard_Needs_It_And_All_Fail(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.Dim, LightState.On, () => false, "the light must have power");

            var evaluation = await EvaluateThrough(kind, machine, LightTrigger.Dim);

            evaluation.ShouldBe(
                new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.Blocked, ["the light must have power"]));
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Depend_On_The_Payload_And_Not_List_A_Guard_That_Failed_Without_It(QueryKind kind)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Dim, LightState.Broken, () => false, "the bulb must have failed")
                .PermitIf(dim, LightState.On, brightness => brightness > 50);

            var evaluation = await EvaluateThrough(kind, machine, LightTrigger.Dim);

            evaluation.ShouldBe(new TriggerEvaluation<LightTrigger>(LightTrigger.Dim, TriggerStatus.DependsOnPayload, []));
        }
    }

    public class Queries : StateMachineFixture
    {
        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Run_No_Action_Or_Destination_Function(QueryKind kind)
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .PermitDynamic(LightTrigger.Toggle, SelectOn, () => log.Add("transition action"))
                .InternalTransition(LightTrigger.Flicker, () => log.Add("internal action"));

            machine.Configure(LightState.On).OnEntry(() => log.Add("entry"));

            await EvaluateThrough(kind, machine);
            await EvaluateThrough(kind, machine, LightTrigger.Toggle);

            log.ShouldBeEmpty();

            machine.Fire(LightTrigger.Flicker);
            machine.Fire(LightTrigger.Toggle);

            log.ShouldBe(["internal action", "destination function", "exit", "transition action", "entry"]);

            LightState SelectOn()
            {
                log.Add("destination function");
                return LightState.On;
            }
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Leave_The_State_Unchanged_And_Notify_No_Stream(QueryKind kind)
        {
            var states = new List<LightState>();
            var transitions = new List<Transition<LightState, LightTrigger>>();
            var machine = CreateSwitchableLight();
            using var stateSubscription = machine.States.Subscribe(states.Add);
            using var transitionedSubscription = machine.Transitioned.Subscribe(transitions.Add);
            using var completedSubscription = machine.TransitionCompleted.Subscribe(transitions.Add);

            await EvaluateThrough(kind, machine);
            await EvaluateThrough(kind, machine, LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.Off);
            states.ShouldBe([LightState.Off]);
            transitions.ShouldBeEmpty();

            machine.Fire(LightTrigger.SwitchOn);

            states.ShouldBe([LightState.Off, LightState.On]);
            transitions.Count.ShouldBe(2);
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Leave_Configuration_Open(QueryKind kind)
        {
            var machine = CreateSwitchableLight();

            await EvaluateThrough(kind, machine);
            await EvaluateThrough(kind, machine, LightTrigger.SwitchOn);
            machine.Configure(LightState.Off).Permit(LightTrigger.Break, LightState.Broken);

            (await EvaluateThrough(kind, machine, LightTrigger.Break)).Status.ShouldBe(TriggerStatus.Permitted);
        }

        [Theory]
        [InlineData(QueryKind.Synchronous)]
        [InlineData(QueryKind.Async)]
        public async Task Should_Run_The_Guards_Afresh_Each_Time(QueryKind kind)
        {
            var hasPower = false;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => hasPower);

            var before = await EvaluateThrough(kind, machine);
            hasPower = true;
            var after = await EvaluateThrough(kind, machine);

            before.Single().Status.ShouldBe(TriggerStatus.Blocked);
            after.Single().Status.ShouldBe(TriggerStatus.Permitted);
        }

        [Fact]
        public void Should_Let_An_Exception_From_A_Guard_Leave_Unchanged()
        {
            var fault = new TimeoutException("the meter did not answer");
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => throw fault);

            var evaluateAll = () => machine.EvaluateTriggers();
            var evaluateOne = () => machine.EvaluateTrigger(LightTrigger.SwitchOn);

            evaluateAll.ShouldThrow<TimeoutException>().ShouldBeSameAs(fault);
            evaluateOne.ShouldThrow<TimeoutException>().ShouldBeSameAs(fault);
        }

        [Fact]
        public void Should_Accept_A_Trigger_After_A_Guard_Throws_From_A_Query()
        {
            var isMeterDown = true;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => isMeterDown ? throw new TimeoutException() : true);

            var evaluate = () => machine.EvaluateTriggers();

            evaluate.ShouldThrow<TimeoutException>();
            isMeterDown = false;

            machine.Fire(LightTrigger.SwitchOn).Kind.ShouldBe(TransitionKind.Transitioned);
        }

        [Fact]
        public void Should_Answer_For_The_Source_From_An_Exit_Action_And_The_Destination_From_An_Entry_Action()
        {
            var log = new List<string>();
            var machine = CreateSwitchableLight();
            machine.Configure(LightState.Off).OnExit(() => Record("exit"));
            machine.Configure(LightState.On).OnEntry(() => Record("entry"));

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["exit: SwitchOn", "entry: SwitchOff"]);
            machine.State.ShouldBe(LightState.On);

            void Record(string action)
            {
                log.Add($"{action}: {machine.EvaluateTriggers().Single().Trigger}");
            }
        }

        [Fact]
        public void Should_Answer_From_A_Subscriber_And_Let_The_Firing_Continue()
        {
            var statuses = new List<TriggerStatus>();
            var machine = CreateSwitchableLight();
            machine.Configure(LightState.On).OnEntry(() => machine.Fire(LightTrigger.SwitchOff));

            using var subscription = machine.Transitioned.Subscribe(_ =>
                statuses.Add(machine.EvaluateTrigger(LightTrigger.SwitchOn).Status));

            machine.Fire(LightTrigger.SwitchOn);

            statuses.ShouldBe([TriggerStatus.Unhandled, TriggerStatus.Permitted]);
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Throw_From_A_Guard_While_Firing()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On,
                () => machine.EvaluateTrigger(LightTrigger.Break).Status is TriggerStatus.Unhandled);

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(QueryWhileDecidingMessage);
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Throw_From_A_Destination_Function()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.Toggle, () =>
            {
                machine.EvaluateTrigger(LightTrigger.Toggle);
                return LightState.On;
            });

            var fire = () => machine.Fire(LightTrigger.Toggle);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(QueryWhileDecidingMessage);
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Throw_From_A_Guard_That_A_Query_Runs()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On,
                () => machine.EvaluateTrigger(dim, 40).Status is TriggerStatus.Unhandled);

            var evaluate = () => machine.EvaluateTriggers();

            evaluate.ShouldThrow<InvalidOperationException>().Message.ShouldBe(QueryWhileDecidingMessage);
        }

        [Fact]
        public void Should_Throw_When_A_Guard_That_A_Query_Runs_Fires_A_Trigger()
        {
            var machine = CreateSwitchableLight();

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Break, LightState.Broken, () => machine.Fire(LightTrigger.SwitchOn).FailedGuards.Count == 0);

            var evaluate = () => machine.EvaluateTrigger(LightTrigger.Break);

            evaluate.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOn' cannot be fired from a guard or a destination function: they decide what a trigger does " +
                "and must not fire one. Fire it from an action, where it is queued.");

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Throw_When_A_Guard_That_A_Query_Runs_Configures_A_State()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => machine.Configure(LightState.On) is not null);

            var evaluate = () => machine.EvaluateTriggers();

            evaluate.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'On' cannot be configured while a query is evaluating triggers. Configure it before the query or after it.");
        }

        [Fact]
        public void Should_Throw_When_A_Guard_That_A_Query_Runs_Adds_A_Registration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off);

            configuration.PermitIf(LightTrigger.SwitchOn, LightState.On,
                () => configuration.Permit(LightTrigger.Break, LightState.Broken) is not null);

            var evaluate = () => machine.EvaluateTriggers();

            evaluate.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured while a query is evaluating triggers. Configure it before the query or after it.");
        }

        [Fact]
        public void Should_Throw_When_A_Guard_That_A_Query_Runs_Declares_A_Payload_Type()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => machine.SetTriggerPayload<int>(LightTrigger.Dim) is not null);

            var evaluate = () => machine.EvaluateTriggers();

            evaluate.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Dim' cannot have its payload type declared while a query is evaluating triggers. " +
                "Declare it before the query or after it.");
        }

        [Fact]
        public void Should_Allow_Configuration_After_A_Guard_Throws_From_A_Query()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => throw new TimeoutException());
            var evaluate = () => machine.EvaluateTriggers();

            evaluate.ShouldThrow<TimeoutException>();
            machine.Configure(LightState.Off).Permit(LightTrigger.Break, LightState.Broken);

            machine.EvaluateTrigger(LightTrigger.Break).Status.ShouldBe(TriggerStatus.Permitted);
        }

        [Fact]
        public void Should_Throw_After_Disposal()
        {
            var machine = CreateSwitchableLight();
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Dispose();

            var evaluateAll = () => machine.EvaluateTriggers();
            var evaluateOne = () => machine.EvaluateTrigger(LightTrigger.SwitchOn);
            var evaluateWithPayload = () => machine.EvaluateTrigger(dim, 40);

            evaluateAll.ShouldThrow<ObjectDisposedException>();
            evaluateOne.ShouldThrow<ObjectDisposedException>();
            evaluateWithPayload.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public void Should_Finish_The_Query_Before_A_Disposal_A_Guard_Asks_For()
        {
            var isCompleted = false;
            var wasCompletedInGuard = false;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            using var subscription = machine.States.Subscribe(_ => { }, () => isCompleted = true);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () =>
                {
                    machine.Dispose();
                    wasCompletedInGuard = isCompleted;
                    return true;
                })
                .Permit(LightTrigger.Break, LightState.Broken);

            var evaluations = machine.EvaluateTriggers();
            var evaluateAgain = () => machine.EvaluateTriggers();

            evaluations.Select(evaluation => evaluation.Status).ShouldBe([TriggerStatus.Permitted, TriggerStatus.Permitted]);
            wasCompletedInGuard.ShouldBeFalse();
            isCompleted.ShouldBeTrue();
            evaluateAgain.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public async Task Should_Throw_While_Another_Thread_Is_Firing()
        {
            using var gate = new FiringGate();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, gate.Hold);

            await gate.FireAndRunWhileHeld(machine, () =>
            {
                var evaluate = () => machine.EvaluateTriggers();

                evaluate.ShouldThrow<InvalidOperationException>().Message.ShouldBe(OverlappingQueryMessage);
            });

            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Throw_While_Another_Thread_Is_Running_A_Query()
        {
            using var gate = new FiringGate();
            var machine = CreateLightHeldByItsGuard(gate);

            var evaluations = await gate.EvaluateAndRunWhileHeld(machine, () =>
            {
                var evaluate = () => machine.EvaluateTrigger(LightTrigger.Break);

                evaluate.ShouldThrow<InvalidOperationException>().Message.ShouldBe(OverlappingQueryMessage);
            });

            evaluations.ShouldBe([new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Permitted, [])]);
        }

        [Fact]
        public async Task Should_Stop_Another_Thread_From_Firing_While_It_Runs()
        {
            using var gate = new FiringGate();
            var machine = CreateLightHeldByItsGuard(gate);

            var evaluations = await gate.EvaluateAndRunWhileHeld(machine, () =>
            {
                var fire = () => machine.Fire(LightTrigger.Break);

                fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                    "Trigger 'Break' cannot be fired: another thread is firing a trigger or running a query on this machine. " +
                    "The calls must not overlap; serialise them.");
            });

            evaluations.Single().Status.ShouldBe(TriggerStatus.Permitted);
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public async Task Should_Stop_Another_Thread_From_Configuring_While_It_Runs()
        {
            using var gate = new FiringGate();
            var machine = CreateLightHeldByItsGuard(gate);

            await gate.EvaluateAndRunWhileHeld(machine, () =>
            {
                var configure = () => machine.Configure(LightState.On);
                var declare = () => machine.SetTriggerPayload<int>(LightTrigger.Dim);

                configure.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                    "State 'On' cannot be configured while a query is evaluating triggers. Configure it before the query or after it.");

                declare.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                    "Trigger 'Dim' cannot have its payload type declared while a query is evaluating triggers. " +
                    "Declare it before the query or after it.");
            });

            machine.Configure(LightState.On).Permit(LightTrigger.SwitchOff, LightState.Off);
        }

        [Fact]
        public async Task Should_Make_A_Trigger_From_A_Source_On_Another_Thread_A_Failure()
        {
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            using var gate = new FiringGate();
            var machine = CreateLightHeldByItsGuard(gate);
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            await gate.EvaluateAndRunWhileHeld(machine, () => buttons.OnNext(LightTrigger.Flicker));

            var error = errors.ShouldHaveSingleItem();
            error.Trigger.ShouldBe(LightTrigger.Flicker);
            error.State.ShouldBe(LightState.Off);

            error.Exception.ShouldBeOfType<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Flicker' cannot be fired: another thread is firing a trigger or running a query on this machine. " +
                "The calls must not overlap; serialise them.");

            machine.State.ShouldBe(LightState.Off);

            buttons.OnNext(LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Finish_Before_A_Disposal_On_Another_Thread_Takes_Effect()
        {
            var isCompleted = false;
            using var gate = new FiringGate();
            var machine = CreateLightHeldByItsGuard(gate);
            using var subscription = machine.States.Subscribe(_ => { }, () => isCompleted = true);

            var evaluations = await gate.EvaluateAndRunWhileHeld(machine, () =>
            {
                machine.Dispose();

                isCompleted.ShouldBeFalse();
            });

            evaluations.Single().Status.ShouldBe(TriggerStatus.Permitted);
            isCompleted.ShouldBeTrue();
        }

        // Real threads, because the guarantee is about them: guards never run on two threads at once, whoever asked, and
        // a call that would overlap is refused. The seed is written out so that a failure can be repeated with it.
        [Fact]
        public async Task Should_Never_Run_Two_Guards_At_Once_While_Threads_Fire_Query_And_Subscribe()
        {
            const int threadCount = 4;
            const int callsPerThread = 2_500;

            var cancellationToken = TestContext.Current.CancellationToken;
            var seed = Random.Shared.Next();
            TestContext.Current.TestOutputHelper?.WriteLine($"Seed: {seed}");

            var running = 0;
            var guardRuns = 0;
            var overlaps = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Toggle, LightState.On, Guard)
                .InternalTransitionIf(LightTrigger.Flicker, Guard);

            machine.Configure(LightState.On)
                .PermitIf(LightTrigger.Toggle, LightState.Off, Guard)
                .InternalTransitionIf(LightTrigger.Flicker, Guard);

            using var start = new Barrier(threadCount);

            var calling = Enumerable.Range(0, threadCount)
                .Select(threadIndex => Task.Factory.StartNew(
                    () => CallRepeatedly(machine, new Random(seed + threadIndex), callsPerThread, start, cancellationToken),
                    cancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default))
                .ToArray();

            var refusals = (await Task.WhenAll(calling)).SelectMany(messages => messages).ToList();

            TestContext.Current.TestOutputHelper?.WriteLine($"Guard runs: {guardRuns}; refused calls: {refusals.Count}");
            guardRuns.ShouldBeGreaterThan(0);
            overlaps.ShouldBe(0);

            refusals.Distinct().ShouldBeSubsetOf(
            [
                OverlappingQueryMessage,
                "Trigger 'Toggle' cannot be fired: another thread is firing a trigger or running a query on this machine. " +
                "The calls must not overlap; serialise them.",
                "Trigger 'Flicker' cannot be fired: another thread is firing a trigger or running a query on this machine. " +
                "The calls must not overlap; serialise them."
            ]);

            // Spins, because a guard that returned at once would leave little for another one to overlap.
            bool Guard()
            {
                Interlocked.Increment(ref guardRuns);

                if (Interlocked.Increment(ref running) > 1)
                {
                    Interlocked.Increment(ref overlaps);
                }

                Thread.SpinWait(50);
                Interlocked.Decrement(ref running);

                return true;
            }
        }

        // Returns the message of every call that was refused. Any other exception leaves the task and fails the test.
        private static List<string> CallRepeatedly(StateMachine<LightState, LightTrigger> machine, Random random, int callCount,
            Barrier start, CancellationToken cancellationToken)
        {
            var refusals = new List<string>();
            start.SignalAndWait(cancellationToken);

            foreach (var _ in Enumerable.Range(0, callCount))
            {
                try
                {
                    switch (random.Next(4))
                    {
                        case 0:
                            machine.Fire(LightTrigger.Toggle);
                            break;
                        case 1:
                            machine.Fire(LightTrigger.Flicker);
                            break;
                        case 2:
                            machine.TriggerEvaluations.Subscribe(_ => { }).Dispose();
                            break;
                        default:
                            machine.EvaluateTriggers();
                            break;
                    }
                }
                catch (InvalidOperationException exception)
                {
                    refusals.Add(exception.Message);
                }

                Thread.SpinWait(random.Next(100));
            }

            return refusals;
        }
    }

    public class TriggerEvaluations : StateMachineFixture
    {
        [Fact]
        public void Should_Throw_When_The_Observer_Is_Null()
        {
            var machine = CreateSwitchableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var subscribe = () => machine.TriggerEvaluations.Subscribe(null);
#pragma warning restore CS8625

            subscribe.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("observer");
        }

        [Fact]
        public void Should_Give_A_New_Subscriber_The_Current_List_While_It_Subscribes()
        {
            var received = new List<IReadOnlyList<TriggerEvaluation<LightTrigger>>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.Break, LightState.Broken)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light must have power");

            using var subscription = machine.TriggerEvaluations.Subscribe(received.Add);

            received.ShouldHaveSingleItem().ShouldBe(
            [
                new TriggerEvaluation<LightTrigger>(LightTrigger.Break, TriggerStatus.Permitted, []),
                new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Blocked, ["the light must have power"])
            ]);
        }

        [Fact]
        public void Should_Evaluate_Afresh_For_A_New_Subscriber_And_Not_Notify_The_Others()
        {
            var hasPower = false;
            var first = new List<string>();
            var second = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => hasPower);

            using var firstSubscription = Record(machine, first);
            hasPower = true;
            using var secondSubscription = Record(machine, second);

            first.ShouldBe(["SwitchOn Blocked"]);
            second.ShouldBe(["SwitchOn Permitted"]);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Be_Notified_After_Each_Move_Completes_And_Before_The_Next_Queued_Trigger(FiringMember member)
        {
            var log = new List<string>();
            var machine = CreateSwitchableLight();
            machine.Configure(LightState.On).OnEntry(() => machine.Fire(LightTrigger.SwitchOff));
            using var completed = machine.TransitionCompleted.Subscribe(transition => log.Add($"completed {transition.Destination}"));
            using var evaluated = Record(machine, log);

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            log.ShouldBe(["SwitchOn Permitted", "completed On", "SwitchOff Permitted", "completed Off", "SwitchOn Permitted"]);
        }

        [Theory]
        [InlineData(LightTrigger.Reset)]
        [InlineData(LightTrigger.Flicker)]
        public void Should_Be_Notified_After_A_Reentry_Or_An_Internal_Transition_Changes_The_Data_A_Guard_Reads(LightTrigger trigger)
        {
            var hasPower = false;
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => hasPower)
                .PermitReentry(LightTrigger.Reset)
                .InternalTransition(LightTrigger.Flicker, () => hasPower = true)
                .OnEntry(() => hasPower = true);

            using var subscription = Record(machine, log);

            machine.Fire(trigger);

            log.ShouldBe(
            [
                "SwitchOn Blocked, Reset Permitted, Flicker Permitted",
                "SwitchOn Permitted, Reset Permitted, Flicker Permitted"
            ]);
        }

        [Fact]
        public void Should_Not_Be_Notified_After_A_Blocked_Trigger()
        {
            var isBlown = false;
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false)
                .PermitIf(LightTrigger.Break, LightState.Broken, () => isBlown);

            using var subscription = Record(machine, log);
            isBlown = true;

            machine.Fire(LightTrigger.SwitchOn).Kind.ShouldBe(TransitionKind.Blocked);

            log.ShouldBe(["SwitchOn Blocked, Break Blocked"]);
        }

        [Fact]
        public void Should_Not_Be_Notified_When_A_Move_Leaves_The_List_Unchanged()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.Toggle, LightState.On);
            machine.Configure(LightState.On).Permit(LightTrigger.Toggle, LightState.Broken);
            using var subscription = Record(machine, log);

            machine.Fire(LightTrigger.Toggle);

            log.ShouldBe(["Toggle Permitted"]);

            machine.Fire(LightTrigger.Toggle);

            log.ShouldBe(["Toggle Permitted", ""]);
        }

        [Fact]
        public void Should_Be_Notified_When_Only_The_Order_Changed()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.Toggle, LightState.On)
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.On)
                .Permit(LightTrigger.Break, LightState.Broken)
                .Permit(LightTrigger.Toggle, LightState.Off);

            using var subscription = Record(machine, log);

            machine.Fire(LightTrigger.Toggle);

            log.ShouldBe(["Toggle Permitted, Break Permitted", "Break Permitted, Toggle Permitted"]);
        }

        [Fact]
        public void Should_Not_Be_Notified_Of_Configuration_Until_A_Trigger_Is_Processed()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            using var subscription = Record(machine, log);

            machine.Configure(LightState.Off).InternalTransition(LightTrigger.Flicker);

            log.ShouldBe([""]);

            machine.Fire(LightTrigger.Flicker);

            log.ShouldBe(["", "Flicker Permitted"]);
        }

        [Fact]
        public void Should_Compare_The_List_With_The_Last_One_Each_Subscriber_Received()
        {
            var hasPower = false;
            var before = new List<string>();
            var after = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => hasPower)
                .InternalTransition(LightTrigger.Flicker);

            using var beforeSubscription = Record(machine, before);
            hasPower = true;
            using var afterSubscription = Record(machine, after);

            machine.Fire(LightTrigger.Flicker);

            before.ShouldBe(["SwitchOn Blocked, Flicker Permitted", "SwitchOn Permitted, Flicker Permitted"]);
            after.ShouldBe(["SwitchOn Permitted, Flicker Permitted"]);
        }

        [Fact]
        public void Should_Run_No_Guard_Without_A_Subscriber_And_Each_Guard_Once_With_Several()
        {
            var guardRuns = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => ++guardRuns > 0)
                .InternalTransition(LightTrigger.Flicker);

            machine.Fire(LightTrigger.Flicker);

            guardRuns.ShouldBe(0);

            var first = machine.TriggerEvaluations.Subscribe(_ => { });
            var second = machine.TriggerEvaluations.Subscribe(_ => { });

            guardRuns.ShouldBe(2);

            machine.Fire(LightTrigger.Flicker);

            guardRuns.ShouldBe(3);

            first.Dispose();
            second.Dispose();
            machine.Fire(LightTrigger.Flicker);

            guardRuns.ShouldBe(3);
        }

        [Fact]
        public void Should_Let_A_Guard_That_Throws_For_A_Notification_Leave_Fire_With_The_Transition_Finished()
        {
            var fault = new TimeoutException("the meter did not answer");
            var isMeterDown = true;
            var log = new List<string>();
            var machine = CreateSwitchableLight();

            machine.Configure(LightState.On)
                .OnEntry(() => machine.Fire(LightTrigger.SwitchOff))
                .PermitIf(LightTrigger.Break, LightState.Broken, () => isMeterDown ? throw fault : true);

            using var completed = machine.TransitionCompleted.Subscribe(transition => log.Add($"completed {transition.Destination}"));
            using var evaluated = Record(machine, log);
            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<TimeoutException>().ShouldBeSameAs(fault);

            // The trigger the entry action queued was discarded, so the machine is still on.
            machine.State.ShouldBe(LightState.On);
            log.ShouldBe(["SwitchOn Permitted", "completed On"]);

            isMeterDown = false;
            machine.Fire(LightTrigger.Break);

            log.ShouldBe(["SwitchOn Permitted", "completed On", "completed Broken", ""]);
        }

        [Fact]
        public void Should_Report_A_Guard_That_Throws_For_A_Notification_When_A_Source_Fired_The_Trigger()
        {
            var fault = new TimeoutException("the meter did not answer");
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            var machine = CreateSwitchableLight();
            machine.Configure(LightState.On).PermitIf(LightTrigger.Break, LightState.Broken, () => throw fault);
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var evaluated = machine.TriggerEvaluations.Subscribe(_ => { });
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.SwitchOn);

            errors.ShouldBe([new StateMachineError<LightState, LightTrigger>(LightTrigger.SwitchOn, null, LightState.On, fault)]);

            buttons.OnNext(LightTrigger.SwitchOff);

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Not_Subscribe_When_A_Guard_Throws_For_The_First_List()
        {
            var fault = new TimeoutException("the meter did not answer");
            var isMeterDown = true;
            var log = new List<string>();
            var machine = CreateSwitchableLight();
            machine.Configure(LightState.Off).PermitIf(LightTrigger.Break, LightState.Broken, () => isMeterDown ? throw fault : true);
            var subscribe = () => Record(machine, log);

            subscribe.ShouldThrow<TimeoutException>().ShouldBeSameAs(fault);
            isMeterDown = false;
            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Not_Subscribe_An_Observer_That_Throws_On_The_First_List()
        {
            var fault = new TimeoutException("the display did not answer");
            var calls = 0;
            var machine = CreateSwitchableLight();

            var subscribe = () => machine.TriggerEvaluations.Subscribe(_ =>
            {
                calls++;
                throw fault;
            });

            subscribe.ShouldThrow<TimeoutException>().ShouldBeSameAs(fault);
            machine.Fire(LightTrigger.SwitchOn);

            calls.ShouldBe(1);
        }

        [Fact]
        public void Should_Keep_A_Subscriber_That_Throws_On_A_Later_List()
        {
            var fault = new TimeoutException("the display did not answer");
            var calls = 0;
            var machine = CreateSwitchableLight();

            using var subscription = machine.TriggerEvaluations.Subscribe(_ =>
            {
                calls++;

                if (calls == 2)
                {
                    throw fault;
                }
            });

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<TimeoutException>().ShouldBeSameAs(fault);
            machine.State.ShouldBe(LightState.On);

            machine.Fire(LightTrigger.SwitchOff);

            calls.ShouldBe(3);
        }

        [Fact]
        public void Should_Not_Be_Notified_When_An_Entry_Action_Throws()
        {
            var log = new List<string>();
            var machine = CreateSwitchableLight();
            machine.Configure(LightState.On).OnEntry(() => throw new TimeoutException());
            using var subscription = Record(machine, log);
            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<TimeoutException>();

            machine.State.ShouldBe(LightState.On);
            log.ShouldBe(["SwitchOn Permitted"]);

            machine.Fire(LightTrigger.SwitchOff);
            machine.EvaluateTriggers().Single().Trigger.ShouldBe(LightTrigger.SwitchOn);
        }

        [Fact]
        public void Should_Complete_Without_Another_List_When_The_Machine_Is_Disposed_During_A_Trigger()
        {
            var guardRuns = 0;
            var log = new List<string>();
            var machine = CreateSwitchableLight();

            machine.Configure(LightState.On)
                .OnEntry(machine.Dispose)
                .PermitIf(LightTrigger.Break, LightState.Broken, () => ++guardRuns > 0);

            using var completed = machine.TransitionCompleted.Subscribe(transition => log.Add($"completed {transition.Destination}"));

            using var evaluated = machine.TriggerEvaluations.Subscribe(
                evaluations => log.Add(Describe(evaluations)), () => log.Add("ended"));

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["SwitchOn Permitted", "completed On", "ended"]);
            guardRuns.ShouldBe(0);
        }

        [Fact]
        public void Should_Throw_When_Subscribed_To_After_Disposal()
        {
            var machine = CreateSwitchableLight();
            machine.Dispose();

            var subscribe = () => machine.TriggerEvaluations.Subscribe(_ => { });

            subscribe.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public void Should_Give_A_Subscriber_That_Subscribes_From_An_Action_The_List_For_That_Moment()
        {
            var log = new List<string>();
            using var subscriptions = new CompositeDisposable();
            var machine = CreateSwitchableLight();
            machine.Configure(LightState.Off).OnExit(() => subscriptions.Add(Record(machine, log)));

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["SwitchOn Permitted", "SwitchOff Permitted"]);
        }

        [Fact]
        public void Should_Throw_When_Subscribed_To_From_A_Guard()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On,
                () => machine.TriggerEvaluations.Subscribe(_ => { }) is not null);

            var fire = () => machine.Fire(LightTrigger.SwitchOn);
            var evaluate = () => machine.EvaluateTriggers();

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(QueryWhileDecidingMessage);
            evaluate.ShouldThrow<InvalidOperationException>().Message.ShouldBe(QueryWhileDecidingMessage);
        }

        [Fact]
        public void Should_Throw_When_Subscribed_To_From_A_Destination_Function()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.Toggle, () =>
            {
                machine.TriggerEvaluations.Subscribe(_ => { });
                return LightState.On;
            });

            var fire = () => machine.Fire(LightTrigger.Toggle);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(QueryWhileDecidingMessage);
        }

        [Fact]
        public async Task Should_Throw_When_Subscribed_To_While_Another_Thread_Is_Firing()
        {
            var log = new List<string>();
            using var gate = new FiringGate();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, gate.Hold);

            await gate.FireAndRunWhileHeld(machine, () =>
            {
                var subscribe = () => Record(machine, log);

                subscribe.ShouldThrow<InvalidOperationException>().Message.ShouldBe(OverlappingQueryMessage);
            });

            log.ShouldBeEmpty();
        }

        [Fact]
        public async Task Should_Throw_When_Subscribed_To_While_Another_Thread_Is_Running_A_Query()
        {
            var log = new List<string>();
            using var gate = new FiringGate();
            var machine = CreateLightHeldByItsGuard(gate);

            await gate.EvaluateAndRunWhileHeld(machine, () =>
            {
                var subscribe = () => Record(machine, log);

                subscribe.ShouldThrow<InvalidOperationException>().Message.ShouldBe(OverlappingQueryMessage);
            });

            log.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Queue_A_Trigger_Fired_From_A_Notification()
        {
            var log = new List<string>();
            var machine = CreateSwitchableLight();

            using var subscription = machine.TriggerEvaluations.Subscribe(evaluations =>
            {
                log.Add(Describe(evaluations));

                if (machine.State is LightState.On)
                {
                    log.Add($"{machine.Fire(LightTrigger.SwitchOff).Kind}");
                }
            });

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["SwitchOn Permitted", "SwitchOff Permitted", "Queued", "SwitchOn Permitted"]);
            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Run_A_Trigger_Fired_From_The_First_List_After_That_List_And_Before_Subscribe_Returns()
        {
            var log = new List<string>();
            var machine = CreateSwitchableLight();

            using var subscription = machine.TriggerEvaluations.Subscribe(evaluations =>
            {
                log.Add($"start {Describe(evaluations)}");

                if (machine.State is LightState.Off)
                {
                    log.Add($"{machine.Fire(LightTrigger.SwitchOn).Kind}");
                }

                log.Add("end");
            });

            log.ShouldBe(["start SwitchOn Permitted", "Queued", "end", "start SwitchOff Permitted", "end"]);
            machine.State.ShouldBe(LightState.On);

            machine.Fire(LightTrigger.SwitchOff);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Not_Subscribe_When_A_Trigger_Fired_From_The_First_List_Fails()
        {
            var calls = 0;
            var machine = CreateSwitchableLight();

            var subscribe = () => machine.TriggerEvaluations.Subscribe(_ =>
            {
                calls++;
                machine.Fire(LightTrigger.Break);
            });

            subscribe.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Break' is not handled in state 'Off': the state has no registration for it. " +
                "Permit it with Configure(Off).Permit(Break, destination), or another registration for the trigger.");

            machine.Fire(LightTrigger.SwitchOn).Kind.ShouldBe(TransitionKind.Transitioned);
            calls.ShouldBe(1);
        }

        [Fact]
        public void Should_Report_A_Trigger_From_A_Source_That_Fails_While_The_First_List_Is_Received()
        {
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            var log = new List<string>();
            var machine = CreateSwitchableLight();
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            using var subscription = machine.TriggerEvaluations.Subscribe(evaluations =>
            {
                log.Add(Describe(evaluations));

                if (log.Count == 1)
                {
                    buttons.OnNext(LightTrigger.Break);
                }
            });

            errors.ShouldHaveSingleItem().Trigger.ShouldBe(LightTrigger.Break);

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["SwitchOn Permitted", "SwitchOff Permitted"]);
        }

        [Fact]
        public void Should_Leave_Configuration_Open_Until_A_Trigger_Fired_From_The_First_List_Runs()
        {
            var machine = CreateSwitchableLight();
            using var quiet = machine.TriggerEvaluations.Subscribe(_ => { });

            using var firing = machine.TriggerEvaluations.Take(1).Subscribe(_ =>
            {
                machine.Fire(LightTrigger.SwitchOn);
                machine.Configure(LightState.On).PermitReentry(LightTrigger.Reset);
            });

            var configure = () => machine.Configure(LightState.Off);

            configure.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");

            machine.EvaluateTriggers().Select(evaluation => evaluation.Trigger).ShouldBe([LightTrigger.SwitchOff, LightTrigger.Reset]);
        }

        [Fact]
        public void Should_Complete_And_Discard_The_Queue_When_The_First_List_Disposes_The_Machine()
        {
            var log = new List<string>();
            var machine = CreateSwitchableLight();
            using var states = machine.States.Subscribe(state => log.Add($"{state}"));

            using var subscription = machine.TriggerEvaluations.Subscribe(
                evaluations =>
                {
                    log.Add(Describe(evaluations));
                    machine.Fire(LightTrigger.SwitchOn);
                    machine.Dispose();
                },
                () => log.Add("ended"));

            log.ShouldBe(["Off", "SwitchOn Permitted", "ended"]);
        }

        private static IDisposable Record(StateMachine<LightState, LightTrigger> machine, List<string> log)
        {
            return machine.TriggerEvaluations.Subscribe(evaluations => log.Add(Describe(evaluations)));
        }

        private static string Describe(IReadOnlyList<TriggerEvaluation<LightTrigger>> evaluations)
        {
            return string.Join(", ", evaluations.Select(evaluation => $"{evaluation.Trigger} {evaluation.Status}"));
        }
    }

    public class Blocked : StateMachineFixture
    {
        [Fact]
        public void Should_Carry_The_Result_Fire_Returns()
        {
            var received = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitIf(dim, LightState.On, level => level > 50, "the level must be over 50")
                .PermitIf(dim, LightState.Broken, level => level > 90, "the level must be over 90");

            using var subscription = machine.Blocked.Subscribe(received.Add);

            var result = machine.Fire(dim, 40);

            var transition = received.ShouldHaveSingleItem();
            transition.ShouldBeSameAs(result);
            transition.Kind.ShouldBe(TransitionKind.Blocked);
            transition.Payload.ShouldBe(40);
            transition.FailedGuards.ShouldBe(["the level must be over 50", "the level must be over 90"]);
        }

        [Fact]
        public void Should_Be_Notified_Before_Fire_Returns_And_Not_Replay()
        {
            var log = new List<string>();
            var machine = CreateLightWithEveryOutcome();
            machine.Fire(LightTrigger.Break);
            using var subscription = machine.Blocked.Subscribe(transition => log.Add($"blocked {transition.Trigger}"));

            log.ShouldBeEmpty();

            machine.Fire(LightTrigger.Break);
            log.Add("returned");

            log.ShouldBe(["blocked Break", "returned"]);
        }

        [Theory]
        [InlineData(LightTrigger.Reset)]
        [InlineData(LightTrigger.Flicker)]
        [InlineData(LightTrigger.SwitchOn)]
        public void Should_Not_Carry_A_Trigger_The_Machine_Accepts(LightTrigger trigger)
        {
            var received = new List<LightTrigger>();
            var machine = CreateLightWithEveryOutcome();
            using var subscription = machine.Blocked.Subscribe(transition => received.Add(transition.Trigger));

            machine.Fire(LightTrigger.Break);
            machine.Fire(trigger);

            received.ShouldBe([LightTrigger.Break]);
        }

        [Fact]
        public void Should_Not_Carry_A_Guard_That_Failed_Before_Another_Passed_Or_The_Fallback_Applied()
        {
            var received = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Toggle, LightState.Broken, () => false)
                .PermitIf(LightTrigger.Toggle, LightState.On, () => true);

            machine.Configure(LightState.On)
                .PermitIf(LightTrigger.Toggle, LightState.Broken, () => false)
                .PermitOtherwise(LightTrigger.Toggle, LightState.Off)
                .PermitIf(LightTrigger.Break, LightState.Broken, () => false);

            using var subscription = machine.Blocked.Subscribe(received.Add);

            machine.Fire(LightTrigger.Toggle).FailedGuards.ShouldBeEmpty();
            machine.Fire(LightTrigger.Toggle).FailedGuards.ShouldBeEmpty();

            received.ShouldBeEmpty();

            machine.Fire(LightTrigger.Toggle);
            machine.Fire(LightTrigger.Break);

            received.ShouldHaveSingleItem().Trigger.ShouldBe(LightTrigger.Break);
        }

        [Fact]
        public void Should_Not_Carry_An_Unhandled_Trigger()
        {
            var received = new List<LightTrigger>();
            var machine = CreateLightWithEveryOutcome();
            using var subscription = machine.Blocked.Subscribe(transition => received.Add(transition.Trigger));
            var fire = () => machine.Fire(LightTrigger.Toggle);

            fire.ShouldThrow<InvalidOperationException>();
            machine.Fire(LightTrigger.Break);

            received.ShouldBe([LightTrigger.Break]);
        }

        [Fact]
        public void Should_Carry_A_Trigger_From_A_Source_Which_Is_Not_A_Failure_And_Leaves_The_Source_Connected()
        {
            var received = new List<Transition<LightState, LightTrigger>>();
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            var machine = CreateLightWithEveryOutcome();
            using var blocked = machine.Blocked.Subscribe(received.Add);
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.Break);

            var transition = received.ShouldHaveSingleItem();
            transition.Trigger.ShouldBe(LightTrigger.Break);
            transition.FailedGuards.ShouldBe(["() => false"]);
            errors.ShouldBeEmpty();

            buttons.OnNext(LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Carry_A_Queued_Trigger_When_It_Is_Processed()
        {
            var log = new List<string>();
            var machine = CreateLightWithEveryOutcome();
            machine.Configure(LightState.Off).OnEntry(() => machine.Fire(LightTrigger.Break));
            using var completed = machine.TransitionCompleted.Subscribe(transition => log.Add($"completed {transition.Trigger}"));
            using var blocked = machine.Blocked.Subscribe(transition => log.Add($"blocked {transition.Trigger}"));

            machine.Fire(LightTrigger.Reset);

            log.ShouldBe(["completed Reset", "blocked Break"]);
        }

        [Fact]
        public void Should_Let_A_Subscribers_Exception_Leave_Fire_With_The_State_Unchanged()
        {
            var fault = new TimeoutException("the log did not answer");
            var calls = 0;
            var machine = CreateLightWithEveryOutcome();

            using var subscription = machine.Blocked.Subscribe(_ =>
            {
                calls++;
                throw fault;
            });

            var fire = () => machine.Fire(LightTrigger.Break);

            fire.ShouldThrow<TimeoutException>().ShouldBeSameAs(fault);
            machine.State.ShouldBe(LightState.Off);

            // The subscriber stays subscribed, as on the other streams.
            fire.ShouldThrow<TimeoutException>();
            calls.ShouldBe(2);
        }

        [Fact]
        public void Should_Report_A_Subscribers_Exception_When_A_Source_Fired_The_Trigger()
        {
            var fault = new TimeoutException("the log did not answer");
            var errors = new List<StateMachineError<LightState, LightTrigger>>();
            var machine = CreateLightWithEveryOutcome();
            using var blocked = machine.Blocked.Subscribe(_ => throw fault);
            using var watching = machine.Errors.Subscribe(errors.Add);
            using var buttons = new Subject<LightTrigger>();
            using var input = machine.FireFrom(buttons);

            buttons.OnNext(LightTrigger.Break);

            errors.ShouldBe([new StateMachineError<LightState, LightTrigger>(LightTrigger.Break, null, LightState.Off, fault)]);
        }

        [Fact]
        public void Should_Queue_A_Trigger_Fired_From_A_Notification()
        {
            var kinds = new List<TransitionKind>();
            var machine = CreateLightWithEveryOutcome();
            using var subscription = machine.Blocked.Subscribe(_ => kinds.Add(machine.Fire(LightTrigger.SwitchOn).Kind));

            var result = machine.Fire(LightTrigger.Break);

            result.Kind.ShouldBe(TransitionKind.Blocked);
            kinds.ShouldBe([TransitionKind.Queued]);
            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public async Task Should_Allow_Another_Thread_To_Subscribe_While_One_Is_Firing()
        {
            var received = new List<LightTrigger>();
            using var subscriptions = new CompositeDisposable();
            using var gate = new FiringGate();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, gate.Hold);
            machine.Configure(LightState.On).PermitIf(LightTrigger.Break, LightState.Broken, () => false);

            await gate.FireAndRunWhileHeld(machine,
                () => subscriptions.Add(machine.Blocked.Subscribe(transition => received.Add(transition.Trigger))));

            machine.Fire(LightTrigger.Break);

            received.ShouldBe([LightTrigger.Break]);
        }

        [Fact]
        public void Should_Complete_When_The_Machine_Is_Disposed_And_Then_Refuse_A_Subscriber()
        {
            var isCompleted = false;
            var machine = CreateLightWithEveryOutcome();
            using var subscription = machine.Blocked.Subscribe(_ => { }, () => isCompleted = true);

            machine.Dispose();

            var subscribe = () => machine.Blocked.Subscribe(_ => { });

            isCompleted.ShouldBeTrue();
            subscribe.ShouldThrow<ObjectDisposedException>();
        }
    }

    public class IsInState : StateMachineFixture
    {
        [Fact]
        public void Should_Throw_When_The_State_Is_Null()
        {
            var machine = new StateMachine<string, string>("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            Action ask = () => machine.IsInState(null);
#pragma warning restore CS8625

            ask.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("state");
        }

        [Fact]
        public void Should_Throw_After_Disposal()
        {
            var machine = CreateSwitchableLight();
            machine.Dispose();

            Action ask = () => machine.IsInState(LightState.Off);

            ask.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public void Should_Follow_The_Current_State()
        {
            var machine = CreateSwitchableLight();

            machine.IsInState(LightState.Off).ShouldBeTrue();
            machine.IsInState(LightState.On).ShouldBeFalse();

            machine.Fire(LightTrigger.SwitchOn);

            machine.IsInState(LightState.Off).ShouldBeFalse();
            machine.IsInState(LightState.On).ShouldBeTrue();
        }

        [Fact]
        public void Should_Be_False_For_A_State_The_Machine_Does_Not_Know()
        {
            var machine = CreateSwitchableLight();

            machine.IsInState(LightState.Broken).ShouldBeFalse();
        }

        [Fact]
        public void Should_Answer_From_A_Guard()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => machine.IsInState(LightState.Off));

            machine.Fire(LightTrigger.SwitchOn).Kind.ShouldBe(TransitionKind.Transitioned);
        }

        [Fact]
        public void Should_Compare_With_The_States_Own_Equality()
        {
            var machine = new StateMachine<Version, string>(new Version(1, 0));

            machine.IsInState(new Version(1, 0)).ShouldBeTrue();
        }
    }

    public class Disposal : StateMachineFixture
    {
        [Fact]
        public void Should_Complete_Every_Stream()
        {
            var events = new List<string>();
            var machine = CreateSwitchableLight();
            using var watching = RecordEveryStream(machine, events);
            machine.Fire(LightTrigger.SwitchOn);

            machine.Dispose();

            events.ShouldBe(
                [
                    "States: Off", "Transitioned: On", "States: On", "TransitionCompleted: On",
                    "States completed", "Transitioned completed", "TransitionCompleted completed", "Errors completed"
                ],
                ignoreOrder: true);
        }

        [Fact]
        public void Should_Complete_A_Chain_Of_Operators()
        {
            var machine = CreateSwitchableLight();
            var batches = new List<IList<LightState>>();
            using var watching = machine.States.Buffer(10).Subscribe(batches.Add);
            machine.Fire(LightTrigger.SwitchOn);

            machine.Dispose();

            batches.ShouldHaveSingleItem().ShouldBe([LightState.Off, LightState.On]);
        }

        [Fact]
        public void Should_Not_Complete_A_Subscriber_That_Has_Unsubscribed()
        {
            var events = new List<string>();
            var machine = CreateSwitchableLight();
            var watching = machine.States.Subscribe(_ => { }, () => events.Add("unsubscribed"));
            using var stillWatching = machine.States.Subscribe(_ => { }, () => events.Add("subscribed"));
            watching.Dispose();

            machine.Dispose();

            events.ShouldBe(["subscribed"]);
        }

        [Fact]
        public void Should_End_Every_Input()
        {
            var machine = CreateSwitchableLight();
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            using var buttons = new Subject<LightTrigger>();
            using var levels = new Subject<int>();
            machine.FireFrom(buttons);
            machine.FireFrom(dim, levels);
            buttons.HasObservers.ShouldBeTrue();
            levels.HasObservers.ShouldBeTrue();

            machine.Dispose();

            buttons.HasObservers.ShouldBeFalse();
            levels.HasObservers.ShouldBeFalse();
        }

        [Fact]
        public void Should_Ignore_A_Source_That_Emits_After_Its_Input_Ended()
        {
            IObserver<LightTrigger>? input = null;
            var exited = 0;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => exited++)
                .PermitReentry(LightTrigger.Reset);

            // Keeps emitting after it is unsubscribed, as a source that is not built with Rx may.
            machine.FireFrom(Observable.Create<LightTrigger>(observer =>
            {
                input = observer;
                return Disposable.Empty;
            }));

            var received = input.ShouldNotBeNull();
            received.OnNext(LightTrigger.Reset);

            machine.Dispose();
            received.OnNext(LightTrigger.Reset);

            exited.ShouldBe(1);
        }

        [Fact]
        public void Should_End_The_Other_Inputs_When_A_Source_Throws_While_It_Is_Unsubscribed()
        {
            var machine = CreateSwitchableLight();
            using var buttons = new Subject<LightTrigger>();
            machine.FireFrom(Observable.Create<LightTrigger>(_ => Disposable.Create(() => throw new TimeoutException())));
            machine.FireFrom(buttons);
            buttons.HasObservers.ShouldBeTrue();

            var dispose = machine.Dispose;

            dispose.ShouldNotThrow();
            buttons.HasObservers.ShouldBeFalse();
        }

        [Fact]
        public void Should_End_An_Input_Whose_Source_Disposes_The_Machine_While_It_Is_Subscribed_To()
        {
            var unsubscribed = false;
            var machine = CreateSwitchableLight();

            machine.FireFrom(Observable.Create<LightTrigger>(_ =>
            {
                machine.Dispose();
                return Disposable.Create(() => unsubscribed = true);
            }));

            unsubscribed.ShouldBeTrue();
        }

        [Fact]
        public void Should_Do_Nothing_When_Disposed_Again()
        {
            var completed = 0;
            var machine = CreateSwitchableLight();
            using var watching = machine.States.Subscribe(_ => { }, () => completed++);
            machine.Dispose();

            var dispose = machine.Dispose;

            dispose.ShouldNotThrow();
            completed.ShouldBe(1);
        }

        [Fact]
        public void Should_Throw_When_A_Trigger_Is_Fired()
        {
            var machine = CreateSwitchableLight();
            machine.Dispose();

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public void Should_Throw_When_A_Trigger_Is_Fired_With_A_Payload()
        {
            var machine = CreateSwitchableLight();
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Dispose();

            var fire = () => machine.Fire(dim, 30);

            fire.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public void Should_Throw_When_Triggers_Are_Connected()
        {
            var machine = CreateSwitchableLight();
            using var buttons = new Subject<LightTrigger>();
            machine.Dispose();

            var connect = () => machine.FireFrom(buttons);

            connect.ShouldThrow<ObjectDisposedException>();
            buttons.HasObservers.ShouldBeFalse();
        }

        [Fact]
        public void Should_Throw_When_Payloads_Are_Connected()
        {
            var machine = CreateSwitchableLight();
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            using var levels = new Subject<int>();
            machine.Dispose();

            var connect = () => machine.FireFrom(dim, levels);

            connect.ShouldThrow<ObjectDisposedException>();
            levels.HasObservers.ShouldBeFalse();
        }

        [Fact]
        public void Should_Throw_When_A_State_Is_Configured()
        {
            var machine = CreateSwitchableLight();
            machine.Dispose();

            var configure = () => machine.Configure(LightState.Broken);

            configure.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public void Should_Throw_When_A_Payload_Type_Is_Declared()
        {
            var machine = CreateSwitchableLight();
            machine.Dispose();

            var declare = () => machine.SetTriggerPayload<int>(LightTrigger.Dim);

            declare.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public void Should_Throw_When_The_State_Is_Read()
        {
            var machine = CreateSwitchableLight();
            machine.Dispose();

            Func<object> read = () => machine.State;

            read.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public void Should_Throw_When_States_Is_Subscribed_To()
        {
            var received = new List<LightState>();
            var machine = CreateSwitchableLight();
            machine.Dispose();

            var subscribe = () => machine.States.Subscribe(received.Add);

            subscribe.ShouldThrow<ObjectDisposedException>();
            received.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Throw_When_Transitioned_Is_Subscribed_To()
        {
            var machine = CreateSwitchableLight();
            machine.Dispose();

            var subscribe = () => machine.Transitioned.Subscribe(_ => { });

            subscribe.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public void Should_Throw_When_TransitionCompleted_Is_Subscribed_To()
        {
            var machine = CreateSwitchableLight();
            machine.Dispose();

            var subscribe = () => machine.TransitionCompleted.Subscribe(_ => { });

            subscribe.ShouldThrow<ObjectDisposedException>();
        }

        [Fact]
        public void Should_Throw_When_Errors_Is_Subscribed_To()
        {
            var machine = CreateSwitchableLight();
            machine.Dispose();

            var subscribe = () => machine.Errors.Subscribe(_ => { });

            subscribe.ShouldThrow<ObjectDisposedException>();
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Finish_The_Current_Trigger_When_Disposed_From_An_Action(FiringMember member)
        {
            var events = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, machine.Dispose);
            machine.Configure(LightState.On).OnEntry(() => events.Add("entered On"));
            using var watching = RecordEveryStream(machine, events);

            var transition = await FireThrough(member, machine, LightTrigger.SwitchOn);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            events.Take(5).ShouldBe(["States: Off", "Transitioned: On", "States: On", "entered On", "TransitionCompleted: On"]);

            events.Skip(5).ShouldBe(
                ["States completed", "Transitioned completed", "TransitionCompleted completed", "Errors completed"],
                ignoreOrder: true);
        }

        [Fact]
        public void Should_Finish_The_Current_Trigger_When_Disposed_From_A_Subscriber()
        {
            var events = new List<string>();
            var machine = CreateSwitchableLight();
            using var disposing = machine.Transitioned.Subscribe(_ => machine.Dispose());
            using var watching = RecordEveryStream(machine, events);

            machine.Fire(LightTrigger.SwitchOn);

            events.Take(4).ShouldBe(["States: Off", "Transitioned: On", "States: On", "TransitionCompleted: On"]);

            events.Skip(4).ShouldBe(
                ["States completed", "Transitioned completed", "TransitionCompleted completed", "Errors completed"],
                ignoreOrder: true);
        }

        [Theory]
        [InlineData(FiringMember.Fire)]
        [InlineData(FiringMember.FireAsync)]
        public async Task Should_Discard_The_Triggers_Queued_When_Disposed_From_An_Action(FiringMember member)
        {
            var kinds = new List<TransitionKind>();
            var visited = new List<LightState>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() =>
                {
                    kinds.Add(machine.Fire(LightTrigger.SwitchOff).Kind);
                    machine.Dispose();
                    kinds.Add(machine.Fire(LightTrigger.SwitchOff).Kind);
                })
                .Permit(LightTrigger.SwitchOff, LightState.Off);

            using var watching = machine.States.Subscribe(visited.Add);

            await FireThrough(member, machine, LightTrigger.SwitchOn);

            kinds.ShouldBe([TransitionKind.Queued, TransitionKind.Queued]);
            visited.ShouldBe([LightState.Off, LightState.On]);
        }

        [Fact]
        public void Should_End_The_Inputs_When_Disposed_By_Its_Own_Trigger()
        {
            var visited = new List<LightState>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(machine.Dispose)
                .Permit(LightTrigger.SwitchOff, LightState.Off);

            using var watching = machine.States.Subscribe(visited.Add);

            machine.FireFrom(new[] { LightTrigger.SwitchOn, LightTrigger.SwitchOff }.ToObservable());

            visited.ShouldBe([LightState.Off, LightState.On]);
        }

        [Fact]
        public void Should_Complete_The_Streams_When_The_Current_Trigger_Throws_After_Disposal()
        {
            var failure = new TimeoutException();
            var completed = false;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(machine.Dispose)
                .OnEntry(() => throw failure);

            using var watching = machine.States.Subscribe(_ => { }, () => completed = true);

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<TimeoutException>().ShouldBeSameAs(failure);
            completed.ShouldBeTrue();
        }

        [Fact]
        public async Task Should_Finish_The_Current_Trigger_When_Disposed_From_Another_Thread()
        {
            var events = new List<string>();
            using var gate = new FiringGate();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, gate.Hold);
            using var watching = RecordEveryStream(machine, events);

            await gate.FireAndRunWhileHeld(
                machine,
                () =>
                {
                    machine.Dispose();
                    events.Add("Dispose returned");
                });

            events.Take(5).ShouldBe(
                ["States: Off", "Dispose returned", "Transitioned: On", "States: On", "TransitionCompleted: On"]);

            events.Skip(5).ShouldBe(
                ["States completed", "Transitioned completed", "TransitionCompleted completed", "Errors completed"],
                ignoreOrder: true);
        }

        [Fact]
        public void Should_Complete_The_Remaining_Subscribers_When_One_Throws_While_Completing()
        {
            var completed = new List<string>();
            var machine = CreateSwitchableLight();
            using var throwing = machine.States.Subscribe(_ => { }, () => throw new TimeoutException());
            using var sameStream = machine.States.Subscribe(_ => { }, () => completed.Add("States"));
            using var otherStream = machine.Errors.Subscribe(_ => { }, () => completed.Add("Errors"));

            var dispose = machine.Dispose;

            dispose.ShouldNotThrow();
            completed.ShouldBe(["States", "Errors"], ignoreOrder: true);
        }

        [Fact]
        public void Should_Already_Be_Disposed_When_A_Subscriber_Completes()
        {
            Exception? thrown = null;
            var machine = CreateSwitchableLight();

            using var watching = machine.States.Subscribe(
                _ => { },
                () => thrown = Record.Exception(() => machine.Fire(LightTrigger.SwitchOn)));

            machine.Dispose();

            thrown.ShouldBeOfType<ObjectDisposedException>();
        }

        [Fact]
        public async Task Should_Not_Block_Another_Thread_That_Subscribes_While_A_Subscriber_Completes()
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            using var completing = new ManualResetEventSlim();
            using var attempted = new ManualResetEventSlim();
            var attemptedInTime = false;
            var machine = CreateSwitchableLight();

            using var watching = machine.States.Subscribe(
                _ => { },
                () =>
                {
                    completing.Set();
                    attemptedInTime = attempted.Wait(TimeSpan.FromSeconds(5), cancellationToken);
                });

            var subscribing = Task.Factory.StartNew(
                () =>
                {
                    completing.Wait(cancellationToken);
                    var thrown = Record.Exception(() => machine.States.Subscribe(_ => { }));
                    attempted.Set();
                    return thrown;
                },
                cancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);

            machine.Dispose();

            var exception = await subscribing;
            exception.ShouldBeOfType<ObjectDisposedException>();
            attemptedInTime.ShouldBeTrue();
        }

        // The request to dispose and the end of a firing can meet at any point: whichever thread sees the other must
        // complete the streams, once. Many short races give that window a chance to go wrong.
        [Fact]
        public async Task Should_Complete_Once_When_Disposed_As_Another_Thread_Fires()
        {
            var completions = new int[RaceCount];
            var machines = CreateLights();

            foreach (var (index, machine) in machines.Index())
            {
                machine.States.Subscribe(_ => { }, () => Interlocked.Increment(ref completions[index]));
            }

            var exceptions = await RaceWithDispose(machines, index => machines[index].Fire(LightTrigger.SwitchOn));

            completions.ShouldAllBe(count => count == 1);
            exceptions.ShouldAllBe(exception => exception is ObjectDisposedException);
        }

        [Fact]
        public async Task Should_Throw_Nothing_Into_A_Source_That_Emits_As_The_Machine_Is_Disposed()
        {
            var machines = CreateLights();
            var sources = machines.ConvertAll(_ => new Subject<LightTrigger>());

            foreach (var (index, machine) in machines.Index())
            {
                machine.FireFrom(sources[index]);
            }

            var exceptions = await RaceWithDispose(machines, index => sources[index].OnNext(LightTrigger.SwitchOn));

            exceptions.ShouldBeEmpty();
            sources.ShouldAllBe(source => !source.HasObservers);
        }

        private const int RaceCount = 20_000;

        private static List<StateMachine<LightState, LightTrigger>> CreateLights()
        {
            return [.. Enumerable.Range(0, RaceCount).Select(_ => CreateSwitchableLight())];
        }

        // Fires and disposes each machine on two threads at once, and returns what firing threw.
        private static async Task<List<Exception>> RaceWithDispose(List<StateMachine<LightState, LightTrigger>> machines, Action<int> fire)
        {
            var cancellationToken = TestContext.Current.CancellationToken;
            var exceptions = new List<Exception>();
            using var together = new Barrier(2);

            var firing = Task.Factory.StartNew(
                () =>
                {
                    foreach (var index in Enumerable.Range(0, machines.Count))
                    {
                        together.SignalAndWait(cancellationToken);

                        if (Record.Exception(() => fire.Invoke(index)) is { } exception)
                        {
                            exceptions.Add(exception);
                        }
                    }
                },
                cancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);

            var disposing = Task.Factory.StartNew(
                () =>
                {
                    foreach (var machine in machines)
                    {
                        together.SignalAndWait(cancellationToken);
                        machine.Dispose();
                    }
                },
                cancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default);

            await Task.WhenAll(firing, disposing);

            return exceptions;
        }

        private static CompositeDisposable RecordEveryStream(StateMachine<LightState, LightTrigger> machine, List<string> events)
        {
            return
            [
                machine.States.Subscribe(state => events.Add($"States: {state}"), () => events.Add("States completed")),
                machine.Transitioned.Subscribe(
                    transition => events.Add($"Transitioned: {transition.Destination}"), () => events.Add("Transitioned completed")),
                machine.TransitionCompleted.Subscribe(
                    transition => events.Add($"TransitionCompleted: {transition.Destination}"),
                    () => events.Add("TransitionCompleted completed")),
                machine.Errors.Subscribe(error => events.Add($"Errors: {error.Trigger}"), () => events.Add("Errors completed"))
            ];
        }
    }

    public class Equality : StateMachineFixture
    {
        private sealed record Step(string Name);

        private sealed class Room
        {
        }

        [Fact]
        public void Should_Transition_Between_String_States_On_String_Triggers()
        {
            var machine = new StateMachine<string, string>("off");
            machine.Configure("off").Permit("switch on", "on");

            machine.Fire("switch on");

            machine.State.ShouldBe("on");
        }

        [Fact]
        public void Should_Transition_Between_Integer_States_On_Integer_Triggers()
        {
            var machine = new StateMachine<int, int>(1);
            machine.Configure(1).Permit(10, 2);

            machine.Fire(10);

            machine.State.ShouldBe(2);
        }

        [Fact]
        public void Should_Treat_Equal_Records_As_The_Same_State()
        {
            var machine = new StateMachine<Step, string>(new Step("details"));
            machine.Configure(new Step("details")).Permit("next", new Step("payment"));

            var transition = machine.Fire("next");

            transition.Destination.ShouldBe(new Step("payment"));
        }

        [Fact]
        public void Should_Treat_Distinct_Class_Instances_As_Different_States()
        {
            var hall = new Room();
            var kitchen = new Room();
            var machine = new StateMachine<Room, string>(hall);
            machine.Configure(new Room()).Permit("walk", kitchen);

            var fire = () => machine.Fire("walk");

            fire.ShouldThrow<InvalidOperationException>();
        }

        [Fact]
        public void Should_Find_A_Class_State_By_Its_Instance()
        {
            var hall = new Room();
            var kitchen = new Room();
            var machine = new StateMachine<Room, string>(hall);
            machine.Configure(hall).Permit("walk", kitchen);

            machine.Fire("walk");

            machine.State.ShouldBeSameAs(kitchen);
        }
    }

    private const string OverlappingQueryMessage =
        "Triggers cannot be evaluated: another thread is firing a trigger or running a query on this machine. " +
        "The calls must not overlap; serialise them.";

    private const string QueryWhileDecidingMessage =
        "Triggers cannot be evaluated from a guard or a destination function: they decide what a trigger does " +
        "and must not ask about one. Evaluate triggers from an action or a subscriber.";

    // Holds a firing open inside an action, or a query open inside a guard, so that a test can act from another thread at
    // a known point. Once released it holds nothing.
    private sealed class FiringGate : IDisposable
    {
        // The continuation must not run on the firing thread, because the test acts as another thread.
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly ManualResetEventSlim _release = new();

        public void Dispose()
        {
            _release.Dispose();
        }

        public void Hold()
        {
            _reached.TrySetResult();
            _release.Wait(TestContext.Current.CancellationToken);
        }

        public Task<Transition<LightState, LightTrigger>> FireAndRunWhileHeld(StateMachine<LightState, LightTrigger> machine,
            Action whileHeld)
        {
            return RunWhileHeld(() => machine.Fire(LightTrigger.SwitchOn), whileHeld);
        }

        public Task<IReadOnlyList<TriggerEvaluation<LightTrigger>>> EvaluateAndRunWhileHeld(
            StateMachine<LightState, LightTrigger> machine, Action whileHeld)
        {
            return RunWhileHeld(machine.EvaluateTriggers, whileHeld);
        }

        private async Task<TResult> RunWhileHeld<TResult>(Func<TResult> call, Action whileHeld)
        {
            var calling = Task.Run(call, TestContext.Current.CancellationToken);

            // Waiting for either means a call that never reaches the gate fails the test instead of hanging it.
            var reached = await Task.WhenAny(_reached.Task, calling);

            try
            {
                reached.ShouldBeSameAs(_reached.Task);
                whileHeld.Invoke();
            }
            finally
            {
                _release.Set();
            }

            return await calling;
        }
    }

    // Runs the outermost call of a test through either member, so that a rule both follow is stated once.
    private static async Task<Transition<TState, TTrigger>> FireThrough<TState, TTrigger>(FiringMember member,
        StateMachine<TState, TTrigger> machine, TTrigger trigger)
        where TState : notnull
        where TTrigger : notnull
    {
        return member switch
        {
            FiringMember.Fire => machine.Fire(trigger),
            FiringMember.FireAsync => await machine.FireAsync(trigger, TestContext.Current.CancellationToken)
        };
    }

    // Asks through either form, so that a rule both follow is stated once.
    private static async Task<IReadOnlyList<TriggerEvaluation<LightTrigger>>> EvaluateThrough(QueryKind kind,
        StateMachine<LightState, LightTrigger> machine)
    {
        return kind switch
        {
            QueryKind.Synchronous => machine.EvaluateTriggers(),
            QueryKind.Async => await machine.EvaluateTriggersAsync(TestContext.Current.CancellationToken)
        };
    }

    private static async Task<TriggerEvaluation<LightTrigger>> EvaluateThrough(QueryKind kind,
        StateMachine<LightState, LightTrigger> machine, LightTrigger trigger)
    {
        return kind switch
        {
            QueryKind.Synchronous => machine.EvaluateTrigger(trigger),
            QueryKind.Async => await machine.EvaluateTriggerAsync(trigger, TestContext.Current.CancellationToken)
        };
    }

    private static async Task<TriggerEvaluation<LightTrigger>> EvaluateThrough(QueryKind kind,
        StateMachine<LightState, LightTrigger> machine, TriggerWithPayload<LightTrigger, int> trigger, int payload)
    {
        return kind switch
        {
            QueryKind.Synchronous => machine.EvaluateTrigger(trigger, payload),
            QueryKind.Async => await machine.EvaluateTriggerAsync(trigger, payload, TestContext.Current.CancellationToken)
        };
    }

    private static StateMachine<LightState, LightTrigger> CreateSwitchableLight()
    {
        var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
        machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
        machine.Configure(LightState.On).Permit(LightTrigger.SwitchOff, LightState.Off);
        return machine;
    }

    private static StateMachine<LightState, LightTrigger> CreateLightHeldByItsGuard(FiringGate gate)
    {
        var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

        machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () =>
        {
            gate.Hold();
            return true;
        });

        return machine;
    }

    // From Off: Reset re-enters, Flicker is internal, Break is blocked and SwitchOn moves to On.
    private static StateMachine<LightState, LightTrigger> CreateLightWithEveryOutcome()
    {
        var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

        machine.Configure(LightState.Off)
            .PermitReentry(LightTrigger.Reset)
            .InternalTransition(LightTrigger.Flicker)
            .PermitIf(LightTrigger.Break, LightState.Broken, () => false)
            .Permit(LightTrigger.SwitchOn, LightState.On);

        return machine;
    }
}
