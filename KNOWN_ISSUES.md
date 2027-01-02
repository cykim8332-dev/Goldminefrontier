# KNOWN_ISSUES — 알려진 문제와 할 일

> 새 문제는 아래 표에 추가하고, 해결되면 상태를 `해결`로 바꾸고 해결 단계를 적는다.
> 심각도: 높음(진행 차단) / 중간(특정 단계 전 해결 필요) / 낮음(동작 영향 없음)

## 미해결
| ID | 내용 | 관련 파일/위치 | 심각도 | 해결 시점 | 상태 |
|---|---|---|---|---|---|
| KI-001 | ClaudeCodeForUnity의 구식 API 경고 CS0618 4건 (GetApplicationIdentifier 등). 서드파티라 수정하지 않음 | Assets/DropBearGames/ClaudeCodeForUnity/Editor/Tools/ProjectSettingsTool.cs | 낮음 | 도구 업데이트 시 | 미해결 |
| KI-003 | 안전 영역 밖까지 렌더링(renderOutsideSafeArea = on) → 노치·펀치홀에 UI가 가려질 수 있음 | ProjectSettings (Android) | 중간 | UI 단계(STEP 044 HUD / 120) | 해결(STEP 044: SafeAreaFitter로 HUD를 안전 영역 안에 둠, 이후 모든 UI도 SafeArea 안 — 개발 규칙. 3D 화면은 그대로 끝까지 그림) |
| KI-004 | 미사용 패키지 유지 중: Version Control(collab-proxy), Multiplayer Center, Rider (개발자 결정). AI Inference는 STEP 129에 제거 | Packages/manifest.json | 낮음 | 필요 시 재검토 | 미해결 |
| KI-005 | 프로젝트가 HDD에 있어 첫 빌드 약 25분, 이후 약 7분. C: SSD 여유 약 54GB | D:\user\Goldminefrontier | 낮음 | 필요 시 SSD 이전 검토 | 미해결 |
| KI-007 | Unity Personal 라이선스 조건(매출·투자 한도)을 출시 전 공식 문서로 재확인 필요 | — | 중간 | STEP 146 출시 준비 | 미해결 |
| KI-008 | 테스트 기기(Galaxy A52s) 보안 업데이트 종료(2025-09) → 테스트 전용으로만 사용. 엑시노스/Mali 기기 추가 테스트 권장 | — | 낮음 | STEP 131 / 147 | 미해결 |
| KI-009 | Target API 36 고정. 출시 시점 Google Play 요구 수준(API 37 가능성) 재확인 | ProjectSettings (Android) | 중간 | STEP 146 | 미해결 |
| KI-010 | Unity 창이 비활성일 때 에디터가 절전되어 MCP로 플레이 모드를 돌려도 프레임이 거의 진행되지 않음 → 시간 의존 자동 검증 시 주의. (STEP 019: Test Runner로 실행한 짧은 PlayMode 테스트는 비활성 상태에서도 정상 통과. 긴 시간 경과 테스트는 시간 주입 방식 권장) | — | 낮음 | 긴 PlayMode 테스트 작성 시 | 미해결 |
| KI-011 | Git이 텍스트 파일 줄바꿈 LF→CRLF 경고를 표시함(동작 영향 없음) | .gitattributes | 낮음 | 필요 시 정리 | 미해결 |
| KI-012 | `git bundle` 백업 파일에는 Git LFS 파일(그림·모델·소리)이 들어가지 않음 → 백업은 GitHub(또는 LFS를 받는 저장소 복사본)으로 한다 | 백업 절차 | 낮음 | 큰 에셋 추가 시 재확인 | 미해결(우회) |
| KI-013 | Claude 실행 환경은 로그인 창을 띄울 수 없음(GCM_INTERACTIVE=never). GitHub 인증이 만료되면 개발자가 VS Code 터미널에서 `git push`를 한 번 직접 실행해 다시 로그인 | 원격 push | 낮음 | 인증 만료 시 | 미해결(우회) |
| KI-014 | 새로 추가한 `git restore` 확인 창 규칙이 이번 세션에서는 작동하지 않음(설정 재적용 전으로 추정) | .claude/settings.json | 낮음 | 다음 세션에서 재확인 | 미해결 |
| KI-016 | MCP for Unity의 PlayMode 테스트 실행이 Enter Play Mode Options(도메인 리로드 끄기)를 잠시 바꾸고 메모리에서는 복원하지만, 실행 중 저장된 값이 EditorSettings.asset 파일에 남을 수 있음 | ProjectSettings/EditorSettings.asset | 낮음 | PlayMode 테스트 후 매번 git status 확인(TEST_PLAN 6.2) | 미해결(우회) |
| KI-017 | 실기기에서 임시 큐브 면에 작은 어두운 그림자 얼룩(shadow acne로 추정) | URP 그림자 설정(Mobile_RPAsset)·라이트 Bias | 낮음 | 조명 설정(STEP 029 테스트 광산 / 아트 단계) 시 재확인 | 미해결 |
| KI-018 | Android 빌드 직후 ProjectSettings.asset의 preloadedAssets에 InputSystem_Actions가 임시로 추가되었다가 이후 Unity가 다시 제거함(Input System이 입력 액션을 빌드에 포함시키는 정상 동작, 기능 영향 없음). 빌드 직후 커밋하면 이 임시값이 들어가므로, 빌드 후에는 SaveAssets 뒤 diff를 확인하고 `preloadedAssets: []` 상태로 커밋 | ProjectSettings/ProjectSettings.asset | 낮음 | 빌드 후 git diff에 나타나면 이 항목 참고. 입력 단계(STEP 032)에서 재확인 | 정보 |
| KI-019 | 첫 장면을 다시 불러오면 장면 안의 GameBootstrap 사본이 "Duplicate GameBootstrap removed" 경고를 남김(의도된 중복 제거, 동작 정상) | Assets/_Game/Core/GameBootstrap.cs | 낮음 | 장면이 여러 개가 되면 전용 Boot 장면(한 번만 로드) 도입 검토 | 정보 |
| KI-020 | PlayMode 테스트 실행 중 MCP 연결이 잠시 끊겨 "No Unity Editor instances found"가 나올 수 있음 → 잠시 후 get_test_job 재시도하면 결과 정상 수신 | Unity MCP | 낮음 | 반복되면 unity-mcp-recovery 스킬 사용 | 정보 |
| KI-021 | adb `input tap`처럼 누르고 떼는 사이가 매우 짧은 탭으로 광부 고르기 창의 카드를 누르면, 창이 닫힌 뒤 같은 탭이 뒤의 빈 땅으로 처리되어 광맥 선택이 풀리고 광맥 창도 닫힘(배정 자체는 정상). 손가락이나 0.2초 누르기에서는 재현되지 않음 | Input/GestureRecognizer(손가락이 처음 보일 때 UI 위인지 확인) | 낮음 | STEP 064 실기기 확인에서 손가락으로 재확인. 재현되면 누를 때 UI 위였는지를 기억하도록 입력 보완 | 미해결 |
| KI-023 | 운전원이 걸어가는 중이거나 장비 안에서 쉬는 중에 Recall하면, 장비는 그 자리에서 운전원을 기다렸다가 운전원이 타면 주차장으로 돌아감. 다만 운전원을 내리게(X) 하면 장비는 그 자리(광맥 옆 등)에 주차된 채 남음 — 광맥 창에서는 더 이상 이 장비가 보이지 않으므로, 다시 Send하면 이 장비가 가장 먼저 다시 쓰임. 광석·돈 손실은 없음 | Workers/EquipmentWorkController·EquipmentOperators | 낮음 | 장비 목록 창(차후 단계)에서 개별 장비의 운전원·귀환을 다룰 때 결정 | 정보 |
| KI-024 | 장면의 크기 비교용 덤프트럭·굴착기 모형(TestMine/ScaleReference, 주차장 위 노란 상자 2개)은 선택 대상(Equipment 종류)으로 만들어져 있어서, 누르면 선택 테두리만 생기고 정보 창은 열리지 않음(구매한 장비가 아니므로). 게임 진행에는 영향 없음 | Scenes/TestMine · Vehicles/EquipmentView | 낮음 | STEP 119-B(개발자 결정): 두 상자를 꺼 둠(지우지 않음) — 화면에 안 보이고 누를 수 없음 | 해결 |
| KI-025 | 트럭 두 대가 이웃한 주차 칸에서 동시에 출발해 나란히 합류할 때, 몸체가 잠깐 겹쳐 보일 수 있음(실기기 STEP 081). 앞차 감지는 진행 방향 앞쪽만 보고, 길찾기는 트럭을 반지름 1.3 m 원으로 다루는데 모형은 더 김. 곧 한 대가 앞차 뒤에서 기다리며 풀리고 정체로 이어지지는 않음 | Workers/EquipmentWorkController(StepTraffic) · Prefabs/Vehicles/DumpTruck(NavMeshAgent) | 낮음 | 차량 모형·주차장 배치 단계 또는 STEP 082 이후 재검토 | 미해결 |
| KI-028 | 병목 판정: 광석 저장소에 1~9 t이 쌓여 트럭이 10 t 요청을 기다리는 동안에도 "Hauling"이 빨간 병목으로 표시됨(실제로는 채굴량 부족). 트럭 한 대 분량(10 t) 이상이거나 운송 요청이 대기 중일 때만 Hauling으로 보는 것이 맞음 | Stats/BottleneckRules(HaulableKilograms = 1000) | 낮음 | 통계·밸런스 단계에서 | 미해결 |
| KI-030 | 새로 지은 건물(STEP 094)은 아직 일하지 않음(저장 공간·처리·트럭 연결 없음, 개발자 결정 — STEP 095에서 길·접근 지점은 생김, STEP 096에서 새 건물만 옮기기·허물기 가능; STEP 097 개발자 결정으로 실제 운송·처리 연결, 새 건물 업그레이드, 처음부터 있던 건물의 이동·철거 모두 STEP 109 이후로 미룸). 건물 목록과 저장에는 남고, 불러오면 모양도 다시 세워짐(STEP 109) — 실제로 일하게 하는 것만 남음. STEP 110 개발자 결정: MVP 범위는 놓기·옮기기·허물기·저장까지, 실제 운송·처리 연결은 MVP 이후 | 낮음 | MVP 이후(STEP 111~) | 미해결 |
| KI-035 | 장비 연료가 떨어져도 따로 알림이 없음: 연료 탱크 건물이 비면 굴착기가 광맥에서 연료가 다 떨어져 멈추고 운전원이 내리며 광맥에서 불려 나옴 → 플레이어가 장비 창 Refuel → 광맥 창 Send → Pick(운전원)을 다시 해야 함. 상태는 장비 창에만 빨간 "Out of fuel"로 보임(STEP 110 7일 테스트·실기기에서 4~6일째 발생) | Workers/EquipmentWorkController(연료 소진) · UI(알림) | 중간 | 모바일 완성도(알림) 단계 또는 개발자 결정 시 | 해결(STEP 122-B: 연료가 떨어지면 빨간 알림 한 줄, 누르면 그 장비 창이 열림. 다시 보내기·운전원 지정은 여전히 직접 해야 함) |
| KI-036 | 연료 탱크 창은 100 L씩만 살 수 있어 2,000 L를 채우려면 20번 눌러야 함 | UI/Vehicles/FuelTankPanel | 낮음 | UI 정리 단계 | 미해결 |
| KI-037 | 광맥 창의 맨 아래 Assign 버튼 왼쪽이 개발용 Load 버튼에 조금 가려짐(개발용 빌드에서만, 누르는 데는 지장 없음) | UI/Hud/DevSaveButtons · UI/Veins/VeinInfoPanel | 낮음 | 개발용 버튼 정리 시 | 미해결 |
| KI-039 | 한글 글꼴(Noto Sans KR) 파일이 통째로 앱에 들어가 앱이 약 5.5 MB 커짐(73.1 → 78.6 MB). 한글을 그때그때 그림판에 만드는 방식이라 필요함 | Art/Fonts/NotoSansKR SDF | 낮음 | 개발자 결정(2026-12-30 "추천대로"): 자주 쓰는 한글 2,350자(KS X 1001)만 미리 그린 고정 그림판(2048 1장, 같은 파일 그대로) — STEP 126-B1에서 바꿈, 앱 82.9 → 79.1 MB(−3.8 MB). 2,350자에 없는 한글은 나오지 않으므로 새 한국어 문장은 LocalizationTests가 글자를 검사 | 해결(STEP 126-B1) |
| KI-040 | 테마는 상단 바·연료 탱크 창(STEP 120), 메뉴 버튼·알림·경고 띠(STEP 121), 채용·Crew·광부 선택 창(STEP 122-A), 상점·통계·장비 정보·광맥 정보 창(STEP 122-B), 건설 메뉴·설치 버튼 줄·건물 창(STEP 123-A), 경비 초소·금 창고·분쇄기·금 공장·습격 결과 창(STEP 123-B)에 적용됨 — 게임 화면의 모든 창이 같은 모습. 남은 작은 점: 채용·Crew 창은 열기/닫기 전환(0.15초) 없이 바로 열리고 닫힘, 일시정지 아이콘은 속이 빈 두 막대(Outlined 모양) | UI 전체 | 낮음 | STEP 123-B | 해결(STEP 123-B: 섞여 보이던 예전 창이 모두 테마로 바뀜. 남은 전환·아이콘 모양은 모바일 완성도 단계에서) |
| KI-041 | Unity MCP로 PlayMode 테스트를 돌리면 ProjectSettings/EditorSettings.asset의 플레이 모드 옵션(EnterPlayModeOptions)이 0 → 1로 바뀌어 남음(STEP 120·121에서 2번). 게임 기능에는 영향 없음, 매번 원래 값(None)으로 되돌리고 커밋하지 않음 | ProjectSettings/EditorSettings.asset | 낮음 | 테스트 후 git status 확인 — 바뀌었으면 되돌림 | 미해결 |
| KI-042 | 광맥 창의 작은 X 버튼(광부 자리 3개의 빼기 X, 운전원 X)은 58 크기로 손가락 기준(96)보다 작음 — 창 너비 안에 이름·상태·버튼이 함께 들어가야 해서 STEP 122-B에서는 크기를 그대로 둠 | UI/Veins/VeinInfoPanel, 장면 VeinPanel/SpotRow1~3·OperatorRow | 낮음 | 모바일 완성도 단계(손가락 크기 점검) 또는 개발자 결정 시 | 미해결 |
| KI-043 | PlayMode 테스트 UpgradeSceneTests.BuildMoveDemolish_ManyTimes…가 가끔 실패: 테스트 도중 게임 시계가 자정을 넘으면 하루 건물 운영비($65)가 빠져 자금 비교가 어긋남(STEP 123-A 전체 실행에서 1회, 다시 돌리면 통과). 게임 규칙 문제가 아니라 테스트가 시계를 멈추지 않는 문제 | Tests/PlayMode/UpgradeSceneTests | 낮음 | 테스트를 고칠 때(시계 일시정지) 또는 다시 실패하면 | 미해결 |
| KI-044 | 컴퓨터에서 adb로 아주 짧게 누르면 창의 X(닫기)를 누른 터치가 창이 닫힌 뒤 뒤쪽 지도에도 전달되어, X 뒤에 건물이 있으면 그 건물이 선택됨(STEP 126-B1 휴대폰 확인에서 통계 창 X → 금 창고 창이 열림, 금 창고 창 X → 닫혔다가 바로 다시 열림. 지도를 옮겨 X 뒤에 건물이 없으면 정상으로 닫힘). STEP 092에서 "창을 여는" 빠른 터치는 막았지만 "창을 닫는" 빠른 터치는 남음. 손가락으로도 생기는지는 미확인 | Input/GestureRecognizer · UiPointerFilter | 낮음 | 개발자가 손가락으로도 생기는지 확인한 뒤 결정 | 미해결 |
| KI-045 | PlayMode 테스트 GuardBehaviourSceneTests.LowHealth_WalksBackToThePost…가 전체 실행에서 한 번 실패(STEP 126-B2-a: "Retreating"을 기대했는데 이미 "Recovering" — 경비원이 초소 바로 옆에서 시작해 돌아가는 단계가 금방 끝남, 로그에 "cannot walk … Unreachable"). 같은 묶음만 다시 돌리면 통과. 이번 단계 변경(글자)과 무관 | Tests/PlayMode/GuardBehaviourSceneTests | 낮음 | 다시 생기면 테스트가 상태를 보는 시점을 고침 | 미해결 |
| KI-046 | 빈자리마다 건물을 채운 아주 빽빽한 광산(STEP 131 부하 시험, 85채)에서는 경비원이 도둑에게 가는 길이 없어 습격 도둑이 모두 달아남(잡음 0·달아남 3), 광부 몇 명도 "cannot walk back (Stuck)"으로 제자리에서 기다림. 성능 문제는 아님(경비원이 길을 계속 다시 찾던 계산은 STEP 131에서 고침). 보통 플레이의 건물 수에서 생기는지는 미확인 | Construction(배치 규칙) · Workers/GuardTactics · AI/CharacterMover | 낮음 | STEP 133(개발자 결정): 85채 같은 극단적인 경우에만 생겨 그대로 둠. 출시 전 플레이 테스트(STEP 147)에서 보통 건물 수로 다시 확인 — 필요하면 건물 사이에 통로를 남기는 배치 규칙 | 미해결 |
| KI-047 | 건물 정보 창이 열려 있는 동안 매 화면 약 0.7 KB의 쓰레기 메모리가 생김(BuildingInfoPanel 약 0.5 KB·BuildingUpgradeRow 약 0.25 KB, 글자를 매 화면 새로 만듦). 창이 닫혀 있으면 없음, 끊긴 화면 0%라 지금은 영향 없음(STEP 131 측정) | UI/Construction/BuildingInfoPanel · BuildingUpgradeRow | 낮음 | 최적화를 다시 할 때 또는 창을 고칠 때(값이 바뀔 때만 글자 갱신) | 미해결 |
| KI-048 | 오래 플레이할 거리가 부족함(STEP 133 게임 15일 측정): 20일쯤 돈이 $60,000 넘게 쌓이지만 더 살 장비·업그레이드가 적고, 광맥 2개가 다 바닥나면(광맥을 4배로 키워 B 약 80일·A 그 뒤) 금 생산이 멈춤. 새 광맥·광맥 탐사·더 큰 장비 같은 새 내용은 MVP 범위 밖 | GAME_DESIGN(광맥과 채굴) · Data/Configs/OreVeins | 중간 | 주간 생산량 랭킹(STEP 137~138)·소프트런치 전 — 개발자가 새 내용을 넣을지 결정 | 미해결 |
| KI-049 | 휴대폰에서 게임을 켤 때 Unity 경고 "The character used for Ellipsis is not available in font asset [Oswald SDF]"가 4번 나옴(STEP 133 설치 확인 때 발견, 장면 TestMine의 글자 54개가 STEP 121부터 "넘치면 말줄임표" 설정인데 Oswald 글꼴에 … 글자가 없음). Unity가 그 글자들을 "넘치면 잘라내기"로 바꿔서 게임은 계속되고, 긴 글자가 … 없이 잘려 보일 수 있음 | Scenes/TestMine(TMP Overflow Ellipsis) · Art/Fonts/Oswald SDF | 낮음 | UI를 다시 손볼 때 — Oswald 글꼴에 … 글자를 넣거나 해당 글자의 넘침 설정을 Truncate로 | 미해결 |
| KI-039 | 광부의 이름과 인물의 성별이 맞지 않을 수 있음(예: Ella인데 남성 모습, 장비 전문가인데 Frank 같은 남성 이름). 이름은 채용 후보가 만들어질 때, 인물은 고용 뒤에 따로 정해짐 | Workers/MinerPeople · CandidateGenerator | 낮음 | 개발자 결정(2026-12-18): 이름을 인물의 성별에 맞춤 — 2026-12-21 수정. 경비원은 STEP 115에서 이름의 성별에 맞는 모델(남·여)로 보이게 함 | 해결(STEP 114 광부 · STEP 115 경비원) |
| KI-040 | 게임을 켰을 때 가까운 시작 화면 대신 광산 전체 화면이 한 번 나옴(STEP 114 첫 설치 직후 1회, 이후 6번은 정상). 원인 미확인 — 화면에 손이 닿아 축소됐을 가능성도 있음 | UI/Camera/QuarterViewCamera | 낮음 | 다시 나타나면 조사 | 관찰 중 |
| KI-041 | PlayMode 테스트가 도는 동안 PC 마우스로 게임 화면을 클릭하면 실제 터치로 처리되어 관계없는 테스트가 실패할 수 있음(STEP 114에서 2개 실패, 다시 실행하면 통과). 게임 문제 아님 | Tests/PlayMode · Input/GameInput | 낮음 | 테스트 중 Unity 창을 클릭하지 않기. 되풀이되면 테스트 중 실제 마우스를 끄는 장치 추가 | 관찰 중 |

## 해결됨
| ID | 내용 | 해결 단계 |
|---|---|---|
| KR-026 | (KI-026) Auto haul이 꺼진 트럭에 운전원을 배정하면 이미 서 있는 주차장으로 "귀환"해 운전원이 바로 내림 → 주차장에 있는 트럭은 운전원을 태운 채 기다림(나중에 Auto haul을 켜도 바로 운송). 로그 문구 "test drive" → "drive" | STEP 089 |
| KR-027 | (KI-027) 굴착기가 광맥에서 연료가 떨어지면 생산이 멈춤 → 작업 중 연료가 20% 이하면 스스로 주차장에 가서 연료 탱크 건물에서 가득 채운 뒤 같은 광맥으로 복귀(운전원·작업 유지, 개발자 결정). 연료 탱크 건물이 비었거나 빈 주차 칸이 없으면 예전처럼 계속 일함 | STEP 089 |
| KR-031 | (KI-031) 경비원이 저장되지 않음 → 저장 구역 "workers.guards"(명단·이름·급여·자리·체력·쓰러짐·밀린 급여·급여 처리일·명령, Focus는 Auto로)로 저장·복원, 불러오면 초소 옆 자기 자리에서 다시 시작 | STEP 107 |
| KR-032 | (KI-032) 도둑이 경비 초소의 경비 구역 안 가장자리에서 나타나 바로 도주 성공처럼 보임 → 도둑은 경비 구역(반지름 + 2 m) 밖에서만 나타남(Dev 도둑·무작위 습격 모두, 개발자 결정: 습격은 한쪽에서 함께) | STEP 106 |
| KR-033 | (KI-033) 개발용 Load가 저장 뒤 짓기·허문 건물 모양을 다시 만들지 않음 → 불러오면 건물 모양이 저장 목록을 따름(ConstructionSystem.SyncObjects: 없는 건 세우고, 다른 자리는 옮기고, 목록에 없는 건 지움, 칸·길도 다시) | STEP 109 |
| KR-034 | (KI-034) 앱을 켜면 새 게임이 되어 2분 뒤 자동 저장이 저장 파일을 바꿈 → 앱 시작 때 바로 이어하기(저장 파일 → 백업), 불러오기 전에는 자동 저장하지 않음 | STEP 109 |
| KR-035 | (STEP 110 실기기에서 발견) 새 게임(STEP 109) 뒤나 다른 번호의 저장을 불러오면 광맥을 눌러도 광맥 창이 열리지 않고, 광부·굴착기가 자기 광맥을 찾지 못함 — 장면의 광맥 모양이 시작할 때 한 번만 광맥 번호를 찾아 두었기 때문 → 새 게임·불러오기(GameStateRestoredEvent) 때 다시 찾음(OreVeinView), 테스트 추가 | STEP 110 |
| KR-022 | 덤프트럭을 사면 위쪽 바 광석 최대치가 트럭 짐칸만큼 늘어남(200 → 210 t) → 위쪽 바는 광석 저장소만 합산(장비 연료통·짐칸 제외, 개발자 결정) | STEP 073 |
| KR-001 | Active Input Handling = Both로 Android 빌드 경고 → Input System 전용으로 전환 | STEP 004 추가 정리 (2026-12-01), STEP 013 빌드에서 경고 미표시 확인 |
| KR-002 | MCP for Unity 패키지가 git #main 추종 → 10.3.0 커밋으로 고정 | STEP 015 |
| KR-003 | 장면 이동 후 EditorBuildSettings.asset에 옛 경로 잔존 → 새 경로로 저장 | STEP 014 |
| KR-007 | 고유 ID 타입 이름 EntityId가 Unity 6.3의 UnityEngine.EntityId와 충돌(CS0104) → GameId로 변경, .meta 이름도 맞춰 GUID 유지, 이름 충돌 자동 검사 추가 | STEP 024 |
| KR-006 | (KI-002) 30FPS 코드 지정 → GameBootstrap.Awake에서 Application.targetFrameRate = 30, vSyncCount = 0 (PlayMode 테스트로 확인) | STEP 023 |
| KR-005 | (KI-015) 게임 코드 asmdef 부재로 테스트가 게임 코드를 참조 못 함 → 모듈별 GoldMineFrontier.<모듈>.asmdef 생성, 테스트 asmdef가 전부 참조 | STEP 022 |
| KR-004 | (KI-006) Git 작성자 이메일이 로컬 가짜 주소 → GitHub noreply 주소로 교체(이후 커밋부터 적용, 이전 9개 커밋은 옛 주소 유지) | STEP 018 |
| KR-029 | (KI-029) 밸런스가 너무 후함(운영비가 수입의 약 4%, 굴착기+트럭이 1일 안에 본전) → 금 $25/g, 광부 급여 $120 + 능력치 평균 × $2, 유지비 굴착기 $150·트럭 $100, 연료 100 L $200(개발자 결정). 게임 3일 측정: 굴착기+트럭 본전 2.6일, 비용이 판매의 31~61%, 신입·베테랑·장비가 서로 다른 선택이 됨(GAME_DESIGN 시간과 돈) | STEP 132 |
| KR-038 | (KI-038) 금 창고 문 방향을 바꾼 뒤 도둑의 도망 거리가 짧아짐 → 습격 측정(STEP 133): 경비원 2명이면 도둑 13명 중 12명, 창고 방어면 모두 잡혀 문제가 되지 않음 → 그대로 둠(개발자 결정) | STEP 133 |
