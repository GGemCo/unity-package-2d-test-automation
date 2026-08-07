using System;
using System.Collections;
using System.Collections.Generic;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 프로젝트별 자동화 시나리오가 구현해야 하는 실행 정의입니다.
    /// </summary>
    public interface IAutomationScenario
    {
        /// <summary>
        /// 시나리오 검색, 표시, 결과 기록에 사용할 메타데이터입니다.
        /// </summary>
        AutomationScenarioMetadata Metadata { get; }

        /// <summary>
        /// 준비, 행동, 검증, 정리 단계를 실행 순서대로 구성합니다.
        /// </summary>
        /// <param name="builder">공통 자동화 단계를 등록할 빌더입니다.</param>
        void Build(AutomationScenarioBuilder builder);
    }

    /// <summary>
    /// 시나리오의 일반 단계와 항상 실행되는 정리 단계를 보관하는 실행 계획입니다.
    /// </summary>
    public sealed class AutomationScenarioPlan
    {
        private readonly IAutomationStep[] _steps;
        private readonly IAutomationStep[] _cleanupSteps;

        internal AutomationScenarioPlan(IAutomationStep[] steps, IAutomationStep[] cleanupSteps)
        {
            _steps = steps ?? Array.Empty<IAutomationStep>();
            _cleanupSteps = cleanupSteps ?? Array.Empty<IAutomationStep>();
        }

        /// <summary>
        /// 실패 또는 취소 전까지 순서대로 실행할 일반 단계입니다.
        /// </summary>
        public IReadOnlyList<IAutomationStep> Steps => _steps;

        /// <summary>
        /// 일반 단계 결과와 관계없이 순서대로 실행할 정리 단계입니다.
        /// </summary>
        public IReadOnlyList<IAutomationStep> CleanupSteps => _cleanupSteps;
    }

    /// <summary>
    /// 코드 기반 시나리오의 공통 Step을 구성합니다.
    /// </summary>
    public sealed class AutomationScenarioBuilder
    {
        private readonly List<IAutomationStep> _steps = new List<IAutomationStep>();
        private readonly List<IAutomationStep> _cleanupSteps = new List<IAutomationStep>();

        /// <summary>
        /// 즉시 완료되는 동기 작업 단계를 추가합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="action">실행할 프로젝트 작업입니다.</param>
        /// <param name="timeoutSeconds">단계 제한 시간입니다. 0 이하면 실행 옵션의 기본값을 사용합니다.</param>
        /// <returns>연속 호출을 위한 현재 빌더입니다.</returns>
        public AutomationScenarioBuilder Do(
            string name,
            Action<AutomationContext> action,
            float timeoutSeconds = 0f)
        {
            _steps.Add(new AutomationActionStep(name, action, timeoutSeconds));
            return this;
        }

        /// <summary>
        /// 여러 프레임에 걸쳐 실행되는 Coroutine 단계를 추가합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="routineFactory">실행 시점에 Coroutine을 생성하는 함수입니다.</param>
        /// <param name="timeoutSeconds">단계 제한 시간입니다. 0 이하면 실행 옵션의 기본값을 사용합니다.</param>
        /// <returns>연속 호출을 위한 현재 빌더입니다.</returns>
        public AutomationScenarioBuilder Run(
            string name,
            Func<AutomationContext, IEnumerator> routineFactory,
            float timeoutSeconds = 0f)
        {
            _steps.Add(new AutomationCoroutineStep(name, routineFactory, timeoutSeconds));
            return this;
        }

        /// <summary>
        /// 조건이 만족될 때까지 매 프레임 확인하는 대기 단계를 추가합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="condition">완료 여부를 반환하는 조건입니다.</param>
        /// <param name="timeoutSeconds">단계 제한 시간입니다. 0 이하면 실행 옵션의 기본값을 사용합니다.</param>
        /// <param name="timeoutMessage">제한 시간 초과 시 표시할 원인입니다.</param>
        /// <returns>연속 호출을 위한 현재 빌더입니다.</returns>
        public AutomationScenarioBuilder WaitUntil(
            string name,
            Func<AutomationContext, bool> condition,
            float timeoutSeconds = 0f,
            string timeoutMessage = "")
        {
            _steps.Add(new AutomationWaitUntilStep(name, condition, timeoutSeconds, timeoutMessage));
            return this;
        }

        /// <summary>
        /// 지정된 실시간 동안 기다리는 단계를 추가합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="delaySeconds">Time.timeScale과 무관하게 기다릴 시간입니다.</param>
        /// <returns>연속 호출을 위한 현재 빌더입니다.</returns>
        public AutomationScenarioBuilder Delay(string name, float delaySeconds)
        {
            _steps.Add(new AutomationDelayStep(name, delaySeconds));
            return this;
        }

        /// <summary>
        /// 기대 조건을 한 번 평가하는 검증 단계를 추가합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="condition">기대 조건을 만족하면 <see langword="true"/>를 반환하는 함수입니다.</param>
        /// <param name="failureMessage">기대 조건을 만족하지 못했을 때 표시할 원인입니다.</param>
        /// <returns>연속 호출을 위한 현재 빌더입니다.</returns>
        public AutomationScenarioBuilder Expect(
            string name,
            Func<AutomationContext, bool> condition,
            string failureMessage)
        {
            _steps.Add(new AutomationAssertStep(name, condition, failureMessage));
            return this;
        }

        /// <summary>
        /// 결과와 관계없이 실행할 동기 정리 단계를 추가합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="action">정책 복원, 입력 중단 등에 사용할 정리 작업입니다.</param>
        /// <param name="timeoutSeconds">정리 단계 제한 시간입니다. 0 이하면 실행 옵션의 기본값을 사용합니다.</param>
        /// <returns>연속 호출을 위한 현재 빌더입니다.</returns>
        public AutomationScenarioBuilder Cleanup(
            string name,
            Action<AutomationContext> action,
            float timeoutSeconds = 0f)
        {
            _cleanupSteps.Add(new AutomationActionStep(name, action, timeoutSeconds));
            return this;
        }

        /// <summary>
        /// 결과와 관계없이 실행할 Coroutine 정리 단계를 추가합니다.
        /// </summary>
        /// <param name="name">결과에 표시할 단계 이름입니다.</param>
        /// <param name="routineFactory">실행 시점에 정리 Coroutine을 생성하는 함수입니다.</param>
        /// <param name="timeoutSeconds">정리 단계 제한 시간입니다. 0 이하면 실행 옵션의 기본값을 사용합니다.</param>
        /// <returns>연속 호출을 위한 현재 빌더입니다.</returns>
        public AutomationScenarioBuilder CleanupRoutine(
            string name,
            Func<AutomationContext, IEnumerator> routineFactory,
            float timeoutSeconds = 0f)
        {
            _cleanupSteps.Add(new AutomationCoroutineStep(name, routineFactory, timeoutSeconds));
            return this;
        }

        /// <summary>
        /// 직접 구현한 일반 단계를 추가합니다.
        /// </summary>
        /// <param name="step">추가할 자동화 단계입니다.</param>
        /// <returns>연속 호출을 위한 현재 빌더입니다.</returns>
        public AutomationScenarioBuilder Add(IAutomationStep step)
        {
            _steps.Add(ValidateStep(step));
            return this;
        }

        /// <summary>
        /// 직접 구현한 정리 단계를 추가합니다.
        /// </summary>
        /// <param name="step">추가할 자동화 정리 단계입니다.</param>
        /// <returns>연속 호출을 위한 현재 빌더입니다.</returns>
        public AutomationScenarioBuilder AddCleanup(IAutomationStep step)
        {
            _cleanupSteps.Add(ValidateStep(step));
            return this;
        }

        /// <summary>
        /// 현재까지 등록된 단계를 수정할 수 없는 실행 계획으로 복사합니다.
        /// </summary>
        /// <returns>일반 단계와 정리 단계가 담긴 실행 계획입니다.</returns>
        public AutomationScenarioPlan BuildPlan()
        {
            return new AutomationScenarioPlan(_steps.ToArray(), _cleanupSteps.ToArray());
        }

        private static IAutomationStep ValidateStep(IAutomationStep step)
        {
            return step ?? throw new ArgumentNullException(nameof(step));
        }
    }
}
