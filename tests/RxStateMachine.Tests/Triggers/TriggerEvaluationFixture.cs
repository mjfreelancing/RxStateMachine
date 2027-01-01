using RxStateMachine.Triggers;
using Shouldly;

namespace RxStateMachine.Tests.Triggers;

public class TriggerEvaluationFixture
{
    public class Equality : TriggerEvaluationFixture
    {
        [Fact]
        public void Should_Be_Equal_When_The_Content_Is_Equal()
        {
            var first = new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Blocked, ["power", "bulb"]);
            var second = new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Blocked, ["power", "bulb"]);

            first.Equals(second).ShouldBeTrue();
            (first == second).ShouldBeTrue();
            first.GetHashCode().ShouldBe(second.GetHashCode());
        }

        [Fact]
        public void Should_Not_Be_Equal_When_The_Trigger_Differs()
        {
            var first = new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Permitted, []);
            var second = new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOff, TriggerStatus.Permitted, []);

            first.Equals(second).ShouldBeFalse();
        }

        [Fact]
        public void Should_Not_Be_Equal_When_The_Status_Differs()
        {
            var first = new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Permitted, []);
            var second = new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Unhandled, []);

            first.Equals(second).ShouldBeFalse();
        }

        [Theory]
        [InlineData("power")]
        [InlineData("power", "fuse")]
        [InlineData("bulb", "power")]
        [InlineData("power", "bulb", "fuse")]
        public void Should_Not_Be_Equal_When_The_Failed_Guards_Differ(params string[] failedGuards)
        {
            var first = new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Blocked, ["power", "bulb"]);
            var second = new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Blocked, failedGuards);

            first.Equals(second).ShouldBeFalse();
        }

        [Fact]
        public void Should_Not_Be_Equal_To_Null()
        {
            var evaluation = new TriggerEvaluation<LightTrigger>(LightTrigger.SwitchOn, TriggerStatus.Permitted, []);

            evaluation.Equals(null).ShouldBeFalse();
        }
    }
}
