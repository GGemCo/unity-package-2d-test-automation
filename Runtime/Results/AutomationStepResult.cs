using System;
using UnityEngine;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 단계 한 건의 실행 결과입니다.
    /// </summary>
    [Serializable]
    public sealed class AutomationStepResult
    {
        [SerializeField] private string name;
        [SerializeField] private AutomationStatus status;
        [SerializeField] private float durationSeconds;
        [SerializeField] private string message;
        [SerializeField] private bool cleanup;

        internal AutomationStepResult(string name, bool cleanup)
        {
            this.name = name ?? string.Empty;
            this.cleanup = cleanup;
            status = AutomationStatus.Running;
            message = string.Empty;
        }

        /// <summary>
        /// 단계 표시 이름입니다.
        /// </summary>
        public string Name => name;

        /// <summary>
        /// 단계의 최종 실행 상태입니다.
        /// </summary>
        public AutomationStatus Status => status;

        /// <summary>
        /// 단계 실행에 걸린 시간입니다.
        /// </summary>
        public float DurationSeconds => durationSeconds;

        /// <summary>
        /// 실패, 예외 또는 취소 원인입니다.
        /// </summary>
        public string Message => message;

        /// <summary>
        /// 항상 실행되는 정리 단계인지 여부입니다.
        /// </summary>
        public bool IsCleanup => cleanup;

        /// <summary>
        /// 단계 실행 결과를 확정합니다.
        /// </summary>
        /// <param name="completedStatus">확정할 단계 상태입니다.</param>
        /// <param name="completedDurationSeconds">단계 실행 시간입니다.</param>
        /// <param name="completedMessage">실패, 예외 또는 취소 사유입니다.</param>
        internal void Complete(AutomationStatus completedStatus, float completedDurationSeconds, string completedMessage)
        {
            status = completedStatus;
            durationSeconds = completedDurationSeconds;
            message = completedMessage ?? string.Empty;
        }
    }
}
