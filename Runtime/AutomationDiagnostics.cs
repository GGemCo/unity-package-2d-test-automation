using System;
using System.IO;
using System.Text;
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

        private void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Assert || type == LogType.Exception)
            {
                HasErrorLog = true;
            }

            _context.AddUnityLog(type, condition, stackTrace);
        }
    }

    /// <summary>
    /// 자동화 JSON 결과와 실패 스크린샷의 저장 경로 및 UTF-8 인코딩을 관리합니다.
    /// </summary>
    internal static class AutomationArtifactWriter
    {
        private static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();

        /// <summary>
        /// 실패 화면 캡처를 요청하고 산출물 정보를 결과에 추가합니다.
        /// </summary>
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

        private static string ResolveArtifactDirectory(AutomationExecutionOptions options)
        {
            if (options != null && !string.IsNullOrWhiteSpace(options.ArtifactDirectory))
            {
                return Path.GetFullPath(options.ArtifactDirectory);
            }

            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TestResults", "Automation"));
        }

        private static string BuildFileName(string scenarioId, string suffix, string extension)
        {
            string safeScenarioId = SanitizeFileName(scenarioId);
            string timestamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
            return $"{safeScenarioId}-{timestamp}-{suffix}{extension}";
        }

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
