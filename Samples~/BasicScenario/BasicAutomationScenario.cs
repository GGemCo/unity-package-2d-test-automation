using System.Collections;

namespace GGemCo2DTestAutomation.Samples
{
    /// <summary>
    /// 공통 Step, 단계 간 값 공유, 정리 흐름을 보여주는 기본 자동화 시나리오입니다.
    /// </summary>
    public sealed class BasicAutomationScenario : IAutomationScenario
    {
        private const string FrameCountKey = "sample.frame-count";
        private static readonly AutomationScenarioMetadata ScenarioMetadata =
            new AutomationScenarioMetadata(
                "sample.basic.frames",
                "Basic Automation Scenario",
                "세 프레임 동안 값을 증가시킨 뒤 기대 결과와 정리 단계를 검증합니다.",
                "Sample",
                "smoke");

        /// <inheritdoc />
        public AutomationScenarioMetadata Metadata => ScenarioMetadata;

        /// <inheritdoc />
        public void Build(AutomationScenarioBuilder builder)
        {
            builder
                .Do("샘플 상태 초기화", context => context.SetValue(FrameCountKey, 0))
                .Run("세 프레임 진행", CountFrames, 2f)
                .WaitUntil("프레임 값 갱신 대기", HasCompletedFrames, 2f)
                .Expect(
                    "최종 프레임 값 확인",
                    HasCompletedFrames,
                    "샘플 프레임 값이 기대값 3에 도달하지 않았습니다.")
                .Cleanup("샘플 정리 로그 기록", context => context.LogInfo("Basic Scenario 정리를 완료했습니다."));
        }

        private static IEnumerator CountFrames(AutomationContext context)
        {
            for (int i = 1; i <= 3; i++)
            {
                context.SetValue(FrameCountKey, i);
                yield return null;
            }
        }

        private static bool HasCompletedFrames(AutomationContext context)
        {
            return context.TryGetValue(FrameCountKey, out int frameCount) && frameCount == 3;
        }
    }
}
