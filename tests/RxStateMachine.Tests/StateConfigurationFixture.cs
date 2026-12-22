using Shouldly;

namespace RxStateMachine.Tests;

public class StateConfigurationFixture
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
}
