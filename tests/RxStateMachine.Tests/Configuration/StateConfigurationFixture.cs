using RxStateMachine.Configuration;
using RxStateMachine.Definitions;
using RxStateMachine.Transitions;
using RxStateMachine.Triggers;
using Shouldly;

namespace RxStateMachine.Tests.Configuration;

public partial class StateConfigurationFixture
{
    public class Permit : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.Permit(null, "on");
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Destination_Is_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.Permit("switch on", null);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("destinationState");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.Permit(LightTrigger.SwitchOn, LightState.On, default(Action));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Receiving_The_Transition_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.Permit(LightTrigger.SwitchOn, LightState.On,
                default(Action<Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var permit = () => configuration.Permit(LightTrigger.Break, LightState.Broken);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Close_Configuration_Even_When_The_First_Trigger_Is_Unhandled()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off);

            Should.Throw<InvalidOperationException>(() => machine.Fire(LightTrigger.SwitchOn));

            var permit = () => configuration.Permit(LightTrigger.SwitchOn, LightState.On);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Throw_When_The_Destination_Is_The_Source()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            var permit = () => configuration.Permit(LightTrigger.SwitchOn, LightState.On);

            var exception = permit.ShouldThrow<ArgumentException>();
            exception.ParamName.ShouldBe("destinationState");

            exception.Message.ShouldBe(
                "State 'On' cannot permit trigger 'SwitchOn' to itself. " +
                "To leave and re-enter the state, use Configure(On).PermitReentry(SwitchOn). (Parameter 'destinationState')");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Is_Already_Permitted()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            var permit = () => configuration.Permit(LightTrigger.SwitchOn, LightState.Broken);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOn' already has a registration in state 'Off', so it cannot have an unguarded one as well. " +
                "Give each registration a guard, and use PermitOtherwise for the one that applies when no guard passes.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Has_A_Guarded_Registration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).PermitIf(LightTrigger.SwitchOn, LightState.On, () => true);

            var permit = () => configuration.Permit(LightTrigger.SwitchOn, LightState.Broken);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOn' already has a registration in state 'Off', so it cannot have an unguarded one as well. " +
                "Give each registration a guard, and use PermitOtherwise for the one that applies when no guard passes.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Has_A_Fallback()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).PermitOtherwise(LightTrigger.SwitchOn, LightState.On);

            var permit = () => configuration.Permit(LightTrigger.SwitchOn, LightState.Broken);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOn' already has a registration in state 'Off', so it cannot have an unguarded one as well. " +
                "Give each registration a guard, and use PermitOtherwise for the one that applies when no guard passes.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var returned = configuration.Permit(LightTrigger.SwitchOn, LightState.On);

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class PermitIf : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitIf(null, "on", () => true);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Destination_Is_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitIf("switch on", null, () => true);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("destinationState");
        }

        [Fact]
        public void Should_Throw_When_Guard_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitIf(LightTrigger.SwitchOn, LightState.On, null);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guard");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, default(Action));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Receiving_The_Transition_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitIf(LightTrigger.SwitchOn, LightState.On, () => true,
                default(Action<Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Guard_Description_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var permit = () => configuration.PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, null);

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guardDescription");
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Should_Throw_When_Guard_Description_Is_Empty_Or_White_Space(string guardDescription)
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var permit = () => configuration.PermitIf(LightTrigger.SwitchOn, LightState.On, () => true, guardDescription);

            permit.ShouldThrow<ArgumentException>().ParamName.ShouldBe("guardDescription");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var permit = () => configuration.PermitIf(LightTrigger.Break, LightState.Broken, () => true);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Throw_When_The_Destination_Is_The_Source()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            var permit = () => configuration.PermitIf(LightTrigger.SwitchOn, LightState.On, () => true);

            var exception = permit.ShouldThrow<ArgumentException>();
            exception.ParamName.ShouldBe("destinationState");

            exception.Message.ShouldBe(
                "State 'On' cannot permit trigger 'SwitchOn' to itself. " +
                "To leave and re-enter the state, use Configure(On).PermitReentry(SwitchOn). (Parameter 'destinationState')");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Has_An_Unguarded_Registration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            var permit = () => configuration.PermitIf(LightTrigger.SwitchOn, LightState.Broken, () => true);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOn' has an unguarded registration in state 'Off', so it cannot have a guarded one as well. " +
                "Give that registration a guard, or make it the fallback with PermitOtherwise.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var returned = configuration.PermitIf(LightTrigger.SwitchOn, LightState.On, () => true);

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class PermitOtherwise : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitOtherwise(null, "on");
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Destination_Is_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitOtherwise("switch on", null);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("destinationState");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitOtherwise(LightTrigger.SwitchOn, LightState.On, default(Action));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Receiving_The_Transition_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitOtherwise(LightTrigger.SwitchOn, LightState.On,
                default(Action<Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var permit = () => configuration.PermitOtherwise(LightTrigger.Break, LightState.Broken);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Throw_When_The_Destination_Is_The_Source()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            var permit = () => configuration.PermitOtherwise(LightTrigger.SwitchOn, LightState.On);

            var exception = permit.ShouldThrow<ArgumentException>();
            exception.ParamName.ShouldBe("destinationState");

            exception.Message.ShouldBe(
                "State 'On' cannot permit trigger 'SwitchOn' to itself. " +
                "To leave and re-enter the state, use Configure(On).PermitReentry(SwitchOn). (Parameter 'destinationState')");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Already_Has_A_Fallback()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).PermitOtherwise(LightTrigger.SwitchOn, LightState.On);

            var permit = () => configuration.PermitOtherwise(LightTrigger.SwitchOn, LightState.Broken);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOn' already has a fallback in state 'Off'. Remove one of them.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Has_An_Unguarded_Registration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);

            var permit = () => configuration.PermitOtherwise(LightTrigger.SwitchOn, LightState.Broken);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'SwitchOn' has an unguarded registration in state 'Off', so it cannot have a fallback as well. " +
                "Give that registration a guard, or remove the fallback.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var returned = configuration.PermitOtherwise(LightTrigger.SwitchOn, LightState.On);

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class OnEntry : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Entry_Action_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.On);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var onEntry = () => configuration.OnEntry(default(Action));
#pragma warning restore CS8625

            onEntry.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("entryAction");
        }

        [Fact]
        public void Should_Throw_When_Entry_Action_Receiving_The_Transition_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.On);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var onEntry = () => configuration.OnEntry(default(Action<Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            onEntry.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("entryAction");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var onEntry = () => configuration.OnEntry(() => { });

            onEntry.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.On);

            var returned = configuration.OnEntry(() => { });

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class OnEntryFrom : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("on");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var onEntryFrom = () => configuration.OnEntryFrom(null, () => { });
#pragma warning restore CS8625

            onEntryFrom.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Entry_Action_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.On);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var onEntryFrom = () => configuration.OnEntryFrom(LightTrigger.SwitchOn, default(Action));
#pragma warning restore CS8625

            onEntryFrom.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("entryAction");
        }

        [Fact]
        public void Should_Throw_When_Entry_Action_Receiving_The_Transition_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.On);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var onEntryFrom = () => configuration.OnEntryFrom(LightTrigger.SwitchOn, default(Action<Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            onEntryFrom.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("entryAction");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var onEntryFrom = () => configuration.OnEntryFrom(LightTrigger.SwitchOff, () => { });

            onEntryFrom.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.On);

            var returned = configuration.OnEntryFrom(LightTrigger.SwitchOn, () => { });

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class OnExit : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Exit_Action_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var onExit = () => configuration.OnExit(default(Action));
#pragma warning restore CS8625

            onExit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("exitAction");
        }

        [Fact]
        public void Should_Throw_When_Exit_Action_Receiving_The_Transition_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var onExit = () => configuration.OnExit(default(Action<Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            onExit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("exitAction");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var onExit = () => configuration.OnExit(() => { });

            onExit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var returned = configuration.OnExit(() => { });

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class PermitReentry : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitReentry(null);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var permit = () => configuration.PermitReentry(LightTrigger.Reset);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Already_Has_A_Registration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            var configuration = machine.Configure(LightState.On).PermitIf(LightTrigger.Reset, LightState.Off, () => true);

            var permit = () => configuration.PermitReentry(LightTrigger.Reset);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Reset' already has a registration in state 'On', so it cannot have an unguarded one as well. " +
                "Give each registration a guard, and use PermitOtherwise for the one that applies when no guard passes.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            var returned = configuration.PermitReentry(LightTrigger.Reset);

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class PermitReentryIf : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitReentryIf(null, () => true);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Guard_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitReentryIf(LightTrigger.Reset, null);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guard");
        }

        [Fact]
        public void Should_Throw_When_Guard_Description_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            var permit = () => configuration.PermitReentryIf(LightTrigger.Reset, () => true, null);

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guardDescription");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var permit = () => configuration.PermitReentryIf(LightTrigger.Reset, () => true);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Has_An_Unguarded_Registration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            var configuration = machine.Configure(LightState.On).Permit(LightTrigger.Reset, LightState.Off);

            var permit = () => configuration.PermitReentryIf(LightTrigger.Reset, () => true);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Reset' has an unguarded registration in state 'On', so it cannot have a guarded one as well. " +
                "Give that registration a guard, or make it the fallback with PermitOtherwise.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            var returned = configuration.PermitReentryIf(LightTrigger.Reset, () => true);

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class InternalTransition : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var configuration = new StateMachine<string, string>("on").Configure("on");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.InternalTransition(null);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Internal_Action_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.InternalTransition(LightTrigger.Flicker, default(Action));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("internalAction");
        }

        [Fact]
        public void Should_Throw_When_Internal_Action_Receiving_The_Transition_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.InternalTransition(LightTrigger.Flicker,
                default(Action<Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("internalAction");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var permit = () => configuration.InternalTransition(LightTrigger.Flicker);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Already_Has_A_Registration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            var configuration = machine.Configure(LightState.On).Permit(LightTrigger.Flicker, LightState.Broken);

            var permit = () => configuration.InternalTransition(LightTrigger.Flicker, () => { });

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Flicker' already has a registration in state 'On', so it cannot have an unguarded one as well. " +
                "Give each registration a guard, and use PermitOtherwise for the one that applies when no guard passes.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            var returned = configuration.InternalTransition(LightTrigger.Flicker, _ => { });

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class InternalTransitionIf : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var configuration = new StateMachine<string, string>("on").Configure("on");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.InternalTransitionIf(null, () => true);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Guard_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.InternalTransitionIf(LightTrigger.Flicker, null);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guard");
        }

        [Fact]
        public void Should_Throw_When_Internal_Action_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.InternalTransitionIf(LightTrigger.Flicker, () => true, default(Action));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("internalAction");
        }

        [Fact]
        public void Should_Throw_When_Internal_Action_Receiving_The_Transition_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.InternalTransitionIf(LightTrigger.Flicker, () => true,
                default(Action<Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("internalAction");
        }

        [Fact]
        public void Should_Throw_When_Guard_Description_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            var permit = () => configuration.InternalTransitionIf(LightTrigger.Flicker, () => true, null);

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guardDescription");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var permit = () => configuration.InternalTransitionIf(LightTrigger.Flicker, () => true);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Has_An_Unguarded_Registration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.On);
            var configuration = machine.Configure(LightState.On).InternalTransition(LightTrigger.Flicker);

            var permit = () => configuration.InternalTransitionIf(LightTrigger.Flicker, () => true);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Flicker' has an unguarded registration in state 'On', so it cannot have a guarded one as well. " +
                "Give that registration a guard, or make it the fallback with PermitOtherwise.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.On).Configure(LightState.On);

            var returned = configuration.InternalTransitionIf(LightTrigger.Flicker, () => true, () => { });

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class PermitDynamic : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamic(null, () => "on");
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Destination_Selector_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamic(LightTrigger.Toggle, null);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("destinationSelector");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On, default(Action));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Receiving_The_Transition_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On,
                default(Action<Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var permit = () => configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Already_Has_A_Registration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).PermitOtherwise(LightTrigger.Toggle, LightState.Broken);

            var permit = () => configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Toggle' already has a registration in state 'Off', so it cannot have an unguarded one as well. " +
                "Give each registration a guard, and use PermitOtherwise for the one that applies when no guard passes.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var returned = configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On);

            returned.ShouldBeSameAs(configuration);
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var permit = () => configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On, possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Toggle' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamic("flip", () => "on", possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'flip' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty_With_A_Transition_Action()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var permit = () => configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On, () => { }, possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Toggle' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null_With_A_Transition_Action()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamic("flip", () => "on", () => { }, possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'flip' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty_With_A_Transition_Action_Receiving_The_Transition()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var permit = () => configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On, _ => { }, possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Toggle' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null_With_A_Transition_Action_Receiving_The_Transition()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamic("flip", () => "on", _ => { }, possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'flip' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }
    }

    public class PermitDynamicIf : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamicIf(null, () => "on", () => true);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Destination_Selector_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamicIf(LightTrigger.Toggle, null, () => true);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("destinationSelector");
        }

        [Fact]
        public void Should_Throw_When_Guard_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, null);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guard");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true, default(Action));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Receiving_The_Transition_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true,
                default(Action<Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Guard_Description_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var permit = () => configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true, guardDescription: null);

            permit.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guardDescription");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var permit = () => configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Has_An_Unguarded_Registration()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var configuration = machine.Configure(LightState.Off).PermitDynamic(LightTrigger.Toggle, () => LightState.On);

            var permit = () => configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.Broken, () => true);

            permit.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Toggle' has an unguarded registration in state 'Off', so it cannot have a guarded one as well. " +
                "Give that registration a guard, or make it the fallback with PermitOtherwise.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var returned = configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true, _ => { });

            returned.ShouldBeSameAs(configuration);
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var permit = () => configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true, possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Toggle' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamicIf("flip", () => "on", () => true, possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'flip' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty_With_A_Transition_Action()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var permit = () => configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true, () => { },
                possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Toggle' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null_With_A_Transition_Action()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamicIf("flip", () => "on", () => true, () => { }, possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'flip' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty_With_A_Transition_Action_Receiving_The_Transition()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var permit = () => configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true, _ => { },
                possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Toggle' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null_With_A_Transition_Action_Receiving_The_Transition()
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamicIf("flip", () => "on", () => true, _ => { }, possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'flip' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }
    }

    public class PermitWithPayload : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.Permit(default(TriggerWithPayload<LightTrigger, int>), LightState.On, _ => { });
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Destination_State_Is_Null()
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");
            var configuration = machine.Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.Permit(dim, null, _ => { });
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("destinationState");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.Permit(dim, LightState.On, default(Action<int>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Receiving_The_Transition_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.Permit(dim, LightState.On, default(Action<int, Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Destination_Is_The_Source()
        {
            var (configuration, dim) = CreateDimmableLight();

            var register = () => configuration.Permit(dim, LightState.Off, _ => { });

            register.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "State 'Off' cannot permit trigger 'Dim' to itself. " +
                "To leave and re-enter the state, use Configure(Off).PermitReentry(Dim). (Parameter 'destinationState')");
        }

        [Fact]
        public void Should_Throw_When_The_Machine_Does_Not_Declare_The_Payload_Type()
        {
            var dim = CreateUndeclaredDim();
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var register = () => configuration.Permit(dim, LightState.On, _ => { });

            register.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Throw_When_The_Machine_Declares_Another_Payload_Type()
        {
            var dim = new StateMachine<LightState, LightTrigger>(LightState.Off).SetTriggerPayload<string>(LightTrigger.Dim);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            machine.SetTriggerPayload<int>(LightTrigger.Dim);
            var configuration = machine.Configure(LightState.Off);

            var register = () => configuration.Permit(dim, LightState.On, _ => { });

            register.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with a payload of type 'String', " +
                "but its payload type on this machine is 'Int32'. " +
                "Register it with the descriptor SetTriggerPayload<Int32>(Dim) returned. (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Throw_When_Configuration_Is_Closed()
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var register = () => configuration.Permit(dim, LightState.On, _ => { });

            register.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Already_Has_A_Registration()
        {
            var (configuration, dim) = CreateDimmableLight();
            configuration.Permit(LightTrigger.Dim, LightState.On);

            var register = () => configuration.Permit(dim, LightState.Broken, _ => { });

            register.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Dim' already has a registration in state 'Off', so it cannot have an unguarded one as well. " +
                "Give each registration a guard, and use PermitOtherwise for the one that applies when no guard passes.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var (configuration, dim) = CreateDimmableLight();

            var returned = configuration.Permit(dim, LightState.On, (_, _) => { });

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class PermitIfWithPayload : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitIf(default(TriggerWithPayload<LightTrigger, int>), LightState.On, _ => true);
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Guard_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitIf(dim, LightState.On, default(Func<int, bool>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guard");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitIf(dim, LightState.On, _ => true, default(Action<int>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Receiving_The_Transition_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitIf(dim, LightState.On, _ => true, default(Action<int, Transition<LightState,
                LightTrigger>>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Guard_Description_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            var register = () => configuration.PermitIf(dim, LightState.On, _ => true, null);

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guardDescription");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Has_An_Unguarded_Registration()
        {
            var (configuration, dim) = CreateDimmableLight();
            configuration.Permit(LightTrigger.Dim, LightState.On);

            var register = () => configuration.PermitIf(dim, LightState.Broken, _ => true);

            register.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Dim' has an unguarded registration in state 'Off', so it cannot have a guarded one as well. " +
                "Give that registration a guard, or make it the fallback with PermitOtherwise.");
        }

        [Fact]
        public void Should_Throw_When_The_Machine_Does_Not_Declare_The_Payload_Type()
        {
            var dim = CreateUndeclaredDim();
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var register = () => configuration.PermitIf(dim, LightState.On, _ => true);

            register.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var (configuration, dim) = CreateDimmableLight();

            var returned = configuration.PermitIf(dim, LightState.On, _ => true, (_, _) => { });

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class PermitOtherwiseWithPayload : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitOtherwise(default(TriggerWithPayload<LightTrigger, int>), LightState.On, _ => { });
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitOtherwise(dim, LightState.On, default(Action<int>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Receiving_The_Transition_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitOtherwise(dim, LightState.On, default(Action<int, Transition<LightState,
                LightTrigger>>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_The_Trigger_Already_Has_A_Fallback()
        {
            var (configuration, dim) = CreateDimmableLight();
            configuration.PermitOtherwise(LightTrigger.Dim, LightState.On);

            var register = () => configuration.PermitOtherwise(dim, LightState.Broken, _ => { });

            register.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "Trigger 'Dim' already has a fallback in state 'Off'. Remove one of them.");
        }

        [Fact]
        public void Should_Throw_When_The_Machine_Does_Not_Declare_The_Payload_Type()
        {
            var dim = CreateUndeclaredDim();
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var register = () => configuration.PermitOtherwise(dim, LightState.On, _ => { });

            register.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var (configuration, dim) = CreateDimmableLight();

            var returned = configuration.PermitOtherwise(dim, LightState.On, (_, _) => { });

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class PermitReentryIfWithPayload : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitReentryIf(default(TriggerWithPayload<LightTrigger, int>), _ => true);
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Guard_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitReentryIf(dim, default(Func<int, bool>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guard");
        }

        [Fact]
        public void Should_Throw_When_The_Machine_Does_Not_Declare_The_Payload_Type()
        {
            var dim = CreateUndeclaredDim();
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var register = () => configuration.PermitReentryIf(dim, _ => true);

            register.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var (configuration, dim) = CreateDimmableLight();

            var returned = configuration.PermitReentryIf(dim, _ => true);

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class InternalTransitionWithPayload : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.InternalTransition(default(TriggerWithPayload<LightTrigger, int>), _ => { });
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Internal_Action_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.InternalTransition(dim, default(Action<int>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("internalAction");
        }

        [Fact]
        public void Should_Throw_When_Internal_Action_Receiving_The_Transition_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.InternalTransition(dim, default(Action<int, Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("internalAction");
        }

        [Fact]
        public void Should_Throw_When_The_Machine_Does_Not_Declare_The_Payload_Type()
        {
            var dim = CreateUndeclaredDim();
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var register = () => configuration.InternalTransition(dim, _ => { });

            register.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var (configuration, dim) = CreateDimmableLight();

            var returned = configuration.InternalTransition(dim, (_, _) => { });

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class InternalTransitionIfWithPayload : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.InternalTransitionIf(default(TriggerWithPayload<LightTrigger, int>), _ => true);
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Guard_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.InternalTransitionIf(dim, default(Func<int, bool>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guard");
        }

        [Fact]
        public void Should_Throw_When_Internal_Action_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.InternalTransitionIf(dim, _ => true, default(Action<int>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("internalAction");
        }

        [Fact]
        public void Should_Throw_When_Internal_Action_Receiving_The_Transition_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.InternalTransitionIf(dim, _ => true, default(Action<int, Transition<LightState,
                LightTrigger>>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("internalAction");
        }

        [Fact]
        public void Should_Throw_When_The_Machine_Does_Not_Declare_The_Payload_Type()
        {
            var dim = CreateUndeclaredDim();
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var register = () => configuration.InternalTransitionIf(dim, _ => true);

            register.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var (configuration, dim) = CreateDimmableLight();

            var returned = configuration.InternalTransitionIf(dim, _ => true, _ => { });

            returned.ShouldBeSameAs(configuration);
        }
    }

    public class PermitDynamicWithPayload : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitDynamic(default(TriggerWithPayload<LightTrigger, int>), _ => LightState.On);
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Destination_Selector_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitDynamic(dim, default(Func<int, LightState>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("destinationSelector");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitDynamic(dim, _ => LightState.On, default(Action<int>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Receiving_The_Transition_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitDynamic(dim, _ => LightState.On, default(Action<int, Transition<LightState,
                LightTrigger>>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_The_Machine_Does_Not_Declare_The_Payload_Type()
        {
            var dim = CreateUndeclaredDim();
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var register = () => configuration.PermitDynamic(dim, _ => LightState.On);

            register.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var (configuration, dim) = CreateDimmableLight();

            var returned = configuration.PermitDynamic(dim, _ => LightState.On, _ => { });

            returned.ShouldBeSameAs(configuration);
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty()
        {
            var (configuration, dim) = CreateDimmableLight();

            var permit = () => configuration.PermitDynamic(dim, _ => LightState.On, possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null()
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");
            var configuration = machine.Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamic(dim, _ => "on", possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'dim' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty_With_A_Transition_Action()
        {
            var (configuration, dim) = CreateDimmableLight();

            var permit = () => configuration.PermitDynamic(dim, _ => LightState.On, _ => { }, possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null_With_A_Transition_Action()
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");
            var configuration = machine.Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamic(dim, _ => "on", _ => { }, possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'dim' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty_With_A_Transition_Action_Receiving_The_Transition()
        {
            var (configuration, dim) = CreateDimmableLight();

            var permit = () => configuration.PermitDynamic(dim, _ => LightState.On, (_, _) => { }, possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null_With_A_Transition_Action_Receiving_The_Transition()
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");
            var configuration = machine.Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamic(dim, _ => "on", (_, _) => { }, possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'dim' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }
    }

    public class PermitDynamicIfWithPayload : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitDynamicIf(default(TriggerWithPayload<LightTrigger, int>), _ => LightState.On,
                _ => true);
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Destination_Selector_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitDynamicIf(dim, default(Func<int, LightState>), _ => true);
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("destinationSelector");
        }

        [Fact]
        public void Should_Throw_When_Guard_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitDynamicIf(dim, _ => LightState.On, default(Func<int, bool>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guard");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true, default(Action<int>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_Transition_Action_Receiving_The_Transition_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true, default(Action<int,
                Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Fact]
        public void Should_Throw_When_The_Machine_Does_Not_Declare_The_Payload_Type()
        {
            var dim = CreateUndeclaredDim();
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var register = () => configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true);

            register.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var (configuration, dim) = CreateDimmableLight();

            var returned = configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true, (_, _) => { });

            returned.ShouldBeSameAs(configuration);
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty()
        {
            var (configuration, dim) = CreateDimmableLight();

            var permit = () => configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true, possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null()
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");
            var configuration = machine.Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamicIf(dim, _ => "on", _ => true, possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'dim' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty_With_A_Transition_Action()
        {
            var (configuration, dim) = CreateDimmableLight();

            var permit = () => configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true, _ => { }, possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null_With_A_Transition_Action()
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");
            var configuration = machine.Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamicIf(dim, _ => "on", _ => true, _ => { }, possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'dim' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Is_Empty_With_A_Transition_Action_Receiving_The_Transition()
        {
            var (configuration, dim) = CreateDimmableLight();

            var permit = () => configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true, (_, _) => { }, possibleDestinations: []);

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with an empty list of possible destinations. " +
                "List every state its destination function can return, or omit the list when they are not known. " +
                "(Parameter 'possibleDestinations')");
        }

        [Fact]
        public void Should_Throw_When_Possible_Destinations_Contains_Null_With_A_Transition_Action_Receiving_The_Transition()
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");
            var configuration = machine.Configure("off");

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var permit = () => configuration.PermitDynamicIf(dim, _ => "on", _ => true, (_, _) => { }, possibleDestinations: ["on", null]);
#pragma warning restore CS8625

            permit.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'dim' is registered in state 'off' with null among its possible destinations. " +
                "List only states: a destination function must not return null. (Parameter 'possibleDestinations')");
        }
    }

    public class OnEntryFromWithPayload : StateConfigurationFixture
    {
        [Fact]
        public void Should_Throw_When_Trigger_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.OnEntryFrom(default(TriggerWithPayload<LightTrigger, int>), _ => { });
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Fact]
        public void Should_Throw_When_Entry_Action_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.OnEntryFrom(dim, default(Action<int>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("entryAction");
        }

        [Fact]
        public void Should_Throw_When_Entry_Action_Receiving_The_Transition_Is_Null()
        {
            var (configuration, dim) = CreateDimmableLight();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var register = () => configuration.OnEntryFrom(dim, default(Action<int, Transition<LightState, LightTrigger>>));
#pragma warning restore CS8625

            register.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("entryAction");
        }

        [Fact]
        public void Should_Throw_When_The_Machine_Does_Not_Declare_The_Payload_Type()
        {
            var dim = CreateUndeclaredDim();
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var register = () => configuration.OnEntryFrom(dim, _ => { });

            register.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var (configuration, dim) = CreateDimmableLight();

            var returned = configuration.OnEntryFrom(dim, (_, _) => { });

            returned.ShouldBeSameAs(configuration);
        }
    }

    // Every method that takes an action, each called once without and once with a description of it.
    public class ActionDescriptions : StateConfigurationFixture
    {
        private static readonly Dictionary<string, MethodCase> Cases = new()
        {
            ["Permit"] = new(
                "() => { }", null,
                (configuration, _) => configuration.Permit(LightTrigger.Toggle, LightState.On, () => { }),
                (configuration, _, description) => configuration.Permit(LightTrigger.Toggle, LightState.On, () => { },
                    actionDescription: description)),
            ["Permit receiving the transition"] = new(
                "_ => { }", null,
                (configuration, _) => configuration.Permit(LightTrigger.Toggle, LightState.On, _ => { }),
                (configuration, _, description) => configuration.Permit(LightTrigger.Toggle, LightState.On, _ => { },
                    actionDescription: description)),
            ["Permit receiving the payload"] = new(
                "_ => { }", null,
                (configuration, dim) => configuration.Permit(dim, LightState.On, _ => { }),
                (configuration, dim, description) => configuration.Permit(dim, LightState.On, _ => { },
                    actionDescription: description)),
            ["Permit receiving the payload and transition"] = new(
                "(_, _) => { }", null,
                (configuration, dim) => configuration.Permit(dim, LightState.On, (_, _) => { }),
                (configuration, dim, description) => configuration.Permit(dim, LightState.On, (_, _) => { },
                    actionDescription: description)),
            ["PermitIf"] = new(
                "() => { }", "() => true",
                (configuration, _) => configuration.PermitIf(LightTrigger.Toggle, LightState.On, () => true, () => { }),
                (configuration, _, description) => configuration.PermitIf(LightTrigger.Toggle, LightState.On, () => true, () => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["PermitIf receiving the transition"] = new(
                "_ => { }", "() => true",
                (configuration, _) => configuration.PermitIf(LightTrigger.Toggle, LightState.On, () => true, _ => { }),
                (configuration, _, description) => configuration.PermitIf(LightTrigger.Toggle, LightState.On, () => true, _ => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["PermitIf receiving the payload"] = new(
                "_ => { }", "_ => true",
                (configuration, dim) => configuration.PermitIf(dim, LightState.On, _ => true, _ => { }),
                (configuration, dim, description) => configuration.PermitIf(dim, LightState.On, _ => true, _ => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["PermitIf receiving the payload and transition"] = new(
                "(_, _) => { }", "_ => true",
                (configuration, dim) => configuration.PermitIf(dim, LightState.On, _ => true, (_, _) => { }),
                (configuration, dim, description) => configuration.PermitIf(dim, LightState.On, _ => true, (_, _) => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["PermitOtherwise"] = new(
                "() => { }", null,
                (configuration, _) => configuration.PermitOtherwise(LightTrigger.Toggle, LightState.On, () => { }),
                (configuration, _, description) => configuration.PermitOtherwise(LightTrigger.Toggle, LightState.On, () => { },
                    actionDescription: description)),
            ["PermitOtherwise receiving the transition"] = new(
                "_ => { }", null,
                (configuration, _) => configuration.PermitOtherwise(LightTrigger.Toggle, LightState.On, _ => { }),
                (configuration, _, description) => configuration.PermitOtherwise(LightTrigger.Toggle, LightState.On, _ => { },
                    actionDescription: description)),
            ["PermitOtherwise receiving the payload"] = new(
                "_ => { }", null,
                (configuration, dim) => configuration.PermitOtherwise(dim, LightState.On, _ => { }),
                (configuration, dim, description) => configuration.PermitOtherwise(dim, LightState.On, _ => { },
                    actionDescription: description)),
            ["PermitOtherwise receiving the payload and transition"] = new(
                "(_, _) => { }", null,
                (configuration, dim) => configuration.PermitOtherwise(dim, LightState.On, (_, _) => { }),
                (configuration, dim, description) => configuration.PermitOtherwise(dim, LightState.On, (_, _) => { },
                    actionDescription: description)),
            ["InternalTransition"] = new(
                "() => { }", null,
                (configuration, _) => configuration.InternalTransition(LightTrigger.Toggle, () => { }),
                (configuration, _, description) => configuration.InternalTransition(LightTrigger.Toggle, () => { },
                    actionDescription: description)),
            ["InternalTransition receiving the transition"] = new(
                "_ => { }", null,
                (configuration, _) => configuration.InternalTransition(LightTrigger.Toggle, _ => { }),
                (configuration, _, description) => configuration.InternalTransition(LightTrigger.Toggle, _ => { },
                    actionDescription: description)),
            ["InternalTransition receiving the payload"] = new(
                "_ => { }", null,
                (configuration, dim) => configuration.InternalTransition(dim, _ => { }),
                (configuration, dim, description) => configuration.InternalTransition(dim, _ => { },
                    actionDescription: description)),
            ["InternalTransition receiving the payload and transition"] = new(
                "(_, _) => { }", null,
                (configuration, dim) => configuration.InternalTransition(dim, (_, _) => { }),
                (configuration, dim, description) => configuration.InternalTransition(dim, (_, _) => { },
                    actionDescription: description)),
            ["InternalTransitionIf"] = new(
                "() => { }", "() => true",
                (configuration, _) => configuration.InternalTransitionIf(LightTrigger.Toggle, () => true, () => { }),
                (configuration, _, description) => configuration.InternalTransitionIf(LightTrigger.Toggle, () => true, () => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["InternalTransitionIf receiving the transition"] = new(
                "_ => { }", "() => true",
                (configuration, _) => configuration.InternalTransitionIf(LightTrigger.Toggle, () => true, _ => { }),
                (configuration, _, description) => configuration.InternalTransitionIf(LightTrigger.Toggle, () => true, _ => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["InternalTransitionIf receiving the payload"] = new(
                "_ => { }", "_ => true",
                (configuration, dim) => configuration.InternalTransitionIf(dim, _ => true, _ => { }),
                (configuration, dim, description) => configuration.InternalTransitionIf(dim, _ => true, _ => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["InternalTransitionIf receiving the payload and transition"] = new(
                "(_, _) => { }", "_ => true",
                (configuration, dim) => configuration.InternalTransitionIf(dim, _ => true, (_, _) => { }),
                (configuration, dim, description) => configuration.InternalTransitionIf(dim, _ => true, (_, _) => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["PermitDynamic"] = new(
                "() => { }", null,
                (configuration, _) => configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On, () => { }),
                (configuration, _, description) => configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On, () => { },
                    actionDescription: description)),
            ["PermitDynamic receiving the transition"] = new(
                "_ => { }", null,
                (configuration, _) => configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On, _ => { }),
                (configuration, _, description) => configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On, _ => { },
                    actionDescription: description)),
            ["PermitDynamic receiving the payload"] = new(
                "_ => { }", null,
                (configuration, dim) => configuration.PermitDynamic(dim, _ => LightState.On, _ => { }),
                (configuration, dim, description) => configuration.PermitDynamic(dim, _ => LightState.On, _ => { },
                    actionDescription: description)),
            ["PermitDynamic receiving the payload and transition"] = new(
                "(_, _) => { }", null,
                (configuration, dim) => configuration.PermitDynamic(dim, _ => LightState.On, (_, _) => { }),
                (configuration, dim, description) => configuration.PermitDynamic(dim, _ => LightState.On, (_, _) => { },
                    actionDescription: description)),
            ["PermitDynamicIf"] = new(
                "() => { }", "() => true",
                (configuration, _) => configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true, () => { }),
                (configuration, _, description) => configuration.PermitDynamicIf(
                    LightTrigger.Toggle, () => LightState.On, () => true, () => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["PermitDynamicIf receiving the transition"] = new(
                "_ => { }", "() => true",
                (configuration, _) => configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true, _ => { }),
                (configuration, _, description) => configuration.PermitDynamicIf(
                    LightTrigger.Toggle, () => LightState.On, () => true, _ => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["PermitDynamicIf receiving the payload"] = new(
                "_ => { }", "_ => true",
                (configuration, dim) => configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true, _ => { }),
                (configuration, dim, description) => configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true, _ => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["PermitDynamicIf receiving the payload and transition"] = new(
                "(_, _) => { }", "_ => true",
                (configuration, dim) => configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true, (_, _) => { }),
                (configuration, dim, description) => configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true, (_, _) => { },
                    guardDescription: "the guard", actionDescription: description)),
            ["OnEntry"] = new(
                "() => { }", null,
                (configuration, _) => configuration.OnEntry(() => { }),
                (configuration, _, description) => configuration.OnEntry(() => { },
                    actionDescription: description)),
            ["OnEntry receiving the transition"] = new(
                "_ => { }", null,
                (configuration, _) => configuration.OnEntry(_ => { }),
                (configuration, _, description) => configuration.OnEntry(_ => { },
                    actionDescription: description)),
            ["OnEntryFrom"] = new(
                "() => { }", null,
                (configuration, _) => configuration.OnEntryFrom(LightTrigger.Toggle, () => { }),
                (configuration, _, description) => configuration.OnEntryFrom(LightTrigger.Toggle, () => { },
                    actionDescription: description)),
            ["OnEntryFrom receiving the transition"] = new(
                "_ => { }", null,
                (configuration, _) => configuration.OnEntryFrom(LightTrigger.Toggle, _ => { }),
                (configuration, _, description) => configuration.OnEntryFrom(LightTrigger.Toggle, _ => { },
                    actionDescription: description)),
            ["OnEntryFrom receiving the payload"] = new(
                "_ => { }", null,
                (configuration, dim) => configuration.OnEntryFrom(dim, _ => { }),
                (configuration, dim, description) => configuration.OnEntryFrom(dim, _ => { },
                    actionDescription: description)),
            ["OnEntryFrom receiving the payload and transition"] = new(
                "(_, _) => { }", null,
                (configuration, dim) => configuration.OnEntryFrom(dim, (_, _) => { }),
                (configuration, dim, description) => configuration.OnEntryFrom(dim, (_, _) => { },
                    actionDescription: description)),
            ["OnExit"] = new(
                "() => { }", null,
                (configuration, _) => configuration.OnExit(() => { }),
                (configuration, _, description) => configuration.OnExit(() => { },
                    actionDescription: description)),
            ["OnExit receiving the transition"] = new(
                "_ => { }", null,
                (configuration, _) => configuration.OnExit(_ => { }),
                (configuration, _, description) => configuration.OnExit(_ => { },
                    actionDescription: description)),
            ["PermitAsync"] = new(
                "_ => Task.CompletedTask", null,
                (configuration, _) => configuration.PermitAsync(LightTrigger.Toggle, LightState.On, _ => Task.CompletedTask),
                (configuration, _, description) => configuration.PermitAsync(LightTrigger.Toggle, LightState.On, _ => Task.CompletedTask,
                    actionDescription: description)),
            ["PermitAsync receiving the transition"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, _) => configuration.PermitAsync(LightTrigger.Toggle, LightState.On, (_, _) => Task.CompletedTask),
                (configuration, _, description) =>
                    configuration.PermitAsync(LightTrigger.Toggle, LightState.On, (_, _) => Task.CompletedTask,
                        actionDescription: description)),
            ["PermitAsync receiving the payload"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, dim) => configuration.PermitAsync(dim, LightState.On, (_, _) => Task.CompletedTask),
                (configuration, dim, description) => configuration.PermitAsync(dim, LightState.On, (_, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["PermitAsync receiving the payload and transition"] = new(
                "(_, _, _) => Task.CompletedTask", null,
                (configuration, dim) => configuration.PermitAsync(dim, LightState.On, (_, _, _) => Task.CompletedTask),
                (configuration, dim, description) => configuration.PermitAsync(dim, LightState.On, (_, _, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["PermitOtherwiseAsync"] = new(
                "_ => Task.CompletedTask", null,
                (configuration, _) => configuration.PermitOtherwiseAsync(LightTrigger.Toggle, LightState.On, _ => Task.CompletedTask),
                (configuration, _, description) =>
                    configuration.PermitOtherwiseAsync(LightTrigger.Toggle, LightState.On, _ => Task.CompletedTask,
                        actionDescription: description)),
            ["PermitOtherwiseAsync receiving the transition"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, _) => configuration.PermitOtherwiseAsync(LightTrigger.Toggle, LightState.On, (_, _) => Task.CompletedTask),
                (configuration, _, description) =>
                    configuration.PermitOtherwiseAsync(LightTrigger.Toggle, LightState.On, (_, _) => Task.CompletedTask,
                        actionDescription: description)),
            ["PermitOtherwiseAsync receiving the payload"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, dim) => configuration.PermitOtherwiseAsync(dim, LightState.On, (_, _) => Task.CompletedTask),
                (configuration, dim, description) => configuration.PermitOtherwiseAsync(dim, LightState.On, (_, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["PermitOtherwiseAsync receiving the payload and transition"] = new(
                "(_, _, _) => Task.CompletedTask", null,
                (configuration, dim) => configuration.PermitOtherwiseAsync(dim, LightState.On, (_, _, _) => Task.CompletedTask),
                (configuration, dim, description) => configuration.PermitOtherwiseAsync(dim, LightState.On, (_, _, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["InternalTransitionAsync"] = new(
                "_ => Task.CompletedTask", null,
                (configuration, _) => configuration.InternalTransitionAsync(LightTrigger.Toggle, _ => Task.CompletedTask),
                (configuration, _, description) => configuration.InternalTransitionAsync(LightTrigger.Toggle, _ => Task.CompletedTask,
                    actionDescription: description)),
            ["InternalTransitionAsync receiving the transition"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, _) => configuration.InternalTransitionAsync(LightTrigger.Toggle, (_, _) => Task.CompletedTask),
                (configuration, _, description) => configuration.InternalTransitionAsync(LightTrigger.Toggle, (_, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["InternalTransitionAsync receiving the payload"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, dim) => configuration.InternalTransitionAsync(dim, (_, _) => Task.CompletedTask),
                (configuration, dim, description) => configuration.InternalTransitionAsync(dim, (_, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["InternalTransitionAsync receiving the payload and transition"] = new(
                "(_, _, _) => Task.CompletedTask", null,
                (configuration, dim) => configuration.InternalTransitionAsync(dim, (_, _, _) => Task.CompletedTask),
                (configuration, dim, description) => configuration.InternalTransitionAsync(dim, (_, _, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["PermitDynamicAsync"] = new(
                "_ => Task.CompletedTask", null,
                (configuration, _) => configuration.PermitDynamicAsync(LightTrigger.Toggle, () => LightState.On, _ => Task.CompletedTask),
                (configuration, _, description) =>
                    configuration.PermitDynamicAsync(LightTrigger.Toggle, () => LightState.On, _ => Task.CompletedTask,
                        actionDescription: description)),
            ["PermitDynamicAsync receiving the transition"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, _) =>
                    configuration.PermitDynamicAsync(LightTrigger.Toggle, () => LightState.On, (_, _) => Task.CompletedTask),
                (configuration, _, description) =>
                    configuration.PermitDynamicAsync(LightTrigger.Toggle, () => LightState.On, (_, _) => Task.CompletedTask,
                        actionDescription: description)),
            ["PermitDynamicAsync receiving the payload"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, dim) => configuration.PermitDynamicAsync(dim, _ => LightState.On, (_, _) => Task.CompletedTask),
                (configuration, dim, description) => configuration.PermitDynamicAsync(dim, _ => LightState.On, (_, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["PermitDynamicAsync receiving the payload and transition"] = new(
                "(_, _, _) => Task.CompletedTask", null,
                (configuration, dim) => configuration.PermitDynamicAsync(dim, _ => LightState.On, (_, _, _) => Task.CompletedTask),
                (configuration, dim, description) =>
                    configuration.PermitDynamicAsync(dim, _ => LightState.On, (_, _, _) => Task.CompletedTask,
                        actionDescription: description)),
            ["OnEntryAsync"] = new(
                "_ => Task.CompletedTask", null,
                (configuration, _) => configuration.OnEntryAsync(_ => Task.CompletedTask),
                (configuration, _, description) => configuration.OnEntryAsync(_ => Task.CompletedTask,
                    actionDescription: description)),
            ["OnEntryAsync receiving the transition"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, _) => configuration.OnEntryAsync((_, _) => Task.CompletedTask),
                (configuration, _, description) => configuration.OnEntryAsync((_, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["OnEntryFromAsync"] = new(
                "_ => Task.CompletedTask", null,
                (configuration, _) => configuration.OnEntryFromAsync(LightTrigger.Toggle, _ => Task.CompletedTask),
                (configuration, _, description) => configuration.OnEntryFromAsync(LightTrigger.Toggle, _ => Task.CompletedTask,
                    actionDescription: description)),
            ["OnEntryFromAsync receiving the transition"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, _) => configuration.OnEntryFromAsync(LightTrigger.Toggle, (_, _) => Task.CompletedTask),
                (configuration, _, description) => configuration.OnEntryFromAsync(LightTrigger.Toggle, (_, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["OnEntryFromAsync receiving the payload"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, dim) => configuration.OnEntryFromAsync(dim, (_, _) => Task.CompletedTask),
                (configuration, dim, description) => configuration.OnEntryFromAsync(dim, (_, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["OnEntryFromAsync receiving the payload and transition"] = new(
                "(_, _, _) => Task.CompletedTask", null,
                (configuration, dim) => configuration.OnEntryFromAsync(dim, (_, _, _) => Task.CompletedTask),
                (configuration, dim, description) => configuration.OnEntryFromAsync(dim, (_, _, _) => Task.CompletedTask,
                    actionDescription: description)),
            ["OnExitAsync"] = new(
                "_ => Task.CompletedTask", null,
                (configuration, _) => configuration.OnExitAsync(_ => Task.CompletedTask),
                (configuration, _, description) => configuration.OnExitAsync(_ => Task.CompletedTask,
                    actionDescription: description)),
            ["OnExitAsync receiving the transition"] = new(
                "(_, _) => Task.CompletedTask", null,
                (configuration, _) => configuration.OnExitAsync((_, _) => Task.CompletedTask),
                (configuration, _, description) => configuration.OnExitAsync((_, _) => Task.CompletedTask,
                    actionDescription: description)),
        };

        public static TheoryData<string> Methods => [.. Cases.Keys];

        public static TheoryData<string, string> MethodsWithABlankDescription
        {
            get
            {
                var data = new TheoryData<string, string>();

                foreach (var method in Cases.Keys)
                {
                    data.Add(method, "");
                    data.Add(method, "   ");
                }

                return data;
            }
        }

        [Theory]
        [MemberData(nameof(MethodsWithABlankDescription))]
        public void Should_Throw_When_The_Action_Description_Is_Blank(string method, string description)
        {
            var (configuration, dim) = CreateDimmableLight();

            var configure = () => Cases[method].CallWithDescription.Invoke(configuration, dim, description);

            configure.ShouldThrow<ArgumentException>().ParamName.ShouldBe("actionDescription");
        }

        [Fact]
        public void Should_Throw_When_The_Action_Description_Is_Null()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var configure = () => configuration.OnEntry(() => { }, actionDescription: null);

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("actionDescription");
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Describe_The_Action_By_Its_Source_Text(string method)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            Cases[method].Call.Invoke(machine.Configure(LightState.Off), dim);

            var (action, guard) = GetOnlyActionAndGuard(machine);
            action.ShouldBe(Cases[method].ActionText);
            guard.ShouldBe(Cases[method].GuardText);
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Describe_The_Action_As_It_Was_Described(string method)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            Cases[method].CallWithDescription.Invoke(machine.Configure(LightState.Off), dim, "the action");

            var (action, guard) = GetOnlyActionAndGuard(machine);
            action.ShouldBe("the action");
            guard.ShouldBe(Cases[method].GuardText is null ? null : "the guard");
        }

        private static (string Action, string? Guard) GetOnlyActionAndGuard(StateMachine<LightState, LightTrigger> machine)
        {
            var state = machine.GetDefinition().States[0];
            var transitionActions = state.Transitions.Select(item => item.Action).OfType<ActionDefinition<LightTrigger>>();
            var action = transitionActions.Concat(state.EntryActions).Concat(state.ExitActions).ShouldHaveSingleItem();

            return (action.Description, state.Transitions.SingleOrDefault()?.Guard?.Description);
        }

        private sealed record MethodCase(string ActionText, string? GuardText,
            Func<StateConfiguration<LightState, LightTrigger>, TriggerWithPayload<LightTrigger, int>,
                StateConfiguration<LightState, LightTrigger>> Call,
            Func<StateConfiguration<LightState, LightTrigger>, TriggerWithPayload<LightTrigger, int>, string,
                StateConfiguration<LightState, LightTrigger>> CallWithDescription);
    }

    private static (StateConfiguration<LightState, LightTrigger> Configuration, TriggerWithPayload<LightTrigger, int> Dim)
        CreateDimmableLight()
    {
        var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
        var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
        return (machine.Configure(LightState.Off), dim);
    }

    private static TriggerWithPayload<LightTrigger, int> CreateUndeclaredDim()
    {
        var otherMachine = new StateMachine<LightState, LightTrigger>(LightState.Off);
        return otherMachine.SetTriggerPayload<int>(LightTrigger.Dim);
    }
}
