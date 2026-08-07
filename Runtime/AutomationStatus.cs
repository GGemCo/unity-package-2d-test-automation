namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 시나리오 또는 단계의 실행 상태를 정의합니다.
    /// </summary>
    public enum AutomationStatus
    {
        NotRun = 0,
        Running = 1,
        Passed = 2,
        Failed = 3,
        Error = 4,
        TimedOut = 5,
        Cancelled = 6,
        Skipped = 7
    }

    /// <summary>
    /// 자동화 실행 중 기록하는 메시지의 심각도를 정의합니다.
    /// </summary>
    public enum AutomationMessageSeverity
    {
        Info = 0,
        Warning = 1,
        Error = 2
    }

    /// <summary>
    /// 자동화 실행 결과에 첨부되는 산출물 종류를 정의합니다.
    /// </summary>
    public enum AutomationArtifactKind
    {
        Report = 0,
        Screenshot = 1,
        Log = 2
    }
}
