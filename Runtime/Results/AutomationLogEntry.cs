using System;
using UnityEngine;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 실행 중 기록된 메시지 한 건입니다.
    /// </summary>
    [Serializable]
    public sealed class AutomationLogEntry
    {
        [SerializeField] private AutomationMessageSeverity severity;
        [SerializeField] private string message;
        [SerializeField] private string stackTrace;
        [SerializeField] private float elapsedSeconds;

        internal AutomationLogEntry(
            AutomationMessageSeverity severity,
            string message,
            string stackTrace,
            float elapsedSeconds)
        {
            this.severity = severity;
            this.message = message ?? string.Empty;
            this.stackTrace = stackTrace ?? string.Empty;
            this.elapsedSeconds = elapsedSeconds;
        }

        /// <summary>
        /// 메시지 심각도입니다.
        /// </summary>
        public AutomationMessageSeverity Severity => severity;

        /// <summary>
        /// 기록된 메시지입니다.
        /// </summary>
        public string Message => message;

        /// <summary>
        /// Unity 로그에서 전달된 호출 스택입니다.
        /// </summary>
        public string StackTrace => stackTrace;

        /// <summary>
        /// 시나리오 시작 후 메시지가 기록될 때까지의 경과 시간입니다.
        /// </summary>
        public float ElapsedSeconds => elapsedSeconds;
    }
}
