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
                "Trigger 'SwitchOn' is already permitted in state 'Off'. Remove one of the registrations, or give each a guard.");
        }

        [Fact]
        public void Should_Return_The_Same_Configuration()
        {
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var returned = configuration.Permit(LightTrigger.SwitchOn, LightState.On);

            returned.ShouldBeSameAs(configuration);
        }
    }
}
