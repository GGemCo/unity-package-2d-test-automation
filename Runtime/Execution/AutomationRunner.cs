using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 시나리오를 한 번에 하나씩 실행하고 단계별 결과와 정리 수명주기를 관리합니다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AutomationRunner : MonoBehaviour
    {
        private readonly Stack<IEnumerator> _enumeratorStack = new Stack<IEnumerator>(4);

        private AutomationCancellation _cancellation;
        private AutomationContext _activeContext;
        private AutomationLogCollector _logCollector;
        private Coroutine _activeCoroutine;

        /// <summary>
        /// 시나리오가 실행 중인지 여부입니다.
        /// </summary>
        public bool IsRunning { get; private set; }

        /// <summary>
        /// 현재 실행 중인 단계 이름입니다.
        /// </summary>
        public string CurrentStepName { get; private set; } = string.Empty;

        /// <summary>
        /// 가장 최근에 완료된 시나리오 결과입니다.
        /// </summary>
        public AutomationScenarioResult LastResult { get; private set; }

        /// <summary>
        /// 실행 상태 또는 현재 단계가 변경될 때 발생합니다.
        /// </summary>
        public event Action StateChanged;

        /// <summary>
        /// 시나리오 실행과 JSON 결과 저장까지 완료되었을 때 발생합니다.
        /// </summary>
        public event Action<AutomationScenarioResult> ScenarioCompleted;

        /// <summary>
        /// Editor 도구 등 Coroutine을 직접 관리하지 않는 호출자를 위해 시나리오 실행을 시작합니다.
        /// </summary>
        /// <param name="scenario">실행할 프로젝트 시나리오입니다.</param>
        /// <param name="options">실행 정책입니다. null이면 기본 옵션을 사용합니다.</param>
        /// <returns>실행을 시작했으면 <see langword="true"/>입니다.</returns>
        public bool StartScenario(IAutomationScenario scenario, AutomationExecutionOptions options = null)
        {
            if (IsRunning || scenario == null)
            {
                return false;
            }

            _activeCoroutine = StartCoroutine(RunScenario(scenario, options));
            return true;
        }

        /// <summary>
        /// Unity Test Framework 또는 다른 Coroutine에서 기다릴 수 있도록 시나리오를 실행합니다.
        /// </summary>
        /// <param name="scenario">실행할 프로젝트 시나리오입니다.</param>
        /// <param name="options">실행 정책입니다. null이면 기본 옵션을 사용합니다.</param>
        /// <param name="completed">실행 완료 결과를 받을 콜백입니다.</param>
        /// <returns>시나리오 전체 실행 Coroutine입니다.</returns>
        public IEnumerator RunScenario(
            IAutomationScenario scenario,
            AutomationExecutionOptions options = null,
            Action<AutomationScenarioResult> completed = null)
        {
            if (IsRunning)
            {
                AutomationScenarioResult rejectedResult = CreateRejectedResult(
                    scenario,
                    "다른 자동화 시나리오가 실행 중입니다.");
                InvokeCompletedCallback(completed, rejectedResult);
                yield break;
            }

            if (scenario == null)
            {
                AutomationScenarioResult rejectedResult = CreateRejectedResult(
                    null,
                    "실행할 자동화 시나리오가 null입니다.");
                InvokeCompletedCallback(completed, rejectedResult);
                yield break;
            }

            AutomationExecutionOptions runOptions = (options ?? AutomationExecutionOptions.CreateDefault())
                .CreateSanitizedCopy();
            float scenarioStartedAt = Time.realtimeSinceStartup;

            AutomationScenarioMetadata metadata;
            try
            {
                metadata = scenario.Metadata;
                if (metadata == null)
                {
                    throw new InvalidOperationException("시나리오 메타데이터가 null입니다.");
                }
            }
            catch (Exception exception)
            {
                AutomationScenarioResult rejectedResult = CreateRejectedResult(
                    null,
                    $"시나리오 메타데이터를 읽지 못했습니다. {exception}");
                InvokeCompletedCallback(completed, rejectedResult);
                yield break;
            }

            AutomationScenarioResult result = new AutomationScenarioResult(metadata);
            _cancellation = new AutomationCancellation();
            _activeContext = new AutomationContext(_cancellation, result, scenarioStartedAt);
            _logCollector = new AutomationLogCollector(_activeContext);
            IsRunning = true;
            CurrentStepName = string.Empty;
            _activeContext.LogConsoleInfo(BuildScenarioStartMessage(metadata, runOptions));
            NotifyStateChanged();

            AutomationScenarioPlan plan = null;
            AutomationStatus finalStatus = AutomationStatus.Running;
            string finalMessage = string.Empty;

            try
            {
                AutomationScenarioBuilder builder = new AutomationScenarioBuilder();
                scenario.Build(builder);
                plan = builder.BuildPlan();
            }
            catch (Exception exception)
            {
                finalStatus = AutomationStatus.Error;
                finalMessage = $"시나리오 실행 계획 구성 중 예외가 발생했습니다. {exception}";
            }

            if (plan != null && finalStatus == AutomationStatus.Running)
            {
                for (int i = 0; i < plan.Steps.Count; i++)
                {
                    IAutomationStep step = plan.Steps[i];
                    AutomationStepResult stepResult = new AutomationStepResult(step.Name, false);
                    result.AddStep(stepResult);

                    yield return ExecuteStep(
                        step,
                        stepResult,
                        _activeContext,
                        runOptions.DefaultStepTimeoutSeconds,
                        false);

                    if (stepResult.Status != AutomationStatus.Passed)
                    {
                        finalStatus = stepResult.Status;
                        finalMessage = stepResult.Message;
                        break;
                    }
                }
            }

            // 일반 단계가 실패하더라도 시나리오가 명시한 정리 단계는 끝까지 실행합니다.
            if (plan != null)
            {
                for (int i = 0; i < plan.CleanupSteps.Count; i++)
                {
                    IAutomationStep cleanupStep = plan.CleanupSteps[i];
                    AutomationStepResult cleanupResult = new AutomationStepResult(cleanupStep.Name, true);
                    result.AddStep(cleanupResult);

                    yield return ExecuteStep(
                        cleanupStep,
                        cleanupResult,
                        _activeContext,
                        runOptions.DefaultCleanupTimeoutSeconds,
                        true);

                    if (cleanupResult.Status != AutomationStatus.Passed && finalStatus == AutomationStatus.Running)
                    {
                        finalStatus = cleanupResult.Status == AutomationStatus.Failed
                            ? AutomationStatus.Error
                            : cleanupResult.Status;
                        finalMessage = $"정리 단계 실행에 실패했습니다. {cleanupResult.Message}";
                    }
                }
            }

            bool registeredCleanupSucceeded = _activeContext.ExecuteRegisteredCleanup();
            if (!registeredCleanupSucceeded && finalStatus == AutomationStatus.Running)
            {
                finalStatus = AutomationStatus.Error;
                finalMessage = "등록된 정리 작업 중 하나 이상 실패했습니다.";
            }

            if (runOptions.FailOnErrorLog &&
                (_logCollector.HasErrorLog || _activeContext.HasErrorMessage) &&
                finalStatus == AutomationStatus.Running)
            {
                finalStatus = AutomationStatus.Failed;
                finalMessage = "시나리오 실행 중 예상하지 못한 Unity Error, Assert 또는 Exception 로그가 발생했습니다.";
            }

            if (finalStatus == AutomationStatus.Running)
            {
                finalStatus = AutomationStatus.Passed;
            }

            if (finalStatus != AutomationStatus.Passed && runOptions.CaptureScreenshotOnFailure)
            {
                if (!AutomationArtifactWriter.TryCaptureScreenshot(result, runOptions, out string screenshotError))
                {
                    _activeContext.LogWarning(screenshotError);
                }
                else
                {
                    // CaptureScreenshot이 현재 프레임 렌더링을 마칠 수 있도록 한 프레임 기다립니다.
                    yield return new WaitForEndOfFrame();
                }
            }

            float durationSeconds = Time.realtimeSinceStartup - scenarioStartedAt;
            result.Complete(finalStatus, durationSeconds, finalMessage);
            _logCollector.Dispose();
            _logCollector = null;

            if (runOptions.WriteJsonReport &&
                !AutomationArtifactWriter.TryWriteJsonReport(
                    result,
                    runOptions,
                    out _,
                    out string reportError))
            {
                _activeContext.LogWarning(reportError);
            }

            LastResult = result;
            IsRunning = false;
            CurrentStepName = string.Empty;
            _activeCoroutine = null;
            _activeContext = null;
            _cancellation = null;
            NotifyStateChanged();

            InvokeCompletedCallback(completed, result);
            NotifyScenarioCompleted(result);
        }

        /// <summary>
        /// 실행 중인 시나리오에 안전한 취소를 요청합니다.
        /// </summary>
        /// <param name="reason">결과에 기록할 취소 사유입니다.</param>
        public void Cancel(string reason = "")
        {
            _cancellation?.Request(reason);
        }

        /// <summary>
        /// 자동화 시나리오 시작 시 Console에 표시할 메타데이터와 실행 옵션 요약을 생성합니다.
        /// </summary>
        /// <param name="metadata">실행할 시나리오의 메타데이터입니다.</param>
        /// <param name="options">이번 실행에 적용된 정규화 실행 옵션입니다.</param>
        /// <returns>시나리오 식별 정보와 주요 실행 정책을 포함한 한 줄 메시지입니다.</returns>
        private static string BuildScenarioStartMessage(
            AutomationScenarioMetadata metadata,
            AutomationExecutionOptions options)
        {
            string tags = metadata.Tags.Count > 0
                ? string.Join(",", metadata.Tags)
                : string.Empty;

            return $"시나리오 시작. id:{metadata.Id}, name:{metadata.DisplayName}, " +
                   $"category:{metadata.Category}, tags:[{tags}], " +
                   $"defaultStepTimeout:{options.DefaultStepTimeoutSeconds:F2}, " +
                   $"failOnErrorLog:{options.FailOnErrorLog}, description:{metadata.Description}";
        }

        private IEnumerator ExecuteStep(
            IAutomationStep step,
            AutomationStepResult stepResult,
            AutomationContext context,
            float defaultTimeoutSeconds,
            bool cleanup)
        {
            CurrentStepName = step.Name;
            NotifyStateChanged();

            float startedAt = Time.realtimeSinceStartup;
            float timeoutSeconds = step.TimeoutSeconds > 0f ? step.TimeoutSeconds : defaultTimeoutSeconds;
            AutomationStatus completionStatus = AutomationStatus.Running;
            string completionMessage = string.Empty;
            AutomationStepContext stepContext = new AutomationStepContext(context);
            IEnumerator rootEnumerator = null;

            try
            {
                rootEnumerator = step.Execute(stepContext);
                if (rootEnumerator == null)
                {
                    throw new InvalidOperationException($"자동화 단계가 실행 열거자를 반환하지 않았습니다. step:{step.Name}");
                }
            }
            catch (Exception exception)
            {
                completionStatus = AutomationStatus.Error;
                completionMessage = exception.ToString();
            }

            _enumeratorStack.Clear();
            if (rootEnumerator != null)
            {
                _enumeratorStack.Push(rootEnumerator);
            }

            while (_enumeratorStack.Count > 0 && completionStatus == AutomationStatus.Running)
            {
                if (!cleanup && context.IsCancellationRequested)
                {
                    completionStatus = AutomationStatus.Cancelled;
                    completionMessage = context.CancellationReason;
                    break;
                }

                if (Time.realtimeSinceStartup - startedAt >= timeoutSeconds)
                {
                    completionStatus = AutomationStatus.TimedOut;
                    completionMessage = string.IsNullOrWhiteSpace(step.TimeoutMessage)
                        ? $"단계 제한 시간을 초과했습니다. step:{step.Name}, timeout:{timeoutSeconds:0.###}초"
                        : step.TimeoutMessage;
                    break;
                }

                IEnumerator currentEnumerator = _enumeratorStack.Peek();
                bool movedNext = false;
                object yielded = null;

                try
                {
                    movedNext = currentEnumerator.MoveNext();
                    if (movedNext)
                    {
                        yielded = currentEnumerator.Current;
                    }
                }
                catch (Exception exception)
                {
                    completionStatus = AutomationStatus.Error;
                    completionMessage = exception.ToString();
                }

                if (completionStatus != AutomationStatus.Running)
                {
                    break;
                }

                if (!movedNext)
                {
                    DisposeTopEnumerator();
                    continue;
                }

                // 중첩 IEnumerator를 직접 펼쳐 실행해야 내부 예외와 단계 제한 시간을 실행기가 관찰할 수 있습니다.
                if (yielded is IEnumerator nestedEnumerator)
                {
                    _enumeratorStack.Push(nestedEnumerator);
                    continue;
                }

                if (yielded is AsyncOperation asyncOperation)
                {
                    while (!asyncOperation.isDone && completionStatus == AutomationStatus.Running)
                    {
                        if (!cleanup && context.IsCancellationRequested)
                        {
                            completionStatus = AutomationStatus.Cancelled;
                            completionMessage = context.CancellationReason;
                            break;
                        }

                        if (Time.realtimeSinceStartup - startedAt >= timeoutSeconds)
                        {
                            completionStatus = AutomationStatus.TimedOut;
                            completionMessage = string.IsNullOrWhiteSpace(step.TimeoutMessage)
                                ? $"비동기 작업 제한 시간을 초과했습니다. step:{step.Name}, timeout:{timeoutSeconds:0.###}초"
                                : step.TimeoutMessage;
                            break;
                        }

                        yield return null;
                    }

                    continue;
                }

                // null, WaitForEndOfFrame, WaitForFixedUpdate 등 Unity 기본 YieldInstruction은 호출자에게 전달합니다.
                yield return yielded;
            }

            DisposeAllEnumerators();

            if (completionStatus == AutomationStatus.Running)
            {
                if (stepContext.HasFailed)
                {
                    completionStatus = AutomationStatus.Failed;
                    completionMessage = stepContext.FailureMessage;
                }
                else
                {
                    completionStatus = AutomationStatus.Passed;
                }
            }

            stepResult.Complete(
                completionStatus,
                Time.realtimeSinceStartup - startedAt,
                completionMessage);

            CurrentStepName = string.Empty;
            NotifyStateChanged();
        }

        private void DisposeTopEnumerator()
        {
            IEnumerator enumerator = _enumeratorStack.Pop();
            if (enumerator is IDisposable disposable)
            {
                try
                {
                    disposable.Dispose();
                }
                catch (Exception exception)
                {
                    _activeContext?.LogWarning($"자동화 단계 열거자 해제 중 예외가 발생했습니다. {exception.Message}");
                }
            }
        }

        private void DisposeAllEnumerators()
        {
            while (_enumeratorStack.Count > 0)
            {
                DisposeTopEnumerator();
            }
        }

        private static AutomationScenarioResult CreateRejectedResult(IAutomationScenario scenario, string message)
        {
            AutomationScenarioMetadata metadata = null;
            try
            {
                metadata = scenario?.Metadata;
            }
            catch
            {
                // 거부 결과 생성 중에는 원래 오류 메시지를 보존하기 위해 메타데이터 예외를 무시합니다.
            }

            if (metadata == null)
            {
                metadata = new AutomationScenarioMetadata("invalid-scenario", "Invalid Scenario");
            }

            AutomationScenarioResult result = new AutomationScenarioResult(metadata);
            result.Complete(AutomationStatus.Error, 0f, message);
            return result;
        }

        private void NotifyStateChanged()
        {
            Action handlers = StateChanged;
            if (handlers == null)
            {
                return;
            }

            Delegate[] invocationList = handlers.GetInvocationList();
            for (int i = 0; i < invocationList.Length; i++)
            {
                try
                {
                    ((Action)invocationList[i]).Invoke();
                }
                catch (Exception exception)
                {
                    _activeContext?.LogError($"자동화 상태 변경 수신자에서 예외가 발생했습니다. {exception}");
                }
            }
        }

        private void InvokeCompletedCallback(
            Action<AutomationScenarioResult> completed,
            AutomationScenarioResult result)
        {
            if (completed == null)
            {
                return;
            }

            try
            {
                completed.Invoke(result);
            }
            catch (Exception exception)
            {
                result.AddLog(new AutomationLogEntry(
                    AutomationMessageSeverity.Error,
                    $"자동화 완료 콜백에서 예외가 발생했습니다. {exception.Message}",
                    exception.ToString(),
                    result.DurationSeconds));
            }
        }

        private void NotifyScenarioCompleted(AutomationScenarioResult result)
        {
            Action<AutomationScenarioResult> handlers = ScenarioCompleted;
            if (handlers == null)
            {
                return;
            }

            Delegate[] invocationList = handlers.GetInvocationList();
            for (int i = 0; i < invocationList.Length; i++)
            {
                try
                {
                    ((Action<AutomationScenarioResult>)invocationList[i]).Invoke(result);
                }
                catch (Exception exception)
                {
                    result.AddLog(new AutomationLogEntry(
                        AutomationMessageSeverity.Error,
                        $"자동화 완료 이벤트 수신자에서 예외가 발생했습니다. {exception.Message}",
                        exception.ToString(),
                        result.DurationSeconds));
                }
            }
        }

        private void OnDestroy()
        {
            if (_activeCoroutine != null)
            {
                StopCoroutine(_activeCoroutine);
                _activeCoroutine = null;
            }

            _cancellation?.Request("자동화 실행기가 파괴되어 실행이 중단되었습니다.");
            DisposeAllEnumerators();
            _activeContext?.ExecuteRegisteredCleanup();
            _logCollector?.Dispose();

            _logCollector = null;
            _activeContext = null;
            _cancellation = null;
            IsRunning = false;
            CurrentStepName = string.Empty;
        }
    }
}
