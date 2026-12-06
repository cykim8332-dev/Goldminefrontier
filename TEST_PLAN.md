# TEST_PLAN — 테스트 계획

> 출처: MASTER_PLAN_150.md PART F(필수 테스트 기준), 규칙 55~68. 자동 테스트 실행 방법은 6절(STEP 019 확정).

## 1. 결과 표기
- 모든 테스트 결과는 **통과 / 실패 / 미실행**으로 표기한다. 미실행이면 이유와 언제 실행할지 적는다.
- 개발자가 직접 확인한 항목은 "사용자 확인"으로, AI가 도구로 검증한 항목은 근거(로그·수치)와 함께 적는다.

## 2. 테스트 종류
| 종류 | 도구 | 언제 |
|---|---|---|
| 컴파일 검사 | Unity 콘솔(MCP `read_console`), VS Code 진단 | 모든 코드 변경 후 |
| Edit Mode 자동 테스트 | Unity Test Framework 1.6.0 (`Assets/_Game/Tests`) | 핵심 계산 로직(경제, 재고, 채굴, 금 계산 등) |
| Play Mode 자동 테스트 | Unity Test Framework | 실제 게임 행동 |
| 수동 테스트 | 개발자가 Unity 에디터에서 실행 | 자동화가 어려운 화면·조작 |
| 회귀 테스트 | 기존 자동 테스트 전체 재실행 | 단계 완료 전 |
| 실기기 테스트 | Galaxy A52s, adb, Unity Profiler | STEP 020, 036, 089, 110, 119, 127~131 등 |

## 3. 필수 테스트 기준 (기능별)
- **경제**: 자금 부족 시 구매 불가 / 같은 구매 요청 중복 처리 방지 / 판매한 금만큼 정확히 자금 증가 / 급여·운영비 중복 차감 방지
- **자원**: 광맥 매장량 음수 방지 / 차량 적재량 초과 방지 / 저장소 용량 초과 방지 / 운송 전후 자원 총량 보존 / 광석 품위·금 함유량 보존 / 금 생산 중복 방지
- **AI**: 광부 중복 작업 배정 방지 / 장비 중복 탑승 방지 / 이동 불가 목적지 처리 / 차량 정체 감지 / 작업 취소 후 예약 해제 / 제거된 개체 참조 방지
- **건설**: 건물 중복 배치 방지 / 맵 경계 침범 방지 / 도로 접근 불가 건물 검사 / 건설 실패 시 비용 미차감 / 철거 시 저장 자원 처리
- **전투**: 제압된 대상 중복 공격 방지 / 금 탈취 중복 처리 방지 / 금 회수 중복 처리 방지 / 탈출한 도둑의 금 중복 회수 방지
- **저장**: 저장 전후 자금·재고·고유 ID 일치 / 운송 중인 광석 복원 / 탈취된 금 복원 / 손상 파일 복구 / 이전 저장 버전 처리
- **온라인**: 같은 이벤트 중복 제출 방지 / 시즌 경계 처리 / 계정별 데이터 분리 / 중복 보상 방지 / 연결 실패 시 오프라인 유지

## 4. 실기기 테스트 기준 정보
| 항목 | 값 |
|---|---|
| 기기 | Galaxy A52s 5G (SM-A528N), Android 14 / API 34 |
| 칩·메모리 | Snapdragon 778G, RAM 약 6GB |
| 화면 | 1080×2400 (20:9) |
| 연결 | USB 디버깅, Unity SDK adb (`.../AndroidPlayer/SDK/platform-tools/adb.exe`) |
| 목표 | 30FPS 안정, 발열·메모리 증가 없음 |

## 5. 알려진 제약
- Unity 창이 비활성이면 에디터가 절전되어 플레이 모드 프레임이 거의 진행되지 않는다(KNOWN_ISSUES KI-010). 시간 경과가 필요한 검증은 자동 테스트(시간 주입) 또는 개발자 화면 확인으로 한다.
- 빌드 검증: Android 개발 빌드 후 `aapt2 dump badging`으로 패키지명·targetSdk·방향 등을 확인할 수 있다.

## 6. 자동 검사 실행 방법 (STEP 019 확정)

### 6.1 테스트 위치와 구성
| 어셈블리 | 폴더 | 실행 환경 | 현재 테스트 |
|---|---|---|---|
| GoldMineFrontier.Tests.EditMode | Assets/_Game/Tests/EditMode | 에디터 전용, 플레이 없이 즉시 | ProjectSetupTests 7개(설정 감시) |
| GoldMineFrontier.Tests.PlayMode | Assets/_Game/Tests/PlayMode | 플레이 모드 | PlayModeSmokeTests 2개(프레임 진행, 메인 장면 로드) |
- 두 어셈블리 모두 `UNITY_INCLUDE_TESTS` 조건이라 **게임 빌드(APK)에 포함되지 않는다.**
- 새 기능의 계산 로직 테스트는 EditMode에, 실제 장면·이동 테스트는 PlayMode에 추가한다.
- 게임 코드에 Assembly Definition이 생기면(STEP 022) 테스트 asmdef의 references에 추가해야 게임 코드를 테스트할 수 있다(KI-015).

### 6.2 Claude가 실행하는 방법 (Unity MCP)
1. 컴파일 검사: `refresh_unity`(compile=request) → `read_console`(error, warning). 오류 0이어야 다음 진행.
2. 테스트: `run_tests`(mode=EditMode 또는 PlayMode, assembly_names 지정) → `get_test_job`(wait_timeout 60)으로 결과 확인.
3. PlayMode 실행 후 `git status`로 `ProjectSettings/EditorSettings.asset` 변경 여부 확인(KI-016). 변경 시 `AssetDatabase.SaveAssets()`로 복원값을 저장하거나 원인을 확인한다.

### 6.3 개발자가 직접 실행하는 방법 (Unity 에디터)
1. 메뉴 **Window → General → Test Runner** 클릭
2. 위쪽 탭에서 **EditMode** 또는 **PlayMode** 선택
3. **Run All** 클릭 → 초록 체크 = 통과, 빨간 X = 실패(클릭하면 아래에 이유 표시)

### 6.4 로그 파일 위치
| 로그 | 위치 | 용도 |
|---|---|---|
| Unity 에디터 로그 | `%LOCALAPPDATA%\Unity\Editor\Editor.log` (이전 실행: `Editor-prev.log`) | 컴파일 오류(`error CS`), 빌드·임포트 기록 |
| Unity 콘솔 | 에디터 Console 창 / MCP `read_console` | 실시간 오류·경고 |
| Android 기기 로그 | `adb logcat -s Unity` (adb는 4절 경로) | 실기기 오류(STEP 020부터) |

### 6.5 명령줄 실행 (참고, 미실행)
Unity 에디터가 **이 프로젝트를 열고 있지 않을 때만** 가능하다(같은 프로젝트 동시 실행 불가).
```
"C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe" -batchmode -projectPath "D:\user\Goldminefrontier" -runTests -testPlatform EditMode -testResults "D:\user\Goldminefrontier\Builds\TestResults\editmode.xml" -logFile -
```
평소에는 6.2 / 6.3 방법을 쓴다. 자동 빌드 서버(CI) 도입 시 다시 검토.

### 6.6 STEP 019 기준 결과
- EditMode 7/7 통과, PlayMode 2/2 통과(Unity 창 비활성 상태에서도 정상 진행).
- 실패 감지 확인: 일부러 기대값을 틀리게 바꾸자 "Expected: 5 But was: 4"로 실패 표시 → 원복 후 7/7 통과.

## 7. 실기기 성능 기준선 (STEP 020, 2026-12-06)
| 항목 | 값 | 측정 방법 |
|---|---|---|
| 빌드 | 개발 빌드, IL2CPP ARM64, Vulkan(Adreno 642L), APK 53MB, 빌드 6분 17초 | MCP manage_build, aapt2 |
| 설치 | 35초 (adb install -r) | adb |
| 시작 | 콜드 스타트 창 표시 0.68초(스플래시 이후 장면 표시) / 홈→복귀 0.07초 | `adb shell am start -W` |
| 화면 | 2400×1080 가로(ROTATION_90), 디스플레이 120Hz | dumpsys window |
| FPS | **30.1 안정**(3회 측정 동일) — Unity 모바일 기본값 30. 명시 설정은 STEP 023(KI-002) | `dumpsys SurfaceFlinger --latency "<SurfaceView BLAST 레이어>"` 프레임 타임스탬프 |
| 메모리(PSS) | 시작 직후 약 270MB → 약 2분 후 약 295MB | `dumpsys meminfo com.cykim.goldminefrontier` |
| 온도(배터리) | 22.5°C → 24.8°C | `dumpsys battery` |
| 충돌·오류 | 0 (crash 버퍼 0줄, Unity 오류 0) | `adb logcat -b main,crash` |
- 장면 내용: 빈 장면 + 큐브·평면(최소 부하). 이후 성능 비교의 출발점으로 사용한다.
- 화면 확인은 `adb shell screencap`으로 캡처해 볼 수 있다. 첫 실행 시 삼성 "전체 화면 모드" 안내가 한 번 뜨며, 가장자리 스와이프 후 "확인"으로 닫힌다(게임 문제 아님).
