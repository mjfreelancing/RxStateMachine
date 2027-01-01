using RxStateMachine.Configuration;
using RxStateMachine.Transitions;
using RxStateMachine.Triggers;
using Shouldly;

namespace RxStateMachine.Tests.Configuration;

// The rules every async configuration method follows. Their descriptions are tested with those of the synchronous methods.
public partial class StateConfigurationFixture
{
    public class AsyncActions : StateConfigurationFixture
    {
        // Passes null deliberately in each null case: the argument check is the behaviour under test.
#pragma warning disable CS8625
        private static readonly Dictionary<string, MethodCase> Cases = new()
        {
            ["OnEntryAsync"] = new("entryAction",
                (configuration, _) => configuration.OnEntryAsync(_ => Task.CompletedTask),
                (configuration, _) => configuration.OnEntryAsync(default(Func<CancellationToken, Task>))),
            ["OnEntryAsync receiving the transition"] = new("entryAction",
                (configuration, _) => configuration.OnEntryAsync((_, _) => Task.CompletedTask),
                (configuration, _) => configuration.OnEntryAsync(
                    default(Func<Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["OnEntryFromAsync"] = new("entryAction",
                (configuration, _) => configuration.OnEntryFromAsync(LightTrigger.Toggle, _ => Task.CompletedTask),
                (configuration, _) => configuration.OnEntryFromAsync(LightTrigger.Toggle, default(Func<CancellationToken, Task>))),
            ["OnEntryFromAsync receiving the transition"] = new("entryAction",
                (configuration, _) => configuration.OnEntryFromAsync(LightTrigger.Toggle, (_, _) => Task.CompletedTask),
                (configuration, _) => configuration.OnEntryFromAsync(LightTrigger.Toggle,
                    default(Func<Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["OnEntryFromAsync receiving the payload"] = new("entryAction",
                (configuration, dim) => configuration.OnEntryFromAsync(dim, (_, _) => Task.CompletedTask),
                (configuration, dim) => configuration.OnEntryFromAsync(dim, default(Func<int, CancellationToken, Task>))),
            ["OnEntryFromAsync receiving the payload and transition"] = new("entryAction",
                (configuration, dim) => configuration.OnEntryFromAsync(dim, (_, _, _) => Task.CompletedTask),
                (configuration, dim) => configuration.OnEntryFromAsync(dim,
                    default(Func<int, Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["OnExitAsync"] = new("exitAction",
                (configuration, _) => configuration.OnExitAsync(_ => Task.CompletedTask),
                (configuration, _) => configuration.OnExitAsync(default(Func<CancellationToken, Task>))),
            ["OnExitAsync receiving the transition"] = new("exitAction",
                (configuration, _) => configuration.OnExitAsync((_, _) => Task.CompletedTask),
                (configuration, _) => configuration.OnExitAsync(
                    default(Func<Transition<LightState, LightTrigger>, CancellationToken, Task>))),
        };

        private static readonly Dictionary<string, Action<StateConfiguration<string, string>>> NullTriggerCases = new()
        {
            ["OnEntryFromAsync"] = configuration => configuration.OnEntryFromAsync(null, _ => Task.CompletedTask),
            ["OnEntryFromAsync receiving the transition"] =
                configuration => configuration.OnEntryFromAsync(default(string), (_, _) => Task.CompletedTask),
            ["OnEntryFromAsync receiving the payload"] = configuration => configuration.OnEntryFromAsync(
                default(TriggerWithPayload<string, int>), (_, _) => Task.CompletedTask),
            ["OnEntryFromAsync receiving the payload and transition"] = configuration => configuration.OnEntryFromAsync(
                default(TriggerWithPayload<string, int>), (_, _, _) => Task.CompletedTask),
        };
#pragma warning restore CS8625

        public static TheoryData<string> Methods => [.. Cases.Keys];

        public static TheoryData<string> MethodsWithATrigger => [.. NullTriggerCases.Keys];

        [Theory]
        [MemberData(nameof(MethodsWithATrigger))]
        public void Should_Throw_When_The_Trigger_Is_Null(string method)
        {
            var configuration = new StateMachine<string, string>("off").Configure("on");

            var configure = () => NullTriggerCases[method].Invoke(configuration);

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_The_Action_Is_Null(string method)
        {
            var (configuration, dim) = CreateDimmableLight();

            var configure = () => Cases[method].CallWithNull.Invoke(configuration, dim);

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe(Cases[method].ActionParameter);
        }

        [Theory]
        [InlineData("OnEntryFromAsync receiving the payload")]
        [InlineData("OnEntryFromAsync receiving the payload and transition")]
        public void Should_Throw_When_The_Machine_Does_Not_Declare_The_Payload_Type(string method)
        {
            var dim = CreateUndeclaredDim();
            var configuration = new StateMachine<LightState, LightTrigger>(LightState.Off).Configure(LightState.Off);

            var configure = () => Cases[method].Call.Invoke(configuration, dim);

            configure.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Dim' is registered in state 'Off' with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(Dim). (Parameter 'trigger')");
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_Configuration_Is_Closed(string method)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            var configuration = machine.Configure(LightState.Off).Permit(LightTrigger.SwitchOn, LightState.On);
            machine.Fire(LightTrigger.SwitchOn);

            var configure = () => Cases[method].Call.Invoke(configuration, dim);

            configure.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'Off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Return_The_Same_Configuration(string method)
        {
            var (configuration, dim) = CreateDimmableLight();

            var returned = Cases[method].Call.Invoke(configuration, dim);

            returned.ShouldBeSameAs(configuration);
        }

        private sealed record MethodCase(string ActionParameter,
            Func<StateConfiguration<LightState, LightTrigger>, TriggerWithPayload<LightTrigger, int>,
                StateConfiguration<LightState, LightTrigger>> Call,
            Func<StateConfiguration<LightState, LightTrigger>, TriggerWithPayload<LightTrigger, int>,
                StateConfiguration<LightState, LightTrigger>> CallWithNull);
    }
}
