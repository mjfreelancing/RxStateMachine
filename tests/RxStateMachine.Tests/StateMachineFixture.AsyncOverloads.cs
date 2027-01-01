using RxStateMachine.Configuration;
using RxStateMachine.Transitions;
using RxStateMachine.Triggers;
using Shouldly;

namespace RxStateMachine.Tests;

public partial class StateMachineFixture
{
    // The methods have many overloads, which differ only in the functions they take. The calls here are written as a user writes
    // them, so this also checks that the compiler accepts each call and chooses the overload that waits for the function.
    public class AsyncOverloads : StateMachineFixture
    {
        // Each registers a reaction to Dim in Off twice, first with lambdas that return a task and then with async lambdas. It also
        // says what each function should receive, in the order they run, and what Fire names when it refuses the trigger.
        private static readonly Dictionary<string, OverloadCase> Cases = new()
        {
            ["OnEntryAsync"] = new(
                "action(token)", "an entry action of state 'Off'",
                (configuration, _, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryAsync(token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryAsync(async token => await calls.ActAsync(token))),
            ["OnEntryAsync, with transition"] = new(
                "action(transition, token)", "an entry action of state 'Off'",
                (configuration, _, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryAsync((transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryAsync(async (transition, token) => await calls.ActAsync(transition, token))),
            ["OnEntryFromAsync"] = new(
                "action(token)", "an entry action of state 'Off'",
                (configuration, _, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryFromAsync(LightTrigger.Dim,
                        token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryFromAsync(LightTrigger.Dim,
                        async token => await calls.ActAsync(token))),
            ["OnEntryFromAsync, with transition"] = new(
                "action(transition, token)", "an entry action of state 'Off'",
                (configuration, _, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryFromAsync(LightTrigger.Dim,
                        (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryFromAsync(LightTrigger.Dim,
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["OnEntryFromAsync, with payload"] = new(
                "action(payload, token)", "an entry action of state 'Off'",
                (configuration, dim, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryFromAsync(dim,
                        (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryFromAsync(dim,
                        async (level, token) => await calls.ActAsync(level, token))),
            ["OnEntryFromAsync, with payload and transition"] = new(
                "action(payload, transition, token)", "an entry action of state 'Off'",
                (configuration, dim, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryFromAsync(dim,
                        (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.PermitReentry(LightTrigger.Dim)
                        .OnEntryFromAsync(dim,
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["OnExitAsync"] = new(
                "action(token)", "an exit action of state 'Off'",
                (configuration, _, calls) =>
                    configuration.Permit(LightTrigger.Dim, LightState.On)
                        .OnExitAsync(token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.Permit(LightTrigger.Dim, LightState.On)
                        .OnExitAsync(async token => await calls.ActAsync(token))),
            ["OnExitAsync, with transition"] = new(
                "action(transition, token)", "an exit action of state 'Off'",
                (configuration, _, calls) =>
                    configuration.Permit(LightTrigger.Dim, LightState.On)
                        .OnExitAsync((transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.Permit(LightTrigger.Dim, LightState.On)
                        .OnExitAsync(async (transition, token) => await calls.ActAsync(transition, token))),
            ["PermitAsync"] = new(
                "action(token)", "its transition action",
                (configuration, _, calls) =>
                    configuration.PermitAsync(LightTrigger.Dim, LightState.On, token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitAsync(LightTrigger.Dim, LightState.On, async token => await calls.ActAsync(token))),
            ["PermitAsync, with transition"] = new(
                "action(transition, token)", "its transition action",
                (configuration, _, calls) =>
                    configuration.PermitAsync(LightTrigger.Dim, LightState.On, (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitAsync(LightTrigger.Dim, LightState.On,
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["PermitAsync, with payload"] = new(
                "action(payload, token)", "its transition action",
                (configuration, dim, calls) =>
                    configuration.PermitAsync(dim, LightState.On, (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitAsync(dim, LightState.On, async (level, token) => await calls.ActAsync(level, token))),
            ["PermitAsync, with payload and transition"] = new(
                "action(payload, transition, token)", "its transition action",
                (configuration, dim, calls) =>
                    configuration.PermitAsync(dim, LightState.On, (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.PermitAsync(dim, LightState.On,
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["PermitIfAsync, async guard"] = new(
                "guard(token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, token => calls.GuardAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, async token => await calls.GuardAsync(token))),
            ["PermitIfAsync, async guard, sync action"] = new(
                "guard(token), action()", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, token => calls.GuardAsync(token), () => calls.Act()),
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, async token => await calls.GuardAsync(token),
                        () => calls.Act())),
            ["PermitIfAsync, async guard, async action"] = new(
                "guard(token), action(token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, token => calls.GuardAsync(token),
                        token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, async token => await calls.GuardAsync(token),
                        async token => await calls.ActAsync(token))),
            ["PermitIfAsync, sync guard, async action"] = new(
                "guard(), action(token)", "its transition action",
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, () => calls.Guard(), token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, () => calls.Guard(),
                        async token => await calls.ActAsync(token))),
            ["PermitIfAsync, async guard, sync action, with transition"] = new(
                "guard(token), action(transition)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, token => calls.GuardAsync(token),
                        transition => calls.Act(transition)),
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, async token => await calls.GuardAsync(token),
                        transition => calls.Act(transition))),
            ["PermitIfAsync, async guard, async action, with transition"] = new(
                "guard(token), action(transition, token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, token => calls.GuardAsync(token),
                        (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, async token => await calls.GuardAsync(token),
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["PermitIfAsync, sync guard, async action, with transition"] = new(
                "guard(), action(transition, token)", "its transition action",
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, () => calls.Guard(),
                        (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitIfAsync(LightTrigger.Dim, LightState.On, () => calls.Guard(),
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["PermitIfAsync, async guard, with payload"] = new(
                "guard(payload, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, (level, token) => calls.GuardAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, async (level, token) => await calls.GuardAsync(level, token))),
            ["PermitIfAsync, async guard, sync action, with payload"] = new(
                "guard(payload, token), action(payload)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, (level, token) => calls.GuardAsync(level, token),
                        level => calls.Act(level)),
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, async (level, token) => await calls.GuardAsync(level, token),
                        level => calls.Act(level))),
            ["PermitIfAsync, async guard, async action, with payload"] = new(
                "guard(payload, token), action(payload, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, (level, token) => calls.GuardAsync(level, token),
                        (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, async (level, token) => await calls.GuardAsync(level, token),
                        async (level, token) => await calls.ActAsync(level, token))),
            ["PermitIfAsync, sync guard, async action, with payload"] = new(
                "guard(payload), action(payload, token)", "its transition action",
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, level => calls.Guard(level),
                        (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, level => calls.Guard(level),
                        async (level, token) => await calls.ActAsync(level, token))),
            ["PermitIfAsync, async guard, sync action, with payload and transition"] = new(
                "guard(payload, token), action(payload, transition)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, (level, token) => calls.GuardAsync(level, token),
                        (level, transition) => calls.Act(level, transition)),
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, async (level, token) => await calls.GuardAsync(level, token),
                        (level, transition) => calls.Act(level, transition))),
            ["PermitIfAsync, async guard, async action, with payload and transition"] = new(
                "guard(payload, token), action(payload, transition, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, (level, token) => calls.GuardAsync(level, token),
                        (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, async (level, token) => await calls.GuardAsync(level, token),
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["PermitIfAsync, sync guard, async action, with payload and transition"] = new(
                "guard(payload), action(payload, transition, token)", "its transition action",
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, level => calls.Guard(level),
                        (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.PermitIfAsync(dim, LightState.On, level => calls.Guard(level),
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["PermitOtherwiseAsync"] = new(
                "action(token)", "its transition action",
                (configuration, _, calls) =>
                    configuration.PermitOtherwiseAsync(LightTrigger.Dim, LightState.On, token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitOtherwiseAsync(LightTrigger.Dim, LightState.On, async token => await calls.ActAsync(token))),
            ["PermitOtherwiseAsync, with transition"] = new(
                "action(transition, token)", "its transition action",
                (configuration, _, calls) =>
                    configuration.PermitOtherwiseAsync(LightTrigger.Dim, LightState.On,
                        (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitOtherwiseAsync(LightTrigger.Dim, LightState.On,
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["PermitOtherwiseAsync, with payload"] = new(
                "action(payload, token)", "its transition action",
                (configuration, dim, calls) =>
                    configuration.PermitOtherwiseAsync(dim, LightState.On, (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitOtherwiseAsync(dim, LightState.On, async (level, token) => await calls.ActAsync(level, token))),
            ["PermitOtherwiseAsync, with payload and transition"] = new(
                "action(payload, transition, token)", "its transition action",
                (configuration, dim, calls) =>
                    configuration.PermitOtherwiseAsync(dim, LightState.On,
                        (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.PermitOtherwiseAsync(dim, LightState.On,
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["PermitReentryIfAsync, async guard"] = new(
                "guard(token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitReentryIfAsync(LightTrigger.Dim, token => calls.GuardAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitReentryIfAsync(LightTrigger.Dim, async token => await calls.GuardAsync(token))),
            ["PermitReentryIfAsync, async guard, with payload"] = new(
                "guard(payload, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitReentryIfAsync(dim, (level, token) => calls.GuardAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitReentryIfAsync(dim, async (level, token) => await calls.GuardAsync(level, token))),
            ["InternalTransitionAsync"] = new(
                "action(token)", "its internal action",
                (configuration, _, calls) =>
                    configuration.InternalTransitionAsync(LightTrigger.Dim, token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.InternalTransitionAsync(LightTrigger.Dim, async token => await calls.ActAsync(token))),
            ["InternalTransitionAsync, with transition"] = new(
                "action(transition, token)", "its internal action",
                (configuration, _, calls) =>
                    configuration.InternalTransitionAsync(LightTrigger.Dim, (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.InternalTransitionAsync(LightTrigger.Dim,
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["InternalTransitionAsync, with payload"] = new(
                "action(payload, token)", "its internal action",
                (configuration, dim, calls) =>
                    configuration.InternalTransitionAsync(dim, (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.InternalTransitionAsync(dim, async (level, token) => await calls.ActAsync(level, token))),
            ["InternalTransitionAsync, with payload and transition"] = new(
                "action(payload, transition, token)", "its internal action",
                (configuration, dim, calls) =>
                    configuration.InternalTransitionAsync(dim, (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.InternalTransitionAsync(dim,
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["InternalTransitionIfAsync, async guard"] = new(
                "guard(token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, token => calls.GuardAsync(token)),
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, async token => await calls.GuardAsync(token))),
            ["InternalTransitionIfAsync, async guard, sync action"] = new(
                "guard(token), action()", "one of its guards",
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, token => calls.GuardAsync(token), () => calls.Act()),
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, async token => await calls.GuardAsync(token),
                        () => calls.Act())),
            ["InternalTransitionIfAsync, async guard, async action"] = new(
                "guard(token), action(token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, token => calls.GuardAsync(token),
                        token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, async token => await calls.GuardAsync(token),
                        async token => await calls.ActAsync(token))),
            ["InternalTransitionIfAsync, sync guard, async action"] = new(
                "guard(), action(token)", "its internal action",
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, () => calls.Guard(), token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, () => calls.Guard(),
                        async token => await calls.ActAsync(token))),
            ["InternalTransitionIfAsync, async guard, sync action, with transition"] = new(
                "guard(token), action(transition)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, token => calls.GuardAsync(token),
                        transition => calls.Act(transition)),
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, async token => await calls.GuardAsync(token),
                        transition => calls.Act(transition))),
            ["InternalTransitionIfAsync, async guard, async action, with transition"] = new(
                "guard(token), action(transition, token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, token => calls.GuardAsync(token),
                        (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, async token => await calls.GuardAsync(token),
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["InternalTransitionIfAsync, sync guard, async action, with transition"] = new(
                "guard(), action(transition, token)", "its internal action",
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, () => calls.Guard(),
                        (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.InternalTransitionIfAsync(LightTrigger.Dim, () => calls.Guard(),
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["InternalTransitionIfAsync, async guard, with payload"] = new(
                "guard(payload, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, (level, token) => calls.GuardAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, async (level, token) => await calls.GuardAsync(level, token))),
            ["InternalTransitionIfAsync, async guard, sync action, with payload"] = new(
                "guard(payload, token), action(payload)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, (level, token) => calls.GuardAsync(level, token),
                        level => calls.Act(level)),
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, async (level, token) => await calls.GuardAsync(level, token),
                        level => calls.Act(level))),
            ["InternalTransitionIfAsync, async guard, async action, with payload"] = new(
                "guard(payload, token), action(payload, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, (level, token) => calls.GuardAsync(level, token),
                        (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, async (level, token) => await calls.GuardAsync(level, token),
                        async (level, token) => await calls.ActAsync(level, token))),
            ["InternalTransitionIfAsync, sync guard, async action, with payload"] = new(
                "guard(payload), action(payload, token)", "its internal action",
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, level => calls.Guard(level),
                        (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, level => calls.Guard(level),
                        async (level, token) => await calls.ActAsync(level, token))),
            ["InternalTransitionIfAsync, async guard, sync action, with payload and transition"] = new(
                "guard(payload, token), action(payload, transition)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, (level, token) => calls.GuardAsync(level, token),
                        (level, transition) => calls.Act(level, transition)),
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, async (level, token) => await calls.GuardAsync(level, token),
                        (level, transition) => calls.Act(level, transition))),
            ["InternalTransitionIfAsync, async guard, async action, with payload and transition"] = new(
                "guard(payload, token), action(payload, transition, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, (level, token) => calls.GuardAsync(level, token),
                        (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, async (level, token) => await calls.GuardAsync(level, token),
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["InternalTransitionIfAsync, sync guard, async action, with payload and transition"] = new(
                "guard(payload), action(payload, transition, token)", "its internal action",
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, level => calls.Guard(level),
                        (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.InternalTransitionIfAsync(dim, level => calls.Guard(level),
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["PermitDynamicAsync, async destination"] = new(
                "destination(token)", "one of its destination functions",
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, token => calls.SelectAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token))),
            ["PermitDynamicAsync, async destination, sync action"] = new(
                "destination(token), action()", "one of its destination functions",
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, token => calls.SelectAsync(token), () => calls.Act()),
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token), () => calls.Act())),
            ["PermitDynamicAsync, async destination, async action"] = new(
                "destination(token), action(token)", "one of its destination functions",
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, token => calls.SelectAsync(token), token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        async token => await calls.ActAsync(token))),
            ["PermitDynamicAsync, sync destination, async action"] = new(
                "destination(), action(token)", "its transition action",
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, () => calls.Select(), token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, () => calls.Select(), async token => await calls.ActAsync(token))),
            ["PermitDynamicAsync, async destination, sync action, with transition"] = new(
                "destination(token), action(transition)", "one of its destination functions",
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, token => calls.SelectAsync(token),
                        transition => calls.Act(transition)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        transition => calls.Act(transition))),
            ["PermitDynamicAsync, async destination, async action, with transition"] = new(
                "destination(token), action(transition, token)", "one of its destination functions",
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, token => calls.SelectAsync(token),
                        (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["PermitDynamicAsync, sync destination, async action, with transition"] = new(
                "destination(), action(transition, token)", "its transition action",
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, () => calls.Select(),
                        (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicAsync(LightTrigger.Dim, () => calls.Select(),
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["PermitDynamicAsync, async destination, with payload"] = new(
                "destination(payload, token)", "one of its destination functions",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, (level, token) => calls.SelectAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, async (level, token) => await calls.SelectAsync(level, token))),
            ["PermitDynamicAsync, async destination, sync action, with payload"] = new(
                "destination(payload, token), action(payload)", "one of its destination functions",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, (level, token) => calls.SelectAsync(level, token), level => calls.Act(level)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        level => calls.Act(level))),
            ["PermitDynamicAsync, async destination, async action, with payload"] = new(
                "destination(payload, token), action(payload, token)", "one of its destination functions",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        async (level, token) => await calls.ActAsync(level, token))),
            ["PermitDynamicAsync, sync destination, async action, with payload"] = new(
                "destination(payload), action(payload, token)", "its transition action",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, level => calls.Select(level), (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, level => calls.Select(level),
                        async (level, token) => await calls.ActAsync(level, token))),
            ["PermitDynamicAsync, async destination, sync action, with payload and transition"] = new(
                "destination(payload, token), action(payload, transition)", "one of its destination functions",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        (level, transition) => calls.Act(level, transition)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        (level, transition) => calls.Act(level, transition))),
            ["PermitDynamicAsync, async destination, async action, with payload and transition"] = new(
                "destination(payload, token), action(payload, transition, token)", "one of its destination functions",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["PermitDynamicAsync, sync destination, async action, with payload and transition"] = new(
                "destination(payload), action(payload, transition, token)", "its transition action",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, level => calls.Select(level),
                        (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicAsync(dim, level => calls.Select(level),
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["PermitDynamicIfAsync, async guard, async destination"] = new(
                "guard(token), destination(token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, token => calls.SelectAsync(token),
                        token => calls.GuardAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        async token => await calls.GuardAsync(token))),
            ["PermitDynamicIfAsync, async guard, sync destination"] = new(
                "guard(token), destination()", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(), token => calls.GuardAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(),
                        async token => await calls.GuardAsync(token))),
            ["PermitDynamicIfAsync, sync guard, async destination"] = new(
                "guard(), destination(token)", "one of its destination functions",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, token => calls.SelectAsync(token), () => calls.Guard()),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        () => calls.Guard())),
            ["PermitDynamicIfAsync, async guard, async destination, sync action"] = new(
                "guard(token), destination(token), action()", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, token => calls.SelectAsync(token),
                        token => calls.GuardAsync(token), () => calls.Act()),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        async token => await calls.GuardAsync(token), () => calls.Act())),
            ["PermitDynamicIfAsync, async guard, async destination, async action"] = new(
                "guard(token), destination(token), action(token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, token => calls.SelectAsync(token),
                        token => calls.GuardAsync(token), token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        async token => await calls.GuardAsync(token), async token => await calls.ActAsync(token))),
            ["PermitDynamicIfAsync, async guard, sync destination, sync action"] = new(
                "guard(token), destination(), action()", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(), token => calls.GuardAsync(token),
                        () => calls.Act()),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(),
                        async token => await calls.GuardAsync(token), () => calls.Act())),
            ["PermitDynamicIfAsync, async guard, sync destination, async action"] = new(
                "guard(token), destination(), action(token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(), token => calls.GuardAsync(token),
                        token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(),
                        async token => await calls.GuardAsync(token), async token => await calls.ActAsync(token))),
            ["PermitDynamicIfAsync, sync guard, async destination, sync action"] = new(
                "guard(), destination(token), action()", "one of its destination functions",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, token => calls.SelectAsync(token), () => calls.Guard(),
                        () => calls.Act()),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        () => calls.Guard(), () => calls.Act())),
            ["PermitDynamicIfAsync, sync guard, async destination, async action"] = new(
                "guard(), destination(token), action(token)", "one of its destination functions",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, token => calls.SelectAsync(token), () => calls.Guard(),
                        token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        () => calls.Guard(), async token => await calls.ActAsync(token))),
            ["PermitDynamicIfAsync, sync guard, sync destination, async action"] = new(
                "guard(), destination(), action(token)", "its transition action",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(), () => calls.Guard(),
                        token => calls.ActAsync(token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(), () => calls.Guard(),
                        async token => await calls.ActAsync(token))),
            ["PermitDynamicIfAsync, async guard, async destination, sync action, with transition"] = new(
                "guard(token), destination(token), action(transition)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, token => calls.SelectAsync(token),
                        token => calls.GuardAsync(token), transition => calls.Act(transition)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        async token => await calls.GuardAsync(token), transition => calls.Act(transition))),
            ["PermitDynamicIfAsync, async guard, async destination, async action, with transition"] = new(
                "guard(token), destination(token), action(transition, token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, token => calls.SelectAsync(token),
                        token => calls.GuardAsync(token), (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        async token => await calls.GuardAsync(token),
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["PermitDynamicIfAsync, async guard, sync destination, sync action, with transition"] = new(
                "guard(token), destination(), action(transition)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(), token => calls.GuardAsync(token),
                        transition => calls.Act(transition)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(),
                        async token => await calls.GuardAsync(token), transition => calls.Act(transition))),
            ["PermitDynamicIfAsync, async guard, sync destination, async action, with transition"] = new(
                "guard(token), destination(), action(transition, token)", "one of its guards",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(), token => calls.GuardAsync(token),
                        (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(),
                        async token => await calls.GuardAsync(token),
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["PermitDynamicIfAsync, sync guard, async destination, sync action, with transition"] = new(
                "guard(), destination(token), action(transition)", "one of its destination functions",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, token => calls.SelectAsync(token), () => calls.Guard(),
                        transition => calls.Act(transition)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        () => calls.Guard(), transition => calls.Act(transition))),
            ["PermitDynamicIfAsync, sync guard, async destination, async action, with transition"] = new(
                "guard(), destination(token), action(transition, token)", "one of its destination functions",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, token => calls.SelectAsync(token), () => calls.Guard(),
                        (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, async token => await calls.SelectAsync(token),
                        () => calls.Guard(), async (transition, token) => await calls.ActAsync(transition, token))),
            ["PermitDynamicIfAsync, sync guard, sync destination, async action, with transition"] = new(
                "guard(), destination(), action(transition, token)", "its transition action",
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(), () => calls.Guard(),
                        (transition, token) => calls.ActAsync(transition, token)),
                (configuration, _, calls) =>
                    configuration.PermitDynamicIfAsync(LightTrigger.Dim, () => calls.Select(), () => calls.Guard(),
                        async (transition, token) => await calls.ActAsync(transition, token))),
            ["PermitDynamicIfAsync, async guard, async destination, with payload"] = new(
                "guard(payload, token), destination(payload, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        (level, token) => calls.GuardAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        async (level, token) => await calls.GuardAsync(level, token))),
            ["PermitDynamicIfAsync, async guard, sync destination, with payload"] = new(
                "guard(payload, token), destination(payload)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level),
                        (level, token) => calls.GuardAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level),
                        async (level, token) => await calls.GuardAsync(level, token))),
            ["PermitDynamicIfAsync, sync guard, async destination, with payload"] = new(
                "guard(payload), destination(payload, token)", "one of its destination functions",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        level => calls.Guard(level)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        level => calls.Guard(level))),
            ["PermitDynamicIfAsync, async guard, async destination, sync action, with payload"] = new(
                "guard(payload, token), destination(payload, token), action(payload)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        (level, token) => calls.GuardAsync(level, token), level => calls.Act(level)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        async (level, token) => await calls.GuardAsync(level, token), level => calls.Act(level))),
            ["PermitDynamicIfAsync, async guard, async destination, async action, with payload"] = new(
                "guard(payload, token), destination(payload, token), action(payload, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        (level, token) => calls.GuardAsync(level, token), (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        async (level, token) => await calls.GuardAsync(level, token),
                        async (level, token) => await calls.ActAsync(level, token))),
            ["PermitDynamicIfAsync, async guard, sync destination, sync action, with payload"] = new(
                "guard(payload, token), destination(payload), action(payload)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level),
                        (level, token) => calls.GuardAsync(level, token), level => calls.Act(level)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level),
                        async (level, token) => await calls.GuardAsync(level, token), level => calls.Act(level))),
            ["PermitDynamicIfAsync, async guard, sync destination, async action, with payload"] = new(
                "guard(payload, token), destination(payload), action(payload, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level),
                        (level, token) => calls.GuardAsync(level, token), (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level),
                        async (level, token) => await calls.GuardAsync(level, token),
                        async (level, token) => await calls.ActAsync(level, token))),
            ["PermitDynamicIfAsync, sync guard, async destination, sync action, with payload"] = new(
                "guard(payload), destination(payload, token), action(payload)", "one of its destination functions",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        level => calls.Guard(level), level => calls.Act(level)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        level => calls.Guard(level), level => calls.Act(level))),
            ["PermitDynamicIfAsync, sync guard, async destination, async action, with payload"] = new(
                "guard(payload), destination(payload, token), action(payload, token)", "one of its destination functions",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        level => calls.Guard(level), (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        level => calls.Guard(level), async (level, token) => await calls.ActAsync(level, token))),
            ["PermitDynamicIfAsync, sync guard, sync destination, async action, with payload"] = new(
                "guard(payload), destination(payload), action(payload, token)", "its transition action",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level), level => calls.Guard(level),
                        (level, token) => calls.ActAsync(level, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level), level => calls.Guard(level),
                        async (level, token) => await calls.ActAsync(level, token))),
            ["PermitDynamicIfAsync, async guard, async destination, sync action, with payload and transition"] = new(
                "guard(payload, token), destination(payload, token), action(payload, transition)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        (level, token) => calls.GuardAsync(level, token), (level, transition) => calls.Act(level, transition)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        async (level, token) => await calls.GuardAsync(level, token),
                        (level, transition) => calls.Act(level, transition))),
            ["PermitDynamicIfAsync, async guard, async destination, async action, with payload and transition"] = new(
                "guard(payload, token), destination(payload, token), action(payload, transition, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        (level, token) => calls.GuardAsync(level, token),
                        (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        async (level, token) => await calls.GuardAsync(level, token),
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["PermitDynamicIfAsync, async guard, sync destination, sync action, with payload and transition"] = new(
                "guard(payload, token), destination(payload), action(payload, transition)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level),
                        (level, token) => calls.GuardAsync(level, token), (level, transition) => calls.Act(level, transition)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level),
                        async (level, token) => await calls.GuardAsync(level, token),
                        (level, transition) => calls.Act(level, transition))),
            ["PermitDynamicIfAsync, async guard, sync destination, async action, with payload and transition"] = new(
                "guard(payload, token), destination(payload), action(payload, transition, token)", "one of its guards",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level),
                        (level, token) => calls.GuardAsync(level, token),
                        (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level),
                        async (level, token) => await calls.GuardAsync(level, token),
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["PermitDynamicIfAsync, sync guard, async destination, sync action, with payload and transition"] = new(
                "guard(payload), destination(payload, token), action(payload, transition)", "one of its destination functions",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        level => calls.Guard(level), (level, transition) => calls.Act(level, transition)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        level => calls.Guard(level), (level, transition) => calls.Act(level, transition))),
            ["PermitDynamicIfAsync, sync guard, async destination, async action, with payload and transition"] = new(
                "guard(payload), destination(payload, token), action(payload, transition, token)", "one of its destination functions",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, (level, token) => calls.SelectAsync(level, token),
                        level => calls.Guard(level), (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, async (level, token) => await calls.SelectAsync(level, token),
                        level => calls.Guard(level), async (level, transition, token) => await calls.ActAsync(level, transition, token))),
            ["PermitDynamicIfAsync, sync guard, sync destination, async action, with payload and transition"] = new(
                "guard(payload), destination(payload), action(payload, transition, token)", "its transition action",
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level), level => calls.Guard(level),
                        (level, transition, token) => calls.ActAsync(level, transition, token)),
                (configuration, dim, calls) =>
                    configuration.PermitDynamicIfAsync(dim, level => calls.Select(level), level => calls.Guard(level),
                        async (level, transition, token) => await calls.ActAsync(level, transition, token))),
        };

        public static TheoryData<string, LambdaStyle> Calls =>
            new(Cases.Keys.SelectMany(method => Enum.GetValues<LambdaStyle>().Select(style => (method, style))));

        public static TheoryData<string, LambdaStyle> GuardedCalls =>
            new(Cases.Keys.Where(method => method.Contains("IfAsync", StringComparison.Ordinal))
                .SelectMany(method => Enum.GetValues<LambdaStyle>().Select(style => (method, style))));

        [Fact]
        public void Should_Have_A_Case_For_Every_Async_Configuration_Method()
        {
            var methods = typeof(StateConfiguration<LightState, LightTrigger>).GetMethods()
                .Where(method => method.Name.EndsWith("Async", StringComparison.Ordinal))
                .Select(method => method.Name)
                .Order();

            Cases.Keys.Select(method => method.Split(',')[0]).Order().ShouldBe(methods);
        }

        [Theory]
        [MemberData(nameof(Calls))]
        public async Task Should_Run_Each_Function_Once_In_Order_With_What_Its_Kind_Receives(string method, LambdaStyle style)
        {
            using var cts = new CancellationTokenSource();
            var (machine, dim, calls) = CreateLight(method, style, isPermitted: true);

            var transition = await machine.FireAsync(dim, 40, cts.Token);

            calls.Describe(transition, cts.Token).ShouldBe(Cases[method].Receives);
        }

        [Theory]
        [MemberData(nameof(Calls))]
        public void Should_Stop_Fire_And_Name_What_Is_Async(string method, LambdaStyle style)
        {
            var (machine, dim, calls) = CreateLight(method, style, isPermitted: true);

            var fire = () => machine.Fire(dim, 40);

            fire.ShouldThrow<InvalidOperationException>().Message.ShouldBe(
                $"Trigger 'Dim' needs async work in state 'Off', so Fire cannot run it: {Cases[method].AsyncPart} is async. " +
                "No action has run and the state is unchanged. Use FireAsync instead.");

            machine.State.ShouldBe(LightState.Off);
            calls.Functions.ShouldNotContain("action");
        }

        [Theory]
        [MemberData(nameof(GuardedCalls))]
        public async Task Should_Run_Only_The_Guard_When_It_Fails(string method, LambdaStyle style)
        {
            var (machine, dim, calls) = CreateLight(method, style, isPermitted: false);

            var transition = await machine.FireAsync(dim, 40, TestContext.Current.CancellationToken);

            transition.Kind.ShouldBe(TransitionKind.Blocked);
            calls.Functions.ShouldBe(["guard"]);
        }

        public enum LambdaStyle
        {
            ReturnsATask,
            Async
        }

        private delegate void OverloadCall(StateConfiguration<LightState, LightTrigger> configuration,
            TriggerWithPayload<LightTrigger, int> dim, CallLog calls);

        private sealed record OverloadCase(string Receives, string AsyncPart, OverloadCall CallReturningTasks, OverloadCall CallWithAsync);

        private static (StateMachine<LightState, LightTrigger> Machine, TriggerWithPayload<LightTrigger, int> Dim, CallLog Calls)
            CreateLight(string method, LambdaStyle style, bool isPermitted)
        {
            var calls = new CallLog(isPermitted);
            var machine = new StateMachine<LightState, LightTrigger>(LightState.Off);
            var dim = machine.SetTriggerPayload<int>(LightTrigger.Dim);

            var call = style switch
            {
                LambdaStyle.ReturnsATask => Cases[method].CallReturningTasks,
                LambdaStyle.Async => Cases[method].CallWithAsync,
                _ => throw new ArgumentOutOfRangeException(nameof(style), style, null)
            };

            call.Invoke(machine.Configure(LightState.Off), dim, calls);

            return (machine, dim, calls);
        }

        // Records which functions ran and what each received. An async one records after it has waited.
        private sealed class CallLog(bool isPermitted)
        {
            private readonly List<(string Function, object[] Arguments)> _calls = [];

            public IEnumerable<string> Functions => _calls.Select(call => call.Function);

            public bool Guard(params object[] arguments)
            {
                _calls.Add(("guard", arguments));

                return isPermitted;
            }

            public async Task<bool> GuardAsync(params object[] arguments)
            {
                await Task.Yield();

                return Guard(arguments);
            }

            public LightState Select(params object[] arguments)
            {
                _calls.Add(("destination", arguments));

                return LightState.On;
            }

            public async Task<LightState> SelectAsync(params object[] arguments)
            {
                await Task.Yield();

                return Select(arguments);
            }

            public void Act(params object[] arguments)
            {
                _calls.Add(("action", arguments));
            }

            public async Task ActAsync(params object[] arguments)
            {
                await Task.Yield();
                Act(arguments);
            }

            public string Describe(Transition<LightState, LightTrigger> transition, CancellationToken token)
            {
                return string.Join(", ",
                    _calls.Select(call => $"{call.Function}({AsyncGuards.Describe(call.Arguments, transition, token)})"));
            }
        }
    }
}
