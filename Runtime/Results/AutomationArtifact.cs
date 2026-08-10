using System;
using UnityEngine;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 실행에서 생성한 파일 산출물 정보입니다.
    /// </summary>
    [Serializable]
    public sealed class AutomationArtifact
    {
        [SerializeField] private AutomationArtifactKind kind;
        [SerializeField] private string path;

        internal AutomationArtifact(AutomationArtifactKind kind, string path)
        {
            this.kind = kind;
            this.path = path ?? string.Empty;
        }

        /// <summary>
        /// 산출물 종류입니다.
        /// </summary>
        public AutomationArtifactKind Kind => kind;

        /// <summary>
        /// 산출물의 절대 파일 경로입니다.
        /// </summary>
        public string Path => path;
    }
}
