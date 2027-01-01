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

    public class AsyncGuards : StateConfigurationFixture
    {
        // Passes null deliberately in each null case: the argument check is the behaviour under test.
#pragma warning disable CS8625
        private static readonly Dictionary<string, GuardedCase> Cases = new()
        {
            ["PermitIfAsync, async guard"] = new(
                "_ => Task.FromResult(true)", null,
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true)),
                (configuration, _, guardDescription, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true),
                        guardDescription: guardDescription),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, default(Func<CancellationToken, Task<bool>>)),
                null),
            ["PermitIfAsync, async guard, sync action"] = new(
                "_ => Task.FromResult(true)", "() => { }",
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true), () => { }),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true), () => { },
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, default(Func<CancellationToken, Task<bool>>),
                        () => { }),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true), default(Action))),
            ["PermitIfAsync, async guard, async action"] = new(
                "_ => Task.FromResult(true)", "_ => Task.CompletedTask",
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true), _ => Task.CompletedTask),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true), _ => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, default(Func<CancellationToken, Task<bool>>),
                        _ => Task.CompletedTask),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true),
                        default(Func<CancellationToken, Task>))),
            ["PermitIfAsync, sync guard, async action"] = new(
                "() => true", "_ => Task.CompletedTask",
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, () => true, _ => Task.CompletedTask),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, () => true, _ => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, default(Func<bool>), _ => Task.CompletedTask),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, () => true, default(Func<CancellationToken, Task>))),
            ["PermitIfAsync, async guard, sync action, with transition"] = new(
                "_ => Task.FromResult(true)", "_ => { }",
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true), _ => { }),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true), _ => { },
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, default(Func<CancellationToken, Task<bool>>),
                        _ => { }),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true),
                        default(Action<Transition<LightState, LightTrigger>>))),
            ["PermitIfAsync, async guard, async action, with transition"] = new(
                "_ => Task.FromResult(true)", "(_, _) => Task.CompletedTask",
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true),
                        (_, _) => Task.CompletedTask),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true),
                        (_, _) => Task.CompletedTask, guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, default(Func<CancellationToken, Task<bool>>),
                        (_, _) => Task.CompletedTask),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true),
                        default(Func<Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["PermitIfAsync, sync guard, async action, with transition"] = new(
                "() => true", "(_, _) => Task.CompletedTask",
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, () => true, (_, _) => Task.CompletedTask),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, () => true, (_, _) => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, default(Func<bool>), (_, _) => Task.CompletedTask),
                (configuration, _) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, () => true,
                        default(Func<Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["PermitIfAsync, async guard, with payload"] = new(
                "(_, _) => Task.FromResult(true)", null,
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true)),
                (configuration, dim, guardDescription, _) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true), guardDescription: guardDescription),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, default(Func<int, CancellationToken, Task<bool>>)),
                null),
            ["PermitIfAsync, async guard, sync action, with payload"] = new(
                "(_, _) => Task.FromResult(true)", "_ => { }",
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true), _ => { }),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true), _ => { },
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, default(Func<int, CancellationToken, Task<bool>>), _ => { }),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true), default(Action<int>))),
            ["PermitIfAsync, async guard, async action, with payload"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _) => Task.CompletedTask",
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true), (_, _) => Task.CompletedTask),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true), (_, _) => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, default(Func<int, CancellationToken, Task<bool>>),
                        (_, _) => Task.CompletedTask),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true),
                        default(Func<int, CancellationToken, Task>))),
            ["PermitIfAsync, sync guard, async action, with payload"] = new(
                "_ => true", "(_, _) => Task.CompletedTask",
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, _ => true, (_, _) => Task.CompletedTask),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(dim, LightState.On, _ => true, (_, _) => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, default(Func<int, bool>), (_, _) => Task.CompletedTask),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, _ => true, default(Func<int, CancellationToken, Task>))),
            ["PermitIfAsync, async guard, sync action, with payload and transition"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _) => { }",
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true), (_, _) => { }),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true), (_, _) => { },
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, default(Func<int, CancellationToken, Task<bool>>), (_, _) => { }),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true),
                        default(Action<int, Transition<LightState, LightTrigger>>))),
            ["PermitIfAsync, async guard, async action, with payload and transition"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _, _) => Task.CompletedTask",
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true), (_, _, _) => Task.CompletedTask),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true), (_, _, _) => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, default(Func<int, CancellationToken, Task<bool>>),
                        (_, _, _) => Task.CompletedTask),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true),
                        default(Func<int, Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["PermitIfAsync, sync guard, async action, with payload and transition"] = new(
                "_ => true", "(_, _, _) => Task.CompletedTask",
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, _ => true, (_, _, _) => Task.CompletedTask),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.PermitIfAsync(dim, LightState.On, _ => true, (_, _, _) => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, default(Func<int, bool>), (_, _, _) => Task.CompletedTask),
                (configuration, dim) =>
                    configuration.PermitIfAsync(dim, LightState.On, _ => true,
                        default(Func<int, Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["PermitReentryIfAsync, async guard"] = new(
                "_ => Task.FromResult(true)", null,
                (configuration, _) =>
                    configuration.PermitReentryIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true)),
                (configuration, _, guardDescription, _) =>
                    configuration.PermitReentryIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true),
                        guardDescription: guardDescription),
                (configuration, _) =>
                    configuration.PermitReentryIfAsync(LightTrigger.Toggle, default(Func<CancellationToken, Task<bool>>)),
                null),
            ["PermitReentryIfAsync, async guard, with payload"] = new(
                "(_, _) => Task.FromResult(true)", null,
                (configuration, dim) =>
                    configuration.PermitReentryIfAsync(dim, (_, _) => Task.FromResult(true)),
                (configuration, dim, guardDescription, _) =>
                    configuration.PermitReentryIfAsync(dim, (_, _) => Task.FromResult(true), guardDescription: guardDescription),
                (configuration, dim) =>
                    configuration.PermitReentryIfAsync(dim, default(Func<int, CancellationToken, Task<bool>>)),
                null),
            ["InternalTransitionIfAsync, async guard"] = new(
                "_ => Task.FromResult(true)", null,
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true)),
                (configuration, _, guardDescription, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true),
                        guardDescription: guardDescription),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, default(Func<CancellationToken, Task<bool>>)),
                null),
            ["InternalTransitionIfAsync, async guard, sync action"] = new(
                "_ => Task.FromResult(true)", "() => { }",
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true), () => { }),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true), () => { },
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, default(Func<CancellationToken, Task<bool>>),
                        () => { }),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true), default(Action))),
            ["InternalTransitionIfAsync, async guard, async action"] = new(
                "_ => Task.FromResult(true)", "_ => Task.CompletedTask",
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true), _ => Task.CompletedTask),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true), _ => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, default(Func<CancellationToken, Task<bool>>),
                        _ => Task.CompletedTask),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true),
                        default(Func<CancellationToken, Task>))),
            ["InternalTransitionIfAsync, sync guard, async action"] = new(
                "() => true", "_ => Task.CompletedTask",
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, () => true, _ => Task.CompletedTask),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, () => true, _ => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, default(Func<bool>), _ => Task.CompletedTask),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, () => true, default(Func<CancellationToken, Task>))),
            ["InternalTransitionIfAsync, async guard, sync action, with transition"] = new(
                "_ => Task.FromResult(true)", "_ => { }",
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true), _ => { }),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true), _ => { },
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, default(Func<CancellationToken, Task<bool>>), _ => { }),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true),
                        default(Action<Transition<LightState, LightTrigger>>))),
            ["InternalTransitionIfAsync, async guard, async action, with transition"] = new(
                "_ => Task.FromResult(true)", "(_, _) => Task.CompletedTask",
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true),
                        (_, _) => Task.CompletedTask),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true),
                        (_, _) => Task.CompletedTask, guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, default(Func<CancellationToken, Task<bool>>),
                        (_, _) => Task.CompletedTask),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true),
                        default(Func<Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["InternalTransitionIfAsync, sync guard, async action, with transition"] = new(
                "() => true", "(_, _) => Task.CompletedTask",
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, () => true, (_, _) => Task.CompletedTask),
                (configuration, _, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, () => true, (_, _) => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, default(Func<bool>), (_, _) => Task.CompletedTask),
                (configuration, _) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, () => true,
                        default(Func<Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["InternalTransitionIfAsync, async guard, with payload"] = new(
                "(_, _) => Task.FromResult(true)", null,
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true)),
                (configuration, dim, guardDescription, _) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true), guardDescription: guardDescription),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, default(Func<int, CancellationToken, Task<bool>>)),
                null),
            ["InternalTransitionIfAsync, async guard, sync action, with payload"] = new(
                "(_, _) => Task.FromResult(true)", "_ => { }",
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true), _ => { }),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true), _ => { },
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, default(Func<int, CancellationToken, Task<bool>>), _ => { }),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true), default(Action<int>))),
            ["InternalTransitionIfAsync, async guard, async action, with payload"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _) => Task.CompletedTask",
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true), (_, _) => Task.CompletedTask),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true), (_, _) => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, default(Func<int, CancellationToken, Task<bool>>),
                        (_, _) => Task.CompletedTask),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true),
                        default(Func<int, CancellationToken, Task>))),
            ["InternalTransitionIfAsync, sync guard, async action, with payload"] = new(
                "_ => true", "(_, _) => Task.CompletedTask",
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, _ => true, (_, _) => Task.CompletedTask),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(dim, _ => true, (_, _) => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, default(Func<int, bool>), (_, _) => Task.CompletedTask),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, _ => true, default(Func<int, CancellationToken, Task>))),
            ["InternalTransitionIfAsync, async guard, sync action, with payload and transition"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _) => { }",
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true), (_, _) => { }),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true), (_, _) => { },
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, default(Func<int, CancellationToken, Task<bool>>), (_, _) => { }),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true),
                        default(Action<int, Transition<LightState, LightTrigger>>))),
            ["InternalTransitionIfAsync, async guard, async action, with payload and transition"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _, _) => Task.CompletedTask",
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true), (_, _, _) => Task.CompletedTask),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true), (_, _, _) => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, default(Func<int, CancellationToken, Task<bool>>),
                        (_, _, _) => Task.CompletedTask),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true),
                        default(Func<int, Transition<LightState, LightTrigger>, CancellationToken, Task>))),
            ["InternalTransitionIfAsync, sync guard, async action, with payload and transition"] = new(
                "_ => true", "(_, _, _) => Task.CompletedTask",
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, _ => true, (_, _, _) => Task.CompletedTask),
                (configuration, dim, guardDescription, actionDescription) =>
                    configuration.InternalTransitionIfAsync(dim, _ => true, (_, _, _) => Task.CompletedTask,
                        guardDescription: guardDescription, actionDescription: actionDescription),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, default(Func<int, bool>), (_, _, _) => Task.CompletedTask),
                (configuration, dim) =>
                    configuration.InternalTransitionIfAsync(dim, _ => true,
                        default(Func<int, Transition<LightState, LightTrigger>, CancellationToken, Task>))),
        };

        private static readonly Dictionary<string, Action<StateConfiguration<string, string>>> NullTriggerCases = new()
        {
            ["PermitIfAsync, async guard"] = configuration =>
                configuration.PermitIfAsync(default(string), "on", _ => Task.FromResult(true)),
            ["PermitIfAsync, async guard, sync action"] = configuration =>
                configuration.PermitIfAsync(default(string), "on", _ => Task.FromResult(true), () => { }),
            ["PermitIfAsync, async guard, async action"] = configuration =>
                configuration.PermitIfAsync(default(string), "on", _ => Task.FromResult(true), _ => Task.CompletedTask),
            ["PermitIfAsync, sync guard, async action"] = configuration =>
                configuration.PermitIfAsync(default(string), "on", () => true, _ => Task.CompletedTask),
            ["PermitIfAsync, async guard, sync action, with transition"] = configuration =>
                configuration.PermitIfAsync(default(string), "on", _ => Task.FromResult(true), _ => { }),
            ["PermitIfAsync, async guard, async action, with transition"] = configuration =>
                configuration.PermitIfAsync(default(string), "on", _ => Task.FromResult(true), (_, _) => Task.CompletedTask),
            ["PermitIfAsync, sync guard, async action, with transition"] = configuration =>
                configuration.PermitIfAsync(default(string), "on", () => true, (_, _) => Task.CompletedTask),
            ["PermitIfAsync, async guard, with payload"] = configuration =>
                configuration.PermitIfAsync(default(TriggerWithPayload<string, int>), "on", (_, _) => Task.FromResult(true)),
            ["PermitIfAsync, async guard, sync action, with payload"] = configuration =>
                configuration.PermitIfAsync(default(TriggerWithPayload<string, int>), "on", (_, _) => Task.FromResult(true), _ => { }),
            ["PermitIfAsync, async guard, async action, with payload"] = configuration =>
                configuration.PermitIfAsync(default(TriggerWithPayload<string, int>), "on", (_, _) => Task.FromResult(true),
                    (_, _) => Task.CompletedTask),
            ["PermitIfAsync, sync guard, async action, with payload"] = configuration =>
                configuration.PermitIfAsync(default(TriggerWithPayload<string, int>), "on", _ => true, (_, _) => Task.CompletedTask),
            ["PermitIfAsync, async guard, sync action, with payload and transition"] = configuration =>
                configuration.PermitIfAsync(default(TriggerWithPayload<string, int>), "on", (_, _) => Task.FromResult(true),
                    (_, _) => { }),
            ["PermitIfAsync, async guard, async action, with payload and transition"] = configuration =>
                configuration.PermitIfAsync(default(TriggerWithPayload<string, int>), "on", (_, _) => Task.FromResult(true),
                    (_, _, _) => Task.CompletedTask),
            ["PermitIfAsync, sync guard, async action, with payload and transition"] = configuration =>
                configuration.PermitIfAsync(default(TriggerWithPayload<string, int>), "on", _ => true, (_, _, _) => Task.CompletedTask),
            ["PermitReentryIfAsync, async guard"] = configuration =>
                configuration.PermitReentryIfAsync(default(string), _ => Task.FromResult(true)),
            ["PermitReentryIfAsync, async guard, with payload"] = configuration =>
                configuration.PermitReentryIfAsync(default(TriggerWithPayload<string, int>), (_, _) => Task.FromResult(true)),
            ["InternalTransitionIfAsync, async guard"] = configuration =>
                configuration.InternalTransitionIfAsync(default(string), _ => Task.FromResult(true)),
            ["InternalTransitionIfAsync, async guard, sync action"] = configuration =>
                configuration.InternalTransitionIfAsync(default(string), _ => Task.FromResult(true), () => { }),
            ["InternalTransitionIfAsync, async guard, async action"] = configuration =>
                configuration.InternalTransitionIfAsync(default(string), _ => Task.FromResult(true), _ => Task.CompletedTask),
            ["InternalTransitionIfAsync, sync guard, async action"] = configuration =>
                configuration.InternalTransitionIfAsync(default(string), () => true, _ => Task.CompletedTask),
            ["InternalTransitionIfAsync, async guard, sync action, with transition"] = configuration =>
                configuration.InternalTransitionIfAsync(default(string), _ => Task.FromResult(true), _ => { }),
            ["InternalTransitionIfAsync, async guard, async action, with transition"] = configuration =>
                configuration.InternalTransitionIfAsync(default(string), _ => Task.FromResult(true), (_, _) => Task.CompletedTask),
            ["InternalTransitionIfAsync, sync guard, async action, with transition"] = configuration =>
                configuration.InternalTransitionIfAsync(default(string), () => true, (_, _) => Task.CompletedTask),
            ["InternalTransitionIfAsync, async guard, with payload"] = configuration =>
                configuration.InternalTransitionIfAsync(default(TriggerWithPayload<string, int>), (_, _) => Task.FromResult(true)),
            ["InternalTransitionIfAsync, async guard, sync action, with payload"] = configuration =>
                configuration.InternalTransitionIfAsync(default(TriggerWithPayload<string, int>), (_, _) => Task.FromResult(true),
                    _ => { }),
            ["InternalTransitionIfAsync, async guard, async action, with payload"] = configuration =>
                configuration.InternalTransitionIfAsync(default(TriggerWithPayload<string, int>), (_, _) => Task.FromResult(true),
                    (_, _) => Task.CompletedTask),
            ["InternalTransitionIfAsync, sync guard, async action, with payload"] = configuration =>
                configuration.InternalTransitionIfAsync(default(TriggerWithPayload<string, int>), _ => true,
                    (_, _) => Task.CompletedTask),
            ["InternalTransitionIfAsync, async guard, sync action, with payload and transition"] = configuration =>
                configuration.InternalTransitionIfAsync(default(TriggerWithPayload<string, int>), (_, _) => Task.FromResult(true),
                    (_, _) => { }),
            ["InternalTransitionIfAsync, async guard, async action, with payload and transition"] = configuration =>
                configuration.InternalTransitionIfAsync(default(TriggerWithPayload<string, int>), (_, _) => Task.FromResult(true),
                    (_, _, _) => Task.CompletedTask),
            ["InternalTransitionIfAsync, sync guard, async action, with payload and transition"] = configuration =>
                configuration.InternalTransitionIfAsync(default(TriggerWithPayload<string, int>), _ => true,
                    (_, _, _) => Task.CompletedTask),
        };
#pragma warning restore CS8625

        private static readonly Dictionary<string, FixedDestinationCase> FixedDestinationCases = new()
        {
            ["PermitIfAsync, async guard"] = (configuration, _, destination) =>
                configuration.PermitIfAsync("toggle", destination, _ => Task.FromResult(true)),
            ["PermitIfAsync, async guard, sync action"] = (configuration, _, destination) =>
                configuration.PermitIfAsync("toggle", destination, _ => Task.FromResult(true), () => { }),
            ["PermitIfAsync, async guard, async action"] = (configuration, _, destination) =>
                configuration.PermitIfAsync("toggle", destination, _ => Task.FromResult(true), _ => Task.CompletedTask),
            ["PermitIfAsync, sync guard, async action"] = (configuration, _, destination) =>
                configuration.PermitIfAsync("toggle", destination, () => true, _ => Task.CompletedTask),
            ["PermitIfAsync, async guard, sync action, with transition"] = (configuration, _, destination) =>
                configuration.PermitIfAsync("toggle", destination, _ => Task.FromResult(true), _ => { }),
            ["PermitIfAsync, async guard, async action, with transition"] = (configuration, _, destination) =>
                configuration.PermitIfAsync("toggle", destination, _ => Task.FromResult(true), (_, _) => Task.CompletedTask),
            ["PermitIfAsync, sync guard, async action, with transition"] = (configuration, _, destination) =>
                configuration.PermitIfAsync("toggle", destination, () => true, (_, _) => Task.CompletedTask),
            ["PermitIfAsync, async guard, with payload"] = (configuration, dim, destination) =>
                configuration.PermitIfAsync(dim, destination, (_, _) => Task.FromResult(true)),
            ["PermitIfAsync, async guard, sync action, with payload"] = (configuration, dim, destination) =>
                configuration.PermitIfAsync(dim, destination, (_, _) => Task.FromResult(true), _ => { }),
            ["PermitIfAsync, async guard, async action, with payload"] = (configuration, dim, destination) =>
                configuration.PermitIfAsync(dim, destination, (_, _) => Task.FromResult(true), (_, _) => Task.CompletedTask),
            ["PermitIfAsync, sync guard, async action, with payload"] = (configuration, dim, destination) =>
                configuration.PermitIfAsync(dim, destination, _ => true, (_, _) => Task.CompletedTask),
            ["PermitIfAsync, async guard, sync action, with payload and transition"] = (configuration, dim, destination) =>
                configuration.PermitIfAsync(dim, destination, (_, _) => Task.FromResult(true), (_, _) => { }),
            ["PermitIfAsync, async guard, async action, with payload and transition"] = (configuration, dim, destination) =>
                configuration.PermitIfAsync(dim, destination, (_, _) => Task.FromResult(true), (_, _, _) => Task.CompletedTask),
            ["PermitIfAsync, sync guard, async action, with payload and transition"] = (configuration, dim, destination) =>
                configuration.PermitIfAsync(dim, destination, _ => true, (_, _, _) => Task.CompletedTask),
        };

        public static TheoryData<string> Methods => [.. Cases.Keys];

        public static TheoryData<string> MethodsWithAnAction =>
            [.. Cases.Where(item => item.Value.ActionText is not null).Select(item => item.Key)];

        public static TheoryData<string> MethodsWithAPayload =>
            [.. Cases.Keys.Where(method => method.Contains("payload", StringComparison.Ordinal))];

        public static TheoryData<string> MethodsWithAnAsyncGuard =>
            [.. Cases.Keys.Where(method => method.Contains(", async guard", StringComparison.Ordinal))];

        public static TheoryData<string> MethodsWithASynchronousGuard =>
            [.. Cases.Keys.Where(method => method.Contains(", sync guard", StringComparison.Ordinal))];

        public static TheoryData<string> MethodsWithAFixedDestination => [.. FixedDestinationCases.Keys];

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_The_Trigger_Is_Null(string method)
        {
            var configuration = new StateMachine<string, string>("off").Configure("off");

            var configure = () => NullTriggerCases[method].Invoke(configuration);

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_The_Guard_Is_Null(string method)
        {
            var (configuration, dim) = CreateDimmableLight();

            var configure = () => Cases[method].CallWithNullGuard.Invoke(configuration, dim);

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guard");
        }

        [Theory]
        [MemberData(nameof(MethodsWithAnAction))]
        public void Should_Throw_When_The_Action_Is_Null(string method)
        {
            var (configuration, dim) = CreateDimmableLight();

            var configure = () => Cases[method].CallWithNullAction?.Invoke(configuration, dim);

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBeOneOf("transitionAction", "internalAction");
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

            configure.ShouldThrow<ArgumentException>().ParamName.ShouldBe("destinationState");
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
        public void Should_Throw_When_The_Trigger_Has_An_Unguarded_Registration(string method)
        {
            var (configuration, dim) = CreateDimmableLight();
            configuration.InternalTransition(LightTrigger.Toggle).InternalTransition(LightTrigger.Dim);

            var configure = () => Cases[method].Call.Invoke(configuration, dim);

            configure.ShouldThrow<InvalidOperationException>().Message.ShouldContain("has an unguarded registration in state 'Off'");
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
        [MemberData(nameof(Methods))]
        public void Should_Describe_The_Guard_And_The_Action_By_Their_Source_Text(string method)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            Cases[method].Call.Invoke(machine.Configure(LightState.Off), dim);

            var transition = machine.GetDefinition().States[0].Transitions.ShouldHaveSingleItem();
            (transition.Guard?.Description).ShouldBe(Cases[method].GuardText);
            (transition.Action?.Description).ShouldBe(Cases[method].ActionText);
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Not_Swap_The_Descriptions(string method)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            Cases[method].CallWithDescriptions.Invoke(machine.Configure(LightState.Off), dim, "the guard", "the action");

            var transition = machine.GetDefinition().States[0].Transitions.ShouldHaveSingleItem();
            (transition.Guard?.Description).ShouldBe("the guard");
            (transition.Action?.Description ?? "the action").ShouldBe("the action");
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_The_Guard_Description_Is_Blank(string method)
        {
            var (configuration, dim) = CreateDimmableLight();

            var configure = () => Cases[method].CallWithDescriptions.Invoke(configuration, dim, " ", "the action");

            configure.ShouldThrow<ArgumentException>().ParamName.ShouldBe("guardDescription");
        }

        [Theory]
        [MemberData(nameof(MethodsWithAnAction))]
        public void Should_Throw_When_The_Action_Description_Is_Blank(string method)
        {
            var (configuration, dim) = CreateDimmableLight();

            var configure = () => Cases[method].CallWithDescriptions.Invoke(configuration, dim, "the guard", " ");

            configure.ShouldThrow<ArgumentException>().ParamName.ShouldBe("actionDescription");
        }

        [Theory]
        [MemberData(nameof(MethodsWithAnAsyncGuard))]
        public void Should_Throw_And_Add_Nothing_While_Trigger_Evaluations_Has_A_Subscriber(string method)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            var configuration = machine.Configure(LightState.Off);
            var subscription = machine.TriggerEvaluations.Subscribe(_ => { });

            var configure = () => Cases[method].Call.Invoke(configuration, dim);

            configure.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                $"Trigger '{GetTrigger(method)}' cannot have an async guard in state 'Off' while TriggerEvaluations has a subscriber: " +
                "the stream runs guards without waiting for them. " +
                "End the subscription, and call EvaluateTriggersAsync after FireAsync instead.");

            machine.GetDefinition().States[0].Transitions.ShouldBeEmpty();
            subscription.Dispose();
            configure.ShouldNotThrow();
        }

        [Theory]
        [MemberData(nameof(MethodsWithASynchronousGuard))]
        public void Should_Accept_A_Synchronous_Guard_While_Trigger_Evaluations_Has_A_Subscriber(string method)
        {
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            var configuration = machine.Configure(LightState.Off);
            using var subscription = machine.TriggerEvaluations.Subscribe(_ => { });

            Cases[method].Call.Invoke(configuration, dim);

            machine.GetDefinition().States[0].Transitions.ShouldHaveSingleItem();
        }

        private delegate void FixedDestinationCase(StateConfiguration<string, string> configuration, TriggerWithPayload<string, int> dim,
            string destination);

        private delegate StateConfiguration<LightState, LightTrigger> GuardedCall(
            StateConfiguration<LightState, LightTrigger> configuration, TriggerWithPayload<LightTrigger, int> dim);

        private delegate StateConfiguration<LightState, LightTrigger> DescribedCall(
            StateConfiguration<LightState, LightTrigger> configuration, TriggerWithPayload<LightTrigger, int> dim,
            string guardDescription, string actionDescription);

        private sealed record GuardedCase(string GuardText, string? ActionText, GuardedCall Call, DescribedCall CallWithDescriptions,
            GuardedCall CallWithNullGuard, GuardedCall? CallWithNullAction);
    }

    public class AsyncDestinations : StateConfigurationFixture
    {
        private static readonly Dictionary<string, DynamicCase> Cases = new()
        {
            ["PermitDynamicAsync, async destination"] = new(
                null, null,
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Trigger, arguments.SelectorAsync, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Trigger, _ => Task.FromResult("on"))),
            ["PermitDynamicAsync, async destination, sync action"] = new(
                null, "() => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Trigger, arguments.SelectorAsync, arguments.Action,
                        arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Trigger, _ => Task.FromResult("on"), () => { })),
            ["PermitDynamicAsync, async destination, async action"] = new(
                null, "_ => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Trigger, arguments.SelectorAsync, arguments.ActionAsync,
                        arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Trigger, _ => Task.FromResult("on"), _ => Task.CompletedTask)),
            ["PermitDynamicAsync, async destination, sync action, with transition"] = new(
                null, "_ => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Trigger, arguments.SelectorAsync, arguments.TransitionAction,
                        arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Trigger, _ => Task.FromResult("on"), _ => { })),
            ["PermitDynamicAsync, async destination, async action, with transition"] = new(
                null, "(_, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Trigger, arguments.SelectorAsync, arguments.TransitionActionAsync,
                        arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Trigger, _ => Task.FromResult("on"), (_, _) => Task.CompletedTask)),
            ["PermitDynamicAsync, async destination, with payload"] = new(
                null, null,
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Dim, (_, _) => Task.FromResult("on"))),
            ["PermitDynamicAsync, async destination, sync action, with payload"] = new(
                null, "_ => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadAction,
                        arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Dim, (_, _) => Task.FromResult("on"), _ => { })),
            ["PermitDynamicAsync, async destination, async action, with payload"] = new(
                null, "(_, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadActionAsync,
                        arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Dim, (_, _) => Task.FromResult("on"), (_, _) => Task.CompletedTask)),
            ["PermitDynamicAsync, async destination, sync action, with payload and transition"] = new(
                null, "(_, _) => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadTransitionAction,
                        arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Dim, (_, _) => Task.FromResult("on"), (_, _) => { })),
            ["PermitDynamicAsync, async destination, async action, with payload and transition"] = new(
                null, "(_, _, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Dim, arguments.PayloadSelectorAsync,
                        arguments.PayloadTransitionActionAsync, arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicAsync(arguments.Dim, (_, _) => Task.FromResult("on"), (_, _, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, async guard, async destination"] = new(
                "_ => Task.FromResult(true)", null,
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.SelectorAsync, arguments.GuardAsync,
                        arguments.GuardDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, _ => Task.FromResult("on"), _ => Task.FromResult(true))),
            ["PermitDynamicIfAsync, async guard, sync destination"] = new(
                "_ => Task.FromResult(true)", null,
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.Selector, arguments.GuardAsync,
                        arguments.GuardDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, () => "on", _ => Task.FromResult(true))),
            ["PermitDynamicIfAsync, sync guard, async destination"] = new(
                "() => true", null,
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.SelectorAsync, arguments.Guard,
                        arguments.GuardDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, _ => Task.FromResult("on"), () => true)),
            ["PermitDynamicIfAsync, async guard, async destination, sync action"] = new(
                "_ => Task.FromResult(true)", "() => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.SelectorAsync, arguments.GuardAsync,
                        arguments.Action, arguments.GuardDescription, arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, _ => Task.FromResult("on"), _ => Task.FromResult(true),
                        () => { })),
            ["PermitDynamicIfAsync, async guard, async destination, async action"] = new(
                "_ => Task.FromResult(true)", "_ => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.SelectorAsync, arguments.GuardAsync,
                        arguments.ActionAsync, arguments.GuardDescription, arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, _ => Task.FromResult("on"), _ => Task.FromResult(true),
                        _ => Task.CompletedTask)),
            ["PermitDynamicIfAsync, async guard, sync destination, sync action"] = new(
                "_ => Task.FromResult(true)", "() => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.Selector, arguments.GuardAsync, arguments.Action,
                        arguments.GuardDescription, arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, () => "on", _ => Task.FromResult(true), () => { })),
            ["PermitDynamicIfAsync, async guard, sync destination, async action"] = new(
                "_ => Task.FromResult(true)", "_ => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.Selector, arguments.GuardAsync,
                        arguments.ActionAsync, arguments.GuardDescription, arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, () => "on", _ => Task.FromResult(true),
                        _ => Task.CompletedTask)),
            ["PermitDynamicIfAsync, sync guard, async destination, sync action"] = new(
                "() => true", "() => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.SelectorAsync, arguments.Guard, arguments.Action,
                        arguments.GuardDescription, arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, _ => Task.FromResult("on"), () => true, () => { })),
            ["PermitDynamicIfAsync, sync guard, async destination, async action"] = new(
                "() => true", "_ => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.SelectorAsync, arguments.Guard,
                        arguments.ActionAsync, arguments.GuardDescription, arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, _ => Task.FromResult("on"), () => true,
                        _ => Task.CompletedTask)),
            ["PermitDynamicIfAsync, sync guard, sync destination, async action"] = new(
                "() => true", "_ => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.Selector, arguments.Guard, arguments.ActionAsync,
                        arguments.GuardDescription, arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, () => "on", () => true, _ => Task.CompletedTask)),
            ["PermitDynamicIfAsync, async guard, async destination, sync action, with transition"] = new(
                "_ => Task.FromResult(true)", "_ => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.SelectorAsync, arguments.GuardAsync,
                        arguments.TransitionAction, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, _ => Task.FromResult("on"), _ => Task.FromResult(true),
                        _ => { })),
            ["PermitDynamicIfAsync, async guard, async destination, async action, with transition"] = new(
                "_ => Task.FromResult(true)", "(_, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.SelectorAsync, arguments.GuardAsync,
                        arguments.TransitionActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, _ => Task.FromResult("on"), _ => Task.FromResult(true),
                        (_, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, async guard, sync destination, sync action, with transition"] = new(
                "_ => Task.FromResult(true)", "_ => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.Selector, arguments.GuardAsync,
                        arguments.TransitionAction, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, () => "on", _ => Task.FromResult(true), _ => { })),
            ["PermitDynamicIfAsync, async guard, sync destination, async action, with transition"] = new(
                "_ => Task.FromResult(true)", "(_, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.Selector, arguments.GuardAsync,
                        arguments.TransitionActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, () => "on", _ => Task.FromResult(true),
                        (_, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, sync guard, async destination, sync action, with transition"] = new(
                "() => true", "_ => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.SelectorAsync, arguments.Guard,
                        arguments.TransitionAction, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, _ => Task.FromResult("on"), () => true, _ => { })),
            ["PermitDynamicIfAsync, sync guard, async destination, async action, with transition"] = new(
                "() => true", "(_, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.SelectorAsync, arguments.Guard,
                        arguments.TransitionActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, _ => Task.FromResult("on"), () => true,
                        (_, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, sync guard, sync destination, async action, with transition"] = new(
                "() => true", "(_, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, arguments.Selector, arguments.Guard,
                        arguments.TransitionActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Trigger, () => "on", () => true, (_, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, async guard, async destination, with payload"] = new(
                "(_, _) => Task.FromResult(true)", null,
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadGuardAsync,
                        arguments.GuardDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, (_, _) => Task.FromResult("on"), (_, _) => Task.FromResult(true))),
            ["PermitDynamicIfAsync, async guard, sync destination, with payload"] = new(
                "(_, _) => Task.FromResult(true)", null,
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelector, arguments.PayloadGuardAsync,
                        arguments.GuardDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, _ => "on", (_, _) => Task.FromResult(true))),
            ["PermitDynamicIfAsync, sync guard, async destination, with payload"] = new(
                "_ => true", null,
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadGuard,
                        arguments.GuardDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, (_, _) => Task.FromResult("on"), _ => true)),
            ["PermitDynamicIfAsync, async guard, async destination, sync action, with payload"] = new(
                "(_, _) => Task.FromResult(true)", "_ => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadGuardAsync,
                        arguments.PayloadAction, arguments.GuardDescription, arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, (_, _) => Task.FromResult("on"), (_, _) => Task.FromResult(true),
                        _ => { })),
            ["PermitDynamicIfAsync, async guard, async destination, async action, with payload"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadGuardAsync,
                        arguments.PayloadActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, (_, _) => Task.FromResult("on"), (_, _) => Task.FromResult(true),
                        (_, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, async guard, sync destination, sync action, with payload"] = new(
                "(_, _) => Task.FromResult(true)", "_ => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelector, arguments.PayloadGuardAsync,
                        arguments.PayloadAction, arguments.GuardDescription, arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, _ => "on", (_, _) => Task.FromResult(true), _ => { })),
            ["PermitDynamicIfAsync, async guard, sync destination, async action, with payload"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelector, arguments.PayloadGuardAsync,
                        arguments.PayloadActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, _ => "on", (_, _) => Task.FromResult(true),
                        (_, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, sync guard, async destination, sync action, with payload"] = new(
                "_ => true", "_ => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadGuard,
                        arguments.PayloadAction, arguments.GuardDescription, arguments.ActionDescription, arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, (_, _) => Task.FromResult("on"), _ => true, _ => { })),
            ["PermitDynamicIfAsync, sync guard, async destination, async action, with payload"] = new(
                "_ => true", "(_, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadGuard,
                        arguments.PayloadActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, (_, _) => Task.FromResult("on"), _ => true,
                        (_, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, sync guard, sync destination, async action, with payload"] = new(
                "_ => true", "(_, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelector, arguments.PayloadGuard,
                        arguments.PayloadActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, _ => "on", _ => true, (_, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, async guard, async destination, sync action, with payload and transition"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _) => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadGuardAsync,
                        arguments.PayloadTransitionAction, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, (_, _) => Task.FromResult("on"), (_, _) => Task.FromResult(true),
                        (_, _) => { })),
            ["PermitDynamicIfAsync, async guard, async destination, async action, with payload and transition"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadGuardAsync,
                        arguments.PayloadTransitionActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, (_, _) => Task.FromResult("on"), (_, _) => Task.FromResult(true),
                        (_, _, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, async guard, sync destination, sync action, with payload and transition"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _) => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelector, arguments.PayloadGuardAsync,
                        arguments.PayloadTransitionAction, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, _ => "on", (_, _) => Task.FromResult(true), (_, _) => { })),
            ["PermitDynamicIfAsync, async guard, sync destination, async action, with payload and transition"] = new(
                "(_, _) => Task.FromResult(true)", "(_, _, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelector, arguments.PayloadGuardAsync,
                        arguments.PayloadTransitionActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, _ => "on", (_, _) => Task.FromResult(true),
                        (_, _, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, sync guard, async destination, sync action, with payload and transition"] = new(
                "_ => true", "(_, _) => { }",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadGuard,
                        arguments.PayloadTransitionAction, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, (_, _) => Task.FromResult("on"), _ => true, (_, _) => { })),
            ["PermitDynamicIfAsync, sync guard, async destination, async action, with payload and transition"] = new(
                "_ => true", "(_, _, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelectorAsync, arguments.PayloadGuard,
                        arguments.PayloadTransitionActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, (_, _) => Task.FromResult("on"), _ => true,
                        (_, _, _) => Task.CompletedTask)),
            ["PermitDynamicIfAsync, sync guard, sync destination, async action, with payload and transition"] = new(
                "_ => true", "(_, _, _) => Task.CompletedTask",
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, arguments.PayloadSelector, arguments.PayloadGuard,
                        arguments.PayloadTransitionActionAsync, arguments.GuardDescription, arguments.ActionDescription,
                        arguments.PossibleDestinations),
                (configuration, arguments) =>
                    configuration.PermitDynamicIfAsync(arguments.Dim, _ => "on", _ => true, (_, _, _) => Task.CompletedTask)),
        };

        public static TheoryData<string> Methods => [.. Cases.Keys];

        public static TheoryData<string> MethodsWithAGuard =>
            [.. Cases.Where(item => item.Value.GuardText is not null).Select(item => item.Key)];

        public static TheoryData<string> MethodsWithAnAction =>
            [.. Cases.Where(item => item.Value.ActionText is not null).Select(item => item.Key)];

        public static TheoryData<string> MethodsWithAPayload =>
            [.. Cases.Keys.Where(method => method.Contains("payload", StringComparison.Ordinal))];

        public static TheoryData<string> MethodsWithAnAsyncGuard =>
            [.. Cases.Keys.Where(method => method.Contains(", async guard", StringComparison.Ordinal))];

        public static TheoryData<string> MethodsWithoutAnAsyncGuard =>
            [.. Cases.Keys.Where(method => !method.Contains(", async guard", StringComparison.Ordinal))];

        // Each of these passes null deliberately: the argument check is the behaviour under test.
#pragma warning disable CS8625
        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_The_Trigger_Is_Null(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();
            var arguments = new DynamicArguments(dim) { Trigger = null, Dim = null };

            var configure = () => Cases[method].Call.Invoke(configuration, arguments);

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("trigger");
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_The_Destination_Selector_Is_Null(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();

            var arguments = new DynamicArguments(dim)
            {
                Selector = null,
                SelectorAsync = null,
                PayloadSelector = null,
                PayloadSelectorAsync = null
            };

            var configure = () => Cases[method].Call.Invoke(configuration, arguments);

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("destinationSelector");
        }

        [Theory]
        [MemberData(nameof(MethodsWithAGuard))]
        public void Should_Throw_When_The_Guard_Is_Null(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();

            var arguments = new DynamicArguments(dim)
            {
                Guard = null,
                GuardAsync = null,
                PayloadGuard = null,
                PayloadGuardAsync = null
            };

            var configure = () => Cases[method].Call.Invoke(configuration, arguments);

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("guard");
        }

        [Theory]
        [MemberData(nameof(MethodsWithAnAction))]
        public void Should_Throw_When_The_Action_Is_Null(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();

            var arguments = new DynamicArguments(dim)
            {
                Action = null,
                ActionAsync = null,
                TransitionAction = null,
                TransitionActionAsync = null,
                PayloadAction = null,
                PayloadActionAsync = null,
                PayloadTransitionAction = null,
                PayloadTransitionActionAsync = null
            };

            var configure = () => Cases[method].Call.Invoke(configuration, arguments);

            configure.ShouldThrow<ArgumentNullException>().ParamName.ShouldBe("transitionAction");
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_The_Possible_Destinations_Are_Empty_Or_Contain_Null(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();
            var empty = new DynamicArguments(dim) { PossibleDestinations = [] };
            var withNull = new DynamicArguments(dim) { PossibleDestinations = ["on", null] };

            var configureEmpty = () => Cases[method].Call.Invoke(configuration, empty);
            var configureNull = () => Cases[method].Call.Invoke(configuration, withNull);

            configureEmpty.ShouldThrow<ArgumentException>().ParamName.ShouldBe("possibleDestinations");
            configureNull.ShouldThrow<ArgumentException>().ParamName.ShouldBe("possibleDestinations");
        }
#pragma warning restore CS8625

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_List_The_Possible_Destinations_In_The_Definition(string method)
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");
            var arguments = new DynamicArguments(dim) { PossibleDestinations = ["on", "broken"] };

            Cases[method].Call.Invoke(machine.Configure("off"), arguments);

            var transition = machine.GetDefinition().States[0].Transitions.ShouldHaveSingleItem();
            transition.IsDynamic.ShouldBeTrue();
            transition.Destinations.ShouldBe(["on", "broken"]);
        }

        [Theory]
        [MemberData(nameof(MethodsWithAPayload))]
        public void Should_Throw_When_The_Machine_Does_Not_Declare_The_Payload_Type(string method)
        {
            var (_, dim) = CreateLightOfStrings();
            var configuration = new StateMachine<string, string>("off").Configure("off");

            var configure = () => Cases[method].Call.Invoke(configuration, new DynamicArguments(dim));

            configure.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'dim' is registered in state 'off' with a payload of type 'Int32', but it has no payload type on this machine. " +
                "Declare it with SetTriggerPayload<Int32>(dim). (Parameter 'trigger')");
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_The_Trigger_Has_An_Unguarded_Registration(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();
            configuration.InternalTransition("toggle").InternalTransition("dim");

            var configure = () => Cases[method].Call.Invoke(configuration, new DynamicArguments(dim));

            configure.ShouldThrow<InvalidOperationException>().Message.ShouldContain("unguarded");
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_Configuration_Is_Closed(string method)
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");
            var configuration = machine.Configure("off").Permit("switch on", "on");
            machine.Fire("switch on");

            var configure = () => Cases[method].Call.Invoke(configuration, new DynamicArguments(dim));

            configure.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                "State 'off' cannot be configured: configuration closed when the first trigger was fired. " +
                "Configure every state before firing.");
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Return_The_Same_Configuration(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();

            var returned = Cases[method].Call.Invoke(configuration, new DynamicArguments(dim));

            returned.ShouldBeSameAs(configuration);
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Describe_The_Guard_And_The_Action_By_Their_Source_Text(string method)
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");

            Cases[method].CallWithLambdas.Invoke(machine.Configure("off"), new DynamicArguments(dim));

            var transition = machine.GetDefinition().States[0].Transitions.ShouldHaveSingleItem();
            (transition.Guard?.Description).ShouldBe(Cases[method].GuardText);
            (transition.Action?.Description).ShouldBe(Cases[method].ActionText);
            transition.Destinations.ShouldBeEmpty();
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Not_Swap_The_Descriptions(string method)
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");

            Cases[method].Call.Invoke(machine.Configure("off"), new DynamicArguments(dim));

            var transition = machine.GetDefinition().States[0].Transitions.ShouldHaveSingleItem();
            (transition.Guard?.Description ?? "the guard").ShouldBe("the guard");
            (transition.Action?.Description ?? "the action").ShouldBe("the action");
        }

        [Theory]
        [MemberData(nameof(MethodsWithAGuard))]
        public void Should_Throw_When_The_Guard_Description_Is_Blank(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();
            var arguments = new DynamicArguments(dim) { GuardDescription = " " };

            var configure = () => Cases[method].Call.Invoke(configuration, arguments);

            configure.ShouldThrow<ArgumentException>().ParamName.ShouldBe("guardDescription");
        }

        [Theory]
        [MemberData(nameof(MethodsWithAnAction))]
        public void Should_Throw_When_The_Action_Description_Is_Blank(string method)
        {
            var (configuration, dim) = CreateLightOfStrings();
            var arguments = new DynamicArguments(dim) { ActionDescription = " " };

            var configure = () => Cases[method].Call.Invoke(configuration, arguments);

            configure.ShouldThrow<ArgumentException>().ParamName.ShouldBe("actionDescription");
        }

        [Theory]
        [MemberData(nameof(MethodsWithAnAsyncGuard))]
        public void Should_Throw_When_The_Guard_Is_Async_And_Trigger_Evaluations_Has_A_Subscriber(string method)
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");
            var configuration = machine.Configure("off");
            using var subscription = machine.TriggerEvaluations.Subscribe(_ => { });

            var configure = () => Cases[method].Call.Invoke(configuration, new DynamicArguments(dim));

            configure.ShouldThrow<InvalidOperationException>().Message.ShouldContain("cannot have an async guard in state 'off'");
            machine.GetDefinition().States[0].Transitions.ShouldBeEmpty();
        }

        [Theory]
        [MemberData(nameof(MethodsWithoutAnAsyncGuard))]
        public void Should_Accept_An_Async_Destination_While_Trigger_Evaluations_Has_A_Subscriber(string method)
        {
            var machine = new StateMachine<string, string>("off");
            var dim = machine.SetTriggerPayload<int>("dim");
            var configuration = machine.Configure("off");
            using var subscription = machine.TriggerEvaluations.Subscribe(_ => { });

            Cases[method].Call.Invoke(configuration, new DynamicArguments(dim));

            machine.GetDefinition().States[0].Transitions.ShouldHaveSingleItem();
        }

        private delegate StateConfiguration<string, string> DynamicCall(StateConfiguration<string, string> configuration,
            DynamicArguments arguments);

        private sealed record DynamicCase(string? GuardText, string? ActionText, DynamicCall Call, DynamicCall CallWithLambdas);

        // One valid argument for every parameter the overloads have, so that a test can replace the one it is about.
        private sealed class DynamicArguments(TriggerWithPayload<string, int> dim)
        {
            public string Trigger { get; init; } = "toggle";

            public TriggerWithPayload<string, int> Dim { get; init; } = dim;

            public Func<string> Selector { get; init; } = () => "on";

            public Func<CancellationToken, Task<string>> SelectorAsync { get; init; } = _ => Task.FromResult("on");

            public Func<int, string> PayloadSelector { get; init; } = _ => "on";

            public Func<int, CancellationToken, Task<string>> PayloadSelectorAsync { get; init; } = (_, _) => Task.FromResult("on");

            public Func<bool> Guard { get; init; } = () => true;

            public Func<CancellationToken, Task<bool>> GuardAsync { get; init; } = _ => Task.FromResult(true);

            public Func<int, bool> PayloadGuard { get; init; } = _ => true;

            public Func<int, CancellationToken, Task<bool>> PayloadGuardAsync { get; init; } = (_, _) => Task.FromResult(true);

            public Action Action { get; init; } = () => { };

            public Func<CancellationToken, Task> ActionAsync { get; init; } = _ => Task.CompletedTask;

            public Action<Transition<string, string>> TransitionAction { get; init; } = _ => { };

            public Func<Transition<string, string>, CancellationToken, Task> TransitionActionAsync { get; init; } =
                (_, _) => Task.CompletedTask;

            public Action<int> PayloadAction { get; init; } = _ => { };

            public Func<int, CancellationToken, Task> PayloadActionAsync { get; init; } = (_, _) => Task.CompletedTask;

            public Action<int, Transition<string, string>> PayloadTransitionAction { get; init; } = (_, _) => { };

            public Func<int, Transition<string, string>, CancellationToken, Task> PayloadTransitionActionAsync { get; init; } =
                (_, _, _) => Task.CompletedTask;

            public string GuardDescription { get; init; } = "the guard";

            public string ActionDescription { get; init; } = "the action";

            public string[]? PossibleDestinations { get; init; }
        }
    }

    // Every payload case uses the trigger that has one.
    private static LightTrigger GetTrigger(string method)
    {
        return method.Contains("payload", StringComparison.Ordinal) ? LightTrigger.Dim : LightTrigger.Toggle;
    }

    private static (StateConfiguration<string, string> Configuration, TriggerWithPayload<string, int> Dim) CreateLightOfStrings()
    {
        var machine = new StateMachine<string, string>("off");
        var dim = machine.SetTriggerPayload<int>("dim");

        return (machine.Configure("off"), dim);
    }
}
