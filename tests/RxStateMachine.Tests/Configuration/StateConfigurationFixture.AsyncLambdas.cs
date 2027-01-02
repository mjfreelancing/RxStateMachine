using RxStateMachine.Configuration;
using RxStateMachine.Transitions;
using RxStateMachine.Triggers;
using Shouldly;

namespace RxStateMachine.Tests.Configuration;

// Every configuration method that takes a synchronous action, which an async lambda or an async void method also fits.
public partial class StateConfigurationFixture
{
    public class AsyncLambdas : StateConfigurationFixture
    {
        private const string Description = "save the light";

        private static readonly ActionSet AsyncLambdaActions = new(async () => await Task.Yield(), async _ => await Task.Yield(),
            async _ => await Task.Yield(), async (_, _) => await Task.Yield());

        private static readonly ActionSet AsyncVoidMethods = new(Save, Save, Save, Save);

        private static readonly ActionSet ThrowingActions = new(() => throw new NotSupportedException(),
            _ => throw new NotSupportedException(), _ => throw new NotSupportedException(), (_, _) => throw new NotSupportedException());

        private static readonly ActionSet DiscardedTasks = new(() => Task.Delay(0), _ => Task.Delay(0), _ => Task.Delay(0),
            (_, _) => Task.Delay(0));

        private static readonly Dictionary<string, ActionCase> Cases = new()
        {
            ["Permit"] = new("Trigger 'Toggle' in state 'Off'", "PermitAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.Permit(LightTrigger.Toggle, LightState.On, actions.Plain, actionDescription: Description)),
            ["Permit receiving the transition"] = new("Trigger 'Toggle' in state 'Off'", "PermitAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.Permit(LightTrigger.Toggle, LightState.On, actions.WithTransition, actionDescription: Description)),
            ["Permit receiving the payload"] = new("Trigger 'Dim' in state 'Off'", "PermitAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.Permit(dim, LightState.On, actions.WithPayload, actionDescription: Description)),
            ["Permit receiving the payload and transition"] = new("Trigger 'Dim' in state 'Off'", "PermitAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.Permit(dim, LightState.On, actions.WithPayloadAndTransition, actionDescription: Description)),
            ["PermitIf"] = new("Trigger 'Toggle' in state 'Off'", "PermitIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitIf(LightTrigger.Toggle, LightState.On, () => true, actions.Plain, actionDescription: Description)),
            ["PermitIf receiving the transition"] = new("Trigger 'Toggle' in state 'Off'", "PermitIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitIf(LightTrigger.Toggle, LightState.On, () => true,
                        actions.WithTransition, actionDescription: Description)),
            ["PermitIf receiving the payload"] = new("Trigger 'Dim' in state 'Off'", "PermitIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitIf(dim, LightState.On, _ => true, actions.WithPayload, actionDescription: Description)),
            ["PermitIf receiving the payload and transition"] = new("Trigger 'Dim' in state 'Off'", "PermitIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitIf(dim, LightState.On, _ => true,
                        actions.WithPayloadAndTransition, actionDescription: Description)),
            ["PermitOtherwise"] = new("Trigger 'Toggle' in state 'Off'", "PermitOtherwiseAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitOtherwise(LightTrigger.Toggle, LightState.On, actions.Plain, actionDescription: Description)),
            ["PermitOtherwise receiving the transition"] = new(
                "Trigger 'Toggle' in state 'Off'", "PermitOtherwiseAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitOtherwise(LightTrigger.Toggle, LightState.On,
                        actions.WithTransition, actionDescription: Description)),
            ["PermitOtherwise receiving the payload"] = new("Trigger 'Dim' in state 'Off'", "PermitOtherwiseAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitOtherwise(dim, LightState.On, actions.WithPayload, actionDescription: Description)),
            ["PermitOtherwise receiving the payload and transition"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitOtherwiseAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitOtherwise(dim, LightState.On, actions.WithPayloadAndTransition, actionDescription: Description)),
            ["InternalTransition"] = new("Trigger 'Toggle' in state 'Off'", "InternalTransitionAsync", "internalAction",
                (configuration, _, actions) =>
                    configuration.InternalTransition(LightTrigger.Toggle, actions.Plain, actionDescription: Description)),
            ["InternalTransition receiving the transition"] = new(
                "Trigger 'Toggle' in state 'Off'", "InternalTransitionAsync", "internalAction",
                (configuration, _, actions) =>
                    configuration.InternalTransition(LightTrigger.Toggle, actions.WithTransition, actionDescription: Description)),
            ["InternalTransition receiving the payload"] = new("Trigger 'Dim' in state 'Off'", "InternalTransitionAsync", "internalAction",
                (configuration, dim, actions) =>
                    configuration.InternalTransition(dim, actions.WithPayload, actionDescription: Description)),
            ["InternalTransition receiving the payload and transition"] = new(
                "Trigger 'Dim' in state 'Off'", "InternalTransitionAsync", "internalAction",
                (configuration, dim, actions) =>
                    configuration.InternalTransition(dim, actions.WithPayloadAndTransition, actionDescription: Description)),
            ["InternalTransitionIf"] = new("Trigger 'Toggle' in state 'Off'", "InternalTransitionIfAsync", "internalAction",
                (configuration, _, actions) =>
                    configuration.InternalTransitionIf(LightTrigger.Toggle, () => true, actions.Plain, actionDescription: Description)),
            ["InternalTransitionIf receiving the transition"] = new(
                "Trigger 'Toggle' in state 'Off'", "InternalTransitionIfAsync", "internalAction",
                (configuration, _, actions) =>
                    configuration.InternalTransitionIf(LightTrigger.Toggle, () => true,
                        actions.WithTransition, actionDescription: Description)),
            ["InternalTransitionIf receiving the payload"] = new(
                "Trigger 'Dim' in state 'Off'", "InternalTransitionIfAsync", "internalAction",
                (configuration, dim, actions) =>
                    configuration.InternalTransitionIf(dim, _ => true, actions.WithPayload, actionDescription: Description)),
            ["InternalTransitionIf receiving the payload and transition"] = new(
                "Trigger 'Dim' in state 'Off'", "InternalTransitionIfAsync", "internalAction",
                (configuration, dim, actions) =>
                    configuration.InternalTransitionIf(dim, _ => true, actions.WithPayloadAndTransition, actionDescription: Description)),
            ["PermitDynamic"] = new("Trigger 'Toggle' in state 'Off'", "PermitDynamicAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On, actions.Plain, actionDescription: Description)),
            ["PermitDynamic receiving the transition"] = new("Trigger 'Toggle' in state 'Off'", "PermitDynamicAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamic(LightTrigger.Toggle, () => LightState.On,
                        actions.WithTransition, actionDescription: Description)),
            ["PermitDynamic receiving the payload"] = new("Trigger 'Dim' in state 'Off'", "PermitDynamicAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamic(dim, _ => LightState.On, actions.WithPayload, actionDescription: Description)),
            ["PermitDynamic receiving the payload and transition"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitDynamicAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamic(dim, _ => LightState.On, actions.WithPayloadAndTransition, actionDescription: Description)),
            ["PermitDynamicIf"] = new("Trigger 'Toggle' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true,
                        actions.Plain, actionDescription: Description)),
            ["PermitDynamicIf receiving the transition"] = new(
                "Trigger 'Toggle' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamicIf(LightTrigger.Toggle, () => LightState.On, () => true,
                        actions.WithTransition, actionDescription: Description)),
            ["PermitDynamicIf receiving the payload"] = new("Trigger 'Dim' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true, actions.WithPayload, actionDescription: Description)),
            ["PermitDynamicIf receiving the payload and transition"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamicIf(dim, _ => LightState.On, _ => true,
                        actions.WithPayloadAndTransition, actionDescription: Description)),
            ["OnEntry"] = new("State 'Off'", "OnEntryAsync", "entryAction",
                (configuration, _, actions) =>
                    configuration.OnEntry(actions.Plain, actionDescription: Description)),
            ["OnEntry receiving the transition"] = new("State 'Off'", "OnEntryAsync", "entryAction",
                (configuration, _, actions) =>
                    configuration.OnEntry(actions.WithTransition, actionDescription: Description)),
            ["OnEntryFrom"] = new("Trigger 'Toggle' in state 'Off'", "OnEntryFromAsync", "entryAction",
                (configuration, _, actions) =>
                    configuration.OnEntryFrom(LightTrigger.Toggle, actions.Plain, actionDescription: Description)),
            ["OnEntryFrom receiving the transition"] = new("Trigger 'Toggle' in state 'Off'", "OnEntryFromAsync", "entryAction",
                (configuration, _, actions) =>
                    configuration.OnEntryFrom(LightTrigger.Toggle, actions.WithTransition, actionDescription: Description)),
            ["OnEntryFrom receiving the payload"] = new("Trigger 'Dim' in state 'Off'", "OnEntryFromAsync", "entryAction",
                (configuration, dim, actions) =>
                    configuration.OnEntryFrom(dim, actions.WithPayload, actionDescription: Description)),
            ["OnEntryFrom receiving the payload and transition"] = new("Trigger 'Dim' in state 'Off'", "OnEntryFromAsync", "entryAction",
                (configuration, dim, actions) =>
                    configuration.OnEntryFrom(dim, actions.WithPayloadAndTransition, actionDescription: Description)),
            ["OnExit"] = new("State 'Off'", "OnExitAsync", "exitAction",
                (configuration, _, actions) =>
                    configuration.OnExit(actions.Plain, actionDescription: Description)),
            ["OnExit receiving the transition"] = new("State 'Off'", "OnExitAsync", "exitAction",
                (configuration, _, actions) =>
                    configuration.OnExit(actions.WithTransition, actionDescription: Description)),
            ["PermitIfAsync, async guard"] = new("Trigger 'Toggle' in state 'Off'", "PermitIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true),
                        actions.Plain, actionDescription: Description)),
            ["PermitIfAsync receiving the transition, async guard"] = new(
                "Trigger 'Toggle' in state 'Off'", "PermitIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true),
                        actions.WithTransition, actionDescription: Description)),
            ["PermitIfAsync receiving the payload, async guard"] = new("Trigger 'Dim' in state 'Off'", "PermitIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true),
                        actions.WithPayload, actionDescription: Description)),
            ["PermitIfAsync receiving the payload and transition, async guard"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitIfAsync(dim, LightState.On, (_, _) => Task.FromResult(true),
                        actions.WithPayloadAndTransition, actionDescription: Description)),
            ["InternalTransitionIfAsync, async guard"] = new(
                "Trigger 'Toggle' in state 'Off'", "InternalTransitionIfAsync", "internalAction",
                (configuration, _, actions) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true),
                        actions.Plain, actionDescription: Description)),
            ["InternalTransitionIfAsync receiving the transition, async guard"] = new(
                "Trigger 'Toggle' in state 'Off'", "InternalTransitionIfAsync", "internalAction",
                (configuration, _, actions) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Toggle, _ => Task.FromResult(true),
                        actions.WithTransition, actionDescription: Description)),
            ["InternalTransitionIfAsync receiving the payload, async guard"] = new(
                "Trigger 'Dim' in state 'Off'", "InternalTransitionIfAsync", "internalAction",
                (configuration, dim, actions) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true),
                        actions.WithPayload, actionDescription: Description)),
            ["InternalTransitionIfAsync receiving the payload and transition, async guard"] = new(
                "Trigger 'Dim' in state 'Off'", "InternalTransitionIfAsync", "internalAction",
                (configuration, dim, actions) =>
                    configuration.InternalTransitionIfAsync(dim, (_, _) => Task.FromResult(true),
                        actions.WithPayloadAndTransition, actionDescription: Description)),
            ["PermitDynamicAsync, async destination"] = new("Trigger 'Toggle' in state 'Off'", "PermitDynamicAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamicAsync(LightTrigger.Toggle, _ => Task.FromResult(LightState.On),
                        actions.Plain, actionDescription: Description)),
            ["PermitDynamicAsync receiving the transition, async destination"] = new(
                "Trigger 'Toggle' in state 'Off'", "PermitDynamicAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamicAsync(LightTrigger.Toggle, _ => Task.FromResult(LightState.On),
                        actions.WithTransition, actionDescription: Description)),
            ["PermitDynamicAsync receiving the payload, async destination"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitDynamicAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamicAsync(dim, (_, _) => Task.FromResult(LightState.On),
                        actions.WithPayload, actionDescription: Description)),
            ["PermitDynamicAsync receiving the payload and transition, async destination"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitDynamicAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamicAsync(dim, (_, _) => Task.FromResult(LightState.On),
                        actions.WithPayloadAndTransition, actionDescription: Description)),
            ["PermitDynamicIfAsync, async destination and async guard"] = new(
                "Trigger 'Toggle' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Toggle, _ => Task.FromResult(LightState.On), _ => Task.FromResult(true),
                        actions.Plain, actionDescription: Description)),
            ["PermitDynamicIfAsync, async guard"] = new("Trigger 'Toggle' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Toggle, () => LightState.On, _ => Task.FromResult(true),
                        actions.Plain, actionDescription: Description)),
            ["PermitDynamicIfAsync, async destination"] = new("Trigger 'Toggle' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Toggle, _ => Task.FromResult(LightState.On), () => true,
                        actions.Plain, actionDescription: Description)),
            ["PermitDynamicIfAsync receiving the transition, async destination and async guard"] = new(
                "Trigger 'Toggle' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Toggle, _ => Task.FromResult(LightState.On), _ => Task.FromResult(true),
                        actions.WithTransition, actionDescription: Description)),
            ["PermitDynamicIfAsync receiving the transition, async guard"] = new(
                "Trigger 'Toggle' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Toggle, () => LightState.On, _ => Task.FromResult(true),
                        actions.WithTransition, actionDescription: Description)),
            ["PermitDynamicIfAsync receiving the transition, async destination"] = new(
                "Trigger 'Toggle' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, _, actions) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Toggle, _ => Task.FromResult(LightState.On), () => true,
                        actions.WithTransition, actionDescription: Description)),
            ["PermitDynamicIfAsync receiving the payload, async destination and async guard"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamicIfAsync(dim, (_, _) => Task.FromResult(LightState.On), (_, _) => Task.FromResult(true),
                        actions.WithPayload, actionDescription: Description)),
            ["PermitDynamicIfAsync receiving the payload, async guard"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamicIfAsync(dim, _ => LightState.On, (_, _) => Task.FromResult(true),
                        actions.WithPayload, actionDescription: Description)),
            ["PermitDynamicIfAsync receiving the payload, async destination"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamicIfAsync(dim, (_, _) => Task.FromResult(LightState.On), _ => true,
                        actions.WithPayload, actionDescription: Description)),
            ["PermitDynamicIfAsync receiving the payload and transition, async destination and async guard"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamicIfAsync(dim, (_, _) => Task.FromResult(LightState.On), (_, _) => Task.FromResult(true),
                        actions.WithPayloadAndTransition, actionDescription: Description)),
            ["PermitDynamicIfAsync receiving the payload and transition, async guard"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamicIfAsync(dim, _ => LightState.On, (_, _) => Task.FromResult(true),
                        actions.WithPayloadAndTransition, actionDescription: Description)),
            ["PermitDynamicIfAsync receiving the payload and transition, async destination"] = new(
                "Trigger 'Dim' in state 'Off'", "PermitDynamicIfAsync", "transitionAction",
                (configuration, dim, actions) =>
                    configuration.PermitDynamicIfAsync(dim, (_, _) => Task.FromResult(LightState.On), _ => true,
                        actions.WithPayloadAndTransition, actionDescription: Description)),
        };

        public static TheoryData<string> Methods => [.. Cases.Keys];

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_The_Action_Is_An_Async_Lambda(string method)
        {
            AssertRefused(method, AsyncLambdaActions);
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Throw_When_The_Action_Is_An_Async_Void_Method(string method)
        {
            AssertRefused(method, AsyncVoidMethods);
        }

        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Accept_An_Action_That_Only_Throws(string method)
        {
            var (configuration, dim) = CreateDimmableLight();

            Cases[method].Call.Invoke(configuration, dim, ThrowingActions).ShouldBeSameAs(configuration);
        }

        // Nothing marks such a lambda as async, so the machine cannot tell it from one that has nothing to wait for.
        [Theory]
        [MemberData(nameof(Methods))]
        public void Should_Accept_An_Action_That_Discards_A_Task(string method)
        {
            var (configuration, dim) = CreateDimmableLight();

            Cases[method].Call.Invoke(configuration, dim, DiscardedTasks).ShouldBeSameAs(configuration);
        }

        [Fact]
        public void Should_Quote_The_Source_Text_Of_The_Lambda()
        {
            var (configuration, _) = CreateDimmableLight();

            var configure = () => configuration.OnEntry(async () => await Task.Yield());

            configure.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "State 'Off' was given an async action that would not be awaited: 'async () => await Task.Yield()'. " +
                "Use OnEntryAsync with an action that takes a CancellationToken and returns a task. (Parameter 'entryAction')");
        }

        [Fact]
        public void Should_Throw_When_An_Async_Lambda_Without_A_Token_Is_Given_Beside_An_Async_Guard()
        {
            var (configuration, _) = CreateDimmableLight();

            var configure = () => configuration.PermitIfAsync(LightTrigger.Toggle, LightState.On, _ => Task.FromResult(true),
                async () => await Task.Yield());

            configure.ShouldThrow<ArgumentException>().Message.ShouldBe(
                "Trigger 'Toggle' in state 'Off' was given an async action that would not be awaited: " +
                "'async () => await Task.Yield()'. Give PermitIfAsync an action that returns a task and takes a CancellationToken " +
                "as its last parameter, so that it is awaited. (Parameter 'transitionAction')");
        }

        [Fact]
        public void Should_Throw_When_One_Of_Several_Combined_Actions_Is_Async()
        {
            var (configuration, _) = CreateDimmableLight();
            var actions = AsyncLambdaActions.Plain;
            actions += () => { };

            var configure = () => configuration.OnExit(actions);

            configure.ShouldThrow<ArgumentException>().ParamName.ShouldBe("exitAction");
        }

        private static void AssertRefused(string method, ActionSet actions)
        {
            var actionCase = Cases[method];
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);
            var configuration = machine.Configure(LightState.Off);
            var definition = machine.GetDefinition();

            var configure = () => actionCase.Call.Invoke(configuration, dim, actions);

            var advice = method.StartsWith(actionCase.AsyncMethod, StringComparison.Ordinal)
                ? $"Give {actionCase.AsyncMethod} an action that returns a task and takes a CancellationToken " +
                  "as its last parameter, so that it is awaited."
                : $"Use {actionCase.AsyncMethod} with an action that takes a CancellationToken and returns a task.";

            configure.ShouldThrow<ArgumentException>().Message.ShouldBe(
                $"{actionCase.Subject} was given an async action that would not be awaited: '{Description}'. {advice} " +
                $"(Parameter '{actionCase.ActionParameter}')");

            machine.GetDefinition().ShouldBe(definition);
        }

        private static async void Save()
        {
            await Task.Yield();
        }

        private static async void Save(Transition<LightState, LightTrigger> transition)
        {
            await Task.Yield();
        }

        private static async void Save(int level)
        {
            await Task.Yield();
        }

        private static async void Save(int level, Transition<LightState, LightTrigger> transition)
        {
            await Task.Yield();
        }

        private sealed record ActionSet(Action Plain, Action<Transition<LightState, LightTrigger>> WithTransition,
            Action<int> WithPayload, Action<int, Transition<LightState, LightTrigger>> WithPayloadAndTransition);

        private sealed record ActionCase(string Subject, string AsyncMethod, string ActionParameter,
            Func<StateConfiguration<LightState, LightTrigger>, TriggerWithPayload<LightTrigger, int>, ActionSet,
                StateConfiguration<LightState, LightTrigger>> Call);
    }
}
