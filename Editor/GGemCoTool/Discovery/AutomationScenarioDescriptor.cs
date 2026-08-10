using System;
using GGemCo2DTestAutomation;

namespace GGemCo2DTestAutomationEditor
{
    /// <summary>
    /// Editor에서 표시하고 실행할 수 있는 자동화 시나리오 타입 정보입니다.
    /// </summary>
    internal sealed class AutomationScenarioDescriptor
    {
        private readonly Type _scenarioType;

        /// <summary>
        /// 시나리오 타입과 메타데이터를 연결합니다.
        /// </summary>
        /// <param name="scenarioType">실행 시 인스턴스를 생성할 시나리오 타입입니다.</param>
        /// <param name="metadata">검색과 목록 표시에 사용할 시나리오 메타데이터입니다.</param>
        /// <param name="error">타입 검색 또는 메타데이터 검증 오류입니다.</param>
        internal AutomationScenarioDescriptor(Type scenarioType, AutomationScenarioMetadata metadata, string error)
        {
            _scenarioType = scenarioType;
            Metadata = metadata;
            Error = error ?? string.Empty;
            DisplayLabel = metadata == null
                ? scenarioType != null ? scenarioType.FullName : "Invalid Scenario"
                : $"[{metadata.Category}] {metadata.DisplayName}";
        }

        /// <summary>
        /// 시나리오 표시와 필터에 사용하는 메타데이터입니다.
        /// </summary>
        internal AutomationScenarioMetadata Metadata { get; }

        /// <summary>
        /// 목록에서 반복 생성하지 않고 재사용할 표시 문자열입니다.
        /// </summary>
        internal string DisplayLabel { get; }

        /// <summary>
        /// 타입 생성 또는 메타데이터 검증 중 확인된 오류입니다.
        /// </summary>
        internal string Error { get; private set; }

        /// <summary>
        /// 새 시나리오 인스턴스를 생성할 수 있는지 여부입니다.
        /// </summary>
        internal bool IsValid => _scenarioType != null && Metadata != null && string.IsNullOrEmpty(Error);

        /// <summary>
        /// 실행마다 상태가 분리되도록 새 시나리오 인스턴스를 생성합니다.
        /// </summary>
        /// <param name="scenario">생성된 시나리오 인스턴스입니다.</param>
        /// <param name="error">시나리오 생성 실패 원인입니다.</param>
        /// <returns>시나리오 생성에 성공하면 <see langword="true"/>입니다.</returns>
        internal bool TryCreate(out IAutomationScenario scenario, out string error)
        {
            scenario = null;
            error = string.Empty;

            if (!IsValid)
            {
                error = string.IsNullOrEmpty(Error) ? "유효하지 않은 자동화 시나리오입니다." : Error;
                return false;
            }

            try
            {
                scenario = Activator.CreateInstance(_scenarioType) as IAutomationScenario;
                if (scenario != null)
                {
                    return true;
                }

                error = $"시나리오 타입을 생성하지 못했습니다. type:{_scenarioType.FullName}";
                return false;
            }
            catch (Exception exception)
            {
                error = $"시나리오 생성 중 예외가 발생했습니다. type:{_scenarioType.FullName}, error:{exception.Message}";
                return false;
            }
        }

        /// <summary>
        /// 중복 ID 등 검색 이후 확인된 오류를 기록합니다.
        /// </summary>
        /// <param name="error">목록에 표시할 검증 오류입니다.</param>
        internal void SetError(string error)
        {
            Error = error ?? string.Empty;
        }
    }
}
