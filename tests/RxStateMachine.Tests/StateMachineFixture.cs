using Shouldly;

namespace RxStateMachine.Tests;

public class StateMachineFixture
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

        [Fact]
        public void Should_Throw_When_The_State_Has_No_Configuration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Broken);

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOn' is not handled in state 'Broken': the state has no registration for it. " +
                "Permit it with Configure(Broken).Permit(SwitchOn, destination), or another registration for the trigger.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Is_Not_Registered_In_The_State()
        {
            var machine = CreateSwitchableLight();

            var fire = () => machine.Fire(LightTrigger.SwitchOff);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOff' is not handled in state 'Off': the state has no registration for it. " +
                "Permit it with Configure(Off).Permit(SwitchOff, destination), or another registration for the trigger.");
        }

        [Fact]
        public void Should_Leave_The_State_Unchanged_When_The_Trigger_Is_Unhandled()
        {
            var machine = CreateSwitchableLight();

            Should.Throw<InvalidOperationException>(() => machine.Fire(LightTrigger.SwitchOff));

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Move_To_The_Destination_When_The_Trigger_Is_Permitted()
        {
            var machine = CreateSwitchableLight();

            machine.Fire(LightTrigger.SwitchOn);

            machine.State.ShouldBe(LightState.On);
        }

        [Fact]
        public void Should_Describe_The_Transition_When_The_Trigger_Is_Permitted()
        {
            var machine = CreateSwitchableLight();

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Source.ShouldBe(LightState.Off);
            transition.Destination.ShouldBe(LightState.On);
            transition.Trigger.ShouldBe(LightTrigger.SwitchOn);
            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.Payload.ShouldBeNull();
            transition.FailedGuards.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Move_To_A_State_That_Has_No_Configuration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.Break, LightState.Broken);

            machine.Fire(LightTrigger.Break);

            machine.State.ShouldBe(LightState.Broken);
        }

        [Fact]
        public void Should_Fire_Again_From_The_New_State()
        {
            var machine = CreateSwitchableLight();
            machine.Fire(LightTrigger.SwitchOn);

            var transition = machine.Fire(LightTrigger.SwitchOff);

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

        [Fact]
        public void Should_Return_A_Blocked_Result_When_The_Guard_Fails()
        {
            var hasPower = false;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => hasPower);

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Source.ShouldBe(LightState.Off);
            transition.Destination.ShouldBe(LightState.Off);
            transition.Trigger.ShouldBe(LightTrigger.SwitchOn);
            transition.Kind.ShouldBe(TransitionKind.Blocked);
            transition.Payload.ShouldBeNull();
            transition.FailedGuards.ShouldBe(["() => hasPower"]);
        }

        [Fact]
        public void Should_Leave_The_State_Unchanged_When_The_Trigger_Is_Blocked()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => false);

            machine.Fire(LightTrigger.SwitchOn);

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
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light has power");

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.FailedGuards.ShouldBe(["the light has power"]);
        }

        [Fact]
        public void Should_List_Every_Failed_Guard_In_Evaluation_Order()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light has power")
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => false, "the bulb has failed");

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.FailedGuards.ShouldBe(["the light has power", "the bulb has failed"]);
        }

        [Fact]
        public void Should_Use_The_First_Registration_Whose_Guard_Passes()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light has power")
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => true, "the bulb has failed")
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, "the switch works");

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Destination.ShouldBe(LightState.Broken);
        }

        [Fact]
        public void Should_Leave_The_Failed_Guards_Empty_When_A_Later_Guard_Passes()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => false, "the bulb has failed")
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, "the light has power");

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Kind.ShouldBe(TransitionKind.Transitioned);
            transition.FailedGuards.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Not_Evaluate_Guards_After_The_One_That_Passes()
        {
            var evaluated = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => Evaluate(evaluated, "first", false), "first")
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => Evaluate(evaluated, "second", true), "second")
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => Evaluate(evaluated, "third", true), "third");

            machine.Fire(LightTrigger.SwitchOn);

            evaluated.ShouldBe(["first", "second"]);
        }

        [Fact]
        public void Should_Propagate_A_Guard_Exception_Unchanged()
        {
            var failure = new InvalidOperationException("The power sensor is offline.");
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => throw failure, "the light has power");

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<InvalidOperationException>().ShouldBeSameAs(failure);
        }

        [Fact]
        public void Should_Leave_The_State_Unchanged_When_A_Guard_Throws()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => throw new TimeoutException(), "the light has power");

            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.Off);
        }

        [Fact]
        public void Should_Not_Evaluate_Later_Guards_When_A_Guard_Throws()
        {
            var evaluated = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => Evaluate(evaluated, "first", false), "first")
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => throw new TimeoutException(), "second")
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => Evaluate(evaluated, "third", true), "third");

            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOn));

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
        [Fact]
        public void Should_Use_The_Fallback_When_No_Guard_Passes()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light has power")
                .PermitOtherwise(LightTrigger.SwitchOn, LightState.Broken);

            var transition = machine.Fire(LightTrigger.SwitchOn);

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
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, "the light has power")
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
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, "the light has power");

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

        [Fact]
        public void Should_Not_Use_The_Fallback_When_A_Guard_Throws()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => throw new TimeoutException(), "the light has power")
                .PermitOtherwise(LightTrigger.SwitchOn, LightState.Broken);

            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOn));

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

        [Fact]
        public void Should_Run_Trigger_Specific_Entry_Actions_Only_For_Their_Trigger()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.SwitchOn, LightState.On)
                .Permit(LightTrigger.Break, LightState.Broken);

            machine.Configure(LightState.Broken)
                .OnEntryFrom(LightTrigger.SwitchOn, () => log.Add("entry Broken from SwitchOn"))
                .OnEntryFrom(LightTrigger.Break, () => log.Add("entry Broken from Break"));

            machine.Fire(LightTrigger.Break);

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
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, () => log.Add("switching on"), "the light has power");

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["switching on"]);
        }

        [Fact]
        public void Should_Run_The_Transition_Action_Of_A_Fallback()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, "the light has power")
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
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => false, () => log.Add("breaking"), "the bulb has failed")
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, () => log.Add("switching on"), "the light has power");

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(["switching on"]);
        }

        [Fact]
        public void Should_Pass_The_Transition_In_Progress_To_Every_Action()
        {
            var received = new List<Transition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(received.Add)
                .Permit(LightTrigger.SwitchOn, LightState.On, received.Add);

            machine.Configure(LightState.On)
                .OnEntry(received.Add)
                .OnEntryFrom(LightTrigger.SwitchOn, received.Add);

            var transition = machine.Fire(LightTrigger.SwitchOn);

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
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, received.Add, "the light has power");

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

        [Fact]
        public void Should_Run_The_Actions_In_Order_Around_The_Commit()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add($"exit, state {machine.State}"))
                .Permit(LightTrigger.SwitchOn, LightState.On, () => log.Add($"transition action, state {machine.State}"));

            machine.Configure(LightState.On)
                .OnEntryFrom(LightTrigger.SwitchOn, () => log.Add($"entry from SwitchOn, state {machine.State}"))
                .OnEntry(() => log.Add($"entry, state {machine.State}"));

            machine.Fire(LightTrigger.SwitchOn);

            log.ShouldBe(
            [
                "exit, state Off",
                "transition action, state Off",
                "entry, state On",
                "entry from SwitchOn, state On"
            ]);
        }

        [Fact]
        public void Should_Run_Several_Actions_Of_One_Kind_In_Registration_Order()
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

            machine.Fire(LightTrigger.SwitchOn);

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

        [Fact]
        public void Should_Run_No_Action_When_The_Trigger_Is_Blocked()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit Off"))
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => false, () => log.Add("switching on"), "the light has power");

            machine.Configure(LightState.On).OnEntry(() => log.Add("entry On"));

            var transition = machine.Fire(LightTrigger.SwitchOn);

            transition.Kind.ShouldBe(TransitionKind.Blocked);
            log.ShouldBeEmpty();
        }
    }

    public class ActionFaults : StateMachineFixture
    {
        [Fact]
        public void Should_Propagate_An_Action_Exception_Unchanged()
        {
            var failure = new InvalidOperationException("The relay is stuck.");
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, () => throw failure);

            var fire = () => machine.Fire(LightTrigger.SwitchOn);

            fire.ShouldThrow<InvalidOperationException>().ShouldBeSameAs(failure);
        }

        [Fact]
        public void Should_Stay_In_The_Source_And_Skip_The_Rest_When_An_Exit_Action_Throws()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("first exit"))
                .OnExit(() => throw new TimeoutException())
                .OnExit(() => log.Add("third exit"))
                .Permit(LightTrigger.SwitchOn, LightState.On, () => log.Add("transition action"));

            machine.Configure(LightState.On).OnEntry(() => log.Add("entry"));

            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(["first exit"]);
        }

        [Fact]
        public void Should_Stay_In_The_Source_And_Skip_The_Rest_When_The_Transition_Action_Throws()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => log.Add("exit"))
                .Permit(LightTrigger.SwitchOn, LightState.On, () => throw new TimeoutException());

            machine.Configure(LightState.On).OnEntry(() => log.Add("entry"));

            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.Off);
            log.ShouldBe(["exit"]);
        }

        [Fact]
        public void Should_Keep_The_Destination_And_Skip_The_Rest_When_An_Entry_Action_Throws()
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

            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.On);
            log.ShouldBe(["exit", "transition action"]);
        }

        [Fact]
        public void Should_Keep_The_Destination_When_A_Trigger_Specific_Entry_Action_Throws()
        {
            var log = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            machine.Configure(LightState.On)
                .OnEntry(() => log.Add("entry"))
                .OnEntryFrom(LightTrigger.SwitchOn, () => throw new TimeoutException())
                .OnEntryFrom(LightTrigger.SwitchOn, () => log.Add("second entry from SwitchOn"));

            Should.Throw<TimeoutException>(() => machine.Fire(LightTrigger.SwitchOn));

            machine.State.ShouldBe(LightState.On);
            log.ShouldBe(["entry"]);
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

    private static StateMachine<LightState, LightTrigger> CreateSwitchableLight()
    {
        var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
        machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
        machine.Configure(LightState.On).Permit(LightTrigger.SwitchOff, LightState.Off);
        return machine;
    }
}
