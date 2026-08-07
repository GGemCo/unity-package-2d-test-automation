using System.Collections;
using System.Text;
using NUnit.Framework;

namespace GGemCo2DTestAutomation.TestFramework
{
    /// <summary>
    /// 프로젝트 자동화 시나리오를 Unity Test Framework의 Play Mode 테스트로 실행합니다.
    /// </summary>
    public static class AutomationUnityTest
    {
        /// <summary>
        /// 시나리오 완료까지 기다린 뒤 자동화 실패 상태를 NUnit 실패로 변환합니다.
        /// </summary>
        /// <param name="scenario">실행할 프로젝트 시나리오입니다.</param>
        /// <param name="options">실행 정책입니다. null이면 기본 옵션을 사용합니다.</param>
        /// <returns>UnityTest에서 반환할 실행 Coroutine입니다.</returns>
        public static IEnumerator Run(
            IAutomationScenario scenario,
            AutomationExecutionOptions options = null)
        {
            AutomationScenarioResult result = null;
            AutomationRuntimeHost host = AutomationRuntimeHost.GetOrCreate();

            yield return host.Runner.RunScenario(
                scenario,
                options,
                completedResult => result = completedResult);

            Assert.IsNotNull(result, "자동화 실행 결과가 생성되지 않았습니다.");
            Assert.AreEqual(
                AutomationStatus.Passed,
                result.Status,
                BuildFailureMessage(result));
        }

        private static string BuildFailureMessage(AutomationScenarioResult result)
        {
            if (result == null)
            {
                return "자동화 실행 결과가 null입니다.";
            }

            StringBuilder builder = new StringBuilder(256);
            builder.Append("시나리오 실패. id:")
                .Append(result.ScenarioId)
                .Append(", status:")
                .Append(result.Status)
                .Append(", message:")
                .Append(result.Message);

            for (int i = 0; i < result.Steps.Count; i++)
            {
                AutomationStepResult step = result.Steps[i];
                if (step.Status == AutomationStatus.Passed)
                {
                    continue;
                }

                builder.Append("\n- step:")
                    .Append(step.Name)
                    .Append(", status:")
                    .Append(step.Status)
                    .Append(", message:")
                    .Append(step.Message);
            }

            return builder.ToString();
        }
    }
}
