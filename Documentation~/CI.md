# Unity Test Framework 및 CI 연결

## 1. Play Mode 테스트 래퍼

프로젝트 테스트 어셈블리에서 시나리오마다 얇은 UnityTest 래퍼를 작성합니다.

```csharp
using System.Collections;
using GGemCo2DTestAutomation.TestFramework;
using UnityEngine.TestTools;

public sealed class TimingBattleAutomationTests
{
    [UnityTest]
    public IEnumerator GuardianPhase2()
    {
        return AutomationUnityTest.Run(new GuardianPhase2Scenario());
    }
}
```

프로젝트 테스트 asmdef는 다음 어셈블리를 참조합니다.

- `GGemCo2DTestAutomation.Runtime`
- `GGemCo2DTestAutomation.TestFramework`
- 프로젝트 Scenario와 Driver가 사용하는 생산 어셈블리
- `TestAssemblies` optional Unity reference

로컬 또는 Git 종속성으로 설치한 패키지 자체 테스트를 Test Runner에 표시하려면 프로젝트 `Packages/manifest.json`의 `testables`에도 `com.ggemco.2d.test.automation`을 추가합니다. Embedded package로 개발하는 경우에는 별도 등록이 필요하지 않습니다.

## 2. 명령행 실행

Unity Test Framework의 표준 `-runTests`, `-testPlatform`, `-testResults`, `-testFilter` 인자를 사용합니다. 자동화 Runner는 상세 JSON과 실패 스크린샷을 추가로 `TestResults/Automation`에 기록합니다.

CI에서는 최소한 다음 산출물을 보존합니다.

- Unity Test Framework NUnit XML
- `TestResults/Automation/*.json`
- `TestResults/Automation/*.png`
- Unity Editor 로그

## 3. Suite 운영 권장

초기에는 테스트 클래스와 Category로 Suite를 구분합니다.

- Smoke: 로딩, 기본 전투, 저장 복원처럼 짧고 핵심적인 시나리오
- Regression: 보스 페이즈, Skill Combo, Quest처럼 기능별 주요 흐름
- Soak: 반복 맵 로드, 장시간 전투, 메모리 안정성 검증

Smoke는 모든 변경에 실행하고, Regression과 Soak는 실행 시간이 긴 별도 파이프라인으로 분리합니다.
