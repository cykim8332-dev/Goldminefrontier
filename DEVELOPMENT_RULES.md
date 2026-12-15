# DEVELOPMENT_RULES — 개발 규칙

> 출처: MASTER_PLAN_150.md PART B(절대 준수 개발 규칙 1~68), PART C(작업 형식), PART I(오류 대응). 코드 규격 세부(네임스페이스·이름 규칙)는 STEP 022에서 이 문서에 추가한다.

## 1. 작업 진행 규칙
1. 전체 150단계 중 한 번에 하나의 단계만 진행한다.
2. 복잡한 단계는 A, B, C 등 하위 단계로 나눈다.
3. 작업 시작 전 프로젝트의 실제 상태를 확인한다.
4. 이전 개발 기록과 현재 코드가 일치하는지 확인한다.
5. 선행 단계가 끝나지 않았으면 임의로 건너뛰지 않는다(건너뛰려면 승인 + ROADMAP 변경 기록).
6. 이번 단계와 무관한 기능을 추가하지 않는다.
7. 정상 작동하는 기존 코드를 임의로 변경하지 않는다.
8. 기존 기능과 중복되는 클래스나 시스템을 만들지 않는다.
9. 수정할 파일과 변경 이유를 먼저 설명한다.
10. 필요한 최소 범위만 변경한다.
11. 테스트 실패 상태에서 다음 단계로 넘어가지 않는다.
12. 개발자가 승인하기 전에는 다음 단계로 넘어가지 않는다.

## 2. 코드 작성 규칙
13. 설치된 Unity 버전(6000.3.29f1)과 호환되는 API만 사용한다.
14. 존재하지 않는 클래스·함수·패키지를 추측해 쓰지 않는다.
15. 패키지 설치 전 호환성과 의존성을 확인한다.
16. 유료 서비스·유료 패키지는 사전 승인을 받는다.
17. 클래스명과 파일명을 일치시킨다.
18. 중복 클래스와 네임스페이스 충돌을 막는다.
19. 기능별 책임을 명확히 나눈다.
20. 순환 참조를 막는다.
21. 하드코딩된 밸런스 수치를 최소화한다.
22. ScriptableObject는 변하지 않는 설정 데이터에 쓴다.
23. 플레이 중 변하는 데이터는 별도 런타임 데이터로 관리한다.
24. NullReferenceException 가능성을 검사한다.
25. 배열·리스트 범위를 검사한다.
26. 이벤트 등록과 해제를 안전하게 관리한다.
27. 불필요한 싱글톤·전역 상태를 남용하지 않는다.
28. 매 프레임 필요 없는 코드는 Update에서 분리한다.
29. 예외 처리로 오류를 숨기지 않는다.
30. 중요한 코드에는 이해하기 쉬운 주석을 단다.
- (프로젝트 결정) 입력은 Input System 패키지만 사용한다. `UnityEngine.Input` 구 API 금지.
- (프로젝트 결정) 목표 프레임 30FPS는 Core 부트스트랩에서 `Application.targetFrameRate = 30`으로 설정한다.

### 2.1 코드 규격 (STEP 022 확정)
**네임스페이스·어셈블리**
- 모든 게임 코드는 `Assets/_Game/<모듈>/` 안에 두고 네임스페이스는 `GoldMineFrontier.<모듈>`(하위 폴더는 `.<하위>` 추가 가능). 예: `GoldMineFrontier.Economy`
- 모듈마다 Assembly Definition `GoldMineFrontier.<모듈>.asmdef`가 있고, 참조 목록은 PROJECT_STRUCTURE.md 4.2와 같다. **허용되지 않은 모듈을 쓰면 컴파일 오류가 난다.**
- 참조를 추가해야 하면 먼저 개발자 승인 → PROJECT_STRUCTURE.md 4.2, asmdef, `ArchitectureTests.AllowedReferences`를 **함께** 고친다.
- `Assets/_Game` 밖(Assembly-CSharp)에는 게임 코드를 두지 않는다. Input 모듈은 STEP 032, 경영 통계는 STEP 088에서 같은 방식으로 추가한다.

**이름 규칙**
| 대상 | 규칙 | 예 |
|---|---|---|
| 클래스·구조체·열거형·메서드·프로퍼티 | PascalCase | `GoldVault`, `TryWithdraw()`, `CurrentGold` |
| 인터페이스 | `I` + PascalCase | `ISaveable` |
| private 필드 | `_camelCase` | `_balance` |
| Inspector 노출 필드 | `[SerializeField] private` + `_camelCase` (public 필드 금지) | `[SerializeField] private float _moveSpeed;` |
| 지역 변수·매개변수 | camelCase | `amount`, `veinId` |
| 상수·static readonly | PascalCase | `MaxWorkers` |
| 이벤트 | `On` + 과거형/현재형 | `OnBalanceChanged` |
| 실패 가능한 작업 | `Try` + 동사, `bool` 반환 + 실패 이유 | `TrySpend(amount, out reason)` |
| ScriptableObject 설정 클래스 | `...Definition` | `OreVeinDefinition` |
| 저장 파일용 데이터 클래스 | `...SaveData` | `IdGeneratorSaveData` |
| 런타임 상태 클래스 | `...State` | `OreVeinState` |
| 파일명 | 공개 타입 이름과 동일, 파일당 공개 타입 1개 | `GoldVault.cs` |

**접근 제한자**
- 기본은 `private`. 같은 모듈 안에서만 쓰면 `internal`, 다른 모듈이 써야 하는 것만 `public`.
- 상태 값은 `public` 필드로 열지 않고 읽기 전용 프로퍼티(`public int Balance { get; private set; }`)로 연다. 변경은 검사가 있는 메서드로만.

**주석**
- 다른 모듈이 쓰는 public 클래스·메서드에는 영어 `/// <summary>`를 단다. 개발자 이해를 위해 괄호 안 한국어 한 줄을 덧붙일 수 있다.
- "무엇을"보다 "왜"를 적는다(예: 중복 거래 방지를 위해 거래 ID를 먼저 확인).
- 임시 코드에는 `// TEMP(STEP 0xx):`를 붙이고 해당 단계에서 정리한다.

**설정 데이터(ScriptableObject)**: `GameDefinition`을 상속하고 `ValidateValues`에서 모든 수치를 `DefinitionChecks`로 검사한다. 값을 몰래 고치지(clamp) 않고 경고로 알린다. 금액은 `long`(최소 화폐 단위는 STEP 039에서 확정). 카드는 `Assets/_Game/Data/Configs/<종류>/`에, 고유 키는 `종류.이름`.

**화면 UI(STEP 044)**: 모든 화면 UI는 캔버스 아래 `SafeArea`(SafeAreaFitter) 안에 둔다(노치·펀치홀, KI-003). 글자는 TextMeshPro(`TMP_Text`), 캔버스 기준 해상도 1920×1080·높이 맞춤, 누르는 버튼은 최소 96×90(약 9 mm). UI는 시스템 값을 읽기만 하고, 바꿀 때는 시스템 명령 함수(예: GameTimeSystem.SetSpeed)만 호출한다. 표시 글자는 값이 바뀔 때만 다시 만든다.
**저장 데이터 예외**: 파일에 저장되는 데이터 전용 클래스(`...SaveData`)는 Unity JsonUtility가 읽고 쓸 수 있도록 `public` 소문자 필드를 허용한다(예: `IdGeneratorSaveData.counters`). 게임 로직 클래스에는 적용하지 않는다.
**저장 대상 만들기 (STEP 027 확정, 전체 규격은 PROJECT_STRUCTURE 4.7)**: 상태를 가진 시스템은 Core의 `ISaveable`을 구현한다. ① `SaveKey`는 `모듈.이름`으로 4.7 표에 등록하고 이후 바꾸지 않는다. ② 저장 필드를 바꾸면 `SaveDataVersion`을 1 올리고, 옛 버전을 변환하는 코드와 테스트를 함께 만든다. ③ `TryValidateJson`은 검사만 하고 상태를 바꾸지 않는다(음수·잘못된 ID·중복 거부). ④ 다른 개체는 `GameId`, 카드는 `DefinitionId`로만 저장한다. ⑤ `ResetToNewGame`은 새 게임 시작 상태로 되돌린다. ⑥ 저장→복원 왕복 테스트를 추가한다.
**이벤트 (STEP 028 확정, 전체는 PROJECT_STRUCTURE 4.8)**: 시스템 사이 알림은 `EventBus`로 보낸다(C# `event`는 같은 모듈 안에서만). 이벤트 타입은 `...Event` 이름의 `readonly struct : IGameEvent`, 과거형(`MoneyChangedEvent`). 처리 메서드는 `On` + 이벤트 내용(`OnMoneyChanged`). 등록과 해제는 짝으로(Initialize↔Shutdown, OnEnable↔OnDisable).
**입력 (STEP 032 확정, 전체는 PROJECT_STRUCTURE 4.9)**: 마우스·터치는 Input 모듈의 `GameInput`만 읽는다. 다른 코드는 `GameInput.Current.Commands`의 공통 명령(Pan·Zoom·Rotate·Tap)만 사용하고, 팝업은 `AddBlocker`/`RemoveBlocker`로 입력을 잠시 끈다. 구 Input Manager(`UnityEngine.Input`) 사용 금지.
**로그와 오류 메시지 (STEP 028 확정)**: `Debug.Log`를 직접 쓰지 않고 `GameLog`를 쓴다. 양식은 `[분류] 무슨 일: 이유 (관련 값)`, 영어, 분류는 모듈·시스템 이름(Boot, Events, Save, Economy…). 예: `[Economy] Purchase refused: not enough money (need 500, have 200)`. `Try...(out string error)`의 error에는 분류 없이 `무슨 일: 이유 (값)`만 담고, 로그로 남길 때 분류를 붙인다. 등급: Info = 개발 확인용(출시 빌드에서 자동 제거), Warning = 거부했지만 게임은 정상, Error = 버그나 깨진 데이터. 매 프레임 반복되는 로그는 남기지 않는다.
**이름 충돌 금지**: 공개 타입 이름이 `UnityEngine`의 타입과 같으면 안 된다(예: Unity 6.3의 `UnityEngine.EntityId` → 우리는 `GameId`). 새 타입을 만들 때 확인하고, ArchitectureTests가 자동 검사한다.

**자동 검사**: `ArchitectureTests`(EditMode)가 모듈 asmdef 존재·이름, 참조 표 준수, UI 전용 어셈블리 사용 금지, 네임스페이스 규칙을 검사한다.

## 3. 데이터 및 경제 규칙
31. 모든 주요 게임 개체는 고유 ID를 쓴다.
32. 자금 변경은 중앙 경제 시스템에서만 처리한다. (STEP 040: `EconomySystem.Current.Wallet`의 TryAdd·TrySpend 또는 EconomySystem.TryEarn·TrySpend만 사용. 결과 `MoneyResult`가 Success가 아니면 잔액은 그대로다 — 반드시 결과를 확인하고, 살 수 있는지는 `CanAfford`로 미리 보여 준다. 사유는 `"sale.gold"`·`"wage"`·`"purchase.equipment"`처럼 `분류.세부`)
33. 자원 변경은 중앙 재고 시스템에서만 처리한다. (STEP 042: `InventorySystem.Current.Inventory`의 TryAdd·TryRemove만 사용하고, 요청마다 `NewTransactionId()`로 받은 번호를 끝까지 같이 쓴다. 결과 `InventoryResult`가 Success가 아니면 재고는 그대로다. 남은 공간보다 많이 넣으면 **전부 거절**되므로 채굴·가공처럼 넣는 쪽은 `GetFreeSpace`로 들어갈 양만 넣고, 가득 차면 생산을 멈춘다(넣지 못한 자원을 버리지 않는다). 사유는 `"mining"`·`"processing.gold"`·`"sale.gold"`처럼 `분류.세부`) 광맥 상태(남은 매장량·작업자·멈춤)는 `MiningSystem.Current.Veins`(OreVeins)의 Try 함수로만 바꾼다(STEP 046). 광부 데이터(경험치·피로도·고용·제거)는 `WorkerSystem.Current.Roster`(WorkerRoster)의 Try 함수로만 바꾼다(STEP 052). 채용 후보 목록은 `WorkerSystem.Current.Market`(RecruitmentMarket)만 바꾼다 — 새 목록은 게임 날 시작 이벤트로만, 채용된 후보는 `TryRemoveCandidate`로 뺀다(STEP 056). 채용은 반드시 `WorkerSystem.Current.Hiring.TryHire`(WorkerHiring) 하나로 — 비용 지급·광부 등록·후보 제거를 따로 부르지 않는다. 버튼 회색 표시는 `CheckHire`(STEP 057). 해고는 반드시 `WorkerSystem.Current.Dismissal.TryDismiss`(WorkerDismissal) 하나로 — `Roster.TryRemoveWorker`를 직접 부르지 않는다(작업·장비 자리가 남음). 광부 ID를 들고 있는 새 시스템(장비 운전석 등)은 `IWorkerLinks`를 만들어 `Dismissal.AddLinks`로 등록한다(STEP 059). 급여는 `WorkerSystem.Current.Payroll`(Payroll)만 지급한다 — 하루 한 번, 날 시작 이벤트로만. 광부에게 일을 시키는 코드(STEP 064 이후)는 `Payroll.IsUnpaid(광부 ID)`가 true인 광부에게 일을 주지 않는다(STEP 060). 광맥 → 광석 저장소 생산은 `MiningSystem.Current.Production`(MiningProduction)이 게임 1분마다 한 곳에서만 처리한다(STEP 051) — 다른 곳에서 채굴 결과를 재고에 넣지 않는다. 광산의 광부 물체는 `MinerSpawner`만 만들고 없앤다(STEP 062) — 광부 물체는 ID만 들고, 데이터는 명부에서 찾는다. 명부를 이벤트 없이 바꾼 뒤(불러오기)는 `MinerSpawner.Sync()`를 부른다. 광부가 하는 일은 `WorkerSystem.Current.Activities`(MinerActivities)의 TryChange·Stop으로만 바꾼다(STEP 063) — 결과가 Success가 아니면 그 일을 시작하지 않는다. 불러온 뒤에는 `Activities.ResetToRoster()`. 다른 유닛의 상태도 AI의 `StateMachine<T>`에 허용 목록을 적어 만든다. 광부 작업 배정·해제는 `WorkerSystem.Current.Jobs`(MinerJobs)의 TryAssign·TryCancel로만 한다(STEP 064) — OreVeins.TryAddWorker를 직접 부르지 않는다. 불러온 뒤에는 `Jobs.ResetToVeins()`. 생산은 `MiningProduction.IsWorkerWorking`(채굴 중인 광부만)을 거친다. 광부마다 채굴량은 `MiningProduction.WorkerPower`(STEP 065, WorkerSystem이 능력치로 설정) → `MiningCalculator.MinerPermille`로만 계산한다 — 다른 곳에서 능력치로 채굴량을 따로 계산하지 않는다(화면 표시도 `MinerKilogramsPerHour`). 피로는 `WorkerSystem.Current.Fatigue`(MinerFatigue)가 게임 1분마다 명부의 TryChangeFatigue로만 바꾸고, 피로에 따른 휴식·복귀도 이곳에서만 정한다(STEP 066). 불러온 뒤에는 `Fatigue.ResetToRoster()`. 개인 생산 기록·경험치·숙련도 성장은 `WorkerSystem.Current.Growth`(MinerGrowth)가 광맥의 OreTaken 알림으로만 정한다(STEP 067) — 다른 곳에서 TryAddMined·TryGrowSkill을 부르지 않는다. 광맥에서 광석을 꺼내는 새 코드는 그 광석이 채굴 중인 광부에게 돌아간다는 점을 생각한다(채굴 중인 광부가 없으면 아무에게도 안 감). 불러온 뒤에는 `Growth.ResetToRoster()`. 장비 성능 숫자는 장비 카드(EquipmentDefinition)에만 두고, 코드는 `VehicleSystem.Current.Models`의 EquipmentStats(기본 단위 정수)로 읽는다(STEP 068). 운전원 기술력에 따른 효율은 `EquipmentStats.OperatorPermille`로만 계산한다. 장비 상태(추가·작업 상태·위치·내구도·운전원·업그레이드)는 `VehicleSystem.Current.Fleet`(EquipmentFleet)의 Try 함수로만 바꾼다(STEP 069). 장비의 연료와 트럭 적재 광석은 장비 상태에 숫자로 두지 않고 장비 전용 재고 저장소(`TankStorageId`)에만 둔다 — 넣고 빼는 것은 Inventory의 TryAdd·TryRemove·Transfer로. 장비 구매는 반드시 `VehicleSystem.Current.Purchase.TryBuy`(EquipmentPurchase) 하나로 — 지갑 지급과 Fleet.TryAdd를 따로 부르지 않는다. 버튼 회색 표시는 `CheckBuy`(STEP 070). 보유 한도는 카드의 MaxOwned, 주차 칸은 VehicleSystem의 목록에만 둔다. 굴착기 광맥 배정·회수는 `WorkerSystem.Current.EquipmentJobs`(EquipmentJobs)로만 한다(STEP 071) — OreVeins.TryAddEquipment를 직접 부르지 않는다. 굴착기가 캔 광석도 MiningProduction 한 곳에서만 저장소에 들어가고(속도는 EquipmentKilogramsPerHour 연결), 광석 알림의 EquipmentId로 광부 몫과 구분한다. 장비의 움직임(이동·작업·주차 상태 변경)은 장면의 EquipmentWorkController만 한다. 장비 운전원 배정·교체·하차는 `WorkerSystem.Current.Operators`(EquipmentOperators)로만 한다(STEP 072) — Fleet.TrySetOperator를 직접 부르지 않는다. 장비는 운전원이 Driving일 때만 움직이고 생산한다. 위쪽 바처럼 '광산의 광석 저장량'을 보여 줄 때는 장비 저장소(연료통·트럭 짐칸)를 `EquipmentFleet.IsMachineStorage`로 뺀다(STEP 073). 트럭 시험 주행은 `WorkerSystem.Current.TruckDrives`(TruckDrives)로만 시작·중지하고, 경로 주행은 장면의 EquipmentWorkController만 한다(STEP 074). 트럭 경로는 장면의 TruckRoute(자식 Point 순서)에만 둔다. 장비의 연료 소비·마모·고장·보충·수리와 연료 구매는 `VehicleSystem.Current.Service`(EquipmentService)로만 한다(STEP 075). 운송 요청은 `LogisticsSystem.Current.Requests`(TransportRequests)로만 만들고·취소하고·우선순위를 바꾼다. 요청은 재고를 옮기지 않으며, 실제 이동은 트럭 운송 단계(078–080)에서 Inventory.TryTransfer로만 한다(STEP 076). 적재·하역 자리는 `LogisticsSystem.Current.Reservations`(SpotReservations)로만 예약하고 풀며, 예약 없이 자리에 들어가지 않는다(STEP 077). Logistics와 Workers는 서로 참조하지 않는다 — 둘을 잇는 약속은 아래층(Vehicles의 IRouteSpotGate처럼)에 둔다. 트럭 적재는 `LogisticsSystem.Current.Loading`(TruckLoading)으로만 하며 Inventory.TryTransfer 한 번 = 거래 번호 하나다(STEP 078). 트럭 하역은 `LogisticsSystem.Current.Unloading`(TruckUnloading)으로만 하며, 받는 곳에 들어가는 만큼만 옮기고 넘치는 광석을 버리지 않는다(STEP 079). 운송 요청을 맡기·배달 완료·되돌리기는 `LogisticsSystem.Current.Hauls`(TruckHauls, Workers에서는 Vehicles의 IHaulDispatch로)로만 하며, 트럭 자동 운송 상태는 `WorkerSystem.Current.TruckHauling`으로만 바꾼다. 한 트럭은 요청을 하나만 맡고, 맡은 요청은 다른 트럭이 가져가지 않는다(STEP 080). 트럭 교통 상태(앞차 대기·비켜 가기·정체 복구 중)는 `WorkerSystem.Current.Traffic`(TruckTraffic)에만 두고 EquipmentWorkController만 채운다. 정체를 포기할 때는 TruckDrives.Fail로만 끝내 작업 자리 예약을 풀고, 운송 요청은 TruckHauling이 되돌리게 한다(직접 요청·예약을 건드리지 않음). 시간은 Time.deltaTime(배속 따라감, 일시정지 0)으로 센다(STEP 081). 원광석 가공(쇄석)은 `ProcessingSystem.Current.Crusher`(CrusherWork)가 게임 1분마다 한 곳에서만 하며, 광석 종류를 바꾸는 것은 Inventory.TryConvertOre 한 번(거래 번호 하나)으로만 한다 — TryRemove 뒤에 TryAdd를 따로 부르지 않는다(STEP 083). 투입구 양을 그대로 확인하는 장면 테스트는 시작 때 쇄석기를 끈다. 가공 광석에서 금을 뽑는 것은 `ProcessingSystem.Current.GoldPlant`(GoldPlantWork)가 게임 1분마다 한 곳에서만 하며, Inventory.TryExtractGold 한 번(거래 번호 하나)으로 광석·금 몫을 빼고 금을 넣는다 — 회수율 계산은 GoldRecovery(정수, 나머지 이어 붙이기)로만 한다. 금 창고가 가득 차면 아무것도 바꾸지 않고 기다린다(STEP 084). 남은 자리가 1분 분량보다 작으면 들어가는 만큼의 광석만 처리하고, 넣지 못한 금은 광석 안에 그대로 둔다(STEP 085) — 금 창고 용량을 넘기거나 금을 버리는 코드를 만들지 않는다. 개발용 테스트 금(사유 "dev.")은 Debug.isDebugBuild에서만 넣는다. 금 판매는 `EconomySystem.Current.GoldSale`(GoldSale)의 TrySell 하나로만 한다 — 금 창고 TryRemove와 지갑 TryAdd를 따로 부르지 않는다. 판매량은 StepMilligrams 단위($1로 나눠지는 만큼)로만, 같은 거래 번호를 재고와 지갑에 함께 쓴다(STEP 086). 하루 운영비(장비 유지비·시설 운영비·전력비)는 `EconomySystem.Current.OperatingCosts`(OperatingCosts) 한 곳에서만 자정에 청구한다 — 새로 돈이 드는 시설·장비는 직접 TrySpend하지 말고 IOperatingCostSource를 만들어 AddSource로 등록하고 종료 때 RemoveSource한다(STEP 087). 자정 순서는 급여(Workers) 다음 운영비(OperatingCostBilling이 늦게 구독)다. 경영 통계(STEP 088)는 `StatsSystem`이 알림만 읽어 세며 게임 상태를 바꾸지 않는다 — 새 생산 단계는 재고에 넣을 때 고유한 사유(Reason 상수)를 쓰고 StatsBook.Record에 그 사유를 추가한다. 돈 사유는 "sale."(매출)·"buy.equipment"·"hire."(투자)·"dev."(무시)·그 밖(비용) 규칙을 따른다. 쇄석기 출구 양을 그대로 확인하는 장면 테스트는 시작 때 금 가공 시설을 끈다. 건물의 고정값(건설비·크기·운영비·용량·입구·업그레이드 단계 정보)은 건물 카드(BuildingDefinition)에만 두고, 건물마다 바뀌는 값(ID·칸 위치·방향·업그레이드 단계·저장소)은 `ConstructionSystem.Current.Buildings`(BuildingRegistry)의 Try 함수로만 바꾼다(STEP 090) — 카드를 실행 중에 바꾸지 않는다. 시설 운영비는 이 목록의 카드로 계산하므로, 건물을 더하거나 빼는 코드는 목록을 거친다. 장면에 미리 놓인 건물은 PlacedBuilding(카드 연결)을 붙인다. STEP 093: 새 건물을 놓는 모든 코드(미리보기·짓기·이동)는 설치 검사 `ConstructionSystem.CheckPlacement` 하나만 쓴다 — 검사를 따로 만들지 않는다. 짓기(STEP 094)는 비용을 빼기 직전에 이 검사를 다시 통과해야 한다. STEP 094: 건물을 짓는 것은 `ConstructionSystem.TryBuild`(BuildingConstruction)만 — 돈을 빼고 목록·칸·모양을 따로 바꾸는 코드를 만들지 않는다. STEP 095: 걷거나 달리는 데 방해되는 것을 만들거나 옮기거나 없애면 반드시 `WalkableAreaChangedEvent`를 보내 지도를 갱신한다. 움직이는 캐릭터·장비 프리팹에는 지도 계산에서 빠지도록 NavMeshModifier(ignoreFromBuild)를 붙인다. STEP 096: 건물을 옮기거나 허무는 것은 `ConstructionSystem.TryMove`·`TryDemolish`(BuildingChanges)만 — 목록·칸·모양·환급을 따로 바꾸는 코드를 만들지 않는다. 시작 건물에 자기 창을 새로 만들면 BuildingInfoPanel의 자기 창 목록(_ownWindows)에도 넣는다(두 창이 겹침). STEP 097: 업그레이드는 `ConstructionSystem.TryUpgrade`(BuildingUpgrades)·`VehicleSystem.Upgrades.TryUpgrade`(EquipmentUpgrades)만 — 단계·용량·속도·돈을 따로 바꾸지 않는다. 단계 효과 값은 카드(BuildingUpgradeLevel)에 두고 코드에 숫자로 쓰지 않는다(장비 20%·50%는 EquipmentUpgrades 상수 한 곳). 새 건물 창에는 BuildingUpgradeRow를 넣는다.
34. 자금과 재고가 음수가 되지 않게 한다. (STEP 039: 돈은 **1달러 단위 정수(long)** — float·double로 저장·계산하지 않는다. 0 ~ $999,999,999,999(`Money.MaxAmount`), 더하기·빼기·곱하기는 `Money.TryAdd`·`TrySubtract`·`TryMultiply`(한계를 넘거나 음수면 실패), 수량 × 단가(금 판매 등)는 `Money.TryValueOf`로 계산하고 달러 미만은 **내림**, 화면 표시는 `Money.Format`·`FormatChange`·`FormatCompact`. 설정 카드의 금액은 `DefinitionChecks.MoneyAmount`로 검사)
35. 같은 거래가 두 번 실행되지 않게 한다. (STEP 040: 모든 자금 거래에 Transaction ID. 같은 요청이 두 번 올 수 있는 곳(이벤트 처리, 저장 후 재시도)은 요청을 만들 때 받은 번호를 끝까지 같이 쓴다)
36. 자원 이동 중 복제와 손실을 막는다. (STEP 041: 자원량은 **기본 단위 정수(long)** — 광석 kg·금 mg·연료 mL. float·double로 저장·계산하지 않는다. 더하기·빼기는 `ResourceUnits.TryAdd`·`TrySubtract`, 생산·지급·나누기처럼 자원을 만드는 계산은 **내림**(`TryFromDisplayDown`), 설정 카드의 t·g·L 값만 반올림(`TryFromDisplayNearest`, 정의의 `...Kilograms`·`...Milliliters`·`StorageCapacityBaseUnits`). 화면 표시는 `ResourceUnits.Format`. 이벤트·저장의 자원 이름은 `ResourceUnits.Key`. STEP 043: 저장소 사이 이동은 빼기·넣기를 따로 부르지 말고 반드시 `Inventory.TryTransfer` 하나로 — 양쪽이 함께 바뀌거나 둘 다 그대로. 옮길 양은 `GetMovableAmount`로 먼저 계산. STEP 050: 광석을 넣고 꺼낼 때는 `TryAddOre`·`TryRemoveOre`(OreBatch)를 쓴다 — TryAdd로 넣은 광석은 금이 0)
37. 광석 품위 정보를 채굴부터 가공까지 유지한다. (STEP 041: 품위는 `OreGrade`(mg/t 정수). 광석 묶음은 품위가 아니라 **금 함유량(광석 kg + 금 mg)**을 들고 다니고, 품위는 `OreGrade.TryFromContent`로 계산 — 섞어도 금이 생기거나 사라지지 않는다. 광석 → 금은 `TryGoldIn`(내림). STEP 050: 광맥에서는 `OreVeins.TryMineOre`로 캐서 OreBatch를 받고, 그대로 `Inventory.TryAddOre`에 넣는다. 묶음의 금을 따로 계산하지 않는다 — 나누기는 `OreBatch.TrySplit`, 섞기는 `TryMix`)
38. 모든 생산 계산은 공통 게임 시간을 쓴다. (STEP 037: `GameMinutePassedEvent` 1번 = 게임 1분으로 계산, 하루 단위는 `GameDayStartedEvent`, 움직임만 `SimulationDeltaTime`. `Time.deltaTime`으로 생산·비용을 계산하지 않는다. STEP 038: 일시 정지·배속은 GameTimeSystem의 Pause·Resume·SetSpeed로만 바꾸고 Time.timeScale을 직접 바꾸지 않는다. 카메라·입력·UI 애니메이션은 unscaled 시간)
39. 애니메이션과 실제 생산량 계산을 분리한다.
40. 일시 정지 중에는 생산과 비용 계산을 멈춘다.
41. 저장 데이터의 버전을 관리한다.
42. 저장 도중 앱이 종료되는 상황에 대비한다.
43. 저장·불러오기 후에도 고유 ID를 유지한다.
44. 서버 비밀키와 인증 정보를 소스 코드에 넣지 않는다.

## 4. Unity 및 파일 관리 규칙
45. 실제 폴더 구조를 확인한 뒤 파일을 만든다(PROJECT_STRUCTURE.md).
46. 기존 .meta 파일과 GUID를 임의로 바꾸지 않는다.
47. Scene·Prefab 참조가 깨지지 않게 한다.
48. Scene·Prefab 수정은 가능하면 검증된 Unity Editor API(MCP 포함)로 한다.
49. Unity 실행 중 충돌하는 파일 작업을 피한다. 에셋 이동·이름 변경은 `AssetDatabase.MoveAsset` 등 Unity API로 한다.
50. ProjectSettings·Packages를 임의로 대규모 변경하지 않는다.
51. 에셋 이동·이름 변경 전 참조 관계를 확인한다. 이동 후 설정 파일(예: EditorBuildSettings.asset)에 실제로 저장됐는지 확인한다.
52. 위험한 삭제·강제 복구 명령은 사전 승인을 받는다.
53. 개발자의 미커밋 변경을 덮어쓰지 않는다.
54. Git 백업 상태를 확인한 뒤 주요 변경을 시작한다.

## 5. 테스트 및 오류 처리 규칙
55. 작업 전 기존 컴파일 오류를 확인한다.
56. 작업 후 새 컴파일 오류가 없는지 확인한다.
57. 기존 오류와 이번 작업의 오류를 구분한다.
58. 핵심 계산 로직은 가능하면 Edit Mode 테스트를 쓴다.
59. 실제 게임 행동은 Play Mode 테스트로 검증한다.
60. 자동 테스트가 불가능하면 수동 테스트 절차를 제공한다.
61. 테스트를 실행하지 않았으면 실행하지 않았다고 밝힌다.
62. 실제로 실행하지 않은 기능을 완료 처리하지 않는다.
63. 오류가 나면 원인 분석을 먼저 한다.
64. 추측으로 여러 파일을 동시에 고치지 않는다.
65. 수정 후 같은 테스트를 다시 한다.
66. 이전 핵심 기능이 정상인지 회귀 테스트한다.
67. 모바일 성능은 실제 기기에서 주기적으로 측정한다.
68. 테스트 통과 후 Git 커밋과 개발 기록을 남긴다.

## 6. 단계별 작업 형식
1. **사전 분석**: 단계 번호 / 선행 단계 완료 여부 / 프로젝트 상태 / 기존 컴파일 오류 / 관련 파일·클래스 / 의존 관계 / Git 변경 상태
2. **작업 계획**: 목적 / 예상 결과 / 생성·수정할 파일 / 수정하지 않을 파일 / Unity 설정 변경 / 기존 기능 영향 / 위험 요소
3. **구현**: 코드 · 파일 · 데이터 · GameObject · Component · Prefab · Inspector. 직접 못 하는 작업은 개발자에게 구체적으로 안내.
4. **테스트**: 컴파일 · 자동 테스트 · Unity 실행 · 판단 기준 · 예외 상황 · 회귀 · (필요 시) Android 실기기
5. **작업 종료**: 완료 작업 / 변경 파일 / 테스트 결과(통과·실패·미실행) / 미해결 오류 / Git 커밋 / 기록 갱신 / 다음 단계 가능 여부

## 7. 오류 발생 시 대응 절차
1. 신규 기능 추가 중단 2. 다음 단계 진행 중단 3. 오류 메시지 원문 확인 4. 최초 발생 오류 확인
5. 최근 변경 파일 검사 6. 관련 코드·참조 검사 7. 오류 재현 8. 원인 분석 9. 최소 범위 수정
10. 컴파일 재검사 11. 해당 기능 테스트 12. 기존 기능 회귀 테스트 13. 해결 여부 기록(KNOWN_ISSUES.md)

해결되지 않으면 프로젝트 전체를 임의로 고치지 않는다. 필요하면 마지막 정상 Git 커밋과 비교한다. 개발자 작업이 지워질 수 있는 복구 명령은 승인 없이 실행하지 않는다.
