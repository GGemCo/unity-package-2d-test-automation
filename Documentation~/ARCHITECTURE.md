# GGemCo 2D Test Automation 아키텍처

## 1. 목적

이 패키지는 GGemCo 2D 게임 프로젝트의 Play Mode 시나리오를 동일한 실행 규약으로 반복 검증하기 위한 상위 테스트 계층입니다.

생산 패키지는 Test Automation을 참조하지 않습니다. Test Automation도 Core, Control, Skill, Affect, AI BT, Quest 또는 TimingBattle 타입을 직접 참조하지 않습니다. 각 프로젝트의 테스트 어셈블리가 필요한 생산 어셈블리와 Test Automation을 함께 참조합니다.

```text
Test Project Scenario
├── GGemCo2DTestAutomation.Runtime
├── GGemCo2DCore
├── GGemCo2DControl
├── GGemCo2DSkill
└── TimingBattle
```

이 방향을 유지하면 테스트 기능 때문에 생산 패키지의 의존성 계약이 변경되지 않습니다.

## 2. 주요 구성 요소

### `IAutomationScenario`

프로젝트별 테스트 흐름을 정의합니다. `Metadata`는 검색과 CI 필터에 사용할 안정적인 ID를 제공하고, `Build`는 실행 단계를 구성합니다.

시나리오 인스턴스는 실행마다 새로 생성됩니다. 실행 중 변하는 값은 시나리오 필드보다 `AutomationContext` 또는 프로젝트 Driver가 소유해야 합니다.

### `AutomationScenarioBuilder`

다음 공통 단계를 제공합니다.

| API | 용도 |
|---|---|
| `Do` | 한 프레임 안에서 완료되는 준비 또는 행동 |
| `Run` | 여러 프레임에 걸친 Coroutine 작업 |
| `WaitUntil` | 조건이 만족될 때까지 프레임 단위 대기 |
| `Delay` | Time.timeScale과 무관한 짧은 실시간 대기 |
| `Expect` | 기대 조건을 한 번 평가하는 검증 |
| `Cleanup` | 결과와 관계없이 실행하는 동기 정리 |
| `CleanupRoutine` | 결과와 관계없이 실행하는 Coroutine 정리 |

### `AutomationRunner`

한 번에 하나의 시나리오만 실행합니다.

```text
Build Plan
→ 일반 Step 순차 실행
→ 실패/예외/타임아웃/취소 판정
→ Cleanup Step 실행
→ 등록된 정리 콜백 역순 실행
→ Unity 오류 로그 판정
→ 실패 스크린샷
→ JSON 결과 저장
```

일반 단계는 첫 실패에서 중단합니다. 정리 단계는 앞선 결과와 관계없이 모두 실행합니다.

Editor 실행 창의 시나리오 반복 횟수는 Runner 한 건의 내부 루프가 아닙니다. 각 반복이 끝날 때마다
정리 단계를 완료한 뒤 새 시나리오 인스턴스를 생성하여 다음 실행을 시작합니다. 실패, 오류,
제한 시간 초과 또는 사용자 취소가 발생하면 남은 반복은 시작하지 않습니다.

### `AutomationContext`

프로젝트 Driver와 단계 간 값을 공유합니다.

- `RegisterService<T>` / `GetRequiredService<T>`: 프로젝트 Driver 등록 및 조회
- `SetValue<T>` / `TryGetValue<T>`: 단계 사이의 간단한 실행 값 공유
- `RegisterCleanup`: 이벤트 구독, 정책 억제 토큰, 임시 리소스 해제 등록
- `LogInfo`, `LogWarning`, `LogError`: JSON 결과에 메시지 기록
- `LogConsoleInfo`: 공통 접두사로 Unity Console에 출력하고 실행 중인 로그 수집기를 통해 JSON 결과에도 기록

등록된 정리 작업은 LIFO 순서로 실행됩니다. 상태를 변경한 시점과 가장 가까운 곳에서 복원 작업을 함께 등록합니다.

## 3. 프로젝트 Driver 경계

Scenario가 `SceneGame.Instance`, `InputManager.Instance` 등에 직접 접근하지 않도록 프로젝트 Driver에서 감쌉니다.

Driver의 책임은 다음과 같습니다.

- 씬과 맵 전환 후 교체된 Unity Object 참조 재연결
- 이벤트 구독과 해제
- 실제 게임 Runtime API 호출
- Addressables 비동기 완료 후 대상 수명 재검사
- 입력, Coroutine, 정책 토큰의 종료 정리
- 실패 가능한 작업을 bool 또는 명확한 결과로 변환

## 4. Runtime / Editor / Test Framework 경계

- `GGemCo2DTestAutomation.Runtime`: UnityEngine과 BCL만 참조합니다.
- `GGemCo2DTestAutomation.Editor`: Runtime을 참조하고 Editor 실행 창과 TypeCache 검색을 제공합니다.
- `GGemCo2DTestAutomation.TestFramework`: 테스트 어셈블리로만 컴파일되며 NUnit 결과 변환을 담당합니다.
- `Tests/Editor`: 패키지 자체의 순수 구조 테스트입니다.

Runtime에는 `UnityEditor` 또는 NUnit 참조를 추가하지 않습니다.

### 폴더 및 타입 배치

Runtime과 Editor의 최상위 타입은 검색과 변경 범위를 명확히 하기 위해 역할별 폴더와 개별 C# 파일로 분리합니다.
폴더가 나뉘어도 namespace와 asmdef 경계는 변경하지 않습니다.

```text
Runtime/
├── Context/       # 실행 공유 상태, 단계 컨텍스트, 취소 상태
├── Diagnostics/   # Unity 로그 수집과 결과 산출물 저장
├── Execution/     # 시나리오 실행기와 Runtime 호스트
├── Results/       # 상태 enum과 실행 결과 모델
├── Scenarios/     # 시나리오 계약, 메타데이터, 빌더, 실행 옵션
└── Steps/         # 공통 자동화 단계 계약과 구현

Editor/GGemCoTool/
├── Config/        # 메뉴 및 Editor 설정
├── Discovery/     # 시나리오 타입 검색과 설명자
└── Runner/        # 자동화 실행 EditorWindow
```

public 또는 internal 최상위 타입은 원칙적으로 타입명과 같은 파일에 둡니다. 특정 테스트에서만 사용하는
private 중첩 fixture와 특정 설정 클래스에서만 의미가 있는 중첩 enum은 사용 위치에 함께 둡니다.

## 5. 시간 및 Coroutine 규칙

- 타임아웃은 `Time.realtimeSinceStartup` 기준입니다.
- 조건 대기는 `yield return null`로 매 프레임 확인합니다.
- `IEnumerator` 중첩은 Runner가 직접 펼쳐 예외와 타임아웃을 관찰합니다.
- `AsyncOperation`은 완료까지 매 프레임 확인합니다.
- `WaitForSeconds`나 외부 `Coroutine`처럼 내부 상태를 관찰할 수 없는 YieldInstruction은 타임아웃 반응이 늦어질 수 있으므로 시나리오 Step에서는 사용을 피합니다.
- 긴 작업은 `WaitUntil` 또는 매 프레임 진행되는 Coroutine으로 작성합니다.

## 6. 결과 상태

| 상태 | 의미 |
|---|---|
| `Passed` | 모든 일반 단계와 정리가 성공 |
| `Failed` | 기대 조건 실패 또는 오류 로그 감지 |
| `Error` | 시나리오 구성, 실행 또는 정리 중 예외 |
| `TimedOut` | 단계별 제한 시간 초과 |
| `Cancelled` | 사용자 또는 외부 실행기 취소 |
| `Skipped` | 향후 전제 조건 기반 건너뛰기에 사용 |

JSON 결과와 스크린샷은 기본적으로 `TestResults/Automation`에 생성됩니다.
