# 프로젝트 시나리오 작성 가이드

## 1. 권장 프로젝트 폴더

```text
Assets/Tests/Automation/
├── Drivers/
├── Scenarios/
├── Profiles/
├── PlayMode/
└── <ProjectName>.Automation.Tests.asmdef
```

프로젝트 Driver와 Scenario는 테스트 어셈블리 안에 두어 일반 게임 빌드에서 제외합니다.

## 2. 시나리오 ID 규칙

시나리오 ID는 결과 이력과 CI 필터에서 사용하는 저장 키로 취급합니다.

```text
<project>.<feature>.<case>
```

예시:

```text
timing-battle.combat.basic
timing-battle.guardian.phase2
timing-battle.skill-combo.entry
```

표시 이름을 변경해도 ID는 유지합니다. ID를 변경하면 기존 결과 이력과 CI 필터 마이그레이션이 필요합니다.

## 3. Arrange / Act / Assert / Cleanup

각 Step의 이름만으로 실패 지점을 알 수 있도록 작성합니다.

```csharp
public void Build(AutomationScenarioBuilder builder)
{
    builder
        .Do("가디언 테스트 Driver 등록", RegisterDriver)
        .Run("가디언 맵 로드", LoadGuardianMap, 15f)
        .WaitUntil("플레이어와 보스 준비 대기", IsCombatReady, 10f)
        .Do("기본 공격 시작", StartAttack)
        .WaitUntil("보스 2페이즈 진입 대기", IsGuardianPhase2, 30f)
        .Expect("플레이어 생존 확인", IsPlayerAlive, "2페이즈 진입 전에 플레이어가 사망했습니다.")
        .Cleanup("공격 입력 중단", StopAttack)
        .Cleanup("테스트 정책 복원", RestorePolicies);
}
```

## 4. Driver 등록과 정리

Driver가 이벤트를 구독하거나 정책 토큰을 획득하면 같은 단계에서 정리 작업도 등록합니다.

```csharp
private static void RegisterDriver(AutomationContext context)
{
    TimingBattleAutomationDriver driver = new TimingBattleAutomationDriver();
    driver.Bind();

    context.RegisterService<ITimingBattleAutomationDriver>(driver);
    context.RegisterCleanup(driver);
}
```

`RegisterCleanup`은 역순으로 호출되므로 획득 순서의 반대로 안전하게 해제할 수 있습니다.

## 5. 안정적인 대기 조건

- 고정 초 대기보다 게임 이벤트 또는 상태 조건을 사용합니다.
- 모든 `WaitUntil`에 기능에 맞는 제한 시간을 명시합니다.
- `Find*`, `GetComponent`, 테이블 전체 순회를 매 프레임 호출하지 않습니다.
- Driver가 참조를 캐시하고 씬/맵 로드 이벤트에서 갱신합니다.
- 수치 UI 문자열보다 Runtime 상태를 직접 검증합니다.

## 6. 테스트 상태 격리

- 테스트 전용 저장 슬롯 또는 메모리 저장소를 사용합니다.
- Random Seed를 고정하고 결과에 함께 기록합니다.
- Time.timeScale, 입력 정책, 맵 종료 억제 등 전역 상태는 반드시 복원합니다.
- 시나리오 종료 후 남아 있는 Coroutine, 이벤트 구독, Addressables Handle이 없어야 합니다.
- 여러 시나리오가 같은 싱글톤 상태를 공유한다면 시나리오 시작 전에 명시적으로 초기화합니다.

## 7. 기존 자동 전투 도구 이전 기준

`TimingBattleAutoCombatTestRunner`의 책임은 다음처럼 분리하는 것을 권장합니다.

| 기존 책임 | 이전 위치 |
|---|---|
| Player/InputManager 재연결 | `TimingBattleAutomationDriver` |
| MonsterKilled 이벤트 구독 | Driver의 `Bind`/`Dispose` |
| 맵 완료 정책 억제 토큰 | Driver + `RegisterCleanup` |
| 맵 반복 로드 | Scenario Step |
| 공격 가능 영역 대기 | `WaitUntil` |
| 공격 요청 | Driver API |
| 생존 몬스터 및 반복 횟수 검증 | `Expect` |

먼저 기존 도구와 동일한 동작을 새 Scenario로 옮긴 후, 검증 항목을 단계적으로 추가합니다.
