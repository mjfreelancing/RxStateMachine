using RxStateMachine.Definitions;
using Shouldly;

namespace RxStateMachine.Tests.Definitions;

public class StateMachineDefinitionFixture
{
    public class States : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_Hold_Only_The_Initial_State_When_Nothing_Is_Configured()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            var definition = machine.GetDefinition();

            definition.InitialState.ShouldBe(LightState.On);
            definition.States.ShouldHaveSingleItem().State.ShouldBe(LightState.On);
            definition.States[0].Transitions.ShouldBeEmpty();
            definition.Triggers.ShouldBeEmpty();
        }

        [Fact]
        public void Should_List_The_Initial_State_First_Then_Each_State_As_It_Is_First_Named()
        {
            var machine = new StateMachine<string, string>("initial");
            machine.Configure("configured first").Permit("go", "fixed destination");
            machine.Configure("configured last");

            machine.Configure("initial")
                .PermitDynamic("choose", () => "listed first", possibleDestinations: ["listed first", "listed last"]);

            GetStates(machine).ShouldBe(
                ["initial", "configured first", "fixed destination", "configured last", "listed first", "listed last"]);
        }

        [Fact]
        public void Should_List_A_State_Once_When_It_Is_Named_Again()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On).Permit(LightTrigger.Toggle, LightState.On);
            machine.Configure(LightState.On).Permit(LightTrigger.SwitchOff, LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.Break, LightState.Broken);

            GetStates(machine).ShouldBe([LightState.Off, LightState.On, LightState.Broken]);
        }

        [Fact]
        public void Should_List_The_Destination_Of_A_Fallback()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitOtherwise(LightTrigger.Toggle, LightState.Broken);

            GetStates(machine).ShouldBe([LightState.Off, LightState.Broken]);
        }

        [Fact]
        public void Should_Give_A_State_That_Is_Only_A_Destination_No_Transitions()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            GetTransitions(machine, LightState.On).ShouldBeEmpty();
        }

        [Fact]
        public void Should_Not_List_The_Destinations_Of_A_Dynamic_Permit_That_Does_Not_State_Them()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.Toggle, () => LightState.On);

            GetStates(machine).ShouldBe([LightState.Off]);
        }

        [Fact]
        public void Should_Not_List_A_Destination_Whose_Registration_Was_Rejected()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.Toggle, LightState.On);

            Should.Throw<InvalidOperationException>(() => configuration.Permit(LightTrigger.Toggle, LightState.Broken));

            GetStates(machine).ShouldBe([LightState.Off, LightState.On]);
        }

        [Fact]
        public void Should_Keep_The_Initial_State_After_The_Machine_Has_Moved()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            var before = machine.GetDefinition();

            machine.Fire(LightTrigger.SwitchOn);

            machine.GetDefinition().InitialState.ShouldBe(LightState.Off);
            machine.GetDefinition().ShouldBe(before);
        }
    }

    public class Triggers : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_List_Each_Trigger_Once_As_It_Is_First_Named()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.On).OnEntryFrom(LightTrigger.Flicker, () => { });
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .Permit(LightTrigger.SwitchOn, LightState.On)
                .PermitOtherwise(LightTrigger.Toggle, LightState.On)
                .InternalTransition(LightTrigger.Flicker);

            machine.Configure(LightState.On).PermitReentryIf(LightTrigger.Toggle, () => true);

            machine.GetDefinition().Triggers.Select(item => item.Trigger).ShouldBe(
                [LightTrigger.Flicker, LightTrigger.Dim, LightTrigger.SwitchOn, LightTrigger.Toggle]);
        }

        [Fact]
        public void Should_Give_A_Trigger_Its_Payload_Type()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            var triggers = machine.GetDefinition().Triggers;

            triggers[0].PayloadType.ShouldBe(typeof(int));
            triggers[1].PayloadType.ShouldBeNull();
        }

        [Fact]
        public void Should_Give_A_Trigger_The_Payload_Type_Declared_After_It_Was_Registered()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.Dim, LightState.On);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.GetDefinition().Triggers.ShouldHaveSingleItem().PayloadType.ShouldBe(typeof(int));
        }
    }

    public class Transitions : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_Describe_A_Permit()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            var transition = GetTransitions(machine, LightState.Off).ShouldHaveSingleItem();

            transition.Trigger.ShouldBe(LightTrigger.SwitchOn);
            transition.Kind.ShouldBe(TransitionDefinitionKind.Move);
            transition.Destinations.ShouldBe([LightState.On]);
            transition.IsDynamic.ShouldBeFalse();
            transition.Guard.ShouldBeNull();
            transition.Action.ShouldBeNull();
            transition.IsFallback.ShouldBeFalse();
        }

        [Fact]
        public void Should_Describe_A_Guard_By_Its_Description_Or_Its_Source_Text()
        {
            var hasPower = true;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => hasPower, "the light must have power")
                .PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => hasPower);

            GetTransitions(machine, LightState.Off).Select(item => item.Guard?.Description).ShouldBe(
                ["the light must have power", "() => hasPower"]);
        }

        [Fact]
        public void Should_Describe_A_Reentry_As_Leading_To_Its_Own_State()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .PermitReentry(LightTrigger.Reset)
                .PermitReentryIf(LightTrigger.Flicker, () => true, "the light must have power");

            var transitions = GetTransitions(machine, LightState.On);

            transitions.Count.ShouldBe(2);
            transitions.ShouldAllBe(item => item.Kind == TransitionDefinitionKind.Reentry && !item.IsDynamic);
            transitions.ShouldAllBe(item => item.Destinations.Single() == LightState.On);
            transitions[1].Guard.ShouldNotBeNull().Description.ShouldBe("the light must have power");
        }

        [Fact]
        public void Should_Describe_An_Internal_Transition_As_Leading_To_Its_Own_State()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);

            machine.Configure(LightState.On)
                .InternalTransition(LightTrigger.Reset)
                .InternalTransitionIf(LightTrigger.Flicker, () => true, () => { }, "the light must have power");

            var transitions = GetTransitions(machine, LightState.On);

            transitions.Count.ShouldBe(2);
            transitions.ShouldAllBe(item => item.Kind == TransitionDefinitionKind.Internal && !item.IsDynamic);
            transitions.ShouldAllBe(item => item.Destinations.Single() == LightState.On);
            transitions[1].Guard.ShouldNotBeNull().Description.ShouldBe("the light must have power");
        }

        [Fact]
        public void Should_Describe_A_Dynamic_Permit_As_A_Move_With_Its_Possible_Destinations()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamic(LightTrigger.Toggle, () => LightState.On,
                    possibleDestinations: [LightState.Broken, LightState.On, LightState.Broken]);

            var transition = GetTransitions(machine, LightState.Off).ShouldHaveSingleItem();

            transition.Kind.ShouldBe(TransitionDefinitionKind.Move);
            transition.IsDynamic.ShouldBeTrue();
            transition.Destinations.ShouldBe([LightState.Broken, LightState.On]);
        }

        [Fact]
        public void Should_Describe_A_Dynamic_Permit_That_Does_Not_State_Its_Destinations_With_None()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true, "the light must have power");

            var transition = GetTransitions(machine, LightState.Off).ShouldHaveSingleItem();

            transition.Kind.ShouldBe(TransitionDefinitionKind.Move);
            transition.IsDynamic.ShouldBeTrue();
            transition.Destinations.ShouldBeEmpty();
            transition.Guard.ShouldNotBeNull().Description.ShouldBe("the light must have power");
        }

        [Fact]
        public void Should_Describe_Registrations_That_Receive_The_Payload()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            machine.Configure(LightState.Off)
                .PermitIf(dim, LightState.On, level => level > 10, "the level must be above ten")
                .PermitReentryIf(dim, level => level > 5, "the level must be above five")
                .InternalTransitionIf(dim, level => level > 1, _ => { }, "the level must be above one")
                .PermitDynamicIf(dim, _ => LightState.On, level => level > 0, "the level must be above zero", [LightState.On]);

            var transitions = GetTransitions(machine, LightState.Off);

            transitions.ShouldAllBe(item => item.Trigger == LightTrigger.Dim);
            transitions.Select(item => item.Guard?.Description).ShouldBe(
                ["the level must be above ten", "the level must be above five", "the level must be above one",
                    "the level must be above zero"]);
            transitions.Select(item => item.Kind).ShouldBe(
                [TransitionDefinitionKind.Move, TransitionDefinitionKind.Reentry, TransitionDefinitionKind.Internal,
                    TransitionDefinitionKind.Move]);
            transitions.Select(item => item.IsDynamic).ShouldBe([false, false, false, true]);
        }

        [Fact]
        public void Should_Group_Transitions_By_Trigger_In_The_Order_Each_Was_First_Registered()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Toggle, LightState.On, () => true, "first")
                .Permit(LightTrigger.Break, LightState.Broken)
                .PermitIf(LightTrigger.Toggle, LightState.Broken, () => true, "second");

            GetTransitions(machine, LightState.Off).Select(item => (item.Trigger, item.Guard?.Description)).ShouldBe(
                [(LightTrigger.Toggle, "first"), (LightTrigger.Toggle, "second"), (LightTrigger.Break, null)]);
        }

        [Fact]
        public void Should_List_The_Fallback_Last_When_It_Was_Registered_First()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitOtherwise(LightTrigger.Toggle, LightState.Broken)
                .PermitIf(LightTrigger.Toggle, LightState.On, () => true, "the light must have power");

            var transitions = GetTransitions(machine, LightState.Off);

            transitions.Select(item => item.IsFallback).ShouldBe([false, true]);
            transitions[1].Kind.ShouldBe(TransitionDefinitionKind.Move);
            transitions[1].Destinations.ShouldBe([LightState.Broken]);
            transitions[1].Guard.ShouldBeNull();
        }
    }

    public class Actions : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_Describe_The_Action_Of_Each_Transition()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitOtherwise(LightTrigger.Toggle, LightState.Broken, () => { }, actionDescription: "report the fault")
                .PermitIf(LightTrigger.Toggle, LightState.On, () => true, () => { }, actionDescription: "start the meter")
                .InternalTransition(LightTrigger.Flicker, () => { }, actionDescription: "count the flicker");

            var actions = GetTransitions(machine, LightState.Off).Select(item => item.Action.ShouldNotBeNull()).ToList();

            actions.Select(item => item.Description).ShouldBe(["start the meter", "report the fault", "count the flicker"]);
            actions.ShouldAllBe(item => item.Triggers.Count == 0);
        }

        [Fact]
        public void Should_List_Entry_Actions_In_Registration_Order_With_The_Trigger_Each_Is_Limited_To()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnEntryFrom(LightTrigger.Reset, () => { }, actionDescription: "first")
                .OnEntry(() => { }, actionDescription: "second")
                .OnEntryFrom(LightTrigger.SwitchOff, () => { }, actionDescription: "third")
                .OnEntryFrom(LightTrigger.Reset, () => { }, actionDescription: "fourth")
                .OnEntry(() => { }, actionDescription: "fifth");

            var entryActions = machine.GetDefinition().States[0].EntryActions;

            entryActions.Select(item => item.Description).ShouldBe(["first", "second", "third", "fourth", "fifth"]);
            entryActions[0].Triggers.ShouldBe([LightTrigger.Reset]);
            entryActions[1].Triggers.ShouldBeEmpty();
            entryActions[2].Triggers.ShouldBe([LightTrigger.SwitchOff]);
            entryActions[3].Triggers.ShouldBe([LightTrigger.Reset]);
            entryActions[4].Triggers.ShouldBeEmpty();
        }

        [Fact]
        public void Should_List_Exit_Actions_In_Registration_Order()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnExit(() => { }, actionDescription: "first")
                .OnExit(_ => { }, actionDescription: "second");

            var state = machine.GetDefinition().States[0];

            state.ExitActions.Select(item => item.Description).ShouldBe(["first", "second"]);
            state.ExitActions.ShouldAllBe(item => item.Triggers.Count == 0);
            state.EntryActions.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Leave_An_Earlier_Definition_As_It_Was_When_Actions_Are_Added()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).OnEntry(() => { }).OnExit(() => { });
            var earlier = machine.GetDefinition();

            machine.Configure(LightState.Off).OnEntry(() => { }).OnExit(() => { });

            earlier.States[0].EntryActions.Count.ShouldBe(1);
            earlier.States[0].ExitActions.Count.ShouldBe(1);
        }

        [Fact]
        public void Should_Compare_Definitions_By_Their_Actions()
        {
            var first = DescribeLight("start the meter");

            first.ShouldBe(DescribeLight("start the meter"));
            first.ShouldNotBe(DescribeLight("stop the meter"));

            static StateMachineDefinition<LightState, LightTrigger> DescribeLight(string actionDescription)
            {
                var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
                machine.Configure(LightState.Off).OnExit(() => { }, actionDescription);
                return machine.GetDefinition();
            }
        }
    }

    public class AsyncParts : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_Say_Whether_The_Guard_And_The_Action_Of_Each_Transition_Are_Async()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Toggle, LightState.On, () => true, () => { })
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true), () => { })
                .PermitIfAsync(LightTrigger.Toggle, LightState.On, () => true, _ => Task.CompletedTask)
                .InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true), _ => Task.CompletedTask)
                .PermitOtherwiseAsync(LightTrigger.Toggle, LightState.Broken, _ => Task.CompletedTask);

            var transitions = GetTransitions(machine, LightState.Off);

            transitions.Select(item => item.Guard?.IsAsync).ShouldBe([false, true, false, true, null]);
            transitions.Select(item => item.Action?.IsAsync).ShouldBe([false, false, true, true, true]);
        }

        [Fact]
        public void Should_Say_Whether_Each_Entry_And_Exit_Action_Is_Async()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnEntry(() => { })
                .OnEntryAsync(_ => Task.CompletedTask)
                .OnEntryFrom(LightTrigger.Reset, () => { })
                .OnEntryFromAsync(LightTrigger.Reset, _ => Task.CompletedTask)
                .OnExit(() => { })
                .OnExitAsync(_ => Task.CompletedTask);

            var state = machine.GetDefinition().States[0];

            state.EntryActions.Select(item => item.IsAsync).ShouldBe([false, true, false, true]);
            state.EntryActions[3].Triggers.ShouldBe([LightTrigger.Reset]);
            state.ExitActions.Select(item => item.IsAsync).ShouldBe([false, true]);
        }

        [Fact]
        public void Should_Compare_Definitions_By_What_Is_Async()
        {
            var synchronous = new StateMachine<LightState, LightTrigger>(LightState.Off);
            synchronous.Configure(LightState.Off).OnExit(() => { }, "save");
            var waiting = new StateMachine<LightState, LightTrigger>(LightState.Off);
            waiting.Configure(LightState.Off).OnExitAsync(_ => Task.CompletedTask, "save");

            waiting.GetDefinition().ShouldNotBe(synchronous.GetDefinition());
        }
    }

    public class GetDefinition : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_Run_No_Guard_Action_Or_Function()
        {
            var calls = new List<string>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .OnEntry(() => calls.Add("entry"))
                .OnExit(() => calls.Add("exit"))
                .PermitIf(LightTrigger.SwitchOn, LightState.On, () => Record(calls, "guard"), () => calls.Add("action"))
                .PermitDynamicIf(LightTrigger.Toggle, () => Record(calls, "function") ? LightState.On : LightState.Broken, () => true);

            GetTransitions(machine, LightState.Off).Count.ShouldBe(2);
            calls.ShouldBeEmpty();
        }

        [Fact]
        public void Should_Leave_Configuration_Open_And_An_Earlier_Definition_As_It_Was()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitIf(LightTrigger.Toggle, LightState.On, () => true);
            var earlier = machine.GetDefinition();

            machine.Configure(LightState.Off).PermitOtherwise(LightTrigger.Toggle, LightState.Broken);
            machine.Configure(LightState.On).Permit(LightTrigger.SwitchOff, LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);

            earlier.States.Select(item => item.State).ShouldBe([LightState.Off, LightState.On]);
            earlier.States[0].Transitions.Count.ShouldBe(1);
            earlier.States[1].Transitions.ShouldBeEmpty();
            earlier.Triggers.Count.ShouldBe(1);
            machine.GetDefinition().States.Count.ShouldBe(3);
        }

        [Fact]
        public void Should_Return_Equal_Definitions_When_Nothing_Is_Configured_Between()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitIf(LightTrigger.Toggle, LightState.On, () => true)
                .PermitDynamic(LightTrigger.Reset, () => LightState.On, possibleDestinations: [LightState.On]);

            var first = machine.GetDefinition();
            var second = machine.GetDefinition();

            first.ShouldBe(second);
            first.GetHashCode().ShouldBe(second.GetHashCode());
        }

        [Fact]
        public void Should_Return_Lists_That_Cannot_Be_Changed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Configure(LightState.Off).PermitDynamic(LightTrigger.Toggle, () => LightState.On, possibleDestinations: [LightState.On]);

            var definition = machine.GetDefinition();
            var destinations = definition.States[0].Transitions[0].Destinations.ShouldBeAssignableTo<ICollection<LightState>>();

            Should.Throw<NotSupportedException>(() => destinations.ShouldNotBeNull().Add(LightState.Broken));
            definition.States.ShouldBeAssignableTo<ICollection<StateDefinition<LightState, LightTrigger>>>().ShouldNotBeNull().IsReadOnly
                .ShouldBeTrue();
        }

        [Fact]
        public void Should_Answer_From_A_Guard_A_Function_And_An_Action()
        {
            var received = new List<StateMachineDefinition<LightState, LightTrigger>>();
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off)
                .PermitDynamicIf(LightTrigger.Toggle, () => RecordDefinition() ? LightState.On : LightState.Broken, () => RecordDefinition(),
                    () => RecordDefinition());

            var expected = machine.GetDefinition();

            machine.Fire(LightTrigger.Toggle);

            received.ShouldBe([expected, expected, expected]);

            bool RecordDefinition()
            {
                received.Add(machine.GetDefinition());
                return true;
            }
        }

        [Fact]
        public void Should_Answer_On_Another_Thread_While_A_Trigger_Is_Being_Processed()
        {
            StateMachineDefinition<LightState, LightTrigger>? received = null;
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);

            machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On, () =>
            {
                var asking = new Thread(() => received = machine.GetDefinition());
                asking.Start();
                asking.Join();
            });

            machine.Fire(LightTrigger.SwitchOn);

            received.ShouldBe(machine.GetDefinition());
        }

        [Fact]
        public void Should_Throw_After_Disposal()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.Dispose();

            Action ask = () => machine.GetDefinition();

            ask.ShouldThrow<ObjectDisposedException>();
        }

        private static bool Record(List<string> calls, string call)
        {
            calls.Add(call);
            return true;
        }
    }

    public class StateMachineDefinitionEquality : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_Be_Equal_When_The_Content_Is_Equal()
        {
            var first = CreateDefinition(LightState.Off, [LightState.Off, LightState.On], [LightTrigger.SwitchOn, LightTrigger.Break]);
            var second = CreateDefinition(LightState.Off, [LightState.Off, LightState.On], [LightTrigger.SwitchOn, LightTrigger.Break]);

            (first == second).ShouldBeTrue();
            first.GetHashCode().ShouldBe(second.GetHashCode());
        }

        [Fact]
        public void Should_Not_Be_Equal_When_The_Initial_State_Differs()
        {
            var first = CreateDefinition(LightState.Off, [LightState.Off, LightState.On], []);
            var second = CreateDefinition(LightState.On, [LightState.Off, LightState.On], []);

            first.Equals(second).ShouldBeFalse();
        }

        [Theory]
        [InlineData(LightState.Off)]
        [InlineData(LightState.On, LightState.Off)]
        [InlineData(LightState.Off, LightState.Broken)]
        [InlineData(LightState.Off, LightState.On, LightState.Broken)]
        public void Should_Not_Be_Equal_When_The_States_Differ(params LightState[] states)
        {
            var first = CreateDefinition(LightState.Off, [LightState.Off, LightState.On], []);
            var second = CreateDefinition(LightState.Off, states, []);

            first.Equals(second).ShouldBeFalse();
        }

        [Theory]
        [InlineData(LightTrigger.SwitchOn)]
        [InlineData(LightTrigger.Break, LightTrigger.SwitchOn)]
        [InlineData(LightTrigger.SwitchOn, LightTrigger.Reset)]
        [InlineData(LightTrigger.SwitchOn, LightTrigger.Break, LightTrigger.Reset)]
        public void Should_Not_Be_Equal_When_The_Triggers_Differ(params LightTrigger[] triggers)
        {
            var first = CreateDefinition(LightState.Off, [LightState.Off], [LightTrigger.SwitchOn, LightTrigger.Break]);
            var second = CreateDefinition(LightState.Off, [LightState.Off], triggers);

            first.Equals(second).ShouldBeFalse();
        }

        [Fact]
        public void Should_Not_Be_Equal_To_Null()
        {
            CreateDefinition(LightState.Off, [LightState.Off], []).Equals(null).ShouldBeFalse();
        }

        private static StateMachineDefinition<LightState, LightTrigger> CreateDefinition(LightState initialState,
            IEnumerable<LightState> states, IEnumerable<LightTrigger> triggers)
        {
            return new StateMachineDefinition<LightState, LightTrigger>(initialState,
                [.. states.Select(state => new StateDefinition<LightState, LightTrigger>(state, [], [], []))],
                [.. triggers.Select(trigger => new TriggerDefinition<LightTrigger>(trigger, null))]);
        }
    }

    public class StateDefinitionEquality : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_Be_Equal_When_The_Content_Is_Equal()
        {
            var first = CreateState(LightState.Off, LightTrigger.SwitchOn, LightTrigger.Break);
            var second = CreateState(LightState.Off, LightTrigger.SwitchOn, LightTrigger.Break);

            (first == second).ShouldBeTrue();
            first.GetHashCode().ShouldBe(second.GetHashCode());
        }

        [Fact]
        public void Should_Not_Be_Equal_When_The_State_Differs()
        {
            CreateState(LightState.Off).Equals(CreateState(LightState.On)).ShouldBeFalse();
        }

        [Theory]
        [InlineData(LightTrigger.SwitchOn)]
        [InlineData(LightTrigger.Break, LightTrigger.SwitchOn)]
        [InlineData(LightTrigger.SwitchOn, LightTrigger.Reset)]
        [InlineData(LightTrigger.SwitchOn, LightTrigger.Break, LightTrigger.Reset)]
        public void Should_Not_Be_Equal_When_The_Transitions_Differ(params LightTrigger[] triggers)
        {
            var first = CreateState(LightState.Off, LightTrigger.SwitchOn, LightTrigger.Break);
            var second = CreateState(LightState.Off, triggers);

            first.Equals(second).ShouldBeFalse();
        }

        [Theory]
        [InlineData("first")]
        [InlineData("second", "first")]
        [InlineData("first", "third")]
        [InlineData("first", "second", "third")]
        public void Should_Not_Be_Equal_When_The_Entry_Actions_Differ(params string[] descriptions)
        {
            var first = new StateDefinition<LightState, LightTrigger>(LightState.Off, [], CreateActions("first", "second"), []);
            var second = new StateDefinition<LightState, LightTrigger>(LightState.Off, [], CreateActions(descriptions), []);

            first.Equals(second).ShouldBeFalse();
        }

        [Theory]
        [InlineData("first")]
        [InlineData("second", "first")]
        [InlineData("first", "third")]
        [InlineData("first", "second", "third")]
        public void Should_Not_Be_Equal_When_The_Exit_Actions_Differ(params string[] descriptions)
        {
            var first = new StateDefinition<LightState, LightTrigger>(LightState.Off, [], [], CreateActions("first", "second"));
            var second = new StateDefinition<LightState, LightTrigger>(LightState.Off, [], [], CreateActions(descriptions));

            first.Equals(second).ShouldBeFalse();
        }

        [Fact]
        public void Should_Be_Equal_When_The_Actions_Are_Equal()
        {
            var first = new StateDefinition<LightState, LightTrigger>(LightState.Off, [], CreateActions("in"), CreateActions("out"));
            var second = new StateDefinition<LightState, LightTrigger>(LightState.Off, [], CreateActions("in"), CreateActions("out"));

            first.Equals(second).ShouldBeTrue();
            first.GetHashCode().ShouldBe(second.GetHashCode());
        }

        [Fact]
        public void Should_Not_Be_Equal_To_Null()
        {
            CreateState(LightState.Off).Equals(null).ShouldBeFalse();
        }

        private static StateDefinition<LightState, LightTrigger> CreateState(LightState state, params LightTrigger[] triggers)
        {
            return new StateDefinition<LightState, LightTrigger>(state, [.. triggers.Select(trigger => CreateTransition(trigger))], [], []);
        }

        private static IReadOnlyList<ActionDefinition<LightTrigger>> CreateActions(params string[] descriptions)
        {
            return [.. descriptions.Select(description => new ActionDefinition<LightTrigger>(description, false, []))];
        }
    }

    public class TransitionDefinitionEquality : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_Be_Equal_When_The_Content_Is_Equal()
        {
            var first = CreateTransition(guard: new GuardDefinition("power", false));
            var second = CreateTransition(guard: new GuardDefinition("power", false));

            (first == second).ShouldBeTrue();
            first.GetHashCode().ShouldBe(second.GetHashCode());
        }

        [Fact]
        public void Should_Not_Be_Equal_When_The_Trigger_Differs()
        {
            CreateTransition(LightTrigger.SwitchOn).Equals(CreateTransition(LightTrigger.Break)).ShouldBeFalse();
        }

        [Fact]
        public void Should_Not_Be_Equal_When_The_Kind_Differs()
        {
            CreateTransition().Equals(CreateTransition(kind: TransitionDefinitionKind.Internal)).ShouldBeFalse();
        }

        [Theory]
        [InlineData(LightState.On)]
        [InlineData(LightState.Broken, LightState.On)]
        [InlineData(LightState.On, LightState.Off)]
        [InlineData(LightState.On, LightState.Broken, LightState.Off)]
        public void Should_Not_Be_Equal_When_The_Destinations_Differ(params LightState[] destinations)
        {
            var first = CreateTransition(destinations: [LightState.On, LightState.Broken]);
            var second = CreateTransition(destinations: destinations);

            first.Equals(second).ShouldBeFalse();
        }

        [Fact]
        public void Should_Not_Be_Equal_When_Only_One_Is_Dynamic()
        {
            CreateTransition().Equals(CreateTransition(isDynamic: true)).ShouldBeFalse();
        }

        [Fact]
        public void Should_Not_Be_Equal_When_The_Guard_Differs()
        {
            var guarded = CreateTransition(guard: new GuardDefinition("power", false));

            guarded.Equals(CreateTransition(guard: new GuardDefinition("bulb", false))).ShouldBeFalse();
            guarded.Equals(CreateTransition()).ShouldBeFalse();
        }

        [Fact]
        public void Should_Not_Be_Equal_When_The_Action_Differs()
        {
            var acting = CreateTransition(action: new ActionDefinition<LightTrigger>("start", false, []));

            acting.Equals(CreateTransition(action: new ActionDefinition<LightTrigger>("start", false, []))).ShouldBeTrue();
            acting.Equals(CreateTransition(action: new ActionDefinition<LightTrigger>("stop", false, []))).ShouldBeFalse();
            acting.Equals(CreateTransition()).ShouldBeFalse();
        }

        [Fact]
        public void Should_Not_Be_Equal_When_Only_One_Is_The_Fallback()
        {
            CreateTransition().Equals(CreateTransition(isFallback: true)).ShouldBeFalse();
        }

        [Fact]
        public void Should_Not_Be_Equal_To_Null()
        {
            CreateTransition().Equals(null).ShouldBeFalse();
        }
    }

    public class TriggerDefinitionEquality : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_Compare_The_Trigger_And_The_Payload_Type()
        {
            var trigger = new TriggerDefinition<LightTrigger>(LightTrigger.Dim, typeof(int));
            var same = new TriggerDefinition<LightTrigger>(LightTrigger.Dim, typeof(int));

            trigger.ShouldBe(same);
            trigger.GetHashCode().ShouldBe(same.GetHashCode());
            trigger.ShouldNotBe(new TriggerDefinition<LightTrigger>(LightTrigger.Reset, typeof(int)));
            trigger.ShouldNotBe(new TriggerDefinition<LightTrigger>(LightTrigger.Dim, typeof(long)));
            trigger.ShouldNotBe(new TriggerDefinition<LightTrigger>(LightTrigger.Dim, null));
        }
    }

    public class GuardDefinitionEquality : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_Compare_The_Description_And_Whether_It_Is_Async()
        {
            var guard = new GuardDefinition("power", false);
            var same = new GuardDefinition("power", false);

            guard.ShouldBe(same);
            guard.GetHashCode().ShouldBe(same.GetHashCode());
            guard.GetHashCode().ShouldNotBe(new GuardDefinition("power", true).GetHashCode());
            guard.ShouldNotBe(new GuardDefinition("bulb", false));
            guard.ShouldNotBe(new GuardDefinition("power", true));
        }
    }

    public class ActionDefinitionEquality : StateMachineDefinitionFixture
    {
        [Fact]
        public void Should_Compare_The_Description_The_Triggers_And_Whether_It_Is_Async()
        {
            var action = new ActionDefinition<LightTrigger>("start", false, [LightTrigger.Reset, LightTrigger.Toggle]);
            var same = new ActionDefinition<LightTrigger>("start", false, [LightTrigger.Reset, LightTrigger.Toggle]);

            action.ShouldBe(same);
            action.GetHashCode().ShouldBe(same.GetHashCode());
            action.GetHashCode().ShouldNotBe(
                new ActionDefinition<LightTrigger>("start", true, [LightTrigger.Reset, LightTrigger.Toggle]).GetHashCode());
            action.ShouldNotBe(new ActionDefinition<LightTrigger>("stop", false, [LightTrigger.Reset, LightTrigger.Toggle]));
            action.ShouldNotBe(new ActionDefinition<LightTrigger>("start", false, [LightTrigger.Toggle, LightTrigger.Reset]));
            action.ShouldNotBe(new ActionDefinition<LightTrigger>("start", false, [LightTrigger.Reset]));
            action.ShouldNotBe(new ActionDefinition<LightTrigger>("start", false, []));
            action.ShouldNotBe(new ActionDefinition<LightTrigger>("start", true, [LightTrigger.Reset, LightTrigger.Toggle]));
            action.Equals(null).ShouldBeFalse();
        }
    }

    private static IEnumerable<TState> GetStates<TState, TTrigger>(StateMachine<TState, TTrigger> machine)
        where TState : notnull
        where TTrigger : notnull
    {
        return machine.GetDefinition().States.Select(item => item.State);
    }

    private static IReadOnlyList<TransitionDefinition<LightState, LightTrigger>> GetTransitions(
        StateMachine<LightState, LightTrigger> machine, LightState state)
    {
        return machine.GetDefinition().States.Single(item => item.State == state).Transitions;
    }

    private static TransitionDefinition<LightState, LightTrigger> CreateTransition(LightTrigger trigger = LightTrigger.SwitchOn,
        TransitionDefinitionKind kind = TransitionDefinitionKind.Move, LightState[]? destinations = null, bool isDynamic = false,
        GuardDefinition? guard = null, ActionDefinition<LightTrigger>? action = null, bool isFallback = false)
    {
        return new TransitionDefinition<LightState, LightTrigger>(trigger, kind, destinations ?? [LightState.On], isDynamic, guard,
            action, isFallback);
    }
}
