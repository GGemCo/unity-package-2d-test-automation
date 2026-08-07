using System;
using System.Collections.Generic;
using UnityEngine;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 실행 중인 자동화 시나리오가 공유하는 서비스, 상태, 정리 작업을 관리합니다.
    /// </summary>
    public sealed class AutomationContext
    {
        private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();
        private readonly Dictionary<string, object> _values = new Dictionary<string, object>(StringComparer.Ordinal);
        private readonly List<Action> _cleanupActions = new List<Action>();
        private readonly AutomationCancellation _cancellation;
        private readonly AutomationScenarioResult _result;
        private readonly float _startedAtRealtime;

        internal AutomationContext(
            AutomationCancellation cancellation,
            AutomationScenarioResult result,
            float startedAtRealtime)
        {
            _cancellation = cancellation ?? throw new ArgumentNullException(nameof(cancellation));
            _result = result ?? throw new ArgumentNullException(nameof(result));
            _startedAtRealtime = startedAtRealtime;
        }

        /// <summary>
        /// 현재 실행에 취소가 요청되었는지 여부입니다.
        /// </summary>
        public bool IsCancellationRequested => _cancellation.IsCancellationRequested;

        /// <summary>
        /// 현재 실행의 취소 사유입니다.
        /// </summary>
        public string CancellationReason => _cancellation.Reason;

        /// <summary>
        /// 시나리오 컨텍스트 또는 Unity 로그 수집기를 통해 오류 메시지가 기록되었는지 여부입니다.
        /// </summary>
        internal bool HasErrorMessage { get; private set; }

        /// <summary>
        /// 프로젝트 Driver 또는 공유 서비스를 타입 기준으로 등록합니다.
        /// </summary>
        /// <typeparam name="T">등록할 서비스 인터페이스 또는 타입입니다.</typeparam>
        /// <param name="service">등록할 서비스 인스턴스입니다.</param>
        public void RegisterService<T>(T service) where T : class
        {
            if (IsUnityNull(service))
            {
                throw new ArgumentNullException(nameof(service));
            }

            _services[typeof(T)] = service;
        }

        /// <summary>
        /// 등록된 서비스를 조회합니다.
        /// </summary>
        /// <typeparam name="T">조회할 서비스 타입입니다.</typeparam>
        /// <param name="service">조회에 성공한 서비스입니다.</param>
        /// <returns>유효한 서비스가 등록되어 있으면 <see langword="true"/>입니다.</returns>
        public bool TryGetService<T>(out T service) where T : class
        {
            if (_services.TryGetValue(typeof(T), out object value) && value is T typedValue && !IsUnityNull(typedValue))
            {
                service = typedValue;
                return true;
            }

            service = null;
            return false;
        }

        /// <summary>
        /// 등록된 필수 서비스를 반환합니다.
        /// </summary>
        /// <typeparam name="T">조회할 서비스 타입입니다.</typeparam>
        /// <returns>등록된 서비스입니다.</returns>
        /// <exception cref="InvalidOperationException">유효한 서비스가 등록되어 있지 않을 때 발생합니다.</exception>
        public T GetRequiredService<T>() where T : class
        {
            if (TryGetService(out T service))
            {
                return service;
            }

            throw new InvalidOperationException($"필수 자동화 서비스를 찾을 수 없습니다. type:{typeof(T).FullName}");
        }

        /// <summary>
        /// 시나리오 단계 사이에서 공유할 값을 키 기준으로 저장합니다.
        /// </summary>
        /// <typeparam name="T">저장할 값 타입입니다.</typeparam>
        /// <param name="key">값을 구분할 키입니다.</param>
        /// <param name="value">저장할 값입니다.</param>
        public void SetValue<T>(string key, T value)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("공유 값 키는 비어 있을 수 없습니다.", nameof(key));
            }

            _values[key] = value;
        }

        /// <summary>
        /// 시나리오 단계 사이에서 공유한 값을 조회합니다.
        /// </summary>
        /// <typeparam name="T">조회할 값 타입입니다.</typeparam>
        /// <param name="key">값을 구분할 키입니다.</param>
        /// <param name="value">조회된 값입니다.</param>
        /// <returns>키와 타입이 일치하는 값이 있으면 <see langword="true"/>입니다.</returns>
        public bool TryGetValue<T>(string key, out T value)
        {
            if (!string.IsNullOrWhiteSpace(key) && _values.TryGetValue(key, out object stored) && stored is T typedValue)
            {
                value = typedValue;
                return true;
            }

            value = default;
            return false;
        }

        /// <summary>
        /// 시나리오 종료 시 역순으로 실행할 정리 작업을 등록합니다.
        /// </summary>
        /// <param name="cleanupAction">이벤트 해제, 정책 복원 등에 사용할 정리 작업입니다.</param>
        public void RegisterCleanup(Action cleanupAction)
        {
            if (cleanupAction == null)
            {
                throw new ArgumentNullException(nameof(cleanupAction));
            }

            _cleanupActions.Add(cleanupAction);
        }

        /// <summary>
        /// 시나리오 종료 시 역순으로 해제할 리소스를 등록합니다.
        /// </summary>
        /// <param name="disposable">해제할 리소스입니다.</param>
        public void RegisterCleanup(IDisposable disposable)
        {
            if (disposable == null)
            {
                throw new ArgumentNullException(nameof(disposable));
            }

            _cleanupActions.Add(disposable.Dispose);
        }

        /// <summary>
        /// 자동화 결과에 정보 메시지를 기록합니다.
        /// </summary>
        /// <param name="message">기록할 메시지입니다.</param>
        public void LogInfo(string message)
        {
            AddLog(AutomationMessageSeverity.Info, message, string.Empty);
        }

        /// <summary>
        /// 자동화 결과에 경고 메시지를 기록합니다.
        /// </summary>
        /// <param name="message">기록할 메시지입니다.</param>
        public void LogWarning(string message)
        {
            AddLog(AutomationMessageSeverity.Warning, message, string.Empty);
        }

        /// <summary>
        /// 자동화 결과에 오류 메시지를 기록합니다.
        /// </summary>
        /// <param name="message">기록할 메시지입니다.</param>
        public void LogError(string message)
        {
            AddLog(AutomationMessageSeverity.Error, message, string.Empty);
        }

        /// <summary>
        /// 등록된 정리 작업을 역순으로 실행하고 발생한 예외를 결과에 기록합니다.
        /// </summary>
        /// <returns>정리 작업 중 하나 이상 실패했으면 <see langword="false"/>입니다.</returns>
        internal bool ExecuteRegisteredCleanup()
        {
            bool success = true;

            for (int i = _cleanupActions.Count - 1; i >= 0; i--)
            {
                try
                {
                    _cleanupActions[i]?.Invoke();
                }
                catch (Exception exception)
                {
                    success = false;
                    AddLog(
                        AutomationMessageSeverity.Error,
                        $"등록된 정리 작업 실행 중 예외가 발생했습니다. index:{i}",
                        exception.ToString());
                }
            }

            _cleanupActions.Clear();
            return success;
        }

        /// <summary>
        /// Unity 로그 수집기에서 전달된 메시지를 현재 결과에 추가합니다.
        /// </summary>
        internal void AddUnityLog(LogType logType, string message, string stackTrace)
        {
            AutomationMessageSeverity severity = logType == LogType.Error ||
                                                 logType == LogType.Exception ||
                                                 logType == LogType.Assert
                ? AutomationMessageSeverity.Error
                : logType == LogType.Warning
                    ? AutomationMessageSeverity.Warning
                    : AutomationMessageSeverity.Info;

            AddLog(severity, message, stackTrace);
        }

        private void AddLog(AutomationMessageSeverity severity, string message, string stackTrace)
        {
            if (severity == AutomationMessageSeverity.Error)
            {
                HasErrorMessage = true;
            }

            _result.AddLog(new AutomationLogEntry(
                severity,
                message,
                stackTrace,
                Time.realtimeSinceStartup - _startedAtRealtime));
        }

        private static bool IsUnityNull<T>(T value) where T : class
        {
            if (value == null)
            {
                return true;
            }

            return value is UnityEngine.Object unityObject && unityObject == null;
        }
    }

    /// <summary>
    /// 실행 중인 자동화 시나리오의 취소 요청을 관리합니다.
    /// </summary>
    internal sealed class AutomationCancellation
    {
        /// <summary>
        /// 취소 요청 여부입니다.
        /// </summary>
        public bool IsCancellationRequested { get; private set; }

        /// <summary>
        /// 취소 요청 사유입니다.
        /// </summary>
        public string Reason { get; private set; } = string.Empty;

        /// <summary>
        /// 실행 중인 시나리오에 취소를 요청합니다.
        /// </summary>
        internal void Request(string reason)
        {
            if (IsCancellationRequested)
            {
                return;
            }

            IsCancellationRequested = true;
            Reason = string.IsNullOrWhiteSpace(reason) ? "사용자가 실행을 취소했습니다." : reason;
        }
    }

    /// <summary>
    /// 개별 단계가 실패 상태와 메시지를 실행기에 전달하는 컨텍스트입니다.
    /// </summary>
    public sealed class AutomationStepContext
    {
        internal AutomationStepContext(AutomationContext scenarioContext)
        {
            Scenario = scenarioContext ?? throw new ArgumentNullException(nameof(scenarioContext));
        }

        /// <summary>
        /// 시나리오 전체에서 공유하는 실행 컨텍스트입니다.
        /// </summary>
        public AutomationContext Scenario { get; }

        /// <summary>
        /// 단계가 검증 실패를 보고했는지 여부입니다.
        /// </summary>
        public bool HasFailed { get; private set; }

        /// <summary>
        /// 단계 검증 실패 메시지입니다.
        /// </summary>
        public string FailureMessage { get; private set; } = string.Empty;

        /// <summary>
        /// 현재 단계를 검증 실패로 표시합니다.
        /// </summary>
        /// <param name="message">기대값과 실제값을 포함한 실패 원인입니다.</param>
        public void Fail(string message)
        {
            if (HasFailed)
            {
                return;
            }

            HasFailed = true;
            FailureMessage = string.IsNullOrWhiteSpace(message) ? "자동화 단계 검증에 실패했습니다." : message;
        }
    }
}
