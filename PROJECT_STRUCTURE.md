# PROJECT_STRUCTURE — 폴더 구조와 시스템 책임

> 폴더·클래스·시스템이 바뀌면 이 문서를 갱신한다. 시스템 의존 관계는 4절(STEP 021 확정), 네임스페이스·Assembly Definition은 STEP 022에서 확정한다.

## 1. 루트 폴더 (D:\user\Goldminefrontier)
| 경로 | 내용 | Git |
|---|---|---|
| `Assets/` | 게임 에셋과 코드 | 추적 |
| `Packages/` | manifest.json, packages-lock.json | 추적 |
| `ProjectSettings/` | Unity 프로젝트 설정 | 추적 |
| `.claude/settings.json` | Claude Code 프로젝트 권한 규칙 | 추적 |
| `.claude/settings.local.json` | 개인 설정(MCP 승인 등) | 제외 |
| `.claude/skills/` | 프로젝트 스킬(unity-mcp-recovery) | 추적 |
| `.mcp.json` | Unity MCP 서버 설정(mcpforunityserver 10.3.0) | 추적 |
| `*.md` (루트) | 프로젝트 문서 10개 + MASTER_PLAN_150.md | 추적 |
| `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`, `.utmp/` | Unity 자동 생성 | 제외 |
| `Builds/` | APK 등 빌드 결과 | 제외 |
| `*.sln`, `*.csproj`, `.vscode/` | 편집기 자동 생성 | 제외 |

## 2. Assets 구조
```
Assets/
├─ _Game/                      ← 우리 게임의 모든 코드·에셋
│  ├─ Core/          게임 시작(부트스트랩), 시간, 이벤트, 공용 기능
│  ├─ Data/          ScriptableObject 고정 데이터(광맥, 광부, 건물, 가격)
│  │  ├─ Definitions/  설정 카드 C# 클래스(GameDefinition 등)
│  │  └─ Configs/      설정 카드 에셋: OreVeins(Vein_TestA·TestB) · Mining(Mining_Default) · Workers(WorkerType_Rookie·Strong·Enduring·Veteran·Technician · WorkerRules_Default · WorkerNames_English) · Equipment(Equipment_ExcavatorBasic · Equipment_DumpTruckBasic) · Buildings(Building_GoldVaultBasic · Building_OreStorageBasic · Building_FuelTankBasic) · Economy(Economy_Default) — MVP 임시값
│  ├─ Mining/        광맥, 매장량, 품위, 경도, 채굴
│  ├─ Workers/       광부 채용, 능력치, 급여, 경험치, 피로도
│  ├─ Vehicles/      덤프트럭, 채굴 장비 (068: VehicleSystem · EquipmentModels · EquipmentStats, 069: EquipmentFleet · EquipmentState, 070: EquipmentPurchase · ParkingSpot, 071: EquipmentSpawner · EquipmentView)
│  ├─ Logistics/     운송 경로, 상차·하차
│  ├─ Processing/    쇄석기, 금 가공
│  ├─ Economy/       중앙 자금·재고, 판매, 급여(중복 지출 방지)
│  ├─ Construction/  그리드 배치, 도로, 철거, 업그레이드
│  ├─ Combat/        경비원·도둑 전투, 명령
│  ├─ AI/            유닛 판단과 이동 (STEP 061: NavMap 걸을 수 있는 지도 · CharacterMover 캐릭터 이동 · MoveState · MoveFailure · STEP 063: StateMachine 범용 상태 머신)
│  ├─ Input/         마우스·터치 → 공통 명령(이동·확대·회전·탭), 입력 잠시 끄기 (STEP 032)
│  ├─ Raid/          도둑 습격, 도난·회수
│  ├─ Online/        주간 랭킹, 서버 검증(MVP 이후)
│  ├─ Save/          JSON 저장·불러오기
│  ├─ UI/            화면, HUD, 팝업, 안전 영역
│  │  ├─ Camera/       쿼터뷰 게임 카메라(QuarterViewCamera, QuarterViewMath — STEP 031)
│  │  ├─ Veins/        광맥 정보 창(VeinInfoPanel, VeinInfoFormat — STEP 048)
│  │  └─ Workers/      채용 화면(HirePanel, CandidateCardView, HireFormat — STEP 058) · 광부 목록·해고 화면(CrewPanel, CrewRowView, WorkerDetailView, CrewFormat — STEP 059) · 선택한 광부 이름표(MinerNameTag — STEP 062) · Crew 화면 광부 상태 표시(STEP 063)
│  │  └─ Vehicles/     장비 상점(ShopPanel, EquipmentCardView, ShopFormat — STEP 070) · 광맥 창 굴착기 줄(VeinExcavatorView, ExcavatorFormat — STEP 071) · 운전원 줄(VeinOperatorView, OperatorFormat — STEP 072) · 장비 정보 창(EquipmentInfoPanel, EquipmentInfoFormat — STEP 073)
│  ├─ Art/           모델, 텍스처, 머티리얼, 애니메이션
│  │  └─ Materials/Temp/  임시 단색 머티리얼(M_Temp_*, URP Lit) — MVP용, 정식 아트(STEP 111~) 때 교체
│  ├─ Audio/         음악, 효과음
│  ├─ Prefabs/       재사용 프리팹 — Mining/OreVein(광맥, STEP 047) · Workers/Miner(광부, STEP 062) · Vehicles/Excavator·DumpTruck(임시 장비, STEP 071)
│  ├─ Scenes/        게임 장면 (현재 TestMine — 빌드 목록 유일 장면, STEP 029에서 SampleScene 이름 변경)
│  ├─ Editor/        에디터 전용 도구(빌드 미포함)
│  └─ Tests/         자동 테스트
│     ├─ EditMode/   GoldMineFrontier.Tests.EditMode.asmdef (에디터 전용) · ProjectSetupTests.cs · ArchitectureTests.cs
│     └─ PlayMode/   GoldMineFrontier.Tests.PlayMode.asmdef · PlayModeSmokeTests.cs
├─ DropBearGames/ClaudeCodeForUnity/   ← 서드파티 에디터 도구(수정하지 않음)
├─ Settings/                           ← URP 렌더 파이프라인 에셋(Mobile_RPAsset, PC_RPAsset 등)
├─ InputSystem_Actions.inputactions    ← Input System 기본 액션
└─ AssistantCustomInstructions.txt     ← Unity AI Assistant용(비어 있음)
```
각 `_Game` 하위 폴더에는 역할을 적은 `README.md`가 있다(빈 폴더도 Git에 보존).
코드 모듈 16개(Core, Data, AI, Input, Economy, Mining, Vehicles, Processing, Combat, Workers, Logistics, Raid, Construction, Save, Online, UI)와 Editor에는 `GoldMineFrontier.<모듈>.asmdef`가 있다(STEP 022, Input은 STEP 032에 추가). 참조 목록은 4.2 표와 같다. Art·Audio·Prefabs·Scenes는 코드가 없어 asmdef 없음.

## 3. 주요 클래스
| 클래스 | 위치 | 책임 | 추가 단계 |
|---|---|---|---|
| IGameSystem (인터페이스) | Assets/_Game/Core | 게임 시스템의 약속: SystemName, InitOrder, Initialize(), Shutdown() | STEP 023 |
| SystemInitOrder | Assets/_Game/Core | 시작 순서 번호(Time 100, Events 200, Economy 1000, Domains 2000, DependentDomains 3000, Construction 4000, Services 5000, Presentation 6000) | STEP 023 |
| SystemInitializer | Assets/_Game/Core | 순수 C#: 검사(null·같은 타입·같은 순서 번호 거부) → InitOrder 순으로 시작 → 실패 시 시작된 것 역순 종료 → ShutdownAll 역순, 1회만 초기화 | STEP 023 |
| GameBootstrap | Assets/_Game/Core | 장면의 단일 시작점(실행 순서 -10000): 30FPS·vSync 0 설정, 자식의 IGameSystem 시작, DontDestroyOnLoad, 중복 생성 시 경고 후 제거, 정적값 리셋(도메인 리로드 꺼짐 대비). `Ids`(게임 전체 ID 발급기)·`Events`(게임 전체 EventBus, 종료 시 해제 누락 경고) 제공 | STEP 023·024·028 |
| EntityKind (열거형) | Assets/_Game/Core | ID 종류: None 0, Worker 1, Equipment 2, OreVein 3, Building 4, Transaction 5, Storage 6, OreBatch 7, Guard 8, Thief 9, Candidate 10(055 채용 후보) (번호 고정, 추가는 끝에) | STEP 024 |
| GameId (구조체) | Assets/_Game/Core | 고유 ID = 종류 + 양의 정수(long). 0/None = 없음. 같음 비교·해시·"Worker#12" 표시, JsonUtility 저장 가능. (UnityEngine.EntityId와 이름 충돌로 GameId 사용) | STEP 024 |
| IdGenerator | Assets/_Game/Core | 종류별 1부터 발급, 삭제된 번호 재사용 안 함. EnsureIssued(불러온 ID로 카운터 올림), CaptureState/TryRestoreState(잘못된 데이터 거부·변경 없음) | STEP 024 |
| IdGeneratorSaveData | Assets/_Game/Core | ID 발급기 저장 데이터(종류별 마지막 번호 목록) | STEP 024 |
| GameRandom | Assets/_Game/Core | 반복 가능한 난수(STEP 055, SplitMix64·정수만): 같은 시드 = 같은 숫자(모든 기기 동일, 기준값 테스트), 상태가 숫자 하나(State — 저장·이어 쓰기, 056 채용 시장), Range(양끝 포함·고른 분포), PickWeighted(가중치 비율, 0은 안 나옴). 보안용 아님, 용도마다 하나씩 | STEP 055 |
| ISaveable (인터페이스) | Assets/_Game/Core | 저장 대상의 약속: SaveKey(`모듈.이름`)·SaveDataVersion·CaptureJson·TryValidateJson(검사만)·RestoreJson·ResetToNewGame. IdGenerator가 첫 구현(`core.ids` v1) | STEP 027 |
| IGameEvent (인터페이스) | Assets/_Game/Core | 이벤트 메시지 표시. 이벤트는 "이미 일어난 일"을 담은 readonly struct | STEP 028 |
| EventBus | Assets/_Game/Core | 이벤트 전달: Subscribe(같은 처리기 두 번·null 거부)/Unsubscribe/Publish(등록 순서, 처리기 하나가 실패해도 나머지 전달, 전달 중 등록·해제 안전, 16단 넘는 연쇄 발행은 무한 반복으로 보고 중단), SubscriberCount, DescribeSubscribers, ReportLeaks(해제 누락 경고) | STEP 028 |
| Wallet | Assets/_Game/Economy | 플레이어 자금 — 잔액이 바뀌는 유일한 곳(STEP 040, 순수 C#, ISaveable `economy.wallet` v1): TryAdd·TrySpend(거래 번호 Transaction ID·금액 1 이상·사유 필수), CanAfford, IsProcessed. 같은 거래 번호는 한 번만 적용(중복 거래 방지), 실패하면 잔액·기록 그대로이고 같은 번호로 다시 시도 가능, 잔액 0 ~ MaxBalance, 성공 후에만 MoneyChangedEvent, 처리 번호는 최근 4,096개 기억(더 오래된 번호도 거절), 잔액 부족 외 실패는 경고 로그(호출 쪽 버그) | STEP 040 |
| MoneyResult (열거형) / WalletSaveData | Assets/_Game/Economy | 거래 결과: Success·InsufficientFunds·InvalidAmount·ExceedsMaximum·DuplicateTransaction·InvalidTransactionId·MissingReason / 지갑 저장 데이터(balance, recentTransactions, forgottenUpTo) | STEP 040 |
| EconomySystem | Assets/_Game/Economy | IGameSystem(GameBootstrap 자식 Economy, InitOrder 1000): 설정 카드(Economy_Default)를 검사하고 Wallet 생성(시작 $10,000), `Current`, `Wallet`, NewTransactionId(IdGenerator로 Transaction 번호), TryEarn·TrySpend(새 번호 자동 발급) | STEP 040 |
| TransactionLog | Assets/_Game/Economy | 처리한 거래 번호 기록(STEP 042, Wallet·Inventory 공용): Contains·Remember(성공 후에만)·최근 N개 기억·ForgottenUpTo 이하도 거절·Validate(저장 데이터 검사)·Restore | STEP 042 |
| Inventory | Assets/_Game/Economy | 중앙 재고 — 재고가 바뀌는 유일한 곳(STEP 042, 순수 C#, ISaveable `economy.inventory` v1): 저장소마다 **자원별 용량**(개발자 결정: 합산 아님), 수량은 기본 단위(kg·mg·mL), TryAdd·TryRemove(거래 번호·수량 1 이상·사유 필수), **남은 공간보다 많으면 전부 거절**(개발자 결정 — 넣는 쪽이 GetFreeSpace만큼 넣음), 음수·용량 초과 없음, 같은 거래 한 번만, 실패하면 그대로·재시도 가능, 성공 후에만 InventoryChangedEvent, GetAmount·GetCapacity·GetFreeSpace·Holds·TotalAmount·TotalCapacity, TryCreateStorage(StorageSetup, Storage ID 발급), ResetToNewGame(시작 저장소 다시 만듦). STEP 043: GetMovableAmount(요청·출발 재고·도착 남은 공간 중 가장 작은 값, 불가능하면 0), TryTransfer(출발·도착 확인 → 두 쪽 새 값을 먼저 계산 → 둘 다 가능할 때만 함께 변경, 하나의 거래 번호, 모자라면 전부 거절, 두 쪽 모두 바뀐 뒤 InventoryChangedEvent 2개(출발 → 도착, 같은 번호)) . STEP 050(`economy.inventory` v2, v1도 불러옴 — 광석 금 0): 광석(원광석·가공 광석)은 저장소마다 **한 더미**(개발자 결정 — 무게 + 금 함유량), TryAddOre(OreBatch를 더미에 섞음), TryRemoveOre(요청 kg과 그 비율만큼의 금을 새 OreBatch로 꺼냄 — 출처는 섞임), TryRemove·TryTransfer도 광석이면 금을 비율대로 함께 옮김(내림, 전부 꺼내면 금도 전부), TryAdd로 넣은 광석은 금 0, GetOreGold·GetOreGrade·TotalOreGold. 금은 생기거나 사라지지 않음. STEP 073: TotalAmount·TotalCapacity(종류, skip) — 넘긴 저장소를 빼고 합계(위쪽 바가 장비 저장소를 뺌) | STEP 042·043·050·073 |
| InventoryResult (열거형) / StorageSetup | Assets/_Game/Economy | 재고 결과: Success·NotEnoughStock·NotEnoughSpace·InvalidAmount·DuplicateTransaction·InvalidTransactionId·MissingReason·UnknownStorage·ResourceNotStored·SameStorage(043)·NotOre·InvalidBatch(050) / 만들 저장소 설명(이름, Holds(자원, 용량, 처음 수량), Validate) | STEP 042 |
| InventorySaveData / StorageSaveData / StockSaveData | Assets/_Game/Economy | 재고 저장 데이터(저장소 목록·최근 거래 번호·잊은 번호 상한) / 저장소(id·name·stocks) / 자원(resource 번호·capacity·amount·gold(050 — 광석 더미의 금 mg, 광석이 아니면 0)) | STEP 042 |
| InventorySystem / StartingStorage / StartingStock | Assets/_Game/Economy | IGameSystem(GameBootstrap 자식 Inventory, InitOrder Economy + 10): Inspector의 시작 저장소 목록으로 Inventory 생성, `Current`, `Inventory`, NewTransactionId, FindStorageFor(자원), NewBatchId(050 — OreBatch ID) / 시작 저장소(이름·건물 설정 카드·처음 재고, ToSetup으로 기본 단위 변환·검사) / 처음 재고(자원·화면 단위 수량) | STEP 042 |
| OreBatch | Assets/_Game/Economy | 광석 묶음(STEP 050, 읽기 전용 값): ID(OreBatch)·광석 kg·금 mg·출처 광맥(None = 섞임)·품위(Grade, 계산값)·IsValid(1 t에 금 1,000 kg 넘으면 잘못). TryCreate, TrySplit(꺼낸 kg 비율만큼 금, 내림 — 나머지 금은 남은 쪽, 원래 ID 유지), TryMix(무게·금 합, 같은 광맥끼리만 출처 유지). Economy에 있어 재고가 보관하고 Mining이 만듦(Mining → Economy 방향 참조만) | STEP 050 |
| OreVeinState | Assets/_Game/Mining | 광맥 하나의 플레이 중 상태(STEP 046, EntityState): OreVein ID·카드 키·카드(Definition, 품위·경도·난이도·최대 인원은 카드에서 읽음)·처음 매장량·남은 매장량(음수 없음)·캔 양(남은 + 캔 = 처음)·남은 금(050: 처음 금·캔 금·남은 금 — 남은 금 = 처음 − 캔 금이라 합이 정확)·멈춤(IsStopped)·고갈(IsDepleted = 남은 0)·채굴 가능(CanMine = 멈춤 아님 + 고갈 아님)·작업자 ID 목록·빈 자리. 읽기만 공개, 변경은 OreVeins만. STEP 071: EquipmentId·HasEquipment(광맥마다 굴착기 1대, 광부 자리와 별개) | STEP 046·071 |
| OreVeins | Assets/_Game/Mining | 광맥 목록과 상태 변경의 유일한 곳(STEP 046, ISaveable `mining.veins` v1): TryCreateVein(유효한 카드·빈 자리 이름(047), 새 OreVein ID, 같은 카드로 여러 자리 가능), FindBySite(047), TryTakeOre(남은 양까지만 — 마지막 광석이면 고갈, 멈춤·고갈이면 거절), TryMineOre(050 — 캔 양과 그만큼의 금을 출처 광맥이 적힌 OreBatch로 돌려줌, 금 = 캔 뒤 캔 금 − 캔 전 캔 금이라 나눠 캐도 합이 정확), TrySetStopped(멈춤/재개), TryAddWorker(최대 인원·한 광부는 한 광맥만·고갈이면 거절)·TryRemoveWorker, FindVeinOf, TotalRemainingKilograms. 검사 후 변경 → VeinChangedEvent. 고갈된 광맥도 목록에 남음(개발자 결정). 저장: ID·자리 이름(047)·카드 키·처음/남은/캔 양·멈춤·작업자, 손상 데이터(자리 이름 잘못·중복, 합이 안 맞음·음수·모르는 카드·ID 중복·한 광부가 두 광맥) 거부. STEP 071: TryAddEquipment·TryRemoveEquipment(광맥마다 1대·한 대는 한 광맥만·고갈이면 거절)·FindVeinOfEquipment·TryMineOre(…, 굴착기 ID — 그 광맥의 굴착기만), 저장 **v2**(광맥마다 굴착기 ID, v1도 읽음 — 굴착기 없음, 한 장비가 두 광맥·음수는 거부) | STEP 046·071 |
| VeinChangedEvent / VeinChange / VeinResult | Assets/_Game/Mining | 광맥 변경 알림(광맥 ID·변화 종류·이번에 캔 양·남은 양·캔 양·인원·광부 ID) / 변화 종류(Created·OreTaken·Depleted·Stopped·Resumed·WorkerAdded·WorkerRemoved) / 요청 결과(Success·UnknownVein·InvalidAmount·Depleted·Stopped·WorkersFull·InvalidWorker·WorkerAlreadyAssigned·WorkerNotAssigned·InvalidBatch(050)). STEP 071: EquipmentAdded·EquipmentRemoved, 알림의 EquipmentId(OreTaken이면 그 광석을 캔 굴착기 — 없으면 광부), 결과 InvalidEquipment·EquipmentFull·EquipmentAlreadyAssigned·EquipmentNotAssigned | STEP 046·071 |
| OreVeinsSaveData / VeinSaveData | Assets/_Game/Mining | 광맥 저장 데이터(광맥 목록 / ID·definitionId·initialReserve·remaining·produced·stopped·workers) | STEP 046 |
| MiningSystem | Assets/_Game/Mining | IGameSystem(GameBootstrap 자식 Mining, InitOrder 2000 = Domains): 채굴 규칙 카드(Rules, 049 — Mining_Default → Rates), Inspector 시작 광맥 자리(VeinSite, TestMine: test_a·test_b — 047) 검사(자리 이름 중복·카드 키 충돌) → OreVeins 생성, 광맥 ID는 게임 ID 발급기(OreVein), 저장 불러오기 때 카드 키로 카드 찾기, Current . STEP 051: Production(MiningProduction) — 게임 시계의 GameMinutePassedEvent마다 ProduceMinute, GameTimeChangedEvent(불러오기·일시 정지·배속)마다 JumpTo, 광석 저장소는 InventorySystem.FindStorageFor(RawOre), 재고 시스템이 없거나 원광석 저장소가 없으면 시작 오류 | STEP 046·049·051 |
| VehicleSystem | Assets/_Game/Vehicles | IGameSystem(GameBootstrap 자식 Vehicles, InitOrder Domains + 10 = 광산 다음·광부 전, STEP 068): Inspector의 장비 카드 목록을 시작 때 검사(문제가 있으면 시작 오류) → Models, `Current`. 보유 장비는 069, 구매는 070. STEP 069: Fleet(EquipmentFleet — 중앙 재고·게임 ID 발급기 Equipment, 재고가 없으면 시작 오류). STEP 070: 주차 칸 목록(_parkingSpots — 6칸, 비어 있으면 시작 오류)·Purchase(EquipmentPurchase — EconomySystem 필요). STEP 071: 시작 검사 — 주차 칸 수 ≥ 모델별 최대 보유 합(돌아오는 장비가 늘 빈 칸을 찾도록). STEP 075: Service(EquipmentService), Inspector에 수리비 %·고장 기준·고장 확률·자동 보충 L/분·연료 묶음 L·가격·고장 시드 | STEP 068·069·070·071·075 |
| EquipmentModels | Assets/_Game/Vehicles | 구매할 수 있는 장비 모델 목록(STEP 068): TryCreate(카드 목록, 오류 목록) — 빈 칸·잘못된 카드·같은 키의 다른 카드·카드 없음 거부, 같은 카드 두 번은 한 번으로. Cards(목록 순서)·FindCard(키)·TryGetStats(키) | STEP 068 |
| EquipmentStats | Assets/_Game/Vehicles | 장비 수치(기본 단위 정수, STEP 068): 가격·유지비·작업 kg/h·적재 kg·연료 mL/h·내구도·닳는 시간·필요 기술력. OperatorPermille(운전원 기술력, 개발자 결정 — 부족해도 운전은 됨): 기술력 0 = 최저 %·필요 기술력 = 1000·100 = 최고 %, 사이는 직선(내림), 기술력이 높으면 절대 느려지지 않음. WorkKilogramsPerHourFor(기술력), TryFrom(카드) | STEP 068 |
| EquipmentFleet | Assets/_Game/Vehicles | 보유 장비 목록과 장비 상태 변경의 유일한 곳(STEP 069, ISaveable `vehicles.fleet` v1, 개발자 결정): TryAdd(모델 키·위치 → 내구도 가득·운전원 없음·주차·업그레이드 0, **중앙 재고에 장비 전용 저장소를 만들어 연료 가득**(트럭은 광석 적재 칸도), 실패하면 아무것도 안 남김, 상한 100대) · TryChangeState(허용 목록: 주차·이동·작업 서로, 어디서나 → 연료 없음·고장, 연료 없음 → 주차·고장, 고장 → 주차) · TryMove(x·z ±10,000 m, 방향 0~360) · TryChangeDurability(1/10,000점, 0~가득) · TrySetOperator(광부 ID 또는 없음, 072) · TrySetUpgrade(0~3 임시) · FuelMilliliters·FuelCapacityMilliliters(재고에서 읽음). 변경 알림 EquipmentChangedEvent. 저장: 위치·연료통 ID·내구도·운전원·상태·업그레이드, **불러오면 이동·작업은 주차, 연료 없음·고장은 그대로**, 손상 데이터 거부. STEP 073: LoadKilograms·LoadCapacityKilograms(트럭 짐 — 장비 저장소의 광석), IsMachineStorage(장비 연료통·짐칸 저장소인지) | STEP 069·073 |
| EquipmentState / EquipmentWorkState / EquipmentChange / EquipmentChangedEvent / EquipmentResult / EquipmentSaveData / EquipmentFleetSaveData | Assets/_Game/Vehicles | 장비 한 대의 상태(EntityState — Equipment ID·모델 키: 모델 카드·연료통 저장소 ID·DurabilityFine·Durability·운전원 ID·작업 상태·X·Z·Heading·업그레이드, 읽기만 공개) / 작업 상태(Parked·Moving·Working·OutOfFuel·Broken) / 변화 종류 / 알림 / 요청 결과 / 저장 형식 | STEP 069 |
| EquipmentPurchase | Assets/_Game/Vehicles | 장비 구매의 유일한 곳(STEP 070, 개발자 결정): CheckBuy(모델 → 보유 한도(카드 MaxOwned) → 빈 주차 칸 → 돈 순서로 확인, 아무것도 안 바꿈 — 버튼 표시용) · TryBuy(확인 → 지갑에서 가격 지급(사유 `buy.equipment`) → 첫 번째 빈 주차 칸에 Fleet.TryAdd → 등록 실패면 같은 금액 환불(`buy.equipment.refund`) + 오류 로그 → EquipmentPurchasedEvent). 한 번에 하나만(Busy), 빈 칸 = 반경 1 m 안에 장비가 없는 칸 | STEP 070 |
| ParkingSpot / BuyResult / EquipmentPurchasedEvent | Assets/_Game/Vehicles | 주차 칸 하나(x·z·방향, 검사) / 구매 결과(Success·UnknownModel·LimitReached·NoParkingSpot·InsufficientFunds·PaymentFailed·RegisterFailed·Busy) / 구매 알림(장비 ID·모델·가격·거래 번호) | STEP 070 |
| EquipmentSpawner · EquipmentView | Assets/_Game/Vehicles | 보유 장비를 광산에 내보냄(STEP 071, 장면 Equipment): Fleet의 장비마다 Prefab 하나(굴착기 Excavator·트럭 DumpTruck)를 저장된 위치·방향에, 두 개는 안 만듦, 추가 알림을 따름, 불러오기·새 게임으로 Fleet가 바뀌면 다시 맞춤 / 장비 물체(장비 ID만 들고, 카드 속도로 CharacterMover — 굴착기 1.5 m/s). STEP 073: 장비 물체를 눌러 선택(SelectableObject — 종류 Equipment·장비 ID, 루트의 BoxCollider는 Selectable 레이어, 크기는 WorldScale 표준 — 트럭 2.6 × 3.0 × 7.0 m·굴착기 3.0 × 3.2 × 5.0 m, 모습은 자식 Model), NavMeshModifier(길찾기 지도에서 제외 — 주차된 장비가 구멍을 내지 않음), 회전 속도 트럭 200°/s·굴착기 120°/s, 길찾기 반경 1.3·1.5 | STEP 071·073 |
| RouteProgress · RouteMath · TruckRoute | Assets/_Game/Vehicles | 고정 트럭 경로(STEP 074, 개발자 결정: 정해진 지점 + 지점 사이는 길찾기, 얇은 도로 표시): 경로 진행(지금 지점·끝·지점마다 다시 시도 2번) / 구간에서 벗어난 거리(6 m 넘으면 이탈) / 장면 경로(자식 Point들이 순서대로 지점, 실행하면 지점 사이에 폭 4 m 회색 도로 — 충돌체 없음) | STEP 074 |
| EquipmentService / ServiceRules / ServiceResult | Assets/_Game/Vehicles | 연료·마모·수리의 유일한 곳(STEP 075, 개발자 결정): 게임 1분마다 가동 중인 장비(굴착기 작업·트럭 주행 — IsRunning, 광부 쪽이 운전원이 운전 중일 때만으로 지정)가 카드의 시간당 연료를 쓰고 카드 시간에 걸쳐 닳음, 연료 0 → OutOfFuel·내구도 0 → Broken·30 미만이면 무작위 고장((30 − 내구도) × 0.5%/가동 시간, GameRandom 시드 75), 주차 칸에 서 있으면 연료 탱크 건물에서 분당 4 L 자동 보충, Refuel(그 자리에서 가득)·Repair(장비 값 20% × 닳은 비율, 올림, 즉시)·연료 구매(100 L $150). 돈은 지갑, 연료는 재고로만, 거래마다 새 ID, 실패하면 그대로·지불 후 실패는 환불 / 수치(VehicleSystem Inspector) / 결과 | STEP 075 |
| MiningRates | Assets/_Game/Mining | 채굴 계산용 정수 값(STEP 049): 시간당 기본 kg·무른/단단한 암석 효율(천분율, 1000 = 100%). TryFrom(MiningDefinition) — 카드가 없거나 잘못되면 false, 기본값은 "값 없음"(채굴 0). STEP 065: StrengthReliefPercent(근력 100이 경도 감소에서 덜어내는 비율, 기본 0 = 예전 계산) | STEP 049·065 |
| MinerPower | Assets/_Game/Mining | 광부 한 명의 채굴 능력(STEP 065): 능력치 효율(천분율)·근력. Mining은 광부 능력치를 모르고 Workers가 이것으로 바꿔 줌(WorkerSystem.PowerOf — WorkerAbility.MiningEfficiency, 근력). Standard = 100%·근력 0(예전 계산), 범위 밖은 0 | STEP 065 |
| MiningCalculator | Assets/_Game/Mining | 기본 채굴 계산(STEP 049, 정적·정수만 → 같은 조건 = 같은 양): EfficiencyPermille(경도 1~10 직선, 100% → 40%: 경도 3 = 867‰·6 = 667‰), Kilograms(기본 kg/h × 인원 × 효율 × 분 ÷ 60, 내림, 최대 1억 분), KilogramsInMinute(누적 총량의 차이 → 분 단위 합 = 전체, 자투리 손실 없음), LimitToRemaining, KilogramsFromVein(광맥 경도·인원 한도·멈춤/고갈·남은 양 반영, 광맥은 바꾸지 않음). 잘못된 값은 0. 게임 분 기준이라 배속과 무관. 광부 능력치는 STEP 065 . STEP 051: WorkUnitsPerMinute(1분 작업량 = 기본 kg/h × 인원 × 효율‰)·WorkUnitsPerKilogram(60,000) — 분마다 작업량을 더해 1 kg씩 꺼내면 인원이 바뀌어도 전체 계산과 정확히 같음. STEP 065: HardnessPermille(근력이 경도 감소의 일부를 덜어 줌 — 감소 × 근력/100 × 50%), MinerPermille(능력치 효율 × 경도 효율, 상한 MaxMinerPermille 150%, Standard = 예전 값), MinerKilogramsPerHour(광맥 창 표시), WorkUnitsPerMinuteForTeam | STEP 049·051·065 |
| MiningProduction | Assets/_Game/Mining | 채굴 생산(STEP 051, 순수 C#): 게임 1분마다 광부가 있는 채굴 가능 광맥을 계산기로 캐서(OreVeins.TryMineOre) 광석 저장소 원광석 더미에 넣음(Inventory.TryAddOre, 광맥·분마다 거래 번호 하나, 사유 "mining"). 1 kg 미만 작업량은 광맥별로 남겨 다음 분에 더함(손실 없음, 저장하지 않음 — 광맥당 1 kg 미만), 같은 분·이전 분은 무시(LastMinute), JumpTo(시간 건너뜀 — 건너뛴 시간은 생산 안 함), 남은 매장량까지만, **저장소 남은 공간을 먼저 확인하고 그만큼만 캠**(가득 차면 IsStorageFull·경고 한 번, 광맥에서 꺼내지 않아 버려지는 광석 없음), 광석 저장소는 매번 다시 찾음(재고 새 게임이면 저장소 ID가 바뀜), MinedKilograms·LeftoverWork·Reset. STEP 064: IsWorkerWorking 거르개(WorkerSystem이 "채굴 중인 광부만"으로 설정 — 비어 있으면 광맥 명단 모두)·CountWorking. STEP 065: WorkerPower(광부 능력 — WorkerSystem이 설정, 비어 있으면 모두 Standard)·PowerOf·TeamPermille(채굴 중인 광부마다의 비율 합)·MinerKilogramsPerHour — 매분 광부마다 자기 비율로 캠. STEP 071: EquipmentKilogramsPerHour(굴착기 속도 연결 — WorkerSystem이 설정, 작업 중이 아니면 0) × 광맥 단단함 효율(광부와 같은 규칙 — 굴착기 1대 = 표준 광부 4명), 광부 몫을 먼저 캔 뒤 굴착기 몫을 **따로 한 묶음**으로(1 kg 미만 자투리도 따로), EquipmentRate(화면 표시) | STEP 051·064·065·071 |
| VeinSite | Assets/_Game/Mining | 지도 위 광맥 자리(STEP 047): 자리 이름(소문자·숫자·`_`, 저장됨 — 바꾸지 않음) + 광맥 카드, Validate. 자리 이름으로 광맥 상태(OreVeinState.SiteKey)와 장면 물체(OreVeinView.SiteKey)를 연결 | STEP 047 |
| WorkerStats | Assets/_Game/Workers | 광부 기본 능력치(STEP 052, 읽기 전용 값): 근력·지구력·숙련도·기술력, 각 0~100 정수(유형 카드와 같은 범위), IsValid | STEP 052 |
| WorkerState | Assets/_Game/Workers | 고용 광부 한 명의 플레이 중 데이터(STEP 052, EntityState — Worker ID·유형 카드 키): 이름·유형 카드(Type)·능력치·하루 급여($ 정수)·경험치(쌓이기만, 0~10억)·피로도(0 쌩쌩 ~ 100 완전히 지침). 읽기만 공개, 변경은 WorkerRoster만. STEP 067: StartSkill(채용 때 숙련도 — 성장 상한 기준)·MinedKilograms(개인 생산 기록, kg) | STEP 052·067 |
| WorkerRoster | Assets/_Game/Workers | 고용 광부 명부와 광부 데이터 변경의 유일한 곳(STEP 052, ISaveable `workers.roster` v1): TryAddWorker(유효한 유형 카드·이름(1~24자, 앞뒤 공백·줄바꿈 없음, 한글 가능)·능력치·급여 → 새 Worker ID, 경험치 0·피로도 0), TryRemoveWorker(번호는 다시 쓰지 않음), TryAddExperience(1 이상, 상한에서 멈춤), TryChangeFatigue(0~100 안에서 멈춤, 0은 거절), TotalDailySalary, WorkerIds(추가 순서). 검사 → 변경 → WorkerChangedEvent, 거절이면 그대로. 새 게임은 빈 명부(채용은 STEP 057). 저장: ID·이름·유형 키·능력치·급여·경험치·피로도, 손상 데이터(ID 0·중복, 이름, 모르는 유형, 능력치·급여·경험치·피로도 범위 밖) 거부. STEP 067: 저장 v2(채용 때 숙련도·개인 생산 기록, v1도 읽음 — 채용 숙련도 = 지금 숙련도, 기록 0), TryAddMined(알림 없음, 상한 1조 kg), TryGrowSkill(숙련도만, 100 넘지 않음, 급여 그대로, SkillGrown 알림), 손상 검사(채용 숙련도 > 지금 숙련도·기록 범위 밖) | STEP 052·067 |
| WorkerChangedEvent / WorkerChange / WorkerResult | Assets/_Game/Workers | 광부 변경 알림(광부 ID·변화 종류·경험치·피로도) / 변화 종류(Added·Removed·ExperienceGained·FatigueChanged) / 요청 결과(Success·UnknownWorker·InvalidName·InvalidType·InvalidStats·InvalidSalary·InvalidAmount). STEP 067: SkillGrown | STEP 052·067 |
| WorkerRosterSaveData / WorkerSaveData | Assets/_Game/Workers | 광부 명부 저장 데이터(광부 목록 / id·name·typeId·strength·endurance·skill·technique·dailySalary·experience·fatigue) | STEP 052 |
| WorkerSystem | Assets/_Game/Workers | IGameSystem(GameBootstrap 자식 Workers, InitOrder 3000 = DependentDomains): Inspector의 광부 유형 카드 목록(054: 5종) 검사(빈 칸·잘못된 카드·키 충돌·카드 없음이면 시작 오류) → WorkerRoster 생성, 광부 ID는 게임 ID 발급기(Worker), FindType(저장 불러오기용), Current . STEP 053: 규칙 카드(RulesCard → Rules, 없거나 잘못되면 시작 오류) . STEP 055: 이름 카드(_names, 없거나 잘못되면 시작 오류) → Candidates(CandidateGenerator, 유형은 Inspector 순서 — 같은 시드 = 같은 후보), NewCandidateId(Candidate ID) . STEP 056: Market(RecruitmentMarket — 규칙 카드의 후보 수·갱신 주기, 고용 광부 이름 피함, 새 게임 시드는 무작위), GameDayStartedEvent 구독(Shutdown에서 해제) . STEP 057: Hiring(WorkerHiring — EconomySystem 지갑·거래 번호, 규칙 카드의 고용 상한, 지갑 없으면 시작 오류) . STEP 059: Dismissal(WorkerDismissal — 광맥 자리 VeinWorkerLinks, MiningSystem 없으면 시작 오류). STEP 060: Payroll(지갑·거래 번호·오늘 날짜, 날 시작 이벤트에서 급여 먼저 → 새 후보 목록). STEP 066: Fatigue(MinerFatigue), 생산 능력에 피로 감소 반영(효율 × SpeedPermille). STEP 067: Growth(MinerGrowth — 광부 비율은 MinerPermille(같은 PowerOf)로, 생산과 같은 계산). STEP 071: EquipmentJobs(VehicleSystem이 있을 때) 만들고 Production.EquipmentKilogramsPerHour 연결. STEP 072: Operators(EquipmentOperators — EquipmentJobs와 함께), 해고 연결에 EquipmentOperatorLinks, Jobs·Fatigue.IsOperator·Growth.OperatorOf, EquipmentJobs.OperatorPermille(운전 중일 때만 카드의 기술 효율 × 피로 속도). STEP 074: TruckDrives(VehicleSystem이 있을 때). STEP 075: EquipmentService.IsRunning = 운전원이 운전 중 | STEP 052·053·055·056·057·059·060·066·067·071·072·074·075 |
| WorkerRules | Assets/_Game/Workers | 광부 규칙의 정수 값(STEP 053, 읽기 전용): 효율 ‰(500~1500)·가중치 %·급여 기준 $, TryFrom(카드), default는 무효 → 모든 계산 0 | STEP 053 |
| WorkerAbility | Assets/_Game/Workers | 능력치 → 숫자(STEP 053, 정수만 — 같은 능력치 = 같은 결과): TryMiningScore(가중 평균, 1/100 단위 0~10000), TryMiningEfficiency·MiningEfficiency(최저~최고 직선, 내림, 상한), CapEfficiency(나중 보너스(067)도 50~150% 안으로), AverageStatHundredths, TryDailySalary(기본 + 평균 × 1점당, 내림). **0~100 밖 능력치나 규칙 없음은 계산에 쓰지 않음**(Try는 false, 일반 함수는 0 = 일 안 함·급여 없음). 채용(055)·실제 채굴(065)에서 사용 | STEP 053 |
| WorkerCandidate | Assets/_Game/Workers | 채용 후보(STEP 055, 읽기 전용): Candidate ID·이름·유형 카드·능력치·하루 급여(능력치 계산)·채용비(유형 카드), IsValid(광부로 추가 가능한 값인지). 채용(057) 시 새 Worker ID로 광부가 됨 | STEP 055 |
| CandidateGenerator | Assets/_Game/Workers | 채용 후보 생성(STEP 055): 유형 카드 가중치로 유형 선택 → 유형 범위 안에서 능력치 4개(고른 분포) → 이름 목록에서 이름 + 성 → 급여(WorkerAbility)·채용비. **같은 시드 = 같은 후보**. ID는 호출하는 쪽이 줌(Candidate 종류만). 설정(규칙·유형·이름·가중치 합) 잘못이면 모든 문제를 담아 거부. 목록 크기·갱신·중복 방지는 056 | STEP 055 |
| RecruitmentMarket | Assets/_Game/Workers | 채용 시장(STEP 056, ISaveable `workers.recruitment` v1, 개발자 결정): 후보 Size명(4), 새 게임은 꽉 찬 목록, OnDayStarted(day) — day ≥ NextRefreshDay면 **목록 전체 교체**(시간을 건너뛰어도 한 번), NextRefreshDay = day + RefreshDays(1). TryRemoveCandidate(채용 057 — 자리는 다음 목록까지 빈칸), TryGet, Candidates. 중복 방지: 후보마다 새 Candidate ID, 목록 안·고용 광부와 이름 겹치면 다시 만듦(자리당 50번). 난수 상태 저장 → 불러와도 다음 목록 동일. RecruitmentChangedEvent(Refreshed·CandidateRemoved·Restored). 손상 데이터(버전, 갱신일 0, 후보 수 초과, ID 0·중복, 이름 빈칸·중복, 모르는 유형, 능력치·급여·채용비) 거부 | STEP 056 |
| RecruitmentChange · RecruitmentChangedEvent · RecruitmentSaveData · CandidateSaveData | Assets/_Game/Workers | 채용 시장 변경 종류·알림(후보 ID·남은 수·다음 갱신일)·저장 데이터(난수 상태·다음 갱신일·후보 목록) | STEP 056 |
| WorkerHiring | Assets/_Game/Workers | 광부 채용 거래(STEP 057, 유일한 채용 장소): TryHire(후보 ID) — 검사(목록에 있음·값 유효(Roster.CanAddWorker)·MaxWorkers(8) 미만·자금) → 새 Transaction ID로 채용비 한 번 지급(`hire.worker`) → Roster.TryAddWorker(후보 값 그대로) → Market.TryRemoveCandidate → WorkerHiredEvent. 실패면 아무것도 안 바뀜. 연속 클릭: 두 번째는 후보가 없어 CandidateNotAvailable, 채용 이벤트 안에서 또 채용하면 Busy. 등록 실패 시(검사 후라 원래 없음) 환불 `hire.refund`. CheckHire(버튼 회색 표시용), HasFreePlace | STEP 057 |
| HireResult · WorkerHiredEvent | Assets/_Game/Workers | 채용 결과(Success·CandidateNotAvailable·RosterFull·InsufficientFunds·InvalidCandidate·Busy·PaymentFailed)·채용 알림(후보 ID·광부 ID·채용비·거래 번호) | STEP 057 |
| MinerActivities | Assets/_Game/Workers | 광부 상태(STEP 063, 유일한 광부 상태 변경 장소): 광부마다 StateMachine 하나. 허용: 대기 → 이동·휴식, 이동 → 대기·채굴·운전·휴식, 채굴·운전 → 작업 종료, 작업 종료 → 대기(게임 5분 뒤 저절로 — 개발자 결정), 휴식 → 대기. TryChange(결과 MinerActivityResult), Check, Stop(긴급 정지 → 대기), Get(고용 안 된 광부는 대기), Count, FinishingMinutesLeft. 개발자 결정: 밀린 급여 광부는 채굴·운전 시작 거부(Unpaid), 급여일에 Unpaid가 되면 하던 일 즉시 멈춤; 저장 안 함 — 불러오면 ResetToRoster로 모두 대기. 새 광부는 대기, 해고하면 잊음. WorkerSystem.Activities. STEP 066(개발자 결정): 채굴 ⇄ 휴식 직접 전환 허용(그 자리에서 쉬고 다시 채굴) | STEP 063·066 |
| MinerActivity · MinerActivityResult (열거형) · MinerActivityChangedEvent | Assets/_Game/Workers | 광부 상태 Idle·Moving·Mining·Driving·Resting·Finishing / 결과 Success·UnknownWorker·NotAllowed·Unpaid·Busy / 상태 바뀜 알림(광부 ID·전·후·강제 여부) | STEP 063 |
| MinerFatigue | Assets/_Game/Workers | 피로·자동 휴식(STEP 066, 개발자 결정): 게임 1분마다 채굴(운전) 중이면 피로 증가(지구력이 높을수록 느림), 휴식·대기 중이면 회복, 걷기·마무리는 그대로. 80%가 되면 그 자리에서 휴식(일자리 유지), 20%까지 회복하면 바로 다시 채굴(일자리가 없으면 대기). 피로 값은 명부(TryChangeFatigue)에만 저장, 1% 미만은 여기서 세고 저장 안 함(다른 곳에서 바뀌면 명부 값을 따름). PassMinute·FineFatigue·ResetToRoster. WorkerSystem.Fatigue | STEP 066 |
| FatigueRules | Assets/_Game/Workers | 피로 규칙 정수 값(STEP 066): RestAt·ResumeAt, WorkMinutesFor(지구력 0 = 절반·50 = 카드 값·100 = 두 배, 사이는 직선), GainPerMinute·RecoveryPerMinute(1/10000 점 단위 — 분마다 정확히 더해짐), SpeedPermille(50%까지 1000, 100%에서 700) | STEP 066 |
| MinerGrowth | Assets/_Game/Workers | 개인 생산 기록·경험치·성장(STEP 067, 개발자 결정): 광맥에서 광석이 나가면(VeinChangedEvent OreTaken) 그 광맥에서 채굴 중인 광부들이 각자 비율대로 나눠 가짐(남는 kg은 나머지가 큰 순서 — 합이 캔 양과 정확히 같음) → 명부 TryAddMined, 1t당 XP(1 XP 미만은 여기서 세고 저장 안 함), 같은 광맥에 채굴 중인 베테랑이 있으면 신입은 2배 → TryAddExperience, 숙련도 = GrowthRules.SkillFor(채용 숙련도, XP)까지 TryGrowSkill. Credit(테스트용 공개)·ResetToRoster. WorkerSystem.Growth. STEP 071: 굴착기가 캔 광석(알림에 EquipmentId)은 광부 기록·경험치에 넣지 않음. STEP 072: 굴착기 광석은 그 운전원(Driving)의 기록에, 경험치는 광부의 50%(규칙 카드 OperatorExperiencePercent) | STEP 067·071·072 |
| GrowthRules | Assets/_Game/Workers | 성장 규칙 정수 값(STEP 067): ExperiencePerTon·ExperiencePerSkillPoint·MaxSkillGrowth, SkillFor(채용 숙련도 + XP/1,000, 최대 +20·100 넘지 않음), IsMentor(70 이상)·IsApprentice(50 미만)·ApprenticeExperiencePercent | STEP 067 |
| MinerJobs | Assets/_Game/Workers | 광부 작업 배정(STEP 064, 유일한 배정·해제 장소, 개발자 결정: **광맥 창에서 광부를 골라 배정**, **급여를 못 받은 광부는 배정 거부·급여일에 Unpaid가 되면 일자리 잃음**): TryAssign(광맥 OreVeins.TryAddWorker로 자리 얻고 작업 위치 번호 = 가장 앞의 빈 번호, 대기·이동 중인 광부만 — 아니면 Busy), TryCancel, 광부 하나에 일 하나, 광맥에서 빠진 광부(해고·고갈 등)는 자리도 지움, Check(사전 확인), VeinOf·WorkerAt·TryGetJob, 저장 안 함 — 불러온 뒤 ResetToVeins로 광맥 명단에서 다시 만듦. WorkerSystem.Jobs. STEP 065(개발자 결정): 광맥이 고갈되면 그 광맥의 일자리를 모두 해제(광부는 작업 종료 → 걸어서 복귀) | STEP 064·065 |
| AssignResult (열거형) · MinerJobChangedEvent | Assets/_Game/Workers | 배정 결과 Success·UnknownWorker·UnknownVein·AlreadyAssigned·VeinFull·VeinDepleted·Unpaid·Busy / 배정·해제 알림(광부·광맥·작업 위치 번호·배정 여부) | STEP 064 |
| MinerWorkController | Assets/_Game/Workers | 광부 움직임 연결(STEP 064, 장면 Miners에 붙음, 개발자 결정: **해제하면 대기 장소로 걸어서 복귀**, **도착해 채굴 중인 광부만 생산**): 매 프레임 광부마다 일자리와 상태를 맞춤 — 일 있음: 대기 → 이동(그 광맥의 작업 위치로 걷기) → 도착하면 채굴, 못 가면 일자리 해제. 일 없음: 채굴·운전 → 작업 종료 → 대기 → 이동(자기 대기 자리로) → 대기. 작업 위치는 광맥 물체의 WorkSpots(장면에 없으면 해제하고 경고). 광맥 물체는 자리 키로도 찾고 다시 연결(새 게임·불러오기 뒤 ID가 바뀌어도). STEP 066: 일자리 없이 쉬고 있으면 대기로 바꿔 걸어서 복귀. STEP 072: 운전원은 장비 문(오른쪽 1.8 m)으로 걸어가 타고(MinerView.SetRiding — 몸 숨김·장비 따라 이동) 자리를 잃으면 문 옆에 내려 걸어 돌아감. STEP 073: 장비 문 위치를 표준 크기에 맞춰 2.3 m로 | STEP 064·066·072·073 |
| EquipmentJobs / EquipmentJobResult | Assets/_Game/Workers | 굴착기 광맥 배정·회수의 유일한 곳(STEP 071, 개발자 결정: 광맥 창 버튼, 광맥마다 1대·광부와 함께, 운전원은 072부터 — 지금은 카드 속도): CheckSend·TrySend(남는 굴착기 — 주차 중 먼저)·TrySend(광맥, 장비)·TryRecall, KilogramsPerHour(작업 중이고 광맥에 있을 때만 카드 속도 — 생산 연결), 광맥 고갈·장비 고장/연료 없음 → 자동 회수, ResetToVeins(불러온 뒤 맞지 않는 배정 해제). 장비와 채굴은 서로 직접 못 부르므로(4절) 둘 다 아는 광부 쪽에 둠 / 결과(UnknownVein·NoFreeExcavator·VeinHasExcavator·EquipmentBusy·EquipmentUnavailable·NotAssigned 등). STEP 072: KilogramsPerHour × OperatorPermille(운전원이 타서 운전 중일 때만 — 없으면 0) | STEP 071·072 |
| EquipmentWorkController | Assets/_Game/Workers | 장비 움직임 연결(STEP 071, 장면 Equipment에 붙음, 개발자 결정: **길을 따라 천천히 이동**): 매 프레임 비교 — 배정 있음 → 이동(Moving)으로 광맥의 굴착기 자리에 가서 도착하면 광맥을 보고 작업(Working), 배정 없음 → 이동으로 빈 주차 칸에 가서 주차(Parked). **Fleet의 위치는 지금 가는 목적지**(주차 칸은 출발 때부터 차지, 가는 중에 저장하면 목적지에서 불러옴 — 광맥 옆이면 바로 다시 일함). 갈 수 없으면 배정 해제하고 그 자리에 주차. STEP 072: 운전원이 타서 Driving일 때만 출발·작업, 가는 중 운전원이 내리거나 쉬면 그 자리에 멈춤(Parked), 운전원 없이 회수되면 그 자리에서 기다림, 주차 칸에 돌아오면 운전원이 내림. STEP 074: 시험 주행 중인 트럭은 장면의 TruckRoute를 따라 지점마다 길찾기, 도착하면 다음 지점, 구간에서 6 m 넘게 벗어나면 그 지점으로 다시(2초에 한 번까지), 갈 수 없으면 2번 다시 시도 후 포기(Fail), 끝나면 빈 주차 칸으로 — 주차 칸에 돌아오면 운전원이 내림(트럭은 집에 서 있어도 운전원 유지). STEP 075: 연료 없음·고장이면 그 자리에 멈추고 시험 주행 실패 처리·운전원 하차(광맥 작업은 EquipmentJobs가 취소) | STEP 071·072·074·075 |
| EquipmentOperators / OperatorResult / EquipmentOperatorLinks | Assets/_Game/Workers | 장비 운전원 배정의 유일한 곳(STEP 072, 개발자 결정: 광맥 창에서 광부 고르기, 운전원이 있어야 일함, 걸어가서 타고 함께 이동, 피로·경험치): 자리는 Fleet(EquipmentState.OperatorId, 저장됨)에, 규칙은 여기 — 한 사람 한 자리·한 자리 한 사람, 광맥 작업·급여 미지급·바쁜(Idle·Moving 아님) 광부는 불가, 다른 광부를 고르면 교체(전 운전원은 내림). OperatorOf·FindMachineOf·IsAboard(Driving·Resting)·IsDriven(Driving)·Check·TryAssign·TryRelease(내리면 Idle), 급여일 미지급이면 내림, ResetToRoster(불러온 뒤 맞지 않는 자리 해제·남은 운전원은 바로 Driving) / 결과 / 해고 연결(해고하면 내림, 직무 "Driving Basic Excavator") | STEP 072 |
| TruckDrives / TestDriveResult | Assets/_Game/Workers | 트럭 시험 주행의 유일한 곳(STEP 074, 개발자 결정: 트럭 창의 Test Drive 버튼, 운전원이 타야 출발): Check·TryStart(트럭만·경로 있음·고장/연료 없음 아님)·TryStop·Complete·Fail(이유 — LastProblem)·Reset, 트럭마다 RouteProgress. 저장하지 않음(불러오면 주차) / 결과 | STEP 074 |
| LogisticsSystem | Assets/_Game/Logistics | IGameSystem(GameBootstrap 자식 Logistics, InitOrder DependentDomains + 20 = 광부 다음, STEP 076): Inspector의 쇄석기 투입구 이름(_crusherHopperName "쇄석기" — InventorySystem 시작 저장소 이름과 같아야 함)·자동 요청 최대 수(3). 재고·장비 시스템, 덤프트럭 카드 적재량, 투입구 시작 저장소가 없으면 시작 오류. Requests·Planner, HopperStorageId·SourceStorageId(매번 찾음), IsHopper(상단 바가 빼고 셈), EnsureHopper(예전 저장 파일에 투입구 추가) | STEP 076 |
| TransportRequests / TransportRequest / TransportPriority / TransportRequestState / TransportResult / TransportChange / TransportRequestChangedEvent / TransportRequest(s)SaveData | Assets/_Game/Logistics | 운송 요청 목록의 유일한 곳(STEP 076, ISaveable "logistics.requests", 개발자 결정): TryCreate(출발·도착 저장소, 자원, 수량, 우선순위, 게임 분 — 없는 저장소·같은 저장소·담을 수 없는 자원·수량 0 또는 도착 용량 초과·잘못된 우선순위·50개 초과 거부), TryCancel(목록에서 빼고 Cancelled), TrySetPriority, SetAutoEnabled, NextPriority(Normal → High → Low), 순서 = 높은 우선순위 먼저·같으면 먼저 만든 것, WaitingAmountTo/From·CountBetween. 요청은 일의 설명일 뿐 재고를 옮기지 않음(078–080). 불러오기는 재고 다음("economy." 먼저) — 저장소가 없어진 요청은 버림, 불러온 뒤·새 게임 때 afterLoad(투입구 확인) | STEP 076 |
| TransportPlanner / TransportStorages | Assets/_Game/Logistics | 자동 운송 요청(STEP 076, 개발자 결정: 자동·트럭 한 대 분량): 게임 1분마다 Auto가 켜져 있고, 대기 요청을 빼고도 쇄석기 빈 공간과 광석 저장소 원광석이 각각 한 대 분량 이상이면 Normal 요청 하나(구간당 최대 3개) / 구간 저장소 찾기: 투입구(이름 + 원광석), 광석 저장소(투입구·장비 저장소가 아닌 첫 원광석 저장소), EnsureHopper(빈 투입구 만들기, 한 번만) | STEP 076 |
| MinerView | Assets/_Game/Workers | 광산의 광부 물체(STEP 062, Prefab `Prefabs/Workers/Miner`): 임시 캡슐 몸통(키 1.75 m, 유형 색 — MaterialPropertyBlock `_BaseColor`), 몸통 CapsuleCollider(Selectable 레이어), NavMeshAgent(반지름 0.35·높이 1.75·속도 2.5) + CharacterMover. Bind(광부) → SelectableObject에 광부 ID·이름(Worker 종류). 광부 데이터는 들고 있지 않음(명부에서 찾음) | STEP 062 |
| MinerSpawner | Assets/_Game/Workers | 광부 등장·제거(STEP 062, 개발자 결정: 광석 저장소 옆에 줄지어 등장, 해고하면 즉시 사라짐): WorkerChangedEvent Added → 생성, Removed → 즉시 숨기고 제거. 명부의 광부마다 정확히 하나(두 번 안 만듦). 시작 때와 명부가 이벤트 없이 바뀌었을 때(새 게임 — 수가 다르면 자동, 불러오기 — STEP 109가 Sync 호출) 명부에 맞춤. 자리 4열 × 2줄, 간격 1.5 m(빈 자리 먼저), 걸을 수 있는 지도에 맞춰 놓음. TryGetMiner, GetMiners, PlacePosition | STEP 062 |
| WorkerTypeColors | Assets/_Game/Workers | 광부 유형별 임시 색(STEP 062에 HireFormat에서 옮김 — 채용 화면 초상화와 광산의 광부가 같은 색) | STEP 058·062 |
| WorkerDismissal | Assets/_Game/Workers | 광부 해고(STEP 059, 유일한 해고 장소, 개발자 결정: **무료**(채용비 돌려받지 않음), **일하던 광부도 바로 해고·작업 자동 해제**): TryDismiss(광부 ID) — 고용된 광부인지 → 모든 IWorkerLinks가 자리를 풀어 줌(지금 광맥, STEP 072부터 장비 운전석) → 남은 연결 0인지 확인 → Roster.TryRemoveWorker(번호는 다시 안 씀) → WorkerDismissedEvent 한 번. 돈은 건드리지 않음. 연속 클릭: 두 번째는 UnknownWorker, 해고 이벤트 안에서 또 해고하면 Busy. 연결이 남으면 LinksRemain(광부는 그대로 — 없는 광부를 가리키는 곳이 생기지 않게). CheckDismiss, CountLinks, DescribeJob("Mining 광맥 이름"), AddLinks(장비 STEP 072가 추가) | STEP 059 |
| IWorkerLinks · VeinWorkerLinks | Assets/_Game/Workers | 광부 ID를 들고 있는 곳(STEP 059): CountLinks·ReleaseLinks·DescribeJob / 광맥 작업 자리 — 해고하면 OreVeins.TryRemoveWorker로 빠짐(광맥 인원·저장에 옛 ID 안 남음) | STEP 059 |
| DismissResult · WorkerDismissedEvent | Assets/_Game/Workers | 해고 결과(Success·UnknownWorker·Busy·LinksRemain)·해고 알림(광부 ID·이름·풀린 자리 수) | STEP 059 |
| Payroll | Assets/_Game/Workers | 하루 급여(STEP 060, ISaveable `workers.payroll` v1, 유일한 급여 지급 장소, 개발자 결정: **매일 자정, 그 순간 고용된 광부에게 하루치 전액**, **돈이 모자라면 밀린 급여 기록·일 멈춤(Unpaid)**, 다음 자정에 밀린 급여부터): OnDayStarted(day) — 끝난 날(day − 1)을 한 번만 지급(PaidThroughDay 기억, 같은 날·옛날 이벤트는 무시), ① 밀린 급여(`wage.backpay`) ② 하루 급여(`wage.daily`), 명부 순서, 지급마다 새 거래 번호, 자금은 0 밑으로 안 감. Owed·IsUnpaid(STEP 064부터 작업 규칙이 확인)·TotalOwed·UnpaidCount. 해고된 광부의 밀린 급여는 사라짐. 새 게임은 오늘 이전 날을 지급된 것으로 봄. 손상 데이터(버전, 음수 날, ID 0·중복, 금액 0 이하) 거부 | STEP 060 |
| PayrollPaidEvent · PayrollSaveData · OwedWageSaveData | Assets/_Game/Workers | 급여 지급 알림(지급한 날·지급액·받은 인원·못 받은 인원·밀린 급여 합)·저장 데이터(지급한 마지막 날·밀린 급여 목록 / 광부 ID·금액) | STEP 060 |
| OreVeinView | Assets/_Game/Mining | 장면의 광맥 물체(STEP 047, Prefab `Prefabs/Mining/OreVein`): 자리 이름·카드·작업 위치(WorkSpots — 카드 최대 인원만큼 앞에서부터 사용)·광석 내려놓는 위치(OreDropPoint). Start에서 MiningSystem의 같은 자리 광맥을 찾아 SelectableObject에 ID 설정(Link, 불러오기 후 다시 호출), 표시(Marker) 켜기/끄기, Validate. STEP 071: EquipmentSpot(굴착기가 서서 일하는 자리 — Prefab에서 광맥 왼쪽 (−6.5, 0, 1.5)) | STEP 047·071 |
| Money | Assets/_Game/Core | 돈 규칙(STEP 039, 개발자 결정: 최소 단위 1달러, 정수 long): Symbol "$", MaxAmount $999,999,999,999(두 금액을 더해도 long 넘침 없음), IsValidAmount(0~최대), TryAdd·TrySubtract·TryMultiply(한계 초과·음수·넘침이면 실패, 결과 0), TryValueOf(수량 × 단가를 decimal로 정확히 계산 후 내림 — 나눠 팔아도 돈이 생기지 않음), Format("$12,345", 음수 "-$1,200", 기기 언어와 무관), FormatChange("+$500"), FormatCompact(10만 이상 "$123.4K"·"$12.3M"·"$1.2B", 항상 내림) | STEP 039 |
| GameClock | Assets/_Game/Core | 순수 C# 게임 달력: 현실 초 → 게임 분(기본 1초 = 2분, 하루 = 현실 12분 — 개발자 결정), 1분 채워질 때마다 GameMinutePassedEvent, 자정에 GameDayStartedEvent. Day(1부터)·Hour·Minute·TotalMinutes(1일 00:00부터 분), 한 번에 최대 0.25초만 더함(백그라운드 복귀 시 시간 몰림 방지), 음수·NaN 무시, SetTime(불러오기 — 건너뛴 시간은 생산 안 함)·SetMinutesPerRealSecond(0 = 멈춤) → GameTimeChangedEvent, Format("Day 3 07:05"), HoursPerMinuteEvent(시간당 값 × 1/60). STEP 038: BaseMinutesPerRealSecond × SpeedMultiplier(0 초과 10 이하) = MinutesPerRealSecond, SetPaused(정지 중 0 — 분 이벤트·생산 없음, 배속은 기억), SetSpeedMultiplier(정지 중 골라도 정지 유지). 보완: ISaveable `core.time` v1(GameClockSaveData — 시각·분 조각·배속·정지, 불러오면 분 이벤트 없이 GameTimeChangedEvent 1번 → GameTimeSystem이 Unity timeScale도 다시 맞춤, ResetToNewGame = 시작 시각·보통 속도) | STEP 037·038 |
| GameTimeSystem | Assets/_Game/Core | IGameSystem(GameBootstrap 자식 GameTime, InitOrder 100 = 가장 먼저, 실행 순서 -900): 매 프레임 실제 시간(unscaled)으로 Clock.Advance, `Current`, `Clock`, `SimulationDeltaTime`(걷기·운전 같은 움직임용 = 실제 프레임 시간 × 배속, 게임 분 아님), 시작 1일 차 06:00, 새 날마다 로그 1줄. STEP 038: 배속 1·2·3배(개발자 결정, Inspector 목록) — Pause·Resume·TogglePause·SetSpeed(목록에 있는 값만)·CycleSpeed(가장 빠른 다음은 보통), IsPaused·SpeedMultiplier·EffectiveSpeed(정지 = 0), 정지 중 SimulationDeltaTime 0, Unity Time.timeScale도 같은 값으로 맞춤(나중의 NavMesh 이동·애니메이션도 함께 멈춤·빨라짐), 종료 시 timeScale 1로 복구, Inspector 오른쪽 클릭 메뉴(Pause·Resume·Next Speed) | STEP 037·038 |
| GameMinutePassedEvent / GameDayStartedEvent / GameTimeChangedEvent | Assets/_Game/Core | 게임 시간 이벤트(Core가 정의, GameClock만 발행): 1분 경과(정확히 1분, 생산·피로·비용 계산 단위) / 새 날 시작(일급·일일 통계·습격 판정) / 시간 건너뜀·속도 변경(STEP 038: IsPaused·SpeedMultiplier 포함) | STEP 037·038 |
| GameLog | Assets/_Game/Core | 로그 양식 `[분류] 무슨 일: 이유 (값)`. Info는 에디터·개발 빌드에서만, Warning/Error/Exception은 항상 | STEP 028 |
| QuarterViewMath | Assets/_Game/UI/Camera | 쿼터뷰 카메라 순수 계산: 각도→회전, 바라보는 점·거리→위치, 가로 시야각, 영역(폭·높이·깊이) 전체가 화면에 들어오는 최소 거리(8개 모서리 기준, 여백 비율), 화면 광선 → 지면 지점(TryRayToGround), 바라보는 점 경계 제한(ClampFocus), 프레임률과 무관한 감속(DecayVelocity) | STEP 031·033 |
| QuarterViewCamera | Assets/_Game/UI/Camera | 게임 카메라(Main Camera에 부착): 원근 쿼터뷰, Focus·Distance·FitDistance·Yaw·Pitch 제공, 시작 시 광산 전체 맞춤(FitWholeArea), 화면 비율 변경 시 거리만 다시 맞춤(RefitDistance, 위치 유지), MoveFocus(바라보는 점 이동 — 광산 경계 밖으로 못 나감), SetDistance(확대 — MinDistance 15 m ~ FitDistance), 화면 비율 바뀌어도 확대 정도 유지, ApplyView | STEP 031·033·034 |
| QuarterViewCameraController | Assets/_Game/UI/Camera | 입력 → 카메라(Main Camera에 부착): Pan 명령마다 손가락 밑 땅 지점이 손가락을 그대로 따라오게 이동(거리와 무관하게 1:1), 놓으면 미끄러지다 감속(최대 120 m/s, 감속 5), 화면을 누르거나 입력이 꺼지면 즉시 멈춤, 경계에 닿은 방향은 멈춤. ProcessFrame(테스트도 같은 경로 사용). Zoom: 짚은 지점(커서·두 손가락 중앙)의 땅이 그대로 있게 확대, 휠은 부드럽게(목표 거리로 서서히), 핀치는 손가락에 바로 반응, 확대 시작 시 미끄러짐 멈춤. Rotate: 화면 가운데 땅을 중심으로 각도 변경(양수 = 화면에서 반시계, 오른쪽 버튼 끌기·두 손가락 비틀기), 회전하는 프레임에는 이동을 섞지 않고 미끄러짐 멈춤, 휠 확대 중이 아닐 때는 목표 거리를 실제 거리에 맞춤(전체 보기 한계가 바뀌어도 되돌아가지 않음) | STEP 033·034·035 |
| InputCommandType / InputCommand / PointerSample | Assets/_Game/Input | 공통 명령 종류(Pan·Zoom·Rotate·Tap)와 명령 값(위치·이동량 px·확대 배율·회전 각도) / 눌린 손가락 하나(id·위치) | STEP 032 |
| GestureRecognizer | Assets/_Game/Input | 순수 계산: 손가락 위치 → 명령. 한 손가락 = 탭(짧게·안 움직임) 또는 이동, 두 손가락 = 확대 또는 회전 중 먼저 기준을 넘은 하나로 고정, 두 손가락 뒤 남은 손가락은 다 뗄 때까지 무시, UI에서 시작한 제스처 무시, Cancel(입력 차단), 마우스 휠 확대·오른쪽 끌기 회전 | STEP 032 |
| GameInput | Assets/_Game/Input | IGameSystem(GameBootstrap 자식): 매 프레임 Input System(EnhancedTouch·Mouse)을 읽어 `Commands`(이번 프레임 명령 목록) 제공, `Current`, AddBlocker/RemoveBlocker(이유별 입력 잠시 끄기), SetUiHitTest, 끌기 기준은 화면 3 mm(dpi 환산), 제스처 끝날 때 개발 로그 1줄 | STEP 032 |
| UiPointerFilter | Assets/_Game/UI | EventSystem에 부착: 화면 좌표가 UI 위인지 판정(EventSystem.RaycastAll)해 GameInput에 등록 | STEP 032 |
| HudController | Assets/_Game/UI/Hud | 상단 HUD(STEP 044, 개발자 결정: 위쪽 가로 한 줄): 자금·게임 날짜/시각·금 합계·원광석 합계/용량(개발자 결정)·일시 정지·배속 버튼. 매 프레임 시스템 값을 읽고 **바뀐 값만** 글자를 다시 만듦(불러오기·새 게임 후에도 항상 맞음, 프레임마다 쓰레기 없음). 버튼은 GameTimeSystem 명령만 호출(일시 정지 = TogglePause, 배속 = SetSpeed + Resume), 켜진 버튼은 주황색. Refresh(테스트용 공개). STEP 073: 광석 합·최대치에서 장비 저장소(트럭 짐칸·연료통) 제외(개발자 결정, KI-022 해결 — 트럭을 사도 200 t) | STEP 044·073 |
| HudFormat / SafeAreaFitter | Assets/_Game/UI/Hud | HUD 글자(영어 기본): "$10,000"·"Day 1 06:00"·"Gold 1,234.56 g"·"Ore 12.34 / 200 t"(내림)·"2x"·"II" / 화면 안전 영역(노치·펀치홀 피하기, KI-003)에 맞춰 RectTransform 앵커 설정, 안전 영역·화면 크기가 바뀌면 다시 맞춤, ComputeAnchors(계산만) | STEP 044 |
| SelectableObject | Assets/_Game/Core | 탭해서 고를 수 있는 물체 표시표(물체의 맨 위 오브젝트에 부착): 종류(EntityKind — Building 시설·OreVein 광맥·Worker 광부·Equipment 장비), 표시 이름, Id(나중에 각 시스템이 연결). 충돌체는 "Selectable" 레이어(8번). Core에 두는 이유: 건설·광부 시스템이 새로 만드는 물체에 UI 참조 없이 붙일 수 있게 | STEP 036 |
| SelectionController | Assets/_Game/UI/Selection | Main Camera에 부착: Tap 명령만 읽어 카메라에서 탭 지점으로 광선 → Selectable 레이어만 맞힘(땅·경계·테스트 공간 제외). 정확히 안 맞으면 탭 근처 3 mm(화면 dpi 환산) 안의 가장 가까운 물체(작은 광부용). 빈 곳 탭 = 해제, 입력 차단 중 무시, 선택 물체가 없어지면 해제. Current, SelectionChanged(UI 모듈 안 C# 이벤트), TryPick, PickRadius, 선택 바뀔 때 로그 1줄 | STEP 036 |
| SelectionHighlight | Assets/_Game/UI/Selection | 선택 표시: 고른 물체의 충돌체 바닥 둘레에 하늘색 테두리(LineRenderer, M_Temp_Selection, 여백 0.5 m, 최소 1.8 m 폭), 물체를 따라감, 카메라 거리에 맞춰 선 굵기 조절(멀리서도 같은 굵기로 보임), 선택 없으면 숨김 | STEP 036 |
| VeinSpotMarkers | Assets/_Game/UI/Selection | 선택한 광맥의 작업 위치·광석 내려놓는 위치 표시만 켬(STEP 047, 개발자 결정: 선택했을 때만). SelectionController.SelectionChanged 구독, 선택이 바뀌면 이전 광맥 표시 끔. Main Camera(SelectionController 옆)에 있음 | STEP 047 |
| VeinInfoPanel | Assets/_Game/UI/Veins | 광맥 정보 창(STEP 048, 개발자 결정: 오른쪽 세로 창, 위쪽 바 아래): 광맥을 선택하면 열림 → 이름·상태(Mining 초록/Stopped 주황/Depleted 빨강)·남은/처음 매장량·품위·경도·난이도·인원(지금/최대)·캔 양. 매 프레임 확인해 값이 바뀔 때만 글자 갱신, 선택이 바뀌면 다른 광맥 표시, 해제·X 버튼·광맥 아닌 물체 선택 시 닫힘. Stop/Resume 버튼은 OreVeins.TrySetStopped만 호출(고갈이면 못 누름). HUD 루트에 있음 | STEP 048 |
| VeinInfoFormat | Assets/_Game/UI/Veins | 광맥 정보 창 글자 형식(영어, 양은 내림): "798.75 / 800.00 t", "1.25 t", "4 g/t", "3 / 10", "1 / 3", 상태(고갈이 멈춤보다 우선), 버튼 글자 | STEP 048 |
| HirePanel | Assets/_Game/UI/Workers | 채용 화면(STEP 058, 개발자 결정: 왼쪽 아래 Hire 버튼으로 열기, 카드 4장 가로 한 줄, 열려 있어도 시간 흐름): 머리줄(Hire Workers·Workers 지금/최대·다음 목록까지 게임 시간·X), 카드, 결과 문구. 열려 있을 때 매 프레임 확인 — 목록이 바뀌면 카드 다시 그림, **채용된 후보는 그 자리만 빈 카드(다른 카드는 그대로)**, 돈·인원이 바뀌면 버튼만 갱신. 채용 버튼은 WorkerHiring.TryHire만 호출, 버튼 상태는 CheckHire. HUD 루트에 있음. STEP 059: 열려 있는 동안 Crew 버튼도 숨김(_hideWhileOpen) | STEP 058 |
| CandidateCardView | Assets/_Game/UI/Workers | 후보 카드 하나: 임시 초상화(유형 색 + 머리글자), 이름, 유형(유형 색), 능력치 막대 4개(STR·END·SKL·TEC, 길이 = 값/100)와 숫자, 작업 적합도(Mining %), 하루 급여, 장단점 한 줄(유형 카드 Summary), 채용 버튼(Hire 비용 / Need 비용·Roster full이면 회색). 빈 카드 = "Hired" | STEP 058 |
| HireFormat | Assets/_Game/UI/Workers | 채용 화면 글자(영어): "Workers 2 / 8", "New list in 5h 07m", "Mining 93%"(내림), " / day", 버튼 글자, 결과 문구, 머리글자 "GB", 막대 길이, 유형별 임시 초상화 색 | STEP 058 |
| CrewPanel | Assets/_Game/UI/Workers | 광부 목록·해고 화면(STEP 059, 개발자 결정: Hire 옆 **Crew** 버튼으로 열기, 해고 무료, **해고 전 확인 창**, 일하던 광부도 해고): 머리줄(Crew·Workers 지금/최대·Payroll 하루 급여 합·X), 왼쪽 목록(줄 8개, 2열 × 4줄 — 누르면 선택, 처음엔 첫 광부), 오른쪽 상세, 결과 문구. Fire는 확인 창만 열고, 확인 창의 Fire만 WorkerDismissal.TryDismiss 호출(두 번 눌러도 한 번 — 누르면 바로 닫힘), Cancel·X는 취소, 그 광부가 이미 없으면 창이 저절로 닫힘. 해고 후 아래 광부(마지막이면 위 광부) 선택. 열려 있는 동안 Hire·Crew 버튼 숨김(_hideWhileOpen). HUD 루트에 있음. STEP 060: 머리줄 Next pay in(다음 자정까지 게임 시간)·Payroll 옆 빨간 Owed 합, 못 받은 광부는 목록에 빨간 Unpaid·상세에 밀린 금액 | STEP 059·060 |
| CrewRowView · WorkerDetailView | Assets/_Game/UI/Workers | 목록 한 줄(임시 초상화·이름·유형·Mining %, 선택 줄 강조) / 선택한 광부 상세(초상화·이름·유형·능력치 막대 4개·Mining·급여·XP·Fatigue·Job(작업 중이면 광맥 이름, 아니면 Idle)·빨간 Fire 버튼, 선택 없으면 "Select a worker"). STEP 067: 상세에 MinedText("Mined 12.34 t", 왼쪽 아래 — Fire 버튼과 겹치지 않음) | STEP 059·067 |
| CrewFormat | Assets/_Game/UI/Workers | 광부 목록 화면 글자(영어): "Payroll $170 / day", "XP 1,250", "Fatigue 35%", "Job: Idle", 확인 문구("Fire 이름?" + 채용비 안 돌려줌 + 하던 작업), 결과 문구. STEP 060: PayrollText(owed — 빨간 rich text), NextPayText("Next pay in 17h 30m"), OwedText, PaidNotice. STEP 067: MinedText("Mined 12.34 t", 내림) | STEP 059·060·067 |
| VeinCrewView · VeinCrewRowView | Assets/_Game/UI/Workers | 광맥 창의 작업 위치 줄(STEP 064): 선택한 광맥의 작업 위치마다 한 줄(광부 이름·상태 / "Free spot"), 광부가 있는 줄에 빨간 X(배정 해제), 초록 Assign 버튼(광부 고르기 창 열고 닫기, 자리가 없거나 고갈이면 꺼짐). STEP 065: 줄마다 그 광맥에서의 채굴 속도 RateText("0.45 t/h", 빈 자리는 비움) | STEP 064·065 |
| MinerPickerPanel · MinerPickRowView | Assets/_Game/UI/Workers | 광부 고르기 창(STEP 064): 광맥 창 왼쪽, 고용된 광부 카드 2열(이름·Mining %·상태·다른 광맥 이름), 배정할 수 없는 광부는 흐리게 + 이유, 고르면 배정하고 닫힘, 결과 문구. STEP 074: 운전원 모드를 광맥 없이도 엶(트럭 창) | STEP 064·074 |
| JobFormat | Assets/_Game/UI/Workers | 작업 배정 글자(영어): "Assign", "Free spot", "Pick a miner for 광맥", 결과 문구(Unpaid·VeinFull 등), 광부 없음 안내, RateText("0.45 t/h") | STEP 064·065 |
| MinerNameTag | Assets/_Game/UI/Workers | 선택한 광부 머리 위 이름표(STEP 062, 개발자 결정: 선택했을 때만): 매 프레임 광부 위치(발 + 2.3 m)를 화면 좌표로 따라감, 다른 것 선택·선택 해제·해고·카메라 뒤면 숨김, 이름은 명부에서 | STEP 062 |
| PayrollNotice | Assets/_Game/UI/Workers | 급여 지급 알림(STEP 060, 개발자 결정): PayrollPaidEvent를 받으면 아래 가운데에 4초(실제 시간 — 3배속·일시정지에도 읽힘) "Paid wages $280", 모자라면 빨간 "Not enough money for wages: 2 workers unpaid, $190 owed". 고용 광부가 없으면 표시 안 함. 열린 화면 위에 그림. HUD 루트에 있음 | STEP 060 |
| ShopPanel | Assets/_Game/UI/Vehicles | 장비 상점(STEP 070, 개발자 결정: Crew 옆 **Shop** 버튼으로 열기): 머리줄(Equipment Shop·X), 장비 카드 2장(가운데, 640 폭), 결과 문구. 열려 있을 때 돈·보유 대수가 바뀔 때만 카드 갱신, Buy 버튼은 Purchase.TryBuy만 호출, 버튼 상태는 CheckBuy. 열려 있는 동안 Hire·Crew 버튼 숨김(Hire·Crew 창도 Shop 버튼 숨김). HUD 루트에 있음 | STEP 070 |
| EquipmentCardView · ShopFormat | Assets/_Game/UI/Vehicles | 장비 카드 하나(임시 그림 = 종류 색, 이름·종류·성능·연료·유지비·필요 기술력·보유 대수·Buy 버튼) / 상점 글자(영어): "Dig 2.00 t/h"·"Load 10.00 t", "Fuel 12.0 L/h · tank 240.0 L", "Upkeep $40 / day", "Needs TEC 40", "Owned 1 / 2", 버튼(Buy $4,000 / Need $4,000 / Limit reached / Parking full), 결과 문구 | STEP 070 |
| VeinExcavatorView · ExcavatorFormat | Assets/_Game/UI/Vehicles | 광맥 창의 굴착기 줄(STEP 071): Excavator·상태(None / On the way / 초록 "Digging 1.60 t/h" / Out of fuel / Broken)·버튼 하나(초록 Send — 남는 굴착기가 없으면 회색 / 빨간 Recall), EquipmentJobs만 호출. HUD 루트에 있음 / 글자(상태·거절 문구 "No free excavator — buy one in the Shop.") | STEP 071 |
| VeinOperatorView · OperatorFormat | Assets/_Game/UI/Vehicles | 광맥 창의 운전원 줄(STEP 072): Operator·이름 · 상태(Driving 초록 / Walking·Resting 주황, 운전원 없으면 None, 굴착기 없으면 -)·빨간 X(내리기)·Pick/Change(광부 고르기 창을 운전원 모드로 — TEC·예상 효율 "TEC 45 · 104%"), EquipmentOperators만 호출. HUD 루트 / 글자. 굴착기 상태에 Needs operator·Operator walking·Operator resting 추가 | STEP 072 |
| EquipmentInfoPanel · EquipmentInfoFormat | Assets/_Game/UI/Vehicles | 장비 정보 창(STEP 073, 개발자 결정: 트럭·굴착기를 누르면 작은 창): 장비를 선택하면 열려 이름·상태(Parked/Moving/Working/Out of fuel/Broken)·종류·운전원·연료(160.0 / 160.0 L)·짐(트럭 0.00 / 10.00 t) 또는 작업(굴착기 — 보낸 광맥)·내구도를 보여 줌, 선택을 따라가고 해제되면 닫힘(광맥 창과 하나만), 정보만 보여 주고 아무것도 바꾸지 않음. HUD 루트 / 글자. STEP 074: 트럭이면 Operator 줄에 X·Pick/Change(광부 고르기 창 운전원 모드 — 광맥 없이), Test Drive/Stop 버튼 줄, 상태에 "Test drive 2 / 4"·Needs operator·Operator walking·Test drive failed, 창 높이 트럭 610·굴착기 500. STEP 075: Refuel·Repair 버튼 줄("Repair $450"·Tank full·Fuel tank empty), 내구도 30 미만이면 빨간 "25 / 100 Worn", 창 높이 트럭 704·굴착기 602 | STEP 073·074·075 |
| FuelTankPanel · FuelTankFormat | Assets/_Game/UI/Vehicles | 연료 탱크 창(STEP 075, 개발자 결정: 연료 탱크를 눌러 구매): 장면의 연료 탱크 건물이 선택되면 열림 — 저장량(500.0 / 2,000.0 L)·가격($1.50 / L)·Buy 100 L ($150) 버튼(살 수 없으면 Tank full·Not enough money로 회색) | STEP 075 |
| CrusherPanel · CrusherFormat | Assets/_Game/UI/Logistics | 쇄석기 창(STEP 076, 개발자 결정: 3단계 우선순위 + 작은 목록 창): 장면의 쇄석기가 선택되면 열림 — 투입구 "Hopper 0.00 / 20.00 t", "Auto requests: On/Off" 버튼, "Transport requests (2)"/"No transport requests", 요청 줄 3개("Raw ore 10.00 t · Ore Storage to Crusher" — 글꼴에 화살표가 없어 to)·우선순위 버튼(Normal/High/Low 순환)·Cancel. 명령은 TransportRequests로만 | STEP 076 |
| StateMachine<TState> | Assets/_Game/AI | 범용 상태 머신(STEP 063 — 광부, STEP 080 차량에서 다시 씀, 순수 C#): 언제나 상태 하나(Current·Previous), Allow(from, to…)로 허용 목록(자기 자신으로는 금지), TryChange(목록에 있을 때만, 아니면 그대로), Force(목록 무시 — 긴급 정지·해고·불러오기용), 바뀔 때마다 Changed(from, to, forced) 한 번, 알리는 도중(IsChanging)의 전환 요청은 거절 | STEP 063 |
| NavMap | Assets/_Game/AI | 걸을 수 있는 지도(STEP 061, 개발자 결정: **게임 시작 때 계산**, 구운 파일 없음): NavMeshSurface를 Start에서 BuildNavMesh(실행 순서 -500 — 캐릭터보다 먼저, 건물 볼륨이 등록된 뒤), 걸린 시간 BuildMilliseconds, IsReady, Current. TrySnap(1 m 안의 걸을 수 있는 점), HasFullPath(끝까지 이어진 길) | STEP 061 |
| CharacterMover | Assets/_Game/AI | 캐릭터 이동(STEP 061, NavMeshAgent 필요): MoveTo(목적지) — 지도 없음 NoNavMesh·지도 밖 TargetOffMap·길 없음 Unreachable은 움직이지 않고 거절(경고 로그), 이미 가까우면 바로 도착. 도착 판정 0.3 m, 가는 중 길이 막히면 한 번 다시 찾고 안 되면 Blocked, 3초(게임 시간) 동안 0.1 m도 못 가면 Stuck. Arrived·Failed 이벤트, Stop, 속도 기본 2.5 m/s(배속·일시 정지는 Time.timeScale로 따라감). STEP 071: SetSpeed(장비 카드 속도). STEP 072: SetOnMap(타고 내릴 때 길찾기 끄고 켜기), Stop은 속도도 0(미끄러지지 않음) | STEP 061·071·072 |
| MoveState · MoveFailure (열거형) | Assets/_Game/AI | 이동 상태 Idle·Moving·Arrived·Failed / 실패 이유 None·NoNavMesh·TargetOffMap·Unreachable·Blocked·Stuck | STEP 061 |
| WorldScale | Assets/_Game/Core | 월드 크기 기준 상수: 1 unit = 1 m, 지면 y = 0, 건설 격자 셀 2 m, 광부 키 1.75 m(1.60~1.90), 덤프트럭 2.6×3×7 m, 굴착기 3×3.2×5 m, 도로 폭 2셀, 광부 걷는 속도 2.5 m/s(STEP 061 MinerWalkSpeed). CellsToMeters, IsOnGrid(격자 정렬 검사). 값 설명은 ART_GUIDE 3절 | STEP 030·061 |
| EntityStateChangedEvent | Assets/_Game/Core | 개체 상태 변경 알림: EntityId·Change(`모듈.항목`)·OldValue·NewValue | STEP 028 |
| MoneyChangedEvent / InventoryChangedEvent | Assets/_Game/Economy | 자금 변경 알림(이전·이후·Delta·거래 ID·사유) / 재고 변경 알림(저장소 ID·자원 키(ResourceUnits.Key)·기본 단위 이전·이후·Delta·거래 ID). 발행은 Wallet(040)·Inventory(042)만 | STEP 028 |
| SaveFileData / SaveSectionData | Assets/_Game/Save | 저장 파일 전체(formatVersion·gameVersion·savedAtUtc·구역 목록) / 시스템별 구역(key·version·json) | STEP 027 |
| SaveGameSerializer | Assets/_Game/Save | 저장 텍스트 만들기(키 형식·중복·버전 검사, 키 순 정렬) / 읽기(빈 값·깨진 JSON·새 게임 파일·중복 구역 거부) / 복원(전체 검사 후 적용, 없는 구역은 새 게임 초기화, 모르는 구역은 무시 + 알림). 파일 쓰기는 STEP 108 | STEP 027 |
| IdValidator | Assets/_Game/Core | ID 목록의 중복·잘못된 ID 검사(불러오기용) | STEP 024 |
| EntityState (추상) | Assets/_Game/Core | 런타임 상태 공통 틀: Id(GameId, 유효해야 함) + DefinitionId(출처 카드 키, 비면 안 됨) | STEP 026 |
| EntityRegistry&lt;TState&gt; | Assets/_Game/Core | 한 종류의 현재 개체 목록: TryAdd(null·종류 불일치·중복·삭제 번호 재등록 거부), Remove, TryGet, Contains, ID 순 반복, Added/Removed 알림 | STEP 026 |
| DefinitionCatalog | Assets/_Game/Data/Definitions | 카드 키 → 설정 카드 조회(타입 확인), 빈 항목·키 중복 거부 | STEP 026 |
| GameDefinition (추상) | Assets/_Game/Data/Definitions | 설정 카드 공통 틀: DefinitionId(`종류.이름`, 저장 키), DisplayName, Validate() → 오류 목록, Inspector 수정 시 경고(OnValidate) | STEP 025 |
| DefinitionChecks / IntRange | Assets/_Game/Data/Definitions | 값 검사 도구(양수·0 이상·범위·최소≤최대·금액(039)·자원량(041)) / 최소~최대 정수 범위 | STEP 025 |
| OreVeinDefinition | Assets/_Game/Data/Definitions | 매장량 1~100,000 t·금 품위 0.001~1,000 g/t·경도 1~10·난이도 1~10·최대 작업 인원 1~20, 범위 밖이면 Validate가 이유 보고, TotalReserveKilograms·GoldGrade·TotalGoldMilligrams(전체 금, 내림) | STEP 025·045 |
| WorkerTypeDefinition | Assets/_Game/Data/Definitions | 광부 유형(STEP 054, 개발자 결정 — 추천안 표): 근력·지구력·숙련도·기술력 생성 범위(0~100), 채용 비용($), 장단점 한 줄(Summary, 80자 이내, 채용 화면용). **하루 급여 범위는 없앰** — 급여는 능력치로 계산(WorkerRulesDefinition). 카드 5종: Rookie(worker.rookie, 싸다)·Strong(worker.strong, 채굴·급여 대비 효율)·Enduring(worker.enduring, 지구력)·Veteran(worker.veteran, 최고 효율·최고 비용)·Technician(worker.technician, 장비) . STEP 055: 후보 등장 가중치(CandidateWeight 0~100 — 신입 35·근력 20·지구력 20·장비 15·베테랑 10, 개발자 결정) | STEP 025·054·055 |
| EquipmentDefinition + EquipmentCategory | Assets/_Game/Data/Definitions | 장비 설정 카드(STEP 068 상세, 개발자 결정): 종류(굴착기·덤프트럭, 모르는 값 거부), 구매 가격($, 0 불가), 하루 유지비($ — 하루 한 번), 작업 속도(t/h — 굴착기 0 초과, 트럭 0), 적재량(t — 트럭 0 초과), 이동 속도(m/s, 0~30), 가동 시간당 연료(L — 가동할 때만), 최대 내구도(1~10,000)·다 닳는 가동 시간(1~10,000시간), 필요 기술력(0~100)과 기술력 0일 때 효율(10~100%)·100일 때 효율(100~200%). kg·mL 값(WorkKilogramsPerHour·CapacityKilograms·FuelPerHourMilliliters). 카드 2장: Equipment_ExcavatorBasic(equipment.excavator_basic — $4,000·2 t/h·12 L/h·$40/일·TEC 40·이동 1.5 m/s), Equipment_DumpTruckBasic(equipment.dump_truck_basic — $3,000·10 t·8 L/h·$30/일·TEC 30·이동 5 m/s), 둘 다 내구도 100·100시간·효율 50~120% (MVP 임시값). STEP 069: 연료통(L — 굴착기 240·트럭 160, 약 20시간 가동, FuelTankMilliliters). STEP 070: 최대 보유 대수(MaxOwned 1~50 — 굴착기 2·트럭 4) | STEP 025·068·069·070 |
| BuildingDefinition + BuildingCategory | Assets/_Game/Data/Definitions | 종류(금 창고·광석 저장소·쇄석기·금 가공·경비 초소·연료 탱크(042)), 건설비·점유 칸·운영비·저장 용량·최대 업그레이드. STEP 042: StoredResources(금 창고 = 금, 광석 저장소 = 원광석·가공 광석 각각, 연료 탱크 = 연료 — 용량은 자원마다 따로) | STEP 025 (상세 090) |
| EconomyDefinition | Assets/_Game/Data/Definitions | 시작 자금·최대 자금·금 g당 가격·금 회수율(0~1) | STEP 025 (상세 039·086) |
| MiningDefinition | Assets/_Game/Data/Definitions | 기본 채굴 설정(STEP 049, 개발자 결정): 광부 1명·경도 1 기준 시간당 채굴량(t, 0.5 t → 500 kg), 가장 무른 암석 효율 %(100)·가장 단단한 암석 효율 %(40), 단단한 쪽 ≤ 무른 쪽 검사. 카드 Configs/Mining/Mining_Default(mining.default). STEP 065: 근력 경감 % (_strengthReliefPercent 50, 0~100 검사) | STEP 049·065 |
| WorkerRulesDefinition | Assets/_Game/Data/Definitions | 광부 능력치 규칙(STEP 053, 개발자 결정): 채굴 효율 범위(능력치 0 → 50%, 100 → 150%, 최고값이 상한, 설정 한계 300%), 채굴 가중치(근력 50·지구력 0·숙련 30·기술 20 %, 합 100이어야 함), 하루 급여($50 + 평균 능력치 × $1). STEP 056: 채용 시장(후보 수 4(1~10), 갱신 주기 1일(1~30)). STEP 057: 고용 상한 8명(1~100). 카드 Configs/Workers/WorkerRules_Default(worker.rules). STEP 066: 피로 — 휴식 80%·복귀 20%·지구력 50 작업 240분·휴식 60분·50%부터 감소·100%에서 −30% (검사: 복귀 < 휴식, 시간 1분~7일). STEP 067: 성장 — 1t당 XP 100·숙련도 1점당 1,000 XP·최대 +20·베테랑 숙련도 70 이상·신입 50 미만·신입 경험치 200% | STEP 053·056·057·066·067 |
| WorkerNamesDefinition | Assets/_Game/Data/Definitions | 채용 후보 이름 목록(STEP 055, 개발자 결정: 영어 이름): 이름(11자 이내)·성(12자 이내) 목록 → "이름 성"(24자 이내), 글자·-·' 만, 중복·빈 목록 검사, CombinationCount. 카드 Configs/Workers/WorkerNames_English(worker.names_english, 30 × 30 = 900가지) | STEP 055 |
| DefinitionAudit | Assets/_Game/Editor | 메뉴 Tools > Gold Mine Frontier > Validate All Definitions: 전체 카드 값 검사 + 고유 키 중복 검사 | STEP 025 |
| ProjectSetupTests (테스트) | Assets/_Game/Tests/EditMode | 패키지명·IL2CPP/ARM64·SDK 36/25·가로 전용·빌드 장면·Input System 전용 설정 감시 | STEP 019 |
| PlayModeSmokeTests (테스트) | Assets/_Game/Tests/PlayMode | 프레임 진행, 메인 장면 로드·카메라·조명 존재 확인 | STEP 019 |
| ArchitectureTests (테스트) | Assets/_Game/Tests/EditMode | 모듈 asmdef 존재·이름, 참조 표(4.2) 준수, UI 전용 어셈블리 사용 금지, 네임스페이스 규칙, UnityEngine 타입과 이름 충돌 금지 | STEP 022·024 |
| SystemInitializerTests / GameBootstrapTests / IdSystemTests (테스트) | Tests/EditMode, Tests/PlayMode | 초기화 순서·실패·중복, 장면 시작·유지, ID 발급·저장·복원·중복 | STEP 023·024 |
| DefinitionTests (테스트) | Tests/EditMode | 설정 카드 기본값 유효, 잘못된 값·키 보고, 키 중복 검출, 프로젝트 전체 카드 유효, STEP 068: 장비 이동 속도·굴착기 작업 속도 검사, 굴착기는 작업 속도가 있어야 유효 | STEP 025·068 |
| EquipmentModelTests / VehicleSystemTests (테스트, STEP 068) | Tests/EditMode, Tests/PlayMode | 카드 값(굴착기 $4,000·2,000 kg/h·적재 0·12,000 mL/h·$40·TEC 40, 트럭 $3,000·작업 0·10,000 kg·8,000 mL/h·$30·TEC 30), **기술력 효율**(굴착기 0/20/40/70/100 = 50/75/100/110/120%, 필요 기술력에서 정확히 100%, 기술력이 늘면 절대 느려지지 않음 — 필요 0·1·99·100 포함, 범위 밖 0), 잘못된 카드 값 거부(무료·음수 유지비·닳는 시간 0·효율 범위·이동 속도·모르는 종류), 모델 목록 검사(빈 칸·같은 키·잘못된 카드·카드 없음, 같은 카드 두 번은 한 번) / 장면: GameBootstrap 자식·시작 순서·모델 2종 | STEP 068 |
| EquipmentFleetTests (테스트, STEP 069) | Tests/EditMode | 새 장비 연료통 가득(굴착기 240 L·트럭 160 L + 적재 10 t 빈 칸)·재고 저장소로 만들어짐·주차·내구도 100, **같은 굴착기 두 대가 연료·내구도·상태·위치·운전원·업그레이드를 따로 가짐**(완료 기준), 작업 상태 허용 목록·거절은 아무것도 안 바꾸고 알림 없음, 잘못된 요청(모르는 모델·위치·ID·내구도 0·업그레이드 범위·광부 아닌 운전원) 거부·연료통 안 남김, 저장 왕복(같은 순서·알림 없음·이동/작업 → 주차·연료 없음/고장 그대로·규칙 유지), 손상 데이터 12종·모르는 버전 거부 + PlayMode VehicleSystemTests에 Fleet 확인 | STEP 069 |
| EquipmentPurchaseTests / ShopPanelTests (테스트, STEP 070) | Tests/EditMode, Tests/PlayMode | 구매 → 돈 차감·첫 빈 칸에 주차·연료 가득·알림, 거절(한도 2·4·돈 부족·주차 칸 없음)은 돈·장비 그대로, 등록 실패 → 환불·오류 로그, 같은 요청 반복·처리 중 재요청, **무작위 300번 구매 후 쓴 돈 = 보유 장비 가격 합**(완료 기준) / 장면: Shop 버튼·처음엔 닫힘·카드 = 카드 값·Buy → 보유 1/2·결과 문구·돈 부족 → Need·한도 → Limit reached·X 닫기 | STEP 070 |
| ExcavatorMiningTests / ExcavatorFormatTests / EquipmentWorkTests (테스트, STEP 071) | Tests/EditMode, Tests/PlayMode | **굴착기 = 카드 속도 × 단단함·작업 중일 때만·표준 광부 4명과 같음**, 광부 3명 + 굴착기 500분 — 광부 몫·굴착기 몫이 각각 정확하고 **광맥에서 나간 광석 = 저장소 광석**, 거절(없음·트럭·같은 광맥 2대·한 대 두 광맥·고장)은 그대로, 고갈·고장이면 해제, 저장소 가득 → 기다림(광석 손실 없음), 저장 v2 왕복·v1 읽기·손상 거부·모르는 장비 해제 + MinerGrowthTests에 굴착기 광석은 광부 기록 아님 / 글자 / 장면: 광맥 창 Send 회색 → 구매 → 주차장에 나타남(1.5 m/s) → Send → 이동 중 생산 없음 → 굴착기 자리 도착·작업 → Digging·광석 생산(완료 기준) → Recall → 주차 칸에 주차 | STEP 071 |
| EquipmentOperatorsTests / EquipmentWorkTests (테스트, STEP 072) | Tests/EditMode, Tests/PlayMode | 운전원 없으면·걸어가는 중이면 생산 0, **기술 0 → 50%·40 → 100%·100 → 120% — 기술력이 생산량을 바꿈(완료 기준)**, 교체하면 전 운전원 내림, 거절(광맥 작업·미지급·쉬는 중·두 자리)은 그대로, 피곤하면 안에서 쉬고 다시 운전(쉬는 동안 생산 0), 굴착기 광석 = 운전원 기록·1t당 50 XP·급여 그대로, X·해고·급여일 미지급이면 내림, 저장·불러오기 후 자리 유지·맞지 않는 자리 해제 + 글자 / 장면: Needs operator → Pick → 운전원 모드 창(TEC) → 걸어가서 탐 → 함께 이동·채굴·기록 → Recall → 주차 칸에서 내림, 가는 중 X → 그 자리에 멈추고 내림 | STEP 072 |
| EquipmentInfoTests / EquipmentSelectionTests (테스트, STEP 073) | Tests/EditMode, Tests/PlayMode | 장비 창 글자, 트럭 짐 = 장비 저장소, **위쪽 바 합계에서 트럭 짐칸·연료통 제외(210 → 200 t)**, 두 Prefab 표준 크기·선택 가능·길찾기 제외·트럭이 더 빨리 돎 / 장면: 트럭 2대 구매 → 화면에서 누르면 **누른 그 트럭이 선택(완료 기준)** → 장비 창(Dump truck·Parked·None·연료 가득·0.00 / 10.00 t) → 다른 트럭으로 바뀜, 광맥 창과 서로 바뀜, X로 닫힘, 굴착기도 선택·보낸 광맥 표시 | STEP 073 |
| TruckRouteTests / TruckRouteDriveTests (테스트, STEP 074) | Tests/EditMode, Tests/PlayMode | 경로 진행 순서·끝·지점마다 2번 다시 시도, 구간 이탈 거리(6 m), 시험 주행은 트럭만·경로 필요·고장이면 불가·시작/중지/완료/실패, 글자 / 장면: 트럭 창에서 운전원 고름(광맥 없이) → Test Drive → 운전원이 걸어가 탐 → **지점 4개를 차례로 지나(완료 기준)** → 주차 칸·운전원 하차, Stop하면 바로 귀환, 지도 밖 지점은 다시 시도 후 포기·귀환·"Test drive failed", 도로 3조각 | STEP 074 |
| EquipmentServiceTests / EquipmentServiceSceneTests (테스트, STEP 075) | Tests/EditMode, Tests/PlayMode | 가동 중 연료(트럭 8 L/h·굴착기 12 L/h)·마모(시간당 1점), 굴착기 이동·운전원 없음은 가동 아님, 연료 0 → 정지(음수 없음), 주차 칸 자동 보충(분당 4 L)·그 밖은 Refuel, 연료 탱크 비면 그대로, 내구도 0 고장·확률 0이면 무고장·확실 고장·400시간 약 5%, 수리비(절반 $300·최소 $1·굴착기 $800)·돈 부족이면 그대로, 연료 구매·자리 없음·돈 부족, 글자 / 장면: 시험 주행 중 연료 없음 → 그 자리 정지·주행 끝·하차 → 창의 Refuel → Worn 표시 → Broken → Repair $450, 연료 탱크를 눌러 창 → Buy 100 L | STEP 075 |
| TransportRequestsTests / CrusherPanelSceneTests (테스트, STEP 076) | Tests/EditMode, Tests/PlayMode | 요청 만들기·거부(저장소·같은 곳·담을 수 없음·수량·우선순위·50개), 처리 순서(우선순위 → 먼저 만든 것, 우선순위 변경 후 재정렬), 취소, 자동 생성(광석·공간·한 대 분량·최대 3개·취소 후 다시·Auto 끄기, 게임 분 이벤트, Dispose), 저장(순서·우선순위·Auto·잘못된 값 거부·없어진 저장소 버림), 예전 저장 파일에 빈 투입구 한 번 추가, 쇄석기 창 글자 / 장면: 물류 시스템 위치·순서, 투입구 20 t·상단 바 200 t 유지, 광석 30 t → 요청 2개(재고 그대로), 쇄석기 창 목록·High로 위로·Cancel·Auto 끄기/켜기 | STEP 076 |
| RuntimeDataTests (테스트) | Tests/EditMode | 상태 변경이 원본 카드(값·수정 표시)에 영향 없음, 카드 클래스 읽기 전용, 상태 독립성, Registry 규칙·알림·순서, Catalog 조회·거부 | STEP 026 |
| EventSystemTests (테스트) | Tests/EditMode | 이벤트 전달·순서·종류 분리, 해제, 중복 등록 거부, 전달 중 등록·해제, 실패 처리기 격리, 무한 반복 중단, 해제 누락 보고, 이벤트 값, readonly struct, 로그 양식. (PlayMode GameBootstrapTests: 게임 전체 EventBus가 장면 전환 후에도 유지) | STEP 028 |
| GameClockTests / GameTimeTests (테스트) | Tests/EditMode, Tests/PlayMode | 시작 날짜·시각·표시 형식, 현실 1초 = 2분·분마다 이벤트 1개, 24·30·60FPS 모두 같은 게임 시간, 하루 = 현실 12분(분 이벤트 1440개·날 이벤트 1개), 자정 날 바뀜 1번만, 긴 프레임 제한, 잘못된 시간 무시, SetTime 건너뛰기(분 이벤트 없음), 멈춤·속도 변경·잘못된 값 거부, 시간당 값 합계 / 장면: GameBootstrap 자식·가장 먼저 시작·1초 2분, 현실 시간으로 진행·게임 이벤트 버스에 분 알림, 장면 재로드에도 같은 시계 | STEP 037 |
| GameSpeedTests (테스트, EditMode·PlayMode) | Tests/EditMode, Tests/PlayMode | 기본 보통 속도, 3배 = 1초 6분, 정지 중 분 이벤트 0·배속 기억·정지 중 배속 골라도 정지 유지, 변경마다 이벤트 1개, 잘못된 배속 거부, **같은 게임 시간이면 1·2·3배·20/30/60FPS·중간 정지에서도 생산량이 정확히 같음**(가상 생산 37.3 t/h, 12시간·하루) / 장면: 배속 목록 1·2·3, 목록 밖 거부·순환, 정지 시 timeScale 0·재개 시 고른 배속, 실제 1.2초 정지 중 게임 시간·움직임 0, 3배속 실제 진행, 정지 중에도 카메라 이동·확대 동작 | STEP 038 |
| GameClockSaveTests (테스트) | Tests/EditMode | 저장 왕복(시각·분 조각·배속·정지, 분 이벤트 없음·변경 이벤트 1번, 분 조각 이어서 진행), 새 게임으로 되돌리기, 손상 데이터 거부(음수·분 조각 범위·배속 0/11·빈 값·새 버전) + PlayMode GameSpeedTests에 "불러온 정지·배속이 Unity 시간에 반영" 추가 | STEP 037 보완 |
| MoneyTests (테스트) | Tests/EditMode | 한계(1조 미만·넘침 안전), 더하기 한계·넘침·음수 거부, 빼기 음수 불가, 곱하기 한계, 수량×단가 내림·decimal 정확(1.15 g × $100 = $115), 나눠 팔아도 한 번에 판 것보다 많지 않음, 표시 형식·부호, 독일어 기기에서도 "$10,000", 줄임 표시 내림, 기본 경제 설정 시작 자금 $10,000·검사 통과, 설정 카드 금액 한계 검사 | STEP 039 |
| WalletTests / EconomySystemTests (테스트) | Tests/EditMode, Tests/PlayMode | 시작 자금, 입금·출금과 변경 후 알림(받는 쪽이 새 잔액을 봄), 구매 가능 여부, 잔액 부족 시 그대로·알림 없음·같은 번호 재시도, 같은 거래 한 번만, 잘못된 금액·사유·번호 거부, 최대 금액·넘침, 99달러 100번 정확, 오래된 번호 잊어도 거절·기억 4,096개 제한, 잘못된 설정 거부, 저장 왕복(사용한 번호 유지)·손상 데이터 거부 / 장면: 시작 담당 자식·순서·설정 카드·$10,000, 새 거래 번호·게임 버스 알림, 잔액 부족, 같은 번호 한 번만 | STEP 040 |
| InventoryTests / InventorySystemTests (테스트) | Tests/EditMode, Tests/PlayMode | 시작 저장소·자원별 용량·처음 연료 500 L, 넣기·빼기와 변경 후 알림, 남은 공간 초과 시 전부 거절·딱 맞게 채우기 허용, 원광석이 가득 차도 가공 광석은 들어감, 재고보다 많이 빼기 거절·음수 없음, 같은 거래 한 번만·실패 후 재시도, 잘못된 요청(수량·사유·번호·저장소·자원) 거절·아무것도 안 바뀜, 전체 합계, 잘못된 설정 거부, 저장 왕복(저장소 ID·처리 번호 유지)·손상 데이터 거부(용량 초과·음수·중복 ID·모르는 자원 등), TransactionLog 잊기, 건물 카드 → 담는 자원·용량 / 장면: 시작 담당 자식·순서, 금 창고 5,000 g·광석 저장소 200 t·연료 탱크 2,000 L(500 L), 게임 버스 알림, 넘치기·모자라기 거절 | STEP 042 |
| TestMineSceneTests (테스트) | Tests/PlayMode | TestMine 장면: 시작 담당 준비, 지면(크기·높이·Collider), 경계 4면 60 m, 광맥 2·건물 5(이름·Collider·경계 안·지면 위), 서로 겹침 없음, 조명 그림자·카메라, 머티리얼 누락 없음, 건물 2 m 격자 정렬, 금 창고 = 카드 2×2셀, 크기 비교 물체 = WorldScale | STEP 029·030 |
| QuarterViewMathTests / QuarterViewCameraTests (테스트) | Tests/EditMode, Tests/PlayMode | 아래로 50°·대각선 45° 회전, 위치·화면 중앙, 4:3·16:9·20:9·21:9에서 광산 8개 모서리가 화면 안이면서 화면의 90~96% 사용, 넓은 화면일수록 거리 같거나 짧음 / 실제 장면: 원근·각도·처음엔 전체 보기, 경계·광맥·건물 모두 화면 안, 화면 비율 바꾸면 다시 맞춤 | STEP 031 |
| CameraZoomTests (테스트) | Tests/PlayMode | 처음엔 전체 보기·한계 15 m, 휠은 부드럽게 목표 도착, 핀치는 즉시, 최소·최대 거리 넘지 않음, 휠·핀치 모두 짚은 땅 지점 유지(10 cm 이내), 확대 시 미끄러짐 멈춤, 확대 후에도 끌기 1:1·경계 유지, 화면 비율 바뀌어도 확대 정도 유지 | STEP 034 |
| CameraRotateTests (테스트) | Tests/PlayMode | 화면 가운데 중심 회전(각도만 바뀌고 바라보는 점·내려다보는 각 유지), 360° 한 바퀴·반대 방향, 전체 보기 상태에서 8개 각도 모두 광산 네 모서리 화면 안·전체 보기 유지, 확대 상태 거리 유지, 회전 프레임엔 이동 없음·미끄러짐 멈춤, 회전 후 끌기 1:1, 휠 확대 중 회전해도 목표 도착, 전체 보기에서 화면 비율 바뀌어도 전체 보기 유지 | STEP 035 |
| SelectionMathTests / SelectionTests (테스트) | Tests/EditMode, Tests/PlayMode | 허용 범위 계산(화면 픽셀 → 실제 거리, 거리에 비례, 잘못된 입력 0), Selectable 레이어 8번 / 장면 설정(시설·광맥·광부·장비 종류, 충돌체 레이어, 땅·경계·테스트 공간 제외), 건물 탭 → 시설 선택·같은 물체 다시 탭은 변경 아님, 멀리서도 광부 탭 → 광부, 작은 물체 옆 탭도 선택, 빈 곳 탭 해제·멀면 선택 없음, 입력 차단 시 무시, 카메라 명령은 선택 안 바꿈, 회전·확대 후에도 정확, 테두리가 물체를 둘러싸고 해제 시 숨김, 멀리서 굵게, 없어진 물체 해제 | STEP 036 |
| CameraPanTests (테스트) | Tests/PlayMode | 끌면 잡은 땅 지점이 손가락 밑에 그대로(5 cm 이내), 끄는 방향 반대로 시야 이동, 아무리 끌어도 광산 밖으로 못 나감, 놓으면 미끄러지다 4초 안에 멈춤, 멈춰 있다 놓으면 안 미끄러짐, 화면 누르기·입력 차단 시 멈춤, 확대·탭·회전 명령은 이동에 영향 없음 (+ QuarterViewMathTests 3: 지면 지점, 경계 제한, 감속) | STEP 033 |
| GestureRecognizerTests / GameInputTests (테스트) | Tests/EditMode, Tests/PlayMode | 탭·길게 누름, 이동 거리 1:1, 마우스 = 한 손가락, 확대만·축소·회전만(서로 안 섞임), 두 손가락 뒤 남은 손가락 무시, 이동 중 두 번째 손가락, UI에서 시작한 제스처 무시·UI에 손가락 닿으면 중단, 입력 차단 후 다시 동작, 손가락 바뀜 무시, 휠 배율·UI 위 휠 무시, 오른쪽 끌기 회전 / 실제 장면: 시작·순서·터치 읽기 켜짐, 차단 이유별 켜고 끄기, EventSystem·Input System UI 모듈·UI 판정 등록, 버튼 영역 판정 | STEP 032 |
| WorldScaleTests (테스트) | Tests/EditMode | 기본 단위·셀 크기·도로 폭 고정, 크기 기준 상호 일관성(트럭이 차로에 들어감 등), 격자 정렬 판정, 모든 건물 카드가 광산 안에 들어감, 광부 걷는 속도 2.5 m/s(061) | STEP 030·061 |
| SaveFormatTests (테스트) | Tests/EditMode | 저장→읽기→복원 왕복(값·ID 연결·ID 이어서 발급), 양식 버전 기록, 빈/깨진/새 게임 파일 거부, 키 규칙, 구역 버전(새 버전 거부·옛 버전 변환), 없는/모르는 구역, 하나라도 틀리면 아무것도 안 바뀜 | STEP 027 |
| ResourceType (열거형) | Assets/_Game/Core | 자원 종류(STEP 041): RawOre=1(원광석)·CrushedOre=2(가공 광석)·Gold=3(금)·Fuel=4(연료). 저장 파일에 숫자로 기록 — 번호 변경·재사용 금지 | STEP 041 |
| ResourceUnits | Assets/_Game/Core | 자원 단위 규칙(STEP 041, 개발자 결정: 미터법 표시): 내부는 정수 long 기본 단위(광석 kg·금 mg·연료 mL), 화면은 1000배 단위(t·g·L), Key("ore"·"crushed_ore"·"gold"·"fuel" — 이벤트·저장용), MaxAmount 10^15, TryAdd·TrySubtract(한계·음수면 실패), TryFromDisplayNearest(설정 카드 값 → 가장 가까운 기본 단위), TryFromDisplayDown(계산 값 → 내림), Format("12.35 t"·"1,234.56 g"·"12.3 L", 항상 내림, 기기 언어 무관) | STEP 041 |
| OreGrade | Assets/_Game/Core | 광석 품위(STEP 041): g/t를 mg/t 정수로 정확히 저장(0.001 g/t 단위, 최대 1,000,000 g/t). TryFromGramsPerTonne(설정 값, 반올림), TryFromContent(광석 kg·금 mg → 품위, 내림 — 섞어도 금 총량은 함유량으로 보존), TryGoldIn(광석 kg × 품위 = 금 mg, 내림), ToString "4.5 g/t" | STEP 041 |
| ResourceUnitsTests (테스트) | Tests/EditMode | 종류 번호·키 고정, 미터법 단위, 한계·넘침 안전, 더하기·빼기 음수 불가, 설정 값 반올림(1.1 t = 1,100 kg 정확)·계산 값 내림, 표시 형식(내림·영어 숫자), 품위 저장·표시, 광석 1 kg × 4 g/t = 금 4 mg·4.5 mg은 4 mg(내림), 함유량에서 품위(섞기 7.333 g/t), 설정 카드 기본 단위 값(시험 광맥 A 800 t·4 g/t = 금 3,200 g) | STEP 041 |
| InventoryTransferTests (테스트) | Tests/EditMode | 옮기면 양쪽이 함께 바뀌고 총량 그대로·알림 2개(같은 거래 번호, 양쪽 바뀐 뒤), 이동 가능 수량(요청·재고·남은 공간 중 최소, 불가능하면 0)·그만큼 옮기면 딱 맞음, 공간·재고 부족 시 전부 거절·기록 안 됨·재시도, 같은 거래 한 번만(다른 용도로도 재사용 불가), 잘못된 이전(같은 저장소·모르는 저장소·안 담는 자원·수량·사유·번호) 거절, **무작위 2,000번 이동 후에도 총량 그대로·모든 저장소 0~용량**, 저장 후 불러와도 이미 한 이동 반복 안 됨 + PlayMode: 장면에서 연료 탱크 → 장비 탱크 이동(총량 보존·게임 버스 알림) | STEP 043 |
| HudFormatTests / HudTests (테스트) | Tests/EditMode, Tests/PlayMode | 글자 형식(자금·시각·금·광석 양/용량 내림·배속), 안전 영역 → 앵커(카메라 구멍·화면 밖 잘라냄·빈 화면) / 장면: 오버레이 캔버스·안전 영역 적용·모든 부품 연결·배속 글자, 처음 값(,000·Day 1·Gold 0.00 g·Ore 0.00 / 200 t), 돈·재고·시간 변화 따라감, **거래 실패·재고 초과·중복 거래는 화면 값 안 바뀜**, 일시 정지·2배 버튼(배속 고르면 재개·켜진 버튼 색·정지/재개 후 배속 유지), 버튼 위 터치는 UI(지도 조작 안 됨)·지도 가운데는 UI 아님 | STEP 044 |
| OreVeinDefinitionTests (테스트) | Tests/EditMode | 특성이 다른 광맥 2개 만들기·값 유지, 범위 끝값 허용, 범위 밖·NaN·무한대 값 보고, 잘못된 값은 0, 시험 광맥 A·B 유효하고 성격이 다름(A 크고 쉬움·B 작지만 금이 많고 단단함), 프로젝트의 모든 광맥 카드 유효·ID 중복 없음 | STEP 045 |
| OreVeinsTests (테스트) | Tests/EditMode | 새 게임 광맥마다 고유 ID·가득 찬 매장량, 캐면 그 광맥만 바뀌고 알림은 변경 후, 남은 양보다 많이 캐면 남은 만큼만 → 고갈(목록에 남음·더 못 캠·음수 없음), 멈춤이면 거절·재개 후 가능, 작업자 최대 인원·한 광부 한 광맥·고갈 광맥은 새 인원 거절, 잘못된 요청은 그대로, 잘못된 카드·ID 거절, 저장 왕복(알림 없음·ID·순서 유지), 손상 데이터 10종 거부, 새 게임 초기화, **고정 난수 3,000번 요청 후에도 남은 + 캔 = 처음·인원 한도·중복 배정 없음** | STEP 046 |
| MiningSystemTests (테스트) | Tests/PlayMode | 장면 GameBootstrap 아래 Mining(InitOrder Domains), 시험 광맥 A 800 t·B 500 t 상태와 서로 다른 OreVein ID, 새 ID는 게임 ID 발급기에서(재사용 없음), 변경 알림이 게임 버스로, 멈춘 광맥은 그대로 | STEP 046 |
| OreVeinPrefabTests (테스트) | Tests/EditMode | 광맥 Prefab: SelectableObject(OreVein)·OreVeinView, 바위 충돌체가 Selectable 레이어(충돌체는 바위 하나뿐), 작업 위치 3개 이상·땅 위, 광석 내려놓는 위치, 표시는 처음에 숨김 | STEP 047 |
| OreVeinPlacementTests (테스트) | Tests/PlayMode | 장면 광맥 2개가 자리 이름으로 각자 상태 ID에 연결(선택 물체 ID·카드 일치), 작업 위치 수 = 최대 인원(A 3·B 2), 모든 위치가 땅 위·바위 밖·다른 충돌체와 안 겹침·서로 1.5 m 이상, 선택한 광맥만 표시(다른 광맥 선택 시 이전 표시 꺼짐, 해제 시 꺼짐) | STEP 047 |
| VeinInfoFormatTests (테스트) | Tests/EditMode | 정보 창 글자: 미터법·내림, 품위·단계·인원, 상태(고갈 우선)·버튼 글자 | STEP 048 |
| VeinInfoPanelTests (테스트) | Tests/PlayMode | 오른쪽 위·위쪽 바 아래·폭 1/3 미만·처음엔 닫힘·버튼 크기, 광맥 A·B 선택 시 실제 값 표시·선택 변경 반영·해제 시 닫힘, 열려 있을 때 값 변화 반영(다른 광맥 변화는 무시), Stop/Resume 버튼(그 광맥만), 고갈 표시·버튼 비활성, X 버튼·건물 선택 시 닫힘 | STEP 048 |
| HireFormatTests / HirePanelTests (테스트) | Tests/EditMode, Tests/PlayMode | 글자·남은 시간·머리글자·막대·유형 색 / 장면: Hire 버튼 왼쪽 아래·크기·처음엔 닫힘, 카드 4장 한 줄, 열면 지도 터치 막힘, X 닫기, **카드 = 실제 후보 값**(이름·유형·능력치·막대·효율·급여·장단점·비용·색), **채용 버튼 연속 2번 → 한 번만 지급·그 카드만 빈칸·다른 카드 제자리**·인원·결과 문구, 돈 부족 → Need·회색·돈이 생기면 다시 가능, 8명 → Roster full, 열려 있을 때 새 목록 반영 | STEP 058 |
| WorkerDismissalTests / CrewFormatTests / CrewPanelTests (테스트) | Tests/EditMode, Tests/PlayMode | 해고: 명부에서 제거·알림 한 번·**돈 그대로**·급여 합 감소, **광맥에서 일하던 광부는 광맥에서 빠지고 다른 광부는 그대로·그 자리 바로 재사용**, 해고 후 저장(광맥·명부)에 흔적 없음, 연속 클릭에도 한 번, 해고 안 해고 Busy, 풀리지 않는 연결이면 광부 그대로(LinksRemain), 8명 → 해고하면 자리 생김·새 광부는 새 ID, 잘못된 설정 거부 / 글자 / 장면: Crew 버튼 Hire 오른쪽·같은 줄·크기, 열면 두 버튼 숨김·지도 터치 막힘, 빈 명부 안내·Fire 못 누름, **목록·상세 = 실제 광부 값**(작업 중 광맥 이름, 피로도·경험치 변화 반영), 목록이 상세 칸을 침범하지 않음, **Fire → 확인 창 → Cancel이면 그대로, 확인 Fire 두 번 → 한 번만 해고·돈 그대로·광맥 해제**·다음 광부 선택, 화면을 닫거나 광부가 이미 없으면 확인 창 닫힘, STEP 067: MinedText 형식, 상세 Mined 0.00 t → 12.34 t, Fire 버튼과 겹치지 않음 | STEP 059·067 |
| StateMachineTests (테스트, STEP 063) | Tests/EditMode | 시작 상태, 허용 전환만·알림 한 번·순서, 거절하면 그대로·알림 없음, 자기 자신 전환 금지, 한쪽 방향만, Force(목록 무시·같은 상태 거절), 알리는 도중의 전환·강제 전환 거절 | STEP 063 |
| MinerActivitiesTests (테스트, STEP 063) | Tests/EditMode | 새 광부 대기, 이동 → 채굴 → 작업 종료 → 5분 뒤 대기·휴식 한 바퀴, 규칙 밖 전환 거절(채굴 중 운전·휴식 등), **6 × 6 모든 전환 = 규칙표, 6명에게 무작위 요청 3,000번 — 알림이 언제나 직전 상태에서 시작(동시에 두 상태 없음)·모든 광부가 정확히 한 상태로 집계**, 알리는 도중 요청 Busy, 밀린 급여 광부는 채굴·운전 거부·이동·휴식은 가능, 급여일에 Unpaid가 된 광부만 즉시 멈춤(실제 Payroll로도), Stop·해고·불러오면 모두 대기, STEP 066: 채굴 ⇄ 휴식 허용·운전 중 휴식 불가 | STEP 063·066 |
| MinerJobsTests (테스트, STEP 064) | Tests/EditMode | 가장 앞의 빈 자리부터·광맥 최대 인원까지, 광부 하나에 일 하나·해제하면 다음 광부가 그 자리, 거절은 아무것도 안 바꿈(없는 광부·광맥, 꽉 참, 고갈, Unpaid, 일하는 중), 급여일 Unpaid → 일자리 잃음·해고 등으로 광맥에서 빠지면 자리 풀림, 불러온 뒤 광맥 명단으로 다시 만듦, **무작위 배정·해제에도 규칙 유지**, 생산은 채굴 중인 광부만 셈, 고갈되면 그 광맥 광부만 해제·다른 광맥은 그대로 | STEP 064·065 |
| MinerWorkTests (테스트, STEP 064) | Tests/PlayMode | 실제 장면: 배정한 광부가 작업 위치로 걸어가 **도착한 뒤에만 채굴·생산**, 3명은 서로 다른 작업 위치·4번째는 거절, 해제 → 작업 종료 → 자기 자리로 걸어 복귀, 걷는 중 해제·재배정, 광맥 창 Assign → 고르기 창 → 고르기 → 줄 표시 → X로 해제, STEP 065: 실제 장면 생산량 = 두 광부 각자 비율 합(능력치·근력), 광맥 창 줄마다 t/h, 고갈되면 마무리 후 걸어서 복귀, STEP 066: 지친 광부가 느려지고 그 자리에서 쉬다가 일자리 유지한 채 다시 채굴 | STEP 064·065·066 |
| MinerPowerTests (테스트, STEP 065) | Tests/EditMode | 카드 근력 경감 50%·범위 검사, 경도 10에서 근력 0/50/100 = 40/55/70%, 근력이 늘면 절대 줄지 않음·무른 암석보다 좋아지지 않음·**단단한 암석에서 근력 차이가 훨씬 큼**, 보통 광부(Standard)는 예전과 같음, 상한 150%·잘못된 광부 0, 생산 = 광부마다 비율 합(1시간 916 kg, 중간에 빠져도 자투리 없이 정확), **능력치가 좋은 광부가 더 많이 캠**(완료 기준) | STEP 065 |
| MinerFatigueTests (테스트, STEP 066) | Tests/EditMode | 카드 값(80/20%, 지구력 0/50/100 = 120/240/480분, 휴식 60분, 50%까지 감소 없음·100%에서 −30%·피로가 늘면 절대 빨라지지 않음), 20% → 80% 240분 뒤 그 자리 휴식·일자리 유지·60분 뒤 다시 채굴, 지구력별 작업 시간, **하루 동안 일·휴식 반복(첫 휴식 320분, 7번 이상 전환, 한 시간 안에 되돌아가지 않음)**(완료 기준), 대기 중 회복·걷기는 그대로·0 아래 없음, 밀린 급여면 다시 채굴 안 함, 일자리 없이 회복하면 대기, 피로 변경은 명부로(1점마다 알림)·바깥 변경을 따름 | STEP 066 |
| MinerGrowthTests (테스트, STEP 067) | Tests/EditMode | 카드 값(1t당 100 XP·1,000 XP마다 +1·최대 +20·70/50·2배)과 SkillFor 상한(+20·100), 광석을 비율대로 나누고 합이 정확(무작위 500번, 광맥 이벤트로도), 쉬는 광부는 못 받음, 1t당 100 XP·**채굴 중인 베테랑 옆에서만 신입 2배**·1 XP 미만도 모아서 정확, 1,000 XP에 +1·최대 +20·100 넘지 않음·**급여 그대로**·다른 능력치 그대로, 저장 v2 왕복(채용 숙련도·기록)·v1 읽기·손상 거부 | STEP 067 |
| MinerIntegrationTests (테스트, STEP 067) | Tests/EditMode | PHASE 08 통합: 실제 광맥·재고·생산·명부·일·피로·성장·급여·지갑·해고를 게임 1분씩 3일 넘게 돌림 — 작업 취소·다른 광맥 고갈·해고·돈 부족 포함. **광맥에서 나간 광석 = 저장소 재고 = 광부 기록 합**, XP·숙련도가 규칙대로, 모두 쉬고 다시 채굴, 급여 600 → 400 → 부족(밀린 400), 급여 못 받은 광부는 생산 0 | STEP 067 |
| MinerPrefabTests (테스트, STEP 062) | Tests/EditMode | 광부 Prefab: Worker 선택 대상(ID 없음)·MinerView·몸통·CharacterMover, NavMeshAgent 속도 2.5·높이 1.75·반지름 0.35, 충돌체 하나(Selectable 레이어), 키 1.75 m·발이 바닥; 유형 색 5종 서로 다름·채용 화면과 같음 | STEP 062 |
| MinerSpawnTests (테스트, STEP 062) | Tests/PlayMode | 새 게임은 광부 없음·TestWalker 없음·등장 자리는 광석 저장소 남쪽, 채용하면 바로 하나(ID·이름·유형 색·지도 위·저장소 옆), 다시 맞춰도 하나, 8명은 1.2 m 넘게 떨어짐, 탭으로 광부 선택·이름표(이름·머리 위), 해고하면 즉시 사라짐·이름표 숨김·선택 해제, 새 게임·불러오기 후 명부에 맞춤, 장면 다시 불러도 광부 복원 | STEP 062 |
| NavigationTests (테스트, STEP 061) | Tests/PlayMode | 시작 때 지도 만들어짐·테스트 공간·빈 땅은 걸을 수 있고 건물·광맥 안·광산 밖은 아님, (STEP 062부터 채용한 광부로 시험) 광석 저장소를 돌아서 감(건물 칸에 들어가지 않음·직선보다 긴 거리·도착 한 번), 속도 1배 2.0~2.7 m/s·3배 6~8 m/s·일시 정지 0, 건물 안·지도 밖·벽 너머 목적지 거절·안 움직임, Stop 후 그대로, 가는 길을 벽으로 막으면 Blocked/Stuck으로 포기 | STEP 061 |
| PayrollTests (테스트, STEP 060) | Tests/EditMode | 자정에 광부마다 하루치 한 번·사유·알림, **같은 날·옛날 이벤트는 지급 안 함**·새 게임은 지난 날 지급 안 함, 10일 = 급여 10번(날마다 한 번, 순서대로), 광부 없으면 0, **돈 부족 → 앞 광부만 지급·나머지 밀린 급여(Unpaid), 다음 날 쌓임, 돈이 생기면 밀린 급여 먼저·모두 해소**, 밀린 급여만 갚고 오늘 몫은 다시 밀림, 해고하면 밀린 급여 사라짐, 저장 왕복(불러와도 같은 날 다시 지급 안 함), 손상 데이터 거부, **40일 무작위 채용·해고 반복 → 쓴 돈 = 채용비 합 + 자정마다 고용된 광부 급여 합(정확히 일치)**, 유형별 4인 구성 하루 비용·채용비·채굴 효율당 비용 비교(신입 가장 쌈·베테랑 가장 비쌈·근력형 효율당 가장 쌈). CrewFormatTests·CrewPanelTests에 급여 글자·Next pay·Owed·Unpaid 표시·지급 알림 추가 | STEP 060 |
| MiningCalculatorTests (테스트) | Tests/EditMode | 규칙 카드(0.5 t·100% → 40%)·잘못된 카드 보고, 경도별 효율 10단계, 시간당 양(광맥 A 3명 1,300 kg·B 2명 667 kg·하루 31.21 t), 같은 조건 = 같은 양(1,000번·무작위 1,000개 = 공식), 분 단위 합 = 전체(배속과 무관), 잘못된 값 0·최대값 넘침 없음, 광맥 남은 양·인원 한도·고갈·멈춤 반영(광맥 그대로) | STEP 049 |
| OreBatchTests / InventoryOreTests (테스트) | Tests/EditMode | 묶음 만들기·잘못된 값 거절, 나누면 무게·금 합 그대로·마지막은 금 전부, 섞으면 합·품위·출처(같은 광맥만 유지) / 광석 더미 넣기·꺼내기(비율대로 금), 금만 있는 광석 거절·광석 아닌 자원 거절, 이동·빼기에 금이 함께 움직임, 저장 v2 왕복·v1 불러오기(금 0)·손상 금 거부, **무작위 2,000번 넣기·꺼내기·이동 후에도 금 총량 그대로** + OreVeinsTests: 캔 묶음의 금 합 = 광맥 처음 금(나눠 캐도 정확) | STEP 050 |
| MiningProductionTests / MiningProductionSceneTests (테스트) | Tests/EditMode, Tests/PlayMode | 1분마다 광맥 감소 = 저장소 증가(금·품위 포함, 광맥 A 3명 1시간 1,300 kg), 분 단위 합 = 전체 계산(인원이 바뀌어도), 광부 없음·멈춤·고갈이면 생산 없음, 고갈까지 캐면 매장량 전부가 저장소에·음수 없음, 저장소 가득 → 그만큼만 캐고 대기·비우면 재개(버려지는 광석 없음), 같은 분·이전 분 한 번만·시간 건너뛰기, 배속 1x·2x·3x 결과 같음(게임 시계로), 재고 새 게임 뒤 새 저장소로, **무작위 20,000분(인원·멈춤·운반·중복 분) 동안 광석·금 총량 정확**, 잘못된 설정 거부 / 장면: 광석 저장소 연결, 광부 없으면 그대로, 배속별 실제 시계로 광맥 → 저장소, 일시 정지 중 생산 없음 | STEP 051 |
| WorkerRosterTests / WorkerSystemTests (테스트) | Tests/EditMode, Tests/PlayMode | 새 게임 빈 명부, 광부마다 고유 ID·이름·유형·능력치 4개·급여·경험치 0·피로도 0, 한 광부를 바꿔도 다른 광부는 그대로·알림은 변경 후, 피로도 0~100에서 멈춤(넘침 없음), 경험치는 늘기만·상한, 잘못된 요청(이름 7종·카드·능력치·급여·모르는 광부·다른 종류 ID) 거절·아무것도 안 바뀜, 제거하면 사라지고 번호 재사용 없음, 저장 왕복(한글 이름 포함·알림 없음·같은 순서), 손상 데이터 12종·모르는 버전 거부 / 장면: GameBootstrap 자식·시작 순서·빈 명부·유형 카드, 게임 ID·게임 버스 알림, STEP 067: 저장 버전 2(지금 버전)·3 거부 | STEP 052·067 |
| WorkerAbilityTests (테스트) | Tests/EditMode | 규칙 카드 = 개발자 결정, 가중치별 효율(모두 0 = 50%·50 = 100%·100 = 150%, 근력만·숙련만·기술만, 지구력 무관, 내림), **무작위 20,000명 모두 50~150%·같은 능력치 = 같은 결과·근력/숙련이 오르면 효율이 줄지 않음·급여 $50~150**, 상한(보너스도 150%를 넘지 않음), **범위 밖 능력치 5종은 효율 0·급여 없음**, 규칙 없음, 급여(평균 35 → $85, 내림), 잘못된 카드 보고 + PlayMode WorkerSystemTests에 규칙 카드 확인 | STEP 053 |
| WorkerTypeTests (테스트) | Tests/EditMode | 유형 카드 5종 유효·키 서로 다름·신입 키 유지, 유형별 능력치 범위·채용비 = 결정값, 효율·급여 범위 = 053 규칙 계산값, **유형마다 가장 잘하는 것**(신입 채용비·급여 최저, 근력형 근력·급여 대비 효율 최고, 지구력형 지구력, 베테랑 효율·채용비 최고, 장비 전문가 기술력), 만들 수 있는 모든 후보 능력치 유효 + PlayMode WorkerSystemTests에 5종 확인 | STEP 054 |
| GameRandomTests / CandidateGeneratorTests (테스트) | Tests/EditMode | 난수: 시드 1 기준값 3개 고정(모든 기기 동일)·같은 시드 = 같은 숫자·상태 이어 쓰기·범위 양끝 포함·10만 번 고른 분포·가중치 비율·0 가중치 안 나옴·잘못된 입력 거부 / 후보: 카드 = 결정값(가중치 35·20·20·15·10, 이름 900가지), **같은 시드 = 같은 후보 200명**, 시드 55 첫 후보 3명 고정값, 5,000명 모두 유효·유형 범위 안·급여 = 규칙·채용비 = 유형·이름 목록, 유형별 최저·최고 능력치 모두 나옴, **2만 명 유형 비율 = 결정값**, 가중치 0 유형은 안 나옴, 잘못된 설정·이름 카드·ID 거부 + PlayMode WorkerSystemTests에 생성기·Candidate ID·후보 확인 | STEP 055 |
| RecruitmentMarketTests (테스트) | Tests/EditMode | 채용 시장: 카드 = 결정값(4명·1일), 새 게임 꽉 찬 유효 목록·ID·이름 다름, **같은 시드 = 같은 목록**, 새 날 목록 전체 교체·어제 후보 사라짐, 갱신 3일·시간 건너뛰기, **채용된 자리는 다음 목록까지 빈칸**·두 번 제거 불가, **목록 안·고용 광부와 이름 안 겹침(400명 이상)**, 저장 왕복·다음 목록 동일, 새 게임 초기화, 손상 데이터 12종 거부·변화 없음, 잘못된 설정 거부 + PlayMode WorkerSystemTests에 장면 시장 4명·게임 버스 날 시작으로 갱신 | STEP 056 |
| WorkerHiringTests (테스트) | Tests/EditMode | 채용 거래: 카드 = 8명, **채용비 한 번 지급·후보 값 그대로 광부 등록·후보 제거·알림 한 번**, **연속 10번 클릭해도 한 번만**, 채용 중 다시 채용 → Busy, 돈 부족·딱 맞는 돈, **8명이면 거절·한 명 나가면 다시 가능**, 어제·모르는 후보 거절, 4명 채용 후 잔액 = 시작 − 채용비 합·급여 합 일치, 잘못된 설정 거부 + PlayMode WorkerSystemTests에 게임 지갑으로 채용 | STEP 057 |

> 네임스페이스 `GoldMineFrontier.<모듈>`, 테스트는 `GoldMineFrontier.Tests.EditMode/PlayMode`(STEP 022 확정). 테스트 asmdef는 모든 게임 모듈을 참조한다.

## 4. 시스템 의존 관계 (STEP 021 확정)

> "A → B"는 **A의 코드가 B를 직접 사용할 수 있다**는 뜻이다. 화살표 반대 방향은 금지(순환 참조 방지).
> STEP 022에서 모듈마다 Assembly Definition을 만들어 **허용되지 않은 참조는 컴파일 오류가 나도록** 강제한다.

### 4.1 계층 (아래층만 참조 가능)
```
L5  UI · 카메라/선택 표시                    ← 모든 아래층을 읽고 명령만 보냄. 누구도 UI를 참조하지 않음
L4  Save · Online(MVP 이후) · 경영 통계        ← 서비스 계층. 게임 규칙을 바꾸지 않음
L3c Construction                              ← 시설을 만들고 각 시스템에 등록(조정자)
L3b Workers · Logistics · Raid                ← 다른 도메인을 사용하는 도메인
L3a Mining · Vehicles · Processing · Combat   ← 독립 도메인(서로 참조하지 않음)
L2  Economy (자금 Wallet · 재고 Inventory · 자원 이전 Transfer)  ← 자금·자원의 유일한 장부
L1  Data(ScriptableObject 설정) · AI(이동·상태 머신 공용 도구) · Input(입력 추상화, STEP 032)
L0  Core (부트스트랩 · 게임 시간 · 이벤트 · 고유 ID · 진단 로그 · 저장 인터페이스)
```
`Editor`, `Tests`는 모든 모듈을 참조할 수 있지만, 게임 코드는 Editor·Tests를 참조하지 않는다.

### 4.2 모듈별 책임과 허용 참조
| 모듈 | 책임 | 직접 참조 허용 | 절대 참조 금지 |
|---|---|---|---|
| **Core** | 게임 시작 순서, 30FPS 설정, 게임 시간·배속(STEP 037~038), 이벤트 발행·구독(028), 고유 ID(024), 진단 로그, `ISaveable` 같은 공용 인터페이스 | (없음) | 모든 게임 모듈 |
| **Data** | 바뀌지 않는 설정값(광맥·광부 유형·장비·건물·경제 수치) ScriptableObject와 값 검사 | Core | 런타임 상태 보관 금지 |
| **AI** | NavMesh 이동, 목적지 도착 판정, 범용 상태 머신 틀(구체적 행동 규칙은 각 도메인이 가짐) | Core (+ Unity.AI.Navigation 패키지) | 모든 도메인 |
| **Input** | 마우스·터치를 공통 명령(이동·확대·회전·탭)으로 변환, 제스처 충돌 방지, 입력 잠시 끄기(STEP 032) | Core (+ Unity.InputSystem — 장치 읽기) | 모든 도메인·UnityEngine.UI(화면 버튼 판정은 UI가 함수로 넘겨줌) |
| **Economy** | 자금 증감·구매 가능 판단·거래 ID·중복 거래 방지(040), 저장소별 재고·용량·음수 방지(042), 저장소 간 자원 이전과 총량 보존(043) | Core, Data | 모든 도메인·UI |
| **Mining** | 광맥 상태(잔여 매장량·작업 인원 예약), 채굴량 계산, 광석 배치·품위 보존(050). 채굴 결과는 Economy 저장소에 넣음 | Core, Data, Economy | Workers(광부는 **ID 숫자로만** 기록) |
| **Vehicles** | 장비·트럭 상태(연료·내구도·운전원 ID·적재), 경로 이동, 고장·수리 | Core, Data, AI, Economy | Workers, Logistics |
| **Processing** | 쇄석기·금 가공, 금 생산량 = 처리량 × 품위 × 회수율(084), 투입·산출은 Economy 저장소로 | Core, Data, Economy | Logistics, Mining |
| **Combat** | 체력·공격·피해·제압 계산, 진영 구분 | Core, Data, AI | Raid, Workers |
| **Workers** | 채용 후보·고용·해고·급여·경험치·피로도, 광부 상태 머신, 광맥/장비 작업 배정 | Core, Data, AI, Economy, Mining, Vehicles | Logistics, Raid |
| **Logistics** | 운송 요청, 적재·하역 위치 예약, 트럭 자동 운송 순서, 실제 광석 이동은 Economy.Transfer로 | Core, Data, Economy, Vehicles | Processing, Mining 내부 |
| **Raid** | 습격 발생, 도둑 AI 목표, 금 탈취·회수·손실 확정(탈취·회수도 Economy.Transfer 거래) | Core, Data, AI, Economy, Combat | Workers |
| **Construction** | 그리드·미리보기·설치 검사·건설 비용·철거, 설치된 시설을 Mining/Processing/Logistics/Economy에 등록 | Core, Data, Economy, Mining, Processing, Logistics, Vehicles | UI |
| **Save** | 저장 파일 버전·JSON·안전한 파일 교체. 각 시스템이 구현한 `ISaveable`만 다룸 | Core | 도메인을 직접 참조하지 않음 |
| **경영 통계** (STEP 088) | 이벤트를 구독해 일일 생산·매출·병목 집계(읽기 전용). 위치는 STEP 088에서 확정 | Core ~ L3 모든 도메인(읽기) | 게임 상태 변경 금지 |
| **Online** (MVP 이후) | 인증·주간 랭킹 제출. 연결 실패해도 오프라인 게임은 계속됨 | Core, Economy, 통계(읽기) | 도메인이 Online을 참조하는 것 |
| **UI** | HUD·팝업·정보 창, 카메라·선택 표시. 상태는 읽기/이벤트로 받고, 변경은 각 시스템 명령 함수 호출로만 | 모든 아래층 (+ UnityEngine.UI, Unity.TextMeshPro — UI만 사용 가능, Unity.InputSystem — Input·UI만 사용 가능) | 게임 로직이 UI를 참조하는 것 |

### 4.3 생산 흐름 (광석이 금이 되기까지)
```
[광맥 Mining] --채굴--> (채굴장 저장소) ==Transfer==> (트럭 적재 Vehicles) ==Transfer==> (쇄석기 투입 저장소)
     ↑ 광부 배정 Workers            ↑ 운송 요청·순서 Logistics                   ↓ Processing
                                                                     (금 창고 저장소) --판매--> Wallet 자금 증가
                                                                          ↕ 탈취·회수 Raid (Transfer)
```
- `( )` 저장소는 전부 **Economy의 재고**이고, `==Transfer==>`는 한 번의 거래(출발 차감 + 도착 추가 + 거래 ID)다. 중간에 실패하면 원상 복구한다.
- 광석 배치에는 무게·금 함유량·출처 광맥이 따라다녀 품위가 보존된다(OreBatch는 Economy에 정의 — Mining이 Economy를 참조해 만들고, Economy가 보관. STEP 050: 저장소 안에서는 한 더미로 섞이고 금 함유량은 그대로).

### 4.4 연결 규칙
1. **아래로만 직접 참조, 위로는 이벤트.** 아래층이 위층에 알려야 할 때(예: 자금 변경 → HUD)는 Core 이벤트를 발행하고 위층이 구독한다.
2. **같은 층끼리는 표의 허용 목록만.** 그 밖의 연결은 이벤트나 Core 인터페이스로.
3. **다른 시스템의 개체는 고유 ID로 가리킨다**(광부 ID, 광맥 ID, 저장소 ID 등, STEP 024). 객체를 직접 들고 있지 않으므로 저장·복원과 삭제가 안전하다.
4. **자금은 Economy.Wallet, 자원은 Economy.Inventory/Transfer에서만** 바뀐다. 다른 모듈이 숫자를 직접 더하거나 빼지 않는다(규칙 32·33). 금액은 1달러 단위 정수이고 계산·표시는 Core `Money`만 쓴다(STEP 039).
5. **설정과 상태 분리**: Data의 ScriptableObject는 읽기 전용. 플레이 중 바뀌는 값은 각 도메인의 런타임 데이터에 둔다(STEP 025~026).
6. **시간은 Core 게임 시간만 사용**한다(STEP 037 GameTimeSystem). 생산·피로·비용은 `GameMinutePassedEvent` 한 번 = 게임 1분으로 계산하고(시간당 값 × `GameClock.HoursPerMinuteEvent`), 일급·일일 처리는 `GameDayStartedEvent`로 한다. 걷기·운전 같은 움직임만 `GameTimeSystem.Current.SimulationDeltaTime`을 쓴다. `Time.deltaTime`·`Time.timeScale`로 경영 계산을 하지 않는다. 그래야 일시 정지·배속에서도 같은 게임 시간이면 결과가 같다(STEP 038에서 자동 검사로 확인). **카메라·입력·UI는 실제 시간(`Time.unscaledDeltaTime`)을 쓴다** — 일시 정지 때 Unity Time.timeScale이 0이 되므로 일반 시간을 쓰면 멈춘다.
7. **게임 로직은 UnityEngine.UI·카메라·입력 코드를 쓰지 않는다.** 계산 로직은 가능한 한 MonoBehaviour 밖의 순수 C# 클래스로 만들어 EditMode 테스트가 가능하게 한다.
8. **이벤트는 등록한 쪽이 반드시 해제**한다(OnEnable/OnDisable 짝, STEP 028).
9. Online 기능이 꺼지거나 실패해도 L0~L3는 영향을 받지 않는다.

### 4.5 MVP 범위 확인
MVP(STEP 110)까지 쓰는 모듈: Core, Data, AI, Input, Economy, Mining, Vehicles, Processing, Combat, Workers, Logistics, Raid, Construction, Save, 통계, UI. **Online은 STEP 134 이후**에만 만든다.

### 4.6 런타임 데이터 규칙 (STEP 026)
- **설정(Definition)**: Data의 ScriptableObject. 읽기 전용(공개 필드·공개 setter 없음 — 자동 검사). 플레이 중 절대 바꾸지 않는다.
- **상태(State)**: 각 도메인 모듈의 순수 C# 클래스, `EntityState` 상속 = `Id`(GameId) + `DefinitionId`(출처 카드 키) + 바뀌는 값. 생성 시 필요한 값만 카드에서 한 번 복사한다(예: 남은 매장량 = 카드의 총 매장량).
- **목록(Registry)**: 종류별 `EntityRegistry<TState>`를 해당 도메인이 소유. 다른 모듈은 ID만 들고 `TryGet`으로 조회(삭제되면 false).
- **생성 순서**: `Ids.Next(종류)` → 카드로 State 생성 → `TryAdd`(실패 시 아무것도 바뀌지 않음) → `Added` 알림.
- **제거 순서**: 소유 도메인이 작업 배정·예약 해제 → `Remove(id)` → `Removed` 알림 → 다른 시스템은 해당 ID 참조 정리. 제거된 번호는 다시 쓰지 않는다(재등록 거부).
- **작업 배정 정보**: 배정하는 쪽 도메인의 State에 ID로 기록(예: 광부 State의 `AssignedVeinId`, 광맥 State의 작업자 ID 목록 — STEP 064). 객체 참조 금지.
- **저장/복원**: State는 `DefinitionId`로 카드를, `GameId`로 다른 개체를 다시 찾는다(`DefinitionCatalog`, STEP 027·107~109).
- 도메인별 실제 State는 각 단계에서 만든다: 자금 Wallet(040), 저장소·재고(042), 광맥(046), 광부(052), 장비(069), 건물(090), 전투 개체(098).

### 4.7 저장 데이터 규격 (STEP 027)
**파일 모양** (JSON 텍스트 하나)
```
SaveFileData { formatVersion: 1, gameVersion: "0.1.0", savedAtUtc: "2026-…Z",
  sections: [ { key: "core.ids", version: 1, json: "{…}" },
              { key: "economy.wallet", version: 1, json: "{…}" }, … ] }   ← key 순 정렬
```
- **formatVersion**: 바깥 틀(SaveFileData) 자체의 버전. 틀이 바뀔 때만 올린다. 이 게임보다 큰 번호의 파일은 거부("새 버전 게임에서 만든 파일").
- **구역(section)**: 시스템 하나 = 구역 하나. 구역마다 자기 `version`이 있어서 시스템별로 따로 양식을 바꿀 수 있다.
- **구역 버전 규칙**: 저장된 버전 > 시스템 버전 → 거부. 저장된 버전 < 시스템 버전 → 시스템이 옛 양식을 새 양식으로 변환(마이그레이션)해서 받는다. 변환할 수 없으면 TryValidateJson에서 거부.
- **복원은 전부 아니면 전무**: 1단계에서 모든 구역을 검사만 하고, 하나라도 틀리면 아무 시스템도 바꾸지 않는다. 2단계에서 key 순으로 적용.
- **구역이 없을 때**(업데이트로 새 시스템 추가) → 그 시스템만 `ResetToNewGame()` + 알림. **모르는 구역**(삭제된 시스템) → 무시 + 알림.
- **개체 연결**: 다른 개체는 `GameId`, 설정 카드는 `DefinitionId`로 저장한다. 객체 참조·장면 경로·Unity instanceID는 저장하지 않는다. 불러온 뒤 `core.ids`가 마지막 번호를 기억하므로 새 ID가 기존 ID와 겹치지 않는다.
- **SaveKey는 한 번 정하면 바꾸지 않는다**(형식 `모듈.이름`, 소문자·숫자·`_`).
- 파일 쓰기·임시 파일 교체·자동 저장·백업은 STEP 107~109에서 만든다(규칙 42).

**저장 대상 목록** (✓ = 구현됨)
| SaveKey | 내용 | 단계 |
|---|---|---|
| `core.ids` ✓ | 종류별 마지막 발급 ID | 024·027 |
| `core.time` ✓ | 게임 시각(분)·분 조각·고른 배속·일시 정지(정상 속도 값은 설정이라 저장 안 함) | 037 보완(040 이후) |
| `economy.wallet` ✓ | 자금, 최근 처리한 거래 번호(4,096개)·잊은 번호 상한 | 040 |
| `economy.inventory` ✓ | 저장소별 재고(저장소 ID·이름·자원별 용량·수량), 최근 처리한 거래 번호. 광석 더미의 금(gold mg, v2 — 050) | 042·050 |
| `mining.veins` ✓ | 광맥별 자리 이름(047)·처음·남은 매장량·캔 양·멈춤·작업자 ID 목록(카드 키로 품위·경도·최대 인원을 다시 읽음). 작업 위치 예약은 064에서 추가 | 046(064에서 확장) |
| `workers.roster` ✓ | 고용 광부(ID·이름·유형 키·능력치·급여·경험치·피로도 — 052). 배정·상태는 063~067에서 추가 | 052~067 |
| `workers.recruitment` ✓ | 채용 후보 목록(ID·이름·유형 키·능력치·급여·채용비)·다음 갱신일·난수 상태 — 056 | 056 |
| `vehicles.fleet` | 장비·트럭(연료·내구도·운전원 ID·적재·위치) | 069~080 |
| `logistics.requests` | 운송 요청·예약 | 076 |
| `processing.plants` | 쇄석기·가공 시설 진행 상태 | 083~085 |
| `construction.buildings` | 설치된 건물(위치·회전·업그레이드) | 090~097 |
| `combat.guards` | 경비원 상태 | 100 |
| `raid.state` | 습격 일정·탈취된 금 | 104~106 |
| `stats.daily` | 일일 생산·매출 통계 | 088 |

### 4.8 이벤트와 진단 규칙 (STEP 028)
- **게임 전체에 EventBus는 하나**: `GameBootstrap.Instance.Events`. 시스템이 시작되기 전에 만들어지고 장면이 바뀌어도 유지된다.
- **이벤트는 데이터 주인 모듈이 정의하고 주인만 발행**한다: 자금 `MoneyChangedEvent`(Economy, Wallet만), 재고 `InventoryChangedEvent`(Economy, Inventory만), 개체 상태 `EntityStateChangedEvent`(Core, 각 도메인), 게임 시간 `GameMinutePassedEvent`·`GameDayStartedEvent`·`GameTimeChangedEvent`(Core, GameClock만 — STEP 037). 새 이벤트도 같은 방식으로 만든다.
- **변경이 확정된 뒤에 발행**한다(실패·되돌린 변경은 알리지 않음). 이벤트는 명령이 아니라 "일어난 일"이다.
- 이벤트에는 객체가 아니라 **GameId와 값**만 담는다. 받는 쪽이 필요하면 ID로 조회한다.
- **등록한 쪽이 반드시 해제**: IGameSystem은 Initialize에서 등록·Shutdown에서 해제, MonoBehaviour(UI 등)는 OnEnable 등록·OnDisable 해제. 람다는 필드에 저장해서 같은 것으로 해제한다.
- 게임 종료 시 남은 등록이 있으면 `[Events] ... still subscribed ...` 경고가 나온다 = 해제 누락 버그.
- 처리기 안에서 같은 이벤트를 다시 발행하지 않는다(16단 넘으면 `[Events] Publish stopped` 오류로 중단).
- 처리기에서 오류가 나도 게임은 멈추지 않고 `[Events] Handler ... failed` 오류가 기록된다.

### 4.9 입력 규칙 (STEP 032)
- **장치는 Input 모듈만 읽는다.** 카메라·선택·건설 등은 `GameInput.Current.Commands`(이번 프레임의 공통 명령)만 읽는다. Mouse·Touchscreen·구 Input Manager를 직접 쓰지 않는다.
- 명령: **Pan**(한 손가락·왼쪽 끌기, px) · **Zoom**(두 손가락 벌리기·휠, 배율 >1 = 가까이) · **Rotate**(두 손가락 비틀기·오른쪽 끌기, 도, + = 화면 반시계) · **Tap**(짧게 누르고 안 움직임 = 선택).
- **충돌 방지**: 한 번에 한 종류. 두 손가락은 확대/회전 중 먼저 기준(6% / 10°)을 넘은 것으로 고정. 두 손가락 뒤에는 모두 뗄 때까지 이동·탭 없음.
- **UI 우선**: 화면 버튼 위에서 시작한 제스처는 맵에 전달하지 않는다(UiPointerFilter). 새 장면에는 EventSystem + InputSystemUIInputModule + UiPointerFilter를 둔다.
- **입력 잠시 끄기**: 팝업 등은 `AddBlocker("이유")` / 닫을 때 같은 이유로 `RemoveBlocker`. 모든 이유가 풀려야 다시 켜진다. 눌려 있던 손가락은 뗄 때까지 무시.
- 입력은 게임 일시 정지 중에도 동작한다(실제 시간 기준).
- **카메라 이동(STEP 033)**: 끌면 손가락 밑의 땅이 손가락을 그대로 따라온다(확대 정도와 무관). 놓으면 잠깐 미끄러지다 멈추고, 화면을 누르면 즉시 멈춘다. 카메라가 바라보는 점은 광산 경계(60 × 60 m) 밖으로 나가지 않는다.
- **확대·축소(STEP 034)**: 휠·두 손가락 벌리기 = 가까이. 가장 가까이 15 m(광부가 화면 높이의 약 14%), 가장 멀리 = 광산 전체가 보이는 거리. 짚은 곳(커서·두 손가락 중앙)을 향해 확대된다. 휠은 부드럽게, 핀치는 손가락을 바로 따른다.
- **회전(STEP 035)**: PC는 오른쪽 버튼 끌기, 모바일은 두 손가락 비틀기. 화면 가운데 땅을 중심으로 자유 각도로 돈다(내려다보는 각은 고정). 어느 각도에서도 가장 멀리 = 광산 전체가 보이는 거리로 다시 계산된다.
- **선택(STEP 036)**: 탭(짧게 누르고 안 움직임) = 물체 선택, 빈 땅 탭 = 해제. 고를 수 있는 물체는 `SelectableObject`를 붙이고 충돌체를 **Selectable 레이어**에 둔다(새 건물·광부를 만드는 시스템도 동일). 선택 결과는 `SelectionController.Current`/`SelectionChanged`로 읽는다(UI 모듈 안). 화면 버튼 위 탭과 입력 차단 중 탭은 선택하지 않는다.

## 5. 장면 (Scenes)
| 장면 | 경로 | 빌드 포함 | 용도 |
|---|---|---|---|
| TestMine | Assets/_Game/Scenes/TestMine.unity | O (index 0) | 테스트 광산 맵(STEP 029, 이전 이름 SampleScene, GUID 유지). 아래 구성 참고 |

**TestMine 구성** (1 unit = 1 m, 크기 규격은 ART_GUIDE 3절 — STEP 030 확정)
```
GameBootstrap            ← 항상 맨 위. 시스템은 이 오브젝트의 자식으로 추가
├─ GameTime              ← 게임 시간(STEP 037, InitOrder 100 = 가장 먼저). 1일 차 06:00 시작, 현실 1초 = 게임 2분. 일시 정지·배속 1·2·3배(STEP 038)
├─ GameInput             ← 입력 시스템(STEP 032, InitOrder 300). 장면이 바뀌어도 유지
├─ Economy               ← 중앙 경제(STEP 040, InitOrder 1000). 설정 카드 Economy_Default, 지갑 시작 $10,000
├─ Inventory             ← 중앙 재고(STEP 042, InitOrder 1010). 시작 저장소: 금 창고(금 5,000 g)·광석 저장소(원광석·가공 광석 각 200 t)·연료 탱크(2,000 L, 처음 500 L). 장면의 건물 물체와 연결은 건설 단계(090+), 연료 탱크 건물 모형은 아직 없음
├─ Mining                ← 채굴(STEP 046, InitOrder 2000). 시작 광맥 자리: test_a(Vein_TestA)·test_b(Vein_TestB) → 광맥 상태와 OreVein ID. 장면의 광맥 물체(TestMine/OreVeins)가 같은 자리 이름으로 ID를 받음(047)
├─ Vehicles              ← 장비(STEP 068, InitOrder 2010). 장비 카드 2종(Equipment_ExcavatorBasic·Equipment_DumpTruckBasic) 시작 때 검사
├─ Workers               ← 광부(STEP 052, InitOrder 3000). 고용 광부 명부(새 게임은 비어 있음), 광부 유형 카드 5종(054)·규칙 카드(053)
└─ Logistics             ← 물류(STEP 076, InitOrder 3020). 운송 요청 목록·자동 요청(광석 저장소 → 쇄석기 투입구, 트럭 한 대 분량 10 t, 최대 3개)
Main Camera              ← QuarterViewCamera(STEP 031): 원근, 내려다보는 각 50°, 대각선 45°, 시야 35°, 시작 시 광산 전체(60×8×60 m)가 화면에 들어오도록 거리 자동 계산(20:9 기준 약 135 m), 화면 비율이 바뀌면 다시 계산. QuarterViewCameraController(STEP 033·034·035): 끌어서 이동·미끄러짐·경계 제한, 확대·축소 15 m~전체 보기, 회전(자유 각도). SelectionController(STEP 036): 탭 선택
EventSystem              ← EventSystem + InputSystemUIInputModule(새 입력 방식용 UI 모듈) + UiPointerFilter(화면 버튼 위 판정을 GameInput에 등록)
HUD                      ← 상단 HUD(STEP 044): Canvas(화면 위 오버레이, 순서 10) + CanvasScaler(기준 1920×1080, 높이 맞춤) + HudController → SafeArea(SafeAreaFitter) → TopBar(높이 110, 반투명 짙은 회색, 가로 배치): MoneyText(초록) · TimeText · (빈 칸) · GoldText(금색) · OreText · SpeedButtons(II · 1x · 2x · 3x, 각 96×90 — 약 9 mm). 글자는 TextMeshPro 자동 크기(22~40), 좁은 화면에서 줄어듦 STEP 048: SafeArea 아래 VeinPanel(오른쪽 위, 480 × 700, 위쪽 바 아래 16 간격 — Header(제목·X 80×80)·Status·항목 6줄·Stop/Resume 버튼 높이 96), HUD 루트에 VeinInfoPanel. STEP 058: SafeArea 아래 HireButton(왼쪽 아래, 220 × 110)·HirePanel(위쪽 바 아래 전체, 바깥 여백 24 — 제목·인원·다음 목록·X 100×100, Cards(카드 4장 가로, 간격 24 — 초상화 120·이름·유형·능력치 막대 4줄·Mining·급여·장단점·Hire 버튼 높이 96, 빈 카드 Hired), 결과 문구), HUD 루트에 HirePanel. STEP 059: SafeArea 아래 CrewButton(Hire 오른쪽, (260, 24), 220 × 110)·CrewPanel(HirePanel과 같은 틀, 배경 불투명도 0.97 — 제목 Crew·인원·Payroll·X, List(GridLayout 2열, 칸 548 × 165, 간격 16 — 줄 8개: 초상화 120·이름·유형·Mining), EmptyListText, Detail(오른쪽 절반 — 초상화·이름·유형·능력치 막대 4줄·Mining·급여 | XP·Fatigue·Job·빨간 Fire 360 × 96), 결과 문구, Confirm(패널 전체 어둡게 + 가운데 상자 1000 × 460 — 질문·빨간 Fire·회색 Cancel 각 340 × 110)), HUD 루트에 CrewPanel. STEP 060: CrewPanel 머리줄에 NextPayText(인원 0.18~0.38 · 다음 지급 0.38~0.58 · Payroll 0.58~), Detail에 OwedText(빨강, y −546), SafeArea 맨 위에 PayrollNotice(아래 가운데, 1100 × 84, 짙은 배경 — 처음엔 숨김), HUD 루트에 PayrollNotice. STEP 062: SafeArea 첫 자식(모든 창 뒤)에 MinerNameTag(320 × 56, 짙은 반투명 배경, 흰 글자 자동 크기 20~34, 아래 가운데 기준점 — 처음엔 숨김), HUD 루트에 MinerNameTag. STEP 063: CrewPanel 목록 줄마다 ActivityText(오른쪽 위 200 × 54, 이름 칸은 −380으로 줄임), Detail에 StatusText(JobText 줄 왼쪽 0~0.4, JobText는 0.4~1). STEP 064: VeinPanel 높이 892, ProducedRow 아래 SpotRow1~3(이름·상태·빨간 X 58), ButtonRow에 초록 AssignButton + StopButton, SafeArea에 MinerPicker(광맥 창 왼쪽 (−512, −126), 820 × 892 — 제목·Close·카드 2열 378 × 120 × 8·EmptyText·ResultText, 처음엔 숨김), HUD 루트에 MinerPickerPanel·VeinCrewView. STEP 065: SpotRow마다 이름과 상태 사이 RateText(104, 회색, 자동 크기 18~26), 상태 칸 118로 줄임. STEP 070: SafeArea 아래 ShopButton(Crew 오른쪽, (496, 24), 220 × 110)·ShopPanel(HirePanel과 같은 틀 — 제목 Equipment Shop·X, Cards(카드 2장 640 폭, 간격 60, 가운데 — 그림 120·이름·종류·성능·연료·유지비·필요 기술력·보유·Buy 버튼 높이 96), 결과 문구), HUD 루트에 ShopPanel. STEP 071: VeinPanel 높이 940, SpotRow3 아래 ExcavatorRow(Label 140 · StatusText · ActionButton 130, 높이 58), HUD 루트에 VeinExcavatorView. STEP 072: HardnessRow에 단단함·난이도 한 줄("Hard · Diff" 6 / 10 · 5 / 10, DifficultyRow는 숨김), ExcavatorRow 아래 OperatorRow(Label 140 · SeatText · ReleaseButton 58 · PickButton 130) — 높이 940 그대로, HUD 루트에 VeinOperatorView, MinerPicker에 운전원 모드. STEP 073: SafeArea의 VeinPanel 다음에 EquipmentPanel(VeinPanel과 같은 자리·모양, 480 × 500 — Header(제목·X)·StatusText·Type·Operator·Fuel·Load(굴착기는 Work)·Durability 줄, 처음엔 숨김), HUD 루트에 EquipmentInfoPanel. STEP 075: EquipmentPanel의 DurabilityRow 아래 ServiceRow(RefuelButton·RepairButton), HUD에 FuelTankPanel 컴포넌트와 FuelTankPanel 창(Header·StatusText·StockRow·PriceRow·BuyRow, 높이 410). STEP 074: EquipmentPanel의 OperatorRow에 ReleaseButton·PickButton, 맨 아래 DriveRow(DriveButton — Test Drive/Stop), 트럭이면 높이 610.
Navigation               ← 걸을 수 있는 지도(STEP 061): NavMeshSurface(Humanoid 에이전트 반지름 0.5·높이 2·계단 0.75, 모든 물체의 물리 Collider로 계산) + NavMap. 장면에 구운 지도 파일 없음 — 시작할 때 계산
Miners                   ← 광부(STEP 062): MinerSpawner — 고용된 광부마다 Miner Prefab 하나를 자식으로 만듦(새 게임은 비어 있음). SpawnPoint (-2, 0, -6) = 광석 저장소 남쪽·금 가공 북쪽 빈 땅, 4열 × 2줄 1.5 m 간격. (STEP 061의 TestWalker는 삭제) STEP 064: MinerWorkController(일자리에 따라 걷기·채굴, 대기 자리로 복귀)
TestMine/TruckRoute_Test ← 시험 경로(STEP 074): TruckRoute + Point1_ParkingExit (10, 15) · Point2_LoadAtVeinB (18.5, 18) · Point3_UnloadAtOreStorage (5, 1) · Point4_BackToParking (−1, 9), 도로는 M_Temp_Road
Equipment                ← 장비(STEP 071): EquipmentSpawner(보유 장비마다 Excavator·DumpTruck Prefab을 자식으로) + EquipmentWorkController(배정에 따라 광맥 ↔ 주차 칸 이동)
SelectionHighlight       ← 선택 표시(STEP 036): LineRenderer 하늘색 테두리, 선택 없으면 숨김
Environment
├─ Directional Light     ← 회전(50, 330, 0), 부드러운 그림자, 밝기 1.2
└─ Global Volume
TestMine                 ← 모두 Static(정적 배칭)
├─ Map
│  ├─ Ground             ← 100 x 100 m 지면(높이 y = 0), Collider 있음
│  ├─ Boundary           ← 광산 경계 60 x 60 m(중심 원점), 노란 벽 4개(높이 1 m)
│  └─ TestSpace          ← 테스트 공간 16 x 12 m, 중심 (18, 2) — 광부·트럭 시험 배치용
├─ OreVeins              ← 광맥 Prefab(Prefabs/Mining/OreVein, STEP 047) 사본. 자리 이름(test_a·test_b)으로 광맥 상태 ID와 연결. 작업 위치(초록 원, 카드 최대 인원만큼)·광석 내려놓는 위치(초록 네모, 광석 저장소 쪽)는 선택했을 때만 보임
│  ├─ Vein_TestA (-15, 18)  회색 암석 8 x 7 m
│  └─ Vein_TestB (12, 20)   금빛 암석 6 x 5 m (고품위)
├─ Buildings             ← 생산 흐름 순서로 북→남 배치, 각 Body(Cube) + Collider
│  ├─ OreStorage (-2, 1)       광석 저장소 4×3셀 = 8 x 6 x 3 m
│  ├─ Crusher (-15, -11)       쇄석기 3×3셀 = 6 x 6 x 5 m — STEP 076: 누르면 쇄석기 창(투입구·운송 요청 목록)
│  ├─ GoldProcessing (-2, -15) 금 가공 4×3셀 = 8 x 6 x 4 m
│  ├─ GoldVault (12, -18)      금 창고 2×2셀 = 4 x 4 x 4 m
│  ├─ GuardPost (24, -24)      경비 초소 2×2셀 = 4 x 4 x 4 m
│  └─ FuelTank (-10, 10)       연료 탱크 2×2셀 = 지름 4 x 높이 4 m(원기둥, M_Temp_FuelTank) — STEP 075, SelectableObject(Building "Fuel Tank"), 누르면 연료 탱크 창
└─ ScaleReference        ← 크기 비교용(테스트 공간 안): 광부 캡슐 1.75 m × 2, 덤프트럭 2.6×3×7 m, 굴착기 3×3.2×5 m
```
- **선택 가능(STEP 036)**: 건물 5개(Building)·광맥 2개(OreVein)·광부 캡슐 2개(Worker)·트럭·굴착기(Equipment)에 SelectableObject, 그 충돌체는 Selectable 레이어. 땅·경계·테스트 공간은 Default(선택 안 됨).
- **걸을 수 없는 곳(STEP 061)**: 건물 Body 5개·광맥 Rock 2개·크기 비교 트럭·굴착기에 NavMeshModifierVolume(Not Walkable, 크기 1 × 2 × 1 — 물체 크기 기준, 높이 2배로 지붕까지). 상자·구 Collider는 속이 비어 계산되어 안쪽 바닥과 지붕이 걸을 수 있는 섬이 되기 때문. 새 건물·장애물에도 같은 볼륨을 붙인다.
- 좌표는 (x, z). 북쪽 = +z. 광맥·건물·테스트 공간은 서로 겹치지 않고 모두 경계 안, 건물은 2 m 격자에 정렬(자동 검사: TestMineSceneTests).
