# GGemCo 2D Test Automation

GGemCo 2D 프로젝트의 Play Mode 게임 시나리오를 코드로 구성하고 반복 실행하기 위한 자동화 패키지입니다.

이 패키지는 공통 실행 엔진만 제공합니다. 맵 이동, 플레이어 입력, 몬스터 생성처럼 게임 구조를 알아야 하는 작업은 각 프로젝트의 테스트 어셈블리에서 Driver와 Scenario로 구현합니다.

## 주요 기능

- 이름 있는 Step 단위 실행 및 결과 기록
- Step별 실시간 타임아웃
- 실행 취소와 실패 후 Cleanup 보장
- 프로젝트 Driver를 등록하는 타입 기반 서비스 컨텍스트
- Unity Error/Assert/Exception 로그 수집
- 실패 스크린샷 및 BOM 없는 UTF-8 JSON 결과 저장
- Editor 실행 창과 Unity Test Framework Play Mode 어댑터

## 빠른 시작

1. Package Manager에서 `Basic Scenario` 샘플을 Import합니다.
2. Unity Play Mode로 진입합니다.
3. `GGemCo > Test Automation > Runner` 메뉴를 엽니다.
4. `[Sample] Basic Automation Scenario`를 선택하고 실행합니다.

프로젝트 시나리오는 `IAutomationScenario`를 구현하고 `AutomationScenarioBuilder`에 준비, 행동, 검증, 정리 단계를 등록합니다.

```csharp
public void Build(AutomationScenarioBuilder builder)
{
    builder
        .Do("테스트 상태 준비", Prepare)
        .WaitUntil("게임 로딩 대기", IsGameReady, 10f)
        .Do("공격 요청", RequestAttack)
        .Expect("몬스터 처치 확인", IsMonsterKilled, "몬스터가 처치되지 않았습니다.")
        .Cleanup("입력과 정책 복원", Cleanup);
}
```

상세한 구조와 프로젝트 적용 규칙은 다음 문서를 참고합니다.

- `Documentation~/ARCHITECTURE.md`
- `Documentation~/SCENARIO_AUTHORING.md`
- `Documentation~/CI.md`

## 결과 경로

기본 결과 경로는 프로젝트 루트의 `TestResults/Automation`입니다. `AutomationExecutionOptions.ArtifactDirectory`로 별도 경로를 지정할 수 있습니다.
