using System;
using System.Collections.Generic;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 시나리오의 일반 단계와 항상 실행되는 정리 단계를 보관하는 실행 계획입니다.
    /// </summary>
    public sealed class AutomationScenarioPlan
    {
        private readonly IAutomationStep[] _steps;
        private readonly IAutomationStep[] _cleanupSteps;

        internal AutomationScenarioPlan(IAutomationStep[] steps, IAutomationStep[] cleanupSteps)
        {
            _steps = steps ?? Array.Empty<IAutomationStep>();
            _cleanupSteps = cleanupSteps ?? Array.Empty<IAutomationStep>();
        }

        /// <summary>
        /// 실패 또는 취소 전까지 순서대로 실행할 일반 단계입니다.
        /// </summary>
        public IReadOnlyList<IAutomationStep> Steps => _steps;

        /// <summary>
        /// 일반 단계 결과와 관계없이 순서대로 실행할 정리 단계입니다.
        /// </summary>
        public IReadOnlyList<IAutomationStep> CleanupSteps => _cleanupSteps;
    }
}
