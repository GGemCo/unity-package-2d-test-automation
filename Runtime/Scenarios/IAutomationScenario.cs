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
}
