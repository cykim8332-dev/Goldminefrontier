# PROJECT_STRUCTURE — 폴더 구조와 시스템 책임

> 폴더·클래스·시스템이 바뀌면 이 문서를 갱신한다. 시스템 의존 관계는 STEP 021, 네임스페이스·Assembly Definition은 STEP 022에서 확정한다.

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
│  ├─ Mining/        광맥, 매장량, 품위, 경도, 채굴
│  ├─ Workers/       광부 채용, 능력치, 급여, 경험치, 피로도
│  ├─ Vehicles/      덤프트럭, 채굴 장비
│  ├─ Logistics/     운송 경로, 상차·하차
│  ├─ Processing/    쇄석기, 금 가공
│  ├─ Economy/       중앙 자금·재고, 판매, 급여(중복 지출 방지)
│  ├─ Construction/  그리드 배치, 도로, 철거, 업그레이드
│  ├─ Combat/        경비원·도둑 전투, 명령
│  ├─ AI/            유닛 판단과 이동
│  ├─ Raid/          도둑 습격, 도난·회수
│  ├─ Online/        주간 랭킹, 서버 검증(MVP 이후)
│  ├─ Save/          JSON 저장·불러오기
│  ├─ UI/            화면, HUD, 팝업, 안전 영역
│  ├─ Art/           모델, 텍스처, 머티리얼, 애니메이션
│  ├─ Audio/         음악, 효과음
│  ├─ Prefabs/       재사용 프리팹
│  ├─ Scenes/        게임 장면 (현재 SampleScene — 빌드 목록 유일 장면)
│  ├─ Editor/        에디터 전용 도구(빌드 미포함)
│  └─ Tests/         자동 테스트
│     ├─ EditMode/   GoldMineFrontier.Tests.EditMode.asmdef (에디터 전용) · ProjectSetupTests.cs
│     └─ PlayMode/   GoldMineFrontier.Tests.PlayMode.asmdef · PlayModeSmokeTests.cs
├─ DropBearGames/ClaudeCodeForUnity/   ← 서드파티 에디터 도구(수정하지 않음)
├─ Settings/                           ← URP 렌더 파이프라인 에셋(Mobile_RPAsset, PC_RPAsset 등)
├─ InputSystem_Actions.inputactions    ← Input System 기본 액션
└─ AssistantCustomInstructions.txt     ← Unity AI Assistant용(비어 있음)
```
각 `_Game` 하위 폴더에는 역할을 적은 `README.md`가 있다(빈 폴더도 Git에 보존).

## 3. 주요 클래스
아직 게임 코드 없음. (STEP 023 게임 초기화 시스템부터 추가 예정)

| 클래스 | 위치 | 책임 | 추가 단계 |
|---|---|---|---|
| ProjectSetupTests (테스트) | Assets/_Game/Tests/EditMode | 패키지명·IL2CPP/ARM64·SDK 36/25·가로 전용·빌드 장면·Input System 전용 설정 감시 | STEP 019 |
| PlayModeSmokeTests (테스트) | Assets/_Game/Tests/PlayMode | 프레임 진행, 메인 장면 로드·카메라·조명 존재 확인 | STEP 019 |

> 테스트 어셈블리 이름 `GoldMineFrontier.Tests.*`는 임시. 게임 코드 네임스페이스·Assembly Definition은 STEP 022에서 확정(KI-015).

## 4. 시스템 의존 관계 (초안, STEP 021에서 확정)
- Core는 다른 게임 모듈을 참조하지 않는다(최하위).
- 모든 자금 변경 → Economy, 모든 자원 변경 → Economy(Inventory)를 통해서만.
- UI는 게임 로직을 읽고 명령만 보낸다(게임 로직이 UI를 참조하지 않음).
- Save는 각 시스템의 런타임 데이터를 직렬화한다. Online은 MVP 이후.

## 5. 장면 (Scenes)
| 장면 | 경로 | 빌드 포함 | 용도 |
|---|---|---|---|
| SampleScene | Assets/_Game/Scenes/SampleScene.unity | O (index 0) | 카메라·조명·볼륨 + 임시 물체 묶음 `STEP020_TestObjects`(TestGround 평면 30m, TestCube 2m). 실기기 렌더링 확인용 — STEP 029 테스트 광산 장면 제작 시 정리 |
