using System.Collections;

namespace GGemCo2DTestAutomation
{
    /// <summary>
    /// 자동화 시나리오에서 실행할 한 개의 명명된 작업을 정의합니다.
    /// </summary>
    public interface IAutomationStep
    {
        /// <summary>
        /// 결과와 Editor 진행 상태에 표시할 단계 이름입니다.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// 단계별 제한 시간입니다. 0 이하면 실행 옵션의 기본값을 사용합니다.
        /// </summary>
        float TimeoutSeconds { get; }

        /// <summary>
        /// 제한 시간 초과 시 결과에 기록할 메시지입니다.
        /// </summary>
        string TimeoutMessage { get; }

        /// <summary>
        /// 현재 단계를 실행합니다.
        /// </summary>
        /// <param name="context">시나리오 컨텍스트와 실패 보고 기능을 제공하는 단계 컨텍스트입니다.</param>
        /// <returns>여러 프레임에 걸쳐 진행할 Coroutine입니다.</returns>
        IEnumerator Execute(AutomationStepContext context);
    }
}
