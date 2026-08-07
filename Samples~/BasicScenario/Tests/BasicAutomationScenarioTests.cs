using System.Collections;
using GGemCo2DTestAutomation.TestFramework;
using UnityEngine.TestTools;

namespace GGemCo2DTestAutomation.Samples.Tests
{
    /// <summary>
    /// Basic Scenario 샘플을 Unity Test Framework로 실행합니다.
    /// </summary>
    public sealed class BasicAutomationScenarioTests
    {
        /// <summary>
        /// 샘플 시나리오의 모든 단계와 정리가 성공하는지 검증합니다.
        /// </summary>
        [UnityTest]
        public IEnumerator BasicScenario_CompletesSuccessfully()
        {
            return AutomationUnityTest.Run(new BasicAutomationScenario());
        }
    }
}
