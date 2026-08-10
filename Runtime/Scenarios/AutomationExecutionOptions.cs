using System;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 실행 시간과 실패 판정 정책을 정의합니다.
    /// </summary>
    [Serializable]
    public sealed class AutomationExecutionOptions
    {
        private const float MinimumTimeoutSeconds = 0.1f;

        /// <summary>
        /// 단계에 별도 제한 시간이 없을 때 사용할 기본 제한 시간입니다.
        /// </summary>
        public float DefaultStepTimeoutSeconds = 15f;

        /// <summary>
        /// 정리 단계에 별도 제한 시간이 없을 때 사용할 기본 제한 시간입니다.
        /// </summary>
        public float DefaultCleanupTimeoutSeconds = 5f;

        /// <summary>
        /// 시나리오 실행 중 발생한 Unity Error 또는 Exception 로그를 실패로 판정할지 여부입니다.
        /// </summary>
        public bool FailOnErrorLog = true;

        /// <summary>
        /// 실패 시 현재 화면을 캡처할지 여부입니다.
        /// </summary>
        public bool CaptureScreenshotOnFailure = true;

        /// <summary>
        /// 시나리오 완료 시 JSON 결과 파일을 저장할지 여부입니다.
        /// </summary>
        public bool WriteJsonReport = true;

        /// <summary>
        /// JSON 결과와 스크린샷을 저장할 폴더입니다. 비어 있으면 프로젝트의 TestResults/Automation을 사용합니다.
        /// </summary>
        public string ArtifactDirectory = string.Empty;

        /// <summary>
        /// 기본 실행 옵션을 생성합니다.
        /// </summary>
        /// <returns>기본값이 적용된 새 실행 옵션입니다.</returns>
        public static AutomationExecutionOptions CreateDefault()
        {
            return new AutomationExecutionOptions();
        }

        /// <summary>
        /// 실행 중 외부 변경의 영향을 받지 않도록 옵션을 복사하고 유효 범위로 보정합니다.
        /// </summary>
        /// <returns>안전하게 보정된 새 실행 옵션입니다.</returns>
        internal AutomationExecutionOptions CreateSanitizedCopy()
        {
            return new AutomationExecutionOptions
            {
                DefaultStepTimeoutSeconds = Math.Max(MinimumTimeoutSeconds, DefaultStepTimeoutSeconds),
                DefaultCleanupTimeoutSeconds = Math.Max(MinimumTimeoutSeconds, DefaultCleanupTimeoutSeconds),
                FailOnErrorLog = FailOnErrorLog,
                CaptureScreenshotOnFailure = CaptureScreenshotOnFailure,
                WriteJsonReport = WriteJsonReport,
                ArtifactDirectory = ArtifactDirectory ?? string.Empty
            };
        }
    }
}
