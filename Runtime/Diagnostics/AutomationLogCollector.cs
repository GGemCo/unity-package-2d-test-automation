using System;
using UnityEngine;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 실행 중 발생한 Unity 로그를 현재 자동화 결과로 전달합니다.
    /// </summary>
    internal sealed class AutomationLogCollector : IDisposable
    {
        private readonly AutomationContext _context;
        private bool _disposed;

        /// <summary>
        /// 로그 수집을 시작합니다.
        /// </summary>
        /// <param name="context">수집한 로그를 기록할 자동화 컨텍스트입니다.</param>
        internal AutomationLogCollector(AutomationContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            Application.logMessageReceived += OnLogMessageReceived;
        }

        /// <summary>
        /// 수집기가 받은 로그 중 Error, Assert, Exception이 있었는지 여부입니다.
        /// </summary>
        internal bool HasErrorLog { get; private set; }

        /// <summary>
        /// Unity 로그 이벤트 구독을 해제합니다.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Application.logMessageReceived -= OnLogMessageReceived;
            _disposed = true;
        }

        /// <summary>
        /// Unity 로그 이벤트를 자동화 결과 형식으로 전달합니다.
        /// </summary>
        /// <param name="condition">Unity 로그 메시지입니다.</param>
        /// <param name="stackTrace">Unity 로그 호출 스택입니다.</param>
        /// <param name="type">Unity 로그 종류입니다.</param>
        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
            {
                HasErrorLog = true;
            }

            _context.AddUnityLog(type, condition, stackTrace);
        }
    }
}
