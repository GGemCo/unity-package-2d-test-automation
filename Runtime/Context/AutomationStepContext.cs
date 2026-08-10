using System;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 개별 단계가 실패 상태와 메시지를 실행기에 전달하는 컨텍스트입니다.
    /// </summary>
    public sealed class AutomationStepContext
    {
        internal AutomationStepContext(AutomationContext scenarioContext)
        {
            Scenario = scenarioContext ?? throw new ArgumentNullException(nameof(scenarioContext));
        }

        /// <summary>
        /// 시나리오 전체에서 공유하는 실행 컨텍스트입니다.
        /// </summary>
        public AutomationContext Scenario { get; }

        /// <summary>
        /// 단계가 검증 실패를 보고했는지 여부입니다.
        /// </summary>
        public bool HasFailed { get; private set; }

        /// <summary>
        /// 단계 검증 실패 메시지입니다.
        /// </summary>
        public string FailureMessage { get; private set; } = string.Empty;

        /// <summary>
        /// 현재 단계를 검증 실패로 표시합니다.
        /// </summary>
        /// <param name="message">기대값과 실제값을 포함한 실패 원인입니다.</param>
        public void Fail(string message)
        {
            if (HasFailed)
            {
                return;
            }

            HasFailed = true;
            FailureMessage = string.IsNullOrWhiteSpace(message) ? "자동화 단계 검증에 실패했습니다." : message;
        }
    }
}
