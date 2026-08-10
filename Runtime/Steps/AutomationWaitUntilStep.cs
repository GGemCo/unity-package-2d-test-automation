using System;
using System.Collections;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 조건이 만족될 때까지 매 프레임 확인하는 대기 단계입니다.
    /// </summary>
    public sealed class AutomationWaitUntilStep : AutomationStepBase
    {
        private readonly Func<AutomationContext, bool> _condition;

        /// <summary>
        /// 조건 대기 단계를 생성합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="condition">완료 여부를 반환하는 조건입니다.</param>
        /// <param name="timeoutSeconds">단계 제한 시간입니다.</param>
        /// <param name="timeoutMessage">제한 시간 초과 시 표시할 원인입니다.</param>
        public AutomationWaitUntilStep(
            string name,
            Func<AutomationContext, bool> condition,
            float timeoutSeconds = 0f,
            string timeoutMessage = "")
            : base(name, timeoutSeconds, timeoutMessage)
        {
            _condition = condition ?? throw new ArgumentNullException(nameof(condition));
        }

        /// <inheritdoc />
        public override IEnumerator Execute(AutomationStepContext context)
        {
            // 폴링 간격을 한 프레임으로 유지해 조건 확인용 컬렉션이나 YieldInstruction을 반복 생성하지 않습니다.
            while (!_condition(context.Scenario))
            {
                yield return null;
            }
        }
    }
}
