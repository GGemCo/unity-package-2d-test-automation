using System;
using System.Collections;
using UnityEngine;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 시나리오에서 실행할 한 개의 명명된 작업을 정의합니다.
    /// </summary>
    public interface IAutomationStep
    {
        /// <summary>
        /// 결과와 Editor 진행 상태에 표시할 단계 이름입니다.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// 단계별 제한 시간입니다. 0 이하면 실행 옵션의 기본값을 사용합니다.
        /// </summary>
        float TimeoutSeconds { get; }

        /// <summary>
        /// 제한 시간 초과 시 결과에 기록할 메시지입니다.
        /// </summary>
        string TimeoutMessage { get; }

        /// <summary>
        /// 현재 단계를 실행합니다.
        /// </summary>
        /// <param name="context">시나리오 컨텍스트와 실패 보고 기능을 제공하는 단계 컨텍스트입니다.</param>
        /// <returns>여러 프레임에 걸쳐 진행할 Coroutine입니다.</returns>
        IEnumerator Execute(AutomationStepContext context);
    }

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

    /// <summary>
    /// 한 프레임 안에서 완료되는 프로젝트 작업 단계입니다.
    /// </summary>
    public sealed class AutomationActionStep : AutomationStepBase
    {
        private readonly Action<AutomationContext> _action;

        /// <summary>
        /// 동기 작업 단계를 생성합니다.
        /// </summary>
        public AutomationActionStep(string name, Action<AutomationContext> action, float timeoutSeconds = 0f)
            : base(name, timeoutSeconds)
        {
            _action = action ?? throw new ArgumentNullException(nameof(action));
        }

        /// <inheritdoc />
        public override IEnumerator Execute(AutomationStepContext context)
        {
            _action(context.Scenario);
            yield break;
        }
    }

    /// <summary>
    /// 여러 프레임에 걸친 프로젝트 Coroutine 작업 단계입니다.
    /// </summary>
    public sealed class AutomationCoroutineStep : AutomationStepBase
    {
        private readonly Func<AutomationContext, IEnumerator> _routineFactory;

        /// <summary>
        /// Coroutine 작업 단계를 생성합니다.
        /// </summary>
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

    /// <summary>
    /// 조건이 만족될 때까지 매 프레임 확인하는 대기 단계입니다.
    /// </summary>
    public sealed class AutomationWaitUntilStep : AutomationStepBase
    {
        private readonly Func<AutomationContext, bool> _condition;

        /// <summary>
        /// 조건 대기 단계를 생성합니다.
        /// </summary>
        public AutomationWaitUntilStep(
            string name,
            Func<AutomationContext, bool> condition,
            float timeoutSeconds = 0f,
            string timeoutMessage = "")
            : base(name, timeoutSeconds, timeoutMessage)
        {
            _condition = condition ?? throw new ArgumentNullException(nameof(condition));
        }

        /// <inheritdoc />
        public override IEnumerator Execute(AutomationStepContext context)
        {
            // 폴링 간격을 한 프레임으로 유지해 조건 확인용 컬렉션이나 YieldInstruction을 반복 생성하지 않습니다.
            while (!_condition(context.Scenario))
            {
                yield return null;
            }
        }
    }

    /// <summary>
    /// Time.timeScale의 영향을 받지 않고 지정된 시간 동안 대기하는 단계입니다.
    /// </summary>
    public sealed class AutomationDelayStep : AutomationStepBase
    {
        private readonly float _delaySeconds;

        /// <summary>
        /// 실시간 대기 단계를 생성합니다.
        /// </summary>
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
