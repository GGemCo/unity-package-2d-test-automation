using System.Collections;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace GGemCo2DTestAutomation.Tests
{
    /// <summary>
    /// 자동화 실행기의 성공, 실패 후 정리, 제한 시간 계약을 Play Mode에서 검증합니다.
    /// </summary>
    public sealed class AutomationRunnerTests
    {
        /// <summary>
        /// 모든 일반 단계와 정리가 성공하면 Passed 결과를 반환하는지 검증합니다.
        /// </summary>
        [UnityTest]
        public IEnumerator RunScenario_ReturnsPassedWhenAllStepsSucceed()
        {
            PassingScenario scenario = new PassingScenario();
            AutomationScenarioResult result = null;

            yield return AutomationRuntimeHost.GetOrCreate().Runner.RunScenario(
                scenario,
                CreateTestOptions(),
                completed => result = completed);

            Assert.IsNotNull(result);
            Assert.AreEqual(AutomationStatus.Passed, result.Status);
            Assert.IsTrue(scenario.CleanupExecuted);
        }

        /// <summary>
        /// 검증 단계가 실패해도 정리 단계가 실행되는지 검증합니다.
        /// </summary>
        [UnityTest]
        public IEnumerator RunScenario_ExecutesCleanupAfterAssertionFailure()
        {
            FailingScenario scenario = new FailingScenario();
            AutomationScenarioResult result = null;

            yield return AutomationRuntimeHost.GetOrCreate().Runner.RunScenario(
                scenario,
                CreateTestOptions(),
                completed => result = completed);

            Assert.IsNotNull(result);
            Assert.AreEqual(AutomationStatus.Failed, result.Status);
            Assert.IsTrue(scenario.CleanupExecuted);
        }

        /// <summary>
        /// 완료되지 않는 조건 단계가 지정된 제한 시간 후 TimedOut 상태가 되는지 검증합니다.
        /// </summary>
        [UnityTest]
        public IEnumerator RunScenario_ReturnsTimedOutWhenConditionNeverCompletes()
        {
            AutomationScenarioResult result = null;

            yield return AutomationRuntimeHost.GetOrCreate().Runner.RunScenario(
                new TimeoutScenario(),
                CreateTestOptions(),
                completed => result = completed);

            Assert.IsNotNull(result);
            Assert.AreEqual(AutomationStatus.TimedOut, result.Status);
        }

        private static AutomationExecutionOptions CreateTestOptions()
        {
            return new AutomationExecutionOptions
            {
                CaptureScreenshotOnFailure = false,
                WriteJsonReport = false,
                FailOnErrorLog = true
            };
        }

        private sealed class PassingScenario : IAutomationScenario
        {
            private static readonly AutomationScenarioMetadata ScenarioMetadata =
                new AutomationScenarioMetadata("test.runner.pass", "Runner Pass");

            public bool CleanupExecuted { get; private set; }

            public AutomationScenarioMetadata Metadata => ScenarioMetadata;

            public void Build(AutomationScenarioBuilder builder)
            {
                builder
                    .Expect("success", _ => true, "failure")
                    .Cleanup("cleanup", _ => CleanupExecuted = true);
            }
        }

        private sealed class FailingScenario : IAutomationScenario
        {
            private static readonly AutomationScenarioMetadata ScenarioMetadata =
                new AutomationScenarioMetadata("test.runner.fail", "Runner Fail");

            public bool CleanupExecuted { get; private set; }

            public AutomationScenarioMetadata Metadata => ScenarioMetadata;

            public void Build(AutomationScenarioBuilder builder)
            {
                builder
                    .Expect("failure", _ => false, "의도한 검증 실패입니다.")
                    .Cleanup("cleanup", _ => CleanupExecuted = true);
            }
        }

        private sealed class TimeoutScenario : IAutomationScenario
        {
            private static readonly AutomationScenarioMetadata ScenarioMetadata =
                new AutomationScenarioMetadata("test.runner.timeout", "Runner Timeout");

            public AutomationScenarioMetadata Metadata => ScenarioMetadata;

            public void Build(AutomationScenarioBuilder builder)
            {
                builder.WaitUntil("timeout", _ => false, 0.05f, "의도한 제한 시간 초과입니다.");
            }
        }
    }
}
