using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 JSON 결과와 실패 스크린샷의 저장 경로 및 UTF-8 인코딩을 관리합니다.
    /// </summary>
    internal static class AutomationArtifactWriter
    {
        private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();

        /// <summary>
        /// 실패 화면 캡처를 요청하고 산출물 정보를 결과에 추가합니다.
        /// </summary>
        /// <param name="result">산출물을 연결할 시나리오 결과입니다.</param>
        /// <param name="options">산출물 저장 정책입니다.</param>
        /// <param name="errorMessage">저장 실패 시 전달할 오류 메시지입니다.</param>
        /// <returns>화면 캡처 요청이 성공하면 <see langword="true"/>입니다.</returns>
        internal static bool TryCaptureScreenshot(
            AutomationScenarioResult result,
            AutomationExecutionOptions options,
            out string errorMessage)
        {
            errorMessage = string.Empty;

            try
            {
                string directory = ResolveArtifactDirectory(options);
                Directory.CreateDirectory(directory);
                string path = Path.Combine(directory, BuildFileName(result.ScenarioId, "failure", ".png"));
                ScreenCapture.CaptureScreenshot(path);
                result.AddArtifact(new AutomationArtifact(AutomationArtifactKind.Screenshot, path));
                return true;
            }
            catch (Exception exception)
            {
                errorMessage = $"실패 화면을 저장하지 못했습니다. {exception.Message}";
                return false;
            }
        }

        /// <summary>
        /// 최종 실행 결과를 BOM 없는 UTF-8 JSON 파일로 저장합니다.
        /// </summary>
        /// <param name="result">파일로 직렬화할 시나리오 결과입니다.</param>
        /// <param name="options">산출물 저장 정책입니다.</param>
        /// <param name="reportPath">저장된 JSON 결과의 절대 경로입니다.</param>
        /// <param name="errorMessage">저장 실패 시 전달할 오류 메시지입니다.</param>
        /// <returns>JSON 결과 저장에 성공하면 <see langword="true"/>입니다.</returns>
        internal static bool TryWriteJsonReport(
            AutomationScenarioResult result,
            AutomationExecutionOptions options,
            out string reportPath,
            out string errorMessage)
        {
            reportPath = string.Empty;
            errorMessage = string.Empty;

            try
            {
                string directory = ResolveArtifactDirectory(options);
                Directory.CreateDirectory(directory);
                reportPath = Path.Combine(directory, BuildFileName(result.ScenarioId, "result", ".json"));
                result.AddArtifact(new AutomationArtifact(AutomationArtifactKind.Report, reportPath));

                string json = JsonUtility.ToJson(result, true);
                File.WriteAllText(reportPath, json, new UTF8Encoding(false));
                return true;
            }
            catch (Exception exception)
            {
                errorMessage = $"자동화 JSON 결과를 저장하지 못했습니다. {exception.Message}";
                return false;
            }
        }

        /// <summary>
        /// 실행 옵션 또는 기본 정책에서 산출물 저장 폴더의 절대 경로를 계산합니다.
        /// </summary>
        /// <param name="options">산출물 저장 정책입니다.</param>
        /// <returns>산출물을 저장할 절대 폴더 경로입니다.</returns>
        private static string ResolveArtifactDirectory(AutomationExecutionOptions options)
        {
            if (options != null && !string.IsNullOrWhiteSpace(options.ArtifactDirectory))
            {
                return Path.GetFullPath(options.ArtifactDirectory);
            }

            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TestResults", "Automation"));
        }

        /// <summary>
        /// 시나리오 ID와 UTC 시각을 조합해 충돌 가능성이 낮은 산출물 파일명을 생성합니다.
        /// </summary>
        /// <param name="scenarioId">산출물을 생성한 시나리오 ID입니다.</param>
        /// <param name="suffix">결과 종류를 나타내는 접미사입니다.</param>
        /// <param name="extension">점 문자를 포함한 파일 확장자입니다.</param>
        /// <returns>파일 시스템에서 사용할 산출물 파일명입니다.</returns>
        private static string BuildFileName(string scenarioId, string suffix, string extension)
        {
            string safeScenarioId = SanitizeFileName(scenarioId);
            string timestamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
            return $"{safeScenarioId}-{timestamp}-{suffix}{extension}";
        }

        /// <summary>
        /// 파일명에 사용할 수 없는 문자를 밑줄로 치환합니다.
        /// </summary>
        /// <param name="value">정리할 원본 문자열입니다.</param>
        /// <returns>파일명으로 안전하게 사용할 수 있는 문자열입니다.</returns>
        private static string SanitizeFileName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "automation";
            }

            StringBuilder builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char character = value[i];
                builder.Append(Array.IndexOf(InvalidFileNameChars, character) >= 0 ? '_' : character);
            }

            return builder.ToString();
        }
    }
}
