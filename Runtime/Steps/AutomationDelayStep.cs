using System;
using System.Collections;
using UnityEngine;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// Time.timeScale의 영향을 받지 않고 지정된 시간 동안 대기하는 단계입니다.
    /// </summary>
    public sealed class AutomationDelayStep : AutomationStepBase
    {
        private readonly float _delaySeconds;

        /// <summary>
        /// 실시간 대기 단계를 생성합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="delaySeconds">Time.timeScale과 무관하게 기다릴 시간입니다.</param>
        public AutomationDelayStep(string name, float delaySeconds)
            : base(name, Math.Max(0.1f, delaySeconds + 1f))
        {
            _delaySeconds = Math.Max(0f, delaySeconds);
        }

        /// <inheritdoc />
        public override IEnumerator Execute(AutomationStepContext context)
        {
            float endTime = Time.realtimeSinceStartup + _delaySeconds;
            while (Time.realtimeSinceStartup < endTime)
            {
                yield return null;
            }
        }
    }
}
