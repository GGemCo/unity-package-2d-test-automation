namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 실행 중인 자동화 시나리오의 취소 요청을 관리합니다.
    /// </summary>
    internal sealed class AutomationCancellation
    {
        /// <summary>
        /// 취소 요청 여부입니다.
        /// </summary>
        public bool IsCancellationRequested { get; private set; }

        /// <summary>
        /// 취소 요청 사유입니다.
        /// </summary>
        public string Reason { get; private set; } = string.Empty;

        /// <summary>
        /// 실행 중인 시나리오에 취소를 요청합니다.
        /// </summary>
        /// <param name="reason">사용자 또는 외부 실행기가 전달한 취소 사유입니다.</param>
        internal void Request(string reason)
        {
            if (IsCancellationRequested)
            {
                return;
            }

            IsCancellationRequested = true;
            Reason = string.IsNullOrWhiteSpace(reason) ? "사용자가 실행을 취소했습니다." : reason;
        }
    }
}
