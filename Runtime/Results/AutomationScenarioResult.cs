using System;
using System.Collections.Generic;
using UnityEngine;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 시나리오 한 건의 전체 실행 결과입니다.
    /// </summary>
    [Serializable]
    public sealed class AutomationScenarioResult
    {
        [SerializeField] private string scenarioId;
        [SerializeField] private string displayName;
        [SerializeField] private AutomationStatus status;
        [SerializeField] private string startedAtUtc;
        [SerializeField] private float durationSeconds;
        [SerializeField] private string message;
        [SerializeField] private List<AutomationStepResult> steps = new List<AutomationStepResult>();
        [SerializeField] private List<AutomationLogEntry> logs = new List<AutomationLogEntry>();
        [SerializeField] private List<AutomationArtifact> artifacts = new List<AutomationArtifact>();

        internal AutomationScenarioResult(AutomationScenarioMetadata metadata)
        {
            scenarioId = metadata != null ? metadata.Id : "invalid-scenario";
            displayName = metadata != null ? metadata.DisplayName : "Invalid Scenario";
            status = AutomationStatus.Running;
            startedAtUtc = DateTime.UtcNow.ToString("O");
            message = string.Empty;
        }

        /// <summary>
        /// 실행한 시나리오의 안정적인 고유 ID입니다.
        /// </summary>
        public string ScenarioId => scenarioId;

        /// <summary>
        /// 시나리오 표시 이름입니다.
        /// </summary>
        public string DisplayName => displayName;

        /// <summary>
        /// 시나리오 최종 실행 상태입니다.
        /// </summary>
        public AutomationStatus Status => status;

        /// <summary>
        /// UTC ISO 8601 형식으로 기록된 실행 시작 시각입니다.
        /// </summary>
        public string StartedAtUtc => startedAtUtc;

        /// <summary>
        /// 시나리오 전체 실행 시간입니다.
        /// </summary>
        public float DurationSeconds => durationSeconds;

        /// <summary>
        /// 시나리오 실패, 예외 또는 취소 원인입니다.
        /// </summary>
        public string Message => message;

        /// <summary>
        /// 실행된 일반 단계와 정리 단계 결과입니다.
        /// </summary>
        public IReadOnlyList<AutomationStepResult> Steps => steps;

        /// <summary>
        /// 시나리오 실행 중 수집된 로그입니다.
        /// </summary>
        public IReadOnlyList<AutomationLogEntry> Logs => logs;

        /// <summary>
        /// 시나리오 실행으로 생성된 파일 산출물입니다.
        /// </summary>
        public IReadOnlyList<AutomationArtifact> Artifacts => artifacts;

        /// <summary>
        /// 단계 결과를 실행 순서대로 추가합니다.
        /// </summary>
        /// <param name="stepResult">추가할 단계 결과입니다.</param>
        internal void AddStep(AutomationStepResult stepResult)
        {
            if (stepResult != null)
            {
                steps.Add(stepResult);
            }
        }

        /// <summary>
        /// 실행 로그를 추가합니다.
        /// </summary>
        /// <param name="entry">추가할 로그 항목입니다.</param>
        internal void AddLog(AutomationLogEntry entry)
        {
            if (entry != null)
            {
                logs.Add(entry);
            }
        }

        /// <summary>
        /// 생성한 산출물 정보를 추가합니다.
        /// </summary>
        /// <param name="artifact">추가할 산출물 정보입니다.</param>
        internal void AddArtifact(AutomationArtifact artifact)
        {
            if (artifact != null)
            {
                artifacts.Add(artifact);
            }
        }

        /// <summary>
        /// 시나리오의 최종 상태와 실행 시간을 확정합니다.
        /// </summary>
        /// <param name="completedStatus">확정할 시나리오 상태입니다.</param>
        /// <param name="completedDurationSeconds">전체 실행 시간입니다.</param>
        /// <param name="completedMessage">실패, 예외 또는 취소 사유입니다.</param>
        internal void Complete(AutomationStatus completedStatus, float completedDurationSeconds, string completedMessage)
        {
            status = completedStatus;
            durationSeconds = completedDurationSeconds;
            message = completedMessage ?? string.Empty;
        }
    }
}
