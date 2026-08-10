using System;
using System.Collections;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 단계의 공통 이름과 제한 시간 검증을 제공합니다.
    /// </summary>
    public abstract class AutomationStepBase : IAutomationStep
    {
        /// <summary>
        /// 자동화 단계의 공통 값을 초기화합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="timeoutSeconds">단계 제한 시간입니다.</param>
        /// <param name="timeoutMessage">제한 시간 초과 시 표시할 메시지입니다.</param>
        protected AutomationStepBase(string name, float timeoutSeconds, string timeoutMessage = "")
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("자동화 단계 이름은 비어 있을 수 없습니다.", nameof(name));
            }

            Name = name.Trim();
            TimeoutSeconds = timeoutSeconds;
            TimeoutMessage = timeoutMessage ?? string.Empty;
        }

        /// <inheritdoc />
        public string Name { get; }

        /// <inheritdoc />
        public float TimeoutSeconds { get; }

        /// <inheritdoc />
        public string TimeoutMessage { get; }

        /// <inheritdoc />
        public abstract IEnumerator Execute(AutomationStepContext context);
    }
}
