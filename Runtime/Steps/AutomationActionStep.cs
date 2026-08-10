using System;
using System.Collections;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 한 프레임 안에서 완료되는 프로젝트 작업 단계입니다.
    /// </summary>
    public sealed class AutomationActionStep : AutomationStepBase
    {
        private readonly Action<AutomationContext> _action;

        /// <summary>
        /// 동기 작업 단계를 생성합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="action">실행할 프로젝트 작업입니다.</param>
        /// <param name="timeoutSeconds">단계 제한 시간입니다.</param>
        public AutomationActionStep(string name, Action<AutomationContext> action, float timeoutSeconds = 0f)
            : base(name, timeoutSeconds)
        {
            _action = action ?? throw new ArgumentNullException(nameof(action));
        }

        /// <inheritdoc />
        public override IEnumerator Execute(AutomationStepContext context)
        {
            _action(context.Scenario);
            yield break;
        }
    }
}
