using System;
using System.Collections;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 여러 프레임에 걸친 프로젝트 Coroutine 작업 단계입니다.
    /// </summary>
    public sealed class AutomationCoroutineStep : AutomationStepBase
    {
        private readonly Func<AutomationContext, IEnumerator> _routineFactory;

        /// <summary>
        /// Coroutine 작업 단계를 생성합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="routineFactory">실행 시점에 Coroutine을 생성하는 함수입니다.</param>
        /// <param name="timeoutSeconds">단계 제한 시간입니다.</param>
        public AutomationCoroutineStep(
            string name,
            Func<AutomationContext, IEnumerator> routineFactory,
            float timeoutSeconds = 0f)
            : base(name, timeoutSeconds)
        {
            _routineFactory = routineFactory ?? throw new ArgumentNullException(nameof(routineFactory));
        }

        /// <inheritdoc />
        public override IEnumerator Execute(AutomationStepContext context)
        {
            IEnumerator routine = _routineFactory(context.Scenario);
            if (routine == null)
            {
                context.Fail($"Coroutine 단계가 실행 열거자를 반환하지 않았습니다. step:{Name}");
                yield break;
            }

            yield return routine;
        }
    }
}
