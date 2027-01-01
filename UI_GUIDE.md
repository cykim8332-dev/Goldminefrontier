# UI_GUIDE — 공통 UI 규격 (STEP 120 확정)

모든 화면은 이 규격을 따른다. 색·글꼴·크기는 화면 코드에 직접 쓰지 않고 **테마 파일 `Assets/_Game/UI/Theme/UiTheme.asset`** 에서 가져온다. 값을 바꾸고 싶으면 테마 파일만 고친다 → 모든 화면이 함께 바뀐다.

## 1. 분위기 (개발자 결정)
- **어두운 강철 판 + 노란 강조**: 짙은 회색 금속 패널, 위(또는 아래) 가장자리에 얇은 노란 줄(4), 주 버튼은 노랑, 금 숫자는 금색, 돈은 초록, 잃는 행동은 빨강
- 게임 장면(흙·숲)을 가리지 않게 패널은 조금 비친다(불투명도 95%)

## 2. 색 (sRGB, `UiColorRole`)
| 역할 | 코드 | 쓰는 곳 |
|---|---|---|
| Panel | `#1E2226` (95%) | 창·상단 바 바탕 |
| PanelHeader | `#2A2F35` | 머리줄·목록 줄 바탕 |
| Accent | `#E3A21A` | 주 버튼, 강조 줄, 켜진 배속 버튼 (ART_GUIDE 장비 노랑과 같음) |
| Gold | `#FFC83D` | **금 숫자·금 아이콘에만** |
| Money | `#6FD36B` | 돈 숫자·돈 아이콘 |
| Danger | `#C0342B` | 해고·철거 등 잃는 행동 버튼, 경고 |
| Secondary | `#3A4048` | 보조 버튼, 닫기, 꺼진 배속 버튼 |
| Text | `#FFFFFF` | 기본 글자, 값 |
| TextMuted | `#AEB4BB` | 항목 이름(Stock·Price), 설명 |
| TextOnAccent | `#1B1D20` | 노란 버튼 위 글자 |

- 글자와 바탕의 명암 대비는 **4.5 이상**(웹 접근성 기준 AA). 자동 테스트가 검사한다(UiThemeTests)
- 숫자의 의미 색(초록 돈, 금색 금)은 테마 색만 쓴다. 새 의미 색이 필요하면 테마에 역할을 추가한다

## 3. 글꼴과 글자 크기 (`TextRole`, 기준 화면 1920 × 1080)
| 단계 | 글꼴 | 크기 | 쓰는 곳 |
|---|---|---|---|
| Title | Oswald SemiBold | 40 | 창 제목 |
| Heading | Oswald SemiBold | 32 | 묶음 제목 |
| Number | Oswald SemiBold | 36 | 상단 바 값, 창의 값 |
| ButtonLabel | Oswald SemiBold | 32 | 버튼 글자 |
| Body | Noto Sans KR | 28 | 본문, 항목 이름, 설명 |
| Small | Noto Sans KR | 22 | 작은 설명 |

- 자동 크기 글자는 테마 크기를 최대로, 좁은 화면에서 **60%까지** 줄어든다(가장 작아도 13)
- Oswald에 없는 글자(한글·화살표)는 자동으로 **Noto Sans KR**로 그린다(대체 글꼴)
- 글꼴 파일: `Assets/_Game/Art/Fonts` — Oswald·아이콘·Noto Sans KR 모두 필요한 글자만 미리 만든 그림판(앱에 글꼴 파일이 들어가지 않음). STEP 126-B(KI-039 개발자 결정): Noto Sans KR은 영문·기호와 자주 쓰는 한글 2,350자(KS X 1001)만 36 pt로 2048 그림판 1장에. 그 밖의 한글은 나오지 않으므로 새 한국어 문장은 자동 검사(LocalizationTests)가 글자를 확인한다
- 한국어(STEP 126-B): Noto Sans KR이 보통 굵기라 굵은 Oswald 옆에서 얇아 보여, 한국어일 때 한글이 들어간 제목·버튼·숫자 역할 글자는 굵게(본문·작은 글자, 영어만 있는 이름·숫자는 그대로 — STEP 126-B2). 창이 코드로 쓰는 글자도 같은 규칙(글자가 바뀔 때마다 확인). 통계 창 맨 아래 줄 맨 왼쪽에 "Language: English" / "언어: 한국어"(버튼 글자는 늘 그 언어로)

## 4. 버튼 (`ButtonRole`)
| 종류 | 모습 | 쓰는 곳 |
|---|---|---|
| Primary | 노랑 바탕 + 어두운 글자 | 창의 주된 행동(Buy·Upgrade·Hire·Build) — 한 창에 보통 1~2개 |
| Danger | 빨강 바탕 + 흰 글자 | 되돌리기 어려운 행동(Fire·Demolish). 항상 확인 창을 거친다 |
| Secondary | 회색 바탕 + 흰 글자 | 보조 행동(Cancel·Rotate·목록 전환) |
| Close | 회색 바탕 + 닫기 아이콘 | 창 오른쪽 위, 80 × 80 이상(STEP 122부터 새로 맞추는 창은 96) |

- **최소 터치 크기 96**(기준 화면 1080 높이의 96 = 6.5인치 폰에서 약 9 mm). 닫기만 80 허용(창 모서리, 주변에 다른 버튼 없음)
- 버튼 사이 간격 16 이상
- 누르면 조금 어두워지고(78%), 쓸 수 없으면 흐려지며(55%), 그 이유를 버튼 글자나 아래 줄에 쓴다
- 버튼의 기능은 각 화면 코드에 있고, ThemedButton은 모습만 바꾼다

### 4.1 메인 메뉴 버튼 (STEP 121)
- 화면 왼쪽 아래 한 줄: **Hire · Crew · Shop · Stats · Build** (220 × 110, 간격 16). 회색 Secondary 버튼 + 왼쪽 아이콘(64) + 오른쪽 글자
- 아이콘: Hire = Hire(사람+) · Crew = Crew(사람들) · Shop = Shop(가게) · Stats = Stats(막대그래프) · Build = Build(공사)
- 큰 창(채용·목록·상점·통계·건설)은 아래 버튼까지 덮어서 한 번에 하나만 열린다
- 랭킹 버튼은 온라인 랭킹을 만드는 STEP 138에서 추가한다(누르면 아무것도 안 되는 버튼을 미리 두지 않음)

### 4.2 상단 바 (STEP 120·121)
- 왼쪽부터: 돈(초록) · 시각 · (빈칸) · 금 합계(금색) · **오늘 만든 금**(공장 아이콘, 흐린 글자, "+12.30 g today", 자정에 0부터) · 원광석/용량 · 일시정지·배속 버튼
- 아래 가장자리에 노란 줄 4

### 4.3 알림과 경고 띠 (STEP 121)
- 급여·운영비·건설 알림: Panel 바탕 + Heading 글자. **글자 색은 각 알림이 정한다**(초록 = 냄/완료, 노랑 = 운영비, 빨강 = 밀림/도난/실패) — ThemedText의 색 설정을 끈다(`_setColor` 끔)
- 습격 경고 띠: Danger(빨강) 바탕 + 경고 아이콘 + 흰 글자
- 경비원 이동 안내 띠: Panel 바탕, Cancel은 Secondary 버튼

### 4.4 막대와 정렬 (STEP 122-A)
- **막대 + 숫자**(`UiBar`): 바탕은 Secondary 회색, 채움은 왼쪽부터. 숫자는 막대 위나 옆에 따로 쓴다(채움 위에 글자를 올리지 않음 — 노랑 위 흰 글자는 안 보임)
- 능력치 막대: Accent(노랑). 경험치 막대: Accent — 다음 숙련도 +1까지(1,000 XP마다 +1), 더 성장할 수 없으면 가득 + "Max"
- **피로도 색**은 게임 규칙 값을 그대로 쓴다: 일이 느려지기 전(50 미만) 초록(Money) → 느려짐(50~79) 노랑(Gold) → 쉬러 감(80 이상) 빨강(Danger). 규칙을 바꾸면 색 기준도 따라 바뀐다
- 122-B(연료·내구도)는 반대 방향: 많이 남음 초록 → 적음 노랑 → 바닥 빨강
- **정렬 버튼**: 목록 위 한 줄, "Sort" + Secondary 버튼(240 × 96). 고른 기준은 Primary(노랑). 같은 버튼을 다시 누르면 처음 순서(고용 순서)로. 큰 값이 위, 같으면 고용 순서. 순서는 버튼을 누를 때·사람이 바뀔 때만 다시 정해서 창이 열린 동안 줄이 저절로 움직이지 않는다
- 목록 줄 바탕: PanelHeader, 고른 줄은 Accent를 35% 섞은 색
- 큰 창이 열리면 아래 메뉴 버튼과 개발용 버튼(Grid·Save·Load·New game)을 숨기고, 닫을 때는 **창이 숨긴 것만** 다시 보인다(정식 빌드에서 꺼져 있던 개발용 버튼은 그대로 꺼짐)

### 4.5 장비 막대와 알림 (STEP 122-B)
- **연료 막대**: 50% 이상 초록(Money) → 20~49% 노랑(Gold) → 20% 미만 빨강(Danger). 기준 값은 `EquipmentInfoFormat.FuelYellowBelow`·`FuelRedBelow`(개발자가 바꿀 수 있음)
- **내구도 막대**: 고장 위험선(정비 규칙 `BreakdownBelowDurability`, 지금 30) 미만 빨강 → 그 두 배(60) 미만 노랑 → 그 이상 초록. 규칙을 바꾸면 색 기준도 따라 바뀐다
- **적재 막대**(트럭만): Accent(노랑), 색 경고 없음. 굴착기 창에서는 숨김
- **광맥 남은 양 막대**: 처음 매장량 대비 남은 양, Accent
- 막대는 행의 이름 오른쪽(왼쪽 180 비움) 아래에 높이 8로 붙고, 숫자는 그 위 원래 자리에 그대로 쓴다
- 광맥 창 굴착기 버튼: Send 노랑(Primary), Recall 빨강(Danger) — 예전 초록·적갈색 대신 테마 색
- **병목 알림**: 새 병목이 생기면 한 줄 알림("Bottleneck: Hauling — Ore waits in storage: add trucks or drivers", Panel 바탕 + 노랑 글자)과 Stats 버튼 오른쪽 위 빨간 "!" 표시. "!"는 Stats 창을 열거나 병목이 풀리면 사라진다. 같은 병목이 풀린 뒤 게임 시간 1시간 안에 다시 생기면 다시 알리지 않는다(`BottleneckAlert.QuietMinutes` = 60)
- **연료 없음 알림**: 장비가 연료가 떨어져 멈추면 빨간(Danger) 바탕 + 흰 글자 한 줄 "Basic Dump Truck is out of fuel — tap to refuel". 누르면 그 장비가 선택되어 장비 창이 열린다
- 알림은 실제 시간 6초 뒤 사라지고, 다른 알림과 같은 모양(1500 × 84)으로 그 위(y 328)에 뜬다. 새 알림이 오면 앞의 것을 바꿔 쓴다
- STEP 123-A부터 병목·연료 알림은 **모든 창 아래**에 그린다(상단 바 바로 앞 순서). 창이 열려 있으면 창이 알림을 가리고, 병목은 Stats의 "!"로 남는다

### 4.6 건설 화면 (STEP 123-A)
- 건설 메뉴: 큰 창 모양(패널·노란 줄·Title 제목·X 아이콘), 건물 카드는 PanelHeader 바탕 + 이름 Heading + 가격·크기·유지비 흐린 Body, **Place는 Primary(노랑) 96 높이**
- 설치 중 버튼 줄: Build Primary(노랑, 놓을 수 없으면 흐림), Rotate·Cancel Secondary(회색), 높이 110. 뒤에 반투명 Panel 띠(누름은 받지 않아 지도 끌기 그대로). 안내 글은 Heading 글꼴, 놓을 수 있으면 Money(초록), 없으면 Danger(빨강)
- 건물 창: 작은 정보 창 모양, Upgrade Primary, Move Secondary, **Demolish와 확인 Demolish는 Danger(빨강)**, Keep Secondary. 상태 글은 옮길 수 있으면 초록, 못 하면 흐린 글자
- 건설 메뉴가 열린 동안과 건물을 놓는 동안 개발용 버튼을 숨기고, 끝나면 숨긴 것만 돌려놓는다

### 4.7 방어·시설 화면 (STEP 123-B)
- 저장 막대(금 창고 채움, 분쇄기 투입구·결과물): **80% 미만 Money(초록), 80% 이상 Gold(노랑), 가득 Danger(빨강)** (`StorageFormat.Color`). 99.8%처럼 덜 찬 것은 노랑
- 경비원 체력 막대(이름·상태 아래 6 높이): **60% 이상 초록, 30~59% 노랑, 30% 미만 빨강** (`GuardFormat.HealthColor`)
- 경비 초소 창: 작은 정보 창 모양. 임금은 경비원 수 줄 오른쪽에 함께 써서("Guards 4 / 4 …… $120 / day each") 경비원 4명이 메뉴 버튼 위에 들어간다. Fire는 Danger 110 × 64(이름이 길어도 줄어들지 않음), Hire Primary, 확인 Fire Danger, Keep Secondary
- 경비 명령(Auto·Move·Retreat·Defend vault·Focus): **지금 고른 명령만 Primary(노랑), 나머지 Secondary(회색)**
- 금 창고 창: Sell·Sell all·Repair·Upgrade Primary, 상태·문 글은 테마 초록/빨강
- 분쇄기 창: 켜기/끄기·자동 요청 Secondary 96 높이, 운송 요청 줄의 Priority·Cancel 140 × 64(요청 3개여도 창이 화면 안), 상태 글 초록(작동)·노랑(대기)·빨강(멈춤)·흐림(꺼짐)
- 금 공장 창: 켜기/끄기 Secondary, Upgrade Primary, 상태 글 테마 색
- 습격 결과 창: OK Primary. 숫자만 색칠 — 잡은 수·되찾은 금은 초록, 도망친 수·도둑맞은 금·잃은 금은 빨강(0이면 색 없음). 문장은 그대로

### 4.8 튜토리얼 (STEP 126-A)
- 안내 상자: 위쪽 막대 바로 아래 왼쪽(24, -126), 900 × 160, Panel 색과 위쪽 노란 줄. 왼쪽 위 "1 / 8"은 Heading·Accent(노랑), 문장은 Body·Text(길면 글자가 줄어듦), 오른쪽 위 닫기 X(Close 88 × 88)
- 눌러야 할 메뉴 버튼(Hire·Shop·Build)에 두께 6의 노란(Accent) 틀, 버튼보다 사방 8 크게, 실제 시간으로 천천히 밝아졌다 흐려짐
- 한 단계를 끝내면 문장 자리에 "Done!"이 1.5초, 그동안 틀은 없음
- 큰 창(Hire·Crew·Shop·Build·Stats)이 열리면 상자를 숨김(창이 살짝 비쳐서 겹쳐 보이므로). 오른쪽 정보 창과는 겹치지 않음
- 통계 창 맨 아래 줄: 오른쪽부터 Effects · Sound · Music · Tutorial · Language(STEP 126-B)(Secondary 340 × 96, 간격 16). "Tutorial: On / Off / Done"

## 5. 패널(창)
- 바탕 Panel, 위 가장자리에 노란 줄 4, 안쪽 여백 24, 줄 간격 16
- 머리줄: 제목(Title) 왼쪽 + 닫기 버튼 오른쪽
- 항목 줄: 이름(Body, TextMuted) 왼쪽 + 값(Number, Text) 오른쪽 정렬
- 버튼은 맨 아래, 창 너비 가득
- 정보 창은 오른쪽 위(상단 바 아래 16), 큰 창(채용·상점 등)은 상단 바 아래 전체 + 바깥 여백 24 — STEP 121~123에서 맞춘다

## 6. 아이콘 (`UiIcon`, Google Material Symbols Outlined, Apache 2.0)
- 아이콘은 **글꼴의 글자 하나**로 그린다 → 글자처럼 테마 색을 입는다. 기본 크기 44
- 지금 있는 아이콘: Money · Time · Gold · Ore · Worker · Hire · Crew · Shop · Truck · Build · Stats · Settings · Close · Pause · Play · Faster · Warning · Fuel · Repair · Guard · Raid · Storage · Factory · Info · Delete · Rotate · Check · Add · Upgrade
- 새 아이콘: Material Symbols의 codepoints 목록에서 번호를 찾아 `UiIcon`에 추가 → 메뉴 **Set Up UI Theme** 다시 실행(아이콘 그림판에 추가됨)
- 아이콘만 있는 버튼은 쓰지 않는다(배속·닫기처럼 누구나 아는 것 제외) — 아이콘 + 글자

## 7. 화면 전환 (`UiPanelTransition`)
- 열기: **0.15초**, 흐렸다가 나타나며 96% → 100% 크기
- 닫기: **0.1초**, 흐려진 뒤 꺼짐. 닫히는 동안은 누를 수 없고, 코드에서는 바로 "닫힘"으로 본다
- 실제 시간 기준 — **일시정지·배속과 관계없이** 같은 속도

## 8. 안전 영역과 화면 비율
- 모든 UI는 `HUD/SafeArea`(SafeAreaFitter) 안에 둔다 → 카메라 구멍·둥근 모서리·제스처 막대를 피함
- 기준 화면 1920 × 1080, CanvasScaler는 **높이 맞춤**: 화면이 넓어지면 가로로 여유가 생기고 글자 크기는 그대로
- 21:9 같은 넓은 화면에서도 상단 바는 한 줄, 글자는 자동 크기로 줄어든다
- STEP 131: **16:9보다 좁은 화면**(16:10·4:3 태블릿)은 `CanvasAspectMatch`가 **너비 맞춤**으로 바꾼다 → 기준 너비 1920이 늘 들어가고 UI가 조금 작게 그려짐(배속 버튼이 화면 밖으로 나가지 않음). 16:9 이상은 그대로 높이 맞춤
- 상단 바 칸은 최소 너비를 둔다(오늘 생산량 160 — 가장 작은 글자 22에서 "+1,234.56 g today"가 들어감). 새 칸을 더하면 16:9(1920)에서 최소 너비 합이 넘치지 않는지 `MainHudSceneTests.TopBar_FitsA16x9Screen…`로 확인

## 9. 테마 적용 방법 (개발용)
- 부품: `ThemedText`(글자 단계·색) · `ThemedImage`(바탕 색) · `ThemedButton`(버튼 종류) · `ThemedIcon`(아이콘) · `UiPanelTransition`(창 열기/닫기) — 모두 `Assets/_Game/UI/Theme`
- Unity 메뉴 **Tools > Gold Mine Frontier > Set Up UI Theme**(TestMine을 연 채): 글꼴 3개·테마 파일을 만들고 샘플 화면(상단 바·연료 탱크 창)에 부품을 붙임. 다시 눌러도 바뀌는 것 없음
- STEP 120: 상단 바·연료 탱크 창 / STEP 121: 오늘 생산량·메뉴 버튼 5개·알림·경고 띠 / STEP 122-A: 채용 창·Crew 창(목록 막대·정렬·상세 막대·확인 창)·광부 선택 창(`WorkerUiSetup`, Set Up UI Theme이 함께 실행). 나머지 창은 122-B(장비·경영 창)·123(건설·전투 창)에서 같은 방법으로 바꾼다
