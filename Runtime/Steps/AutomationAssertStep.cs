using System;
using System.Collections;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 기대 조건을 한 번 평가하고 실패 원인을 결과에 기록하는 검증 단계입니다.
    /// </summary>
    public sealed class AutomationAssertStep : AutomationStepBase
    {
        private readonly Func<AutomationContext, bool> _condition;
        private readonly string _failureMessage;

        /// <summary>
        /// 조건 검증 단계를 생성합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="condition">기대 조건을 만족하면 <see langword="true"/>를 반환하는 함수입니다.</param>
        /// <param name="failureMessage">기대 조건을 만족하지 못했을 때 표시할 원인입니다.</param>
        public AutomationAssertStep(
            string name,
            Func<AutomationContext, bool> condition,
            string failureMessage)
            : base(name, 1f)
        {
            _condition = condition ?? throw new ArgumentNullException(nameof(condition));
            _failureMessage = string.IsNullOrWhiteSpace(failureMessage)
                ? $"기대 조건을 만족하지 못했습니다. step:{name}"
                : failureMessage;
        }

        /// <inheritdoc />
        public override IEnumerator Execute(AutomationStepContext context)
        {
            if (!_condition(context.Scenario))
            {
                context.Fail(_failureMessage);
            }

            yield break;
        }
    }
}
