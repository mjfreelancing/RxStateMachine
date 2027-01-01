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
            ["PermitAsync"] = new("transitionAction",
                (configuration, _) => configuration.PermitAsync(LightTrigger.Toggle, LightState.On, _ => Task.CompletedTask),
                (configuration, _) => configuration.PermitAsync(LightTrigger.Toggle, LightState.On,
                    default(Func<CancellationToken, Task>))),
            ["PermitAsync receiving the transition"] = new("transitionAction",
                (configuration, _) => configuration.PermitAsync(LightTrigger.Toggle, LightState.On, (_, _) => Task.CompletedTask),
                (configuration, _) => configuration.PermitAsync(LightTrigger.Toggle, LightState.On,
                    default(Func<Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["PermitAsync receiving the payload"] = new("transitionAction",
                (configuration, dim) => configuration.PermitAsync(dim, LightState.On, (_, _) => Task.CompletedTask),
                (configuration, dim) => configuration.PermitAsync(dim, LightState.On,
                    default(Func<int, CancellationToken, Task>))),
            ["PermitAsync receiving the payload and transition"] = new("transitionAction",
                (configuration, dim) => configuration.PermitAsync(dim, LightState.On, (_, _, _) => Task.CompletedTask),
                (configuration, dim) => configuration.PermitAsync(dim, LightState.On,
                    default(Func<int, Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["PermitOtherwiseAsync"] = new("transitionAction",
                (configuration, _) => configuration.PermitOtherwiseAsync(LightTrigger.Toggle, LightState.On, _ => Task.CompletedTask),
                (configuration, _) => configuration.PermitOtherwiseAsync(LightTrigger.Toggle, LightState.On,
                    default(Func<CancellationToken, Task>))),
            ["PermitOtherwiseAsync receiving the transition"] = new("transitionAction",
                (configuration, _) => configuration.PermitOtherwiseAsync(LightTrigger.Toggle, LightState.On, (_, _) => Task.CompletedTask),
                (configuration, _) => configuration.PermitOtherwiseAsync(LightTrigger.Toggle, LightState.On,
                    default(Func<Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["PermitOtherwiseAsync receiving the payload"] = new("transitionAction",
                (configuration, dim) => configuration.PermitOtherwiseAsync(dim, LightState.On, (_, _) => Task.CompletedTask),
                (configuration, dim) => configuration.PermitOtherwiseAsync(dim, LightState.On,
                    default(Func<int, CancellationToken, Task>))),
            ["PermitOtherwiseAsync receiving the payload and transition"] = new("transitionAction",
                (configuration, dim) => configuration.PermitOtherwiseAsync(dim, LightState.On, (_, _, _) => Task.CompletedTask),
                (configuration, dim) => configuration.PermitOtherwiseAsync(dim, LightState.On,
                    default(Func<int, Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["InternalTransitionAsync"] = new("internalAction",
                (configuration, _) => configuration.InternalTransitionAsync(LightTrigger.Toggle, _ => Task.CompletedTask),
                (configuration, _) => configuration.InternalTransitionAsync(LightTrigger.Toggle,
                    default(Func<CancellationToken, Task>))),
            ["InternalTransitionAsync receiving the transition"] = new("internalAction",
                (configuration, _) => configuration.InternalTransitionAsync(LightTrigger.Toggle, (_, _) => Task.CompletedTask),
                (configuration, _) => configuration.InternalTransitionAsync(LightTrigger.Toggle,
                    default(Func<Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["InternalTransitionAsync receiving the payload"] = new("internalAction",
                (configuration, dim) => configuration.InternalTransitionAsync(dim, (_, _) => Task.CompletedTask),
                (configuration, dim) => configuration.InternalTransitionAsync(dim,
                    default(Func<int, CancellationToken, Task>))),
            ["InternalTransitionAsync receiving the payload and transition"] = new("internalAction",
                (configuration, dim) => configuration.InternalTransitionAsync(dim, (_, _, _) => Task.CompletedTask),
                (configuration, dim) => configuration.InternalTransitionAsync(dim,
                    default(Func<int, Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["PermitDynamicAsync"] = new("transitionAction",
                (configuration, _) => configuration.PermitDynamicAsync(LightTrigger.Toggle, () => LightState.On, _ => Task.CompletedTask),
                (configuration, _) => configuration.PermitDynamicAsync(LightTrigger.Toggle, () => LightState.On,
                    default(Func<CancellationToken, Task>))),
            ["PermitDynamicAsync receiving the transition"] = new("transitionAction",
                (configuration, _) =>
                    configuration.PermitDynamicAsync(LightTrigger.Toggle, () => LightState.On, (_, _) => Task.CompletedTask),
                (configuration, _) => configuration.PermitDynamicAsync(LightTrigger.Toggle, () => LightState.On,
                    default(Func<Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["PermitDynamicAsync receiving the payload"] = new("transitionAction",
                (configuration, dim) => configuration.PermitDynamicAsync(dim, _ => LightState.On, (_, _) => Task.CompletedTask),
                (configuration, dim) => configuration.PermitDynamicAsync(dim, _ => LightState.On,
                    default(Func<int, CancellationToken, Task>))),
            ["PermitDynamicAsync receiving the payload and transition"] = new("transitionAction",
                (configuration, dim) => configuration.PermitDynamicAsync(dim, _ => LightState.On, (_, _, _) => Task.CompletedTask),
                (configuration, dim) => configuration.PermitDynamicAsync(dim, _ => LightState.On,
                    default(Func<int, Transition<LightState, LightTrigger>, CancellationToken, Task>))),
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
            ["PermitAsync"] = configuration => configuration.PermitAsync(
                default(string), "on", _ => Task.CompletedTask),
            ["PermitAsync receiving the transition"] = configuration => configuration.PermitAsync(
                default(string), "on", (_, _) => Task.CompletedTask),
            ["PermitAsync receiving the payload"] = configuration => configuration.PermitAsync(
                default(TriggerWithPayload<string, int>), "on", (_, _) => Task.CompletedTask),
            ["PermitAsync receiving the payload and transition"] = configuration => configuration.PermitAsync(
                default(TriggerWithPayload<string, int>), "on", (_, _, _) => Task.CompletedTask),
            ["PermitOtherwiseAsync"] = configuration => configuration.PermitOtherwiseAsync(
                default(string), "on", _ => Task.CompletedTask),
            ["PermitOtherwiseAsync receiving the transition"] = configuration => configuration.PermitOtherwiseAsync(
                default(string), "on", (_, _) => Task.CompletedTask),
            ["PermitOtherwiseAsync receiving the payload"] = configuration => configuration.PermitOtherwiseAsync(
                default(TriggerWithPayload<string, int>), "on", (_, _) => Task.CompletedTask),
            ["PermitOtherwiseAsync receiving the payload and transition"] = configuration => configuration.PermitOtherwiseAsync(
                default(TriggerWithPayload<string, int>), "on", (_, _, _) => Task.CompletedTask),
            ["InternalTransitionAsync"] = configuration => configuration.InternalTransitionAsync(
                default(string), _ => Task.CompletedTask),
            ["InternalTransitionAsync receiving the transition"] = configuration => configuration.InternalTransitionAsync(
                default(string), (_, _) => Task.CompletedTask),
            ["InternalTransitionAsync receiving the payload"] = configuration => configuration.InternalTransitionAsync(
                default(TriggerWithPayload<string, int>), (_, _) => Task.CompletedTask),
            ["InternalTransitionAsync receiving the payload and transition"] = configuration => configuration.InternalTransitionAsync(
                default(TriggerWithPayload<string, int>), (_, _, _) => Task.CompletedTask),
            ["PermitDynamicAsync"] = configuration => configuration.PermitDynamicAsync(
                default(string), () => "on", _ => Task.CompletedTask),
            ["PermitDynamicAsync receiving the transition"] = configuration => configuration.PermitDynamicAsync(
                default(string), () => "on", (_, _) => Task.CompletedTask),
            ["PermitDynamicAsync receiving the payload"] = configuration => configuration.PermitDynamicAsync(
                default(TriggerWithPayload<string, int>), _ => "on", (_, _) => Task.CompletedTask),
            ["PermitDynamicAsync receiving the payload and transition"] = configuration => configuration.PermitDynamicAsync(
                default(TriggerWithPayload<string, int>), _ => "on", (_, _, _) => Task.CompletedTask),
            ["OnEntryFromAsync"] = configuration => configuration.OnEntryFromAsync(null, _ => Task.CompletedTask),
            ["OnEntryFromAsync receiving the transition"] =
                configuration => configuration.OnEntryFromAsync(default(string), (_, _) => Task.CompletedTask),
            ["OnEntryFromAsync receiving the payload"] = configuration => configuration.OnEntryFromAsync(
                default(TriggerWithPayload<string, int>), (_, _) => Task.CompletedTask),
            ["OnEntryFromAsync receiving the payload and transition"] = configuration => configuration.OnEntryFromAsync(
                default(TriggerWithPayload<string, int>), (_, _, _) => Task.CompletedTask),
        };

        private static readonly Dictionary<string, FixedDestinationCase> FixedDestinationCases = new()
        {
            ["PermitAsync"] = (configuration, _, destination) =>
                configuration.PermitAsync("toggle", destination, _ => Task.CompletedTask),
            ["PermitAsync receiving the transition"] = (configuration, _, destination) =>
                configuration.PermitAsync("toggle", destination, (_, _) => Task.CompletedTask),
            ["PermitAsync receiving the payload"] = (configuration, dim, destination) =>
                configuration.PermitAsync(dim, destination, (_, _) => Task.CompletedTask),
            ["PermitAsync receiving the payload and transition"] = (configuration, dim, destination) =>
                configuration.PermitAsync(dim, destination, (_, _, _) => Task.CompletedTask),
            ["PermitOtherwiseAsync"] = (configuration, _, destination) =>
                configuration.PermitOtherwiseAsync("toggle", destination, _ => Task.CompletedTask),
            ["PermitOtherwiseAsync receiving the transition"] = (configuration, _, destination) =>
                configuration.PermitOtherwiseAsync("toggle", destination, (_, _) => Task.CompletedTask),
            ["PermitOtherwiseAsync receiving the payload"] = (configuration, dim, destination) =>
                configuration.PermitOtherwiseAsync(dim, destination, (_, _) => Task.CompletedTask),
            ["PermitOtherwiseAsync receiving the payload and transition"] = (configuration, dim, destination) =>
                configuration.PermitOtherwiseAsync(dim, destination, (_, _, _) => Task.CompletedTask),
        };

        private static readonly Dictionary<string, DynamicCase> DynamicCases = new()
        {
            ["PermitDynamicAsync"] = new(
                (configuration, _) => configuration.PermitDynamicAsync("toggle", default(Func<string>), _ => Task.CompletedTask),
                (configuration, _, destinations) => configuration.PermitDynamicAsync("toggle", () => "on", _ => Task.CompletedTask,
                    possibleDestinations: destinations)),
            ["PermitDynamicAsync receiving the transition"] = new(
                (configuration, _) => configuration.PermitDynamicAsync("toggle", default(Func<string>), (_, _) => Task.CompletedTask),
                (configuration, _, destinations) => configuration.PermitDynamicAsync("toggle", () => "on", (_, _) => Task.CompletedTask,
                    possibleDestinations: destinations)),
            ["PermitDynamicAsync receiving the payload"] = new(
                (configuration, dim) => configuration.PermitDynamicAsync(dim, default(Func<int, string>), (_, _) => Task.CompletedTask),
                (configuration, dim, destinations) => configuration.PermitDynamicAsync(dim, _ => "on", (_, _) => Task.CompletedTask,
                    possibleDestinations: destinations)),
            ["PermitDynamicAsync receiving the payload and transition"] = new(
                (configuration, dim) => configuration.PermitDynamicAsync(dim, default(Func<int, string>), (_, _, _) => Task.CompletedTask),
                (configuration, dim, destinations) => configuration.PermitDynamicAsync(dim, _ => "on", (_, _, _) => Task.CompletedTask,
                    possibleDestinations: destinations)),
        };
#pragma warning restore CS8625

        public static TheoryData<string> Methods => [.. Cases.Keys];

        public static TheoryData<string> MethodsWithATrigger => [.. NullTriggerCases.Keys];

        public static TheoryData<string> MethodsWithAPayload =>
            [.. Cases.Keys.Where(method => method.Contains("the payload", StringComparison.Ordinal))];

        public static TheoryData<string> MethodsWithAnUnguardedRegistration =>
        [
            .. Cases.Keys.Where(method =>
                method.StartsWith("Permit", StringComparison.Ordinal) || method.StartsWith("Internal", StringComparison.Ordinal))
            .Where(method => !method.StartsWith("PermitOtherwise", StringComparison.Ordinal))
        ];

        public static TheoryData<string> MethodsWithAFallback =>
            [.. Cases.Keys.Where(method => method.StartsWith("PermitOtherwise", StringComparison.Ordinal))];

        public static TheoryData<string> MethodsWithAFixedDestination => [.. FixedDestinationCases.Keys];

        public static TheoryData<string> DynamicMethods => [.. DynamicCases.Keys];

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
        [MemberData(nameof(MethodsWithAPayload))]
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

        [Theory]
        [MemberData(nameof(MethodsWithAnUnguardedRegistration))]
        public void Should_Throw_When_The_Trigger_Already_Has_A_Registration(string method)
        {
            var (configuration, dim) = CreateDimmableLight();
            configuration.InternalTransition(LightTrigger.Toggle).InternalTransition(LightTrigger.Dim);

            var configure = () => Cases[method].Call.Invoke(configuration, dim);

            configure.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                $"Trigger '{GetTrigger(method)}' already has a registration in state 'Off', so it cannot have an unguarded one as well. " +
                "Give each registration a guard, and use PermitOtherwise for the one that applies when no guard passes.");
        }

        [Theory]
        [MemberData(nameof(MethodsWithAFallback))]
        public void Should_Throw_When_The_Trigger_Already_Has_A_Fallback(string method)
        {
            var (configuration, dim) = CreateDimmableLight();
            Cases[method].Call.Invoke(configuration, dim);

            var configure = () => Cases[method].Call.Invoke(configuration, dim);

            configure.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                $"Trigger '{GetTrigger(method)}' already has a fallback in state 'Off'. Remove one of them.");
        }

        [Theory]
        [MemberData(nameof(MethodsWithAFixedDestination))]
        public void Should_Throw_When_The_Destination_Is_Null(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var configure = () => FixedDestinationCases[method].Invoke(configuration, dim, null);
#pragma warning restore CS8625

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("destinationState");
        }

        [Theory]
        [MemberData(nameof(MethodsWithAFixedDestination))]
        public void Should_Throw_When_The_Destination_Is_The_Source(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();

            var configure = () => FixedDestinationCases[method].Invoke(configuration, dim, "off");

            var exception = configure.ShouldThrow<ArgumentException>();
            exception.ParamName.ShouldBe("destinationState");
            exception.Message.ShouldStartWith("State 'off' cannot permit trigger ");
        }

        [Theory]
        [MemberData(nameof(DynamicMethods))]
        public void Should_Throw_When_The_Destination_Selector_Is_Null(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();

            var configure = () => DynamicCases[method].CallWithNullSelector.Invoke(configuration, dim);

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("destinationSelector");
        }

        [Theory]
        [MemberData(nameof(DynamicMethods))]
        public void Should_Throw_When_The_Possible_Destinations_Are_Empty_Or_Contain_Null(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();

            var configureEmpty = () => DynamicCases[method].CallWithDestinations.Invoke(configuration, dim, []);

            // Passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
            var configureNull = () => DynamicCases[method].CallWithDestinations.Invoke(configuration, dim, ["on", null]);
#pragma warning restore CS8625

            configureEmpty.ShouldThrow<ArgumentException>().ParamName.ShouldBe("possibleDestinations");
            configureNull.ShouldThrow<ArgumentException>().ParamName.ShouldBe("possibleDestinations");
        }

        [Theory]
        [MemberData(nameof(DynamicMethods))]
        public void Should_List_The_Possible_Destinations_In_The_Definition(string method)
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");

            DynamicCases[method].CallWithDestinations.Invoke(machine.Configure("off"), dim, ["on", "broken"]);

            var transition = machine.GetDefinition().States[0].Transitions.ShouldHaveSingleItem();
            transition.Destinations.ShouldBe(["on", "broken"]);
        }

        // Every payload case uses the trigger that has one.
        private static LightTrigger GetTrigger(string method)
        {
            return method.Contains("the payload", StringComparison.Ordinal) ? LightTrigger.Dim : LightTrigger.Toggle;
        }

        private static (StateConfiguration<string, string> Configuration, TriggerWithPayload<string, int> Dim) CreateLightOfStrings()
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");

            return (machine.Configure("off"), dim);
        }

        private delegate void FixedDestinationCase(StateConfiguration<string, string> configuration, TriggerWithPayload<string, int> dim,
            string destination);

        private sealed record DynamicCase(
            Action<StateConfiguration<string, string>, TriggerWithPayload<string, int>> CallWithNullSelector,
            Action<StateConfiguration<string, string>, TriggerWithPayload<string, int>, string[]> CallWithDestinations);

        private sealed record MethodCase(string ActionParameter,
            Func<StateConfiguration<LightState, LightTrigger>, TriggerWithPayload<LightTrigger, int>,
                StateConfiguration<LightState, LightTrigger>> Call,
            Func<StateConfiguration<LightState, LightTrigger>, TriggerWithPayload<LightTrigger, int>,
                StateConfiguration<LightState, LightTrigger>> CallWithNull);
    }
}
