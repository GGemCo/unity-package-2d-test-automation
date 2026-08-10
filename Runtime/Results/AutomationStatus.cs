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
}
