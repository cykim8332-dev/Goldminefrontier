# DEVELOPMENT_LOG — 개발 일지

> 단계가 끝날 때마다 맨 아래에 추가한다. 형식: 완료 단계 / 날짜 / 구현·변경 내용 / 테스트 결과(통과·실패·미실행) / Git 커밋 / 다음 작업.
> STEP 001~015 기록은 MASTER_PLAN_150.md의 진행 표에서 옮겼다(2026-12-06). 커밋 번호는 Git 저장소 생성(STEP 017) 이후 단계만 있다.

## STEP 001 — COMPLETED (2026-12-01)

PC 환경 분석 완료. C: 여유 공간 부족(약 15GB), 프로젝트 D: HDD, Unity 6000.0.28f1 보안 패치 필요(STEP 003), Git 사용자 정보 미설정(STEP 009). 테스트 기기는 STEP 010 전까지 준비

## STEP 002 — COMPLETED (2026-12-01)

Unity Hub 3.20.1 실행 중, Unity Personal 라이선스 활성(Editor 로그에서 인증 성공 확인). 출시 전 Personal 이용 조건(매출·투자 한도) 공식 문서 재확인 필요

## STEP 003 — COMPLETED (2026-12-01)

Unity 6000.3.29f1 (6.3 LTS, CVE-2025-59489 패치 포함) 설치 및 프로젝트 업그레이드. Android SDK 34~37/Build-tools 36, NDK 27.2, OpenJDK 17.0.21. 2021 에디터 4개 삭제로 C: 여유 54.4GB. 백업: D:\user\Goldminefrontier_backups\...before-upgrade_2026-12-01.zip. 컴파일 오류 0, 경고: ClaudeCodeForUnity 구식 API(CS0618, 동작 무관), Input Manager 사용 중단 예정 안내(입력 설정 단계에서 Input System 전용으로 정리). MCP for Unity 10.3.0 정상 재연결(패키지가 git #main 추종 → 추후 버전 고정 검토). 이전 테스트용 Ground/RedPillar와 RedPillar.mat는 저장되지 않아 없음(계획 무관). Windows Graphics API는 DX11 유지(Android 무관)| 2026-12-01

## STEP 004 — COMPLETED (2026-12-01)

활성 플랫폼 Windows→Android 전환, Target API 36 고정(Google Play 2026-08-31 요구 기준, 출시 전 37 재검토), Min API 25 유지, IL2CPP/ARM64. 테스트 APK(개발 빌드, 빈 SampleScene) 빌드 성공: Builds/Android/step004_test.apk 52MB, 약 25분(첫 IL2CPP 빌드, HDD). aapt2 검증: targetSdk 36, compileSdk 36, arm64-v8a. 미결: Active Input Handling=Both가 Android 미지원 경고 → Input System 전용 전환 필요(승인 대기). 패키지 이름이 템플릿 기본값(출시 설정 단계에서 결정). Builds/ 폴더는 STEP 017 .gitignore에 포함할 것. 기기 설치 테스트는 STEP 010| 2026-12-01

## (추가 정리) — COMPLETED (2026-12-01)

사용자 승인(A안): Active Input Handling Both(2)→Input System Package만(1). 재시작 후 적용 확인, 콘솔 오류 0. 레거시 Input 사용 코드는 ClaudeCodeForUnity UserActivityMonitor.cs 1곳(예외 처리로 자동 비활성, 안전). 빌드 시 경고 창 미표시는 다음 빌드에서 확인 예정| 2026-12-01

## STEP 005 — COMPLETED (2026-12-01)

코드 편집기 VS Code로 통일(사용자 승인). VS Code Unity 확장 visualstudiotoolsforunity.vstuc 1.3.2 설치, C# Dev Kit 3.40 / C# 2.160 기존. Unity External Script Editor = VS Code (Visual Studio Editor 패키지 2.0.26), .sln/.csproj 생성 확인. 테스트 스크립트로 검증: Unity 더블클릭→VS Code 열림 OK, 자동 완성 OK, 오류 빨간 밑줄 OK(사용자 확인), VS Code 진단 0건. 테스트 파일 삭제 후 재컴파일 오류 0. VS 2022는 유지(Unity 워크로드 미설치)| 2026-12-01

## STEP 006 — COMPLETED (2026-12-01)

Claude Code CLI 2.1.332 (native 설치, 자동 업데이트 on, PATH 등록). claude doctor: 설치 문제 없음, API/로그인 서버 연결 정상. 로그인: claude.ai 계정, Pro 요금제. VS Code 확장에서도 사용 중. 현재 모델 Opus 5.5. 사용량은 Pro 한도 내(세션 중 /usage로 확인). 추가 과금(Extra usage)은 사용자 승인 없이 켜지 않음| 2026-12-01

## STEP 007 — COMPLETED (2026-12-01)

프로젝트 권한 파일 .claude/settings.json 생성(사용자 승인, 3번 '프로젝트 밖 쓰기 차단'은 제외). ask: 삭제(rm/Remove-Item/del), git reset --hard, git clean, git checkout --, git push --force/-f (Bash·PowerShell 모두). deny 읽기: .env, .env.*, *.keystore, *.jks, credentials*.json. JSON 문법 검증 OK, 테스트 파일 삭제 시 확인 창 표시됨(사용자 확인) → 통과. 기본 모드는 auto 유지, Unity MCP는 settings.local.json에서 unity만 승인. 원격 제어(Remote Control)는 시작 시 자동 켜짐 상태 유지| 2026-12-01

## STEP 008 — COMPLETED (2026-12-02)

터미널 기본 실습(VS Code 통합 터미널, PowerShell): pwd, cd 경로, ls, cd 하위폴더, cd .., claude --version, claude 실행, /exit 종료 — 사용자 직접 수행 8/8 OK(자가 보고). Tab 자동완성, ↑ 이전 명령, Ctrl+C 중단, cls 안내. 위험 명령 구분표 제공(Remove-Item/rm/del, format/diskpart, git reset --hard/clean/push --force, 출처 불명 irm

## STEP 009 — COMPLETED (2026-12-02)

Git 2.56.1 + LFS 3.8.1 확인. 전역 설정: user.name=CY Kim, user.email=로컬 전용 가짜 주소(goldminedev@users.noreply.local, 원격 연결 시 GitHub noreply로 교체 예정), init.defaultBranch=main, core.longpaths=true. git config --global --list로 적용 확인. GitHub CLI(gh) 미설치(STEP 018 원격 저장소 검토 때 판단)| 2026-12-02

## STEP 017 — COMPLETED (2026-12-02)

(승인된 순서 변경: STEP 009 직후 진행) Unity 설정 확인: Visible Meta Files, Force Text. .gitignore(Library/Temp/Obj/Logs/UserSettings/.utmp/Builds, APK/AAB, IDE 생성 파일, VisualScripting UnitOptions.db 32MB, 비밀 파일 .env/keystore/jks/credentials/pem/p12, .claude/settings.local.json) + .gitattributes(텍스트 정규화, 이미지·모델·오디오·영상·폰트·PDF·ZIP은 Git LFS). git init(main) + LFS 로컬 설치, 첫 커밋 d1ef731(205 파일, 약 310KB). 검증: 금지 경로/비밀 파일 미포함, 비밀 문자열 스캔 오탐 3건(빈 필드·주석)만, LFS 추적 2건(PDF, PNG) 확인, 커밋 후 git status 깨끗| 2026-12-02

- Git: `d1ef731`

## STEP 011 — COMPLETED (2026-12-02)

새로 만들지 않고 기존 프로젝트로 검증(URP Blank 템플릿 기반). 이름 Goldminefrontier, 경로 D:\user\Goldminefrontier(HDD, STEP 001 기록), 렌더 파이프라인 URP(PC_RPAsset, 모바일 품질은 STEP 013). SampleScene 플레이 모드 진입·종료 정상, 콘솔 오류/경고 0. 참고: 에디터 창이 비활성 상태라 프레임이 거의 진행되지 않음(Unity 백그라운드 절전) → 육안 실행 확인은 STEP 012 실습에서. 회사명 DefaultCompany(STEP 013에서 설정)| 2026-12-02

- Git: `a96d014`

## STEP 012 — COMPLETED (2026-12-02)

에디터 창(Hierarchy/Scene/Game/Inspector/Project/Console)과 GameObject/Component/Prefab 개념 설명. 사용자 실습: Plane 생성, Cube 생성·이름 변경(PracticeCube), Position Y=3·Scale 2, Rigidbody 추가, Play로 낙하 확인, Prefab 생성 및 인스턴스 추가 — 사용자 OK + MCP로 장면 상태 검증(PracticeCube pos y3 scale2 Rigidbody, Prefab 인스턴스 2개). 정리: 저장 안 한 장면 다시 불러오기(원래 3개 오브젝트), Prefab 파일 삭제(삭제 확인 창 승인), 콘솔 오류 0, git 변경 없음. STEP 011 미실행 항목(육안 실행)도 이 실습에서 확인| 2026-12-02

- Git: `cb1ac80`

## STEP 013 — COMPLETED (2026-12-02)

(사용자 결정) 회사명 CY Kim, 앱 식별자 com.cykim.goldminefrontier(출시 후 변경 불가), 표시 이름 Gold Mine Frontier(Windows 경로 문제로 콜론 제외). 화면: 자동 회전 가로 좌/우만 허용(세로 금지). 기존 유지: Android 품질=Mobile(Mobile_RPAsset), Vulkan+GLES3, 최대 화면비 2.4, 안전 영역 밖 렌더링 on(→UI 단계에서 Safe Area 처리 필수), 버전 0.1.0/코드 1. 프레임 목표 30FPS는 설정 항목이 없어 Core 부트스트랩 스크립트에서 Application.targetFrameRate=30으로 적용 예정. 검증 APK(step013_test.apk, 개발 빌드, 약 7분): package com.cykim.goldminefrontier, label Gold Mine Frontier, targetSdk 36, minSdk 25, screenOrientation=userLandscape(11), appCategory=game(Android 16 대화면 강제 회전 예외 대상). 빌드가 경고 창 없이 끝나 입력 방식 경고 해소 확인| 2026-12-02

- Git: `7167546`

## STEP 010 — COMPLETED (2026-12-06)

(보류 후 기기 준비되어 진행) 개발자 옵션·USB 디버깅 켜고 USB 연결, 'adb devices'에서 device 상태 인식(드라이버 추가 설치 불필요). 테스트 기기: Galaxy A52s 5G (SM-A528N, 한국판), Android 14 / API 34, 보안 패치 2025-09-01(업데이트 종료, 테스트 전용), SoC Snapdragon 778G(SM7325), arm64-v8a, RAM 약 6GB, 저장 106GB 중 96GB 여유, 화면 1080x2400(20:9, 약 2.22:1) 450dpi, OpenGL ES 3.2, Vulkan 1.1, 배터리 상태 양호(연결 시 70%, 23.8°C). 프로젝트 minSdk 25 ≤ 34 호환, ARM64 일치. 앱 설치·실행은 STEP 019/020 범위| 2026-12-06

- Git: `b6d486f`

## STEP 014 — COMPLETED (2026-12-06)

Assets/_Game 아래 기능 폴더 21개(Core, Data, Mining, Workers, Vehicles, Logistics, Processing, Economy, Construction, Combat, AI, Raid, Online, Save, UI, Art, Audio, Prefabs, Scenes, Editor, Tests) + 각 README.md(영/한 역할 설명, 빈 폴더도 Git 보존). (사용자 결정) SampleScene을 Assets/_Game/Scenes로 이동(GUID 유지, 빌드 장면 목록 파일 경로도 갱신 확인). (사용자 결정) 템플릿 정리: TutorialInfo, Readme.asset, 빈 폴더 _Recovery/Materials/Scenes 삭제(확인 창 승인). Unity 인식 폴더 21·README 22, 재컴파일 후 콘솔 오류/경고 0. 서드파티(DropBearGames), Settings(URP 에셋), InputSystem_Actions는 기존 위치 유지| 2026-12-06

- Git: `561343f`

## STEP 015 — COMPLETED (2026-12-06)

패키지 점검·기록(Unity 6000.3.29f1). 직접 의존: MCP for Unity 10.3.0(git, 커밋 81542a7e로 고정 — 사용자 승인, 서버 mcpforunityserver==10.3.0과 일치), AI Inference 2.6.1, AI Navigation 2.0.16(NavMesh, 유닛 이동에 필요), Version Control(collab-proxy) 2.14.0, Rider 3.1.0, Visual Studio Editor 2.0.26(VS Code 연동), Input System 1.20.1, Multiplayer Center 1.0.1, URP 17.3.0, Test Framework 1.6.0, Timeline 1.8.13, uGUI 2.0.0. 간접: Burst 1.8.31, Collections 2.7.1, Mathematics 1.3.3, Newtonsoft Json 3.2.2, Shader Graph 17.3.0, App UI 2.3.1 등. (사용자 결정) Visual Scripting 1.9.13만 제거 → Unity가 Assets/Unity.VisualScripting.Generated(32MB 자동생성)도 정리. AI Inference·Version Control·Multiplayer Center·Rider는 유지(미사용, 추후 재검토 가능). 의존성 검사: 제거 대상에 의존하는 패키지/에셋 없음. 결과: 콘솔 오류 0, 경고는 기존 ClaudeCodeForUnity CS0618 4건뿐, MCP 연결 유지. 상세 목록은 STEP 016 DEPENDENCIES.md로 이관| 2026-12-06

- Git: `2d9cfc0`


## STEP 016 — COMPLETED (2026-12-06)

원본 계획(MASTER_PLAN_150.md)을 PART G 기준 역할별 문서 10개로 분리: CLAUDE.md(세션 시작 절차·절대 규칙 요약·완료 조건·환경 정보), GAME_DESIGN.md(PART D·E), ROADMAP.md(150단계 상태표·계획 변경 기록·마일스톤, 상세는 원문 참조), DEVELOPMENT_RULES.md(규칙 1~68·작업 형식·오류 대응 + 프로젝트 결정), PROJECT_STRUCTURE.md(폴더·장면·의존 관계 초안), DEVELOPMENT_LOG.md(STEP 001~015 기록을 진행 표에서 스크립트로 이전 17건), KNOWN_ISSUES.md(미해결 11·해결 3), ART_GUIDE.md(방향·임시 기준, 수치는 STEP 030/111), TEST_PLAN.md(PART F·도구·실기기 기준), DEPENDENCIES.md(엔진·Android 도구·패키지·도구·서비스 비용). MASTER_PLAN_150.md는 원문 보존용으로 두고 진행 상태·변경 기록 섹션은 새 문서로 안내하도록 변경. 테스트: 10개 파일 존재 통과, 문서 간 참조 파일명 누락 0 통과, ROADMAP 150단계·완료 16→17 표시 통과, 새 세션에서 상태 파악 실제 확인은 미실행(개발자가 새 세션에서 확인 예정).

## STEP 018 — COMPLETED (2026-12-06)

백업·복구 체계. (사용자 결정) 원격 백업 = GitHub 비공개 저장소(Free) `cykim8332-dev/Goldminefrontier`, remote `origin`, main 추적. 전역 git 이메일을 GitHub noreply 주소로 교체(KI-006 해결). 첫 push는 Claude 환경이 로그인 창을 못 띄워(GCM_INTERACTIVE=never) 실패 → 개발자가 VS Code 터미널에서 `git push -u origin main` 직접 실행해 로그인(KI-013). `.claude/settings.json` 확인 규칙에 `git restore*` 추가.
테스트: 비밀 파일 제외(.env·keystore·jks·credentials·settings.local·Library·Builds) `git check-ignore` 통과 / 수정한 파일 `git restore` 복구 통과 / 삭제한 파일 복구 통과 / `git bundle` 검증·복원은 코드·기록 통과지만 LFS 파일 미포함 확인(KI-012) / 로컬 bare 저장소 백업→복원 시 LFS 포함 통과 / GitHub origin/main = 로컬 HEAD(cae11b2) 일치 통과 / GitHub에서 새로 clone: 커밋 9개, LFS PDF 259,523바이트 실제 내용, 변경 0, .env·Library 없음 통과 / `git restore` 확인 창 표시는 이번 세션에서 미작동(KI-014, 다음 세션 재확인).
- Git: 이 단계 커밋(`git log --grep "STEP 018"`), GitHub에 push
- 다음 작업: STEP 019 자동 검사 및 테스트 환경

## STEP 019 — COMPLETED (2026-12-06)

자동 검사·테스트 환경 구성. Assets/_Game/Tests/EditMode(GoldMineFrontier.Tests.EditMode.asmdef, 에디터 전용) + ProjectSetupTests 7개: 테스트 동작, Android 패키지명, IL2CPP+ARM64, targetSdk 36·minSdk 25, 가로 전용, 빌드 장면 목록, Input System 전용(activeInputHandler: 1). Assets/_Game/Tests/PlayMode(GoldMineFrontier.Tests.PlayMode.asmdef) + PlayModeSmokeTests 2개: 프레임 진행, SampleScene 로드 시 카메라·조명 존재. 두 어셈블리 UNITY_INCLUDE_TESTS 조건(빌드 미포함). 사용한 API는 설치된 Unity에서 실행해 존재·현재값 확인 후 작성. TEST_PLAN.md 6절에 실행 방법(MCP·Test Runner 메뉴·명령줄 참고)과 로그 위치 정리.
테스트: 컴파일 오류·경고 0(기존 KI-001 경고 외) 통과 / EditMode 7/7 통과 / PlayMode 2/2 통과(창 비활성 상태) / 실패 감지: 기대값을 일부러 틀리게 → "Expected 5 But was 4" 실패 표시 확인 후 원복, 재실행 7/7 통과 / 명령줄(-batchmode -runTests) 실행은 에디터가 열려 있어 미실행(문서화만).
발견: MCP PlayMode 테스트가 EditorSettings의 Enter Play Mode Options를 일시 변경 → 파일에 남음 → 메모리의 원래값으로 SaveAssets 하여 복원(KI-016). EditorSettings.asset에는 Unity 자동 형식 갱신(serializedVersion 13→15, 기본값 필드 2개 추가)만 남아 함께 커밋. 게임 코드 asmdef 부재로 테스트가 게임 코드를 참조 못 함 → STEP 022(KI-015).
- Git: 이 단계 커밋(`git log --grep "STEP 019"`), GitHub push
- 다음 작업: STEP 020 최초 Android 빌드(실기기 설치·실행)

## STEP 020 — COMPLETED (2026-12-06)

최초 실기기 실행. 테스트 장면: SampleScene에 임시 묶음 STEP020_TestObjects(TestGround 평면 3배, TestCube 2m·45° 회전, URP Lit 재질 확인) 추가 후 저장. Android 개발 빌드 Builds/Android/step020_dev.apk(53MB, 377초) → aapt2: com.cykim.goldminefrontier 0.1.0, minSdk 25/targetSdk 36, arm64-v8a, debuggable, screenOrientation=11(가로) → Galaxy A52s에 adb 설치(35초).
테스트: 실행 통과(콜드 0.68초, Vulkan Adreno 642L, Unity 오류 0) / 가로 화면 통과(2400×1080, ROTATION_90) / 렌더링 통과(스크린샷: 큐브·바닥·하늘·그림자·Development Build 표시) / FPS 30.1 안정 3회 / 메모리 PSS 약 270→295MB / 온도 22.5→24.8°C / 홈→복귀 통과(HOT 0.07초, 같은 프로세스, onPause·onResume 정상) / 종료 통과(프로세스 종료, crash 버퍼 0) / 개발자 실기기 직접 확인 통과(아이콘 실행·가로 유지·최근 앱에서 종료). 성능 기준선은 TEST_PLAN.md 7절.
참고: 첫 실행 시 삼성 전체 화면 안내가 한 번 표시됨(정상). 큐브 면의 작은 그림자 얼룩 → KI-017.
- Git: 이 단계 커밋(`git log --grep "STEP 020"`), GitHub push
- 다음 작업: STEP 021 전체 시스템 의존 관계 설계 (PHASE 03 시작)
빌드 부수 변경: ProjectSettings.asset preloadedAssets에 InputSystem_Actions가 빌드 직후 임시 추가(KI-018) — 처음 커밋(31dff6f)에 들어갔으나 회귀 테스트 후 Unity가 제거한 원래 상태([])로 후속 커밋에서 되돌림. 회귀 테스트: EditMode 7/7, PlayMode 2/2 통과(장면 변경 후). EditorSettings 임시 변경(KI-016)은 SaveAssets로 원복.

## STEP 021 — COMPLETED (2026-12-06)

전체 시스템 의존 관계 설계(문서). PROJECT_STRUCTURE.md 4절을 초안에서 확정본으로 교체: 4.1 계층 L0 Core → L1 Data·AI·Input → L2 Economy(Wallet·Inventory·Transfer) → L3a Mining·Vehicles·Processing·Combat → L3b Workers·Logistics·Raid → L3c Construction → L4 Save·통계·Online → L5 UI. 4.2 모듈 17개의 책임·허용 참조·금지 참조 표. 4.3 광석→금 생산 흐름(모든 저장소는 Economy 재고, 이동은 Transfer 거래). 4.4 연결 규칙 9개(아래로만 직접 참조·위로는 이벤트, 개체는 고유 ID로 참조, 자금·자원은 Economy에서만, 설정/상태 분리, Core 게임 시간만 사용, 게임 로직의 UI·입력 코드 사용 금지·순수 C# 계산, 이벤트 해제, Online 실패 격리). 4.5 MVP 모듈 범위(Online은 STEP 134 이후). CLAUDE.md 절대 규칙 11 추가(코드 작성 전 4절 확인).
설계 결정: Save는 Core의 ISaveable만 다뤄 도메인을 몰라도 됨 / Construction은 시설을 각 도메인에 등록하는 상위 조정자 / AI는 공용 이동·상태 머신 도구(구체 행동은 각 도메인) / Input 폴더는 STEP 032, 경영 통계 위치는 STEP 088에서 확정.
테스트: 허용 참조 표를 스크립트로 검사 — 아래층 위반 0 / 위상 정렬 17/17(순환 없음) / UI·Online에 의존하는 도메인 0 통과. 문서 간 참조(규칙 32·33, STEP 024·025·026·028·037·038·040·042·043·050·084·088·134) 확인.
- Git: 이 단계 커밋(`git log --grep "STEP 021"`), GitHub push
- 다음 작업: STEP 022 네임스페이스 및 코드 규격(Assembly Definition으로 4절 규칙을 컴파일 단계에서 강제)

## STEP 022 — COMPLETED (2026-12-06)

네임스페이스·코드 규격 확정. DEVELOPMENT_RULES.md 2.1: 네임스페이스 `GoldMineFrontier.<모듈>`, 이름 규칙 표(PascalCase, `_camelCase` private 필드, `[SerializeField] private`, `I` 인터페이스, `On` 이벤트, `Try` 실패 가능 작업, `...Definition`/`...State`), 파일명=공개 타입, 접근 제한자(private 기본·internal·public 최소, 상태는 읽기 전용 프로퍼티), 주석(public API 영어 summary + 한국어 한 줄 허용, TEMP 표기). Assembly Definition 16개 생성: 코드 모듈 15개(참조 = PROJECT_STRUCTURE 4.2 표, AI→Unity.AI.Navigation, UI→UnityEngine.UI·Unity.TextMeshPro·Unity.InputSystem) + Editor(에디터 전용). 테스트 asmdef 2개가 게임 모듈 15개 참조(KI-015 해결). Input(STEP 032)·경영 통계(STEP 088)는 해당 단계에서 추가. ArchitectureTests(EditMode) 4개 추가: asmdef 존재·이름 / 참조 표 준수 / UI 전용 어셈블리는 UI만 / `_Game` 스크립트 네임스페이스. 패키지 어셈블리 이름은 설치본 asmdef에서 확인.
테스트: 컴파일 오류 0 / EditMode 11/11(기존 7 + 신규 4) / PlayMode 2/2 / 강제 확인: 임시 파일로 Mining→Workers 참조 시 CS0234 오류 1건(차단 확인), 금지 줄 제거 후 Workers→Mining 참조는 컴파일·로드 성공(허용 확인) → 임시 파일 2개(.meta 포함) 삭제(확인 창 승인) 후 오류 0 / EditorSettings 임시 변경(KI-016) SaveAssets로 원복.
- Git: 이 단계 커밋(`git log --grep "STEP 022"`), GitHub push
- 다음 작업: STEP 023 게임 초기화 시스템(Core 부트스트랩, 30FPS 설정 — KI-002)

## STEP 023 — COMPLETED (2026-12-06)

게임 초기화 시스템(첫 게임 코드, 모듈 Core). IGameSystem(SystemName·InitOrder·Initialize·Shutdown), SystemInitOrder(계층별 시작 번호), SystemInitializer(순수 C#: null·같은 타입·같은 번호 사전 거부, 순서대로 시작, 실패 시 이미 시작된 시스템 역순 종료 후 Failed·이유·예외 보관, 종료는 역순, 중복 초기화 거부), GameBootstrap(MonoBehaviour, DefaultExecutionOrder -10000: 단일 인스턴스, 중복은 경고 후 Destroy, 루트로 옮겨 DontDestroyOnLoad, targetFrameRate 30·vSyncCount 0, 자식 IGameSystem 수집·시작, 실패 시 LogError+LogException(숨기지 않음), OnDestroy에서 ShutdownAll, SubsystemRegistration에서 정적값 리셋). SampleScene 맨 위에 GameBootstrap 배치. 사용 API는 설치본에서 실행해 확인.
테스트: 컴파일 오류 0 / EditMode 19/19(신규 SystemInitializerTests 8: 순서·역순 종료, 빈 목록, 실패 시 되돌리기, 같은 타입·같은 번호·null 거부, 2회 초기화 거부, 종료 2회 안전) / PlayMode 5/5(신규 GameBootstrapTests 3: 장면 시작 시 Ready·30FPS, 장면 재로드 후에도 1개 유지·원본 생존, 실행 중 추가 생성분 제거) / ArchitectureTests(네임스페이스·참조) 통과 / 실기기 30FPS 재측정은 미실행(STEP 020에서 기본 30 확인, 다음 실기기 테스트 STEP 036). KI-002 해결, KI-019(재로드 시 중복 제거 경고, 정보) 추가.
- Git: 이 단계 커밋(`git log --grep "STEP 023"`), GitHub push
- 다음 작업: STEP 024 공통 고유 ID 시스템

## STEP 024 — COMPLETED (2026-12-06)

공통 고유 ID 시스템(Core). EntityKind(Worker·Equipment·OreVein·Building·Transaction·Storage·OreBatch·Guard·Thief, 번호 고정), GameId(종류+long, 0/None=없음, IEquatable·해시·ToString "Worker#12", JsonUtility 직렬화), IdGenerator(종류별 1부터, 재사용 없음, EnsureIssued로 불러온 ID보다 카운터 올림, CaptureState/TryRestoreState — 음수·중복 종류·알 수 없는 종류·null 거부 시 기존 값 유지), IdGeneratorSaveData, IdValidator(중복·무효 ID 검사). GameBootstrap.Ids로 게임 전체 단일 발급기 제공(시스템 시작 전 생성, 장면 전환 후에도 유지). 규칙 추가: `...SaveData` 저장 전용 클래스는 public 소문자 필드 허용, UnityEngine 타입과 이름 충돌 금지.
문제·해결: 처음 이름 EntityId가 Unity 6.3의 UnityEngine.EntityId와 충돌(CS0104 3건) → 설치본 Unity 공개 타입 검색으로 충돌 이름 확인 후 GameId로 변경, Unity가 만든 .meta도 이름 변경(GUID 유지). 재발 방지로 ArchitectureTests에 UnityEngine 타입명 충돌 검사 추가(EntityId는 잡고 GameId는 통과함을 확인).
테스트: 컴파일 오류 0 / EditMode 32/32(신규 IdSystemTests 12: 1부터·종류별 독립, None 발급 거부, 종류 다르면 다른 ID, None/0/음수 무효, 10만 개 중복 없음, JSON 왕복 저장·복원 후 이어서 발급, GameId JSON 왕복, EnsureIssued 충돌 방지, 무효 ID 등록 거부, 잘못된 복원 데이터 거부·값 유지, 중복·무효 검사, 종류 번호 고정 + 이름 충돌 검사 1) / PlayMode 6/6(신규: 장면 재로드 후에도 같은 발급기로 번호 이어짐) / PlayMode 중 MCP 연결 일시 끊김 → 재시도로 결과 수신(KI-020).
- Git: 이 단계 커밋(`git log --grep "STEP 024"`), GitHub push
- 다음 작업: STEP 025 정적 설정 데이터 구조(ScriptableObject)

## STEP 025 — COMPLETED (2026-12-06)

정적 설정 데이터 구조(Data 모듈). GameDefinition(추상 ScriptableObject: DefinitionId `종류.이름` 형식 검사, DisplayName, Validate() 오류 목록, OnValidate에서 Inspector 수정 즉시 경고 — 값을 몰래 고치지 않음), DefinitionChecks(양수·0 이상·범위·최소≤최대), IntRange. 설정 카드 5종: OreVeinDefinition(매장량·품위 g/t·경도·난이도·최대 인원), WorkerTypeDefinition(능력치 4종 0~100 생성 범위·일급 범위·채용비), EquipmentDefinition(+EquipmentCategory 굴착기/덤프트럭: 가격·속도·적재량·연료·내구도·유지비·필요 기술력, 트럭은 적재량>0), BuildingDefinition(+BuildingCategory 금 창고/광석 저장소/쇄석기/금 가공/경비 초소: 건설비·점유 칸 1~20·운영비·저장 용량(창고류>0)·최대 업그레이드), EconomyDefinition(시작·최대 자금, 금 g당 가격, 회수율 0~1). 모두 CreateAssetMenu(Create > Gold Mine Frontier), Inspector Min/Range·툴팁. Editor: DefinitionAudit 메뉴(Tools > Gold Mine Frontier > Validate All Definitions) — 전체 값 검사 + 키 중복. MVP 임시 카드 6개(Data/Configs: vein.test_a 800t·4g/t·경도3, vein.test_b 500t·9g/t·경도6, worker.rookie, equipment.dump_truck_basic 10t, building.gold_vault_basic 5000g, economy.default 시작 10000·금 60/g·회수율 0.9). Data/README.md에 개발자용 사용법. EditMode 테스트 asmdef에 GoldMineFrontier.Editor 참조 추가.
테스트: 컴파일 오류 0 / 메뉴 실행 "All 6 definitions are valid." / EditMode 46/46(신규 DefinitionTests 14: 기본값 유효, 잘못된 키 4가지·빈 이름, 광맥·광부·장비·건물·경제 잘못된 값 보고, 굴착기 적재량 0 허용, 키 중복 검출, 프로젝트 전체 카드 유효·6개 이상) / PlayMode 6/6 / EditorSettings 원복(KI-016).
- Git: 이 단계 커밋(`git log --grep "STEP 025"`), GitHub push
- 다음 작업: STEP 026 런타임 데이터 구조(설정과 현재 상태 분리)

## STEP 026 — COMPLETED (2026-12-06)

런타임 데이터 구조(설정과 현재 상태 분리). Core: EntityState(추상, Id 유효·DefinitionId 필수), EntityRegistry<TState>(종류 고정, TryAdd에서 null·종류 불일치·중복·삭제된 번호 재등록 거부, Remove/TryGet/Contains, ID 순 반복, Added/Removed 이벤트는 실제 변경 시 1회). Data: DefinitionCatalog(키→카드, 타입 확인, 빈 항목·키 없음·중복 거부). PROJECT_STRUCTURE 4.6에 런타임 데이터 규칙(설정 읽기 전용, State = Id + DefinitionId + 바뀌는 값, 도메인이 Registry 소유, 생성·제거 순서, 작업 배정은 ID로 기록, 저장 시 키·ID로 재연결, 도메인별 실제 State는 040·042·046·052·069·090·098 단계) 추가. 도메인 State는 이번 단계에서 만들지 않음(각 기능 단계 범위).
테스트: 컴파일 오류 0 / EditMode 58/58(신규 RuntimeDataTests 12: 실제 Vein_TestA 카드로 상태 생성 후 매장량 150t 차감 → 카드 800t 유지·수정 표시 없음, 같은 카드의 두 상태 독립, 모든 카드 클래스 공개 필드·공개 setter 없음, State 생성 조건, Registry 추가·조회·제거·삭제 후 조회 실패, null·중복·종류 불일치·번호 재사용 거부, 다른 종류 ID 조회 무시, ID 순 반복, 알림 1회, Catalog 조회·타입 불일치·없는 키, 중복·빈 항목 거부) / PlayMode 6/6 / 테스트 후 설정 에셋 Git 변경 없음 확인.
- Git: 이 단계 커밋(`git log --grep "STEP 026"`), GitHub push
- 다음 작업: STEP 027 저장 데이터 기본 규격

## STEP 027 — COMPLETED (2026-12-06)

저장 데이터 기본 규격. Core: ISaveable(SaveKey `모듈.이름`·SaveDataVersion·CaptureJson·TryValidateJson(검사만)·RestoreJson·ResetToNewGame). Save: SaveFileData(formatVersion 1·gameVersion·savedAtUtc·구역 목록), SaveSectionData(key·version·json), SaveGameSerializer(TrySerialize: 키 형식·중복·버전 검사 후 key 순 정렬 / TryParse: 빈 값·깨진 JSON·버전 없음·새 게임 파일·키 없는 구역·중복 구역 거부 / TryRestore: 1단계 전체 검사(새 구역 버전 거부, 옛 버전은 시스템이 변환) → 2단계 적용, 없는 구역은 ResetToNewGame + 알림, 모르는 구역은 무시 + 알림). IdGenerator가 첫 저장 대상(`core.ids` v1, 기존 TryRestoreState 동작 유지·검사 코드 공유). PROJECT_STRUCTURE 4.7(파일 모양·버전·마이그레이션·전부 아니면 전무·ID 연결 규칙, 저장 대상 목록 14개와 담당 단계), DEVELOPMENT_RULES에 저장 대상 만드는 규칙 6가지 추가. 파일 쓰기·임시 파일 교체·자동 저장은 STEP 107~109 범위.
테스트: 컴파일 오류·경고 0 / EditMode 71/71(신규 SaveFormatTests 13: 저장→읽기→복원 왕복으로 금액(long)·광부 ID 목록 유지 + 새 ID가 이어서 발급, 양식 버전·게임 버전·시각·구역 정렬 기록, 빈/깨진/{} 거부, 새 게임 파일 거부, 중복·키 없는 구역 거부, 잘못된 키·중복 키·버전 0·null 거부, 새 구역 버전 거부·값 유지, v1→v2 변환, 없는 구역 초기화 알림, 모르는 구역 무시 알림, 한 구역 오류 시 다른 시스템(ID 발급기) 포함 아무것도 안 바뀜, 깨진 ID 구역 거부, 잘못된 ID 연결 거부) / PlayMode 6/6 / 테스트 후 설정 에셋 Git 변경 없음.
- Git: 이 단계 커밋(`git log --grep "STEP 027"`), GitHub push
- 다음 작업: STEP 028 공통 이벤트 및 진단 시스템

## STEP 028 — COMPLETED (2026-12-06)

공통 이벤트 및 진단 시스템. Core: IGameEvent(이벤트 표시), EventBus(Subscribe — null·같은 처리기 중복 등록 거부 + 경고 / Unsubscribe — 두 번 호출 안전 / Publish — 등록 순서 전달, 전달 중 등록·해제 안전(해제된 처리기 건너뜀, 새 처리기는 다음 이벤트부터), 처리기 예외는 기록 후 나머지 계속, 16단 넘는 연쇄 발행은 무한 반복으로 보고 중단 / SubscriberCount·DescribeSubscribers·ReportLeaks·Clear), GameLog(`[분류] 메시지` 양식, Info는 에디터·개발 빌드 전용 Conditional, Warning·Error·Exception), EntityStateChangedEvent. Economy: MoneyChangedEvent(이전·이후·Delta·거래 ID·사유), InventoryChangedEvent(저장소 ID·자원 키·이전·이후·Delta·거래 ID) — 실제 발행은 STEP 040·042. GameBootstrap: `Events`(게임 전체 EventBus) 추가, 종료 시 해제 누락 경고 후 비움, 로그를 GameLog로 교체(문구 동일). PROJECT_STRUCTURE 4.8 이벤트·진단 규칙, DEVELOPMENT_RULES에 이벤트 이름·등록/해제 짝·로그와 오류 메시지 양식 추가.
테스트: 컴파일 오류·경고 0 / EditMode 88/88(신규 EventSystemTests 17: 값 전달, 순서·1회, 구독자 없음, 종류 분리, 해제 후 미전달·개수 0·재해제 false, 중복 등록 거부·1회 수신, 같은 메서드 다른 개체는 별개, null 거부, 전달 중 해제, 전달 중 등록, 실패 처리기 격리·오류 기록, 무한 반복 16회에서 중단, 다른 이벤트 연쇄 정상, 해제 누락 보고·목록, 이벤트 값·Delta·표시, 모든 이벤트 readonly struct, 로그 양식·등급) / PlayMode 7/7(신규: EventBus가 장면 전환 후에도 같은 것으로 유지·전달) / 테스트 종료 시 해제 누락 경고 없음 / 설정 에셋 Git 변경 없음.
- Git: 이 단계 커밋(`git log --grep "STEP 028"`), GitHub push
- 다음 작업: STEP 029 테스트 광산 Scene 제작 (PHASE 04 시작)

## STEP 029 — COMPLETED (2026-12-06)

테스트 광산 Scene 제작. 개발자 결정: SampleScene을 **TestMine**으로 이름 변경(AssetDatabase.MoveAsset, GUID 99c9720a… 유지, 빌드 목록 자동 갱신), STEP 020 임시 물체(STEP020_TestObjects) 제거. 장면 구성: GameBootstrap(맨 위) · Main Camera(임시 전체 보기 (-38,42,-38) → 원점, 정식 카메라는 STEP 031) · Environment(Directional Light 부드러운 그림자·밝기 1.2, Global Volume) · TestMine(Map: Ground 100×100 m·Boundary 60×60 m 노란 벽 4개·TestSpace 16×12 m / OreVeins: Vein_TestA·Vein_TestB 암석 / Buildings: OreStorage·Crusher·GoldProcessing·GoldVault·GuardPost 생산 흐름 순 배치). 모두 기본 도형 + Collider, Static. 임시 머티리얼 10개 Art/Materials/Temp/M_Temp_*(URP Lit). 테스트 코드의 장면 이름 SampleScene → TestMine. 크기는 STEP 030 확정 전 임시값(PROJECT_STRUCTURE 5절, ART_GUIDE 1절 기록).
테스트: 컴파일 오류·경고 0 / EditMode 88/88(ProjectSetupTests 빌드 장면 경로 TestMine 확인 포함) / PlayMode 15/15(신규 TestMineSceneTests 8: 장면 활성·시작 담당 준비, 지면 크기·높이·Collider, 경계 4면 60 m·중심, 광맥 2개 이름·Collider·경계 안, 건물 5개 이름·Collider·경계 안·지면 위, 광맥·건물·테스트 공간 겹침 없음, 조명 그림자·카메라, 머티리얼 누락 없음) / 게임 카메라 스크린샷으로 배치 확인(Builds/Screenshots/step029_testmine.png, Git 제외) / 설정 에셋 Git 변경 없음 / 개발자 화면 확인: 통과("확인완료") / 실기기 확인: 미실행(STEP 036 카메라·선택 실기기 테스트에서 함께).
- Git: 이 단계 커밋(`git log --grep "STEP 029"`), GitHub push
- 다음 작업: STEP 030 월드 좌표 및 에셋 크기 규격

## STEP 030 — COMPLETED (2026-12-06)

월드 좌표 및 에셋 크기 규격. ART_GUIDE 3절 확정: 1 unit = 1 m, Y 위·모델 정면 +Z, 피벗 바닥 중앙, 장면에서 Scale로 크기 보정 금지(모델 자체를 실제 크기로, 임포트 Scale Factor 1), 지면 y = 0, 북 = +Z. 광부 키 1.75 m(1.60~1.90, 5.5~6.5등신), 덤프트럭 10 t 기본형 2.6×3.0×7.0 m, 굴착기 기본형 3.0×3.2×5.0 m. 건설 격자 셀 2 m(광산 남서 모서리 기준, 테스트 광산 30×30셀), 건물 바닥은 셀 정수배·가장자리 격자선 정렬, 높이 약 8 m 이하 권장, 도로 1차로 2셀(4 m), 광맥은 격자 비정렬·덮은 셀 건설 불가(STEP 091~). Core에 WorldScale 상수 클래스(CellsToMeters, IsOnGrid). TestMine 건물을 격자에 맞게 조정(광석 저장소 4×3셀 (-2,1), 쇄석기 3×3셀 (-15,-11), 금 가공 4×3셀 (-2,-15), 금 창고 2×2셀 (12,-18) = 카드 building.gold_vault_basic, 경비 초소 2×2셀 (24,-24)). 크기 비교용 ScaleReference(광부 캡슐 1.75 m ×2, 덤프트럭·굴착기 상자) 테스트 공간에 추가, 임시 머티리얼 2개(M_Temp_Miner, M_Temp_Vehicle).
문제·해결: PlayMode 크기 비교 테스트 1건 실패 — 값은 같았으나(2.60, 3.00, 7.00) NUnit의 Vector3 비교가 소수 오차를 허용하지 않음 → 1 cm 허용 거리 비교로 수정 후 통과. 테스트 실행 중 MCP 연결 일시 끊김 → 재시도로 복구(KI-020).
테스트: 컴파일 오류·경고 0 / EditMode 92/92(신규 WorldScaleTests 4: 기본 단위·셀·도로 폭, 크기 기준 일관성, 격자 정렬 판정, 건물 카드가 광산 안에 들어감) / PlayMode 18/18(TestMineSceneTests 신규 3: 건물 격자 정렬, 금 창고 = 카드 2×2셀, 크기 비교 물체 = WorldScale 값·지면 위·테스트 공간 안) / 스크린샷으로 크기 비교 확인(Builds/Screenshots/step030_scale.png) / 설정 에셋 Git 변경 없음.
- Git: 이 단계 커밋(`git log --grep "STEP 030"`), GitHub push
- 다음 작업: STEP 031 쿼터뷰 카메라 구성

## STEP 031 — COMPLETED (2026-12-06)

쿼터뷰 카메라 구성. 개발자 결정: **원근(Perspective)** 방식(20:9 비교 렌더 step031_perspective.png / step031_orthographic.png 비교 후 선택). Cinemachine 등 새 패키지 없이 자체 구현(UI 모듈 `UI/Camera`): QuarterViewMath(순수 계산 — 회전·위치·가로 시야각·영역 8개 모서리가 화면에 들어오는 최소 거리), QuarterViewCamera(Main Camera에 부착, 바라보는 점 Focus·거리 Distance·전체 보기 거리 FitDistance·Yaw 45°·Pitch 50°·세로 시야 35°·여백 1.05·near 0.5 m·far 자동, 시작 시와 화면 비율 변경 시 광산 전체 60×8×60 m 맞춤, 20:9에서 거리 약 135 m). 이동·확대·회전은 STEP 033~035에서 이 컴포넌트에 추가. 투영 방식 선택 근거: 반실사 3D 입체감, 확대 시 광부·장비 가독성.
문제·해결: EditMode 테스트 중 MCP 연결 일시 끊김 → 재시도로 결과 수신(KI-020). 문서 갱신 명령이 중간 실패(폴더 트리 줄 불일치)했는데 뒤의 커밋 명령은 따로 실행되어 코드만 먼저 커밋됨(496b936) → 문서를 보완해 후속 커밋. 재발 방지: 문서 갱신과 커밋은 별도 명령으로 나누고 커밋 전 diff 확인.
테스트: 컴파일 오류·경고 0 / EditMode 98/98(신규 QuarterViewMathTests 6: 아래 50°·대각선 45°, 위치·화면 중앙, 가로 시야각, 4:3·16:9·20:9·21:9 모두 광산 모서리 8개 화면 안 + 화면 90~96% 사용, 넓은 화면일수록 거리 같거나 짧음, 여백 크면 멀어짐) / PlayMode 22/22(신규 QuarterViewCameraTests 4: 원근·각도·전체 보기 시작, 경계 4면 화면 안, 광맥·건물 전부 화면 안, 화면 비율 16:9·20:9·4:3로 바꾸면 다시 맞춤) / 설정 에셋 Git 변경 없음 / 개발자 화면 확인: 통과("확인완료", Game 뷰 2400×1080) / 실기기: 미실행(STEP 036).
- Git: 이 단계 커밋(`git log --grep "STEP 031"`), GitHub push
- 다음 작업: STEP 032 공통 입력 시스템

## STEP 032 — COMPLETED (2026-12-07)

공통 입력 시스템. 설계도(4.1 L1 Input, STEP 032)에 계획된 **Input 모듈을 새로 생성**(`Assets/_Game/Input`, `GoldMineFrontier.Input.asmdef` → Core + Unity.InputSystem). 설치된 Input System 1.20.1 API를 먼저 확인(EnhancedTouch.Touch.activeTouches·touchId·screenPosition·phase, Mouse.leftButton/rightButton/position/scroll, scrollDeltaBehavior = UniformAcrossAllPlatforms → 휠 1칸 ≈ 1). 새 패키지 없음.
- Input: InputCommandType(Pan·Zoom·Rotate·Tap), InputCommand, PointerSample, GestureRecognizer(순수 계산 — 탭: 0.35초 이내·끌기 기준 이하 / 이동: 손가락과 1:1 / 두 손가락: 확대 6% 또는 회전 10° 중 먼저 넘은 것으로 고정 / 두 손가락 뒤 남은 손가락은 모두 뗄 때까지 무시 / UI에서 시작한 제스처·UI에 닿은 손가락 무시 / Cancel / 휠 1칸 ×1.15(최대 3칸) / 오른쪽 끌기 0.25°/px), GameInput(IGameSystem, GameBootstrap 자식, 실행 순서 -1000, `Current`, `Commands`, AddBlocker/RemoveBlocker 이유별 입력 끄기, 끌기 기준 3 mm를 dpi로 환산, 실제 시간 기준, 제스처 끝날 때 개발 로그 1줄).
- UI: UiPointerFilter(EventSystem.RaycastAll로 UI 위 판정 → GameInput에 등록). Input 모듈은 UnityEngine.UI를 참조하지 않음(판정 함수를 UI가 넘겨줌).
- Core: SystemInitOrder.Input = 300. 장면: GameBootstrap 아래 GameInput, EventSystem(EventSystem + InputSystemUIInputModule + UiPointerFilter) 추가.
- 규칙: ArchitectureTests에 Input 모듈(참조 Core) 추가, UI → Input 허용, Unity.InputSystem은 Input·UI만 허용으로 갱신. PROJECT_STRUCTURE 4.2 표·4.9 입력 규칙, DEVELOPMENT_RULES 입력 규칙 추가. 테스트 asmdef에 Input(+PlayMode: UnityEngine.UI, Unity.InputSystem) 참조 추가.
테스트: 컴파일 오류·경고 0 / EditMode 113/113(신규 GestureRecognizerTests 15: 탭, 길게 누름, 이동 1:1·탭 아님, 마우스 = 한 손가락, 확대만(작은 비틀기 섞여도), 축소, 회전만, 두 손가락 뒤 남은 손가락 무시·새 제스처 정상, 이동 중 두 번째 손가락, UI 시작 제스처 무시, 이동 중 UI에 손가락 닿으면 중단, 차단 후 손가락 무시·다음 터치 정상, 손가락 바뀜 무시, 휠 배율·제한·UI 위 무시, 오른쪽 끌기 회전·UI 시작 무시 + ArchitectureTests 갱신) / PlayMode 26/26(신규 GameInputTests 4: 시작·부모·순서·터치 읽기 켜짐·명령 없음, 차단 이유별 켜고 끄기, EventSystem·InputSystemUIInputModule·UI 판정 등록, 화면 왼쪽 버튼 영역 판정) / 설정 에셋 Git 변경 없음 / 개발자 화면 확인: 통과(2026-12-07 "확인완료", Play 중 Console에 Tap·Pan·Rotate 기록 확인) / 실기기 터치(핀치·비틀기): 미실행(STEP 036).
- Git: 이 단계 커밋(`git log --grep "STEP 032"`), GitHub push
- 다음 작업: STEP 033 카메라 이동

## STEP 033 — COMPLETED (2026-12-07)

카메라 이동. UI 모듈에 QuarterViewCameraController 추가(Main Camera): Pan 명령마다 "이전 손가락 위치의 지면 지점 → 현재 손가락 위치의 지면 지점" 차이만큼 바라보는 점을 옮겨 **잡은 땅이 손가락을 1:1로 따라옴**(거리·확대와 무관, 이동 속도 배율 기본 1). 손가락이 닿아 있는 동안 이동 속도를 측정(지수 평활), 놓으면 미끄러지다 감속(감속 5/s, 최대 120 m/s, 0.3 m/s 이하 정지), 화면을 다시 누르거나 입력이 꺼지면 멈춤, 경계에 닿은 방향은 즉시 멈춤. QuarterViewCamera: MoveFocus(광산 영역 60×60 m 안으로 제한, 실제 적용량 반환), 화면 비율 변경 시 RefitDistance(바라보는 점 유지, 거리만 재계산). QuarterViewMath: TryRayToGround, ClampFocus, DecayVelocity(프레임률 무관). GameInput: ActivePointerCount 추가. 시간은 실제 시간(일시 정지 중에도 카메라 동작). 확대·회전은 STEP 034·035.
문제·해결: PlayMode 테스트 중 MCP 연결 일시 끊김 → 재시도로 결과 수신(KI-020).
테스트: 컴파일 오류·경고 0 / EditMode 116/116(QuarterViewMathTests 신규 3: 지면 지점·하늘/평행/뒤 거부, 경계 제한, 감속 방향 유지·30/60FPS 동일) / PlayMode 33/33(신규 CameraPanTests 7: 잡은 땅 지점 5 cm 이내 유지, 끄는 반대 방향 시야 이동, 반복해서 크게 끌어도 광산 밖 불가, 놓은 뒤 미끄러짐·4초 안 정지·경계 안, 멈췄다 놓으면 안 미끄러짐, 화면 누름·입력 차단 시 정지, 확대·탭·회전 명령은 이동 없음) / 설정 에셋 Git 변경 없음 / 개발자 화면 확인: 통과("확인완료" — 끌기 따라옴·미끄러짐·경계 제한) / 실기기: 미실행(STEP 036).
- Git: 이 단계 커밋(`git log --grep "STEP 033"`), GitHub push
- 다음 작업: STEP 034 카메라 확대 및 축소

## STEP 034 — COMPLETED (2026-12-07)

카메라 확대 및 축소. QuarterViewCamera: 최소 거리 15 m(확대 한계 — 20:9 렌더로 확인, 1.75 m 광부가 화면 높이의 약 14%, step034_min15m.png), 최대 = FitDistance(광산 전체 보기), SetDistance(범위 제한), MinDistance, 화면 비율이 바뀌면 전체 보기 상태는 전체 보기로, 확대 상태는 확대 정도 유지. QuarterViewCameraController: Zoom 명령 처리 — 짚은 지점(휠: 커서, 핀치: 두 손가락 중앙)의 땅이 화면 같은 자리에 남도록 거리 변경 후 바라보는 점 보정(ZoomAround), 휠은 목표 거리로 부드럽게(감속 12/s), 핀치(손가락 2개 이상)는 같은 프레임에 바로 적용, 확대 시작 시 이동 미끄러짐 멈춤, 입력 차단 시 확대 목표 정지, 경계 제한 유지.
문제·해결: STEP 033 테스트 1건(확대·탭·회전 명령은 시야를 움직이지 않음) 실패 — 이번 단계에서 확대가 의도적으로 짚은 곳을 향해 시야를 옮기도록 바뀌었기 때문(기능 변경에 따른 정상 결과). 해당 테스트를 "탭은 시야를 움직이지 않음"으로 고치고 확대 동작은 CameraZoomTests에서 검사. PlayMode 실행 중 MCP 연결 일시 끊김 → 재시도로 결과 수신(KI-020).
테스트: 컴파일 오류·경고 0 / EditMode 116/116 / PlayMode 41/41(신규 CameraZoomTests 8: 시작 전체 보기·한계, 휠 부드럽게 목표 도착, 핀치 즉시·되돌리기, 최소·최대 거리, 휠·핀치 짚은 지점 유지 10 cm 이내, 확대 시 미끄러짐 멈춤, 확대 후 끌기 1:1·경계, 화면 비율 바뀌어도 확대 유지) / 설정 에셋 Git 변경 없음 / 개발자 화면 확인: 통과("확인완료" — 휠 확대·짚은 곳 중심·한계·확대 후 끌기) / 실기기 핀치: 미실행(STEP 036).
- Git: 이 단계 커밋(`git log --grep "STEP 034"`), GitHub push
- 다음 작업: STEP 035 카메라 회전

## STEP 035 — COMPLETED (2026-12-07)

카메라 회전. QuarterViewCamera: SetYaw(자유 각도, 0~360°로 정리, 내려다보는 각 50° 고정) — 각도가 바뀌면 그 각도에서 광산 전체가 들어오는 최대 거리를 다시 계산(전체 보기 상태면 전체 보기 유지, 확대 상태면 거리 유지). 화면 비율 변경과 같은 계산 함수(RecalculateLimits)를 사용. QuarterViewCameraController: Rotate 명령(오른쪽 버튼 끌기 0.25°/px, 두 손가락 비틀기) → 화면 가운데 땅(바라보는 점)을 중심으로 회전, 양수 = 화면에서 반시계(땅을 잡고 돌리는 느낌), 회전 속도 배율 기본 1, 회전하는 프레임에는 이동 명령을 무시하고 미끄러짐을 멈춤, 확대 명령은 함께 처리.
문제·해결: STEP 034의 숨은 문제 발견·수정 — 전체 보기 상태에서 전체 보기 한계가 바뀌면(화면 비율 변경, 이번 단계의 회전) 휠 확대 목표 거리가 예전 값으로 남아 거리를 되돌릴 수 있었음. 휠 확대 중일 때만 목표 거리를 유지하고, 그 외에는 매 프레임 실제 거리에 맞추도록 변경(회귀 테스트 추가). 테스트 실행 시 에디터가 Play 상태라 테스트가 시작되지 않음 → Play 정지 후 실행. 첫 PlayMode 실행에서 앞선 시작 실패의 테스트 도구 오류 로그가 1건 섞여 실패 → 재실행 49/49 통과(게임 코드와 무관).
테스트: 컴파일 오류·경고 0 / EditMode 116/116 / PlayMode 49/49(신규 CameraRotateTests 8: 화면 가운데 중심 회전·바라보는 점·내려다보는 각 유지, 한 바퀴·반대 방향·0~360°, 전체 보기 상태 8개 각도에서 광산 네 모서리 화면 안·전체 보기 유지, 확대 상태 거리 유지, 회전 프레임 이동 없음·미끄러짐 멈춤, 회전 후 끌기 1:1, 휠 확대 중 회전해도 목표 도착, 전체 보기에서 16:9로 바뀌어도 전체 보기 유지) / 설정 에셋 Git 변경 없음 / 개발자 화면 확인: 통과("확인완료" — 오른쪽 끌기 회전·전체 보기 유지·회전 후 확대·끌기) / 실기기 비틀기: 미실행(STEP 036).
- Git: 이 단계 커밋(`git log --grep "STEP 035"`), GitHub push
- 다음 작업: STEP 036 오브젝트 선택 및 모바일 테스트

## STEP 036 — COMPLETED (2026-12-07)

오브젝트 선택 및 모바일 테스트. 레이어 "Selectable"(8번) 추가(TagManager — Unity가 저장하면서 형식 번호 2→3, 이름 없는 빈 렌더링 레이어 칸 정리, 기능 영향 없음). Core: SelectableObject(종류 EntityKind 재사용 — Building·OreVein·Worker·Equipment, 표시 이름, Id 자리; 건설·광부 시스템이 UI 참조 없이 붙일 수 있도록 Core에 둠). UI/Selection: SelectionController(Main Camera — Tap 명령만 읽어 광선 → Selectable 레이어만 맞힘, 정확히 안 맞으면 탭 근처 3 mm(dpi 환산) 안에서 탭 선과 가장 가까운 물체, 빈 곳 탭 해제, 입력 차단 중 무시, 선택 물체가 없어지거나 꺼지면 해제, SelectionChanged·Current, 로그 `[Selection] Selected Worker "..."`), SelectionHighlight(바닥 둘레 하늘색 테두리 LineRenderer, M_Temp_Selection URP Unlit, 물체를 따라감, 카메라 거리에 비례해 선 굵기 조절, 광부도 보이게 최소 1.8 m). 장면: 건물 5·광맥 2·광부 캡슐 2·트럭·굴착기를 선택 가능으로(한국어 표시 이름), 땅·경계·테스트 공간은 제외, SelectionHighlight 오브젝트 추가. 화면 버튼 위 탭 방지는 STEP 032 입력 시스템(UI에서 시작한 제스처 무시)을 그대로 사용.
문제·해결: 작은 물체 근처 탭에서 광부 캡슐 2개가 모두 범위에 들 때 엉뚱한 쪽 선택(테스트 실패) — 원인: 비교 기준으로 쓴 맞닿은 지점은 모든 물체에서 탭 선과의 거리가 거의 같음. 각 충돌체 표면에서 탭 선과 가장 가까운 점을 직접 구해 비교하도록 수정 → 통과. 빌드 후 ProjectSettings.asset preloadedAssets 임시 추가(KI-018) → 커밋에서 제외.
테스트: 컴파일 오류·경고 0 / EditMode 120/120(신규 SelectionMathTests 4) / PlayMode 60/60(신규 SelectionTests 11) / Android 개발 빌드 step036_dev.apk(53 MB, 356초, 오류 0) → Galaxy A52s 설치(27초)·실행(콜드 0.61초, Unity 오류 0) / 실기기 자동 터치(adb): 건물 탭 → `Selected Building "금 가공 시설"`·하늘색 테두리 표시, 광부 캡슐(화면에서 몇 픽셀) 탭 → `Selected Worker`, 빈 땅 탭 → 해제, 한 손가락 끌기 → 시야 이동 — 모두 통과(스크린샷 Builds/Screenshots/step036_device_*.png) / 개발자 실기기 확인: 통과("확인완료" — 한 손가락 이동·미끄러짐, 두 손가락 확대·축소, 비틀기 회전, 건물·광맥·광부 탭 선택과 빈 곳 해제).
- Git: 이 단계 커밋(`git log --grep "STEP 036"`), GitHub push
- 다음 작업: STEP 037 공통 게임 시간 관리자 (PHASE 05 시작)

## STEP 037 — COMPLETED (2026-12-07)

공통 게임 시간 관리자 (PHASE 05 시작). 개발자 결정: 게임 하루 = 현실 12분(현실 1초 = 게임 2분, Inspector에서 조정 가능). Core: GameClock(순수 C# 달력 — 현실 초를 게임 분으로 변환, 1분이 찰 때마다 GameMinutePassedEvent 1개, 자정에 GameDayStartedEvent, Day 1부터·Hour·Minute·TotalMinutes, 한 프레임 최대 0.25초(백그라운드 복귀 시 시간 몰림 방지 — MVP는 앱 밖 생산 없음), 음수·NaN·무한대 무시, 합산 오차로 0.9999…분에서 멈추지 않도록 허용 오차, SetTime(불러오기용 — 건너뛴 시간은 분 이벤트 없음)·SetMinutesPerRealSecond(0 = 멈춤, 0~600) → GameTimeChangedEvent, Format "Day 3 07:05", HoursPerMinuteEvent = 1/60), GameTimeSystem(IGameSystem, GameBootstrap 자식 GameTime, InitOrder 100 = 가장 먼저, 실행 순서 -900, 실제 시간 unscaled 사용, SimulationDeltaTime = 움직임용 실제 프레임 시간 × 배속(지금 1), 1일 차 06:00 시작, 시작·새 날 로그), 이벤트 3종(파일당 공개 타입 1개 규칙에 맞춰 각각 파일). 설계: 경영 계산은 "분 이벤트 횟수"로 하므로 STEP 038 배속에서도 같은 게임 시간이면 결과가 같음. 저장(ISaveable)은 STEP 107에서 연결(SetTime 준비됨).
규칙: PROJECT_STRUCTURE 4.4-6·4.8, DEVELOPMENT_RULES 38에 사용법(분 이벤트로 생산·비용, 하루 이벤트로 일급, 움직임만 SimulationDeltaTime, Time.deltaTime 금지) 기록.
참고: 이벤트를 3개 파일로 나누면서 처음 만든 묶음 파일(GameTimeEvents.cs, 커밋 전·Unity 미등록)은 삭제하지 않고 작업용 임시 폴더로 이동.
테스트: 컴파일 오류·경고 0 / EditMode 131/131(신규 GameClockTests 11: 시작 날짜·형식, 1초 = 2분·분마다 이벤트, 24·30·60FPS 동일, 하루 = 현실 12분(분 이벤트 1440·날 이벤트 1), 자정 1번만, 긴 프레임 제한, 잘못된 값 무시, 건너뛰기, 멈춤·속도·거부, 생성자 검사·버스 없이 동작, 시간당 합계) / PlayMode 63/63(신규 GameTimeTests 3: 장면 구성·순서·속도, 1.6초 실제 대기 → 분 증가·버스 이벤트 수 일치·2분/초 초과 안 함, 장면 재로드에도 같은 시계) / Console `[Time] Clock started at Day 1 06:00, 2 game min per real second (one day = 12 real min).` / 이벤트 해제 누락 경고 0 / 설정 에셋 Git 변경 없음(EditorSettings 임시 변경은 SaveAssets로 원복). 화면 변화 없는 단계라 개발자 화면 확인 불필요(STEP 024~028과 같은 기준).
- Git: 이 단계 커밋(`git log --grep "STEP 037"`), GitHub push
- 다음 작업: STEP 038 일시 정지 및 배속

## STEP 038 — COMPLETED (2026-12-08)

일시 정지 및 배속. 개발자 결정: 배속 1·2·3배(3배 = 하루 현실 4분, Inspector 목록으로 조정 가능). GameClock: BaseMinutesPerRealSecond × SpeedMultiplier = MinutesPerRealSecond, SetPaused(정지 중 0 — 분 이벤트 없음 = 생산 없음, 배속 기억), SetSpeedMultiplier(0 초과 10 이하, 0은 배속이 아니라 정지, 정지 중 골라도 정지 유지), 바뀔 때만 GameTimeChangedEvent(IsPaused·SpeedMultiplier 추가). GameTimeSystem: 배속 목록 검사(시작 시), Pause·Resume·TogglePause·SetSpeed(목록에 있는 값만)·CycleSpeed, IsPaused·SpeedMultiplier·EffectiveSpeed, 정지 중 SimulationDeltaTime 0, Unity Time.timeScale을 같은 값으로 맞춤(나중의 NavMesh 이동·애니메이션·파티클도 함께 멈추고 빨라짐), 종료 시 timeScale 1 복구, 속도 변경 로그, Inspector 오른쪽 클릭 메뉴(Pause·Resume·Next Speed — 개발 확인용). UI와 게임 시간 분리: 카메라·입력은 이미 실제 시간 기준이라 정지 중에도 동작(테스트로 확인), 규칙에 "카메라·입력·UI는 unscaled 시간, timeScale 직접 변경 금지" 추가. 배속 버튼 UI는 STEP 044(HUD).
테스트: 컴파일 오류·경고 0 / EditMode 138/138(신규 GameSpeedTests 7: 기본 보통 속도, 3배 = 1초 6분, 정지 중 분 0·배속 기억·정지 유지, 변경 이벤트 1개씩·상태 포함, 잘못된 배속 거부, **같은 게임 시간(12시간) 생산량이 1·2·3배에서 정확히 같음(오차 0)**, **하루 기준 20·30·60FPS·3프레임마다 정지해도 정확히 같음**) / PlayMode 69/69(신규 GameSpeedTests 6: 배속 목록 1·2·3, 목록 밖 거부·순환, 정지 시 timeScale 0·재개 시 고른 배속, 실제 1.2초 정지 중 게임 시간·움직임 0, 3배속 실제로 빨라짐, 정지 중 카메라 이동·확대 동작) / 테스트 후 timeScale 1 확인 / 설정 에셋 Git 변경 없음. 화면에 보이는 변화가 없는 단계(배속 버튼은 STEP 044)라 자동 테스트로 완료.
- Git: 이 단계 커밋(`git log --grep "STEP 038"`), GitHub push
- 다음 작업: STEP 039 자금 데이터 및 단위

## STEP 039 — COMPLETED (2026-12-08)

자금 데이터 및 단위. 개발자 결정: 화폐 미국 달러, **최소 단위 1달러(정수)**, 시작 자금 **$10,000**(기존 설정 카드 값 유지, 임시). 정수 검토 결과: 돈은 long 정수로만 다룸(float·double 금지 — 0.1 + 0.2 같은 오차 방지), 최대 $999,999,999,999(두 금액을 더해도 long 범위 근처에도 가지 않음). Core: Money(Symbol "$", MaxAmount, IsValidAmount, TryAdd·TrySubtract·TryMultiply — 한계 초과·음수·넘침이면 실패하고 결과 0, TryValueOf — 수량 × 단가를 decimal로 정확히 계산 후 달러 미만 내림(나눠 팔아도 돈이 생기지 않음), Format "$12,345"/"-$1,200"(기기 언어와 무관하게 영어 숫자·쉼표), FormatChange "+$500", FormatCompact 10만 이상 "$123.4K"·"$12.3M"·"$1.2B"(항상 내림 — 가진 돈보다 많아 보이지 않음)). Core에 두는 이유: Data(설정 카드)·Economy·도메인·UI가 모두 같은 규칙을 써야 함. Data: DefinitionChecks.MoneyAmount 추가 → 시작 자금·최대 자금·금 가격·건설비·운영비·장비 가격·유지비·고용비 검사에 적용, EconomyDefinition 설명·기본 최대값을 Money.MaxAmount로. 실제 입출금(Wallet)은 STEP 040.
문서: GAME_DESIGN에 "시간과 돈" 결정 사항(STEP 037~039) 추가, DEVELOPMENT_RULES 34, PROJECT_STRUCTURE 4.4-4.
테스트: 컴파일 오류·경고 0 / EditMode 149/149(신규 MoneyTests 11: 한계·넘침 안전, 더하기·빼기·곱하기 한계와 음수 거부, 내림·decimal 정확(1.15 g × $100 = $115 — double이면 $114), 나눠 팔기, 표시·부호, 독일어 설정에서도 "$10,000", 줄임 표시 내림, 기본 경제 설정 $10,000·검사 통과, 설정 카드 금액 한계 + 기존 DefinitionTests 회귀 통과) / PlayMode 69/69(회귀) / 설정 에셋 Git 변경 없음. 화면 변화 없는 단계라 자동 테스트로 완료(돈 표시는 STEP 044 HUD).
- Git: 이 단계 커밋(`git log --grep "STEP 039"`), GitHub push
- 다음 작업: STEP 040 중앙 경제 시스템

## STEP 040 — COMPLETED (2026-12-08)

중앙 경제 시스템. Economy 모듈: Wallet(순수 C#, 잔액이 바뀌는 유일한 곳 — TryAdd 입금·TrySpend 출금, 거래 번호(Transaction ID)·금액 1달러 이상·사유 필수, CanAfford 구매 가능 여부, 같은 거래 번호는 한 번만 적용(중복 거래 방지), 실패하면 잔액·기록 모두 그대로이고 같은 번호로 재시도 가능(잔액 부족 후 돈을 벌면 같은 구매 요청 처리), 잔액 0 ~ 최대(Money 규칙 사용 — 넘침 없음), 성공 후에만 MoneyChangedEvent, 처리한 번호는 최근 4,096개 기억하고 더 오래된 번호도 거절(메모리·저장 크기 제한), 잔액 부족 외 실패는 경고 로그), MoneyResult(성공·잔액 부족·잘못된 금액·최대 초과·중복·잘못된 번호·사유 없음), ISaveable `economy.wallet` v1(WalletSaveData: 잔액·최근 거래 번호·잊은 번호 상한, 검사만 하는 TryValidateJson — 음수·최대 초과·중복·잘못된 번호·새 버전 거부, ResetToNewGame), EconomySystem(IGameSystem, GameBootstrap 자식 Economy, InitOrder 1000, 설정 카드 Economy_Default 검사 후 지갑 생성 $10,000, NewTransactionId·TryEarn·TrySpend). 장면: GameBootstrap 아래 Economy 추가.
규칙: DEVELOPMENT_RULES 32(지갑만 사용·결과 확인·CanAfford·사유 형식), 35(같은 요청은 같은 번호 유지).
확인 사항: 저장 대상 표에 `core.time`(STEP 037~038 계획)이 아직 미구현 — 개발자에게 처리 방법 확인 예정.
테스트: 컴파일 오류·경고 0 / EditMode 161/161(신규 WalletTests 12: 시작 자금, 입출금·변경 후 알림, 구매 가능 여부, 잔액 부족 그대로·재시도, 중복 한 번만, 잘못된 금액·사유·번호, 최대·넘침, 99달러×100 정확, 기억 제한·오래된 번호 거절, 잘못된 설정, 저장 왕복·손상 데이터 거부) / PlayMode 73/73(신규 EconomySystemTests 4: 장면 구성·$10,000, 새 거래 번호·게임 버스 알림, 잔액 부족, 같은 번호 한 번만) / 이벤트 해제 누락 경고 0 / 설정 에셋 Git 변경 없음. 화면 변화 없는 단계라 자동 테스트로 완료(자금 표시는 STEP 044).
- Git: 이 단계 커밋(`git log --grep "STEP 040"`), GitHub push
- 다음 작업: STEP 041 자원 데이터 규격

## STEP 037 보완 — COMPLETED (2026-12-08)

STEP 040 작업 중 발견: 저장 대상 표에 `core.time`(STEP 037~038 계획)이 미구현. 개발자 결정("지금 보완")으로 STEP 041 전에 추가. GameClock: ISaveable `core.time` v1(GameClockSaveData — 시각(분)·분 조각·고른 배속·일시 정지, 정상 속도 값은 설정이라 저장 안 함), TryValidateJson(검사만 — 음수 시각, 분 조각 0~1 밖, 배속 0 이하·10 초과, 빈 값·JSON 아님·새 버전 거부), RestoreJson(건너뛴 시간은 분 이벤트 없음, GameTimeChangedEvent 1번), ResetToNewGame(시작 시각·보통 속도·정지 해제). GameTimeSystem: GameTimeChangedEvent를 구독해 불러오기 등으로 바뀐 정지·배속을 Unity timeScale에 다시 반영(종료 시 해제).
테스트: 컴파일 오류·경고 0 / EditMode 164/164(신규 GameClockSaveTests 3) / PlayMode 74/74(GameSpeedTests에 불러오기 → timeScale 반영 1개 추가) / 설정 에셋 Git 변경 없음.
- Git: 이 보완 커밋(`git log --grep "STEP 037 follow-up"`), GitHub push
- 다음 작업: STEP 041 자원 데이터 규격

## STEP 041 — COMPLETED (2026-12-08)

자원 데이터 규격. 개발자 결정: **미터법 표시**(광석 t·금 g·연료 L). Core(돈 규칙처럼 Data·Economy·채굴·가공·UI가 같은 규칙을 쓰도록): ResourceType(원광석 1·가공 광석 2·금 3·연료 4, 저장용 번호 고정), ResourceUnits(내부는 정수 기본 단위 — 광석 kg·금 mg·연료 mL, 화면 단위는 1000배, 키 "ore"·"crushed_ore"·"gold"·"fuel", 한계 10^15(더해도 넘침 없음), TryAdd·TrySubtract(음수·한계 초과 실패), 설정 값 → 기본 단위 반올림·계산 값 → 내림(decimal로 정확), Format "12.35 t"·"1,234.56 g"·"12.3 L"(항상 내림, 기기 언어 무관)), OreGrade(g/t를 mg/t 정수로 저장 — 0.001 g/t 단위, 광석 kg × 품위 = 금 mg 내림, 금 함유량에서 품위 계산(내림) — 광석을 섞어도 금 총량 보존, "4.5 g/t" 표시). Data: DefinitionChecks.ResourceAmount 추가(광맥 매장량·장비 적재량·연료·건물 저장 용량), 기본 단위 값 제공(OreVeinDefinition.TotalReserveKilograms·GoldGrade, EquipmentDefinition.CapacityKilograms·FuelPerHourMilliliters, BuildingDefinition.StorageCapacityBaseUnits), 최소 품위 0.0001 → 0.001 g/t(저장 정밀도에 맞춤). InventoryChangedEvent 설명을 자원 키·기본 단위로 갱신. 실제 재고(Inventory)는 STEP 042, 광석 묶음의 품위 유지는 STEP 050.
문서: GAME_DESIGN 자원 단위 줄, DEVELOPMENT_RULES 36·37, PROJECT_STRUCTURE 4.4-4 표.
테스트: 컴파일 오류·경고 0 / EditMode 174/174(신규 ResourceUnitsTests 10: 번호·키, 단위, 한계, 더하기·빼기, 반올림·내림(1.1 t = 1,100 kg 정확), 표시 형식, 품위 저장·표시, 광석 → 금 내림(1 kg × 4.5 g/t = 4 mg), 함유량 → 품위(섞기 7.333 g/t), 설정 카드 기본 단위(시험 광맥 A = 800,000 kg·4 g/t·금 3,200 g)) / PlayMode 74/74(회귀) / 설정 에셋 Git 변경 없음. 화면 변화 없는 단계라 자동 테스트로 완료(재고 표시는 이후 UI 단계).
- Git: 이 단계 커밋(`git log --grep "STEP 041"`), GitHub push
- 다음 작업: STEP 042 중앙 재고 및 저장 용량

## STEP 042 — COMPLETED (2026-12-08)

중앙 재고 및 저장 용량. 개발자 결정: **자원별 용량 따로**(광석 저장소의 원광석·가공 광석 각각), **남은 공간보다 많으면 전부 거절**(넣는 쪽이 남은 공간만큼 넣고 가득 차면 생산 멈춤 — 자원이 몰래 사라지지 않음), **연료 탱크도 추가**(2,000 L, 처음 500 L). Economy: Inventory(순수 C#, 재고가 바뀌는 유일한 곳 — TryAdd·TryRemove(거래 번호·수량·사유 필수), 음수·용량 초과 없음, 같은 거래 한 번만, 실패하면 그대로이고 같은 번호로 재시도 가능, 성공 후에만 InventoryChangedEvent, 남은 공간·합계 조회, TryCreateStorage, ISaveable `economy.inventory` v1 — 저장소 ID·이름·자원별 용량·수량·처리 번호, 용량 초과·음수·중복 ID·모르는 자원 등 손상 데이터 거부), InventoryResult, StorageSetup, 저장 데이터 3종, InventorySystem(IGameSystem, InitOrder 1010, Inspector 시작 저장소 → 재고 생성, NewTransactionId, FindStorageFor), StartingStorage·StartingStock(건물 설정 카드 + 처음 재고, 화면 단위 → 기본 단위). TransactionLog: 지갑의 "처리한 거래 번호 기억"을 공용 도구로 분리해 Wallet·Inventory가 같이 사용(지갑 저장 형식 그대로, 기존 지갑 테스트 통과). Data: BuildingCategory.FuelTank(5) 추가, BuildingDefinition.StoredResources(금 창고 = 금, 광석 저장소 = 원광석·가공 광석, 연료 탱크 = 연료), 설정 카드 Building_OreStorageBasic(200 t)·Building_FuelTankBasic(2,000 L) 추가(건설비 등은 임시값). 장면: GameBootstrap 아래 Inventory(금 창고·광석 저장소·연료 탱크). 장면 건물 물체와의 연결은 건설 단계(090+), 연료 탱크 모형은 아직 없음. 저장소 사이 이동은 STEP 043, 재고 표시는 STEP 044.
문서: DEVELOPMENT_RULES 33, GAME_DESIGN 저장소 줄, PROJECT_STRUCTURE(클래스·테스트 표, 장면 구성, 저장 대상 `economy.inventory` ✓, 설정 카드 목록).
테스트: 컴파일 오류·경고 0 / EditMode 187/187(신규 InventoryTests 13: 시작 저장소·자원별 용량, 넣기·빼기·알림, 넘치면 전부 거절·딱 맞게 허용, 자원별 용량 독립, 음수 없음, 중복 한 번만·재시도, 잘못된 요청 거절, 합계, 잘못된 설정, 저장 왕복, 손상 데이터 12종 거부, TransactionLog, 건물 카드 → 저장소) / PlayMode 77/77(신규 InventorySystemTests 3: 장면 구성·시작 저장소 용량·연료 500 L, 새 거래 번호·게임 버스 알림·중복 거절, 넘치기·모자라기 거절) / 콘솔 경고는 중복 거절을 일부러 시험하는 테스트 로그뿐 / 설정 에셋 Git 변경 없음. 화면 변화 없는 단계라 자동 테스트로 완료.
- Git: 이 단계 커밋(`git log --grep "STEP 042"`), GitHub push
- 다음 작업: STEP 043 안전한 자원 이전 시스템

## STEP 043 — COMPLETED (2026-12-08)

안전한 자원 이전 시스템. STEP 042 결정("넘치면 전부 거절")을 이동에도 그대로 적용 — 새 결정 사항 없음. Inventory: GetMovableAmount(요청·출발 재고·도착 남은 공간 중 가장 작은 값, 이동이 불가능하면 0 — 트럭·연료 보급 등은 이만큼만 옮김), TryTransfer(출발 저장소·도착 저장소·담는 자원 확인 → 양쪽 새 값을 먼저 계산 → 둘 다 가능할 때만 함께 변경, 하나의 거래 번호로 한 번만, 재고·공간 부족이면 전부 거절하고 기록 안 함(같은 번호로 재시도 가능), 양쪽이 모두 바뀐 뒤 InventoryChangedEvent 2개(출발 → 도착, 같은 번호)). InventoryResult.SameStorage(9) 추가. 규칙 36에 "이동은 TryTransfer 하나로" 추가.
테스트: 컴파일 오류·경고 0 / EditMode 194/194(신규 InventoryTransferTests 7: 양쪽 함께·총량 보존·알림 순서와 시점, 이동 가능 수량, 부족 시 전부 거절·재시도, 같은 거래 한 번만, 잘못된 이전 9종 거절, **고정 난수 2,000번 이동 후에도 총량 그대로·모든 저장소 0~용량**, 저장·불러오기 후 이동 반복 안 됨) / PlayMode 78/78(InventorySystemTests에 장면 이동 테스트 1개 추가, 테스트마다 재고를 새 게임 상태로 초기화하도록 보강) / 콘솔 경고는 중복 거절을 일부러 시험하는 테스트 로그뿐 / 설정 에셋 Git 변경 없음. 화면 변화 없는 단계라 자동 테스트로 완료.
- Git: 이 단계 커밋(`git log --grep "STEP 043"`), GitHub push
- 다음 작업: STEP 044 경제·재고 HUD 및 자동 테스트

## STEP 044 — TEST_PENDING (2026-12-08)

경제·재고 HUD 및 자동 테스트. 개발자 결정: **위쪽 가로 한 줄**, 광석은 **원광석 양 / 용량**. 글자는 영어 기본(GAME_DESIGN). TextMeshPro 기본 자원(TMP Essential Resources) 가져옴 → Assets/TextMesh Pro(글꼴은 Git LFS). UI/Hud: HudController(자금·날짜/시각·금 합계·원광석 합계/용량·일시 정지·1·2·3배 버튼, 매 프레임 값을 읽고 바뀐 것만 다시 그림, 배속 버튼은 재개 포함, 켜진 버튼 주황), HudFormat(글자 형식, 내림), SafeAreaFitter(노치·펀치홀 피하기 — KI-003 해결). 장면: HUD 캔버스(기준 1920×1080, 높이 맞춤, 바 높이 110, 버튼 96×90 ≈ 9 mm, 글자 자동 크기 22~40). 에디터 2400×1080(A52s와 같은 비율) 화면 확인: 한 줄에 모두 들어가고 광산 전체가 바 아래로 보임.
문서: DEVELOPMENT_RULES "화면 UI" 규칙, DEPENDENCIES(TMP 기본 자원), ART_GUIDE(임시 HUD 색), KNOWN_ISSUES KI-003 해결, PROJECT_STRUCTURE(클래스·테스트 표, 장면 구성).
테스트: 컴파일 오류·경고 0 / EditMode 198/198(신규 HudFormatTests 4) / PlayMode 84/84(신규 HudTests 6: HUD 구성·안전 영역, 처음 값, 돈·재고·시간 변화 반영, **거래 실패·재고 초과·중복 거래 시 화면 값 그대로**, 일시 정지·배속 버튼, 버튼 위 터치는 UI) / 설정 에셋 Git 변경 없음.
- 개발자 확인 필요: 휴대폰에서 HUD가 노치·펀치홀에 가리지 않는지, 글자 크기·버튼 누르기 편한지, 배속 버튼이 동작하는지(시각이 빨라지고 멈추는지), 바 위를 끌어도 지도가 움직이지 않는지
- Git: 이 단계 커밋(`git log --grep "STEP 044"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 044 COMPLETED → PHASE 06 STEP 045 광맥 설정 데이터

## STEP 044 — COMPLETED (2026-12-08)

실기기 확인: Android 개발 빌드 step044_dev.apk(70 MB, 오류 0) → Galaxy A52s 설치·실행. HUD가 카메라 구멍(왼쪽)을 피해 안전 영역 안에 표시됨(스크린샷 Builds/Screenshots/step044_device_hud.png), adb 자동 탭으로 2x 버튼 → `[Time] Speed x2` 로그 확인. 개발자 실기기 확인: 통과("확인완료" — 글자 읽기, 일시 정지·배속 버튼, 버튼 크기, 바 위 터치 시 지도 고정·바 아래 지도 조작). 빌드 후 ProjectSettings.asset preloadedAssets 임시 변경(KI-018)은 커밋하지 않음.
PHASE 05(게임 시간·자금·재고, STEP 037~044) 완료 → 마일스톤 "게임 핵심 기반(카메라, 시간, 자금, 재고)" 달성.
- Git: 이 완료 커밋(`git log --grep "STEP 044"`), GitHub push
- 다음 작업: PHASE 06 STEP 045 광맥 설정 데이터

## STEP 045 — COMPLETED (2026-12-08)

광맥 설정 데이터(PHASE 06 시작). 광맥 설정 카드(OreVeinDefinition)는 STEP 025·041에서 이미 있었기 때문에 이번에는 점검·보강. 개발자 결정: **시험 광맥 값 유지**(A 800 t·4 g/t·경도 3·난이도 3·최대 3명 = 크고 쉬움 / B 500 t·9 g/t·경도 6·난이도 5·최대 2명 = 작지만 금이 많고 단단함, 균형은 STEP 049 후 조정). OreVeinDefinition: 매장량 범위 1~100,000 t 추가(전에는 0보다 크기만 하면 됨), MinLevel 상수, TotalGoldMilligrams(전체 매장량 속 금, 내림, 잘못된 값이면 0), 설명·툴팁에 범위와 사용 단계 정리. 광맥 카드 에셋 값은 그대로.
문서: GAME_DESIGN 광맥 줄(범위·시험 광맥 성격), PROJECT_STRUCTURE(클래스·테스트 표). PROJECT_STRUCTURE 정리: STEP 041~044 때 문서 수정 도구가 표에 넣어야 할 줄 6개를 문서 맨 위에 넣었던 것을 발견해 3절 표 안으로 옮기고, Inventory 줄의 STEP 043 설명을 복구(내용 손실 없음).
테스트: 컴파일 오류 0 / EditMode 204/204(신규 OreVeinDefinitionTests 6: 특성이 다른 광맥 만들기·값 유지, 범위 끝값 허용, 범위 밖·NaN·무한대 15종 보고, 잘못된 값은 0, 시험 광맥 A·B 유효·성격 다름·금 3,200 g/4,500 g, 모든 광맥 카드 유효·ID 중복 없음) / PlayMode 84/84 / 설정 에셋 Git 변경 없음. 테스트 실행 중 Unity가 바꾼 EditorSettings(플레이 모드 옵션)는 커밋하지 않음. 화면 변화 없는 단계라 자동 테스트로 완료.
- Git: 이 단계 커밋(`git log --grep "STEP 045"`), GitHub push
- 다음 작업: STEP 046 광맥 런타임 상태

## STEP 046 — COMPLETED (2026-12-08)

광맥 런타임 상태. 개발자 결정: **멈춤/재개 넣기**(플레이어가 광맥 채굴을 멈출 수 있음 — 버튼은 STEP 048), **고갈된 광맥은 목록에 남기고 '고갈' 표시**(캔 양 기록 유지). Mining 모듈 첫 코드: OreVeinState(EntityState — OreVein ID·카드 키, 처음·남은 매장량·캔 양, 멈춤·고갈·채굴 가능, 작업자 ID 목록, 품위·경도·난이도·최대 인원은 카드에서 읽음), OreVeins(광맥 상태가 바뀌는 유일한 곳 — TryCreateVein·TryTakeOre(남은 양까지만, 마지막 광석이면 고갈)·TrySetStopped·TryAddWorker(최대 인원, 한 광부는 한 광맥만)·TryRemoveWorker, 검사 후 변경 → VeinChangedEvent, ISaveable `mining.veins` v1 — 남은 + 캔 = 처음이 아니거나 음수·모르는 카드·ID 중복·한 광부가 두 광맥이면 거부), VeinChangedEvent·VeinChange·VeinResult, 저장 데이터 2종, MiningSystem(IGameSystem, InitOrder 2000, Inspector 시작 광맥 카드 → 광맥 상태, ID는 게임 ID 발급기). 장면: GameBootstrap 아래 Mining(시험 광맥 A·B). 장면의 광맥 물체와 상태 ID 연결은 STEP 047, 실제 채굴량 계산은 049, 채굴 → 광석 재고·생산 중복 검사는 050~051, 작업 위치 예약은 064. 규칙 33에 "광맥 상태는 OreVeins로만" 추가.
문서: DEVELOPMENT_RULES 33, PROJECT_STRUCTURE(클래스·테스트 표, 장면 구성, 저장 대상 `mining.veins` ✓).
테스트: 컴파일 오류 0 / EditMode 215/215(신규 OreVeinsTests 11: 광맥마다 고유 ID·가득 찬 매장량, 캐면 그 광맥만 변경·알림은 변경 후, 남은 것보다 많이 캐면 남은 만큼 → 고갈·목록 유지·음수 없음, 멈춤·재개, 작업자 한도·한 광부 한 광맥, 잘못된 요청 그대로, 잘못된 카드·ID, 저장 왕복, 손상 데이터 10종, 새 게임 초기화, **고정 난수 3,000번 요청 후에도 남은 + 캔 = 처음**) / PlayMode 87/87(신규 MiningSystemTests 3) / 콘솔 경고는 잘못된 요청을 일부러 시험하는 테스트 로그뿐. 테스트 실행 중 Unity가 바꾼 EditorSettings(플레이 모드 옵션)는 계속 커밋하지 않음. 화면 변화 없는 단계라 자동 테스트로 완료.
- Git: 이 단계 커밋(`git log --grep "STEP 046"`), GitHub push
- 다음 작업: STEP 047 광맥 Prefab 및 배치

## STEP 047 — TEST_PENDING (2026-12-08)

광맥 Prefab 및 배치. 개발자 결정: **작업 위치·광석 내려놓는 위치 표시는 광맥을 선택했을 때만**. Prefab `Prefabs/Mining/OreVein`: 루트(SelectableObject OreVein + OreVeinView), Rock(임시 타원 암석, SphereCollider, Selectable 레이어 — 충돌체는 이것 하나), WorkSpots(WorkSpot_1~3, 각 Marker 초록 원 1.6 m), OreDropPoint(Marker 초록 네모 2.5 m). 장면의 시험 광맥 2개를 Prefab 사본으로 교체(위치·바위 크기·색·이름 그대로). 작업 위치는 바위 둘레 1.5 m 바깥에 배치, 광석 내려놓는 위치는 광석 저장소 쪽. 광맥 B는 최대 인원 2명이라 앞의 작업 위치 2개만 사용·표시. Mining: VeinSite(자리 이름 + 카드), OreVeinState.SiteKey, OreVeins.FindBySite·TryCreateVein(카드, 자리 이름)·저장 데이터에 site 추가(자리 이름 잘못·중복 거부 — 아직 실제 저장 파일이 없어 `mining.veins` v1 그대로), MiningSystem 시작 목록이 VeinSite(test_a·test_b)로 바뀜, OreVeinView(Start에서 같은 자리의 광맥 ID를 SelectableObject에 설정, 표시 켜기/끄기, 설정 검사). UI: VeinSpotMarkers(Main Camera, 선택한 광맥만 표시). 임시 머티리얼 M_Temp_WorkSpot(연두색 Unlit — 선택 테두리 하늘색과 구별되도록 추가).
문서: PROJECT_STRUCTURE(클래스·테스트 표, 폴더, 장면 구성, 저장 대상), ART_GUIDE(작업 위치 색).
테스트: 컴파일 오류 0 / EditMode 216/216(신규 OreVeinPrefabTests 1, OreVeinsTests 자리 이름 확인 보강 — 손상 데이터 13종) / PlayMode 90/90(신규 OreVeinPlacementTests 3: 자리 이름으로 각자 상태 ID 연결, 작업 위치 수 = 최대 인원·땅 위·바위 밖·겹침 없음, 선택한 광맥만 표시) / 에디터 화면 확인: 광맥 A 선택 시 초록 원 3개 + 네모 1개, B 선택 시 원 2개 + 네모 1개, 이전 광맥 표시는 꺼짐(Builds/Captures/step047_veinA_selected.png, step047_veinB_selected.png). PlayMode 테스트 후 EditorSettings 변경(KI-016)은 커밋하지 않음.
- 개발자 확인 필요: Unity에서 Play → 광맥 A·B를 눌러 선택했을 때 작업 위치(초록 원)·광석 내려놓는 위치(초록 네모)가 보이고, 빈 땅을 누르면 사라지는지
- Git: 이 단계 커밋(`git log --grep "STEP 047"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 047 COMPLETED → STEP 048 광맥 상세 정보 UI

## STEP 047 — COMPLETED (2026-12-08)

개발자 화면 확인: 통과("확인완료" — 광맥 A 선택 시 작업 위치 3곳·광석 내려놓는 위치, B 선택 시 2곳·내려놓는 위치, 다른 광맥 선택·빈 땅 클릭 시 표시 사라짐). EditorSettings 임시 변경(KI-016)은 커밋하지 않음.
- Git: 이 완료 커밋(`git log --grep "STEP 047"`), GitHub push
- 다음 작업: STEP 048 광맥 상세 정보 UI

## STEP 048 — TEST_PENDING (2026-12-08)

광맥 상세 정보 UI. 개발자 결정: **오른쪽 세로 창**(위쪽 바 아래). UI/Veins: VeinInfoPanel(광맥 선택 시 열림 — 이름·상태·남은/처음 매장량·품위·경도·난이도·인원·캔 양, 값이 바뀔 때만 글자 갱신, 선택 변경 시 다른 광맥, 해제·X·광맥 아닌 물체 선택 시 닫힘, STEP 046 결정의 Stop/Resume 버튼 — OreVeins.TrySetStopped만 호출, 고갈이면 비활성), VeinInfoFormat(글자 형식). 장면: HUD/SafeArea/VeinPanel(480 × 700, 짙은 반투명, 글자 영어 — 기본 글꼴에 한글 없음). 상태 색: 채굴 중 초록·멈춤 주황·고갈 빨강.
문서: PROJECT_STRUCTURE(클래스·테스트 표, 폴더, 장면 구성), ART_GUIDE(정보 창 색).
테스트: 컴파일 오류 0 / EditMode 219/219(신규 VeinInfoFormatTests 3) / PlayMode 96/96(신규 VeinInfoPanelTests 6: 위치·크기·처음 닫힘, 실제 값·선택 변경·해제, 값 변화 반영, Stop/Resume, 고갈 표시, X·건물 선택 시 닫힘) / 에디터 화면 확인: 광맥 A(1.25 t 캔 뒤·광부 1명) 창에 798.75 / 800.00 t·4 g/t·3 / 10·1 / 3·1.25 t·Mining 표시, 광맥 B 고갈 상태 Depleted(Builds/Captures/step048_veinA_panel.png, step048_veinB_depleted.png). 참고: Unity 창이 뒤에 있으면 게임 화면이 다시 그려지지 않아 ScreenCapture가 옛 화면을 저장 → 카메라에 직접 그려서 저장하는 방식으로 촬영. PlayMode 테스트 중 MCP 연결 일시 끊김(KI-020) — 재시도로 결과 수신. EditorSettings 변경(KI-016)은 커밋하지 않음.
- 개발자 확인 필요: Play → 광맥을 누르면 오른쪽에 정보 창이 뜨고 값이 맞는지, 다른 광맥을 누르면 내용이 바뀌는지, Stop을 누르면 Stopped(주황)·Resume으로 바뀌는지, X나 빈 땅을 누르면 닫히는지, 창 위를 눌러도 선택이 풀리지 않는지
- Git: 이 단계 커밋(`git log --grep "STEP 048"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 048 COMPLETED → STEP 049 기본 채굴 계산 로직

## STEP 048 — COMPLETED (2026-12-08)

개발자 화면 확인: 통과("확인완료" — 광맥 선택 시 오른쪽 정보 창과 실제 값, 선택 변경 시 내용 변경, Stop/Resume, 창 위 터치 시 선택 유지, X·빈 땅으로 닫힘). EditorSettings 임시 변경(KI-016)은 커밋하지 않음.
- Git: 이 완료 커밋(`git log --grep "STEP 048"`), GitHub push
- 다음 작업: STEP 049 기본 채굴 계산 로직

## STEP 049 — COMPLETED (2026-12-08)

기본 채굴 계산 로직. 개발자 결정: **광부 1명·경도 1 암석에서 게임 1시간에 0.5 t**, **경도 효율 100%(경도 1) → 40%(경도 10) 직선**. Data: MiningDefinition(기본 채굴량 t/h·무른/단단한 암석 효율 %, 값 검사) + 카드 Configs/Mining/Mining_Default. Mining: MiningRates(정수 값: 500 kg/h, 1000‰ → 400‰), MiningCalculator(정수만 써서 같은 조건이면 어느 기기에서나 같은 양 — 효율 천분율(경도 3 = 86.7%, 6 = 66.7%), 채굴량 = 기본 kg/h × 인원 × 효율 × 분 ÷ 60 내림, 남은 매장량까지만, 분 단위 채굴은 누적 총량의 차이로 계산해 자투리 손실 없음, 잘못된 값(인원·경도·시간 범위 밖, 규칙 없음)은 0, 광맥 경도·인원 한도·멈춤·고갈 반영, 계산만 하고 광맥은 바꾸지 않음). MiningSystem에 규칙 카드 연결(Rules·Rates, 카드가 없거나 잘못되면 시작 오류). 예: 광맥 A 광부 3명 1시간 1,300 kg·하루 31.21 t, 광맥 B 2명 1시간 667 kg. 채굴 난이도·광부 능력치는 STEP 065, 실제 광맥 → 광석 재고 연결은 050~051.
문서: GAME_DESIGN(기본 채굴량 줄), PROJECT_STRUCTURE(클래스·테스트 표, 설정 카드 목록).
테스트: 컴파일 오류 0 / EditMode 227/227(신규 MiningCalculatorTests 8: 규칙 카드·잘못된 카드, 경도별 효율, 시간당 양, **같은 조건 = 같은 양(반복·무작위 1,000개가 공식과 일치)**, **분 단위 합 = 전체(배속 무관)**, 잘못된 값 0·넘침 없음, 광맥 남은 양·인원·고갈·멈춤 반영; DefinitionTests 기본값에 MiningDefinition 추가) / PlayMode 96/96(MiningSystemTests에 규칙 카드·계산 확인 추가) / PlayMode 중 MCP 일시 끊김(KI-020) 재시도로 결과 수신 / EditorSettings 변경(KI-016)은 커밋하지 않음. 화면 변화 없는 단계라 자동 테스트로 완료.
- Git: 이 단계 커밋(`git log --grep "STEP 049"`), GitHub push
- 다음 작업: STEP 050 광석 배치 및 품위 보존

## STEP 050 — COMPLETED (2026-12-08)

광석 배치 및 품위 보존. 개발자 결정: **저장소 안의 광석은 한 더미로 섞기**(품위는 섞인 평균). Economy: OreBatch(광석 kg + 금 mg + 출처 광맥, 품위는 계산값 — TryCreate·TrySplit(꺼낸 무게 비율만큼 금, 내림, 나머지 금은 남은 쪽)·TryMix(합, 같은 광맥끼리만 출처 유지)), Inventory 저장 v2(광석 더미의 금 gold, v1 저장도 불러옴 — 금 0): TryAddOre·TryRemoveOre, TryRemove·TryTransfer도 광석이면 금을 비율대로 함께 옮김(전부 꺼내면 금도 전부), GetOreGold·GetOreGrade·TotalOreGold, 결과 NotOre·InvalidBatch, InventorySystem.NewBatchId. Mining: OreVeinState 처음/캔/남은 금(남은 = 처음 − 캔이라 합이 정확), OreVeins.TryMineOre(캔 양과 그 금을 출처 광맥이 적힌 OreBatch로 — 나눠 캐도 금 합이 광맥 처음 금과 같음), VeinResult.InvalidBatch. OreBatch는 Economy에 두어 Mining → Economy 방향 참조만 사용.
문서: PROJECT_STRUCTURE(클래스·테스트 표, 저장 대상, 4.3 생산 흐름), DEVELOPMENT_RULES(36·37), GAME_DESIGN(광석 품위 줄).
테스트: 컴파일 오류 0 / EditMode 239/239(신규 OreBatchTests 5, InventoryOreTests 6 — **무작위 2,000번 넣기·꺼내기·이동 후 금 총량 그대로**, 저장 v2 왕복·v1 불러오기·손상 금 거부; OreVeinsTests에 캔 묶음 금 합 = 광맥 금 추가; InventoryTests 모르는 버전 거부를 v3으로) / PlayMode 96/96 / PlayMode 중 MCP 연결 끊김(KI-020)이 길게 이어졌으나 에디터는 정상 — 다시 연결된 뒤 결과 수신. 화면 변화 없는 단계라 자동 테스트로 완료. EditorSettings 변경(KI-016)은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 050"`), GitHub push
- 다음 작업: STEP 051 채굴 및 광석 재고 통합 테스트

## STEP 051 — COMPLETED (2026-12-08)

채굴 및 광석 재고 통합 테스트. 사전 분석: 게임 1분 → 광맥 채굴 → 광석 저장소로 이어지는 연결이 없어 통합 확인 대상이 없음 → 연결 부분을 최소로 추가. Mining: MiningProduction(게임 1분마다 광부가 있는 광맥을 계산기로 캐서 OreBatch로 광석 저장소 원광석 더미에 넣음 — 1 kg 미만 작업량은 광맥별로 다음 분에 이어 더해 손실 없음, 같은 분·이전 분은 무시, 시간 건너뛰면(불러오기) 건너뛴 시간은 생산 안 함, 남은 매장량까지만, 저장소 남은 공간을 먼저 확인해 그만큼만 캠 → 가득 차면 대기·경고 한 번·광석 버리지 않음, 광석 저장소는 매번 다시 찾음), MiningCalculator.WorkUnitsPerMinute·WorkUnitsPerKilogram, MiningSystem.Production(게임 버스의 GameMinutePassedEvent·GameTimeChangedEvent 구독, 재고 시스템·원광석 저장소 없으면 시작 오류). 시험 광맥에는 아직 광부가 없어 실제 게임 화면은 그대로(광부 배정은 STEP 064). 1 kg 미만 자투리는 저장하지 않음(광맥당 1 kg 미만).
문제와 해결: 첫 PlayMode 실행에서 2개 실패 — 재고가 새 게임을 시작하면 저장소 ID가 새로 발급되는데 생산이 처음 저장소 ID를 기억해 "가득 참"으로 멈춤 → 광석 저장소를 매번 다시 찾도록 수정하고 EditMode 테스트 추가.
문서: PROJECT_STRUCTURE(클래스·테스트 표), DEVELOPMENT_RULES(33 — 채굴 생산은 한 곳에서만).
테스트: 컴파일 오류 0 / EditMode 251/251(신규 MiningProductionTests 12: 매장량 감소 = 재고 증가(금·품위), 분 단위 합 = 전체 계산(인원 변경 포함), 광부 없음·멈춤·고갈, 고갈까지 전부 저장소로·음수 없음, 저장소 포화 시 대기·비우면 재개, 같은 분 한 번만·시간 건너뛰기, 배속 1x·2x·3x, 재고 새 게임 뒤 새 저장소, **무작위 20,000분 광석·금 총량 정확**, 잘못된 설정) / PlayMode 100/100(신규 MiningProductionSceneTests 4: 장면 연결, 광부 없으면 그대로, 실제 게임 시계 배속별 광맥 → 저장소, 일시 정지 중 생산 없음) / PlayMode 중 MCP 일시 끊김(KI-020) 재시도로 결과 수신 / EditorSettings 변경(KI-016)은 커밋하지 않음. 화면 변화 없는 단계라 자동 테스트로 완료. PHASE 06 완료.
- Git: 이 단계 커밋(`git log --grep "STEP 051"`), GitHub push
- 다음 작업: (개발자 요청 시) 테스트 기기에서 광맥 선택·정보 창 터치 확인 → STEP 052 광부 기본 데이터

## STEP 051 — 실기기 확인 (2026-12-08)

Android 개발 빌드 step051_dev.apk(70 MB, 310초, 오류 0) → Galaxy A52s 설치·실행(오류 로그 없음, 광맥 2개·저장소 3개 준비). adb 자동 탭: 광맥 A 선택 → 테두리·작업 위치 3곳·내려놓는 위치, 오른쪽 정보 창 실제 값(800.00 / 800.00 t, 4 g/t, 3 / 10, 0 / 3), Stop → Stopped(주황)·Resume → 원래대로(스크린샷 Builds/Screenshots/step051_device_veinA.png, step051_device_stopped.png). 광부가 없어 채굴량 0은 정상(배정은 STEP 064). 개발자 실기기 확인: 통과("확인완료" — 광맥 B 선택 시 내용 변경·작업 위치 2곳, Stop/Resume 터치, 창 위 터치 시 선택 유지, 빈 땅·X로 닫힘, 글자 읽기). 빌드 후 ProjectSettings.asset 임시 변경(KI-018)은 커밋하지 않음.
- 다음 작업: PHASE 07 STEP 052 광부 기본 데이터

## STEP 052 — COMPLETED (2026-12-08)

광부 기본 데이터. 사전 분석: 광부 유형 카드(WorkerType_Rookie — 능력치 0~100 범위·급여 범위·채용 비용)는 있으나 고용된 광부 한 명의 데이터는 없음 → 광맥 목록(OreVeins)과 같은 구조로 추가. Workers: WorkerStats(근력·지구력·숙련도·기술력, 각 0~100), WorkerState(EntityState — Worker ID·이름·유형 카드·능력치·하루 급여 $·경험치(쌓이기만, 상한 10억)·피로도(0 쌩쌩 ~ 100 완전히 지침)), WorkerRoster(유일한 변경 장소, ISaveable `workers.roster` v1: TryAddWorker·TryRemoveWorker(번호 재사용 없음)·TryAddExperience·TryChangeFatigue(0~100에서 멈춤)·TotalDailySalary, 검사 → 변경 → WorkerChangedEvent, 거절이면 그대로, 손상 저장 거부), WorkerChange·WorkerResult·WorkerChangedEvent·저장 데이터, WorkerSystem(GameBootstrap/Workers, InitOrder 3000, 유형 카드 목록 검사, 새 게임은 빈 명부). 장면 TestMine: GameBootstrap/Workers 추가(유형 카드 WorkerType_Rookie). 이름은 1~24자·한글 가능(화면 글꼴의 한글은 이후 UI 단계에서). 능력치 범위 검증·가중치·급여 기준은 STEP 053, 이름·능력치 생성은 055, 채용은 057.
문서: PROJECT_STRUCTURE(클래스·테스트 표, 장면 구성, 저장 대상), GAME_DESIGN(광부 데이터 줄), DEVELOPMENT_RULES(33 — 광부 데이터는 WorkerRoster로만).
테스트: 컴파일 오류 0 / EditMode 272/272(신규 WorkerRosterTests 21: 빈 명부, 광부별 모든 기본 데이터·고유 ID, **한 광부를 바꿔도 다른 광부는 그대로**, 피로도 0~100·넘침 없음, 경험치 늘기만·상한, 잘못된 요청 거절·변화 없음, 제거·번호 재사용 없음, 저장 왕복(한글 이름), 손상 데이터 12종·모르는 버전) / PlayMode 102/102(신규 WorkerSystemTests 2: 장면 설정·빈 명부·유형 카드, 게임 ID·게임 버스 알림). 화면 변화 없는 단계라 자동 테스트로 완료. EditorSettings 변경(KI-016)은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 052"`), GitHub push
- 다음 작업: STEP 053 광부 능력치 범위 및 검증

## STEP 053 — COMPLETED (2026-12-08)

광부 능력치 범위 및 검증. 개발자 결정: **채굴 효율 50%(능력치 0) ~ 150%(능력치 100), 150%가 상한** / **가중치 근력 50 · 숙련 30 · 기술 20**(지구력은 피로도용, STEP 066) / **하루 급여 $50 + 평균 능력치 × $1**(평균 50 → $100, $50~150). Data: WorkerRulesDefinition(효율 범위·가중치(합 100 검사)·급여 기준, 설정 한계 300%) + 카드 Configs/Workers/WorkerRules_Default(worker.rules). Workers: WorkerRules(정수 값, TryFrom), WorkerAbility(정수 계산 — 가중 점수, 효율(직선·내림·상한), CapEfficiency(나중 보너스도 범위 안), 평균 능력치, 급여(내림)). **능력치 범위(0~100) 밖이거나 규칙이 없으면 계산에 쓰지 않음**: Try 함수는 실패, 일반 함수는 효율 0(일 안 함)·급여 없음. WorkerSystem에 규칙 카드 연결(없거나 잘못되면 시작 오류), 장면 TestMine GameBootstrap/Workers에 카드 지정. 참고: 신입 유형 카드의 급여 범위($80~120)는 새 급여 기준(신입 능력치 범위로 약 $70~100)과 다름 → 유형 카드 정리는 STEP 054, 실제 급여 산정은 055. 실제 채굴에 효율을 연결하는 것은 STEP 065.
문서: PROJECT_STRUCTURE(클래스·테스트 표, 설정 카드 목록), GAME_DESIGN(능력치 규칙 줄).
테스트: 컴파일 오류 0 / EditMode 284/284(신규 WorkerAbilityTests 12: 카드 = 결정값, 가중치별 효율, **무작위 20,000명 모두 50~150%·같은 능력치 = 같은 결과·능력치가 오르면 효율이 줄지 않음**, 상한, **범위 밖 능력치 5종 → 효율 0·급여 없음**, 규칙 없음, 급여 계산·내림, 잘못된 카드 보고; DefinitionTests 기본값에 WorkerRulesDefinition 추가) / PlayMode 102/102(WorkerSystemTests에 규칙 카드·보통 광부 100% 확인 추가). 화면 변화 없는 단계라 자동 테스트로 완료. EditorSettings 변경(KI-016)은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 053"`), GitHub push
- 다음 작업: STEP 054 광부 유형 설정

## STEP 054 — COMPLETED (2026-12-09)

광부 유형 설정. 개발자 결정: **유형 5종 추천안 표 그대로**(능력치 범위·채용비), **유형 카드의 하루 급여 범위는 없애고 급여는 능력치 계산만**. Data: WorkerTypeDefinition에서 급여 범위 제거, 장단점 한 줄(Summary, 80자 이내, 채용 화면 STEP 058용 — 지금 글꼴에 한글이 없어 영어) 추가. 카드(Configs/Workers): Rookie(키 worker.rookie 유지 — 25-45/25-45/5-25/5-25, $100), Strong(70-90/40-60/20-40/10-30, $300), Enduring(40-60/75-95/20-40/15-35, $250), Veteran(55-75/50-70/75-95/40-60, $600), Technician(35-55/40-60/30-50/80-100, $450). 053 규칙으로 효율·급여: 신입 65~85%·$65~85, 근력형 93~113%·$85~105, 지구력형 79~99%·$87~107, 베테랑 108~128%·$105~125, 장비 전문가 92~112%·$96~116. 유형마다 가장 잘하는 것: 신입 = 가장 쌈, 근력형 = 급여 대비 채굴 최고, 지구력형 = 오래 일함(066), 베테랑 = 최고 효율(가장 비쌈), 장비 전문가 = 장비(PHASE 09). 장면 GameBootstrap/Workers 유형 목록 5종. 수치는 MVP 임시값(밸런스는 후반 단계).
문서: PROJECT_STRUCTURE(정의·테스트 표, 설정 카드 목록, 장면 구성), GAME_DESIGN(유형 표).
테스트: 컴파일 오류 0 / EditMode 297/297(신규 WorkerTypeTests 13: 5종 유효·키, 유형별 범위·채용비, 효율·급여 범위 = 규칙 계산, **유형마다 가장 잘하는 것이 다름**, 모든 후보 능력치 유효; DefinitionTests 급여 범위 검사 → 장단점 줄 검사로 교체) / PlayMode 102/102(WorkerSystemTests에 5종 확인 추가). 화면 변화 없는 단계라 자동 테스트로 완료. EditorSettings 변경(KI-016)은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 054"`), GitHub push
- 다음 작업: STEP 055 채용 후보 생성

## STEP 055 — COMPLETED (2026-12-09)

채용 후보 생성. 개발자 결정: **유형 등장 비율 신입 35 · 근력 20 · 지구력 20 · 장비 15 · 베테랑 10**, **영어 이름 목록**(지금 글꼴에 한글 없음). Core: EntityKind.Candidate = 10(끝에 추가), GameRandom(SplitMix64 — 같은 시드 = 같은 숫자, 모든 기기 동일, 상태가 숫자 하나라 저장·이어 쓰기 가능, Range·PickWeighted). Data: WorkerTypeDefinition에 후보 등장 가중치(CandidateWeight) 추가·5종 카드에 결정값, WorkerNamesDefinition(이름 11자·성 12자 이내, 글자·-·' 만, 중복 검사) + 카드 WorkerNames_English(30 × 30 = 900가지). Workers: WorkerCandidate(Candidate ID·이름·유형·능력치·급여·채용비, IsValid), CandidateGenerator(가중치로 유형 → 유형 범위 안 능력치 → 이름 → 능력치 급여·채용비, 설정 검사), WorkerSystem(이름 카드 연결, Candidates, NewCandidateId — 유형은 Inspector 순서로 넘겨 같은 시드 = 같은 후보 보장). 장면 GameBootstrap/Workers에 이름 카드 지정. 예: 시드 55 첫 후보 Gus Brooks(신입, 39/26/20/17, $75/일, 채용비 $100). 목록 크기·갱신 주기·중복 방지·저장은 STEP 056.
문서: PROJECT_STRUCTURE(클래스·정의·테스트 표, ID 종류, 설정 카드 목록), GAME_DESIGN(채용 후보 줄).
테스트: 컴파일 오류·경고 0 / EditMode 309/309(신규 GameRandomTests 4: 기준값 고정·같은 시드·상태 이어 쓰기·고른 분포·가중치; CandidateGeneratorTests 8: 결정값, **같은 시드 = 같은 후보**, 고정 시드 첫 후보 3명 고정값, 5,000명 유효·유형 범위·급여·채용비·이름, 범위 양끝 등장, **2만 명 유형 비율 = 결정값**, 가중치 0 제외, 잘못된 설정·ID 거부; IdSystemTests에 Candidate = 10 고정 확인) / PlayMode 102/102(WorkerSystemTests에 생성기·Candidate ID·후보 확인). 화면 변화 없는 단계라 자동 테스트로 완료. EditorSettings 변경(KI-016)은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 055"`), GitHub push
- 다음 작업: STEP 056 채용 시장 및 후보 갱신

## STEP 056 — COMPLETED (2026-12-09)

채용 시장 및 후보 갱신. 개발자 결정: **후보 4명**, **게임 1일마다(자정) 목록 전체 교체**, **채용된 후보 자리는 다음 갱신까지 빈칸**. Data: WorkerRulesDefinition에 채용 시장 설정(후보 수 4 — 1~10, 갱신 주기 1일 — 1~30) 추가, 카드 WorkerRules_Default에 저장. Workers: RecruitmentMarket(ISaveable `workers.recruitment` v1 — 새 게임은 꽉 찬 목록, OnDayStarted로 갱신일이 되면 목록 전체 교체(시간을 건너뛰어도 한 번), TryRemoveCandidate(채용 STEP 057이 부름), 중복 방지: 후보마다 새 Candidate ID·목록 안과 고용 광부의 이름과 겹치면 다시 만듦, 난수 상태를 저장해 불러와도 다음 목록이 똑같이 이어짐, 손상 데이터 거부), RecruitmentChange·RecruitmentChangedEvent·RecruitmentSaveData·CandidateSaveData, WorkerRoster.HasWorkerNamed, WorkerSystem(Market 생성, GameDayStartedEvent 구독·해제, 새 게임 시드는 무작위). 돈을 내고 바로 새로 고치는 기능은 MVP 범위 밖이라 넣지 않음. 전체 저장 파일 연결은 STEP 107~109.
문서: PROJECT_STRUCTURE(클래스·정의·테스트 표, 저장 대상), GAME_DESIGN(채용 시장 줄), DEVELOPMENT_RULES(33 — 후보 목록은 RecruitmentMarket으로만).
테스트: 컴파일 오류·경고 0 / EditMode 320/320(신규 RecruitmentMarketTests 11: 카드 = 결정값, 새 게임 꽉 찬 목록, **같은 시드 = 같은 목록**, 새 날 전체 교체, 갱신 3일·시간 건너뛰기, **채용된 자리는 다음 목록까지 빈칸**·두 번 제거 불가, **이름 중복 없음(목록 안·고용 광부)**, 저장 왕복·다음 목록 동일, 새 게임 초기화, 손상 데이터 거부, 잘못된 설정 거부) / PlayMode 103/103(WorkerSystemTests에 장면 시장 4명·날 시작 이벤트로 갱신 추가). 화면 변화 없는 단계라 자동 테스트로 완료. EditorSettings 변경(KI-016)은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 056"`), GitHub push
- 다음 작업: STEP 057 광부 채용 거래

## STEP 057 — COMPLETED (2026-12-09)

광부 채용 거래. 개발자 결정: **고용 상한 8명**(광맥 자리 5 + 장비 운전·교대 여유). Data: WorkerRulesDefinition에 고용 상한(8, 1~100) 추가, 카드 WorkerRules_Default에 저장. Workers: WorkerHiring(유일한 채용 장소 — TryHire: 검사(후보가 목록에 있음·값 유효·8명 미만·자금 충분) → 새 거래 번호로 채용비 한 번 지급(`hire.worker`) → 후보 값 그대로 광부 등록(경험치·피로도 0) → 후보를 목록에서 제거 → WorkerHiredEvent 한 번. 실패하면 아무것도 안 바뀜. **연속 클릭**: 두 번째 요청은 후보가 이미 없어 거절, 채용 처리 중(이벤트 안)에 다시 채용하면 Busy로 거절. 검사 후 등록이 실패하면(원래 일어나지 않음) 환불 `hire.refund`. CheckHire는 바꾸지 않고 결과만 알려 줌(058 버튼 회색 표시용)), HireResult, WorkerHiredEvent, WorkerRoster.CanAddWorker, WorkerSystem.Hiring(EconomySystem 지갑 필요). 매일 급여 지급은 STEP 060.
문서: PROJECT_STRUCTURE(클래스·정의·테스트 표), GAME_DESIGN(채용 줄), DEVELOPMENT_RULES(33 — 채용은 WorkerHiring.TryHire 하나로).
테스트: 컴파일 오류·경고 0 / EditMode 330/330(신규 WorkerHiringTests 10: 카드 = 8명, **채용비 한 번·광부 등록·후보 제거·알림 한 번**, **연속 10번 클릭에도 한 번만 지급**, 채용 중 재채용 Busy, 돈 부족은 그대로·딱 맞는 돈은 성공(잔액 0), **8명이면 거절·한 명 나가면 다시 가능**, 어제·모르는 후보 거절, 4명 채용 후 잔액·급여 합 일치, 잘못된 설정 거부) / PlayMode 104/104(WorkerSystemTests에 게임 지갑으로 채용·두 번째 클릭 거절 추가). 화면 변화 없는 단계라 자동 테스트로 완료. EditorSettings 변경(KI-016)은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 057"`), GitHub push
- 다음 작업: STEP 058 채용 및 능력치 비교 UI(끝나면 실기기 확인)

## STEP 058 — TEST_PENDING (2026-12-09)

채용 및 능력치 비교 UI. 개발자 결정: **왼쪽 아래 Hire 버튼으로 열기**, **후보 카드 4장 가로 한 줄**, **열려 있어도 게임 시간은 흐름**. UI/Workers: HirePanel(머리줄 — 제목·Workers 지금/최대·다음 목록까지 남은 게임 시간·X, 카드 4장, 결과 문구. 열려 있을 때만 매 프레임 확인 — 새 목록이면 카드 다시 그림, 채용된 후보는 그 자리만 "Hired" 빈 카드(다른 카드는 제자리), 돈·인원이 바뀌면 버튼만 갱신. 채용 버튼은 WorkerHiring.TryHire만 호출, 버튼 상태·글자는 CheckHire — Hire $비용 / Need $비용 / Roster full), CandidateCardView(임시 초상화 = 유형 색 네모 + 머리글자, 이름, 유형, 능력치 막대 4개 STR·END·SKL·TEC와 숫자, 작업 적합도 = Mining %(STEP 053 채굴 효율), 하루 급여, 장단점 한 줄, 채용 버튼), HireFormat(글자·색). 장면 TestMine: HUD/SafeArea에 HireButton(220 × 110)·HirePanel(위쪽 바 아래 전체), HUD 루트에 HirePanel. 글자는 영어(글꼴에 한글 없음).
문서: PROJECT_STRUCTURE(폴더·클래스·테스트 표, 장면 구성), GAME_DESIGN(채용 화면 줄), ART_GUIDE(채용 화면 색·임시 초상화).
테스트: 컴파일 오류·경고 0 / EditMode 333/333(신규 HireFormatTests 3) / PlayMode 110/110(신규 HirePanelTests 6: 버튼 위치·크기·처음 닫힘·카드 한 줄·열면 지도 터치 막힘·X, 카드 = 실제 후보 값, 채용 버튼 연속 2번 → 한 번만 지급·그 카드만 빈칸, 돈 부족 Need·회색, 8명 Roster full, 열려 있을 때 새 목록 반영) / 개발용 APK 빌드 성공(Builds/Android/step058_dev.apk) / **실기기 확인: 미실행(기기 연결 대기)**. EditorSettings(KI-016)·빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 058"`), GitHub push
- 다음 작업: 실기기(Galaxy A52s)에서 채용 화면 확인 → 개발자 "확인완료" 후 STEP 058 COMPLETED

## STEP 058 — COMPLETED (2026-12-09)

실기기(Galaxy A52s, 2400 × 1080) 확인. 개발용 APK 설치 후 Hire 버튼으로 채용 화면 열기 → 카드 4장 한 줄(유형 색 초상화·이름·유형·능력치 막대 4개·Mining %·하루 급여·장단점·채용 버튼) → 채용 1명: 돈 $10,000 → $9,900, Workers 0/8 → 1/8, 그 카드만 제자리에서 "Hired", 결과 문구 "Hired Cal Brooks!", 열려 있는 동안 게임 시간 흐름 확인. **기기에서 찾은 문제**: 채용 화면 아래 결과 문구 뒤로 Hire 버튼 글자가 비쳐 겹침 → 화면이 열려 있는 동안 Hire 버튼을 숨기고 닫으면 다시 보이게 수정(HirePanel.SetOpen), HirePanelTests에 숨김·복귀 확인 추가. 다시 빌드·설치 후 겹침 없음 확인. 개발자 직접 확인 후 "확인완료".
테스트: 컴파일 오류 0 / EditMode 333/333 / PlayMode 110/110 / 개발용 APK 재빌드 성공(오류 0) / 실기기 확인: 통과(개발자 확인완료). EditorSettings(KI-016)·빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 수정 커밋 fecbac0, 완료 기록 커밋(`git log --grep "STEP 058"`), GitHub push
- 다음 작업: STEP 059 고용 광부 목록 및 해고

## STEP 059 — TEST_PENDING (2026-12-09)

고용 광부 목록 및 해고. 개발자 결정: **Hire 옆 Crew 버튼으로 열기**, **해고는 무료**(채용비 돌려받지 않음), **해고 전 확인 창**, **일하던 광부도 바로 해고·작업 자동 해제**. Workers: WorkerDismissal(유일한 해고 장소 — TryDismiss: 고용된 광부인지 → IWorkerLinks가 모두 자리를 풀어 줌 → 남은 연결 0 확인 → 명부에서 제거(번호 재사용 없음) → WorkerDismissedEvent 한 번. 돈은 건드리지 않음. 두 번째 요청은 광부가 없어 UnknownWorker, 해고 이벤트 안 재해고는 Busy, 연결이 남으면 LinksRemain으로 광부를 그대로 둠), IWorkerLinks + VeinWorkerLinks(광맥 작업 자리 — OreVeins.TryRemoveWorker), DismissResult, WorkerDismissedEvent, WorkerSystem.Dismissal(MiningSystem 필요). 장비 운전석은 장비가 생기는 STEP 072에서 IWorkerLinks로 추가(AddLinks). UI/Workers: CrewPanel(머리줄 Crew·Workers·Payroll·X, 왼쪽 목록 2열 × 4줄, 오른쪽 상세, 확인 창, 결과 문구, 해고 후 다음 광부 선택, 열려 있는 동안 Hire·Crew 버튼 숨김), CrewRowView, WorkerDetailView(능력치·Mining·급여·XP·Fatigue·Job·Fire), CrewFormat. HirePanel도 열려 있는 동안 Crew 버튼을 숨김. 장면 TestMine: HUD/SafeArea에 CrewButton·CrewPanel, HUD 루트에 CrewPanel.
**작업 중 찾아 고친 것**: ① 광부가 없을 때 처음 열면 Fire 버튼이 눌리는 상태로 남음(PlayMode 테스트 실패로 발견) → 열 때마다 전체 다시 그림. ② 실기기 화면에서 목록 오른쪽 줄이 상세 칸에 16 px 걸침 → 칸 폭 560 → 548, 침범 검사 테스트 추가. ③ 배경 너머로 지도가 비침 → 배경 불투명도 0.92 → 0.97.
문서: PROJECT_STRUCTURE(폴더·클래스·테스트 표, 장면 구성), GAME_DESIGN(광부 목록·해고 줄), ART_GUIDE(목록 화면 색), DEVELOPMENT_RULES(33 — 해고는 Dismissal.TryDismiss 하나로, 광부 ID를 드는 새 시스템은 IWorkerLinks 등록).
테스트: 컴파일 오류 0 / EditMode 343/343(신규 WorkerDismissalTests 8, CrewFormatTests 2) / PlayMode 115/115(신규 CrewPanelTests 5) / 개발용 APK 빌드 성공(Builds/Android/step059_dev.apk) / 실기기(제가 화면을 찍어 확인): 빈 목록 안내, 3명 채용 → 목록·상세·Payroll, Fire → 확인 창 → 해고: 돈 그대로($9,150), Workers 3 → 2, Payroll $280 → $201, 다음 광부 선택, "… has left the mine." 확인. **개발자 실기기 확인: 대기**. 빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 059"`), GitHub push
- 다음 작업: 개발자 실기기 확인 → "확인완료" 후 STEP 059 COMPLETED

## STEP 059 — COMPLETED (2026-12-09)

개발자 실기기(Galaxy A52s) 확인 "확인완료": Crew 버튼으로 목록 열기, 줄을 눌러 상세 전환, Fire → 확인 창 → Cancel이면 그대로·Fire면 해고(돈 그대로, 인원·급여 합 감소), 닫고 다시 채용하면 목록에 반영. 코드 변경 없음(구현 커밋 e6e983d).
테스트: EditMode 343/343 / PlayMode 115/115(구현 커밋 때 실행) / 실기기 확인: 통과(개발자 확인완료). 광부를 광맥에 배치하는 기능은 STEP 064라 "일하던 광부 해고 시 광맥 자리 해제"는 자동 테스트로만 확인.
- Git: 완료 기록 커밋(`git log --grep "STEP 059"`), GitHub push
- 다음 작업: STEP 060 급여 및 인력 경영 테스트

## STEP 060 — TEST_PENDING (2026-12-09)

급여 및 인력 경영 테스트. 개발자 결정: **매일 자정, 그 순간 고용된 광부에게 하루치 전액**, **돈이 모자라면 밀린 급여 기록·일 멈춤(Unpaid)**, **Crew 화면 표시 + 지급 알림**. Workers: Payroll(ISaveable `workers.payroll` v1, 유일한 급여 지급 장소 — 끝난 날을 한 번만 지급(PaidThroughDay), 밀린 급여 먼저(`wage.backpay`) → 하루 급여(`wage.daily`), 명부 순서, 지급마다 새 거래 번호, 자금은 0 밑으로 안 감, 못 받은 광부는 밀린 급여로 기록·IsUnpaid, 해고하면 밀린 급여 사라짐, 새 게임은 지난 날 지급 안 함, 손상 데이터 거부), PayrollPaidEvent, PayrollSaveData, OwedWageSaveData, WorkerSystem.Payroll(날 시작 이벤트에서 급여 먼저 → 새 후보 목록). UI: CrewPanel 머리줄 Next pay in·Owed(빨강), 목록 Unpaid(빨강)·상세 밀린 금액, PayrollNotice(자정 알림 4초, 모자라면 빨강), CrewFormat 급여 글자. 장면: CrewPanel/NextPayText, Detail/OwedText, SafeArea/PayrollNotice, HUD 루트에 PayrollNotice. 일을 시키는 규칙은 STEP 064부터 IsUnpaid를 확인(DEVELOPMENT_RULES 33).
**인력 구성별 비용 비교**(4명, 유형 능력치 범위 가운데, 30일 = 채용비 + 급여 30일): 신입 $75/일·4명 $300/일·채용 $400·채굴 75%·100% 채굴당 $100.0/일·30일 $9,400 | 근력형 $95·$380·$1,200·103%·$92.2·$12,600 | 지구력형 $97·$388·$1,000·89%·$109.0·$12,640 | 장비 전문가 $106·$424·$1,800·102%·$103.4·$14,520 | 베테랑 $115·$460·$2,400·118%·$97.5·$16,200. 신입이 가장 싸고 베테랑이 가장 비쌈, 채굴 효율당 비용은 근력형이 가장 쌈(STEP 054 의도와 일치). 수치는 MVP 임시값.
**작업 중 고친 것**: STEP 059 문서 PROJECT_STRUCTURE의 WorkerSystem 줄 끝 표 칸이 깨져 있던 것("| STEP 052·…·057 |·059 |")을 바로잡음.
테스트: 컴파일 오류 0 / EditMode 355/355(신규 PayrollTests 11: 하루 한 번·같은 날/옛날 무시, 10일 = 10번, 돈 부족 → 밀린 급여·다음 날 먼저 지급, 해고하면 밀린 급여 사라짐, 저장 왕복·손상 거부, **40일 무작위 채용·해고 반복 → 쓴 돈 = 채용비 + 자정마다 고용된 광부 급여 합 정확히 일치**, 구성별 비용 비교; CrewFormatTests 1 추가) / PlayMode 117/117(CrewPanelTests 2 추가: Next pay·Owed·Unpaid 표시와 해소, 지급 알림·빨강·열린 화면 위) / 개발용 APK 빌드 성공(Builds/Android/step060_dev.apk) / 실기기(제가 화면을 찍어 확인): 2명 채용 후 Crew에 "Next pay in 17h 17m"·Payroll $172, 3배속으로 자정을 넘기자 $9,600 → $9,428(−$172)·"Paid wages $172" 알림·Next pay in 23h 53m. 돈 부족(Unpaid) 화면은 기기에서 돈을 줄일 방법이 아직 없어 자동 테스트로만 확인. **개발자 실기기 확인: 대기**. 빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 060"`), GitHub push
- 다음 작업: 개발자 실기기 확인 → "확인완료" 후 STEP 060 COMPLETED → PHASE 07 끝, 다음 STEP 061(캐릭터 이동 기반), STEP 062 끝나면 실기기 확인 일정

## STEP 060 — COMPLETED (2026-12-09)

개발자 실기기(Galaxy A52s) 확인 "확인완료": Crew 화면 Next pay 시간 감소, 자정에 "Paid wages" 알림과 돈이 하루 급여만큼 감소, 인원을 바꾸면 바뀐 인원만큼 지급. 코드 변경 없음(구현 커밋 895ed61). PHASE 07(광부 채용 및 인력 관리, STEP 054~060) 완료.
테스트: EditMode 355/355 / PlayMode 117/117(구현 커밋 때 실행) / 실기기 확인: 통과(개발자 확인완료). 돈 부족(Unpaid) 화면은 자동 테스트로만 확인.
- Git: 완료 기록 커밋(`git log --grep "STEP 060"`), GitHub push
- 다음 작업: STEP 061 캐릭터 이동 기반(PHASE 08 시작, STEP 062 끝나면 실기기 확인)

## STEP 061 — COMPLETED (2026-12-09)

캐릭터 이동 기반(PHASE 08 시작). 개발자 결정: **광부 걷는 속도 초당 2.5 m**, **걸을 수 있는 지도는 게임 시작 때 계산**(구운 파일 없음). Core: WorldScale.MinerWalkSpeed 2.5. AI: NavMap(NavMeshSurface를 시작 때 BuildNavMesh·걸린 시간 기록, TrySnap 1 m, HasFullPath), CharacterMover(NavMeshAgent로 MoveTo — 지도 없음·지도 밖·길 없음은 출발 전 거절, 도착 0.3 m, 길 막힘 Blocked·3초 제자리 Stuck, Arrived·Failed 이벤트, Stop; 배속·일시 정지는 Time.timeScale을 그대로 따름), MoveState, MoveFailure. 장면 TestMine: Navigation(NavMeshSurface + NavMap, 물리 Collider 기준, Humanoid 기본 에이전트 — ProjectSettings 변경 없음), TestWalker(테스트 공간의 이동 시험 캡슐 — 광부 Prefab은 STEP 062), 건물 Body 5·광맥 Rock 2·트럭·굴착기에 Not Walkable 볼륨.
**작업 중 찾아 고친 것**: ① 상자·구 Collider는 속이 빈 면으로 계산되어 건물 안쪽 바닥(y 0.02)과 지붕(y 3.02)이 걸을 수 있는 섬으로 남음(PlayMode 테스트 2개 실패로 발견) → 각 장애물에 NavMeshModifierVolume(Not Walkable) 추가. ② 지도를 Awake에서 만들면 볼륨이 아직 등록 전(OnEnable 전)이라 빠짐 → Start에서 만들도록 바꿈(실행 순서 -500이라 캐릭터 Start보다 먼저).
에디터에서 지도 계산 시간 16~33 ms(실기기 시간은 STEP 062 기기 확인 때 로그로 측정). 광부를 실제로 걷게 하는 것은 STEP 063~064.
테스트: 컴파일 오류 0 / EditMode 356/356(WorldScaleTests 1 추가) / PlayMode 123/123(신규 NavigationTests 6: 지도·장애물·경계, 건물 돌아가기, 속도 1배·3배·일시 정지, 걸을 수 없는 목적지 거절, Stop, 가는 길 막힘 포기) / 실기기 확인: 미실행(화면 변화가 없는 기반 단계 — STEP 062 끝나고 기기 확인). EditorSettings(KI-016) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 061"`), GitHub push
- 다음 작업: STEP 062 광부 Prefab 및 데이터 연결(끝나면 실기기 확인)

## STEP 062 — TEST_PENDING (2026-12-09)

광부 Prefab 및 데이터 연결. 개발자 결정: **광석 저장소 옆에 줄지어 등장**, **해고하면 바로 사라짐**, **유형 색 캡슐 + 선택했을 때만 머리 위 이름표**, **STEP 061 시험 캡슐(TestWalker) 삭제**. Workers: MinerView(광부 물체 — Bind로 SelectableObject에 광부 ID·이름, 유형 색은 MaterialPropertyBlock, 데이터는 명부에서만), MinerSpawner(WorkerChangedEvent로 생성·즉시 제거, 광부마다 정확히 하나, 시작 때·명부가 이벤트 없이 바뀌면 Sync — 불러오기는 STEP 109가 Sync 호출, 자리 4열 × 2줄 1.5 m), WorkerTypeColors(HireFormat에서 옮김 — 채용 화면과 같은 색). UI: MinerNameTag(선택한 광부 머리 위 이름표). Prefab `Prefabs/Workers/Miner`(TestWalker를 바탕으로 — 몸통 CapsuleCollider를 Selectable 레이어에, NavMeshAgent 반지름 0.35·높이 1.75·속도 2.5, CharacterMover). 장면 TestMine: Miners(MinerSpawner, SpawnPoint (-2, 0, -6)), HUD/SafeArea/MinerNameTag, TestWalker 삭제. NavigationTests는 채용한 광부로 시험하도록 바꿈. 광부는 아직 서 있기만 함(상태 머신 STEP 063).
문서: PROJECT_STRUCTURE(폴더·클래스·테스트 표, 장면 구성), GAME_DESIGN(광산의 광부 줄), DEVELOPMENT_RULES(33 — 광부 물체는 MinerSpawner만, 불러오기 뒤 Sync), ART_GUIDE(임시 광부 캐릭터·유형 색).
테스트: 컴파일 오류 0 / EditMode 358/358(신규 MinerPrefabTests 2) / PlayMode 129/129(신규 MinerSpawnTests 6: 새 게임 광부 없음·등장 자리, 채용 → 하나·ID·이름·색·지도 위, 8명 떨어져 섬, 탭 선택·이름표·해고 즉시 사라짐, 새 게임·불러오기 후 맞춤, 장면 재로드 후 복원. 작업 중 색 비교가 소수점 끝자리 차이로 1번 실패 → 허용 오차 0.01로 고침) / 개발용 APK 빌드 성공(Builds/Android/step062_dev.apk) / 실기기(제가 화면을 찍어 확인, Galaxy A52s): 걸을 수 있는 지도 계산 **46 ms**, 3명 채용 → 광석 저장소 옆에 유형 색 광부 3명(보라·초록·보라), 초록 광부 탭 → 선택 테두리 + "Flora Miller" 이름표, Crew에서 1명 해고 → 그 광부만 바로 사라지고 2명 남음. **개발자 실기기 확인: 대기**. EditorSettings(KI-016)·빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 062"`), GitHub push
- 다음 작업: 개발자 실기기 확인 → "확인완료" 후 STEP 062 COMPLETED → STEP 063 광부 상태 머신

## STEP 062 — COMPLETED (2026-12-09)

개발자 실기기(Galaxy A52s) 확인 "확인완료": Hire로 채용하면 광석 저장소 옆에 유형 색 광부가 나타남, 광부를 탭하면 선택 테두리와 머리 위 이름표, 빈 곳 탭하면 사라짐, Crew에서 해고하면 그 광부만 바로 사라짐. 코드 변경 없음(구현 커밋 c9fbc6b).
테스트: EditMode 358/358 / PlayMode 129/129(구현 커밋 때 실행) / 실기기 확인: 통과(개발자 확인완료). 기기 지도 계산 46 ms.
- Git: 완료 기록 커밋(`git log --grep "STEP 062"`), GitHub push
- 다음 작업: STEP 063 광부 상태 머신

## STEP 063 — COMPLETED (2026-12-11)

광부 상태 머신. 개발자 결정: **작업 종료 = 일을 마무리하는 짧은 단계(게임 5분) 뒤 대기**, **불러오면 모두 대기에서 시작(상태 저장 안 함)**, **Crew 화면에 상태 표시**, **급여를 못 받은 광부는 일 시작 거부 + 급여일에 Unpaid가 되면 하던 일 즉시 멈춤**. AI: StateMachine<TState>(범용 — 상태 하나, 허용 목록, TryChange·Force, 알리는 도중 전환 거절; STEP 080 차량에서 다시 씀). Workers: MinerActivities(광부마다 상태 머신, 유일한 광부 상태 변경 장소 — 대기 → 이동·휴식, 이동 → 대기·채굴·운전·휴식, 채굴·운전 → 작업 종료 → 대기, 휴식 → 대기; Stop 긴급 정지; 새 광부 대기·해고하면 잊음·ResetToRoster), MinerActivity, MinerActivityResult, MinerActivityChangedEvent, WorkerSystem.Activities. UI: CrewFormat 상태 글자·색, CrewRowView 상태(오른쪽 위), WorkerDetailView Status 줄. 일이 없을 때 Job 글자를 "Job: Idle" → "Job: None"으로 바꿈(상태 Idle과 겹치지 않게). 장면: CrewPanel 목록 줄 ActivityText 8개, Detail StatusText. 실제로 상태를 바꾸는 작업 배정은 STEP 064.
문서: PROJECT_STRUCTURE(클래스·테스트 표, 장면 구성), GAME_DESIGN(광부 상태 줄), DEVELOPMENT_RULES(33 — 광부 상태는 Activities로만, 불러온 뒤 ResetToRoster, 다른 유닛도 StateMachine 사용).
테스트: 컴파일 오류 0 / EditMode 370/370(신규 StateMachineTests 4, MinerActivitiesTests 8 — **6 × 6 모든 전환이 규칙표와 같음, 무작위 요청 3,000번에도 광부마다 상태 하나**(완료 기준: 동시에 여러 작업 상태 없음), 실제 Payroll로 돈 부족 → 그 광부만 멈춤. 작업 중 테스트 광부 이름이 24자를 넘어 1번 실패 → 짧은 이름으로 고침) / PlayMode 130/130(CrewPanelTests 1 추가: 목록·상세 상태 표시·색·변경 따라감·글자 겹침 없음) / 개발용 APK 빌드 성공(Builds/Android/step063_dev.apk) / 실기기(제가 화면을 찍어 확인, Galaxy A52s): 2명 채용 후 Crew 목록 줄 오른쪽 위 "Idle", 상세 "Status: Idle · Job: None", 글자 겹침 없음. 상태를 바꾸는 기능이 아직 없어 개발자 기기 확인은 STEP 064와 함께. EditorSettings(KI-016)·빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 063"`), GitHub push
- 다음 작업: STEP 064 광부 작업 배정(끝나면 실기기 확인)

## STEP 064 — TEST_PENDING (2026-12-11)

광부 작업 배정. 개발자 결정: **광맥 창에서 광부 고르기**(Assign → 광부 고르기 창), **해제하면 대기 장소로 걸어서 복귀**, **도착해 채굴 중인 광부만 생산**, **급여를 못 받은 광부는 배정 거부·급여일에 Unpaid가 되면 일자리 잃음**. Workers: MinerJobs(유일한 배정·해제 장소 — TryAssign·TryCancel·Check, 광부 하나에 일 하나, 작업 위치 번호 = 가장 앞의 빈 번호, 대기·이동 중인 광부만 배정, 광맥에서 빠진 광부는 자리 지움, 저장 안 함 — ResetToVeins), AssignResult, MinerJobChangedEvent, MinerWorkController(매 프레임 일자리와 상태를 맞춤: 대기 → 이동 → 도착하면 채굴, 해제하면 작업 종료 → 대기 → 자기 자리로 걷기, 못 가면 해제), WorkerSystem.Jobs, MinerSpawner.Miners·TryGetHome. Mining: MiningProduction.IsWorkerWorking 거르개·CountWorking(WorkerSystem이 채굴 중인 광부만으로 설정). UI: VeinCrewView·VeinCrewRowView(광맥 창 작업 위치 3줄, 이름·상태 / Free spot, 빨간 X), MinerPickerPanel·MinerPickRowView(광맥 창 왼쪽 고르기 창, 카드 2열, 배정 불가 광부는 흐리게 + 이유), JobFormat. 장면: VeinPanel 892 높이 + SpotRow1~3 + 초록 Assign, MinerPicker, Miners에 MinerWorkController.
문서: PROJECT_STRUCTURE(클래스·테스트 표, 장면 구성), GAME_DESIGN(작업 배정 줄), DEVELOPMENT_RULES(33 — 배정은 Jobs로만, 불러온 뒤 ResetToVeins, 생산은 채굴 중인 광부만), KNOWN_ISSUES(KI-021).
테스트: 컴파일 오류 0 / EditMode 377/377(신규 MinerJobsTests 7 — 자리 순서·최대 인원, 하나에 일 하나, 거절은 아무것도 안 바꿈, 급여일 Unpaid → 일자리 잃음, 불러온 뒤 다시 만듦, 무작위 배정·해제에도 규칙 유지, 생산은 채굴 중인 광부만) / PlayMode 135/135(신규 MinerWorkTests 5 — 실제 장면에서 걸어가 도착 뒤에만 채굴·생산, 3명 3자리·4번째 거절, 해제 → 작업 종료 → 걸어서 복귀, 걷는 중 해제·재배정, 광맥 창 Assign → 고르기 → X. 처음 실행에서 9개 실패 → 원인 3가지 고침: ① 테스트가 광맥을 새로 만들면 광맥 물체가 옛 ID를 들고 있어 작업 위치를 못 찾음 → 자리 키로도 찾고 다시 연결, ② 길찾기 테스트의 광부를 새 작업 관리자가 집으로 걷게 함 → 그 테스트에서만 관리자 끔, ③ 옛 생산 테스트의 가짜 광부는 채굴 상태가 아님 → 그 테스트에서만 거르개 끔) / 개발용 APK 빌드 성공(Builds/Android/step064_dev.apk) / 실기기(제가 화면을 찍어 확인, Galaxy A52s): 2명 채용 → 광맥 A 선택 → Assign → 고르기 창에 두 광부(Idle·Mining %) → 고르면 걸어가서 Mining, Ore가 늘어남, 두 번째 광부는 Moving 후 Mining, X를 누르면 Free spot이 되고 광석 저장소 옆으로 걸어 돌아감, 오류 로그 없음. adb의 아주 짧은 탭으로 고르면 광맥 창까지 닫히는 현상 발견(0.2초 누르기에선 없음, KI-021). EditorSettings(KI-016)·빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 064"`), GitHub push
- 다음 작업: 개발자 실기기 확인 → "확인완료" 후 STEP 064 COMPLETED → STEP 065 능력치 기반 자동 채굴

## STEP 064 — COMPLETED (2026-12-11)

개발자 실기기(Galaxy A52s) 확인 "확인완료": 채용 → 광맥 선택 → 작업 위치 줄과 초록 Assign → 광부 고르기 → 광부가 걸어가 Mining·Ore 증가 → X로 해제하면 Free spot·광석 저장소 옆으로 걸어 복귀. 문제 보고 없음. 코드 변경 없음(구현 커밋 63faf5e). KI-021(adb의 아주 짧은 탭)은 기록 유지, 이후 단계에서 다시 보이면 입력 보완.
테스트: EditMode 377/377 / PlayMode 135/135(구현 커밋 때 실행) / 실기기 확인: 통과(개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 064"`), GitHub push
- 다음 작업: STEP 065 능력치 기반 자동 채굴

## STEP 065 — TEST_PENDING (2026-12-11)

능력치 기반 자동 채굴. 개발자 결정: **근력이 경도 감소를 줄여 줌**, **고갈되면 일을 마치고 대기 장소로 걸어서 복귀**, **광맥 창 광부 줄에 그 광맥에서의 채굴 속도(t/h) 표시**. 채굴량 = 채굴 중인 광부마다 기본 0.5 t/h × 능력치 효율(STEP 053, 상한 150%) × 경도 효율의 합. 근력 100은 단단함 때문에 줄어드는 양의 절반을 덜어 냄(근력 50 = 1/4, 규칙 카드 `_strengthReliefPercent` 50 — MVP 임시값). 예: 경도 10에서 근력 0/50/100 = 40/55/70%. Mining: MinerPower(능력치 효율·근력), MiningCalculator.HardnessPermille·MinerPermille·MinerKilogramsPerHour·WorkUnitsPerMinuteForTeam·MaxMinerPermille, MiningRates.StrengthReliefPercent, MiningProduction.WorkerPower·PowerOf·TeamPermille·MinerKilogramsPerHour(매분 광부마다 자기 비율로 캠, 비어 있으면 예전과 같은 보통 광부). Data: MiningDefinition 근력 경감 %. Workers: WorkerSystem.PowerOf(능력치 → MinerPower)를 생산에 연결, MinerJobs가 고갈 알림을 받으면 그 광맥의 일자리를 모두 해제(작업 위치 도착 확인은 STEP 064의 "채굴 중인 광부만"이 그대로 맡음). UI: 광맥 창 줄에 RateText("0.45 t/h"), JobFormat.RateText.
문서: PROJECT_STRUCTURE(클래스·테스트 표, 장면 구성), GAME_DESIGN(능력치 기반 채굴 줄), DEVELOPMENT_RULES(33 — 광부 채굴량은 WorkerPower → MinerPermille로만).
테스트: 컴파일 오류 0 / EditMode 383/383(신규 MinerPowerTests 5 — 근력 경감 값, 근력이 늘면 절대 줄지 않음·단단한 암석에서 차이가 훨씬 큼, 보통 광부는 예전 값과 같음, 상한 150%·잘못된 광부 0, 광부마다 비율 합으로 1시간 916 kg·중간에 빠져도 자투리 없이 정확, **능력치가 좋은 광부가 더 많이 캠**(완료 기준); MinerJobsTests 1 추가 — 고갈되면 그 광맥 광부만 해제) / PlayMode 137/137(MinerWorkTests 2 추가 — 실제 장면 생산량이 두 광부 각자 비율의 합과 정확히 같음, 광맥 창 줄마다 t/h·칸이 창 안에 들어감, 고갈되면 마무리 후 걸어서 복귀. 옛 생산 장면 테스트의 가짜 광부는 능력치가 없어 그 테스트에서만 능력 연결을 끔) / 개발용 APK 빌드 성공(Builds/Android/step065_dev.apk) / 실기기(제가 화면을 찍어 확인, Galaxy A52s): 83% 광부 0.37 t/h · 119% 광부 0.54 t/h(계산과 같음). 처음 빌드에서 속도 칸을 복사할 때 최소 너비 140이 따라와 이름이 "Lottie Yo..."로 잘리고 X가 창 밖으로 밀림 → 칸 너비(이름 최소 80·속도 96·상태 112)를 고치고 칸이 창 안에 들어가는지 검사하는 테스트를 추가, 다시 빌드해 이름·속도·상태·X가 모두 창 안에 보이는 것 확인. 오류 로그 없음. 고갈(800 t)은 기기에서 기다리기 어려워 테스트로만 확인. EditorSettings(KI-016)·빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 065"`), GitHub push
- 다음 작업: 개발자 실기기 확인 → "확인완료" 후 STEP 065 COMPLETED → STEP 066 피로도 및 자동 휴식

## STEP 065 — COMPLETED (2026-12-11)

개발자 실기기(Galaxy A52s) 확인 "확인완료": Mining %가 다른 광부 2명을 같은 광맥에 배정 → 효율이 높은 광부의 t/h가 더 큼, 이름·속도·상태·X가 창 안에 표시, 생산량 증가. 코드 변경 없음(구현 커밋 b7b6c7a).
테스트: EditMode 383/383 / PlayMode 137/137(구현 커밋 때 실행) / 실기기 확인: 통과(개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 065"`), GitHub push
- 다음 작업: STEP 066 피로도 및 자동 휴식

## STEP 066 — TEST_PENDING (2026-12-11)

피로도 및 자동 휴식. 개발자 결정: **작업 위치 옆에서 바로 휴식**(일자리 유지), **피로 80%에서 휴식·20%까지 회복 후 복귀**, **피로 50%부터 점점 느려져 100%에서 −30%**, **보통 광부(지구력 50)는 약 4게임시간 일하고 1시간 휴식**(지구력 0은 절반, 100은 두 배). Data: WorkerRulesDefinition 피로 값 6개(휴식 80·복귀 20·작업 240분·휴식 60분·감소 시작 50·최대 감소 30, 복귀 < 휴식 검사) — 카드 WorkerRules_Default. Workers: FatigueRules(지구력별 작업 시간, 1/10000점 단위 분당 증가·회복, 피로별 속도), MinerFatigue(게임 1분마다 채굴 중 피로 증가·휴식·대기 중 회복·걷기는 그대로, 80%면 그 자리에서 휴식, 20%면 다시 채굴 — 일자리가 없으면 대기; 피로 값은 명부 TryChangeFatigue로만), MinerActivities 규칙에 채굴 ⇄ 휴식 추가, MinerWorkController(일자리 없이 쉬고 있으면 대기 → 걸어서 복귀), WorkerSystem.Fatigue와 생산 능력에 피로 속도 반영(광맥 창 t/h에도 보임). 화면은 기존 상태 글자 Resting(초록)·Crew 화면 Fatigue %를 그대로 씀.
문서: PROJECT_STRUCTURE(클래스·테스트 표), GAME_DESIGN(피로도·자동 휴식 줄), DEVELOPMENT_RULES(33 — 피로와 휴식·복귀는 MinerFatigue에서만, 불러온 뒤 ResetToRoster).
테스트: 컴파일 오류 0 / EditMode 389/389(신규 MinerFatigueTests 6 — 카드 값·지구력 0/50/100 = 120/240/480분·속도 50%까지 그대로·100%에서 70%, 20% → 80% 240분 뒤 그 자리 휴식·일자리 유지·60분 뒤 다시 채굴, **하루 동안 일·휴식 반복(첫 휴식 320분, 7번 이상, 한 시간 안에 되돌아가지 않음)**(완료 기준), 대기 중 회복·걷기는 그대로, 밀린 급여면 다시 채굴 안 함, 피로 변경은 명부로·바깥 변경을 따름; MinerActivitiesTests에 채굴 ⇄ 휴식 허용·운전 중 휴식 불가) / PlayMode 138/138(MinerWorkTests 1 추가 — 실제 장면에서 지친 광부가 느려지고 그 자리에서 쉬다가(움직이지 않음, 생산 0) 일자리 유지한 채 다시 채굴) / 개발용 APK 빌드 성공(Builds/Android/step066_dev.apk) / 실기기(제가 화면을 찍어 확인, Galaxy A52s): 2명 배정 후 3x로 두자 피로 80%에서 광맥 창 상태가 Resting(초록)으로 바뀌고 광맥 옆에 그대로 서 있음, 약 1게임시간 뒤 20%에서 다시 Mining, 쉬고 난 뒤 t/h가 올라감(0.31 → 0.37, 0.26 → 0.30 — 피로 감소 반영), 오류 로그 없음. EditorSettings(KI-016)·빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 066"`), GitHub push
- 다음 작업: 개발자 실기기 확인 → "확인완료" 후 STEP 066 COMPLETED → STEP 067 경험치 및 성장

## STEP 066 — COMPLETED (2026-12-11)

개발자 실기기(Galaxy A52s) 확인 "확인완료": 배정한 광부가 3x에서 피로가 쌓이면 광맥 옆에서 Resting(초록)으로 쉬고, 잠시 뒤 다시 Mining, Crew 화면 Fatigue %가 오르내림. 코드 변경 없음(구현 커밋 d223a33).
테스트: EditMode 389/389 / PlayMode 138/138(구현 커밋 때 실행) / 실기기 확인: 통과(개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 066"`), GitHub push
- 다음 작업: STEP 067 경험치 및 성장

## STEP 067 — TEST_PENDING (2026-12-11)

경험치·성장 및 통합 테스트(PHASE 08 마지막 단계). 개발자 결정: **캔 광석 1t당 100 XP**, **1,000 XP마다 숙련도 +1, 채용 때보다 최대 +20**(100은 넘지 않음), **급여는 채용 때 그대로**, **같은 광맥에서 숙련도 70 이상 베테랑이 채굴 중이면 숙련도 50 미만 신입은 경험치 2배**. 광맥에서 광석이 나가면 그 광맥에서 채굴 중인 광부들이 각자 채굴 속도 비율대로 나눠 개인 기록에 쌓음(남는 kg은 나머지가 큰 순서 — 합이 캔 양과 정확히 같음). Data: WorkerRulesDefinition 성장 값 6개(카드 WorkerRules_Default). Workers: GrowthRules(SkillFor·IsMentor·IsApprentice), MinerGrowth(광맥 OreTaken 알림 → 기록·XP·숙련도, 1 XP 미만은 저장 안 함), WorkerState.StartSkill·MinedKilograms, WorkerRoster.TryAddMined·TryGrowSkill(SkillGrown 알림)·저장 v2(v1도 읽음), WorkerSystem.Growth(생산과 같은 MinerPermille·PowerOf로 비율 계산). UI: Crew 상세에 "Mined 12.34 t"(왼쪽 아래, Fire 버튼과 겹치지 않음), CrewFormat.MinedText. 숙련도가 오르면 기존 채굴 효율 계산(숙련도 30%)으로 바로 더 많이 캠.
문서: PROJECT_STRUCTURE(클래스·테스트 표), GAME_DESIGN(경험치·성장 줄), DEVELOPMENT_RULES(33 — 기록·경험치·성장은 MinerGrowth에서만, 불러온 뒤 ResetToRoster).
테스트: 컴파일 오류 0 / EditMode 395/395(신규 MinerGrowthTests 5 — 카드 값·SkillFor 상한(+20·100), 비율대로 나누고 합이 정확(무작위 500번·광맥 알림으로도)·쉬는 광부 제외, 1t당 100 XP·**채굴 중인 베테랑 옆에서만 신입 2배**·1 XP 미만도 모아서 정확, 1,000 XP에 +1·최대 +20·**급여 그대로**, 저장 v2 왕복·v1 읽기·손상 거부; 신규 MinerIntegrationTests 1 — **실제 광맥·재고·생산·명부·일·피로·성장·급여·지갑·해고를 게임 1분씩 3일 넘게**: 작업 취소 후 다른 광맥으로, 그 광맥 고갈 → 일자리 해제, 해고, 돈 부족(600 → 400 → 밀린 400) → 급여 못 받은 광부 생산 0, **광맥에서 나간 광석 = 저장소 재고 = 광부 기록 합**, XP·숙련도 규칙대로·신입 성장 30 → 34, 모두 쉬고 다시 채굴(완료 기준); WorkerRosterTests 저장 버전 2 반영, CrewFormatTests MinedText. 첫 실행에서 통합 테스트 1개 실패 → 작업 취소 뒤 '마무리' 상태로 바꾸는 일은 장면의 작업 관리자 몫이라 테스트에서 그 동작을 흉내 내도록 고침(게임 코드 문제 아님)) / PlayMode 138/138(CrewPanelTests — 상세 Mined 0.00 t → 12.34 t, Fire 버튼과 겹치지 않음) / 개발용 APK 빌드 성공(Builds/Android/step067_dev.apk) / 실기기(제가 화면을 찍어 확인, Galaxy A52s): 2명 채용·광맥 A 배정·3x → Crew 상세 Amos Barlow "Mined 4.25 t"·XP 425, Amos Dalton "Mined 2.92 t"·XP 292(1t당 100 XP 그대로), 두 사람 합이 Ore 재고와 맞게 늘어남, Mined 줄이 Fire 버튼과 겹치지 않음, 오류 로그 없음. 숙련도 성장(1,000 XP)·베테랑 2배는 기기에서 기다리기 길어 테스트로 확인. EditorSettings(KI-016)·빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 067"`), GitHub push
- 다음 작업: 개발자 실기기 확인 → "확인완료" 후 STEP 067 COMPLETED(PHASE 08 완료) → STEP 068

## STEP 067 — COMPLETED (2026-12-11)

개발자 확인 "확인완료": 원격 작업 중이라 기기를 직접 만지지 못해, 제가 adb로 찍은 실기기(Galaxy A52s) 화면(Crew 상세 "Mined 4.25 t"·XP 425, "Mined 2.92 t"·XP 292, Fire 버튼과 겹치지 않음)을 보고 확인. 코드 변경 없음(구현 커밋 459e61a). **PHASE 08(광부 작업 AI 및 성장, STEP 061~067) 완료.**
테스트: EditMode 395/395 / PlayMode 138/138(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 067"`), GitHub push
- 다음 작업: STEP 068 산업 장비 설정 데이터(PHASE 09 시작)

## STEP 068 — COMPLETED (2026-12-11)

산업 장비 설정 데이터(PHASE 09 시작). 개발자 결정: **굴착기 1종 + 덤프트럭 1종**, **굴착기 $4,000·시간당 2 t**(보통 광부 4명분), **연료는 가동할 때만·유지비는 하루 한 번**, **필요 기술력이 부족해도 운전은 되지만 느려짐**. Data: EquipmentDefinition을 다시 정리(STEP 025 임시 형식 → 구매 가격·하루 유지비·작업 t/h·적재 t·이동 m/s·연료 L/h·최대 내구도·다 닳는 가동 시간·필요 기술력·기술력 0/100일 때 효율 %, 종류별 검사: 굴착기는 작업 속도·트럭은 적재량 필수, 가격 0 불가). 카드: Equipment_ExcavatorBasic(새로 — $4,000·2 t/h·12 L/h·$40/일·TEC 40·1.5 m/s), Equipment_DumpTruckBasic(값 갱신 — $3,000·10 t·8 L/h·$30/일·TEC 30·5 m/s), 둘 다 내구도 100·100시간·효율 50~120%(MVP 임시값). Vehicles(첫 코드): EquipmentStats(기본 단위 정수, OperatorPermille — 기술력 0 = 50%·필요 기술력 = 100%·100 = 120%, 사이는 직선), EquipmentModels(카드 목록 검사·키로 찾기), VehicleSystem(GameBootstrap 자식 Vehicles, InitOrder 2010, 시작 때 카드 검사). 장면: GameBootstrap 아래 Vehicles 추가. 화면 변화 없음(구매 070·작동 071·운전원 072·연료/수리 075).
문서: PROJECT_STRUCTURE(클래스·테스트 표, 카드 목록, 장면 구성), GAME_DESIGN(장비 설정 줄), DEVELOPMENT_RULES(33 — 장비 숫자는 카드에만, 효율은 OperatorPermille로만).
테스트: 컴파일 오류 0 / EditMode 399/399(신규 EquipmentModelTests 4 — 카드 값이 결정대로, **기술력 효율 0/20/40/70/100 = 50/75/100/110/120%·필요 기술력에서 정확히 100%·기술력이 늘면 절대 느려지지 않음**(필요 0·1·99·100 포함), 잘못된 카드 값 거부, 모델 목록 검사(빈 칸·같은 키·잘못된 카드·카드 없음); DefinitionTests를 새 필드에 맞춤) / PlayMode 139/139(신규 VehicleSystemTests 1 — 장면에서 GameBootstrap 자식·시작 순서·모델 2종) / 실기기: 화면 변화가 없는 단계라 생략(계획 때 안내). EditorSettings(KI-016) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 068"`), GitHub push
- 다음 작업: STEP 069 장비 런타임 상태

## STEP 069 — COMPLETED (2026-12-11)

장비 런타임 상태. 개발자 결정: **새 장비는 연료통 가득**(굴착기 240 L·트럭 160 L, 약 20시간 가동), **작업 상태 주차·이동·작업·연료 없음·고장**, **불러오면 저장한 자리 그대로·하던 작업은 주차로**(연료 없음·고장은 그대로). Data: EquipmentDefinition에 연료통(L) 추가, 카드 2장에 값 넣음. Vehicles: EquipmentState(장비마다 ID·모델·연료통 저장소 ID·내구도(1/10,000점)·운전원·작업 상태·위치·업그레이드), EquipmentWorkState·EquipmentChange·EquipmentChangedEvent·EquipmentResult·저장 형식, EquipmentFleet(유일한 변경 장소 — TryAdd는 중앙 재고에 장비 전용 저장소를 만들어 연료를 가득 채움(트럭은 광석 10 t 칸도), 실패하면 아무것도 안 남김; 상태 허용 목록·위치·내구도·운전원·업그레이드(0~3) 변경, ISaveable `vehicles.fleet`), VehicleSystem.Fleet. 연료를 장비 안 숫자가 아니라 재고 저장소에 둔 이유: 자원은 중앙 재고에서만 바뀐다는 규칙(33)을 지켜 복제·손실을 막기 위해. 화면 변화 없음(구매 070).
문서: PROJECT_STRUCTURE(클래스·테스트 표), GAME_DESIGN(장비 상태 줄), DEVELOPMENT_RULES(33 — 장비 상태는 Fleet로만, 연료·적재는 장비 저장소에만).
테스트: 컴파일 오류 0 / EditMode 416/416(신규 EquipmentFleetTests 17 — 새 장비 연료 가득·재고 저장소·주차, **같은 굴착기 두 대가 연료·내구도·상태·위치·운전원·업그레이드를 따로 가짐**(완료 기준), 상태 허용 목록과 거절 시 변화·알림 없음, 잘못된 요청 거부·연료통 안 남김, 저장 왕복·불러온 뒤 주차·연료 없음/고장 유지, 손상 데이터 12종 거부; EquipmentModelTests에 연료통 값) / PlayMode 139/139(VehicleSystemTests에 Fleet 확인) / 실기기: 화면 변화가 없는 단계라 생략(계획 때 안내). EditorSettings(KI-016) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 069"`), GitHub push
- 다음 작업: STEP 070 장비 구매 및 등록

## STEP 070 — TEST_PENDING (2026-12-11)

장비 구매 및 등록. 개발자 결정: **Shop 버튼과 구매 창**, **산 장비는 정해진 주차장 칸에 차례로**, **보유 한도 굴착기 2대·트럭 4대**. Data: EquipmentDefinition에 최대 보유 대수(MaxOwned) 추가, 카드 2장에 2·4. Vehicles: ParkingSpot, BuyResult, EquipmentPurchasedEvent, EquipmentPurchase(유일한 구매 장소 — 모델·한도·빈 칸·돈 확인 → 지갑 지급 → 첫 빈 칸에 Fleet.TryAdd → 실패하면 환불, 한 번에 하나만), VehicleSystem에 주차 칸 6개(x 4~26.5, z 9)·Purchase. UI: UI/Vehicles 새 폴더 — ShopPanel·EquipmentCardView·ShopFormat. 장면: Crew 오른쪽에 Shop 버튼, Hire 창을 본뜬 Equipment Shop 창(카드 2장), 세 창이 서로의 버튼을 숨김. 장비는 아직 지도에 보이지 않음(071부터).
문서: PROJECT_STRUCTURE(클래스·테스트 표, UI 폴더, HUD 구성), GAME_DESIGN(장비 구매 줄), DEVELOPMENT_RULES(33 — 구매는 Purchase.TryBuy로만), KNOWN_ISSUES(KI-022 트럭을 사면 위쪽 바 광석 최대치가 10 t 늘어남 — 정보).
테스트: 컴파일 오류 0 / EditMode 421/421(신규 EquipmentPurchaseTests 5 — 구매·주차·알림, 거절 시 돈·장비 그대로, 등록 실패 환불, 반복·처리 중 재요청, **무작위 300번 후 쓴 돈 = 보유 장비 가격 합**) / PlayMode 140/140(신규 ShopPanelTests 1) / 개발용 APK 빌드 성공(Builds/Android/step070_dev.apk) / 실기기(제가 화면을 찍어 확인, Galaxy A52s): Shop → 카드 2장(굴착기 Dig 2.00 t/h·연료 12 L/h·통 240 L·$40/일·TEC 40·Owned 0/2, 트럭 Load 10 t·8 L/h·160 L·$30/일·TEC 30·Owned 0/4) → 굴착기 Buy($10,000 → $6,000) → 트럭 Buy(→ $3,000) → Owned 1/2·1/4, 굴착기 버튼 "Need $4,000", 결과 문구 "Bought Basic Dump Truck! It is waiting in the parking area.", 로그에 주차 칸 (4, 9)·(8.5, 9), 오류 로그 없음. EditorSettings(KI-016)·빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 070"`), GitHub push
- 다음 작업: 개발자 확인 → "확인완료" 후 STEP 070 COMPLETED → STEP 071

## STEP 070 — COMPLETED (2026-12-11)

개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(상점 카드 2장, 굴착기·트럭 구매 후 $3,000·Owned 1/2·1/4·Need $4,000·구매 문구)을 보고 확인. 코드 변경 없음(구현 커밋 fe72c55).
테스트: EditMode 421/421 / PlayMode 140/140(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 070"`), GitHub push
- 다음 작업: STEP 071 굴착기 기본 기능

## STEP 071 — TEST_PENDING (2026-12-11)

굴착기 기본 기능. 개발자 결정: **광맥 창의 버튼으로 보냄**, **길을 따라 천천히 이동**(초당 1.5 m), **이번 단계는 운전원 없이 기본 속도**(072부터 운전원), **광맥마다 1대, 광부와 함께**(광부 자리를 차지하지 않음). Mining: 광맥에 굴착기 자리(EquipmentId, TryAddEquipment·TryRemoveEquipment, 저장 v2 — v1도 읽음), 광석 알림에 캔 굴착기 ID, MiningProduction이 광부 몫 다음에 굴착기 몫을 따로 캠(카드 2 t/h × 광맥 단단함 효율 — 굴착기 1대 = 표준 광부 4명, 작업 중일 때만), 광부 경험치는 광부 몫만(MinerGrowth). Workers: EquipmentJobs(배정·회수의 유일한 곳, 고갈·고장·연료 없음이면 자동 회수, 생산 속도 연결)·EquipmentWorkController(광맥 굴착기 자리 ↔ 빈 주차 칸으로 운전, 도착하면 작업/주차, Fleet 위치 = 가는 목적지). Vehicles: EquipmentSpawner·EquipmentView(보유 장비를 주차장에 보여 줌 — 임시 굴착기·트럭 모습), 시작 검사(주차 칸 ≥ 최대 보유 합). AI: CharacterMover.SetSpeed. UI: 광맥 창 Excavator 줄(상태 None/On the way/Digging 1.33 t/h, Send·Recall 버튼 — 남는 굴착기가 없으면 회색), 광맥 창 높이 940. Prefab: Vehicles/Excavator·DumpTruck, OreVein에 EquipmentSpot. 장면: Equipment 물체(스포너+컨트롤러). 연료 소모·고장은 075.
문서: PROJECT_STRUCTURE(클래스·테스트 표, Prefab·UI 폴더, 장면·HUD 구성), GAME_DESIGN(굴착기 작업 줄), DEVELOPMENT_RULES(33 — 굴착기 배정은 EquipmentJobs로만, 굴착기 광석도 MiningProduction 한 곳에서, 움직임은 EquipmentWorkController만).
테스트: 컴파일 오류 0 / EditMode 429/429(신규 ExcavatorMiningTests 6 — **카드 속도 × 단단함·작업 중일 때만·표준 광부 4명과 같음**, 광부 3명 + 굴착기 500분 각 몫 정확·**광맥에서 나간 광석 = 저장소 광석**, 거절은 그대로, 고갈·고장이면 해제, 저장소 가득 → 기다림, 저장 v2·v1·손상 거부; 신규 ExcavatorFormatTests 2; MinerGrowthTests에 굴착기 광석은 광부 기록 아님; OreVeinsTests 버전 검사 3으로) / PlayMode 141/141(신규 EquipmentWorkTests 1 — 구매 → 주차장에 나타남(1.5 m/s) → 광맥 창 Send → 이동 중 생산 없음 → 굴착기 자리 도착·작업 → Digging·광석 생산(완료 기준) → Recall → 주차 칸, 버튼이 줄 안에 들어감) / 개발용 APK 빌드 성공(Builds/Android/step071_dev.apk) / 실기기(제가 화면을 찍어 확인, Galaxy A52s): Shop에서 굴착기 구매 → 주차장에 노란 굴착기 → 광맥 B 창 Excavator "None"·Send → 3x에서 광맥 옆으로 이동 → "Digging 1.33 t/h"·Ore 1.37 t → Recall → 주차장으로 돌아가 생산 멈춤, 오류 로그 없음. 첫 기기 화면에서 Send 버튼이 줄보다 커서 아래 Assign 버튼에 붙어 있던 것을 고쳐 다시 빌드·확인(테스트에도 확인 추가). EditorSettings(KI-016)·빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 071"`), GitHub push
- 다음 작업: 개발자 확인 → "확인완료" 후 STEP 071 COMPLETED → STEP 072

## STEP 071 — COMPLETED (2026-12-11)

개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(주차장의 굴착기, 광맥 B 창 Send → 광맥 옆에서 "Digging 1.33 t/h"·광석 증가, Recall → 주차장 복귀)을 보고 확인. 코드 변경 없음(구현 커밋 c6c2188).
테스트: EditMode 429/429 / PlayMode 141/141(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 071"`), GitHub push
- 다음 작업: STEP 072 장비 운전원 배정

## STEP 072 — TEST_PENDING (2026-12-11)

장비 운전원 배정. 개발자 결정: **광맥 창에서 광부 고르기**, **운전원이 있어야 일함**, **걸어가서 타고 함께 이동**, **피로는 쌓이고 경험치도 받음**(굴착기 광석 1t당 50 XP — 광부의 절반, 개인 생산 기록에 포함, 급여 그대로). Workers: EquipmentOperators(운전원 배정·교체·하차의 유일한 곳 — 한 사람 한 자리·한 자리 한 사람, 광맥 작업·급여 미지급·바쁜 광부 불가, 교체하면 전 운전원 내림, 급여일 미지급이면 내림, 불러온 뒤 맞지 않는 자리 해제)·OperatorResult·EquipmentOperatorLinks(해고하면 내림, 직무 "Driving Basic Excavator"), MinerActivities에 Driving ⇄ Resting(장비 안에서 쉼), MinerFatigue(운전 중에도 피로, 쉰 뒤 다시 운전), MinerJobs(운전원은 광맥 작업 불가), MinerGrowth(굴착기 광석 → 운전원 기록·경험치 50%, 규칙 카드 OperatorExperiencePercent 50), EquipmentJobs(속도 × 운전원 효율 — 기술 0 → 50%·필요 40 → 100%·100 → 120% × 피로 속도, 운전 중이 아니면 0), EquipmentWorkController(운전원이 Driving일 때만 출발·작업, 가는 중 내리거나 쉬면 그 자리에 멈춤, 주차 칸에 돌아오면 운전원 내림), MinerWorkController·MinerView(장비 문으로 걸어가 타고 — 몸 숨김·장비 따라 이동, 자리를 잃으면 문 옆에 내림). AI: CharacterMover.SetOnMap, Stop이 속도도 0으로(멈춘 장비가 미끄러지지 않음). UI: 광맥 창 Operator 줄(이름 · Driving/Walking/Resting, X 내리기, Pick/Change), 광부 고르기 창 운전원 모드(TEC·예상 효율 "TEC 34 · 92%"), 굴착기 상태 Needs operator·Operator walking·Operator resting, 단단함·난이도를 한 줄로("Hard · Diff 6 / 10 · 5 / 10") 합쳐 창 높이 940 유지.
문서: PROJECT_STRUCTURE(클래스·테스트 표, UI 폴더, HUD 구성), GAME_DESIGN(장비 운전원 줄), DEVELOPMENT_RULES(33 — 운전원은 Operators로만, 장비는 운전원이 Driving일 때만 움직이고 생산), KNOWN_ISSUES(KI-023 운전원 없이 회수된 장비가 그 자리에 남는 경우 — 정보).
테스트: 컴파일 오류 0 / EditMode 436/436(신규 EquipmentOperatorsTests 6 — 운전원 없음·걸어가는 중 생산 0, **기술 0·40·100 → 50%·100%·120% — 기술력이 생산량을 바꿈(완료 기준)**, 교체·거절·두 자리 불가, 피로 → 안에서 휴식(생산 0) → 다시 운전, 굴착기 광석 = 운전원 기록·1t당 50 XP, X·해고·급여일 미지급 하차, 저장·불러오기 후 자리 유지·맞지 않는 자리 해제; ExcavatorFormatTests에 운전원 글자 1; MinerActivitiesTests 규칙표 갱신) / PlayMode 142/142(EquipmentWorkTests 갱신 — Needs operator → Pick → 운전원 모드 창 → 걸어가서 탐 → 함께 이동·채굴·운전원 기록 → Recall → 주차 칸에서 내림; 신규 1 — 가는 중 X → 그 자리에 멈추고 내림; VeinInfoPanelTests 한 줄 표시로) / 개발용 APK 빌드 성공(Builds/Android/step072_dev.apk) / 실기기(제가 화면을 찍어 확인, Galaxy A52s): 광부 2명 고용·굴착기 구매 → 광맥 B 창에 Operator 줄·Hard · Diff 한 줄(창 안에 모두 들어감) → Send → "Needs operator" → Pick → "Operator for Basic Excavator" 창(Eli Mason TEC 34 · 92%, Ruby Hale TEC 23 · 78%) → Eli 선택 → "Operator walking"·"Eli Mason · Walking" → 3x에서 걸어가 타고 광맥으로 → "Digging 1.23 t/h"(1.33 × 92.5%)·"Eli Mason · Driving" → Crew 상세 "Job: Driving Basic Excavator"·Mined 2.57 t(= 광석 2.57 t)·XP 128 → Recall → 주차장에서 내림(로그 "got out"), 오류 로그 없음. EditorSettings(KI-016)·빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 072"`), GitHub push
- 다음 작업: 개발자 확인 → "확인완료" 후 STEP 072 COMPLETED → STEP 073

## STEP 072 — COMPLETED (2026-12-11)

개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(운전원 고르기 창 TEC·효율, 운전원이 걸어가는 중, 타고 채굴 "Digging 1.23 t/h", Crew 상세 "Job: Driving Basic Excavator"·Mined 2.57 t·XP 128)을 보고 확인. 코드 변경 없음(구현 커밋 05510ae).
테스트: EditMode 436/436 / PlayMode 142/142(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 072"`), GitHub push
- 다음 작업: STEP 073 덤프트럭 기본 Prefab

## STEP 073 — TEST_PENDING (2026-12-11)

덤프트럭 기본 Prefab. 개발자 결정: **누르면 작은 정보 창**, **트럭·굴착기 모두 선택 가능**, **트럭 속도는 카드 값 5 m/s 그대로**, **위쪽 바 광석 최대치에서 트럭 짐칸 제외**(KI-022 해결). Prefab: DumpTruck·Excavator에 SelectableObject·BoxCollider(Selectable 레이어)·NavMeshModifier(길찾기 지도에서 제외), 모습을 자식 Model로 묶어 WorldScale 표준 크기(트럭 2.6 × 3.0 × 7.0 m, 굴착기 3.0 × 3.2 × 5.0 m), 길찾기 반경 1.3·1.5, 회전 속도 트럭 200°/s·굴착기 120°/s. Vehicles: EquipmentView가 선택 정보(종류 Equipment·장비 ID)를 설정, EquipmentFleet.LoadKilograms·LoadCapacityKilograms·IsMachineStorage. Economy: Inventory.TotalAmount·TotalCapacity(종류, 뺄 저장소). UI: EquipmentInfoPanel·EquipmentInfoFormat(장비 정보 창 — 이름·상태·종류·운전원·연료·짐(트럭)/작업(굴착기)·내구도, 광맥 창과 같은 자리라 하나만 열림), HudController가 광석 합·최대치에서 장비 저장소 제외. Workers: 운전원 타는 문 위치 2.3 m(커진 장비 옆). 장면: SafeArea에 EquipmentPanel(480 × 500), HUD 루트에 EquipmentInfoPanel.
문서: PROJECT_STRUCTURE(클래스·테스트 표, UI 폴더, HUD 구성), GAME_DESIGN(장비 선택 줄), DEVELOPMENT_RULES(33 — 광산 광석 저장량 표시는 장비 저장소 제외), KNOWN_ISSUES(KI-022 → 해결됨 KR-022).
테스트: 컴파일 오류 0 / EditMode 439/439(신규 EquipmentInfoTests 3 — 장비 창 글자, 트럭 짐 = 장비 저장소·**위쪽 바 합계에서 짐칸·연료통 제외(210 → 200 t)**, 두 Prefab 표준 크기·선택·길찾기 제외·트럭이 더 빨리 돎) / PlayMode 144/144(신규 EquipmentSelectionTests 2 — 트럭 2대 구매 → 화면에서 누르면 **누른 그 트럭이 선택(완료 기준)** → 장비 창 Dump truck·Parked·None·160.0 / 160.0 L·0.00 / 10.00 t·100 / 100 → 다른 트럭으로 바뀜 → 광맥 창과 서로 바뀜 → X로 닫힘; 굴착기 선택·보낸 광맥 표시; 기존 굴착기·운전원 이동 테스트도 커진 크기로 통과) / 개발용 APK 빌드 성공(Builds/Android/step073_dev.apk) / 실기기(제가 화면을 찍어 확인, Galaxy A52s): 굴착기 1대·트럭 2대 구매($0) → 위쪽 바 Ore 0.00 / 200 t 그대로 → 주차장에 커진 주황 트럭 2대·노란 굴착기 → 트럭을 누르니 하늘색 선택 표시·"Basic Dump Truck" 창(Parked·Dump truck·None·160.0 / 160.0 L·0.00 / 10.00 t·100 / 100) → 굴착기를 누르니 "Basic Excavator" 창(Excavator·240.0 / 240.0 L·Work None), 로그 "Selected Equipment ... (Equipment#3)", 오류 로그 없음. 빌드 후 ProjectSettings(KI-018) 변경은 커밋하지 않음.
- Git: 이 단계 커밋(`git log --grep "STEP 073"`), GitHub push
- 다음 작업: 개발자 확인 → "확인완료" 후 STEP 073 COMPLETED → STEP 074

## STEP 073 — COMPLETED (2026-12-11)

개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(트럭 2대·굴착기 구매 후에도 Ore / 200 t, 트럭을 눌러 "Basic Dump Truck" 창 0.00 / 10.00 t, 굴착기를 눌러 "Basic Excavator" 창)을 보고 확인. 코드 변경 없음(구현 커밋 da7a0b2).
테스트: EditMode 439/439 / PlayMode 144/144(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 073"`), GitHub push
- 다음 작업: STEP 074 차량 경로 이동

## STEP 074 — 차량 경로 이동 (TEST_PENDING)
- 날짜: 2026-12-11
- 개발자 결정: 정해진 경로 지점 + 지점 사이는 길찾기 / 트럭 창에 시험 주행(Test Drive) 버튼 / 운전원 필요(굴착기와 같은 규칙) / 땅에 얇은 도로 표시
- 변경 내용:
  - Vehicles: RouteProgress(지금 지점·끝·지점마다 다시 시도 2번), RouteMath(구간에서 벗어난 거리, 6 m 넘으면 이탈), TruckRoute(장면 경로 — 자식 Point 순서, 실행 시 폭 4 m 회색 도로, 충돌체 없음·걷는 지도에 영향 없음)
  - Workers: TruckDrives·TestDriveResult(시험 주행의 유일한 곳, 저장하지 않음), WorkerSystem이 만듦. EquipmentWorkController가 지점마다 길찾기·도착하면 다음 지점·이탈하면 다시 길찾기(2초에 한 번까지)·갈 수 없으면 2번 다시 시도 후 포기·끝나면 빈 주차 칸 → 운전원 하차
  - UI: 트럭 창에 Operator 줄(X·Pick/Change — 광부 고르기 창 운전원 모드를 광맥 없이), Test Drive/Stop 버튼, 상태 "Test drive 2 / 4"·Needs operator·Operator walking·Test drive failed, 창 높이 트럭 610
  - 장면: TestMine/TruckRoute_Test(Point1_ParkingExit → Point2_LoadAtVeinB → Point3_UnloadAtOreStorage → Point4_BackToParking), M_Temp_Road 재질, EquipmentPanel에 버튼 추가
  - 테스트: EditMode TruckRouteTests 4, PlayMode TruckRouteDriveTests 2(지점 4개 완주 후 주차·하차 / Stop 귀환·갈 수 없는 지점 포기)
  - KI-024 추가(크기 비교용 트럭 모형을 누르면 테두리만 생김)
- 테스트 결과: 컴파일 오류 0 / EditMode 443/443 통과 / PlayMode 146/146 통과 / 실기기(Galaxy A52s, step074_dev.apk): 회색 도로 표시, 트럭 구매 → 트럭 창 Test Drive(운전원 없으면 Needs operator) → Pick으로 Ruby Hayes 지정 → Operator walking → Test drive 2 / 4(광맥 B 옆) → 완주 후 주차·운전원 하차("finished its test drive"·"got out"), 두 번째 주행 중 Stop → 귀환·하차 확인. 개발자 확인 대기
- 커밋: STEP 074 구현 커밋(`git log --grep "STEP 074"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 075 연료·내구도·수리

## STEP 074 — 차량 경로 이동 (COMPLETED)
- 날짜: 2026-12-11
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(회색 도로, 운전원 없이 Test Drive → Needs operator, Pick 후 Operator walking, Test drive 2 / 4, 완주 후 주차·운전원 하차, 두 번째 주행 Stop → 주차)을 보고 확인.
테스트: EditMode 443/443 / PlayMode 146/146(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료). 갈 수 없는 지점 포기는 자동 테스트로만 확인(실기기 미실행).
- Git: 완료 기록 커밋(`git log --grep "STEP 074"`), GitHub push
- 다음 작업: STEP 075 연료·내구도·수리

## STEP 075 — 연료·내구도·수리 (TEST_PENDING)
- 날짜: 2026-12-11
- 개발자 결정: 주차장에서 자동 보충(그 밖은 Refuel 버튼) / 연료 탱크를 눌러 구매(100 L $150) / 닳은 만큼 비용으로 바로 수리(다 고치면 장비 값의 20%) / 내구도가 낮을수록 가끔 무작위 고장
- 변경 내용:
  - Vehicles: EquipmentService(연료·마모·수리의 유일한 곳 — 게임 1분마다 가동 중인 장비가 연료를 쓰고 닳음, 연료 0 → OutOfFuel, 내구도 0 → Broken, 30 미만이면 (30 − 내구도) × 0.5%/가동 시간 무작위 고장, 주차 칸에서 분당 4 L 자동 보충, Refuel·Repair·연료 구매, 돈은 지갑·연료는 재고로만, 지불 후 실패는 환불), ServiceRules·ServiceResult, VehicleSystem.Service와 Inspector 수치
  - Workers: WorkerSystem이 "운전원이 운전 중"일 때만 가동으로 지정, EquipmentWorkController는 연료 없음·고장이면 그 자리에 멈추고 시험 주행을 실패 처리하고 운전원을 내림(광맥 작업은 기존대로 EquipmentJobs가 취소)
  - UI: 장비 창에 Refuel·Repair 줄("Repair $450", Tank full, Fuel tank empty), 내구도 30 미만이면 빨간 "Worn", FuelTankPanel·FuelTankFormat(연료 탱크 창: 저장량·$1.50 / L·Buy 100 L ($150))
  - 장면: TestMine/Buildings/FuelTank(-10, 10, 원기둥 지름 4 m, 2×2셀 격자에 맞춤, M_Temp_FuelTank), HUD에 FuelTankPanel 창, EquipmentPanel에 ServiceRow
  - 테스트: EditMode EquipmentServiceTests 9, PlayMode EquipmentServiceSceneTests 2, TestMineSceneTests 건물 목록에 FuelTank 추가
  - KI-024 원인 설명 바로잡음(크기 비교 모형이 원래 선택 대상으로 만들어져 있음)
- 문제·해결: (1) 장면 테스트에서 트럭이 주차 칸 바로 옆에서 연료가 떨어져 자동 보충 규칙이 바로 채움 → 게임 규칙은 맞고, 테스트가 연료를 15분어치 남겨 주차장을 벗어난 뒤 떨어지게 고침 (2) 연료 탱크를 처음 (-9, 9)에 놓아 건설 격자(2 m)에 안 맞음 → (-10, 10)으로 옮김, 건물 5개만 기대하던 장면 테스트에 FuelTank 추가
- 하루 유지비(굴착기 $40·트럭 $30)는 이번에 넣지 않음(돈 관리 단계에서)
- 문제·해결(추가): (3) 장면 테스트가 혼자서는 통과했지만 전체로 돌리면 실패 — 에디터가 뒤에 있을 때 화면은 느리고 게임 시계는 그대로라, 트럭이 주차 칸을 거의 못 벗어나서 연료가 떨어져 자동 보충됨 → 시간 대신 "주차 칸에서 4 m 이상 벗어난 뒤" 연료를 비우도록 고침 (4) 실기기에서 연료 탱크 창의 Buy 버튼이 창 아래로 삐져나옴(높이 308) → 레이아웃이 원하는 높이로 맞춤(연료 탱크 창 410, 장비 창 트럭 704·굴착기 602)
- 테스트 결과: 컴파일 오류 0 / EditMode 452/452 통과 / PlayMode 148/148 통과 / 실기기(Galaxy A52s, step075_dev.apk): 연료 탱크를 눌러 창(500.0 / 2,000.0 L·$1.50 / L) → Buy 100 L로 600 L·$5,400 → $5,250, 광맥 B에서 굴착기가 3배속으로 채굴하며 연료 153 L·내구도 92·Repair $58 표시(작업 중 Refuel 회색) → 연료가 다 떨어져 "Out of fuel"(빨강)·작업 취소·운전원 하차 → Refuel로 240 L("Tank full")·Repair $160으로 내구도 100·Parked. 무작위 고장·Broken 화면과 Worn 표시는 자동 테스트로만 확인(실기기에서는 100시간 가동이 필요해 미실행). 개발자 확인 대기
- 창 높이 수정 뒤 관련 PlayMode 17개(장비 선택·연료·수리 장면·트럭 경로·장면 구성) 다시 통과, 다시 만든 APK에서 연료 탱크 창·트럭 창이 창 안에 맞게 보임
- 커밋: STEP 075 구현 커밋(`git log --grep "STEP 075"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 076 물류 작업 및 운송 요청

## STEP 075 — 연료·내구도·수리 (COMPLETED)
- 날짜: 2026-12-11
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(연료 탱크 창에서 100 L 구매, 굴착기 작업 중 연료·내구도 감소, 연료가 떨어져 Out of fuel·운전원 하차, Refuel·Repair 후 Parked, 높이를 고친 연료 탱크 창, Refuel/Repair가 있는 트럭 창)을 보고 확인.
테스트: EditMode 452/452 / PlayMode 148/148(창 높이 수정 전 전체 실행, 수정 뒤 관련 17개 다시 통과) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료). 무작위 고장·Broken·빨간 Worn 표시는 자동 테스트로만 확인(실기기 미실행).
- Git: 완료 기록 커밋(`git log --grep "STEP 075"`), GitHub push
- 다음 작업: STEP 076 물류 작업 및 운송 요청

## STEP 076 — 물류 작업 및 운송 요청 (TEST_PENDING)
- 날짜: 2026-12-11
- 개발자 결정: 운송 구간은 광석 저장소 → 쇄석기(쇄석기에 작은 투입구) / 요청은 자동으로 만들기 / 요청 하나 = 트럭 한 번 적재량 / 우선순위 3단계 + 쇄석기 창의 작은 목록
- 변경 내용:
  - Data: 쇄석기(Crusher) 건물이 원광석을 담음, 설정 카드 Building_CrusherBasic(원광석 20 t, $3,000, 3×3셀)
  - Core: EntityKind.TransportRequest(11)
  - Logistics(새 코드): TransportRequests(운송 요청 목록의 유일한 곳 — 만들기·취소·우선순위·자동 켜기/끄기, 순서 = 높은 우선순위 → 먼저 만든 것, 저장 "logistics.requests"), TransportRequest·TransportPriority·TransportRequestState·TransportResult·TransportChange·TransportRequestChangedEvent·저장 형식, TransportPlanner(게임 1분마다 대기 요청을 빼고도 쇄석기 빈 공간·광석 저장소 원광석이 10 t 이상이면 Normal 요청 하나, 최대 3개), TransportStorages(투입구·광석 저장소 찾기, 예전 저장 파일에 빈 투입구 추가), LogisticsSystem(InitOrder 3020)
  - 요청은 일의 목록일 뿐 광석을 옮기지 않음(실제 운송은 STEP 078–080)
  - UI: CrusherPanel·CrusherFormat(쇄석기를 누르면 창: Hopper 0.00 / 20.00 t, Auto requests: On/Off, Transport requests (2), 요청 줄 3개 "Raw ore 10.00 t · Ore Storage to Crusher" + 우선순위 버튼 Normal → High → Low + Cancel), 상단 바 광석 최대량은 투입구를 빼고 셈(200 t 유지)
  - 장면: InventorySystem 시작 저장소에 "쇄석기"(Building_CrusherBasic), GameBootstrap/Logistics, HUD에 CrusherPanel 창(연료 탱크 창을 복사해 너비 760·높이 574)
  - 테스트: EditMode TransportRequestsTests 9, PlayMode CrusherPanelSceneTests 2, 기존 테스트 수정 2(InventoryTests — 쇄석기가 원광석을 담음·카드 20 t, InventorySystemTests — 시작 저장소 4개)
- 문제·해결: (1) 원광석 표시는 소수 둘째 자리라 창 글자를 "0.00 / 20.00 t"·"10.00 t"로 맞춤 (2) 글꼴에 화살표(→)가 없을 수 있어 요청 줄은 "Ore Storage to Crusher"로 씀 (3) 저장 기능이 아직 실제 파일과 연결되지 않아(다른 시스템과 같음) 저장·불러오기는 자동 테스트로만 확인
- 테스트 결과: 컴파일 오류 0 / EditMode 461/461 통과 / PlayMode 150/150 통과 / 실기기(Galaxy A52s, step076_dev.apk): 상단 바 Ore 0.00 / 200 t(투입구 제외), 쇄석기를 눌러 창(Hopper 0.00 / 20.00 t·Auto requests: On·No transport requests) → 광부 고용·굴착기 구매·광맥 B 채굴로 광석 21.57 t → 요청 2개 자동 생성(광석은 그대로) → 두 번째 줄 Normal → High로 맨 위로 이동 → Cancel로 1개 → Auto requests: Off → 다시 On 후 시간이 흐르자 2개로 다시 채워짐. 개발자 확인 대기
- 커밋: STEP 076 구현 커밋(`git log --grep "STEP 076"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 077 적재 및 하역 위치 예약

## STEP 076 — 물류 작업 및 운송 요청 (COMPLETED)
- 날짜: 2026-12-11
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(빈 쇄석기 창, 광석 21.57 t에서 요청 2개 자동 생성, High로 맨 위 이동, Cancel·Auto Off, Auto On 후 다시 2개)을 보고 확인.
테스트: EditMode 461/461 / PlayMode 150/150(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료). 저장·불러오기는 자동 테스트로만 확인(저장 파일 연결 전).
- Git: 완료 기록 커밋(`git log --grep "STEP 076"`), GitHub push
- 다음 작업: STEP 077 적재 및 하역 위치 예약

## STEP 077 — 적재 및 하역 위치 예약 (TEST_PENDING)
- 날짜: 2026-12-11
- 개발자 결정: 적재 자리·하역 자리 각 1개 / 늦게 온 트럭은 근처에서 순서대로 줄 서기 / 바닥 표시 + 트럭 창 글자("Waiting for Loading spot (2nd)", "At Loading spot") / 실기기 확인은 시험 주행 경로를 자리에 맞춰 트럭 2대로(자리에서 게임 20분 머묾) / 예약은 저장하지 않고 Stop·연료 없음·고장·운전원 하차 때 풀림
- 변경 내용:
  - Logistics(새 코드): SpotReservations(자리를 내주는 유일한 곳 — 자리마다 차지한 트럭 1대 + 줄, 끼어들기 없음, 한 트럭은 한 곳에만), SpotKind·ReservationResult, TransportSpot(장면의 자리 표시: 종류·키·이름·줄 간격 9 m·바닥 표시를 시작할 때 만듦), RouteSpotGate(경로 지점 → 자리 연결), LogisticsSystem이 Reservations·SpotGate를 갖고 VehicleSystem.RouteSpots에 등록(시험 머묾 20분)
  - Vehicles: IRouteSpotGate·SpotAccess(Logistics와 Workers가 서로 참조하지 않도록 둘 다 아는 아래층에 둔 약속), VehicleSystem.RouteSpots, TruckRoute.PointTransformAt
  - Workers: TruckDrives가 자리 상태(기다림·자리 순서·자리에 있음)를 기억하고 Stop·완주·실패 때 자리를 돌려줌, EquipmentWorkController가 자리 지점 앞에서 예약을 묻고 → 줄의 자리로 가서 기다리다 앞이 비면 들어가고 → 자리에서 게임 20분 머문 뒤 자리를 비우고 다음 지점으로. 운전원이 내리면 그 자리에서 멈추고 예약·줄을 반납
  - UI: 트럭 창 상태 줄에 "Waiting for Loading spot (1st)" / "At Loading spot"(EquipmentInfoFormat.SpotStatus·Ordinal)
  - 장면: TruckRoute_Test 지점 2를 적재 자리(초록 바닥, M_Temp_LoadSpot), 지점 3을 하역 자리(주황 바닥, M_Temp_UnloadSpot)로, 지점 위치 조정
  - 테스트: EditMode SpotReservationsTests 5(순서·끼어들기 없음, 반납·잘못된 요청, 무작위 5,000번 동안 한 자리에 두 대가 없음, 줄 위치, 글자), PlayMode SpotReservationSceneTests 2(트럭 2대가 번갈아 자리 사용·동시에 같은 자리에 없음·둘 다 완주 후 주차·창 글자 / Stop하면 자리와 줄이 풀림)
  - 문서: PROJECT_STRUCTURE(새 클래스·VehicleSystem·WorkerSystem·LogisticsSystem·장면), GAME_DESIGN, DEVELOPMENT_RULES(자리 예약 규칙, Logistics와 Workers는 서로 참조하지 않음)
- 문제·해결: (1) 줄에서 기다리는 코드에 값이 정해지지 않은 변수가 있어 컴파일 오류(CS0165) → 호출 전에 변수를 먼저 선언 (2) 처음에 Logistics가 Workers를 참조하게 만들어 구조 테스트(ArchitectureTests)가 "Logistics -> Workers 금지"로 실패 → 약속(IRouteSpotGate·SpotAccess)을 Vehicles로 옮기고 VehicleSystem.RouteSpots로 연결, Logistics 참조 목록은 원래대로 (3) 새 장면 테스트가 일꾼 후보 2명을 고용해 뒤이어 도는 TruckRouteDriveTests가 후보 목록이 비어 실패 → 새 테스트의 초기화에 고용 시장 초기화(Market.ResetToNewGame) 추가
- 실기기에서 본 것(이번 단계와 무관, 기존 문제): 트럭 창의 운전원 고르기 창에서 adb 탭으로 사람을 고르면 배정은 되지만 같은 탭이 뒤 땅으로 처리되어 트럭 창이 닫힘 — KI-021과 같은 현상. 운전원이 트럭에 타기 전에 Test Drive를 눌러야 하므로(타고 나서 일이 없으면 STEP 074 규칙대로 내림) 트럭 창을 다시 열어 눌렀음
- 테스트 결과: 컴파일 오류 0 / EditMode 466/466 통과 / PlayMode 152/152 통과 / 실기기(Galaxy A52s, step077_dev.apk): 초록 적재 자리·주황 하역 자리 바닥 표시, 일꾼 2명·트럭 2대로 일시정지 중 두 대 모두 Test Drive → 1배속: 한 대가 적재 자리를 예약하고 다른 한 대는 뒤에서 "Waiting for Loading spot (1st)"로 기다림 → 앞 트럭이 20분 뒤 떠나자 바로 들어가 "At Loading spot" → 하역 자리에서도 같은 줄 서기(로그 "waits for spot.unloading (place 1)") → 두 대 모두 완주 후 주차·운전원 하차. 게임 오류 로그 없음. Stop·연료 없음·고장 때 예약 반납은 자동 테스트로만 확인(실기기 미실행). 개발자 확인 대기
- 커밋: STEP 077 구현 커밋(`git log --grep "STEP 077"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 078 광석 적재

## STEP 077 — 적재 및 하역 위치 예약 (COMPLETED)
- 날짜: 2026-12-11
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(한 대는 초록 적재 자리, 다른 한 대는 뒤에서 "Waiting for Loading spot (1st)", 자리에 들어간 트럭 "At Loading spot", 두 대 모두 완주 후 주차)을 보고 확인.
테스트: EditMode 466/466 / PlayMode 152/152(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료). 하역 자리 줄 서기는 로그로 확인, Stop·연료 없음·고장 때 예약 반납은 자동 테스트로만 확인(실기기 미실행).
- Git: 완료 기록 커밋(`git log --grep "STEP 077"`), GitHub push
- 다음 작업: STEP 078 광석 적재

## STEP 078 — 광석 적재 (TEST_PENDING)
- 날짜: 2026-12-11
- 개발자 결정: 게임 1분마다 조금씩 계속 싣기 / 저장소가 부족하면 있는 만큼 싣고 출발 / 적재 중 멈추면 실은 만큼 트럭에 그대로 / 하역(STEP 079) 전까지 시험 주행은 광석을 싣고 돌아와 주차
- 변경 내용:
  - Logistics(새 코드): TruckLoading(트럭 적재의 유일한 곳 — 1분마다 적재 속도·저장소 재고·짐칸 빈 공간 중 가장 작은 양을 새 거래 번호로 Inventory.TryTransfer, 원광석이 금 함유량 비율대로 함께 이동해 품위·총량 그대로, 가득 차거나 저장소가 비면 끝)
  - Logistics: RouteSpotGate가 적재 자리에서는 TruckLoading으로 1분씩 적재, 하역 자리에서는 머무는 시간(20분)만 기다림(079 전까지), 예약이 없는 트럭은 적재하지 않음. LogisticsSystem에 Inspector 적재 속도(1,000 kg/분)와 Loading. TransportSpot.Configure(코드·테스트에서 자리 종류 지정)
  - Vehicles: IRouteSpotGate의 DwellMinutes를 IsLoadingSpot·WorkMinute(자리에서 게임 1분 일하기, 끝나면 true)로 바꿈 — Logistics와 Workers는 계속 서로 참조하지 않음
  - Workers: EquipmentWorkController가 자리에서 정해진 시간을 기다리는 대신 게임 1분마다 WorkMinute를 묻고 끝나면 자리를 비우고 출발(느린 프레임은 한 번에 최대 60분까지 따라잡음, 운전원이 타고 있지 않으면 일하지 않음). TruckDrives가 "적재 중"을 기억(IsLoadingAtSpot)
  - UI: 트럭 창 상태 줄 "Loading 4.00 / 10.00 t"(EquipmentInfoFormat.LoadingStatus), Load 줄도 함께 늘어남
  - 테스트: EditMode TruckLoadingTests 6, SpotReservationsTests 생성자 수정, PlayMode SpotReservationSceneTests에 광석을 넣고 총량·금·Loading 글자·10 t 적재 확인 추가 + 새 테스트 1(적재 중 Stop하면 실은 만큼 남음)
  - 문서: PROJECT_STRUCTURE(TruckLoading·IRouteSpotGate·LogisticsSystem·테스트), GAME_DESIGN, DEVELOPMENT_RULES(트럭 적재는 TruckLoading으로만)
- 문제·해결: (1) 새 테스트 파일에 Vehicles 참조(using)가 빠져 컴파일 오류(SpotAccess를 찾지 못함) → using 추가 (2) 장면 테스트는 이제 광석을 넣으므로 정리 때 중앙 재고도 새 게임 상태로 되돌림
- 실기기 메모: 굴착기는 TEC 40, 트럭은 TEC 30이 필요해서 TEC 22–23 신입 2명은 광맥 B에서 손으로 채굴, TEC 52 베테랑이 트럭 운전
- 테스트 결과: 컴파일 오류 0 / EditMode 472/472 통과 / PlayMode 153/153 통과 / 실기기(Galaxy A52s, step078_dev.apk): 광부 2명이 광맥 B에서 채굴해 광석 저장소 12.02 t → 트럭 시험 주행 → 적재 자리에서 트럭 창 "Loading 2.00 / 10.00 t", 상단 바 광석이 실은 만큼 줄어듦(트럭 짐은 상단 바 합계에서 빠짐) → 10.00 / 10.00 t로 가득 차자 출발 → 하역 자리를 거쳐 짐을 실은 채 주차(Load 10.00 / 10.00 t). 게임 오류 로그 없음. 저장소가 부족할 때 있는 만큼 싣기와 적재 중 Stop은 자동 테스트로만 확인(실기기 미실행). 개발자 확인 대기
- 커밋: STEP 078 구현 커밋(`git log --grep "STEP 078"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 079 광석 하역

## STEP 078 — 광석 적재 (COMPLETED)
- 날짜: 2026-12-11
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(출발 전 광석 저장소 11.75 t, 적재 자리에서 "Loading 2.00 / 10.00 t"와 실은 만큼 줄어든 상단 바 광석, 한 바퀴 뒤 10.00 / 10.00 t을 실은 채 주차)을 보고 확인.
테스트: EditMode 472/472 / PlayMode 153/153(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료). 저장소가 부족할 때 있는 만큼 싣기와 적재 중 Stop은 자동 테스트로만 확인(실기기 미실행).
- Git: 완료 기록 커밋(`git log --grep "STEP 078"`), GitHub push
- 다음 작업: STEP 079 광석 하역

## STEP 079 — 광석 하역 (TEST_PENDING)
- 날짜: 2026-12-11
- 개발자 결정: 게임 1분에 2 t씩 내리기 / 쇄석기 투입구가 가득 차면 내릴 수 있는 만큼 내리고 자리에서 대기("Waiting: Crusher hopper full"), Stop하면 남은 짐을 실은 채 주차장으로 / 실기기 확인은 트럭 1대로 세 바퀴(1·2바퀴로 투입구 20 t를 채우고 3바퀴에서 대기 확인 후 Stop) / 운송 요청은 이번 단계에서 건드리지 않음(STEP 080)
- 변경 내용:
  - Vehicles(새 코드): SpotWork(자리에서 1분 일한 결과 Working·Finished·Blocked). IRouteSpotGate에 IsUnloadingSpot, WorkMinute가 bool 대신 SpotWork를 돌려줌
  - Logistics(새 코드): TruckUnloading(트럭 하역의 유일한 곳 — 1분마다 하역 속도·짐·투입구 빈 공간 중 가장 작은 양을 새 거래 번호로 Inventory.TryTransfer, 금 함유량 함께 이동, 짐이 비면 Finished, 투입구가 가득 차면 Blocked)
  - Logistics: RouteSpotGate가 하역 자리에서 TruckUnloading으로 하역(시험용 머무는 시간 삭제). LogisticsSystem에 Inspector 하역 속도(2,000 kg/분)와 Unloading
  - Workers: EquipmentWorkController가 SpotWork에 따라 계속·출발·대기. Blocked면 자리를 잡은 채 매분 다시 시도. TruckDrives가 "하역 중"·"막힘"을 기억(IsUnloadingAtSpot·IsBlockedAtSpot)
  - UI: 트럭 창 상태 줄 "Unloading 8.00 / 10.00 t"(EquipmentInfoFormat.UnloadingStatus), 막히면 빨간 "Waiting: Crusher hopper full"(HopperFull)
  - 테스트: EditMode TruckUnloadingTests 6(새), TruckLoadingTests·SpotReservationsTests 생성자·SpotWork로 수정, PlayMode SpotReservationSceneTests — 트럭 2대가 싣고 내려 0 t·투입구 20 t(매 프레임 총량·금 그대로) + 새 테스트 1(투입구 15 t에서 5 t만 내리고 대기, Stop하면 5 t를 실은 채 주차)
  - 문서: PROJECT_STRUCTURE(TruckUnloading·SpotWork·IRouteSpotGate·RouteSpotGate·LogisticsSystem·테스트), GAME_DESIGN, DEVELOPMENT_RULES(트럭 하역은 TruckUnloading으로만, 넘치는 광석을 버리지 않음)
- 문제·해결: 장면 테스트가 광석 저장소를 채우므로 정리 때 중앙 재고를 먼저 새 게임 상태로 되돌림(투입구 사전 채우기용 FillOre 도우미 추가)
- 실기기 메모: 이번 후보에 베테랑이 2명(Ada Boone TEC 48, Cora Dalton TEC 59)이라 Ada Boone이 굴착기로 광맥 B를 함께 채굴(광석이 빨리 쌓임), 신입 2명은 손 채굴, Cora Dalton이 트럭 운전. 하역 자리에서 대기하는 동안에도 연료가 조금씩 줄어듦(154.2 → 148.0 L, 기존 STEP 075 규칙대로 운전 중인 장비는 연료를 씀). 쇄석기가 투입구 광석을 아직 처리하지 않으므로 투입구는 20 t에서 그대로(이후 가공 단계)
- 테스트 결과: 컴파일 오류 0 / EditMode 478/478 통과 / PlayMode 154/154 통과 / 실기기(Galaxy A52s, step079_dev.apk): 1바퀴(3배속) 후 쇄석기 창 "Hopper 10.00 / 20.00 t" → 2바퀴(1배속) 하역 자리에서 트럭 창 "Unloading 8.00 / 10.00 t", 끝나고 Load 0.00 t, 쇄석기 창 "Hopper 20.00 / 20.00 t" → 3바퀴: 9.64 t를 싣고 하역 자리에서 빨간 "Waiting: Crusher hopper full"로 계속 대기(10초 뒤에도 같음) → Stop: 자리를 풀고(로그 "freed spot.unloading") 9.64 / 10.00 t를 실은 채 주차·운전원 하차. 게임 오류 로그 없음. 부분 하역(투입구가 거의 찼을 때 일부만 내림)은 자동 테스트로만 확인(실기기 미실행). 개발자 확인 대기
- 커밋: STEP 079 구현 커밋(`git log --grep "STEP 079"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 080 차량 자동 운송 상태 머신

## STEP 079 — 광석 하역 (COMPLETED)
- 날짜: 2026-12-11
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(1바퀴 후 Hopper 10.00 / 20.00 t, 2바퀴 하역 자리에서 "Unloading 8.00 / 10.00 t", 2바퀴 후 Hopper 20.00 / 20.00 t, 3바퀴 빨간 "Waiting: Crusher hopper full", Stop 후 9.64 / 10.00 t를 실은 채 주차)을 보고 확인.
테스트: EditMode 478/478 / PlayMode 154/154(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료). 부분 하역은 자동 테스트로만 확인(실기기 미실행).
- Git: 완료 기록 커밋(`git log --grep "STEP 079"`), GitHub push
- 다음 작업: STEP 080 차량 자동 운송 상태 머신

## STEP 080 — 차량 자동 운송 상태 머신 (TEST_PENDING)
- 날짜: 2026-12-11
- 개발자 결정: 트럭 창의 Auto haul 켜기/끄기(시험 주행 버튼 대체) / 할 일이 없으면 주차장 자기 자리에서 대기 / 싣기 전에 취소되면 돌아가고, 실었으면 끝까지 배달 / 고장·연료 없음·운전원 없음이면 요청을 목록으로 되돌리고 트럭은 광석을 실은 채, 다시 움직이면 그 광석부터 배달 / 끄면 지금 운송은 끝까지 / 켜짐 상태 저장 / 쇄석기 창에 "In progress · 트럭 이름"
- 변경 내용:
  - Logistics: TransportRequests에 맡기(TryTake)·되돌리기(TryRelease)·배달 완료(TryComplete)·TakenBy, 상태 InProgress·Completed, 변경 Taken·Released·Completed, 요청에 TruckId. 새 TruckHauls(요청 배정의 유일한 곳, Auto haul 켜짐 저장 "logistics.hauls" v1)·TruckHaulsSaveData. LogisticsSystem.Hauls
  - Vehicles: 새 IHaulDispatch(Logistics와 Workers를 잇는 약속, VehicleSystem.Hauls). RouteProgress 시작 지점 생성자
  - Workers: 새 HaulState·TruckHauling(자동 운송 상태 머신, AI StateMachine 사용). TruckDrives.TryStart(트럭, 시작 지점) — 실은 짐이 있으면 하역 지점부터. WorkerSystem.TruckHauling. EquipmentWorkController가 매 프레임 Step()을 부르고, Auto haul 트럭은 주차장에서 운전원을 내리지 않음
  - UI: 트럭 창 "Auto haul: On / Off" 버튼과 상태 줄(Waiting for work · To Loading spot · Loading · To Unloading spot · Unloading · Returning · Job cancelled, returning). 쇄석기 창 진행 중 요청 "Raw ore 10.00 t · In progress · Basic Dump Truck"(우선순위 버튼 꺼짐)
  - 테스트: EditMode TruckHaulingTests 9(새), PlayMode AutoHaulSceneTests 3(새), TruckRouteDriveTests를 버튼 대신 TruckDrives로 수정
  - 문서: PROJECT_STRUCTURE, GAME_DESIGN, DEVELOPMENT_RULES(요청 배정은 TruckHauls로만, 운송 상태는 TruckHauling으로만)
- 문제·해결: 무작위 테스트에서 투입구(20 t)가 차면 시험용 비우기가 실패 → 투입구가 차면 광석 저장소로 비우게 수정, 배달 횟수 기준을 현실적으로(5회 초과) 조정. 장면 고장 테스트에서 배달 완료가 트럭이 자리를 떠나는 한 프레임 뒤에 처리되므로 요청 수 0까지 기다리게 수정
- 실기기 메모: 첫 후보 목록에 TEC 30 이상 운전원이 없어 2일째 새 목록에서 Ada Miller(TEC 31) 고용. 로그의 "finished its test drive" 문구는 STEP 074 시험 주행 때 문구 그대로(자동 운송 끝에도 같은 문구, 동작에는 영향 없음). 쇄석기 투입구가 아직 처리되지 않아 20 t가 차면 새 요청이 생기지 않으므로, 쇄석기 창의 "In progress · 트럭 이름"은 자동 테스트로만 확인(실기기 화면 미확인 — 운송이 게임 시간 몇 분이라 창을 열기 전에 끝남)
- 테스트 결과: 컴파일 오류 0 / EditMode 487/487 통과 / PlayMode 157/157 통과 / 실기기(Galaxy A52s, step080_dev.apk, 트럭 1대): Auto haul On → 광석 9.88 t에서 "Waiting for work"(운전원 탑승 대기) → 10 t가 되자 요청을 맡아 자동 출발(로그 "taken by Equipment#1") → 1회 배달 후 귀가·대기 → 2번째 요청: "To Loading spot" → "Loading 8.00 / 10.00 t" → "To Unloading spot"(10.00 t) → "Returning" → 쇄석기 창 "Hopper 20.00 / 20.00 t"·"No transport requests" → 주차장에서 "Waiting for work"(운전원 탑승) → Auto haul Off → "Parked"·운전원 하차. 게임 오류 로그 없음. 취소·고장·연료 없음은 자동 테스트로만 확인(실기기 미실행). 개발자 확인 대기
- 커밋: STEP 080 구현 커밋(`git log --grep "STEP 080"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 081 차량 충돌 및 정체 처리

## STEP 080 — 차량 자동 운송 상태 머신 (COMPLETED)
- 날짜: 2026-12-11
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(Auto haul On 후 "Waiting for work", "To Loading spot", "Loading 8.00 / 10.00 t", "To Unloading spot", "Returning", 쇄석기 창 Hopper 20.00 / 20.00 t·No transport requests, 주차장에서 운전원 탑승 대기, Auto haul Off 후 "Parked")을 보고 확인.
테스트: EditMode 487/487 / PlayMode 157/157(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료). 쇄석기 창 "In progress · 트럭 이름"과 취소·고장·연료 없음은 자동 테스트로만 확인(실기기 미실행).
- Git: 완료 기록 커밋(`git log --grep "STEP 080"`), GitHub push
- 다음 작업: STEP 081 차량 충돌 및 정체 처리

## STEP 081 — 차량 충돌 및 정체 처리 (TEST_PENDING)
- 날짜: 2026-12-11
- 개발자 결정: 앞차 감지 후 정지(앞쪽 약 4 m 안에 다른 장비가 있으면 멈추고 떠나면 출발, "Waiting: vehicle ahead", 기존 밀어내기는 보조) / 정체 판단 1배속 20초 / 단계적 자동 복구(1단계 길 다시 찾기·비켜 가기 → 2단계 예약 해제·요청 되돌리기·귀가, "Stuck, recovering") / 실기기는 트럭 2대 자동 운송
- 변경 내용:
  - Vehicles(새 코드): TrafficRules(앞쪽 판정·마주 봄 우선순위 — 번호가 작은 트럭이 먼저), JamWatch·JamStep(0.5 m 안에서 20초 → Retry, 20초 더 → GiveUp)
  - Workers(새 코드): TruckTraffic(앞차 대기·5초 비켜 가기·정체 복구 중, WorkerSystem.Traffic). EquipmentWorkController.StepTraffic — 기계가 움직인 뒤 트럭마다 앞쪽 장비(주차 중 제외, 작업 자리 줄 대기 중인 트럭은 판정 안 함)를 보고 멈춤/출발, 정체 시간 세기(적재·하역·줄 대기·운전원 없음은 안 셈), 2단계는 TruckDrives.Fail("stuck for 40 s")로 운송을 끝내 예약을 풀고 TruckHauling이 요청을 되돌림. 트럭이 밀려 3초 제자리(Stuck)면 재시도 횟수를 쓰지 않고 다시 출발(긴 정체는 JamWatch가 판단)
  - AI: CharacterMover.SetHeld·IsHeld(멈춘 동안 3초 제자리 판정도 멈춤)
  - UI: 트럭 창 노란 "Waiting: vehicle ahead", 빨간 "Stuck, recovering"
  - 테스트: EditMode TruckTrafficTests 6(새), PlayMode TruckTrafficSceneTests 2(새)
  - 문서: PROJECT_STRUCTURE, GAME_DESIGN, DEVELOPMENT_RULES(교통 상태는 TruckTraffic, 정체 포기는 TruckDrives.Fail로만), KNOWN_ISSUES(KI-025, KI-026)
- 계획서 항목 대응: 안전 거리·앞 차량 감지·이동 대기 = 앞차 감지 후 정지, 경로 구간 점유 = 앞차 감지 + 기존 작업 자리 예약(STEP 077), 장시간 정체 감지·예약 해제·복구 가능한 정체 처리 = JamWatch와 단계적 복구
- 실기기 메모: 첫 실행에서 운전원을 Auto haul을 켜기 전에 배정했더니 둘 다 바로 내림(기존 동작, KI-026) → Auto haul을 먼저 켜고 다시 배정. 투입구가 차면 새 요청이 없어 두 번째 만남을 보려고 게임을 다시 시작(저장 기능 전이라 새 게임). 이웃 주차 칸에서 동시에 출발해 합류할 때 몸체가 잠깐 겹쳐 보임(KI-025, 곧 한 대가 기다리며 풀림)
- 테스트 결과: 컴파일 오류 0 / EditMode 493/493 통과 / PlayMode 159/159 통과(트럭 2대 장면 테스트: 앞차 대기 발생, 달리는 두 트럭 최소 중심 거리 2.64 m) / 실기기(Galaxy A52s, step081_dev.apk, 트럭 2대·운전원 2명·광부 2명, 광석 20 t·요청 2개에서 둘 다 Auto haul On): 두 트럭이 동시에 출발 → 로그 "Equipment#1 waits for Equipment#2 ahead" → 트럭 1 창 노란 "Waiting: vehicle ahead"(트럭 2가 앞에서 달림) → "To Loading spot" → 적재 자리 줄 대기(1st) → 차례로 적재·하역·배달 2건 → "Unloading 2.00 / 10.00 t" → 둘 다 주차장에서 "Waiting for work". 두 번 실행 모두 정체·복구 로그 없음, 게임 오류 로그 0. 억지 정체(움직이지 못하는 트럭)의 단계적 복구는 자동 테스트로만 확인(실기기 미실행). 개발자 확인 대기
- 커밋: STEP 081 구현 커밋(`git log --grep "STEP 081"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 082 물류 통합 및 무결성 테스트

## STEP 081 — 차량 충돌 및 정체 처리 (COMPLETED)
- 날짜: 2026-12-12
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(트럭 2대 동시 출발, 트럭 1 노란 "Waiting: vehicle ahead", "To Loading spot", "Unloading 2.00 / 10.00 t", 둘 다 귀가 후 "Waiting for work")을 보고 확인. 합류 때 몸체가 잠깐 겹치는 것(KI-025)과 Auto haul 전 운전원 배정 시 하차(KI-026)는 미해결로 남김.
테스트: EditMode 493/493 / PlayMode 159/159(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료). 억지 정체의 단계적 복구는 자동 테스트로만 확인(실기기 미실행).
- Git: 완료 기록 커밋(`git log --grep "STEP 081"`), GitHub push
- 다음 작업: STEP 082 물류 통합 및 무결성 테스트

## STEP 082 — 물류 통합 및 무결성 테스트 (TEST_PENDING)
- 날짜: 2026-12-12
- 개발자 결정: 통합 테스트 묶음 1개 / 문제를 찾으면 이번 단계에서 고침 / 실기기 확인은 자동 테스트로 대신
- 변경 내용:
  - 테스트(새): PlayMode LogisticsIntegritySceneTests 6개 — 실제 장면에서 Auto haul 트럭으로 ① 트럭 1대·요청 1건 ② 트럭 3대가 투입구 20 t 채우기 ③ 적재 중 요청 취소(실은 광석은 배달, 요청은 다시 안 생김) ④ 하역하러 가는 사이 투입구가 거의 참(들어가는 5 t만 하역, 나머지는 트럭에 남고 투입구 20 t) ⑤ 실은 채 고장(광석·금 그대로, 수리 후 20 t 배달) ⑥ 품위 3 g/t·9 g/t 광석 섞기(투입구에 금 120,000 ± 40 mg 도착)
  - 장부 검사(Ledger): 매 프레임 원광석 kg·금 mg 총량 불변, 장소(광석 저장소·트럭 짐칸·투입구) 합계 = 총량, 음수 없음, 빈 더미의 금 0, 장소별 평균 품위(1 t당 2 mg + 5 mg 반올림 허용)
  - 게임 코드 변경 없음(보존·복제·음수 문제가 발견되지 않음)
  - 문서: PROJECT_STRUCTURE(테스트 줄)
- 계획서 항목 대응: 트럭 1대·여러 대 운송, 요청 취소, 투입구 포화, 장비 고장, 광석 품위 보존, 재고 무결성 = 위 6개 상황과 장부 검사
- 테스트 결과: 컴파일 오류 0 / LogisticsIntegritySceneTests 6/6 통과(87초) / EditMode 493/493 통과 / PlayMode 165/165 통과(381초) / 실기기: 미실행(개발자 결정으로 자동 테스트로 대신). 개발자 확인 대기
- 커밋: STEP 082 커밋(`git log --grep "STEP 082"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 083 쇄석기 기본 시스템

## STEP 082 — 물류 통합 및 무결성 테스트 (COMPLETED)
- 날짜: 2026-12-12
개발자 확인 "확인완료": 자동 테스트 결과(LogisticsIntegritySceneTests 6/6, 광석·금 보존 문제 없음)를 보고 확인. 실기기 확인은 개발자 결정으로 자동 테스트로 대신.
테스트: LogisticsIntegritySceneTests 6/6 / EditMode 493/493 / PlayMode 165/165(구현 커밋 때 실행) / 실기기: 미실행(자동 테스트로 대신).
- Git: 완료 기록 커밋(`git log --grep "STEP 082"`), GitHub push
- 다음 작업: STEP 083 쇄석기 기본 시스템

## STEP 083 — 쇄석기 기본 시스템 (TEST_PENDING)
- 날짜: 2026-12-12
- 개발자 결정: 게임 1분에 1 t / 쇄석기 안 가공 광석 출구 20 t / 자동 + On/Off 버튼 / Prefab + 작동 표시(도는 롤러), 실기기 확인
- 변경 내용:
  - Economy: Inventory.TryConvertOre(한 저장소 안에서 원광석 → 가공 광석, 무게와 금 몫이 함께, 거래 번호 하나)·TryAddEmptyResource(예전 저장 파일에 빈 출구 칸)
  - Data: 쇄석기 카테고리가 원광석(투입구)·가공 광석(출구)을 각각 20 t
  - Processing(새 코드): ProcessingSystem(게임 1분마다), CrusherWork(1분에 최대 1 t, 투입구에 남은 양·출구 빈 공간만큼만, 상태 Off·NoOre·OutputFull·Crushing, 켜짐 저장 "processing.crusher"), CrusherState, CrusherWorkSaveData, CrusherStorage(찾기·출구 붙이기), CrusherView(작동 중에만 롤러 회전)
  - 장면: GameBootstrap 자식 Processing, 쇄석기를 Prefab(Prefabs/Processing/Crusher)으로 — 위에 분쇄 롤러와 노란 이빨 4개(재질 M_CrusherRoller·M_CrusherTeeth), 쇄석기 창에 상태 줄(초록 Crushing 1.00 t/min·노랑 Waiting: no ore·빨강 Stopped: output full·회색 Off)·Output 줄·Crusher: On/Off 버튼
  - 테스트: EditMode CrusherWorkTests 9(새), PlayMode CrusherSceneTests 5(새). 기존 물류 장면 테스트 5개(AutoHaul·CrusherPanel·LogisticsIntegrity·SpotReservation·TruckTraffic)는 투입구 양을 그대로 확인하므로 시작 때 쇄석기를 끔. InventoryTests·InventorySystemTests는 쇄석기 출구 20 t를 확인하도록 고침
  - 문서: GAME_DESIGN, PROJECT_STRUCTURE, DEVELOPMENT_RULES(쇄석은 CrusherWork 한 곳, 광석 종류 바꾸기는 TryConvertOre 한 번)
- 계획서 항목 대응: 쇄석기 Prefab = Prefabs/Processing/Crusher, 원광석 투입 = 투입구(트럭 하역), 처리 속도·처리 용량 = 1 t/분·출구 20 t, 작업 대기열 = 투입구 원광석(들어온 순서로 한 더미), 가공 광석 생성 = TryConvertOre, 가공 중 정지 처리 = Off·광석 없음·출구 가득(1분 단위라 잃는 양 없음)
- 작업 중 고친 것: 처음에 가공 시스템 시작 순서 번호가 장비 시스템과 같아 게임이 시작되지 않음(장면 테스트에서 발견) → Domains + 20으로. 장면 테스트에서는 Prefab 연결 정보가 사라져 Prefab 파일 자체를 확인하도록 바꿈
- 테스트 결과: 컴파일 오류 0 / EditMode 502/502 통과 / CrusherSceneTests 5/5 통과 / PlayMode 전체 169/170(실패 1개는 InventorySystemTests가 '쇄석기에 가공 광석 칸이 없다'를 확인하던 것 — 이번 결정대로 출구 20 t를 확인하도록 고친 뒤 InventorySystemTests·CrusherPanelSceneTests 6/6 통과. 전체 재실행은 안 함) / 실기기(Galaxy A52s, step083_dev.apk, 광부 2명·굴착기 1대·트럭 1대 Auto haul): 첫 배달 중 쇄석기 창 초록 "Crushing 1.00 t/min"·Hopper 1.00·Output 9.00 t, 롤러 이빨 위치가 프레임마다 바뀜(회전), 빈 투입구 "Waiting: no ore", 출구 20 t 뒤 트럭이 더 가져오면 빨강 "Stopped: output full"(Hopper 20.00·Output 20.00 t), Crusher 버튼으로 "Off". 운전원이 쉬러 내려 4 t만 실은 채 먼저 배달한 경우도 총량이 맞음(14 t + 10 t = 출구 20 t + 투입구 4 t). 게임 오류 로그 0. 개발자 확인 대기
- 참고: 금 가공(STEP 084·085) 전이라 출구 20 t가 차면 쇄석기는 계속 멈춰 있음(정상 — 다음 단계에서 출구를 비움)
- 커밋: STEP 083 커밋(`git log --grep "STEP 083"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 084 금 추출 및 회수 계산

## STEP 083 — 쇄석기 기본 시스템 (COMPLETED)
- 날짜: 2026-12-12
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(초록 "Crushing 1.00 t/min"·Hopper 1.00·Output 9.00 t, 롤러 확대 4장 — 이빨 위치가 바뀜, 빨강 "Stopped: output full"·Hopper 20.00·Output 20.00 t, "Crusher: Off")을 보고 확인.
테스트: EditMode 502/502 / CrusherSceneTests 5/5 / PlayMode 전체 169/170 후 실패 테스트(옛 기대값) 고쳐 해당 묶음 6/6(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 083"`), GitHub push
- 다음 작업: STEP 084 금 추출 및 회수 계산

## STEP 084 — 금 추출 및 회수 계산 (TEST_PENDING)
- 날짜: 2026-12-12
- 개발자 결정: 회수율 85% / 금 가공 시설이 실제로 작동(쇄석기 출구 → 금 창고) / 게임 1분에 1 t / 작은 창 + 실기기 확인
- 변경 내용:
  - Economy: Inventory.TryExtractGold(광석 저장소에서 광석과 그 금 몫 전체를 빼고 금 창고에 0~몫만큼 금을 넣음 — 거래 번호 하나, 몫보다 많은 금은 거부, 금 창고 공간이 모자라면 아무것도 안 바뀜)
  - Processing(새 코드): GoldRecovery(정수 계산 — 1/1000 mg 단위 나머지를 다음 처리에 이어 붙임, 설계 공식 t × g/t × 회수율), GoldPlantWork(1분에 최대 1 t, 상태 Off·NoOre·VaultFull·Processing, 저장 "processing.gold_plant" — 켜짐·나머지·만든 금·처리량), GoldPlantState, GoldPlantWorkSaveData, GoldPlantView(작동 중에만 지붕 위 통 회전). ProcessingSystem이 게임 1분마다 쇄석기 다음에 금 가공 시설을 돌림(회수율 850‰·1,000 kg/분 Inspector 설정)
  - UI: GoldPlantPanel·GoldPlantFormat — 금 가공 시설을 누르면 "Gold Plant" 창(상태 줄 색, Feed·Recovery·Gold made, "Plant: On/Off")
  - 장면: GoldProcessing을 Prefab(Prefabs/Processing/GoldPlant)으로, 지붕 위 통 + 노란 날개 2개(충돌체 없음), HUD에 GoldPlantPanel(연료 탱크 창 복제)
  - 테스트(새): GoldPlantWorkTests 10개(EditMode), GoldPlantSceneTests 4개(PlayMode). CrusherSceneTests는 출구 양을 확인하므로 시작 때 금 가공 시설을 끔
  - 문서: GAME_DESIGN(금 가공 시설), PROJECT_STRUCTURE(새 클래스·Prefab·창·장면), DEVELOPMENT_RULES 33번(금 추출은 GoldPlantWork·TryExtractGold로만)
- 작업 중 고친 것: 쇄석기와 금 가공 시설이 같은 1분에 돌아 쇄석기가 만든 가공 광석을 금 가공 시설이 바로 가져가므로, 출구가 늘 0으로 보여 일하는 중에도 창이 "Waiting: no crushed ore"·통이 멈춤(장면 테스트에서 발견) → 지난 1분에 처리했으면 출구가 0이어도 "Processing"으로 표시
- 테스트 결과: 컴파일 오류 0 / EditMode 512/512 통과 / PlayMode 전체 174/174 통과(GoldPlantSceneTests 4/4 포함 — 처음 실행에서 위 표시 문제 1개 실패, 고친 뒤 전체 통과) / 실기기(Galaxy A52s, step084_dev.apk, 굴착기 1대·트럭 1대 Auto haul, 광맥 9 g/t): 첫 트럭 10 t가 쇄석기 → 금 가공 시설을 거쳐 상단 바 "Gold 76.50 g"·창 "Gold made 76.50 g"(10 t × 9 g/t × 85%와 정확히 같음), 두 번째 트럭 하역 중 창 초록 "Processing 1.00 t/min"(Feed 0.00 t여도 작동 중으로 표시), 1분마다 7.65 g씩 늘어 84.15 g → 145.35 g → 153.00 g(2대분 정확히), 지붕 위 통 날개 각도가 프레임마다 바뀜(회전), "Plant: Off" 누르면 회색 "Off". 게임 오류 로그 0. 개발자 확인 대기
- 참고: 실기기 첫 게임에서 굴착기가 연료·고장으로 돌아온 뒤 돈($991)이 모자라 다시 보내지 못함 — 기존 STEP 075 동작(새 게임으로 다시 확인). 금 창고는 5,000 g이라 9 g/t 광석 약 650 t 뒤에 "Stopped: vault full"(금 판매는 이후 단계)
- 커밋: STEP 084 커밋(`git log --grep "STEP 084"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 085

## STEP 084 — 금 추출 및 회수 계산 (COMPLETED)
- 날짜: 2026-12-12
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(초록 "Processing 1.00 t/min"·금 84.15 g, 지붕 위 통 확대 4장 — 날개 각도가 바뀜, 금 145.35 g으로 증가, "Plant: Off" 회색·트럭 2대분 153.00 g)을 보고 확인.
테스트: EditMode 512/512 / PlayMode 전체 174/174(구현 커밋 때 실행) / 실기기 확인: 통과(첫 트럭 10 t → 76.50 g 정확, 화면 캡처로 개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 084"`), GitHub push
- 다음 작업: STEP 085 금 창고 및 생산 완료 처리

## STEP 085 — 금 창고 및 생산 완료 처리 (TEST_PENDING)
- 날짜: 2026-12-12
- 개발자 결정: 금 창고 5,000 g 그대로 / 남은 자리만큼만 처리 / 작은 창 만들기 / 자동 테스트 + 실기기 화면
- 사전 분석: 금 창고 데이터·용량·금 재고(Inventory)와 생산 완료 거래(TryExtractGold 한 번)는 STEP 042·084에 이미 있음. 처리 중인 금은 따로 없음(광석 안이나 창고 안에만 있음). 남은 문제는 1분 분량이 다 안 들어가면 그 1분 전체를 기다려 창고에 최대 약 7 g 빈자리가 남는 것과, 금 창고를 눌러도 창이 없는 것
- 변경 내용:
  - Processing: GoldPlantWork — 남은 자리가 1분 분량보다 작으면 들어가는 만큼의 광석(kg)만 처리해 창고를 끝까지 채움(LargestAmountThatFits, 반씩 나눠 찾기). 1 kg 분량도 안 들어가면 아무것도 바꾸지 않고 "Stopped: vault full"로 대기, 광석과 그 금은 쇄석기 출구에 그대로. 금을 빼면 다음 1분부터 저절로 다시 작동
  - UI: GoldVaultPanel·GoldVaultFormat — 금 창고를 누르면 "Gold Vault" 창(초록 "Storing gold" / 빨강 "Full: sell gold to make room", Stored·Capacity·Filled %·노란 막대). 개발용 빌드에만 "Dev" 버튼(창고를 4,990 g까지 채움 — 실기기에서 가득 찬 화면을 보기 위함, 출시 빌드에는 안 보임)
  - 장면: HUD/SafeArea/GoldVaultPanel(금 가공 시설 창 복제), HUD에 GoldVaultPanel 컴포넌트(금 창고 연결)
  - 테스트(새): GoldVaultTests 5개(EditMode), GoldVaultSceneTests 3개(PlayMode). GoldPlantWorkTests의 금 창고 가득 테스트를 남은 자리만큼 처리하도록 고침
  - 문서: GAME_DESIGN(금 창고), PROJECT_STRUCTURE(변경·새 창·테스트·장면), DEVELOPMENT_RULES 33번(창고 용량 넘기거나 금 버리지 않기, 개발용 금은 개발 빌드에서만)
- 작업 중 고친 것: 새 테스트의 기대값을 제가 손으로 잘못 계산함(353 kg × 8.5 mg = 3,000.5 mg은 3,000 mg으로 들어감) — 코드는 맞았고 테스트 기대값을 고침
- 테스트 결과: 컴파일 오류 0 / EditMode 517/517 통과 / PlayMode 전체 176/176 통과(Dev 버튼 테스트 추가 전) / Dev 버튼 추가 후 GoldVaultSceneTests·GoldPlantSceneTests 7/7·EditMode 517/517 통과 / 실기기(Galaxy A52s, step085_dev.apk): 금 창고 창 "Storing gold"·0.00 g·5,000.00 g·0% → Dev 4,990.00 g·99%·노란 막대 → 굴착기 1대·트럭 1대 Auto haul(9 g/t)로 창고가 4,999.99 g까지 차고 빨강 "Full: sell gold to make room", 금 가공 시설 빨강 "Stopped: vault full"·Feed 8.69 t·Gold made 9.99 g(1.31 t × 9 g/t × 85%), 게임 2시간 뒤에도 Feed 8.69 t·금 4,999.99 g 그대로(광석·금 사라지지 않음). 게임 오류 로그 0. 개발자 확인 대기
- 참고: 금 판매(STEP 086) 전이라 실제 게임에서는 창고가 가득 차면 금을 뺄 방법이 아직 없음(정상 — 다음 단계). 창고 꽉 참 상태에서 쇄석기 출구 20 t가 차면 쇄석기도 "Stopped: output full"로 멈춤
- 커밋: STEP 085 커밋(`git log --grep "STEP 085"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 086 금 판매 거래

## STEP 085 — 금 창고 및 생산 완료 처리 (COMPLETED)
- 날짜: 2026-12-12
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(금 창고 창 0.00 g / 5,000.00 g, Dev 버튼으로 4,990.00 g·99%, 창고 4,999.99 g까지 차고 빨강 "Full: sell gold to make room", 금 가공 시설 빨강 "Stopped: vault full"·Feed 8.69 t, 게임 2시간 뒤에도 8.69 t·4,999.99 g 그대로)을 보고 확인.
테스트: EditMode 517/517 / PlayMode 전체 176/176 + Dev 버튼 추가 후 장면 테스트 7/7(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 085"`), GitHub push
- 다음 작업: STEP 086 금 판매 거래

## STEP 086 — 금 판매 거래 (TEST_PENDING)
- 날짜: 2026-12-13
- 개발자 결정: 금 가격 $60/g 고정 / 금 창고 창에 판매 버튼 / $1 단위로 나눠지는 만큼만 판매(나머지 금은 창고에 남김) / 자동 테스트 + 실기기 화면
- 사전 분석: 금 가격($60/g)은 설정 카드 Economy_Default에 이미 있음(STEP 039). 지갑(Wallet)과 재고(Inventory)는 각각 거래 번호 중복을 막지만, 금을 빼고 돈을 넣는 것을 한 번에 처리하는 곳이 없었음
- 변경 내용:
  - Economy(새 코드): GoldSale·GoldSaleResult — 금을 파는 유일한 곳. 먼저 모두 검사(수량·$1 단위·창고 보유량·지갑 최대) → 금 창고에서 금 빼기 → 같은 거래 번호로 지갑에 돈 넣기, 돈 넣기가 실패하면 금을 되돌림. $60/g이면 50 mg = $3 단위. EconomySystem.GoldSale로 연결
  - UI: 금 창고 창에 "Sell 100 g ($6,000)"·"Sell all ($4,590)" 버튼(팔 수 없으면 회색 + "Not enough gold"·"No gold to sell"·"Money is full")
  - 장면: GoldVaultPanel에 SellRow(버튼 2개), 창 높이 516
  - 테스트(새): GoldSaleTests 8개(EditMode), GoldVaultSceneTests에 판매 장면 테스트 1개
  - 문서: GAME_DESIGN(금 판매), PROJECT_STRUCTURE(GoldSale·창·테스트·장면), DEVELOPMENT_RULES 33번(금 판매는 GoldSale.TrySell로만)
- 작업 중 고친 것: 창 코드에 넣은 설명 문구(Tooltip)의 따옴표가 깨져 컴파일 오류 → 문구를 고침(게임 동작과 무관)
- 테스트 결과: 컴파일 오류 0 / EditMode 525/525 통과 / PlayMode 전체 178/178 통과 / 실기기(Galaxy A52s, step086_dev.apk, 굴착기 1대·트럭 1대 Auto haul, 9 g/t): 금이 없을 때 두 버튼 회색 "Not enough gold"·"No gold to sell" → 트럭 2대분 153.00 g에서 "Sell 100 g ($6,000)"·"Sell all ($9,180)" → Sell 100 g: $2,094 → $8,094, 금 53.00 g("Not enough gold"로 바뀜, "Sell all ($3,180)") → Sell all: $11,274, 금 0.00 g. 153 g × $60 = $9,180과 정확히 같음. 기기 로그 "Sold 100000 mg of gold for $6000"·"Sold 53000 mg of gold for $3180", 게임 오류 0. 개발자 확인 대기
- 참고: 회색 버튼은 원래 버튼 색(어두운 초록)이 흐려지는 방식이라 완전한 회색은 아님(글자로 이유를 보여 줌). 실기기 확인 중 트럭 운전원이 밤사이 내려 다시 배정함 — 기존 동작(이번 단계와 무관)
- 커밋: STEP 086 커밋(`git log --grep "STEP 086"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 087 통합 운영비

## STEP 086 — 금 판매 거래 (COMPLETED)
- 날짜: 2026-12-13
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(금이 없을 때 흐린 버튼 "Not enough gold"·"No gold to sell", 금 153.00 g·$2,094 → Sell 100 g $8,094·53.00 g → Sell all $11,274·0.00 g — 153 g × $60 = $9,180)을 보고 확인.
테스트: EditMode 525/525 / PlayMode 전체 178/178(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 086"`), GitHub push
- 다음 작업: STEP 087 통합 운영비

## STEP 087 — 통합 운영비 (TEST_PENDING)
- 날짜: 2026-12-13
- 개발자 결정: 자정에 급여와 함께 청구 / 전기료는 처리한 양만큼 / 돈이 모자라면 밀린 비용(Owed)으로 남기고 시설은 계속 작동 / 자정 비용 알림 + 실기기 화면
- 사전 분석: 장비 유지비(EquipmentModel.MaintenancePerDay)와 건물 운영비(BuildingDefinition.OperatingCostPerDay)는 설정 카드에 이미 있었지만 실제로 빠져나가는 곳이 없었음. 급여(Payroll)는 자정 GameDayStartedEvent에서 이미 지급 중
- 변경 내용:
  - Economy(새 코드): OperatingCosts(운영비를 빼는 유일한 곳, 저장 "economy.operating_costs") — 자정에 끝난 날을 한 번만 청구, 밀린 비용 → 장비 → 건물 → 전기 순서로 가진 돈만큼 빼고 나머지는 Owed로 남김, 다음 자정에 밀린 비용부터 냄. IOperatingCostSource·OperatingCostKind·OperatingCostsPaidEvent·OperatingCostsSaveData, OperatingCostBilling(자정 이벤트 연결, 급여 다음 순서), BuildingCostSource(건물 카드 운영비 합)
  - Vehicles: EquipmentUpkeepSource(보유 장비 유지비 합), VehicleSystem.Upkeep
  - Processing: PowerMeter(쇄석 $2/t·금 가공 $3/t, 1달러 미만은 다음 날로 이월, 저장 "processing.power"), ProcessingSystem이 매분 처리량을 기록
  - UI: OperatingCostsNotice·OperatingCostsFormat — 자정에 노란 "Daily costs: -$215 (equipment $70, buildings $45, power $100)", 밀리면 빨간 글자 + " · Owed $X"
  - 장면: GameBootstrap/OperatingCosts, HUD/SafeArea/CostsNotice(급여 알림 위)
  - 테스트(새): OperatingCostsTests 10개(EditMode), OperatingCostsSceneTests 2개(PlayMode)
  - 문서: GAME_DESIGN(통합 운영비), PROJECT_STRUCTURE, DEVELOPMENT_RULES 33번(운영비는 OperatingCosts 출처로만, 자정 순서는 급여 → 운영비)
- 작업 중 고친 것: OperatingCosts에 저장 규칙(ISaveable)의 인자 없는 ResetToNewGame()이 빠져 컴파일 오류 → 추가
- 테스트 결과: 컴파일 오류 0 / EditMode 535/535 통과 / PlayMode 전체 180/180 통과 / 실기기(Galaxy A52s, step087_dev.apk, 광부 2명·굴착기 1대·트럭 1대 Auto haul, 3배속): Day 2 00:02 노란 "Daily costs: -$115 (equipment $70, buildings $45, power $0)" + 초록 "Paid wages $182"(첫날은 아직 쇄석기에 광석이 들어가지 않아 전기 $0) → Day 3 00:03 "Daily costs: -$215 (equipment $70, buildings $45, power $100)" + "Paid wages $182", 돈 $2,153 → $1,756(= −$182 −$215). 전기 $100 = 쇄석 20 t × $2 + 금 가공 20 t × $3(금 153.00 g). 기기 로그에서 같은 순간 급여 다음 운영비 순서 확인, 게임 오류 0. 밀린 비용(Owed)은 자동 테스트로만 확인(실기기 미실행). 개발자 확인 대기
- 참고: 실기기 확인 중 트럭 운전원이 밤사이 내려 다시 배정함 — 기존 동작(이번 단계와 무관)
- 커밋: STEP 087 커밋(`git log --grep "STEP 087"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 088 경영 통계 및 생산 병목

## STEP 087 — 통합 운영비 (COMPLETED)
- 날짜: 2026-12-13
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 화면(Day 2 자정 노란 "Daily costs: -$115 (equipment $70, buildings $45, power $0)" + 초록 "Paid wages $182", Day 3 자정 "Daily costs: -$215 (equipment $70, buildings $45, power $100)" + "Paid wages $182", 돈 $2,153 → $1,756)을 보고 확인.
테스트: EditMode 535/535 / PlayMode 전체 180/180(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료). 밀린 비용(Owed)은 자동 테스트로만 확인.
- Git: 완료 기록 커밋(`git log --grep "STEP 087"`), GitHub push
- 다음 작업: STEP 088 경영 통계 및 생산 병목

## STEP 088 — 경영 통계 및 생산 병목 (TEST_PENDING)
- 날짜: 2026-12-13
- 개발자 결정: Stats 버튼 + 통계 창 / 오늘 + 어제 / 통계 창에 생산 단계별 줄 + 병목은 빨간 표시 / 자동 테스트 + 실기기 화면
- 사전 분석: 재고 알림(InventoryChangedEvent)과 돈 알림(MoneyChangedEvent)이 이미 있으나 재고 알림에는 '무슨 일로'(사유)가 빠져 채굴과 트럭 하역을 나눌 수 없었음. 설계도는 통계를 서비스 계층(L4, 읽기 전용)으로, 저장 이름 "stats.daily"를 예약해 둠. 각 단계 상태(쇄석기 NoOre·OutputFull·Off, 금 가공 VaultFull·Off)가 병목 판정의 단서
- 변경 내용:
  - Economy: InventoryChangedEvent에 Reason(재고에 준 사유) 추가 — 재고 동작은 그대로. Logistics: TruckUnloading.Reason = "Truck unloading" 상수
  - Stats(새 모듈 `Assets/_Game/Stats`, asmdef GoldMineFrontier.Stats): StatsSystem(InitOrder Services + 10, 알림만 읽음), StatsBook(오늘·어제 DailyStats, 저장 "stats.daily"), StatsMoneyKind(매출 sale.* · 투자 buy.equipment/hire.* · 무시 dev.* · 그 밖 비용), Bottleneck·BottleneckRules(금 창고 가득 → 쇄석기 출구 가득 → 쇄석기 꺼짐 → 투입구 가득 → 쇄석기가 광석을 기다림: 저장소에 1 t 이상이면 운송, 아니면 채굴 → 금 가공 꺼짐)·BottleneckTracker(최근 게임 60분 중 10분 이상 막힌 것 중 가장 긴 것)·ProductionSnapshot·ProductionStage
  - 집계: 채굴량·운송량(트럭이 쇄석기에 내린 양)·쇄석량·금 가공량·금 생산량, 매출·비용·순이익(= 매출 − 비용, 투자 제외)·투자, 광부 생산성(캔 양 ÷ 그날 캔 광부 수), 장비 가동률(굴착기 작업·트럭 주행/작업 시간 비율). 자정에 오늘 → 어제(급여·운영비 다음이라 그날 비용에 들어감)
  - UI: StatsPanel·StatsFormat — 아래 Shop 옆 "Stats" 버튼, 전체 화면 창(왼쪽 Today/Yesterday 표, 오른쪽 병목 요약과 1. Mining 2. Hauling 3. Crushing 4. Gold plant — 병목 단계만 빨강과 이유·힌트). Hire·Crew·Shop 창이 열리면 Stats 버튼도 숨김
  - 장면: GameBootstrap/Stats, HUD/SafeArea/StatsButton·StatsPanel(ShopPanel 복제)
  - 테스트(새): StatsTests 9개(EditMode), StatsSceneTests 2개(PlayMode). ArchitectureTests 참조 표에 Stats 추가(UI → Stats 허용)
  - 문서: PROJECT_STRUCTURE(Stats 모듈 위치 확정·4.2 표·클래스·테스트), GAME_DESIGN(경영 통계), DEVELOPMENT_RULES 33번(통계는 읽기만, 새 생산 단계는 고유 사유를 쓰고 StatsBook에 추가)
- 작업 중 고친 것: (1) 참조 규칙 테스트가 새 모듈을 몰라 실패 → 설계도 표와 함께 Stats를 등록 (2) 장면 테스트가 이름으로 다른 물체를 찾아 실패 → 창이 있는 HUD 안에서 찾도록 테스트를 고침(게임 동작은 정상, 에디터 플레이로 확인) (3) 실기기 첫 화면에서 긴 병목 이유가 줄바꿈되며 왼쪽 끝으로 돌아감 → 들여쓰기 태그로 오른쪽 칸에 맞춤 후 다시 빌드
- 테스트 결과: 컴파일 오류 0 / EditMode 544/544 통과 / PlayMode 전체 182/182 통과(들여쓰기 수정 후 EditMode 544/544·StatsSceneTests 2/2 다시 통과, PlayMode 전체는 수정 전 실행) / 실기기(Galaxy A52s, step088_dev.apk, 광부 2명·굴착기·트럭 Auto haul): Day 2 00:17 — 어제 Ore mined 11.23 t·hauled 0.00 t, Costs $305(급여 $190 + 운영비 $115), Net profit -$305(빨강), Investment $7,550($10,000 − $2,450), Machines running 38%, 빨간 "Bottleneck: Hauling (60 of the last 60 min)"·"2. Hauling — Ore waits in storage: add trucks or drivers"(실제로 트럭 운전원이 밤사이 내려 운송이 멈춰 있었음) → 운전원 다시 배정, 쇄석기 끔 → Day 2 10:18 — 오늘 hauled·crushed·processed 10.00 t, Gold made 76.50 g, Machines running 71%, 빨간 "3. Crushing — Crusher is off" → 금 판매 후 Revenue $4,590(= 76.50 g × $60)·Net profit $4,590(초록), 돈 $2,145 → $6,735. 기기 로그: 같은 순간 급여 → 운영비 → "[Stats] Day 1: mined 11234 kg … costs $305, profit $-305, investment $7550, machines running 38%", 게임 오류 0. 개발자 확인 대기
- 참고: "Ore per miner"는 그날 실제로 광석을 캔 사람만 셈(굴착기 운전원 1명 — 트럭 운전원은 캐지 않음). 병목 기록(최근 60분)은 저장하지 않음(불러온 뒤 게임 1시간 안에 다시 채워짐). 저장 기능이 아직 실제 파일과 연결되지 않아(다른 시스템과 같음) 저장·불러오기는 자동 테스트로만 확인
- 커밋: STEP 088 커밋(`git log --grep "STEP 088"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 089 핵심 경영 게임성 검증

## STEP 088 — 경영 통계 및 생산 병목 (COMPLETED)
- 날짜: 2026-12-13
개발자 확인 "확인완료": 제가 adb로 찍은 실기기(Galaxy A52s) 통계 창 화면(Day 2 자정 직후 어제 Costs $305·Net profit -$305·Investment $7,550·빨간 "Hauling", 쇄석기를 끈 뒤 오늘 hauled·crushed·processed 10.00 t·Gold made 76.50 g·빨간 "3. Crushing — Crusher is off", 금 판매 후 Revenue $4,590·Net profit $4,590)을 보고 확인.
테스트: EditMode 544/544 / PlayMode 전체 182/182 / 들여쓰기 수정 후 EditMode 544/544·StatsSceneTests 2/2(구현 커밋 때 실행) / 실기기 확인: 통과(화면 캡처로 개발자 확인완료).
- Git: 완료 기록 커밋(`git log --grep "STEP 088"`), GitHub push
- 다음 작업: STEP 089 핵심 경영 게임성 검증

## STEP 089 — 핵심 경영 게임성 검증 (TEST_PENDING)
- 날짜: 2026-12-13
- 개발자 결정: 폰 플레이 + 기록 / 문제 목록을 드리고 고른 것만 이번에 고침 / 폰 측정 도구만 사용 / 빠른 자동 테스트 + 비교표. 문제 목록 중 **1번(트럭 기사 내림)만** 이번에 고침, 나머지는 KNOWN_ISSUES(KI-027~029)
- 1차 검증:
  - 통합 자동 테스트(CoreLoopSceneTests): 채용 → 굴착기 채굴 → 트럭 자동 운반 → 쇄석 → 금 가공 → 판매 → 자정 급여·운영비가 손대지 않고 이어짐. 10 t 처리 → 금 76.50 g, 광석 총량 보존, 통계 = 실제 재고·지갑, 같은 자정 두 번 청구 없음 — 통과
  - 조합 비교(BalanceReportTests, [Explicit], 게임 하루·10배속):

    | 조합 | 투자 | 채굴 | 금(판매가) | 하루 비용 | 하루 순이익 | 본전 |
    |---|---|---|---|---|---|---|
    | A 손 광부 2명 | $850 | 15.53 t | 0(트럭 없음) | $260 | −$260 | — |
    | B 굴착기만 | $4,100 | 18.46 t | 0(트럭 없음) | $158 | −$158 | — |
    | C 굴착기+트럭 | $7,350 | 23.39 t | 153 g($9,180) | $342 | $8,838 | 0.8일 |
    | D C+광부 2명 | $8,150 | 42.43 t | 306 g($18,360) | $639 | $17,721 | 0.5일 |
    | E 굴착기 2+트럭 2 | $14,950 | 52.99 t | 294 g($17,639) | $691 | $16,948 | 0.9일 |
  - 실기기 성능(Galaxy A52s, 3배속 18분): 평균 30.1 FPS·최저 30.0, 50 ms 넘는 프레임 0/약 4,572, 배터리 24.3~24.4 °C, 메모리(PSS) 약 298~304 MB 일정
  - 실기기 20분 무개입 플레이: 1~2일차 하루 10 t 처리·금 76.50 g → 2일차 오후 굴착기 연료 바닥("ran out of fuel", 운전원 하차) → 3~5일차 채굴 0, 비용만 하루 $299, 돈 $1,752 → $1,154
- 찾은 문제: (1) Auto haul을 켜기 전에 트럭 기사를 고르면 기사가 7초 만에 내려 트럭이 영원히 "기사 필요"(KI-026) (2) 굴착기가 현장에서 연료가 떨어지면 생산 정지(KI-027) (3) 광석 1~9 t 대기 중에도 "Hauling" 병목 표시(KI-028) (4) 밸런스가 너무 후함(KI-029) (5) 운반 로그에 "test drive" 문구
- 변경 내용(1·5번):
  - Workers/EquipmentWorkController: 주차장에 이미 서 있는 트럭은 "주차장으로 귀환"하지 않고 기사를 태운 채 기다림(전에는 제자리 귀환이 바로 끝나 기사가 내림)
  - Workers/TruckDrives: 로그 "stopped/finished/gave up its test drive" → "… its drive"
  - 테스트(새): CoreLoopSceneTests 2개(핵심 루프, 기사 먼저 배정 후 자동 운반), BalanceReportTests 6개(Explicit, 비교표 출력), MineSetup(장면 테스트 도우미)
  - KNOWN_ISSUES: KI-026 → KR-026 해결, KI-027(굴착기 연료 — 개발자 선호안: 20% 아래면 스스로 주차장 주유 후 복귀)·KI-028(병목 판정)·KI-029(밸런스) 추가
- 테스트 결과: 컴파일 오류 0 / EditMode 544/544 통과 / PlayMode 전체 184/184 통과(BalanceReportTests 6개는 Explicit로 건너뜀) / 실기기(step089_dev.apk): 트럭 구매 → Auto haul Off 상태로 기사 배정 → 약 40초(게임 1시간) 뒤에도 "Hazel Hayes · Driving" 유지 → Auto haul On → "Waiting for work", 기사 하차 로그 없음 — 통과
- 커밋: STEP 089 커밋(`git log --grep "STEP 089"`), GitHub push
- 다음 작업: 개발자의 재미 판단·확인완료 후 STEP 090
- 추가 수정(개발자 요청 "같이 고치고 확인완료 해줘" — 문제 2번 굴착기 연료, 방식은 개발자 선택 "자동으로 차고 다녀오기"):
  - Workers/EquipmentWorkController: 광맥에서 일하는(운전원이 탄) 굴착기가 연료 20% 이하(RefuelBelowPercent)면 "low on fuel and drives home to refuel" → 빈 주차 칸으로 가서 주차 → EquipmentService가 연료 탱크 건물에서 분당 4 L 자동 보충 → 가득 차거나 건물이 비면 "refuelled at home … and drives back to work" → 같은 광맥으로 복귀. 작업·운전원 유지. 연료 탱크 건물이 비었거나 빈 주차 칸이 없으면 예전처럼 계속 일함. 길이 막혀 못 가면 게임 60분 뒤 다시 시도. 가는 길에 Recall하면 그냥 주차, 연료 없음·고장이면 여행 취소
  - 테스트(새): RefuelTripSceneTests 1개(20%로 낮춤 → 귀환 → 가득 → 같은 광맥·같은 운전원으로 작업, 연료는 건물에서만 옴)
  - 문서: GAME_DESIGN(굴착기 자동 주유), KNOWN_ISSUES(KI-027 → KR-027), PROJECT_STRUCTURE(STEP 089 테스트)
  - 테스트 결과: 컴파일 오류 0 / RefuelTripSceneTests 1/1 / EditMode 544/544 / PlayMode 전체 185/185 통과(Explicit 6개 건너뜀) / 실기기(step089_dev.apk 다시 빌드, 굴착기 + 운전원을 광맥 B로, 3배속): Day 1 끝 무렵 "low on fuel and drives home to refuel" → 실제 약 11초(게임 약 66분) 뒤 "refuelled at home (240.0 L) and drives back to work" → Day 2 10:09 광맥 창 "Excavator Digging 0.83 t/h · Gus Quinn · Driving"(같은 운전원), 오류 0

## STEP 089 — 핵심 경영 게임성 검증 (COMPLETED)
- 날짜: 2026-12-13
개발자 확인 "같이 고치고 확인완료 해줘": 검증 결과(통합 테스트·조합 비교표·폰 성능·20분 플레이)와 트럭 기사 수정 실기기 화면을 보고, 굴착기 연료 문제까지 고친 뒤 완료하도록 결정. 연료 수정은 자동 테스트와 실기기 화면(광맥 복귀·같은 운전원)으로 확인 후 완료 처리.
테스트: EditMode 544/544 / PlayMode 전체 185/185 / 실기기: 트럭 기사 유지·굴착기 자동 주유 통과. 남은 문제: KI-028(병목 판정), KI-029(밸런스)
- Git: STEP 089 커밋 2개(`git log --grep "STEP 089"`), GitHub push
- 다음 작업: STEP 090 건물 설정 및 런타임 데이터

## STEP 090 — 건물 설정 및 런타임 데이터 (TEST_PENDING)
- 날짜: 2026-12-13
- 개발자 결정: 금 가공 시설 운영비 $15·경비 초소 $5 / 업그레이드는 칸만 만들고 값은 STEP 097 / 입구 1개(건물 앞 한 칸, 회전 따라 돎) / 자동 테스트 + 폰 로그
- 사전 분석: 건물 카드 4종(금 창고·광석 저장소·쇄석기·연료 탱크)만 있고 장면의 금 가공 시설·경비 초소는 카드가 없었음. 건물마다의 현재 상태(ID·위치·방향·단계)가 없었고, 시설 운영비($45)는 시작 저장소 카드로 계산. Construction 모듈은 빈 폴더, 저장 이름 "construction.buildings"는 예약만
- 변경 내용:
  - Data: BuildingDefinition에 입구 칸(EntranceCell — 한 면 바로 바깥만 허용)·업그레이드 단계 목록(BuildingUpgradeLevel: 비용·용량 증가 %·속도 증가 %, 비어 있거나 최대 단계 수만큼) 추가. 새 카드 Building_GoldPlantBasic(4×3, $4,000, 운영비 $15)·Building_GuardPostBasic(2×2, $1,200, $5). 6종 모두 입구 = 남쪽 면 가운데
  - Construction(새 코드): BuildingState(ID·카드·칸·방향·단계·저장소, 회전 크기·입구 칸 계산), BuildingFootprint(회전·각도·세계 좌표 ↔ 칸), BuildingRegistry(ISaveable "construction.buildings" — 추가·거절 7가지·제거·조회·저장·새 게임 복원), PlacedBuilding(장면 건물에 카드 연결), ConstructionSystem(InitOrder 4000 — 장면 건물 6동을 이름 순으로 등록·ID 발급(선택 대상에도)·같은 카드의 저장소 연결, 시설 운영비를 목록 카드로)
  - Economy: BuildingCostSource.Buildings(건설 시스템이 목록 카드를 꽂음) → 하루 시설 운영비 $45 → $65
  - 장면: GameBootstrap/Construction(ConstructionSystem, 카드 6종), Buildings 6동에 PlacedBuilding
  - 테스트(새): BuildingTests 6개(EditMode), ConstructionSceneTests 3개(PlayMode). 기존 OperatingCostsSceneTests($45 → $65, 알림 "-$115 (equipment $30, buildings $65, power $20)")·CoreLoopSceneTests(비용 하한 $135) 수정, MineSetup.ResetGame에 건물 목록 초기화 추가
  - 문서: GAME_DESIGN(건물 설정과 현재 상태), PROJECT_STRUCTURE(Construction 클래스·카드·GameBootstrap 자식·테스트), DEVELOPMENT_RULES 33번(건물 상태는 BuildingRegistry로만, 카드는 실행 중 안 바꿈)
- 작업 중 고친 것: (1) 테스트용 금 창고 카드에 저장 용량이 0이라 목록이 (올바르게) 거절 → 테스트 카드에 용량을 줌 (2) 장면을 다시 불러오면 GameBootstrap(건설 시스템)은 남고 새 건물 물체는 ID가 없었음 → PlacedBuilding이 Start에서 같은 카드·칸·방향의 목록 건물에 다시 연결(ConstructionSystem.Bind) (3) 새 게임 재고는 저장소를 새 ID로 다시 만들어 건물의 저장소 연결이 끊김 → 새 게임 복원·다시 연결 때 같은 카드의 저장소로 다시 찾음(RefreshStorages)
- 테스트 결과: 컴파일 오류 0 / EditMode 550/550 통과 / PlayMode 전체 188/188 통과(Explicit 비교표 6개 건너뜀) / 에디터 플레이: "[Construction] 6 buildings registered (… ) building costs $65 a day", 오류 0 / 실기기(Galaxy A52s, step090_dev.apk): 시작 로그 같은 내용, 첫 자정 "[Economy] Day 1 costs: paid $65 (equipment $0, buildings $65, power $0)"·화면 알림 "Daily costs: -$65 (equipment $0, buildings $65, power $0)"·돈 $10,000 → $9,935, 쇄석기를 누르면 "Selected Building … (Building#1)"과 쇄석기 창 정상 — 통과. 빌드 경고 973개는 이미 설치된 Unity AI Inference 패키지 셰이더 경고(이번 변경과 무관)
- 커밋: STEP 090 커밋(`git log --grep "STEP 090"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 091 숨겨진 건설 그리드

## STEP 090 — 건물 설정 및 런타임 데이터 (COMPLETED)
- 날짜: 2026-12-13
개발자 확인 "확인완료": 실기기 화면(첫 자정 "Daily costs: -$65 (equipment $0, buildings $65, power $0)", 돈 $10,000 → $9,935)과 시작 로그("6 buildings registered … building costs $65 a day")·테스트 결과를 보고 확인.
테스트: EditMode 550/550 / PlayMode 전체 188/188(Explicit 6개 건너뜀) / 실기기 확인: 통과.
- Git: 완료 기록 커밋(`git log --grep "STEP 090"`), GitHub push
- 다음 작업: STEP 091 숨겨진 건설 그리드

## STEP 091 — 숨겨진 건설 그리드 (TEST_PENDING)
- 날짜: 2026-12-13
- 개발자 결정: 광산 전체 30×30칸 / 이미 있는 것 전부 종류와 함께 표시 / 개발용 격자 보기 + 폰 사진으로 확인
- 사전 분석: 건물 칸 계산(BuildingFootprint, 칸 2 m·세계 0,0 기준)은 STEP 090에 있었지만 격자의 경계와 "어느 칸을 무엇이 차지하는지" 기록이 없었음. 광맥·작업 자리·적재/하역 자리·주차장·트럭 도로·테스트 공간은 장면 물체로만 존재
- 변경 내용:
  - Construction(새 코드): BuildGrid(30×30칸, 칸 -15~14 — 좌표 변환·안/밖·회전 점유 칸·점유 표시(먼저 표시한 주인 유지)·막는 칸 찾기·돌린 사각형 아래 칸·종류별 개수), CellUse(빈칸·건물·광맥·작업 자리·도로·주차장·적재/하역·테스트 공간·밖), CellOccupant(종류 + 주인 ID)
  - ConstructionSystem: 시작 때 격자를 만들고 순서대로 표시(건물 → 광맥 바위 → 광맥 작업 자리 → 적재·하역 → 주차장 → 도로 폭 4 m → 테스트 공간), 장면을 다시 불러오면 다시 계산. 로그 "Build grid 30x30 cells … Free 637, Building 45, Vein 36, VeinWork 29, Road 34, Parking 63, TransportSpot 27, TestSpace 29". Logistics/TransportSpot에 MarkSize 공개
  - UI(새): GridOverlay + HUD 아래 "Grid" 버튼(Stats 옆, 개발용 빌드와 에디터에서만) — 누르면 땅 위에 칸을 반투명 색으로(건물 빨강·광맥 갈색·작업 자리 주황·도로 회색·주차장 파랑·적재/하역 초록·테스트 공간 보라), 다시 누르면 숨김. 재질 M_Debug_GridOverlay
  - 테스트(새): BuildGridTests 5개(EditMode), BuildGridSceneTests 3개(PlayMode)
  - 문서: GAME_DESIGN(숨겨진 건설 격자), PROJECT_STRUCTURE(BuildGrid 등·GridOverlay·테스트)
- 작업 중 고친 것: (1) 광맥 물체의 ID는 Start에서야 정해져 격자의 광맥 칸 주인이 비어 있었음 → 광맥 사이트 키로 직접 찾음 (2) 장면을 다시 불러오면 남아 있는 건설 시스템이 옛 장면을 기준으로 함 → 장면이 불리면 격자 다시 계산(테스트 공간도 새 물체로) (3) 격자 보기의 누름 판정 충돌체를 그 프레임 끝이 아니라 바로 제거
- 참고: 주차장 일부가 테스트 공간과 겹침 — 먼저 표시한 주차장이 칸을 가짐. 개발용 Grid 버튼은 다른 창이 열릴 때 숨김 목록에 넣지 않음(창을 닫을 때 버튼을 다시 켜서 정식 빌드에도 보이게 되므로)
- 테스트 결과: 컴파일 오류 0 / EditMode 555/555 통과 / PlayMode 전체 191/191 통과(Explicit 비교표 6개 건너뜀) / 실기기(Galaxy A52s, step091_dev.apk): 시작 로그 격자 개수 에디터와 같음, Grid 누르면 칸이 색으로 보이고 다시 누르면 사라짐, 오류 0 — 통과. 빌드 경고 979개는 이미 설치된 Unity AI Inference 패키지 셰이더 경고(무관)
- 커밋: STEP 091 커밋(`git log --grep "STEP 091"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 092 건설 미리보기

## STEP 091 — 숨겨진 건설 그리드 (COMPLETED)
- 날짜: 2026-12-13
개발자 확인 "확인완료": 실기기 화면(Grid 켬 — 칸이 종류별 색으로 표시, Grid 끔 — 사라짐)과 시작 로그("Build grid 30x30 cells … Free 637, Building 45, …")·테스트 결과를 보고 확인.
테스트: EditMode 555/555 / PlayMode 전체 191/191(Explicit 6개 건너뜀) / 실기기 확인: 통과.
- Git: 완료 기록 커밋(`git log --grep "STEP 091"`), GitHub push
- 다음 작업: STEP 092 건설 미리보기

## STEP 092 — 건설 미리보기 (TEST_PENDING)
- 날짜: 2026-12-13
- 개발자 결정: 건물 끌기 + 빈 곳은 지도 / Build 버튼 + 카드 목록 / 격자 칸만으로 판단 + 격자 자동 표시 / 회전 · 취소 · 짓기(잠김). 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 손가락 입력은 지도 끌기·확대·회전·누르기 4가지뿐이라 건물을 잡아 끌 방법이 없었음. 건물 고르는 메뉴 없음. STEP 091 격자로 칸이 비었는지 알 수 있음
- 변경 내용:
  - Input: 새 명령 Drag — 잡을 수 있는 곳(CanGrab / GameInput.SetGrabTest)에서 시작한 한 손가락 끌기는 Pan 대신 Drag(카메라는 무시). 끝날 때 버튼 위인 짧은 누르기는 지도 누르기가 아님("Tap on UI ignored"). GestureStartTime(손가락이 닿은 시각)
  - Construction: BuildPreview(카드·칸·방향, 칸 맞춤 이동·90° 회전(중심 유지)·입구 칸, 모든 칸이 광산 안 빈칸이면 설치 가능 + 무엇이 막는지), ConstructionSystem.CardList(메뉴 순서)
  - UI: 아래 Build 버튼(Grid 버튼은 그 오른쪽으로) → BuildPanel(카드 6장: 이름·건설비·크기·운영비·Place) → BuildPreviewController(반투명 상자·입구 흰 표시·초록/빨강·상태 글·격자 자동 표시·Rotate·Cancel·"Build (STEP 094)" 잠김, 상자 끌기·빈 땅 누르기로 이동, 미리보기 중 선택 쉼·아래 버튼 숨김). HiddenWhileOpen(숨긴 버튼만 원래대로). SelectionController.IsPaused. 재질 M_BuildPreview. Hire·Crew·Shop·Stats 창도 Build 버튼 숨김
  - 테스트(새): BuildPreviewTests 3개(EditMode), GestureRecognizerTests 4개 추가(Drag·두 손가락·끝이 버튼인 짧은 누르기·누른 시각), BuildPreviewSceneTests 2개(PlayMode)
  - 문서: GAME_DESIGN(건설 미리보기), PROJECT_STRUCTURE(새 클래스·입력 변경·테스트)
- 폰에서 찾아 고친 것: (1) 아주 짧은 누르기는 버튼과 지도 둘 다에 전달됨(버튼이 한 프레임 먼저 받음) → 끝나는 곳이 버튼이면 지도 누르기로 치지 않음 (2) "Place"를 누른 그 손가락이 창이 닫힌 뒤 지도 누르기로 보여 상자가 누른 자리(광산 밖)로 옮겨짐 → 미리보기가 열린 뒤 0.15초 안에 닿은 손가락은 무시
- 테스트 결과: 컴파일 오류 0 / EditMode 562/562 통과 / PlayMode 전체 193/193 통과(Explicit 비교표 6개 건너뜀) / 실기기(Galaxy A52s, step092_dev.apk): Build → 카드 6장 화면, Place → 화면 가운데 광석 저장소 위에 빨간 상자 "a building is in the way", 빈 땅 누르기 → 초록 "can be placed here", Rotate → 3×4로 돌고 입구 표시 이동, 상자 끌기 → 지도는 그대로 상자만 이동(벽 밖이면 빨강 "outside the mine"), 다른 곳 끌기 → 지도 이동, Cancel → 상자·격자 사라지고 버튼 복귀, 돈 $10,000 그대로, 오류 0 — 통과
- 커밋: STEP 092 커밋(`git log --grep "STEP 092"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 093 건설 가능 여부 검증

## STEP 092 — 건설 미리보기 (COMPLETED)
- 날짜: 2026-12-13
개발자 확인 "확인완료": 실기기 화면 5장(카드 목록, 건물 위 빨강, 빈 땅 초록·회전, 벽 밖으로 끌기 빨강, 취소 후 원래 화면)과 테스트 결과를 보고 확인.
테스트: EditMode 562/562 / PlayMode 전체 193/193(Explicit 6개 건너뜀) / 실기기 확인: 통과.
- Git: 완료 기록 커밋(`git log --grep "STEP 092"`), GitHub push
- 다음 작업: STEP 093 건설 가능 여부 검증

## STEP 093 — 건설 가능 여부 검증 (TEST_PENDING)
- 날짜: 2026-12-13
- 개발자 결정: 입구에서 도로까지 빈 땅으로 이어져야 함 / 미리보기에서 빨강 + 이유(돈은 부족액까지) / 건물끼리 붙여도 됨, 입구 앞만 비움. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: STEP 092 미리보기는 "칸이 비었는지"만 봤음. 입구가 막히거나 도로와 끊기거나 다른 건물의 길을 막아도, 돈이 모자라도 초록이었음. 짓기(STEP 094)가 쓸 공통 검사가 없었음
- 변경 내용:
  - Construction: 설치 검사를 한 곳으로 — ConstructionSystem.CheckPlacement(카드, 칸, 방향) → PlacementRules.Check. 순서: 광산 밖 → 칸이 차 있음 → 입구 앞 막힘 → 입구에서 도로까지 길 없음 → 다른 건물이 원래 있던 길을 잃음 → 돈 부족(부족액). 첫 번째로 어긴 이유 하나를 PlacementCheck로 돌려줌(아무것도 바꾸지 않음). RoadAccess.ReachesRoad(상하좌우로 빈칸·도로·주차장·적재 자리·작업 자리·테스트 공간을 지나 도로 칸에 닿는지). PlacementResult 이유 목록
  - BuildPreview: 검사기(Checker)를 받아 움직이거나 돌릴 때마다 Check 갱신. 미리보기는 돈이 바뀌면 다시 검사
  - UI: 상태 글에 이유 — "can be placed here" / "outside the mine" / "a building is in the way" 등 / "the entrance is blocked" / "no way to the road" / "blocks the way to <건물>" / "not enough money ($X more)"
  - 테스트(새): PlacementRulesTests 6개(EditMode), PlacementSceneTests 2개(PlayMode)
  - 문서: GAME_DESIGN(설치 조건), PROJECT_STRUCTURE(새 클래스·테스트), DEVELOPMENT_RULES 33(새 건물 설치는 이 검사로만, 짓기는 돈을 빼기 직전 다시 검사)
- 장면 확인: 시작 건물 6동 모두 입구에서 도로로 이어짐. 남서쪽 빈 땅은 6종 모두 설치 가능
- 테스트 결과: 컴파일 오류 0 / EditMode 568/568 통과 / PlayMode 전체 195/195 통과(Explicit 비교표 6개 건너뜀) / 실기기(Galaxy A52s, step093_dev.apk): 빈 땅 초록 "can be placed here", 금 창고 입구 앞 빨강 "blocks the way to Basic Gold Vault", 광석 저장소 위 "a building is in the way", 벽 밖 "outside the mine", 상점에서 굴착기·트럭을 사 $3,000이 된 뒤 같은 빈 땅에서 빨강 "not enough money ($1,000 more)", 취소 후 돈 그대로, 오류 0 — 통과. "the entrance is blocked"는 폰에서 위치를 맞추지 못해 PlayMode 테스트(금 창고 위 초소)로만 확인
- 참고: 상점 창이 열려 있을 때 개발용 Grid 버튼이 창 아래로 비쳐 보임(개발 빌드 전용, 기능 영향 없음) — 다음 건설 단계에서 숨김 목록에 넣을지 검토
- 커밋: STEP 093 커밋(`git log --grep "STEP 093"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 094 건설 거래 및 시설 등록

## STEP 093 — 건설 가능 여부 검증 (COMPLETED)
- 날짜: 2026-12-13
개발자 확인 "확인완료": 실기기 화면 3장(빈 땅 초록, 금 창고 입구 앞 "blocks the way to Basic Gold Vault", 돈 $3,000에서 "not enough money ($1,000 more)")과 테스트 결과를 보고 확인.
테스트: EditMode 568/568 / PlayMode 전체 195/195(Explicit 6개 건너뜀) / 실기기 확인: 통과.
- Git: 완료 기록 커밋(`git log --grep "STEP 093"`), GitHub push
- 다음 작업: STEP 094 건설 거래 및 시설 등록

## STEP 094 — 건설 거래 및 시설 등록 (TEST_PENDING)
- 날짜: 2026-12-13
- 개발자 결정: 존재·등록까지(실제 일·저장 공간·트럭 연결은 STEP 095~097) / 즉시 완성 / 같은 종류 건물 모양 복사 / 지으면 미리보기 닫고 알림. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 설치 검사(STEP 093)·중앙 지갑(TrySpend, 거래 번호)·건물 목록(TryAdd/TryRemove)·격자는 있었으나 실제로 짓는 과정과 실패 시 되돌리기, 중복 방지가 없었음. 재고 시스템은 게임 시작 때만 저장 공간을 만듦
- 변경 내용:
  - Construction: BuildingConstruction(하나뿐인 짓기: 검사 다시 → 건설비 한 번 지불 "build.building" → 새 Building ID로 목록 등록 → 건물 모양 생성 → 칸 Building 표시 → BuildingBuiltEvent 한 번. 등록·생성 실패는 목록 제거 + 같은 금액 환불 "build.building.refund", 처리 중 다시 누르면 Busy), BuildResult, BuildingBuiltEvent, ConstructionSystem.TryBuild·SpawnBuilding(장면의 같은 카드 건물을 꺼진 상태로 복사, 작동 부품 GoldPlantView·CrusherView 등은 떼고 몸체·충돌체·선택만 남김). 저장 공간 없는 새 건물은 RefreshStorages가 건드리지 않음
  - UI: 미리보기 Build 버튼 잠금 해제 → "Build $4,000"(초록일 때만 누를 수 있음), 성공하면 닫힘, 거절되면 이유 다시 표시. BuildNotice "Built Basic Gold Plant (-$4,000)" 4초(HUD/SafeArea/BuildNotice)
  - 장면: 건물 6동(본체와 Body)의 Static 표시 해제 — 폰에서 새 건물의 몸체가 안 보였음(빌드 때 정적 물체는 한 덩어리 메시로 합쳐져서 복사본에 자기 메시가 없음). 건물은 STEP 096에서 움직이므로 정적이면 안 됨. 구운 조명·가림 데이터 없음 확인
  - 테스트(새): BuildingConstructionTests 6개(EditMode), BuildSceneTests 2개(PlayMode, 건물이 정적 합치기에 들어가지 않는지 포함). BuildPreviewSceneTests는 버튼 글자 기대값 갱신
  - 문서: GAME_DESIGN(건설), PROJECT_STRUCTURE(새 클래스·테스트), DEVELOPMENT_RULES 33(짓기는 TryBuild로만), KNOWN_ISSUES KI-030(새 건물은 아직 일하지 않음, 장면 다시 불러오면 모양이 다시 안 생김 → STEP 095~097·109)
- 테스트 결과: 컴파일 오류 0 / EditMode 574/574 통과 / PlayMode 건설 관련 묶음 9/9·BuildSceneTests 2/2 통과 / PlayMode 전체 197/197 통과(Explicit 비교표 6개 건너뜀) / 실기기(Galaxy A52s, step094b_dev.apk): 빈 땅 초록 "Build $4,000" → 누르면 $10,000 → $6,000, 새 금 처리장(파란 몸체+드럼) 생김, "Built Basic Gold Plant (-$4,000)" 알림, 아래 버튼 복귀, 같은 자리 다시 미리보기 → 빨강 "a building is in the way"·Build 잠김·눌러도 돈 그대로, 로그 "Placed GoldProcessing_Building#7 (left off: GoldPlantView)", "Built Basic Gold Plant (Building#7) … for $4000 (Transaction#1); 7 buildings", 오류 0 — 통과
- 참고: 이번 빌드 경고 973개는 패키지(com.unity.ai.inference) 셰이더 캐시를 다시 만들며 나온 것으로 게임 코드와 무관
- 커밋: STEP 094 커밋(`git log --grep "STEP 094"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 095 도로 및 동적 이동 경로

## STEP 094 — 건설 거래 및 시설 등록 (COMPLETED)
- 날짜: 2026-12-14
개발자 확인 "확인완료": 실기기 화면 3장(초록 "Build $4,000", 지은 뒤 $10,000 → $6,000·새 금 처리장·"Built Basic Gold Plant (-$4,000)" 알림, 같은 자리 다시 빨강·버튼 잠김·돈 그대로)과 테스트 결과를 보고 확인.
테스트: EditMode 574/574 / PlayMode 전체 197/197(Explicit 6개 건너뜀) / 실기기 확인: 통과.
- Git: 완료 기록 커밋(`git log --grep "STEP 094"`), GitHub push
- 다음 작업: STEP 095 도로 및 동적 이동 경로

## STEP 095 — 도로 및 동적 이동 경로 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 자동 길찾기(입구 앞 접근 지점에서 트럭 도로까지 빈 땅) / 지을 때마다 걸을 수 있는 지도 전체 다시 계산 / 사람·차가 서 있으면 못 짓고, 지나가던 길은 새로 찾음 / 095는 갈 수 있게까지(실제 운송·처리 연결은 STEP 097, ROADMAP 계획 변경 기록). 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 걸을 수 있는 지도는 시작 때 한 번만 계산되어 STEP 094의 새 건물을 광부가 뚫고 지나갈 수 있었음. 광부 프리팹은 지도 계산에 포함되어 다시 계산하면 서 있는 자리에 구멍이 생길 상태였음(장비는 이미 제외). Construction은 AI를 참조할 수 없음(층 규칙)
- 변경 내용:
  - Core: WalkableAreaChangedEvent(걷는 땅이 바뀜)
  - AI: NavMap이 이 알림을 받아 같은 지도 데이터에 전체를 다시 계산(UpdateNavMesh, 몇 프레임, 진행 중 요청은 끝난 뒤 한 번 더) → MapUpdated. CharacterMover는 이동 중이면 같은 목적지로 새 길을 찾고 없으면 Blocked로 포기
  - Construction: 설치 규칙 "사람·차 없음"(빈칸 다음 순서, 건물 칸 위 광부·장비 충돌체 검사 → Occupied "someone is in the way"), 접근 지점 AccessPointOf(입구 앞 칸 가운데), 지을 때마다 FindCutOff(RoadAccess.CutOff)로 모든 건물 도로 연결 확인("All N buildings reach the road." 또는 경고 + BuildingAccessLostEvent), 짓고 나면 WalkableAreaChangedEvent
  - UI: 미리보기 0.25초마다 다시 검사(사람이 지나가면 색이 바뀜), 이유 글 "someone is in the way"
  - 프리팹: Miner에 NavMeshModifier(지도 계산에서 제외) 추가
  - 테스트(새): AccessRulesTests 2개(EditMode), AccessSceneTests 3개(PlayMode)
  - 문서: GAME_DESIGN(길과 접근), PROJECT_STRUCTURE, DEVELOPMENT_RULES 33(걷는 땅을 바꾸면 알림, 움직이는 프리팹은 지도 계산 제외), KNOWN_ISSUES KI-030 갱신, ROADMAP 계획 변경 기록
- 테스트 결과: 컴파일 오류 0 / EditMode 576/576 통과 / PlayMode 관련 묶음(접근·건설·이동·설치) 13/13 통과 / PlayMode 전체 200/206 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 실기기(Galaxy A52s, step095_dev.apk): 광부를 고용해 광맥에 배정, 걷는 중 일시정지 → 광부 위 미리보기 빨강 "someone is in the way" → 광부가 가던 길목에 금 처리장 짓기($9,900 → $5,900) → 재개하자 광부가 새 건물을 돌아 광맥 도착. 로그 "Updating the walkable map: built Basic Gold Plant Building#7", "All 7 buildings reach the road.", "Walkable map updated in 60 ms", 이동 실패·오류 0 — 통과
- 커밋: STEP 095 커밋(`git log --grep "STEP 095"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 096 건물 이동 및 철거

## STEP 095 — 도로 및 동적 이동 경로 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 개발자가 실기기 스크린샷(광부 위 빨강 "someone is in the way", 길목에 금 처리장 건설 $9,900 → $5,900, 광부가 새 건물을 돌아 광맥 도착)을 보고 "확인완료" → 완료 처리, ROADMAP·기록 갱신
- 테스트 결과: 앞 항목과 같음(EditMode 576/576, PlayMode 200/206 통과·6 건너뜀·실패 0, 실기기 통과)
- 커밋: 193612e(구현), 이 기록 커밋
- 다음 작업: STEP 096 건물 이동 및 철거 사전 분석·질문

## STEP 096 — 건물 이동 및 철거 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 새로 지은 건물만 옮기기·허물기(처음부터 있던 건물은 잠김, STEP 097에서 다시 판단) / 철거는 지은 값의 50% 환급 / 이동은 무료 / 건물을 누르면 작은 창. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 건물 목록에 TryRemove만 있고 이동·환급·칸 비우기는 없었음. 새 건물(STEP 094)은 저장소·일꾼이 없어 저장 자원·작업 중인 광부·차량 처리는 "안에 물건이 있으면 못 허묾" 검사로 대비만 함. 건물을 눌렀을 때 뜨는 창은 금 처리장·금고·쇄석기·연료 탱크에만 있었음
- 변경 내용:
  - Construction: BuildingChanges(이동·철거의 유일한 곳 — 이동: 자기 칸을 비운 채 설치 규칙 검사(돈 규칙 없음) → 옛 칸 비우기 → 목록 → 새 칸 → 모양 옮기기 → 알림, 모양 실패 시 원래대로 / 철거: 물건 있으면 거절 → 목록에서 빼기 → 칸 비우기 → 새 거래 번호로 50% 환급, 거절되면 원래대로 → 모양 끄고 지움 → 알림, 바쁨 표시로 중복 요청 거절), BuildingChangeResult, BuildingMovedEvent, BuildingDemolishedEvent, BuildingRegistry.TryMove/IsStarting(새 게임 목록으로 시작 건물 판단), BuildGrid.Unmark, ConstructionSystem.Changes/CanMove/CanDemolish/CheckMove/TryMove/TryDemolish(이동·철거 뒤에도 걷는 땅 다시 계산·도로 연결 확인)
  - UI: BuildingInfoPanel(새 건물 창: 이름·가능 여부·운영비·Move·"Demolish +$2,000", 한 번 더 확인 "Demolish …? +$2,000 back" Demolish/Keep), BuildPreviewController.BeginMove/ConfirmMove(같은 미리보기로 이동, "Move here"), BuildNotice에 "Moved …"·"Demolished … (+$2,000)", BuildFormat 글자
  - 장면 TestMine: HUD/SafeArea/BuildingPanel(금 처리장 창 복사), HUD에 BuildingInfoPanel(자기 창 목록: 금 처리장·금고·쇄석기·연료 탱크)
  - 테스트(새): BuildingChangesTests 10개(EditMode), BuildingChangeSceneTests 3개(PlayMode)
  - 문서: GAME_DESIGN(이동·철거), PROJECT_STRUCTURE, DEVELOPMENT_RULES 33(이동·철거는 TryMove·TryDemolish만, 자기 창 목록), KNOWN_ISSUES KI-030 갱신
- 휴대폰에서 찾은 문제와 해결: 첫 빌드(step096_dev.apk)에서 연료 탱크를 누르면 연료 창과 새 건물 창이 겹침 → 연료 탱크를 자기 창 목록에 넣고 테스트에 4개 자기 창 확인 추가 → step096b_dev.apk에서 연료 창만 뜨는 것 확인
- 테스트 결과: 컴파일 오류 0 / EditMode 586/586 통과 / PlayMode 전체 203/209 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 실기기(Galaxy A52s): 금 처리장 짓기 $10,000 → $6,000 → 눌러서 창(가능·"Demolish +$2,000") → Move → 서쪽 빈 땅 초록 "Move here" → 옮김($6,000 그대로, "Moved Basic Gold Plant") → Demolish → "Demolish Basic Gold Plant? +$2,000 back" → 허묾($8,000, "Demolished Basic Gold Plant (+$2,000)", 모양 사라짐) → 광석 저장소는 버튼 잠긴 창 "starting buildings can't be moved", 연료 탱크는 자기 창만. 로그 "Moved … from (-13, -13) to (-15, 4)", "Demolished … paid back $2000", 걷는 땅 다시 계산 27~28 ms, 오류 0 — 통과
- 커밋: STEP 096 커밋(`git log --grep "STEP 096"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 097 시설 업그레이드 및 건설 통합 테스트

## STEP 096 — 건물 이동 및 철거 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 개발자가 실기기 스크린샷(건물 창, "Move here" 초록, 무료 이동, 허물기 재확인, $2,000 환급, 시작 건물 잠김)을 보고 "확인완료" → 완료 처리, ROADMAP·기록 갱신
- 테스트 결과: 앞 항목과 같음(EditMode 586/586, PlayMode 203/209 통과·6 건너뜀·실패 0, 실기기 통과)
- 커밋: 285d4e1(구현), 이 기록 커밋
- 다음 작업: STEP 097 시설 업그레이드 및 건설 통합 테스트 사전 분석·질문

## STEP 097 — 시설 업그레이드 및 건설 통합 테스트 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 업그레이드로 확장하고 새 건물이 일하게 하는 것은 뒤로(STEP 109 이후) / 건물 3단계, 비용은 지은 값×단계 / 장비 업그레이드도 넣음(3단계) / 업그레이드는 즉시 완료. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 건물 카드에 업그레이드 단계 칸(용량·속도 보너스)과 건물 상태의 단계 값은 있었지만, 값을 내고 단계를 올려 실제 용량·속도·운영비에 반영하는 곳이 없었음. 장비는 단계 값만 있고 효과 없음. 새로 지은 건물은 아직 저장소·일이 없어 업그레이드 대상은 처음부터 있던 건물(금 처리장·금고·쇄석기·연료 탱크·광석 저장소)
- 변경 내용:
  - Data: BuildingUpgradeLevel에 운영비 보너스(%), BuildingDefinition.UpgradeAt/OperatingCostAt/StorageCapacityAt/SpeedBonusAt. 카드 5개(쇄석기·연료 탱크·금 처리장·금고·광석 저장소)를 3단계로: 비용 = 지은 값×단계, 저장 공간 +50%/단계, 쇄석기·금 처리장 속도 +25%/단계, 운영비 +25%/단계(경비 초소는 업그레이드 없음)
  - Economy: Inventory.TrySetCapacity(저장 공간 바꾸기 — 지금 든 양보다 작게는 거절), BuildingCostSource.DailyCost(단계별 운영비 합)
  - Processing: CrusherWork·GoldPlantWork에 SpeedBonus(분당 처리량 = 기본×(100+보너스)/100, 매번 물어봄)
  - Construction: BuildingUpgrades(업그레이드의 유일한 곳 — 검사 → 새 거래 번호로 결제 → 단계 올림 → 용량 반영 → 알림, 실패하면 단계·용량을 되돌리고 환불, 바쁨 표시로 중복 요청 거절), BuildingUpgradeResult, BuildingUpgradedEvent, BuildingRegistry.TrySetLevel, ConstructionSystem.CanUpgrade/TryUpgrade/ApplyAllLevels(장면을 다시 불러도 단계 효과 유지)
  - Vehicles: EquipmentUpgrades(장비 3단계, 값 = 산 값의 50%×다음 단계, 단계마다 굴착 속도·트럭 적재량 +20%), EquipmentUpgradeResult, EquipmentUpgradedEvent. Workers: 장비 작업량에 단계 보너스
  - UI: 금 처리장·금고·쇄석기·연료 탱크·새 건물·장비 창에 "Upgrades 1 / 3 (+50% space, +25% speed)" 줄과 "Upgrade $2,000" 버튼(최고 단계 "Max level", 새 건물 "Not working yet"), BuildNotice에 "Upgraded … to level N (-$…)", 창 높이는 내용에 맞게 자동
  - 테스트(새): BuildingUpgradesTests 7개(EditMode), UpgradeSceneTests 6개(PlayMode — 금고 창 업그레이드, 쇄석기·금 처리장 속도, 새 건물 잠김, 트럭 적재량, 짓기·옮기기·허물기 8번 반복해도 목록·칸·운영비·모양·도로 연결 그대로)
  - 문서: GAME_DESIGN(업그레이드), PROJECT_STRUCTURE, DEVELOPMENT_RULES 33(업그레이드는 TryUpgrade만), KNOWN_ISSUES KI-030 갱신, ROADMAP 계획 변경 기록(새 건물 일하기·그 업그레이드·시작 건물 이동·철거는 STEP 109 이후)
- 휴대폰에서 찾은 문제와 해결: 첫 빌드(step097_dev.apk)에서 쇄석기 창이 "1 / 3 (+50% space)"만 보여 속도 보너스가 안 보임 → 두 보너스를 함께 쓰도록 바꾸고 글자 테스트 추가 → step097b_dev.apk에서 쇄석기 창 "1 / 3 (+50% space, +25% speed)"가 잘리지 않고 보임($10,000 → $7,000)
- 테스트 결과: 컴파일 오류 0 / EditMode 593/593 통과 / PlayMode 전체 209/215 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 실기기(Galaxy A52s, step097_dev.apk): 금고 창 "Upgrades 0 / 3"·"Upgrade $1,000" → 누름 → $10,000 → $9,000, 용량 5,000 g → 7,500 g, "1 / 3 (+50% space)", "Upgrade $2,000", 알림 "Upgraded Basic Gold Vault to level 1 (-$1,000)" → 쇄석기 업그레이드 $9,000 → $6,000, 호퍼 30 t, 알림 — 통과. 트럭 업그레이드는 PlayMode 테스트로만 확인
- 커밋: STEP 097 커밋(`git log --grep "STEP 097"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 098 전투 데이터 및 진영

## STEP 097 — 시설 업그레이드 및 건설 통합 테스트 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 개발자가 실기기 스크린샷(금고 업그레이드 $10,000 → $9,000·용량 5,000 g → 7,500 g·"1 / 3 (+50% space)"·알림, 쇄석기 "1 / 3 (+50% space, +25% speed)")을 보고 "확인완료" → 완료 처리, ROADMAP·기록 갱신
- 테스트 결과: 앞 항목과 같음(EditMode 593/593, PlayMode 209/215 통과·6 건너뜀·실패 0, 실기기 통과)
- 커밋: d55b3b9(구현), 이 기록 커밋
- 다음 작업: STEP 098 전투 데이터 및 진영 사전 분석·질문

## STEP 098 — 전투 데이터 및 진영 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 경비원이 더 강함(도둑은 더 빠름) / 체력 0이면 쓰러졌다 회복(경비원은 게임 시간 1시간 뒤 체력 50%, 도둑은 붙잡혀 사라짐, 피·죽음 표현 없음) / 둘 다 근접만. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: Combat 모듈은 폴더와 코드 설정(asmdef)만 있고 코드가 없었음. ID 종류 Guard·Thief는 이미 예약돼 있음. 이번 단계는 데이터만(때리고 맞는 계산은 STEP 099, 경비원 고용은 STEP 100)
- 변경 내용:
  - Data: CombatFaction(없음·아군·적군), CombatantDefinition(진영·체력·공격력·공격 거리·공격 주기·이동 속도·쓰러진 뒤 회복 시간과 체력 %, 값 검사). 카드 Data/Configs/Combat/Combatant_Guard(아군, 100·10·1.5 m·1초·2.5 m/s, 60분 뒤 50%), Combatant_Thief(적군, 60·6·1.5 m·1.2초·3.0 m/s, 회복 없음)
  - Combat: CombatState(대기·이동·공격·후퇴·쓰러짐), CombatSides(적 판별, 진영별 ID 종류), CombatUnit(ID·카드·현재 체력 0~최대·상태, 체력 0이면 쓰러짐이고 다른 상태로 못 바꿈), CombatRoster(캐릭터를 만드는 유일한 곳, 같은 ID·틀린 ID 종류·잘못된 카드 거절, 진영별 목록·빼기·새 게임 초기화), CombatSystem(Domains + 30, 시작 때 경비원·도둑 카드 검사)
  - 장면 TestMine: GameBootstrap 아래 Combat(전투 시스템, 카드 2장 연결)
  - 테스트(새): CombatDataTests 9개(EditMode), CombatSystemTests 2개(PlayMode)
  - 문서: GAME_DESIGN(전투 데이터), PROJECT_STRUCTURE
- 테스트 결과: 컴파일 오류 0 / EditMode 602/602 통과 / PlayMode 전체 211/217 통과(새 CombatSystemTests 2개 포함, 6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 화면 변화가 없어 휴대폰 빌드는 하지 않음(미실행)
- 커밋: STEP 098 커밋(`git log --grep "STEP 098"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 099 공격·피해·제압 처리

## STEP 098 — 전투 데이터 및 진영 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 개발자가 결과 보고(경비원·도둑 카드 값, 전투 캐릭터 구조, 테스트 결과)를 보고 "확인완료" → 완료 처리, ROADMAP·기록 갱신
- 테스트 결과: 앞 항목과 같음(EditMode 602/602, PlayMode 211/217 통과·6 건너뜀·실패 0, 휴대폰 빌드 미실행 — 화면 변화 없음)
- 커밋: 32a11d9(구현), 이 기록 커밋
- 다음 작업: STEP 099 공격·피해·제압 처리 사전 분석·질문

## STEP 099 — 공격·피해·제압 처리 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 항상 명중, 피해 고정 / 공격 거리에 들어오면 바로 첫 공격 / 경비원 회복까지 이번 단계에(도둑은 붙잡힘 표시만, 맵에서 없애기·금 회수는 STEP 102·105). 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: STEP 098의 전투 캐릭터(체력·상태)와 명단만 있고 공격 판정이 없었음. 게임 속도를 따르는 시간은 GameTimeSystem.SimulationDeltaTime, 회복 시간은 게임 1분 알림(GameMinutePassedEvent)으로 셈
- 변경 내용:
  - Combat: CombatResolver(전투 판정의 유일한 곳 — 전투 시계·거리·주기·진영·쓰러짐 검사, 공격 번호로 같은 공격 두 번 방지, 고정 피해, 체력 0이면 쓰러짐 알림 한 번, 게임 1분마다 회복 시간이 지난 경비원을 체력 50·대기로), AttackResult, CombatUnitDownEvent, CombatUnitRecoveredEvent, CombatUnit에 IsCaught·다음 공격 시각·마지막 공격 번호·쓰러진 시각, CombatSystem.Resolver(매 프레임 게임 속도 시간으로 전투 시계 진행, 게임 분 알림 연결)·ResetToNewGame
  - 반올림 여유: 1.2초 같은 값이 컴퓨터에서 정확히 표현되지 않아 주기 검사에 0.00001초, 거리 검사에 0.001 m 여유
  - 테스트(새): CombatResolverTests 10개(EditMode), CombatSystemTests에 1개 추가(PlayMode — 일시정지 중 전투 시계 멈춤, 게임 분 알림으로 경비원 회복)
  - 문서: GAME_DESIGN(공격 계산), PROJECT_STRUCTURE
- 테스트 결과: 컴파일 오류 0 / EditMode 612/612 통과 / PlayMode 전체 212/218 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 화면 변화가 없어 휴대폰 빌드는 하지 않음(미실행)
- 커밋: STEP 099 커밋(`git log --grep "STEP 099"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 100 경비원 채용 및 배치

## STEP 099 — 공격·피해·제압 처리 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 개발자가 결과 보고(공격 거리·주기·고정 피해·쓰러짐·중복 방지·경비원 회복, 1대1 경비원 승·체력 70, 테스트 결과)를 보고 "확인완료" → 완료 처리, ROADMAP·기록 갱신
- 테스트 결과: 앞 항목과 같음(EditMode 612/612, PlayMode 212/218 통과·6 건너뜀·실패 0, 휴대폰 빌드 미실행 — 화면 변화 없음)
- 커밋: 96a6d99(구현), 이 기록 커밋
- 다음 작업: STEP 100 경비원 채용 및 배치 사전 분석·질문

## STEP 100 — 경비원 채용 및 배치 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 경비 초소 창에서 고용·해고 / 고용비 $500·하루 급여 $120·최대 4명(테스트 수치, STEP 106에서 조정) / 경비 구역은 초소 반지름 15 m 동그라미. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 광부 고용(채용비·8명)·자정 급여(Unpaid)·무료 해고가 있고, 경비 초소 건물은 맵에 있지만 하는 일이 없었음. 경비원 전투 데이터는 STEP 098~099. 돈을 다루는 고용은 Economy를 쓸 수 있는 Workers 모듈에 두고, Workers가 Combat을 참조하도록 함(PROJECT_STRUCTURE 4.2에 이미 "Combat은 Workers가 사용" — 표·asmdef·구조 테스트 갱신)
- 변경 내용:
  - Workers: GuardHiring(경비원 고용·해고의 유일한 곳 — 자리·돈 검사 → "hire.guard" $500 한 번 → 전투 명단에 Guard#n → 이름·급여·첫 빈자리 → 알림, 실패하면 환불, 알림 안에서 또 고용 거절, 해고는 무료·전투 캐릭터도 뺌), GuardPayroll(광부와 같은 규칙, "wage.guard"·"wage.guard.backpay"), GuardRecord, GuardRules, GuardResult, GuardHiredEvent, GuardFiredEvent, GuardSystem(DependentDomains + 10 — 광부 급여 다음 자정에 지급), GuardSpawner(초소 앞 줄에 경비원 모습, 경비 구역 동그라미), GuardView
  - 프리팹·재질: Prefabs/Workers/Guard(광부와 같은 크기, 남색 몸 M_Temp_Guard + 짙은 남색 모자 M_Temp_GuardCap), 구역 선 M_Temp_GuardZone(파랑)
  - UI: GuardPostPanel(경비 초소 창 — Guards 1 / 4, Zone 15 m around the post, Wage $120 / day each, "Hire guard $500"(잠기면 "All 4 places taken"/"Need $500"), 경비원 줄 4개(이름·100/100 · Idle 또는 Unpaid·Fire), "Fire …?" Fire/Keep, 열려 있는 동안 구역 표시), GuardRowView, GuardFormat, BuildNotice에 "Hired guard … (-$500)"·"Fired guard …", BuildingInfoPanel 자기 창 목록에 경비 초소 추가
  - 장면 TestMine: GameBootstrap/Guards(GuardSystem), GuardSpawner(GuardPlaces 초소 북쪽 3.5 m, GuardZone 선), HUD/SafeArea/GuardPostPanel(건물 창 복사·변경), HUD에 GuardPostPanel
  - 테스트(새): GuardEmploymentTests 9개(EditMode), GuardPostSceneTests 3개(PlayMode), BuildingChangeSceneTests 수정(잠긴 건물 창 2 → 1개, 경비 초소는 자기 창)
  - 문서: GAME_DESIGN(경비원 채용), PROJECT_STRUCTURE(Workers 참조에 Combat, 경비원 줄), KNOWN_ISSUES KI-031(경비원은 아직 저장 안 됨 → STEP 107~109)
- 휴대폰에서 찾은 문제와 해결: 첫 빌드(step100_dev.apk)에서 ① Fire 버튼이 줄보다 높아 Hire 버튼을 덮음 → 버튼 높이 52·줄 높이 64로 고정 ② 경비원이 카메라에서 보면 빨간 초소 뒤(북쪽)에 서서 거의 안 보임 → 경비원 줄을 초소 서쪽 5.5 m 빈 땅으로 옮김(장면 테스트 거리 기준 7 → 9 m) → step100b_dev.apk에서 둘 다 확인
- 테스트 결과: 컴파일 오류 0 / EditMode 621/621 통과 / PlayMode 전체 215/221 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 실기기(Galaxy A52s, step100b_dev.apk): 경비 초소를 누르면 "Guard Post" 창(Guards 0 / 4, Zone 15 m around the post, Wage $120 / day each, "Hire guard $500")과 땅에 파란 경비 구역 동그라미 → 두 번 고용 $10,000 → $9,000, 줄 2개(이름·100/100 · Idle·Fire), 알림 "Hired guard … (-$500)", 남색 경비원 둘이 초소 서쪽에 섬 → Fire → "Fire Flora Fisher?" Fire/Keep → Fire → $9,000 그대로, Guards 1 / 4, "Fired guard Flora Fisher", 경비원 하나 사라짐. 로그 "Hired guard … as Guard#1 for $500", "Fired guard … Guard#2", 오류 0 — 통과
- 커밋: STEP 100 커밋(`git log --grep "STEP 100"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 101 경비원 자동 행동 AI

## STEP 100 — 경비원 채용 및 배치 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 개발자가 실기기 스크린샷(경비 초소 창과 파란 경비 구역, 경비원 2명 고용 $10,000 → $9,000·초소 서쪽 남색 경비원, 해고 확인, 해고 후 1명)을 보고 "확인완료" → 완료 처리, ROADMAP·기록 갱신
- 테스트 결과: 앞 항목과 같음(EditMode 621/621, PlayMode 215/221 통과·6 건너뜀·실패 0, 실기기 통과)
- 커밋: 0464202(구현), 이 기록 커밋
- 다음 작업: STEP 101 경비원 자동 행동 AI 사전 분석·질문

## STEP 101 — 경비원 자동 행동 AI (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 순찰은 구역 안 아무 곳으로 걸어감 / 10 m 안 발견, 구역+5 m(초소에서 20 m)까지 추적 / 체력 30% 이하면 초소로 후퇴 / 개발용 '연습 도둑' 버튼. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 경비원은 고용되면 초소 옆 줄에 서 있기만 했음(STEP 100). 전투 캐릭터에 위치가 없어 Combat에 위치 목록을 추가(Workers·Raid 둘 다 Combat만 참조하므로 서로 몰라도 됨). 회복도 체력 변경이라 CombatResolver에 둠. 걷기는 기존 CharacterMover 사용
- 변경 내용:
  - Combat: CombatPositions(전투 ID → 몸 위치, 평면 거리), CombatResolver.TryHeal(쓰러지지 않은 캐릭터만 상한까지), CombatUnit.LastHitBy/LastHitTime(마지막 피격), LyingBody(몸 눕히기·세우기), CombatSystem.Positions
  - Workers: GuardTactics(판단만 하는 순수 클래스 — 쓰러짐 눕기, 미지급 정지, 30 이하 자기 자리로 후퇴·휴식, 후퇴 시작 뒤 맞으면 반격, 10 m 발견·구역 안은 가장 가까운 경비원, 1.5 m 공격, 20 m 넘으면 포기·복귀, 순찰 5~10분 대기, 길 실패 처리), GuardMode, GuardBehaviour(수치), GuardOrder·GuardOrderKind·GuardSense·ThreatSense, GuardBehaviourController(장면 — 명령을 CharacterMover·CombatResolver로, 게임 1분마다 휴식 중 체력 +1), GuardSystem.Tactics와 행동 수치 4개(Inspector), GuardView 위치 등록·눕기
  - Raid(첫 코드): PracticeThief(제자리 반격, 잡히면 눕고 3초 뒤 사라짐·전투 캐릭터도 뺌), PracticeThiefSpawner(구역 가장자리, 경비원 자리에서 걸어갈 수 있는 첫 방향, 최대 3명)
  - 프리팹·재질: Prefabs/Raid/PracticeThief(짙은 회색 몸 M_Temp_Thief, 빨간 두건 M_Temp_ThiefBandana)
  - UI: 경비원 줄에 하는 일(Patrolling·Chasing·Fighting·Retreating·Recovering·Down·Unpaid·Returning), 창 머리에 개발용 빌드 전용 "Dev" 버튼
  - 장면 TestMine: GuardSpawner에 GuardBehaviourController, PracticeThieves(PracticeThiefSpawner), GuardPostPanel/Header/DevThiefButton
  - 테스트(새): GuardTacticsTests 14개(EditMode), GuardBehaviourSceneTests 5개(PlayMode, 3배속), GuardEmploymentTests·GuardPostSceneTests 줄 글자 "· Idle" → "· Patrolling"
  - 문서: GAME_DESIGN(경비원 행동), PROJECT_STRUCTURE(행동·위치·연습 도둑·테스트 줄, Workers·Raid 역할)
- 작업 중 찾은 문제와 해결: 경비 초소가 맵 남동쪽 모서리(벽 x=30, z=−30)에 있어 15 m 구역 일부가 벽 밖 → 연습 도둑이 벽 너머에 생겨 경비원이 "길 없음"을 반복 → 도둑 자리와 순찰 지점을 경비원 자리에서 걸어갈 수 있는 곳만 고르도록 함(NavMap.HasFullPath, 순찰 지점은 최대 12번 다시 고름). 휴대폰에서 "cannot walk" 경고 0
- 테스트 결과: 컴파일 오류 0 / EditMode 635/635 통과 / PlayMode 전체 220/226 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 실기기(Galaxy A52s, step101_dev.apk): 경비원 고용 → "100/100 · Patrolling"으로 구역 안을 걸어 다님 → Dev → 연습 도둑이 구역 북쪽 끝(24, −10)에 생김 → 경비원이 쫓아가 "82/100 · Fighting" → 도둑 쓰러져 사라짐, "70/100 · Patrolling" → Dev 두 번(도둑 2명) → "22/100 · Retreating"으로 초소 옆 자리로 돌아감 → "Recovering" 체력 22 → 42 → 55(게임 1분에 1) → 70이 되면 남은 도둑에게 다시 가서 싸우고 다시 30 이하로 후퇴(설계대로). 오류 0 — 통과
- 커밋: STEP 101 커밋(`git log --grep "STEP 101"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 102 도둑 침입 AI

## STEP 101 — 경비원 자동 행동 AI (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 개발자가 실기기 스크린샷(고용 후 순찰, 연습 도둑과 전투 82/100 · Fighting, 제압 후 70/100 순찰, 도둑 2명에 22/100 · Retreating, 초소 옆 Recovering 회복)을 보고 "확인완료" → 완료 처리, ROADMAP·기록 갱신
- 테스트 결과: 앞 항목과 같음(EditMode 635/635, PlayMode 220/226 통과·6 건너뜀·실패 0, 실기기 통과)
- 커밋: 679efef(구현), 이 기록 커밋
- 다음 작업: STEP 102 도둑 침입 AI 사전 분석·질문

## STEP 102 — 도둑 침입 AI (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 벽 안쪽 가장자리 아무 곳에서 등장 / Dev 버튼을 진짜 도둑으로 교체(연습 도둑 삭제) / 창고에서 게임 10분 머문 뒤 가장 가까운 가장자리로 도망 / 맞으면 반격, 체력 30% 이하면 도망 / (추가 질문) 다친 도둑은 2.0 m/s로 느려짐 — 도둑(3.0)이 경비원(2.5)보다 빨라 혼자서는 늘 놓치는 문제 때문. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 금 창고는 1곳((12, −18), 경비 구역 안). 금은 가공 공장에서 창고로 바로 들어가 창고의 맵 위치를 Raid가 알 방법이 없어 창고 건물에 도둑 목표 표시(RaidTarget)를 둠. 맵은 ±30 m 벽으로 막혀 있어 가장자리는 ±28.5 m
- 변경 내용:
  - Raid: ThiefTactics(판단만 하는 순수 클래스 — 접근·훔치기 10분·도주·반격 후 계속·18 이하 다친 도주(반격 안 함)·제압·창고 없어짐/길 실패 → 다른 창고/도주, 도주 길 실패 → 다음 가장자리·4방향 실패 → 그 자리에서 떠남), ThiefMode, ThiefBehaviour, ThiefOrder·ThiefOrderKind·ThiefSense·GuardSighting·VaultSighting, ThiefEscapedEvent, RaidTarget(금 창고의 훔치는 자리), ThiefView(몸·위치 등록·카드 속도 3.0·다치면 2.0·눕기, 몸이 없어지면 전투 캐릭터도 뺌), ThiefSpawner(가장자리 무작위·창고까지 걸어갈 수 있는 곳·최대 3명), ThiefController(명령 실행·반격·잡힌 도둑 3초 뒤 제거·도주 성공 알림)
  - 삭제: STEP 101 연습 도둑(PracticeThief, PracticeThiefSpawner, Prefabs/Raid/PracticeThief)
  - 프리팹: Prefabs/Raid/Thief(경비원 프리팹 바탕 — NavMeshAgent·CharacterMover, 짙은 회색 몸·빨간 두건)
  - 장면 TestMine: Thieves(ThiefSpawner·ThiefController), Buildings/GoldVault에 RaidTarget과 ThiefEntrance(12, 0, −15, 창고 북쪽), 경비 초소 창 Dev 버튼이 진짜 도둑을 보냄
  - 테스트(새): ThiefTacticsTests 11개(EditMode), ThiefRaidSceneTests 4개(PlayMode), GuardBehaviourSceneTests의 도둑 테스트를 진짜 도둑으로 바꾸고 Dev 버튼 테스트 추가
  - 문서: GAME_DESIGN(도둑 침입), PROJECT_STRUCTURE(도둑 침입·테스트 줄), KNOWN_ISSUES KI-032(경비 구역 안 가장자리 등장)
- 테스트 결과: 컴파일 오류 0 / EditMode 646/646 통과 / PlayMode 전체 225/231 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 실기기(Galaxy A52s, step102_dev.apk): ① 경비원 없이 Dev → 도둑이 서쪽 가장자리(−28.5, 7.9)로 들어와 금 창고 앞까지 걸어가 머문 뒤 남쪽 가장자리(11.0, −27.5)로 도망쳐 사라짐(약 25초) ② 경비원 2명 고용 후 Dev → 도둑이 경비 구역 안 남쪽 벽 앞(12.3, −28.5)에 나타나 경비원 둘이 바로 공격("Chasing"·"Fighting") → 다쳐서 1 m 뒤 가장자리로 바로 빠져나감(KI-032) ③ 다시 Dev → 동쪽 가장자리(28.5, 8.6)로 들어와 창고 앞에서 경비원과 싸움("88/100 · Fighting") → 잡혀 누웠다가 사라짐, 경비원 "70/100 · Returning". 로그 "came in"·"got away"·"Caught thief … taken away", 오류 0 — 통과
- 커밋: STEP 102 커밋(`git log --grep "STEP 102"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 103 자동 전투 및 전략 명령

## STEP 102 — 도둑 침입 AI (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 없음(완료 기록만) — 개발자가 실기기 스크린샷(도둑 등장·창고 도착·경비원 공격·창고 앞 싸움·제압 후 경비원 복귀)을 보고 "확인완료"
- 테스트 결과: TEST_PENDING 기록과 같음(EditMode 646/646, PlayMode 225/231 통과·6 건너뜀·실패 0, 실기기 통과)
- 남은 문제: KI-032(경비 구역 안 가장자리 등장) — STEP 106에서 결정
- 다음 작업: STEP 103 자동 전투 및 전략 명령 사전 분석·질문

## STEP 103 — 자동 전투 및 전략 명령 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 명령은 모든 경비원 한꺼번에 / 버튼은 경비 초소 창 안 / 명령 중이라도 체력 30 이하면 자동 후퇴 / 집중 공격은 창고에 가장 가까운 도둑 자동. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 자동 교전(경비원 순찰·추적·전투·후퇴, 도둑 침입)은 STEP 101·102에서 이미 동작. 이번은 플레이어 명령과 그 우선순위·취소. Workers는 Raid를 볼 수 없어 창고 위치·노릴 도둑은 UI가 찾아 넘겨줌
- 변경 내용:
  - Workers: GuardCommand·GuardCommandKind(Auto·MoveTo·DefendVault·Focus·Retreat), GuardMode에 Guarding·Withdrawn 추가(끝에 덧붙임), GuardTactics.SetCommand — 자리 지키기(경비원마다 1.2 m 옆 자리, 자리 10 m 안 도둑 추적·15 m 넘으면 놓아줌), Focus(어디서든 추적, 도둑이 사라지면 Auto), Retreat(초소 자리로, 맞으면 반격만), 명령 중 길 실패는 2초 대기 후 다시. 쓰러짐·미지급·체력 30 후퇴·휴식이 명령보다 먼저, 다 쉬면 명령으로 복귀
  - UI: 경비 초소 창에 명령 버튼 두 줄(Auto·Move·Retreat / Defend vault·Focus, 지금 명령은 노랑), 이유 글자(No thief to focus on 등), 경비원 줄 글자 "Holding spot"·"Vault guard"·"Withdrawn", GuardMovePicker(Move: 창 닫힘 → "Tap the ground for the guards"·Cancel 띠 → 누른 땅, 걸어갈 수 없으면 "Can't go there - tap another spot")
  - 장면 TestMine: HUD/GuardPostPanel/OrdersRow1·OrdersRow2·OrdersHint, HUD/GuardMoveBanner, HUD에 GuardMovePicker
  - 테스트(새): GuardCommandTests 10개(EditMode), GuardCommandSceneTests 4개(PlayMode, 끝나면 게임 시각을 처음으로 되돌림 — 3배속으로 오래 돌아 뒤 테스트의 "Day 1" 확인이 깨졌던 것 수정)
  - 문서: GAME_DESIGN(전략 명령), PROJECT_STRUCTURE(전략 명령·테스트 줄)
- 문제와 해결: 폰에서 경비원 줄 "Defending vault"가 길어 이름과 겹침 → "Vault guard"로 줄임(다시 빌드해 확인)
- 테스트 결과: 컴파일 오류 0 / EditMode 656/656 통과 / PlayMode 전체 229/235 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0 — 글자 수정 뒤 관련 23개 다시 통과) / 실기기(Galaxy A52s, step103_dev2.apk): 경비원 2명 고용 → Move 누르면 창이 닫히고 안내 띠, 땅을 누르니 둘이 그곳으로 가서 "Holding spot" / Dev 도둑 + Focus → 둘 다 "Chasing" → 도둑 제압 → 저절로 Auto / Defend vault → 둘이 창고 앞 "Vault guard", Dev 도둑이 들어와 창고 앞에서 잡힘 / Retreat → 초소로 돌아가 "Withdrawn". 오류 0 — 통과
- 커밋: STEP 103 커밋(`git log --grep "STEP 103"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 104 금 탈취 거래

## STEP 103 — 자동 전투 및 전략 명령 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 없음(완료 기록만) — 개발자가 실기기 스크린샷(Move 땅 고르기·자리 지킴, Focus 추적, 창고 방어, Retreat 복귀)을 보고 "확인완료"
- 테스트 결과: TEST_PENDING 기록과 같음(EditMode 656/656, PlayMode 229/235 통과·6 건너뜀·실패 0, 실기기 통과)
- 다음 작업: STEP 104 금 탈취 거래 사전 분석·질문

## STEP 104 — 금 탈취 거래 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 도둑당 최대 50 g / 10분을 다 채운 순간 한 번에 / 빈 창고면 바로 빈손으로 도망 / 금 자루 + 알림. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 금은 Inventory의 금 창고(단위 mg)에만 있고, 바꾸는 길은 거래 번호를 붙인 TryAdd/TryRemove뿐(중복 거래 거절). 도둑은 STEP 102에서 10분 머문 뒤 빈손으로 도주. 금 총량 = 창고 + 도둑이 든 금이 되도록 Raid 쪽 장부를 둠(STEP 105가 돌려놓기·손실 확정)
- 변경 내용:
  - Raid: StolenGoldLedger(유일한 탈취 창구 — 최대 50 g, 적으면 있는 만큼, TryRemove 거래 한 번, 도둑별 기록, 한 도둑 한 번, 빈 창고 0), StolenGold, GoldStolenEvent, ThiefOrderKind.Steal, VaultSighting.HasGold, ThiefTactics(10분이 되면 Steal 한 번 → 다음 프레임 도주, 도착 때 금이 없으면 즉시 도주, StealOrdered), ThiefController(Ledger·Steal 실행·Thefts·인스펙터 최대 50 g), ThiefView(금 자루 SetCarryingGold)
  - 프리팹 Thief: 등에 노란 GoldSack(M_Temp_GoldVault, 처음엔 꺼짐)
  - UI: RaidFormat("Thief stole 50.00 g!"), BuildNotice가 GoldStolenEvent를 빨간 글자로
  - 테스트(새): GoldTheftTests 7개(EditMode), GoldTheftSceneTests 3개(PlayMode). 고친 것: ThiefTacticsTests 2개(10분 때 Steal 다음 도주), ThiefRaidSceneTests(창고에 금을 넣고 시작), GuardBehaviourSceneTests·GuardCommandSceneTests(창고에 금을 넣고 시작 — 빈 창고면 도둑이 바로 떠나 경비원이 잡을 시간이 없어 3개 실패했던 것)
  - 문서: GAME_DESIGN(금 탈취), PROJECT_STRUCTURE(금 탈취·테스트 줄)
- 테스트 결과: 컴파일 오류 0 / EditMode 663/663 통과 / PlayMode 전체 232/238 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0 — 첫 실행의 실패 3개는 위처럼 테스트 준비를 고친 뒤 통과) / 실기기(Galaxy A52s, step104_dev.apk): 새 게임(금 0 g)에서 Dev 도둑이 북쪽 가장자리로 들어와 창고에 도착하자 기다리지 않고 바로 남쪽으로 빈손 도주(약 20초), 오류 0 — 통과. 금이 있는 탈취는 새 게임에서 금을 모으기 오래 걸려 에디터 플레이에서 확인: 창고 120 g → 70 g, 장부 50 g, 두 번째 도둑도 훔침, 등에 금 자루(스크린샷) — 통과
- 커밋: STEP 104 커밋(`git log --grep "STEP 104"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 105 금 회수 및 도난 확정

## STEP 104 — 금 탈취 거래 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 없음(완료 기록만) — 개발자가 스크린샷(금 자루를 멘 도둑, 빈 창고 즉시 도주)과 보고를 보고 "확인완료"
- 테스트 결과: TEST_PENDING 기록과 같음(EditMode 663/663, PlayMode 232/238 통과·6 건너뜀·실패 0, 실기기 빈 창고 통과, 금이 있는 탈취는 에디터 플레이로 확인)
- 다음 작업: STEP 105 금 회수 및 도난 확정 사전 분석·질문

## STEP 105 — 금 회수 및 도난 확정 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 쓰러지는 순간 바로 회수 / 창고가 꽉 차면 들어가는 만큼만 넣고 나머지는 대기 / 회수는 초록 알림·도주 손실은 빨간 알림 / 도난 기록은 내부에만(화면은 STEP 106 전투 결과 UI). 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: STEP 104의 StolenGoldLedger가 도둑별로 들고 있는 금(양·거래 번호·창고)을 기록. 잡힌 도둑은 LieDown 명령, 도주 성공은 Leave 명령에서 처리되므로 거기서 장부를 정산. Inventory.TryAdd는 용량을 넘으면 거절하므로 들어가는 만큼만 넣는 처리가 필요
- 변경 내용:
  - Raid: StolenGoldLedger에 TryRecover(새 거래 번호로 창고에 되돌림 — 원래 창고 먼저, 남으면 다른 금 창고, 그래도 남으면 회수 대기)·TryLose(손실 확정, 재고 변화 없음)·RetryReturns(대기 금을 자리가 생기면 넣음)·History·TotalStolen/Recovered/Returning/Lost·IsBalanced(훔친 양 = 회수 + 대기 + 손실 + 들고 있는 양) 추가. 한 도둑의 금은 회수 또는 손실 한 번만, 처리된 도둑은 다시 못 훔침. 새 타입 TheftRecord·StolenGoldOutcome·GoldRecoveredEvent·GoldLostEvent. ThiefController가 쓰러지는 순간 회수하고 자루를 내림, 도주 성공 때 손실 확정, 매 프레임 대기 금 재입고
  - UI: RaidFormat("Recovered 50.00 g!" / "Thief escaped with 50.00 g!"), BuildNotice가 회수는 초록·손실은 빨간 글자로
  - 테스트(새): GoldRecoveryTests 9개(EditMode), GoldRecoverySceneTests 3개(PlayMode)
  - 문서: GAME_DESIGN(금 회수·도난 확정), PROJECT_STRUCTURE(금 회수·테스트 줄)
- 테스트 결과: 컴파일 오류 0 / EditMode 672/672 통과 / PlayMode 전체 235/241 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 에디터 플레이(TestMine, 창고에 금 120 g 넣고 Dev 도둑): 경비원 없이 도주 → 손실 50 g·창고 70 g, 금 자루를 멘 도둑을 쓰러뜨림 → 그 순간 "gave back 50.00 g"·창고 120 g 복구, 장부 기록 4건(손실 3·회수 1)·IsBalanced 참, 오류 0 — 통과 / 실기기: 미실행(새 게임은 금이 0 g이라 기기에서 금을 가진 도둑을 만들기 어려움 — STEP 104처럼 에디터 플레이로 대신 확인)
- 커밋: STEP 105 커밋(`git log --grep "STEP 105"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 106 랜덤 습격 및 방어 통합

## STEP 105 — 금 회수 및 도난 확정 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 없음(완료 기록만) — 개발자가 보고와 스크린샷(도둑을 쓰러뜨리자 창고 금 120 g 복구)을 보고 "확인완료"
- 테스트 결과: TEST_PENDING 기록과 같음(EditMode 672/672, PlayMode 235/241 통과·6 건너뜀·실패 0, 에디터 플레이 회수·손실 통과, 실기기 미실행 — 기기에서 금을 가진 도둑을 만들기 어려워 에디터로 대신 확인)
- 다음 작업: STEP 106 랜덤 습격 및 방어 통합 사전 분석·질문

## STEP 106 — 랜덤 습격 및 방어 통합 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 계획 수치(3일 차부터·하루 20%·도둑 2~3명) + 한쪽 가장자리에서 함께(경비 구역 밖) / 게임 1시간 전 경고 띠 / 강화는 금 창고 업그레이드로(+5분/단계)·피해는 창고 문(망가지면 다음 도둑 5분, 수리 $200) / 결과 창. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 도둑 등장·탈취·회수·손실(STEP 102~105)과 경비원 명령(103)은 있음. 빠진 것은 언제·몇 명·어디서 오는지, 경고, 종료와 결과, 창고 강화·피해. Raid는 Construction(업그레이드 단계)·Workers(경비 구역)를 볼 수 없어 UI에 연결 부품(RaidLink)을 둠
- 변경 내용:
  - Raid: RaidRules(테스트 수치)·RaidSchedule(자정 확률·첫 습격일·다음 날 휴식·06~22시 도착·방향·2~3명·Dev 즉시)·RaidPlan·RaidSide·RaidState·RaidSummary·RaidDirector(예정 → 경고·빨간 표시 → 2초 간격 등장 → 모두 사라지면 종료·결과)·RaidWarningEvent·RaidStartedEvent·RaidEndedEvent·VaultRepairResult. RaidTarget에 업그레이드 단계·문 망가짐·훔치는 시간·수리("raid.repair" 지갑 거래 한 번). VaultSighting.StealMinutes와 ThiefTactics가 창고별 훔치는 시간을 씀. ThiefController는 탈취 때 문을 망가뜨림. ThiefSpawner는 경비 구역(+2 m) 밖에서만 등장(KI-032 해결)·한쪽 등장(TrySpawnOnSide)
  - UI: RaidLink(업그레이드 단계·경비 구역 전달), RaidBanner(빨간 띠), RaidResultPanel("Raid over" 창), GoldVaultPanel 문 줄·Repair $200(문이 멀쩡하면 줄 전체 숨김), GuardPostPanel 개발용 "Raid" 버튼, RaidFormat 글자
  - 장면 TestMine: Thieves에 RaidDirector·RaidWarningMarker(빨간 막대), HUD에 RaidLink·RaidBanner·RaidResultPanel, SafeArea/RaidBanner·RaidResultPanel, GoldVaultPanel/DoorText·RepairRow, GuardPostPanel/Header/DevRaidButton
  - 테스트(새): RaidScheduleTests 10개(EditMode), RaidSceneTests 4개(PlayMode)
  - 문서: GAME_DESIGN(랜덤 습격·방어 통합), PROJECT_STRUCTURE(습격 통합·테스트 줄), KNOWN_ISSUES(KI-032 → KR-032 해결)
- 문제와 해결: 폰에서 금 창고 창의 문이 멀쩡할 때 숨긴 Repair 버튼 자리가 빈칸으로 남음 → 줄 전체를 숨기도록 고침. 결과 창 배경이 비쳐 보임 → 불투명도 0.86 → 0.97. 다시 빌드해 확인(step106_dev2.apk)
- 테스트 결과: 컴파일 오류 0 / EditMode 682/682 통과 / PlayMode 전체 239/245 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0 — 화면 수정 뒤 관련 8개 다시 통과) / 실기기(Galaxy A52s): 금 창고 Dev로 금 4,990 g → 경비 초소 창 "Raid" → 빨간 띠 "Raid incoming from the east!"·동쪽 가장자리 빨간 표시 → 도둑 3명이 동쪽(경비 구역 밖)에서 들어와 띠가 "Raid! Thieves from the east" → 첫 도둑 50 g 탈취·문 망가짐 → 셋 다 도주 → 결과 창 "Thieves: 3 (0 caught, 3 got away) / Stolen 150.00 g / Recovered 0.00 g / Lost 150.00 g" → 금 창고 창 빨간 "Door broken: thieves steal in 5 min"·Repair $200 → 누르니 $10,000 → $9,800·문 복구. 경비원 2명 + Defend vault 뒤 Raid → 결과 "Thieves: 2 (2 caught, 0 got away)"·도난 0 g. 오류 0 — 통과. 무작위 습격(3일 차부터 하루 20%)은 실기기에서 며칠을 기다려야 해서 에디터 테스트(확률·쉬는 날·도착 시각)로 확인
- 커밋: STEP 106 커밋(`git log --grep "STEP 106"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 107 전체 저장 데이터 통합

## STEP 106 — 랜덤 습격 및 방어 통합 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 없음(완료 기록만) — 개발자가 실기기 스크린샷(경고 띠·빨간 표시, 도둑 등장·탈취, 결과 창, 망가진 문·Repair, 경비원이 막은 습격)을 보고 "확인완료"
- 테스트 결과: TEST_PENDING 기록과 같음(EditMode 682/682, PlayMode 239/245 통과·6 건너뜀·실패 0, 실기기 통과·오류 0)
- 다음 작업: STEP 107 전체 저장 데이터 통합 사전 분석·질문

## STEP 107 — 전체 저장 데이터 통합 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 도둑은 저장 안 함, 들고 있던 금은 손실 / 경비원은 명단·체력·급여·명령 저장, 위치는 초소 자리에서 다시 시작 / 습격은 예정·경고까지 저장 / 개발용 Save·Load 버튼. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: 저장 구역(ISaveable) 17개는 이미 있었지만 한데 모으는 곳이 없었음. 경비원(KI-031)·습격·문·도난 기록은 저장 구역이 없었음. 불러온 뒤 광부·장비·경비원 모양은 개수가 같으면 다시 맞추지 않아 알림이 필요
- 변경 내용:
  - Core: SaveRegistry(GameBootstrap.Saves — 각 시스템이 만들 때 등록, 키 순), GameStateRestoredEvent. 기존 17개 구역을 각 시스템에서 등록
  - Workers: GuardSaveSection("workers.guards")·GuardsSaveData·GuardSaveData, GuardHiring.AddRestored, GuardPayroll.Restore, GuardSystem.SaveSection. Combat: CombatRoster.TryRestore(같은 id·체력·쓰러짐으로 다시 넣기)
  - Raid: RaidSaveSection("raid.state")·RaidSaveData·TheftSaveData, RaidDirector.Restore·SaveSection(Start에 등록·OnDestroy에 해제), RaidSchedule.RestoreLastRaidDay, RaidTarget.RestoreDoor, StolenGoldLedger.Restore, ThiefController.PrepareLedger
  - 광부·장비·경비원 스포너: GameStateRestoredEvent에 모두 지우고 다시 만듦
  - UI: DevSaveButtons(개발용 빌드에만 Save·Load, 메모리 저장, 전부 검사 후 복원, 상태 글자). 장면 TestMine: HUD에 DevSaveButtons, SafeArea/DevSaveButton·DevLoadButton·DevSaveStatus(아래 버튼 줄 Grid 오른쪽)
  - 테스트(새): SaveIntegrationTests 6개(EditMode), SaveIntegrationSceneTests 4개(PlayMode)
  - 문서: GAME_DESIGN(저장 통합), PROJECT_STRUCTURE(저장 통합 줄), KNOWN_ISSUES(KI-031 → KR-031 해결, KI-033 새로: 개발용 Load는 저장 뒤 짓기·옮기기·허문 건물 모양을 다시 만들지 않음 — STEP 109)
- 테스트 결과: 컴파일 오류 0 / EditMode 688/688 통과 / PlayMode 전체 243/249 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 실기기(Galaxy A52s, step107.apk): 경비원 2명 고용($9,000)·Defend vault → Raid(빨간 띠 "Raid incoming from the west!") → Save("Saved day 1 07:39", 19개 구역) → 경비원 1명 해고·3배속으로 습격이 와서 끝남(결과 창, 10:49) → Load("Loaded day 1 07:39") → 시간 07:39로 돌아감·경고 띠 다시·경비원 2명(Jesse Young·Daisy Carter, 100/100, Vault guard)·Defend vault 그대로. 오류 0 — 통과
- 커밋: STEP 107 커밋(`git log --grep "STEP 107"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 108 안전한 저장 및 자동 저장

## STEP 107 — 전체 저장 데이터 통합 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 없음(완료 기록만) — 개발자가 실기기 스크린샷(저장 07:39 → 경비원 해고·습격 종료 → 불러오기로 시간·경고·경비원 2명·명령 복구)을 보고 "확인완료"
- 테스트 결과: TEST_PENDING 기록과 같음(EditMode 688/688, PlayMode 243/249 통과·6 건너뜀·실패 0, 실기기 통과·오류 0)
- 다음 작업: STEP 108 안전한 저장 및 자동 저장 사전 분석·질문

## STEP 108 — 안전한 저장 및 자동 저장 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 실제 2분마다 + 앱을 내리거나 끌 때 자동 저장 / 백업은 직전 1개 / 저장 실패는 빨간 알림 + 게임 계속 / 개발용 Save·Load는 파일 사용. 저장 칸은 1개(MVP). 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: STEP 107로 게임 전체를 한 저장 글로 만들 수 있지만 파일로 쓰는 코드가 없었음(앱을 끄면 사라짐). 앱 시작 때 자동 불러오기·건물 모양 복원은 STEP 109
- 변경 내용:
  - Save: SaveFileStore(save.json·save.bak·save.tmp — 임시 파일 쓰기 → 다시 읽어 같은지·형식 검사 → 정상 저장은 백업으로(망가진 저장은 백업을 밀어내지 않음) → 교체, 읽기는 저장 파일 → 백업), ISaveFileIO·DiskSaveFileIO(디스크까지 Flush), SaveWriteResult, SaveReadSource, SaveSystem(GameBootstrap/Save, 2분마다·OnApplicationPause·OnApplicationQuit 저장, 겹친 저장 막음, TryLoadFile — 저장 파일이 안 되면 백업, 전부 검사 후 적용), GameSavedEvent, SaveFailedEvent
  - UI: BuildNotice가 저장 실패에 빨간 "Save failed — previous save kept". DevSaveButtons가 저장 파일 사용("Loaded … from backup"), Load 버튼은 저장 파일이나 백업이 있을 때만
  - 장면 TestMine: GameBootstrap 아래 Save(SaveSystem)
  - 테스트(새): SaveFileStoreTests 7개(EditMode), SaveSystemSceneTests 6개(PlayMode). SaveIntegrationSceneTests는 임시 폴더 사용으로 바꿈(테스트가 플레이어 저장을 건드리지 않음)
  - 문서: GAME_DESIGN(안전한 저장·자동 저장), PROJECT_STRUCTURE(저장 파일·저장 시스템·테스트 줄), KNOWN_ISSUES(KI-034 새로: STEP 109 전까지 앱을 켜면 새 게임이고 2분 뒤 자동 저장이 저장 파일을 바꿈)
- 테스트 결과: 컴파일 오류 0 / EditMode 695/695 통과 / PlayMode 전체 249/255 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 실기기(Galaxy A52s, step108.apk): 경비원 1명 고용($9,500) → Save("Saved day 1 06:56", save.json 생성) → 홈 버튼에 "Saved (pause)"·save.bak 생김 → 앱 완전히 종료 후 다시 켬($10,000 새 게임) → Load → $9,500·경비원 다시("Loaded day 1 07:24") → 2분 뒤 "Saved (auto)" → save.json을 "{ broken"으로 망가뜨리고 Load → "Loaded day 1 07:24 from backup"·$9,500. 오류 0 — 통과. 저장 실패 알림은 실기기에서 만들기 어려워 PlayMode 테스트(쓸 수 없는 폴더)로 확인
- 커밋: STEP 108 커밋(`git log --grep "STEP 108"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 109 불러오기 및 데이터 복원

## STEP 108 — 안전한 저장 및 자동 저장 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 없음(완료 기록만) — 개발자가 실기기 스크린샷(저장 → 앱 완전 종료·재실행 → Load로 $9,500·경비원 복구, 망가진 저장 파일 → 백업에서 복구)을 보고 "확인완료"
- 테스트 결과: TEST_PENDING 기록과 같음(EditMode 695/695, PlayMode 249/255 통과·6 건너뜀·실패 0, 실기기 통과·오류 0, 저장 실패 알림은 실기기 미실행 — PlayMode 테스트로 확인)
- 다음 작업: STEP 109 불러오기 및 데이터 복원 사전 분석·질문

## STEP 109 — 불러오기 및 데이터 복원 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 앱을 켜면 저장을 바로 이어하기 / 하던 일·짐은 그대로, 위치는 시작 자리 / 불러오기 실패는 새 게임 + 빨간 알림, 망가진 파일은 따로 보관 / 개발용 "New game" 버튼(두 번 눌러 확인). 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 사전 분석: STEP 108까지는 앱을 켜면 새 게임이었고(KI-034), 불러온 뒤 건물 모양이 다시 세워지지 않았으며(KI-033) 광부 일·트럭 운반 같은 진행 중 작업 목록이 불러온 명단과 맞지 않을 수 있었음
- 변경 내용:
  - Save: SaveSystem.LoadOnStart(첫 프레임에 저장 파일 → 백업 순으로 이어하기, 둘 다 망가지면 save.broken.json·save.broken.bak로 옮겨 두고 새 게임 + SaveLoadFailedEvent), StartNewGame(번호표(Ids)는 빼고 모든 구역을 처음 상태로 → GameStateRestoredEvent → 바로 저장), StartLoadResult, SaveLoadFailedEvent, SaveFileStore.TryKeepBrokenAside. 시작 불러오기 전에는 앱 내림·종료 저장을 하지 않음(빈 새 게임이 좋은 저장을 덮지 않게). 테스트 중(UnderTest)에는 시작 불러오기·자동 저장 끔, 임시 폴더 사용
  - Construction: ConstructionSystem.SyncObjects — 불러온 목록대로 건물 모양을 새로 만들거나 옮기거나 지우고, 레벨·길찾기 지도를 다시 맞춤
  - Workers: WorkerSystem.RebuildAfterLoad — 광부 일·활동·피로·성장·장비 일·운전자·트럭 운반·교통을 불러온 명단에 맞춰 다시 세움
  - UI: BuildNotice가 불러오기 실패에 빨간 "Save could not be loaded — new game started". DevSaveButtons에 New game(첫 탭 "Sure?", 4초 안에 다시 탭하면 새 게임). 장면 TestMine: SafeArea/DevNewGameButton(왼쪽 위)
  - 테스트(새): SaveRestoreSceneTests 7개(PlayMode — 건물 복원, 채굴·운반 이어짐, 앱 시작 이어하기(저장 파일·백업), 둘 다 망가짐, 새 게임 두 번 탭(그 뒤 건물 짓기 번호 겹침 없음), 확인 시간 지남), PlayModeSaveGuard(테스트가 플레이어 저장을 건드리지 않게), SaveFileStoreTests 1개 추가
  - 문서: GAME_DESIGN(불러오기·복원), PROJECT_STRUCTURE(STEP 109 줄), KNOWN_ISSUES(KI-033·KI-034 → KR-033·KR-034 해결, KI-030 문구 갱신)
- 테스트 결과: 컴파일 오류 0 / EditMode 696/696 통과 / PlayMode 전체 1차 253/261(UpgradeSceneTests 2개 실패 — 새 게임이 번호표까지 처음으로 돌려 새 건물 번호가 겹침(DuplicateId) → 번호표는 새 게임에서 빼도록 고치고 테스트에 "새 게임 뒤 짓기" 추가) → 2차 255/261 통과(6개는 수동 실행 전용 밸런스 보고서라 건너뜀, 실패 0) / 실기기(Galaxy A52s, step109.apk): 설치 후 켜자마자 STEP 108 앱의 저장으로 이어짐("[Save] Carried on from the save file", Day 5) → New game 첫 탭 "Sure?" → 두 번째 탭 $10,000·Day 1 → 연료 탱크 짓기($9,200)·경비원 1명 고용($8,700) → 홈 버튼 → 앱 완전 종료 → 다시 켜니 버튼 없이 $8,700·연료 탱크·경비원 Ruby Lowe(100/100, Patrolling, 초소 자리에서 시작) 그대로, "Building objects follow the loaded list: 1 changed". 오류 0 — 통과. 둘 다 망가진 저장 알림은 PlayMode 테스트로 확인(실기기 미실행)
- 커밋: STEP 109 커밋(`git log --grep "STEP 109"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 110 최초 MVP 전체 통합 테스트

## STEP 109 — 불러오기 및 데이터 복원 (COMPLETED)
- 날짜: 2026-12-15
- 변경 내용: 없음(완료 기록만) — 개발자가 실기기 스크린샷(New game 두 번 탭 → 새 게임, 연료 탱크·경비원 고용 → 앱 완전 종료·재실행 → 버튼 없이 그대로 이어짐)을 보고 "확인완료"
- 테스트 결과: TEST_PENDING 기록과 같음(EditMode 696/696, PlayMode 255/261 통과·6 건너뜀·실패 0, 실기기 통과·오류 0, 둘 다 망가진 저장 알림은 실기기 미실행 — PlayMode 테스트로 확인)
- 다음 작업: STEP 110 최초 MVP 전체 통합 테스트 사전 분석·질문

## STEP 110 — 최초 MVP 전체 통합 테스트 (TEST_PENDING)
- 날짜: 2026-12-15
- 개발자 결정: 장시간 플레이는 폰 30분 + 자동 시뮬(게임 속 7일) / 외부 플레이어 테스트는 개발자 본인이 설명 없이 / 문제는 진행이 막히거나 돈·금이 틀리는 것만 이번에 고치고 작은 불편은 KNOWN_ISSUES로 / 새 건물이 실제로 일하는 것(KI-030)은 MVP 이후. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 변경 내용:
  - 테스트(새): MvpJourneySceneTests(PlayMode, 전체 실행에 포함 — 새 게임부터 저장·복원까지 MVP 한 바퀴, 단계마다 광석·금 총량 확인), MvpLongRunTests(PlayMode, [Explicit] — 게임 속 7일 10배속, 매일 광석·금·도난 장부·청구·자금 흐름 확인), SaveRestoreSceneTests에 1개 추가(새 게임·불러오기 뒤 광맥 다시 연결)
  - 고친 것(막히는 문제, 실기기에서 발견): 새 게임(STEP 109) 뒤나 다른 번호의 저장을 불러오면 광맥을 눌러도 광맥 창이 열리지 않음(광부 배정·굴착기 보내기 불가) — 장면의 광맥 모양(OreVeinView)이 시작 때 한 번만 광맥 번호를 찾아 두었기 때문 → 새 게임·불러오기 때 다시 찾음(KR-035)
  - 문서: TEST_PLAN 8절(MVP 통합 테스트·외부 플레이어 체크리스트), KNOWN_ISSUES(KR-035 해결, KI-035 연료 소진 알림 없음·다시 보내기 3번 조작, KI-036 연료 100 L씩만 구매, KI-037 개발용 Load 버튼이 광맥 창 Assign을 조금 가림, KI-030 해결 시점을 MVP 이후로), GAME_DESIGN(MVP 범위 결정), PROJECT_STRUCTURE(새 테스트·OreVeinView)
- 테스트 결과:
  - 컴파일 오류 0 / EditMode 696/696 통과 / PlayMode 전체 257/264 통과(7개는 이름으로만 실행하는 밸런스 보고서·7일 테스트라 건너뜀, 실패 0)
  - MVP 한 바퀴(MvpJourneySceneTests): 통과(약 1분) — 광석 20 t 가공, 금 판매 $60/g 정확, 연료 탱크 건설 $800·금 창고 업그레이드 $1,000, 경비원 2명 Defend vault로 실제 습격에서 싸워 도둑을 잡음, 잃은 금 = 금 창고에서 줄어든 금, 저장·바꾸기·불러오기 뒤 돈·금·인원·건물·업그레이드·시각 그대로, 계속 채굴
  - 게임 속 7일(MvpLongRunTests, 수정 전·후 2번): 통과(약 8분) — 매일 광석·금 총량·도난 장부·하루 청구·자금 흐름이 통계와 정확히 맞고 자금은 한 번도 0 아래로 안 내려감. 7일 동안 149 t 채굴, 금 843 g, 습격 1번(54 g 잃음). 4일째쯤 연료 탱크 건물이 비어 굴착기가 멈춤(플레이어가 연료를 사야 함 — 테스트는 사지 않음), 그 뒤 손 광부 하루 9 t은 트럭 한 번(10 t)에 못 미쳐 하루 운송 0인 날이 생김(KI-028와 같은 이유)
  - 첫 실행에서 테스트 자체를 2번 고침(남겨 둘 금 160 g이 너무 많음 → 80 g, 분쇄기 업그레이드는 $3,000이라 돈 부족 → 금 창고 업그레이드 $1,000으로)
  - 실기기(Galaxy A52s, step110.apk): 처음 설치본에서 새 게임 뒤 광맥 창이 안 열리는 문제 발견 → 고쳐 다시 빌드·설치. 저장(번호가 다른 광맥)에서 이어하기 → 광맥 창 열림 → 광부 3명 채용·광맥 A 배정 → 굴착기·트럭 구매($7,000), 굴착기 광맥 B·운전원, 트럭 운전원·Auto haul → 3배속 3분 만에 금 122.92 g → 100 g 판매(+$6,000)·금 창고 업그레이드(−$1,000) → 경비원 2명·Defend vault·Raid: 도둑 2명 모두 잡힘·도난 0 → 30분 동안(게임 3일 → 9일) 무작위 습격 1번도 모두 잡힘, 금 전부 판매(439.94 g → +$26,394), 6일째 연료 탱크 비어 굴착기 멈춤 → 연료 1,000 L 구매($1,500)·Refuel·Send·Pick으로 복구 → 홈·앱 완전 종료·다시 켜기: 버튼 없이 이어짐, 자정 청구 $676만큼만 돈이 줄어듦. 오류 0, 메모리 약 308 → 314 MB(20분), 배터리 온도 약 25 °C — 통과
  - 외부 플레이어 테스트(개발자 본인, TEST_PLAN 8.1): 미실행 — 개발자 확인 대기
- 커밋: STEP 110 커밋(`git log --grep "STEP 110"`), GitHub push
- 다음 작업: 개발자의 체크리스트 결과 확인 → 막히는 것이 있으면 고침 → 확인완료 후 MVP 완료 처리

## STEP 110 — 최초 MVP 전체 통합 테스트 (COMPLETED)
- 날짜: 2026-12-16
- 변경 내용: 없음(완료 기록만) — 직접 플레이 안내("막힌 곳이 없으면 확인완료")에 개발자가 "확인완료"로 답함
- 테스트 결과: 외부 플레이어 테스트(개발자 본인)는 사용자 확인 — 막힌 곳 없음으로 받음. 체크리스트 12개의 항목별 결과와 한 줄 의견은 받지 않음. 나머지는 TEST_PENDING 기록과 같음(EditMode 696/696, PlayMode 257/264 통과·7 건너뜀·실패 0, 게임 속 7일 통과, 실기기 통과·오류 0)
- 다음 작업: STEP 111 사전 분석·질문

## STEP 111 — 최종 아트 디렉션 확정 (TEST_PENDING)
- 날짜: 2026-12-16
- 개발자 결정: 모델은 무료로 시험 → 품질이 괜찮으면 Tripo 유료(결제는 STEP 112에서 따로 승인) / 분위기는 처음 "따뜻한 서부 광산"에서 개발자 제안으로 **알래스카 숲속 금광(늦여름~초가을)** 으로 변경 / 시작 화면을 더 가깝게 / 정교함은 중간. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 변경 내용:
  - ART_GUIDE: 분위기(1.1)·색상표(1.2)·재질(1.3)·캐릭터 구별(1.4)·건물·장비·환경(1.5), 폴리곤·텍스처 예산(4절, 출발값), 에셋 제작 목록(6절, 큰 모델 16개). 설산은 카메라가 50° 아래를 봐서 먼 산이 보이지 않으므로 광산 둘레 산자락 + 시작·로딩 화면 그림으로
  - DEPENDENCIES: Tripo AI 항목(미가입·요금 미확인), 6.1 결제 전 확인 목록
  - UI: QuarterViewCamera.ShowStartView — 게임을 켜면 40 m 거리, (-4, 5)를 보며 시작(전에는 약 135 m 전체 보기). 축소 한계·확대 한계·조작은 그대로
  - 테스트: StartViewTests 3개(새), 전체 보기를 기준으로 하던 카메라·선택·건설·광부 테스트 8개 파일은 시작할 때 전체 보기로 맞추게 고침
  - 문서: GAME_DESIGN 3절, PROJECT_STRUCTURE(카메라 줄·시작 화면·새 테스트)
- 테스트 결과:
  - 컴파일 오류 0 / EditMode 696/696 통과 / PlayMode 260/267 통과(7개는 이름으로만 실행하는 테스트라 건너뜀, 실패 0)
  - 실기기(Galaxy A52s, step111.apk): 켜면 가까운 화면으로 시작, 광맥 A·광석 저장소 누르면 창 열림, 끌어서 쇄석기·금 가공 쪽으로 이동, 오류 0 — 통과
  - 실기기 두 손가락 축소: **미실행**(PC에서 두 손가락 조작을 보낼 수 없음, PlayMode 테스트로는 통과) — 개발자 확인 요청
  - 폴리곤·텍스처 예산의 폰 성능: 미실행(실제 모델이 생기는 STEP 113~119에서 측정)
  - Tripo 공식 요금·약관: 미확인(공식 페이지가 자동 접속을 막음)
- 커밋: STEP 111 커밋(`git log --grep "STEP 111"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 112 AI 3D 모델 제작 파이프라인

## STEP 111 — 최종 아트 디렉션 확정 (COMPLETED)
- 날짜: 2026-12-16
- 변경 내용: 없음(완료 기록만) — 시작 화면·두 손가락 축소·색상표를 봐 달라는 안내에 개발자가 "확인완료"로 답함
- 테스트 결과: 두 손가락 축소는 사용자 확인("확인완료"로 받음, 항목별 답은 없음). 나머지는 TEST_PENDING 기록과 같음(EditMode 696/696, PlayMode 260/267 통과·7 건너뜀·실패 0, 실기기 통과·오류 0). 예산의 폰 성능과 Tripo 요금·약관은 아직 미실행·미확인
- 다음 작업: STEP 112 AI 3D 모델 제작 파이프라인 사전 분석·질문

## STEP 112 — AI 3D 모델 제작 파이프라인 (IN_PROGRESS — 금 창고·검사 도구까지)
- 날짜: 2026-12-16
- 개발자 결정("추천대로"): 건물·장비·나무·바위는 Claude가 Blender로 제작 / 캐릭터는 Tripo 무료로 신입 광부 1명만 시험(게임에 넣지 않음) / 글로 바로 생성 / 원본은 프로젝트의 ArtSource 폴더에 보관. 계획은 개발자 답 "확인완료"를 승인으로 받아 진행
- 변경 내용:
  - ArtSource/Tools: kit.py(건물 조각·FBX 저장), trim_sheet.py(건물 공용 1024 텍스처), preview.py(여러 방향 그림), check_model.py(14개 항목 자동 검사), test_check_model.py(검사 도구 시험)
  - 금 창고: 통나무 벽·녹슨 지붕·리벳 강철 앞면·열리는 둥근 금고 문. 삼각형 가까이 7,816 / 멀리 1,344, 3.92 × 3.99 × 3.78 m. 게임용 파일은 Assets/_Game/Art/Models/Buildings. **게임 속 금 창고는 아직 임시 상자 그대로**(교체는 STEP 113)
  - 테스트: GoldVaultModelTests 6개(EditMode)
  - 문서: ART_GUIDE 5.1·5.2(제작 순서), 1.3(금·강철 재질 값 조정), DEPENDENCIES(금 창고 자체 제작·Blender), PROJECT_STRUCTURE, .gitignore(Python·Blender 찌꺼기)
- 만들면서 고친 문제: FBX 저장 때 금고 문 위치가 어긋남(검사 도구가 잡음 → 축 변환을 직접 함) / 텍스처 좌표가 두 벌이라 Unity에서 갈색 한 가지로 보임(게임 장면 그림에서 발견 → 고치고 검사 항목 보강) / 금색이 그늘에서 풀색으로 보임(재질 값 조정)
- 테스트 결과:
  - 금 창고 검사 14/14 PASS / 검사 도구 시험 12/12(일부러 망가뜨린 11가지를 모두 잡고 정상 모델은 통과. 첫 시험에서 뒤집힌 조각을 놓쳐 고침)
  - 컴파일 오류 0 / EditMode 702/702 통과 / PlayMode 260/267 통과(7개는 이름으로만 실행하는 테스트라 건너뜀, 실패 0)
  - 실기기: 미실행(게임 화면에서 달라진 것이 없음 — STEP 113 교체 때 확인)
  - 신입 광부 Tripo 시험: 미실행 — 개발자의 가입·생성 대기
- 커밋: STEP 112 중간 커밋(`git log --grep "STEP 112"`), GitHub push
- 다음 작업: 개발자가 Tripo에서 신입 광부 생성(ArtSource/Characters/rookie_miner_prompt.md) → Claude가 검사·정리 → 유료 여부 결정 → 확인완료 후 STEP 112 완료

## STEP 112 — AI 3D 모델 제작 파이프라인 (IN_PROGRESS — Tripo 무료 시험·약관 확인·설명문 7개)
- 날짜: 2026-12-16
- 개발자 결정: 캐릭터는 만화 느낌보다 조금 더 사실적으로 / 7명 설명문을 미리 작성(모델 파일만 미리 준비하고 게임 적용은 STEP 114·115)
- 변경 내용: 신입 광부 무료 생성 2회를 화면 사진으로 확인(rookie_miner_prompt.md에 시험 기록) / 요금 화면과 약관 전문을 확인해 DEPENDENCIES 6.1에 기록 / character_prompts.md에 7명 설명문 작성
- 확인한 것: 유료 기간에 만든 모델은 해지 후에도 상업적으로 사용 가능(약관 5.2.2). 무료 모델은 게임에 넣지 않음
- 테스트 결과: 캐릭터 모델 파일 검사 **미실행**(무료로는 파일을 받을 수 없음). 설명문 7개 중 신입 광부만 실제로 생성해 봄, 나머지 6개는 미실행. 게임 코드·에셋 변경 없음
- 다음 작업: 개발자의 설명문 확인 → Pro 결제 여부 결정 → 신입 광부 유료 생성·파일 검사

## STEP 112 — AI 3D 모델 제작 파이프라인 (IN_PROGRESS — 신입 광부 모델 파일 시험)
- 날짜: 2026-12-17
- 개발자 결정: 캐릭터 모습은 개발자가 이미지로 직접 정하고 Tripo에서 3D로 만듦. 먼저 신입 광부 1명으로 시험
- 변경 내용: clean_character.py 새로 만듦(틈 메우기·삼각형 줄이기·먼 모양·키·텍스처) / check_model.py 고침(Blender의 뼈 표시용 공을 모델로 세던 것, 모델 안에 텍스처가 있는데 폴더의 다른 그림까지 검사하던 것) / ART_GUIDE 5.2에 순서 추가
- 시험 결과(받은 파일 → 다듬은 뒤): 삼각형 12,810 → 7,748(먼 모양 1,986) / 열린 모서리 518 → 0 / 텍스처 4096 → 1024 2장 / 키 0.98 → 1.75 m / 뼈 53개(예산 약 50개보다 조금 많음, STEP 116에서 결정)
- 만들면서 고친 문제: 메운 자리에 엉뚱한 무늬 → 원본의 같은 위치 텍스처를 사용 / 겹친 면을 지우다 가슴에 구멍 → 매달린 조각만 지움
- 테스트 결과: 신입 광부 검사 12/12 통과 / 검사 도구 시험 12/12 통과(check_model 수정 뒤 다시 실행) / 걷기·팔 들기 자세 그림에서 큰 찢어짐 없음(Claude가 눈으로 확인) / Unity·폰: 미실행
- 모델 파일은 프로젝트 밖(GoldmineTrial/rookie_game)에만 있음 — 유료 기간에 만든 것인지, 이미지 서비스의 이용 조건이 무엇인지 확인한 뒤 게임에 넣음
- 다음 작업: 이용 조건 확인, 신입 색(형광 연두)·지구력형 색 결정 → STEP 112 확인 요청

## STEP 112 — AI 3D 모델 제작 파이프라인 (TEST_PENDING)
- 날짜: 2026-12-17
- 개발자 결정·확인: Tripo Pro를 결제한 뒤 만든 모델 / 처음 이미지는 ChatGPT / 신입 = 형광 연두, 지구력형 = 하늘색
- 변경 내용: 신입 광부 모델·텍스처·머티리얼을 Assets/_Game/Art/Models/Characters에, 이미지·받은 원본·.blend를 ArtSource/Characters/RookieMiner에 추가 / CharacterModelTests 5개 / ART_GUIDE 1.4 색·모습, DEPENDENCIES 이용 조건. **게임 속 광부는 아직 임시 캡슐 그대로**(STEP 114)
- 고친 문제: 처음 저장한 파일이 Unity에서 뒤를 보고 몸이 돌아가 있음 → clean_character.py가 저장할 때 방향을 바로잡음
- 테스트 결과: 모델 검사 12/12 통과 / 컴파일 오류 0 / EditMode 707/707 통과 / PlayMode: 이번에는 미실행(게임 코드·장면 변경 없음, 직전 260/267 통과·실패 0) / 게임 장면 빛에서 가까이·14 m·40 m 그림 확인(장면 변경 없음) / 폰: 미실행(게임 화면에 아직 나오지 않음)
- 커밋: STEP 112 커밋(`git log --grep "STEP 112"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 113 Unity 모델 임포트 및 검증

## STEP 112 — AI 3D 모델 제작 파이프라인 (COMPLETED)
- 날짜: 2026-12-17
- 변경 내용: 없음(완료 기록만) — 금 창고와 신입 광부의 모습을 봐 달라는 안내에 개발자가 "확인완료"로 답함
- 테스트 결과: TEST_PENDING 기록과 같음(모델 검사 통과, EditMode 707/707). 폰은 미실행(게임에 넣는 STEP 113·114에서 확인)
- 남은 일: 나머지 캐릭터 6명은 개발자가 Tripo Pro 기간 안에 만들어 전달(게임 적용은 STEP 114·115). 모두 받은 뒤 자동 결제 해지
- 다음 작업: STEP 113 Unity 모델 임포트 및 검증 사전 분석·질문

## STEP 113 — Unity 모델 임포트 및 검증 (TEST_PENDING)
- 날짜: 2026-12-18
- 개발자 결정: 도둑이 부순 문은 열린 채로 보임. 계획은 "확인완료"로 승인
- 변경 내용:
  - 게임 속 금 창고가 임시 상자 대신 통나무집 모델로 보임(가까운 모양·먼 모양 자동 교체). 충돌 상자와 길찾기 영역은 그대로
  - 문: 부서지면 열리고 수리하면 닫힘. 저장을 불러온 직후에도 맞게 보임(VaultDoorView)
  - 모델 검사 도구와 임포트 설정 도구(Unity 메뉴 Tools > Gold Mine Frontier)
- 계획과 달라진 점: **도둑이 서는 자리를 창고 반대쪽(입구 쪽)으로 옮김**. 계획에서는 문 방향과 이미 맞는다고 보았으나, 폰에서 보니 문이 화면 뒤쪽을 향했음. 도둑의 도망 거리가 직선 약 13.5 → 7.5 m, 경비 초소와의 거리는 15 → 12.4 m(KI-038)
- 고친 문제: 전체 PlayMode 중 MvpJourney 1회 실패 → 습격 도중 트럭이 내린 광석 10 t에서 나온 금 약 20 g을 테스트가 세지 않은 것(훔친 금은 0 g, 게임의 금 계산은 맞음). 테스트가 습격 중 생산량을 더하도록 고침
- 테스트 결과:
  - 컴파일 오류 0 / 모델 검사 문제 0 / EditMode 716/716 통과 / PlayMode 265/272 통과(7개는 이름으로만 실행하는 테스트라 건너뜀, 실패 0)
  - 고친 MvpJourney: 3번 더 돌려 모두 통과. 다만 3번 모두 습격 중 생산량이 0이라, 실패했던 상황이 다시 일어난 것은 아님
  - 실기기(Galaxy A52s, 개발용 빌드): 문이 화면 쪽을 향함 / 문이 부서진 저장을 불러오면 열려 있음 / Repair $200 → 닫힘 / 실제 습격에서 문이 열림(150 g 도난) / Unity 오류 0. 시험 뒤 개발자의 저장(3일차 $9,870)으로 되돌림
  - 미실행: 폰에서 두 손가락으로 축소해 먼 모양 보기, 폰 프레임 측정, 경비가 있을 때 잡는 비율 비교
- 커밋: STEP 113 커밋(`git log --grep "STEP 113"`), GitHub push
- 다음 작업: 개발자 확인완료 후 STEP 114 사전 분석·질문

## STEP 113 — Unity 모델 임포트 및 검증 (COMPLETED)
- 날짜: 2026-12-18
- 변경 내용: 없음(완료 기록만) — 금 창고 모습·축소 화면·습격 때 문·수리를 봐 달라는 안내와 도둑 자리 변경(KI-038) 설명에 개발자가 "확인완료"로 답함
- 테스트 결과: TEST_PENDING 기록과 같음. 축소 화면은 "확인완료"로 받음(항목별 답은 없음). 폰 프레임 측정과 경비가 잡는 비율 비교는 미실행
- 다음 작업: STEP 114 광부 캐릭터 모델 적용 사전 분석·질문

## STEP 114 — 광부 캐릭터 모델 적용 (TEST_PENDING — 인물 1명 적용, 7명 대기)
- 날짜: 2026-12-18
- 개발자 결정: 같은 유형이라도 완전히 다른 인물, 유형은 안전모 색으로 구별(신입 파랑 · 근력형 노랑 · 지구력형 카키 · 베테랑 빨강 · 장비 전문가 보라) / 인물 8명을 모든 유형에 사용 / 장비 전문가는 여성 / 애니메이션 전까지 팔 내린 선 자세
- 변경 내용:
  - 게임 속 광부가 캡슐 대신 사람 모델로 보임. 지금은 신입 인물 하나라 모두 같은 얼굴이고 안전모 색만 다름
  - split_helmet.py(안전모의 파란색만 분리) + Character 셰이더(유형 색 칠하기) / MinerPeople(겹치지 않게 인물 고르기) / CharacterPrefabMaker(팔 내린 자세)
  - 저장 workers.roster v3: 광부의 인물 번호. 옛 저장(v1·v2)도 읽음
  - 고용·직원 창의 유형 색을 안전모 색과 맞추고 유형 글자는 밝게, 새 광부는 화면 쪽을 보고 섬
  - character_prompts.md: 새 광부 7명(남 4·여 3) 설명문, 만드는 순서
- 고친 문제: 임포트 설정이 알파를 버려 온몸에 색이 칠해짐 → 설정 도구가 맞추고 검사 도구가 잡게 함 / 어두운 창에서 파랑·보라 글자가 잘 안 보임 → 밝게
- 테스트 결과:
  - 컴파일 오류 0 / 모델 검사 문제 0 / EditMode 722/722 통과 / PlayMode 전체 274개 중 267 통과 · 0 실패 · 7 건너뜀(직접 실행용 [Explicit])
  - 실기기(Galaxy A52s, 개발용 빌드): 옛 형식 저장에 광부 8명을 넣어 불러오기 → 8명 모두 나옴 · 선택·이름표 · 직원 창 색 · 인물 번호 저장, Unity 오류 0. 8명이 서 있을 때 약 30초에 912프레임(초당 약 30), 놓친 프레임 0. 시험 뒤 개발자의 저장으로 되돌림
  - 미실행: 인물이 여러 명일 때의 실제 게임 화면(규칙은 자동 테스트로만 확인), 8명이 모두 일할 때의 프레임, 두 손가락으로 가까이 본 모습
- 커밋: STEP 114 커밋(`git log --grep "STEP 114"`), GitHub push
- 다음 작업: 개발자의 모습 확인 → 광부 7명 모델을 받는 대로 추가 → 8명이 되면 STEP 114 완료

## STEP 114 — 두 번째 인물 Miner02(여성) 추가, 이름과 성별 맞춤 (TEST_PENDING — 인물 2/8)
- 날짜: 2026-12-21
- 개발자 결정: 새 광부 7명은 모두 파란 안전모로 제작(색은 게임이 칠함) / 이름을 인물의 성별에 맞춤
- 변경 내용:
  - Miner02 모델: 받은 파일(삼각형 10,686·틈 345곳·텍스처 4096·뼈 65개) → 7,744·먼 모양 1,976·틈 0·1024·뼈 52개, 검사 12/12. 처음 받은 파일은 뼈대가 없어 Tripo에서 뼈대를 넣어 다시 받음(만드는 순서에 추가)
  - 장비 전문가는 이제 여성 모습, 여성 이름. 다른 유형은 25%가 여성 이름이고 모습도 이름의 성별을 따름. 이미 고용된 광부도 불러올 때 이름에 맞는 모습으로 바뀜
  - clean_character.py: 아무것도 움직이지 않는 끝 뼈 제거 / split_helmet.py: 안전모 조각 둘레 여백까지 칠함(멀리서 파란 테두리가 비치지 않게)
- 테스트 결과:
  - 컴파일 오류 0 / 모델 검사 문제 0 / EditMode 724/724 통과(이름 규칙이 바뀌어 고정 시드 기준값 3개를 의도적으로 갱신) / PlayMode 전체 274개 중 267 통과 · 0 실패 · 7 건너뜀(직접 실행용 [Explicit])
  - Unity에서 다섯 가지 안전모 색 그림 확인 / Android 빌드 step114b.apk 오류 0
  - 실기기: Galaxy A52s에 광부 8명 시험 저장(옛 형식)으로 확인 → 남성 이름 5명은 신입 모습, 여성 이름 3명(장비 전문가 2·신입 1)은 Miner02 모습 · 안전모 색 · 선택 이름표 · 고용·직원 창 · 인물 번호 저장, Unity 오류 0. 약 21초에 608프레임(초당 약 30), 놓친 프레임 0. 시험 뒤 개발자의 저장으로 되돌림(파일 일치 확인). 미실행: 일하는 모습, 가까이 확대
- 커밋: STEP 114 커밋(`git log --grep "STEP 114"`), GitHub push
- 다음 작업: 광부 6명(Miner03~08) 모델을 받는 대로 추가 → 8명이 되면 STEP 114 완료

## STEP 114 — 세 번째 인물 Miner03(덩치 큰 남성) 추가, 근력형 영어 이름 변경 (TEST_PENDING — 인물 3/8)
- 날짜: 2026-12-21
- 개발자 결정: 근력형 영어 이름 Strongman → **Powerhouse**(여성 광부에게도 맞게). 저장에는 유형 키(worker.strong)를 쓰므로 기존 저장에 영향 없음
- 변경 내용: Miner03 모델(받은 파일 삼각형 11,145·틈 205곳·뼈 65개 → 7,732·먼 모양 1,968·틈 0·뼈 52개, 검사 12/12)을 인물 3번으로 등록
- 테스트 결과: 모델 검사 문제 0 / EditMode 724/724 통과 / PlayMode 전체 274개 중 267 통과 · 0 실패 · 7 건너뜀([Explicit]) / Unity에서 안전모 색 그림 확인 / Android 빌드 step114c.apk 오류 0 / 실기기: 미실행(8명이 모이면 한 번에 확인 예정)
- 커밋: STEP 114 커밋(`git log --grep "STEP 114"`), GitHub push
- 다음 작업: 광부 5명(Miner04~08) 모델을 받는 대로 추가 → 8명이 되면 STEP 114 완료

## STEP 114 — 네 번째 인물 Miner04(날씬한 남성) 추가 (TEST_PENDING — 인물 4/8)
- 날짜: 2026-12-21
- 변경 내용:
  - Miner04 모델(받은 파일 삼각형 10,975·틈 373곳·뼈 65개 → 7,726·먼 모양 1,924·틈 0·뼈 52개, 검사 12/12)을 인물 4번으로 등록
  - clean_character.py: 이미 면이 있는 모서리를 따라 난 고리 모양 틈(안전모 안쪽)도 메움. 처음에는 검사 1개 실패(열린 모서리 18개) → 고친 뒤 통과
  - split_helmet.py: 안전모의 옅은 하늘색 반사광도 유형 색으로 바뀜(카키색에 푸른 기운이 남던 것)
  - 고친 도구로 Miner02·Miner03도 다시 만들어 보아 12/12 통과(게임 속 파일은 바꾸지 않음)
- 테스트 결과: 모델 검사 문제 0 / EditMode 724/724 통과 / PlayMode 전체 274개 중 267 통과 · 0 실패 · 7 건너뜀([Explicit]) / Unity에서 안전모 색 그림 확인 / Android 빌드 step114d.apk 오류 0 / 실기기: 미실행(8명이 모이면 한 번에 확인 예정)
- 커밋: STEP 114 커밋(`git log --grep "STEP 114"`), GitHub push
- 다음 작업: 광부 4명(Miner05~08) 모델을 받는 대로 추가 → 8명이 되면 STEP 114 완료

## STEP 114 — 다섯 번째 인물 Miner05(안경 쓴 남성) 추가, 광부 모델의 얼룩 고침 (TEST_PENDING — 인물 5/8)
- 날짜: 2026-12-22
- 개발자 알림: Miner05~08은 설명문과 다른 모습으로 만듦(받은 모습을 기준으로 등록)
- 변경 내용:
  - Miner05 모델(받은 파일 삼각형 11,204·틈 390곳·뼈 65개 → 7,760·먼 모양 1,880·틈 0·뼈 52개, 검사 12/12)을 인물 5번으로 등록. 노멀맵(표면 굴곡)은 받은 파일에 없음
  - **다듬기 도구가 만들던 얼룩 고침**: 삼각형을 줄일 때 텍스처 이음매의 점이 사라져 일부 면이 엉뚱한 그림을 보여 줌(Miner03 등, Miner05 바지 등). 이음매의 점을 지키며 줄이고, 원본과 색을 비교해 다른 면을 바로잡음. 이미 넣은 신입·Miner02~04도 다시 만들어 바꿈
  - 다른 조각과 모서리만 닿는 뒤집힌 조각도 바로잡음(처음에는 Miner05 검사 1개 실패 → 고친 뒤 통과)
- 테스트 결과: 다섯 모델 모두 검사 12/12, 앞·뒤 그림에서 얼룩 없음 / Unity 모델 검사 문제 0 / EditMode 724/724 통과 / PlayMode 전체 274개 중 266 통과 · 1 실패(GoldPlantSceneTests.OffButton — 모델과 무관한 테스트의 타이밍 문제, 아래 Miner06 기록에서 고쳐 다시 통과) · 7 건너뜀 / Android 빌드 step114e.apk 오류 0 / 실기기: 미실행(8명이 모이면 한 번에 확인 예정)
- 커밋: STEP 114 커밋(`git log --grep "STEP 114"`), GitHub push
- 다음 작업: 광부 3명(Miner06~08) 모델을 받는 대로 추가 → 8명이 되면 STEP 114 완료

## STEP 114 — 여섯·일곱 번째 인물 Miner06(빨간 셔츠 남성)·Miner07(검은 단발 여성) 추가 (TEST_PENDING — 인물 7/8)
- 날짜: 2026-12-22
- 변경 내용:
  - Miner06(삼각형 10,688 → 7,760·먼 모양 1,970), Miner07(10,819 → 7,760·먼 모양 1,968): 틈 0·뼈 52개, 둘 다 검사 12/12 한 번에 통과. 인물 6번(남)·7번(여)으로 등록. 남성 5명이 다 차고 장비 전문가의 얼굴이 2가지가 됨
  - 테스트 고침: GoldPlantSceneTests.OffButton이 시설을 끄기 직전 한 프레임에 게임 1분이 지나면 실패하던 타이밍 문제 — 끈 순간의 양과 비교(쇄석기 테스트와 같은 방식). 게임 코드는 정상이라 바꾸지 않음
- 테스트 결과: 컴파일 오류 0 / Unity 모델 검사 문제 0 / EditMode 724/724 통과 / PlayMode 274개 중 267 통과·실패 0·건너뜀 7(원래 수동 전용) / Android 빌드 step114f.apk 오류 0 / 실기기: 미실행(8명이 모이면 한 번에 확인 예정)
- 커밋: STEP 114 커밋(`git log --grep "STEP 114"`), GitHub push
- 다음 작업: 여성 광부 1명(Miner08) 모델을 받아 추가 → 폰 확인 → 개발자 확인 후 STEP 114 완료

## STEP 114 — 여덟 번째 인물 Miner08(회색 후드 여성) 추가, 8명 완성·폰 확인 (TEST_PENDING — 개발자 확인 대기)
- 날짜: 2026-12-22
- 변경 내용: Miner08(삼각형 11,181 → 7,760·먼 모양 1,940, 뼈 52개, 검사 12/12)을 인물 8번(여)으로 등록. 8명(남 5·여 3) 완성
- 테스트 결과:
  - Unity 모델 검사 문제 0 / EditMode 724/724 통과 / Android 빌드 step114g.apk 오류 0
  - PlayMode 전체 274개 중 265 통과 · **2 실패** · 7 건너뜀. 원인: 테스트 도중 PC 마우스 클릭이 게임 화면에 들어가 트럭 창이 닫힘(로그의 Tap 기록) → AutoHaulSceneTests.TwoTrucks가 150초 동안 기다리다 실패, 그 사이 게임 날짜가 2일로 넘어가 HudTests.Hud_ShowsTheGameState도 실패. 코드 변경 없이 두 테스트만 다시 실행해 2/2 통과. 전체를 다시 돌리지는 않음(KI-041)
  - 실기기(Galaxy A52s, 시험용 저장): 광부 8명이 모두 다른 인물·이름과 성별 일치·안전모 색 맞음, Crew·배치 창 정상, 1명 광맥 배치 후 채굴(광석 증가), 저장 후 다시 켜도 얼굴 그대로, 오류 0, 약 30 FPS. 개발자의 원래 저장은 되돌리고 파일 비교로 확인. 미확인: 가까이 확대한 모습, 장비 탑승
- 커밋: STEP 114 커밋(`git log --grep "STEP 114"`), GitHub push
- 다음 작업: 개발자 확인("확인완료") 후 STEP 114 완료 → STEP 115 사전 분석

## STEP 114 — 광부 캐릭터 모델 적용 (COMPLETED)
- 날짜: 2026-12-22
- 변경 내용: 없음(완료 기록만) — 광부 8명의 모습·고용·광맥 배치를 봐 달라는 안내에 개발자가 "확인완료"로 답함
- 테스트 결과: Miner08 TEST_PENDING 기록과 같음(플레이 테스트 2개는 다시 실행해 통과). "확인완료"로 받음(항목별 답은 없음). 가까이 확대한 모습과 장비 탑승의 실기기 확인은 Claude가 하지 않음
- 다음 작업: STEP 115 경비원 및 도둑 모델 적용 사전 분석·질문

## STEP 115 — 경비원 및 도둑 모델 적용 (TEST_PENDING)
- 날짜: 2026-12-22
- 개발자 결정: 경비원 남성 1명·여성 1명, 도둑 1명 / 경비원 남색 제복과 챙 모자, 도둑 어두운 옷 / 빈손(경비봉은 STEP 117). 받은 도둑 모델은 두건 없이 얼굴이 보이는 검은 옷 — 개발자 디자인으로 그대로 씀
- 변경 내용:
  - 모델 3개(Tripo, 뼈대 포함): GuardMan(삼각형 10,179 → 7,760·먼 모양 1,910), GuardWoman(10,694 → 7,760·1,946), Thief(10,942 → 7,760·1,952), 모두 뼈 52개·검사 12/12. 안전모가 없어 칠하기 단계를 빼고 일반 재질(URP Lit)을 씀
  - 다듬기 도구: 삼각형을 줄인 뒤 작은 닫힌 조각(도둑의 콧수염)이 뒤집히는 일이 있어, 마지막에 모든 닫힌 조각을 바깥으로 다시 돌림(처음 도둑 검사 11/12 → 고친 뒤 12/12)
  - 경비원: 이름이 여성 이름이면 여성 모델, 아니면 남성 모델(저장 방식 그대로, 옛 저장도 이름으로 정해짐). 옛 도형은 숨기고 탭 충돌체는 그대로
  - 도둑: 도둑 모델로 바뀜, 금 자루는 등 뒤 그대로. 잡히거나 쓰러진 모델은 20 cm만 들어 올려 바닥에 누움(옛 도형은 30 cm)
  - 새 테스트 GuardThiefModelSceneTests 3개(이름에 맞는 모델, 고용한 경비원의 모델·도형 숨김·쓰러져 누움, 도둑 모델·금 자루 위치·잡혀 누움)
- 테스트 결과: 컴파일 오류 0 / Unity 모델 검사 "12 models and 20 prefabs are fine" / EditMode 724/724 통과 / 경비원·도둑 관련 PlayMode 30개 통과(새 테스트 1개는 처음에 테스트 쪽 잘못으로 실패 — 쓰러지지 않은 경비원을 눕히려 함, 체력 0으로 고쳐 통과) / PlayMode 전체 277개 중 270 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / Android 빌드 step115a.apk 오류 0 / 실기기: Galaxy A52s(시험용 저장, $50,000): 경비원 4명 고용(여성 이름 June·Cora, 남성 이름 Wade·Silas) — 모두 경비원 모델로 나타남, Dev 버튼으로 들어온 도둑은 검은 옷으로 경비원(흰 셔츠)과 쉽게 구분되고, 잡히자 바닥에 누움. 시험 습격(도둑 3명)은 금 창고가 비어 있어 바로 돌아가 화면에는 못 봄. 저장 후 다시 켜도 경비원 모델 그대로, 오류 0, 약 30 FPS. 개발자의 원래 저장은 되돌리고 파일 비교로 확인
- 커밋: STEP 115 커밋(`git log --grep "STEP 115"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 115 완료 → STEP 116 사전 분석

## STEP 115 — 경비원 및 도둑 모델 적용 (COMPLETED)
- 날짜: 2026-12-22
- 변경 내용: 없음(완료 기록만) — 경비원 고용·도둑과의 구분을 봐 달라는 안내에 개발자가 "확인완료"로 답함
- 테스트 결과: TEST_PENDING 기록과 같음. "확인완료"로 받음(항목별 답은 없음). 도둑 여러 명이 들어오는 습격의 실기기 화면은 Claude가 보지 못함
- 다음 작업: STEP 116 리깅 및 이동 애니메이션 사전 분석·질문

## STEP 116 — 리깅 및 이동 애니메이션 (TEST_PENDING)
- 날짜: 2026-12-22
- 개발자 결정: Mixamo 동작 3개(Breathing Idle·Walking·Running)를 남녀 공용으로 / 루트 모션 사용 안 함. 달리기는 "가볍게 뛰는 것" 추천을 따름 — 받은 Running은 사람 몸에서 초당 약 5.0 m라 걷기(약 1.8 m)와 섞어 씀
- 변경 내용:
  - 동작 파일 A_Idle·A_Walk·A_Run(Art/Animations/Characters): 사람 뼈대(Humanoid) 제자리 반복, 재질 없음
  - 사람 11명 모델을 사람 뼈대로 바꿈(모두 정상). ModelImportSetup이 새 캐릭터에도 자동으로 함
  - AC_Character: 한 상태 Move에서 속도로 대기(0)·걷기(1.82)·달리기(5.02 m/s)를 섞음 — 기준 속도는 신입 광부 몸에서 땅에 닿은 발이 뒤로 가는 속도를 재어 정함(남녀 차이 20% 안), 달리기보다 빠르면 걸음 재생을 빠르게(Pace)
  - CharacterMotion(AI): 모델이 실제로 움직인 거리로 속도를 재어 동작에 알림(부드럽게, 초당 10 m 넘는 순간 이동은 걷기가 아님), 화면 밖에서는 계산을 쉼. 광부·경비원·도둑 코드는 바꾸지 않음. 일시정지·배속은 Time.timeScale로 동작도 따라감
  - CharacterAnimationSetup(메뉴 Set Up Character Animation): 클립 설정·속도 측정·AC_Character·프리팹 11개 연결을 한 번에. Make Character Prefabs도 새 프리팹에 동작을 붙임
  - 새 테스트 CharacterAnimationTests 8개(EditMode)·CharacterAnimationSceneTests 6개(PlayMode: 서 있으면 대기, 광부 속도로 움직이면 그 속도와 발걸음, 일시정지에 멈춤, 2배속에도 맞음, 순간 이동은 걷기가 아님, 고용된 광부·경비원·도둑 모두 동작 있음)
- 테스트 결과: 컴파일 오류 0 / 모델 검사 문제 0 / EditMode 732/732 통과 / PlayMode 전체 283개 중 276 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / Android 빌드 step116a.apk 오류 0 / 실기기 Galaxy A52s(개발자 저장 그대로 열어 확인): 채굴 중인 광부는 서서 대기 동작, 광맥에서 뺀 광부(June Webb)가 팔다리를 흔들며 걸어감(연속 화면으로 확인), 약 30 FPS(30.1), 오류 0. 개발자의 원래 저장은 되돌리고 파일 비교로 확인. 미확인: 도둑이 뛰는 모습, 2·3배속의 실기기 화면
- 참고: 금 자루는 몸이 아니라 도둑 위치에 붙어 있어 걸을 때 흔들리지 않음. 채굴·전투 동작은 STEP 117. TestMine.unity에 Unity가 HUD 글자 위치 20개를 0으로 다시 쓴 변경이 생겼으나(레이아웃이 실행 중 다시 정하는 값) 이 단계와 무관해 커밋하지 않음
- 커밋: STEP 116 커밋(`git log --grep "STEP 116"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 116 완료 → STEP 117 사전 분석

## STEP 116 — 리깅 및 이동 애니메이션 (COMPLETED)
- 날짜: 2026-12-22
- 변경 내용: 없음(완료 기록만) — 걷기·뛰기·배속 동작을 봐 달라는 안내에 개발자가 "확인완료"로 답함
- 테스트 결과: TEST_PENDING 기록과 같음. "확인완료"로 받음(항목별 답은 없음). 도둑이 뛰는 모습과 배속의 실기기 화면은 Claude가 보지 못함. TestMine.unity의 HUD 글자 위치 변경은 정리 여부 답이 없어 커밋하지 않은 채 그대로 둠
- 다음 작업: STEP 117 작업 및 전투 애니메이션 사전 분석·질문

## STEP 117 — 작업 및 전투 애니메이션 (TEST_PENDING)
- 날짜: 2026-12-22
- 개발자 결정: Mixamo 동작 / 손 도구는 Claude가 Blender로 만듦 / 휴식은 서 있는 동작 / 장비에 탄 광부는 계속 숨김. 도중에 계획 변경: 경비원과 도둑의 대결을 **총격**으로(경비원 소총 12 m, 도둑 리볼버 8 m, 맞히기는 즉시·탄알·명중률 없음, 체력·피해·간격·속도 그대로, 피 없음·총구 불꽃만, 총소리는 STEP 125). 사격은 선 채로. 근접용으로 만들었던 경비봉·A_Strike·A_Punch는 승인받고 지움(커밋된 적 없음)
- 변경 내용:
  - 동작 파일 6개: A_Mine(Digging)·A_Rest(Idle)·A_ShootRifle(Firing Rifle)·A_ShootPistol(Shooting) 반복, A_Hit(Big Hit To Head)·A_Fall(Falling Back Death) 한 번. 11명 공용
  - AC_Character: 정수 값 Action(이동 0·채굴 1·휴식 2·소총 3·권총 4·쓰러짐 5)과 Hit 신호로 상태를 고름. 동작 사이 0.25초, 쓰러졌다 일어날 때 0.6초 섞음
  - 손 도구 3개(Blender, 건물 공용 재질): 곡괭이 124·소총 100·권총 76 삼각형, 총에는 총구 불꽃 조각(쏠 때 0.08초 보임). 오른손 뼈에 붙고 손가락 뼈로 주먹 안에 놓임, 곡괭이·소총은 매 순간 왼손 쪽을 향함
  - 화면만 게임 상태를 읽음(게임 규칙 코드는 그대로): 광부는 채굴 중이면 곡괭이로 파고, 쉬면 빈손으로 쉼. 경비원·도둑은 공격 중이면 사격, 맞으면 움찔, 체력 0이면 뒤로 넘어져 누움. 모델이 없는 옛 도형은 예전처럼 기울어짐
  - 폰에서 일부 광부가 걸어온 방향 그대로 광맥을 등지고 파는 것을 보고, 채굴 중에는 광맥 가운데를 바라보게 고침(MinerWorkController.FaceVein, 위치·채굴 계산은 그대로)
  - 전투 자료: 공격 거리 경비원 1.5 → 12 m, 도둑 1.5 → 8 m
  - 테스트: CharacterAnimationTests 확장(동작 반복·한 번, 쓰러짐 끝에 누움, 상태 고르기, 도구 종류·크기·재질·불꽃), CharacterActionSceneTests 2개 새로(광부 빈손 걷기·곡괭이로 광맥 보고 파기·빈손 휴식 / 사격·움찔·쓰러짐, 동작을 꺼도 전투 결과가 같음), 기존 전투 거리 테스트 갱신
- 테스트 결과: 컴파일 오류 0 / 모델 검사 문제 0 / EditMode 745/745 통과 / PlayMode 전체 285개 중 278 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / Android 빌드 step117b.apk(총격판) 오류 0, 광부 방향 수정 뒤 step117c.apk 오류 0 / 실기기 Galaxy A52s(step117b, 시험용 저장 $50,000): 광부가 곡괭이로 파는 모습 확인(일부 광부가 광맥을 등짐 → 위처럼 고침, 고친 판은 폰에서 아직 안 봄), 경비원 1명 고용 후 Dev로 도둑 2명: 1명 17초 만에 잡힘, 1명은 창고가 비어 바로 달아남(STEP 106 규칙대로), 약 30 FPS, 오류 0. 기본 확대에서는 사람이 작아 사격 모습은 폰 화면으로 자세히 보지 못함. 개발자의 원래 저장은 되돌리고 파일 비교로 확인
- 참고: TestMine.unity의 HUD 글자 위치 변경은 여전히 커밋하지 않음
- 커밋: STEP 117 커밋(`git log --grep "STEP 117"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 117 완료 → STEP 118 사전 분석

## STEP 117 — 작업 및 전투 애니메이션 (COMPLETED)
- 날짜: 2026-12-22
- 변경 내용: 없음(완료 기록만) — 고친 판으로 폰 확인 후 개발자가 "확인완료"로 답함
- 테스트 결과: TEST_PENDING 기록과 같음. 커밋 뒤 개발자 승인으로 step117c.apk를 폰에서 다시 봄(시험용 저장 $50,000): 광맥 왼쪽 광부가 광맥 쪽으로 곡괭이질(아래쪽 광부는 위에서 내려다보는 각도라 방향을 화면으로 확실히 판단 못 함, 테스트로는 통과), 쉬는 광부 빈손으로 서서 쉼, 경비원 1명 고용 후 Dev로 부른 도둑: 경비원이 선 채로 소총 사격·총구 불꽃, 도둑이 뒤로 넘어져 누움, 약 22초 만에 잡혀 끌려감. 약 30 FPS(30.1), 오류 0. 도둑의 리볼버 사격·움찔하는 모습은 짧아서 1.5초 간격 화면에 안 잡힘(테스트로는 통과). 개발자의 원래 저장은 되돌리고 파일 비교로 확인. TestMine.unity의 HUD 글자 위치 변경은 계속 커밋하지 않음
- 다음 작업: STEP 118 산업 장비 모델 및 작동 연출 사전 분석·질문

## STEP 118 — 산업 장비 모델 및 작동 연출 (TEST_PENDING)
- 날짜: 2026-12-29 ~ 2026-12-30
- 변경 내용:
  - 계획 변경(개발자 결정, ROADMAP 기록): Tripo 대신 개발자가 산 모델 4개 — TurboSquid 덤프트럭·유압식 광산 삽(굴착기), CGTrader 조 크러셔(쇄석기)·120톤 전기로(금 가공 시설). 원본은 `D:\user\GoldmineTrial`에만 두고 Git·AI 서비스에 올리지 않음(DEPENDENCIES 4절). 컨베이어는 만들지 않음. 금 가공 시설은 도는 드럼 대신 기울어 쏟는 노와 쇳물, 쇄석기는 플라이휠
  - Blender 제작 코드: `ArtSource/Vehicles/equipment_models.py`(트럭·굴착기), `ArtSource/Processing/processing_models.py`(금 가공 시설·쇄석기), 쇄석기 IGES → OBJ는 FreeCAD 26.3(`iges_to_obj.py`). 모두 건물 공용 재질 M_BuildingTrim 하나로 다시 칠함(노란 색 유지, 운전원 안 보임)
    - 트럭 3.20 × 5.26 m, 삼각형 14,921/4,565, 부품 Body·Bed(뒤 경첩)·Load(광석 더미, 짐칸 바닥을 재어 얹음)·바퀴 4개
    - 굴착기 높이 3.6 m, 11,975/4,496, Tracks·Upper > Boom > Stick > Bucket
    - 쇄석기 6 × 6 × 5 m, 16,699/2,035: 바닥 통로를 빼고, 밖에서 안 보이는 부품 139개를 빼고(광선 45만 개로 확인), 0.9 m보다 작은 부품은 단순한 덩어리로, 먼 모양은 큰 부품의 덩어리. CAD 모델이라 1만 5천 아래로는 판이 깨져 **쇄석기만 1만 7천까지 예외**(ART_GUIDE 4절)
    - 금 가공 시설 8 × 6 m, 7,444/2,084: 노 몸통 + 직접 만든 바닥, 쇳물 면은 노 윗면에 가려져 있어 그 위로 2 cm 올림, 쇳물 재질 이름이 "steel"에도 걸려 강철로 칠해지던 것을 고침
  - EquipmentMotion(Vehicles, 새로): 트럭은 잰 속도로 바퀴를 굴리고, 짐이 있으면 광석 더미를 보이고, Tipping이면 짐칸을 50°까지 듦. 굴착기는 작업 중 8초 굴착(퍼기·들기·70° 돌리기·쏟기). 게임 상태를 읽기만 함. EquipmentView.Motion, EquipmentWorkController.Step이 하역(Unloading) 중에 Tipping을 켬
  - GoldPlantView: Drum 대신 Furnace·Molten — 작동 중 쇳물이 보이고 8초마다 노가 14° 기울어 쏟음(받침점을 축으로). CrusherView의 Rotor는 Flywheels
  - EquipmentModelSetup(Editor, 메뉴 Set Up Equipment Models): 네 프리팹의 임시 모양을 모델로 바꾸고 움직임을 연결, 충돌 상자·길찾기는 그대로, 다시 실행해도 바뀌는 것 없음
  - 광부 곡괭이질(개발자 요청 "광부의 곡괭이질이 어색해서 다른 애니메이션을 넣었어"): A_Mine을 Mixamo Great Sword Slash로 바꿈(1.27초 반복, 두 손으로 머리 뒤로 들었다가 앞으로 내려찍음). 곡괭이 방향 코드는 그대로(장면별 그림으로 머리가 광맥 쪽인 것을 확인, 반대로 하면 뒤를 향함)
  - 캐릭터 프리팹 11개·AC_Character는 동작 설정 메뉴를 다시 돌려 내부 번호만 바뀜(내용 같음)
  - 테스트: MachineModelTests 새로(크기·삼각형·LOD·부품 경첩·프리팹 연결·굴착·쏟기 시간표), AutoHaulSceneTests(바퀴·광석 더미·하역 때만 짐칸), EquipmentWorkTests(작업 중 굴착, 주차하면 쉼), GoldPlantSceneTests(드럼 → 노·쇳물), EquipmentInfoTests(보이는 모습은 임시 상자 크기가 아니라 4 m 길 안·높이 4 m 아래)
- 테스트 결과: 컴파일 오류 0 / 모델 검사 문제 0 / EditMode 754/754 통과 / PlayMode 285개 중 278 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / check_model.py: 크기·땅·기준점·재질·UV는 통과, 텍스처 0개(공용 텍스처라 의도), 열린 가장자리·뒤집힌 조각(구매 모델을 줄여서 생김, 그림에서 빠진 면 안 보임), 굴착기 기준점(팔 때문, 궤도 중심은 가운데) — 예외로 받아들임 / Android 빌드 step118a.apk 오류 0 / 실기기 Galaxy A52s(개발자 저장의 사본으로 진행, 끝난 뒤 되돌리고 파일 비교로 같음 확인): 굴착기·트럭 구매 → 운전원 2명 고용 → 굴착기가 광맥으로 가서 팔·몸을 돌리며 굴착, 트럭이 짐을 실으면 광석 더미가 보이고, 크러셔 하역 칸에 선 뒤 빈 짐칸으로 떠남(짐칸이 들린 순간은 사진에 못 잡음 — 테스트로는 통과), 금 가공 시설에 일이 들어오자 쇳물 면이 나타남(기울어지는 순간은 사진에 못 잡음 — 테스트로는 통과), 쇄석기 노란 플라이휠 보임, 새 곡괭이질로 파는 광부 2명, **30.1 FPS(3번 잼)**, 오류 로그 0. 쇄석기 플라이휠이 도는 것은 정지 화면으로는 확실히 판단 못 함(테스트로는 통과)
- 알려진 점: 쇳물은 공용 재질의 빛 칸이라 연한 살구색(빛나는 재질은 넣지 않음), 쇄석기 덮개에 판매자 글자(CADCAM3D)가 점무늬로 남음, 플라이휠은 덮개에 가려 일부만 보임
- 참고: TestMine.unity의 HUD 글자 위치 변경은 여전히 커밋하지 않음
- 커밋: STEP 118 커밋(`git log --grep "STEP 118"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 118 완료 → STEP 119 사전 분석

## STEP 118 — 산업 장비 모델 및 작동 연출 (COMPLETED)
- 날짜: 2026-12-30
- 변경 내용: 개발자가 휴대폰에서 장비 모델과 움직임(트럭 짐칸, 노 기울기, 플라이휠, 굴착, 새 곡괭이질)을 확인하고 "확인완료". ROADMAP 상태 갱신
- 테스트 결과: 개발자 실제 작동 확인 통과 (자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: 36e5c21 (구현), 이 기록 커밋
- 다음 작업: STEP 119 건물·광산 환경·조명 통합 — 사전 분석 후 개발자 승인 대기

## STEP 119-A — 광석 저장소·경비 초소·연료 탱크·광맥 모델 (TEST_PENDING)
- 날짜: 2026-12-30
- 계획 변경(개발자 결정 "추천대로", ROADMAP 기록): STEP 119를 119-A(건물·광맥 모델)와 119-B(땅·도로·비탈·나무·바위·조명·그림자·압축·30 FPS)로 나눔, 모델은 Claude가 Blender 코드로 직접, 숙소·정비소는 만들지 않음
- 변경 내용:
  - `ArtSource/Buildings/site_buildings.py`(새): 공용 텍스처 M_BuildingTrim 하나로 네 모델을 만듦(텍스처는 읽기만)
    - 광석 저장소 8 × 6 × 3 m: 강철 바닥판, 통나무 기둥·판자 벽 칸 3개, 칸마다 광석 더미, 등불·간판 — 삼각형 5,390 / 1,026
    - 경비 초소 4 × 4 × 3.9 m: 돌 기초 통나무 오두막, 문·창, 앞 처마, 경보 종, 등불, 장작·벤치 — 5,528 / 1,020
    - 연료 탱크 4 × 4 × 3.4 m: 받침대 위 리벳 탱크, 사다리·노란 난간, 노란 주유기·호스·밸브, 팔레트 위 드럼통 — 5,236 / 768
    - 광맥: 거친 바위 + 작은 바위 5개(아랫면을 막고 8 cm 묻음), 금 줄무늬 따로 — 1,852 + 192 / 308 + 96
  - SiteModelSetup(Editor, 새, 메뉴 Set Up Site Models): 장면의 세 건물은 Body 그림만 끄고 Model(Y 180도, 금 창고처럼 정면이 카메라 쪽), 광맥 프리팹과 장면 광맥은 Rock 그림만 끄고 Model을 Rock 크기에 맞춤. 금이 많은 광맥(8 g/t 이상, Test Vein B)만 금 줄무늬. 충돌체·길찾기·Rock 크기(건설 칸 표시)·게임 코드는 그대로. 두 번째 실행에서 바뀐 것 0. 새로 지은 건물은 장면 건물을 복사하므로 같은 모습
  - 테스트(새): SiteModelTests(EditMode: 크기·땅·가운데·예산·LOD·충돌체 없음·재질 1개, 광맥 예산·금 줄무늬, 광맥 프리팹 연결) / SiteModelSceneTests(PlayMode: 모델만 그려지고 Body가 누르기, 금 줄무늬는 B만, 광맥 칸 그대로, 새로 지은 경비 초소·연료 탱크도 같은 모습)
  - TestMine.unity: 위 모델 연결과 함께, 그동안 커밋하지 않던 HUD 글자 위치 값 변경도 함께 커밋함(모델을 장면에 넣으려면 장면 파일을 커밋해야 함, 기능 영향 없음)
- 테스트 결과: 컴파일 오류 0 / 모델 검사(Check All Models) 문제 0 / EditMode 759/759 통과 / PlayMode 전체 291개 중 284 통과 · 실패 0 · 건너뜀 7(원래 수동 전용), 모델 수정 뒤 관련 PlayMode 21/21 통과 / check_model.py: 저장소·초소·탱크 13/13 통과, 광맥 11/13(땅 아래 8 cm·텍스처 파일이 건물 폴더에 있음 — 의도) / Android 빌드 step119a.apk 오류 0 / 실기기 Galaxy A52s(개발자 저장으로 확인 후 되돌리고 파일 비교로 같음 확인): 저장소·연료 탱크·광맥 A·광맥 B(금 줄무늬)·경비 초소가 모델로 보임, 연료 탱크·광맥·경비 초소를 누르면 창이 열림, 광부가 새 바위 옆에서 채굴, **30.0 FPS(3번 잼)**, 오류 로그 0
- 알려진 점: 광석 저장소의 광석 더미는 저장량과 관계없이 늘 같은 모습. 바위는 공용 텍스처의 돌 줄이라 가까이서 보면 돌 조각 무늬
- 기타: 작업 중 `python` 명령이 Windows 스토어 바로가기라 아무 일도 하지 않은 것을 발견 → STEP 118 기록 두 곳(완료 표시·짐칸 확인 문장)이 빠진 채 커밋됐던 것을 바로잡아 따로 커밋(3628c56)
- 커밋: STEP 119-A 커밋(`git log --grep "STEP 119"`), GitHub push
- 다음 작업: 개발자 확인 후 119-B(땅·도로·비탈·나무·바위·조명·그림자·텍스처 압축·실기기 30 FPS) 계획

## STEP 119-A — 광석 저장소·경비 초소·연료 탱크·광맥 모델 (완료)
- 날짜: 2026-12-30
- 변경 내용: 개발자가 휴대폰에서 네 모델을 확인하고 "확인완료". ROADMAP 갱신(STEP 119는 119-B가 남아 IN_PROGRESS)
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 기록 그대로)
- 커밋: fe45e8a(구현), 이 기록 커밋
- 다음 작업: 119-B 계획 — 개발자 승인 대기

## STEP 119-B — 땅·도로·울타리·주변 숲과 산·빛 (TEST_PENDING)
- 날짜: 2026-12-30
- 개발자 결정("확인완료", 추천안): 노란 경계 벽은 노란 기둥머리가 있는 통나무 울타리 모습으로(충돌체는 그대로), 주차장 위 노란 크기 비교 상자 2개는 끔(지우지 않음), 테스트 공간(회색 판)은 자갈 마당으로
- 변경 내용:
  - `ArtSource/Environment/nature_textures.py`(새): 반복 무늬 흙·자갈·바위·눈(1024, 색+노멀)과 자연 공용 텍스처 T_Nature(512, 잎·껍질·눈·바위·자갈 줄)
  - `ArtSource/Environment/environment.py`(새): 가문비 3종·자작·바위 4종·그루터기·쓰러진 통나무(가까이/멀리 두 단계), 경계 밖을 둘러싼 산 비탈(7,544 삼각형, 바위·눈 재질 2개), 통나무 울타리 한 변(5,832 / 792), 배치 `layout.json` 271개(울타리 밖)
  - SurroundingsSetup(Editor, 새, 메뉴 Set Up Surroundings): 텍스처 설정·머티리얼, 땅(흙)·트럭 도로(자갈)·테스트 공간(자갈 마당), 벽 그림 끄고 울타리 4변, 주변 모델 배치(비탈 높이에 맞춤, Static — 정적 배칭), 크기 비교 트럭·굴착기 상자 끔, 따뜻한 햇빛(밝기 1.35)·먼 곳 옅은 안개. 두 번째 실행에서 바뀐 것 0
  - TruckRoute(그리기만): 도로 조각마다 자갈 무늬가 4 m마다 반복되게 함(늘어나지 않음). 주행·길찾기 코드는 그대로
  - 안드로이드 텍스처 압축: 환경 텍스처 모두 최대 1024, ASTC(색 6×6, 노멀 5×5)
  - 테스트: SurroundingsTests(EditMode 새: 모델 예산·LOD·충돌체 없음·재질, 텍스처 크기·ASTC, 머티리얼 텍스처) / SurroundingsSceneTests(PlayMode 새: 울타리와 벽 충돌체, 주변이 울타리 밖·충돌체 없음, 땅·도로·마당 재질, 햇빛·안개, 상자 꺼짐) / SelectionTests·TestMineSceneTests는 꺼 둔 크기 비교 상자를 테스트 안에서만 켜도록 고침
  - KNOWN_ISSUES KI-024 해결(상자를 꺼서 누를 수 없음)
- 테스트 결과: 컴파일 오류 0 / Check All Models 문제 0 / EditMode 764/764 통과 / PlayMode 전체 296개 중 288 통과 · 실패 1(새 테스트가 도로 표시 외의 지점 표시까지 검사한 테스트 쪽 실수 → 도로 조각만 보도록 고친 뒤 SurroundingsSceneTests 5/5 통과) · 건너뜀 7(원래 수동 전용) / Android 빌드 step119b.apk 오류 0(73 MB) / 실기기 Galaxy A52s(개발자 저장을 백업 → 설치·확인 → 되돌리고 파일 비교로 같음 확인): 흙 땅·자갈 도로와 마당·통나무 울타리·울타리 밖 가문비·자작·바위가 보임, 연료 탱크를 누르면 창이 열림, **30.1 FPS(5번 잼, 숲이 보이는 화면 포함)**, 오류 로그 0
- 알려진 점: 산의 눈 경계가 3 m 격자를 따라 톱니 모양. 쓰러진 통나무는 비탈 자리 조건 때문에 2개만 놓임. 산은 휴대폰 기본 확대에서는 화면 가장자리에만 보임(가장 멀리 줌아웃하면 보임 — 휴대폰에서는 두 손가락 줌을 adb로 할 수 없어 에디터 화면으로만 확인)
- 커밋: STEP 119-B 커밋(`git log --grep "STEP 119-B"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 119 완료 처리

## STEP 119-B — 땅·도로·울타리·주변 숲과 산·빛 (완료) / STEP 119 완료
- 날짜: 2026-12-30
- 변경 내용: 개발자가 휴대폰에서 새 땅·도로·울타리·숲·산을 확인하고 "확인완료". STEP 119(119-A·119-B) 전체를 COMPLETED로 ROADMAP 갱신
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: bdd4b20(구현), 이 기록 커밋
- 다음 작업: STEP 120 최종 UI 디자인 규격 — 사전 분석 후 개발자 승인 대기. 미뤄 둔 Tripo 자동 갱신 결정도 개발자에게 물음

## STEP 120 — 최종 UI 디자인 규격 (TEST_PENDING)
- 날짜: 2026-12-30
- 개발자 결정("추천대로", 계획 "확인완료"): 어두운 강철 판 + 노란 강조, Oswald(제목·숫자) + Noto Sans KR(본문·한글), Google Material Symbols 아이콘, 범위는 규격 문서 + 공통 테마 코드 + 샘플 화면 2개. 질문 "나중에 바꿀 수 있나?" → 테마 파일 한 곳만 고치면 되게 만든다고 답함
- 변경 내용:
  - UI_GUIDE.md(새): 색 10가지와 대비 기준, 글자 6단계, 버튼 4종과 최소 터치 96, 패널 틀, 아이콘 목록, 창 전환 시간, 안전 영역, 적용 방법. CLAUDE.md 읽을 문서 목록에 추가
  - UI/Theme(새): UiTheme(색·글꼴·크기·간격·전환 시간을 한 파일에) + 역할 enum 4개 + 부품 ThemedText·ThemedImage·ThemedButton·ThemedIcon·UiPanelTransition(일시정지 중에도 같은 속도)
  - 글꼴: Oswald SemiBold·Noto Sans KR(OFL)·Material Symbols Outlined(Apache 2.0)를 Google 공식 저장소에서 받아 라이선스 파일과 함께 Art/Fonts에. Python 그림 도구가 없어 아이콘은 그림 파일 대신 글꼴 글자로(쓰는 29개만 고정 그림판). Oswald도 고정 그림판(앱에 글꼴 파일 안 들어감), Noto Sans KR은 한글을 위해 동적(앱 +5.5 MB, KI-039)
  - UiThemeSetup(Editor, 새, 메뉴 Set Up UI Theme): 글꼴·테마를 만들고 샘플 적용 — 상단 바(돈·시계·금·광석 아이콘, Oswald 숫자, 아래 노란 줄, 켜진 배속 버튼 노랑+어두운 글자, 일시정지 아이콘), 연료 탱크 창(테마 패널, 위 노란 줄, 제목·항목·값 글꼴, Buy·Upgrade 노란 주 버튼, 닫기 X 아이콘, 열기/닫기 전환). 두 번째 실행에서 바뀐 것 0
  - HudController: _theme이 있으면 배속 버튼 색·글자 색을 테마에서. FuelTankPanel: _transition이 있으면 전환으로 열고 닫음(IsOpen은 닫기 시작하면 바로 false)
  - Editor·EditMode 테스트 어셈블리에 TextMeshPro 참조 추가(Editor는 UGUI도)
  - 테스트(새): UiThemeTests(EditMode: 모든 색·명암 대비 4.5 이상·크기 순서·터치 96·전환 시간·글꼴에 영어/숫자/아이콘·Oswald→Noto 대체·고정/동적 방식·Noto 파일에 한글·라이선스 파일) / UiThemeSceneTests(PlayMode: 상단 바 아이콘·숫자 글꼴·색, 켜진 배속 버튼 노랑, 연료 창 테마·버튼 높이·닫기 아이콘, 일시정지 중 열기 0.3초 안에 다 보임·닫기 시작하면 누르기 막고 0.3초 안에 꺼짐)
  - 작업 중 테스트 실행 도구가 ProjectSettings/EditorSettings.asset의 플레이 모드 옵션(EnterPlayModeOptions 0→1)을 바꿔 놓아 원래 값으로 되돌림(커밋 안 함)
- 테스트 결과: 컴파일 오류 0 / EditMode 770/770 통과 / PlayMode 전체 299개 중 292 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) — 그 뒤 한글 글꼴 그림판을 2048→1024로 줄여 다시 만들고 EditMode 770/770, 관련 PlayMode 14/14(UiTheme·연료/장비 창·건물 창) 통과 / Android 빌드 step120.apk 오류 0(78.6 MB) / 실기기 Galaxy A52s(개발자 저장 백업 → 확인 → 되돌리고 파일 비교로 같음 확인): 새 상단 바·연료 탱크 창 모습, 연료 탱크 누르면 창 열림, 일시정지 중 X로 닫고 다시 열기 됨(시각 그대로), **30.0~30.1 FPS(3번 잼)**, 오류 로그 0
- 알려진 점: KI-039(앱 +5.5 MB), KI-040(다른 화면은 아직 예전 모습, 일시정지 아이콘은 속 빈 막대)
- 커밋: STEP 120 커밋(`git log --grep "STEP 120"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 121 메인 HUD 및 메뉴

## STEP 120 — 최종 UI 디자인 규격 (완료)
- 날짜: 2026-12-30
- 변경 내용: 개발자가 휴대폰에서 새 상단 바와 연료 탱크 창을 확인하고 "확인완료". ROADMAP 갱신
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: a2d47b4(구현), 이 기록 커밋
- 다음 작업: STEP 121 메인 HUD 및 메뉴 — 사전 분석 후 개발자 승인 대기

## STEP 121 — 메인 HUD 및 메뉴 (TEST_PENDING)
- 날짜: 2026-12-30
- 개발자 결정("추천대로", 계획 "확인완료"): 생산량은 상단 바 "오늘 만든 금" 칸, 랭킹 버튼은 STEP 138에서(ROADMAP 계획 변경 기록), Hire·Crew 버튼 그대로. 큰 창이 아래 버튼까지 덮어 이미 한 번에 하나만 열리므로 "열린 메뉴 버튼 노랑 표시"는 계획에서 뺌(계획 때 설명)
- 변경 내용:
  - 상단 바: 금 합계 오른쪽에 공장 아이콘 + "+12.30 g today"(통계의 오늘 금 — 금 가공 시설이 금고에 넣은 금, 자정에 0부터). HudController._todayText, HudFormat.TodayGoldText. 아이콘·칸은 가운데 빈칸에서 자리를 가져옴
  - 아래 메뉴 버튼 5개(Hire·Crew·Shop·Stats·Build): 테마 회색 버튼 + 아이콘(사람+·사람들·가게·막대그래프·공사) + Oswald 글자, 크기·자리·기능 그대로
  - 알림 3개(급여·운영비·건설): 테마 패널 + Oswald 글자, 글자 색은 각 알림이 정한 초록·노랑·빨강 그대로(ThemedText에 "색은 화면이 정함" 설정 추가). 습격 경고 띠는 빨강 바탕 + 경고 아이콘, 경비원 이동 띠는 패널 + 회색 Cancel
  - UiThemeSetup 확장. 한글 글꼴(Noto Sans KR)은 이제 미리 채우지 않음 — 빌드할 때마다 동적 글자가 비워져 파일이 매번 달라지던 것을 막음(테스트는 글꼴 파일에 영어·한글이 있는지로 바꿈)
  - 테스트: HudFormatTests에 오늘 금 글자, MainHudSceneTests(PlayMode 새: 오늘 금 표시·다음 날 0, 메뉴 버튼 5개 아이콘·테마·높이 96 이상·글자 위치, 버튼으로 다섯 창이 열림, 알림 색 유지·글꼴, 습격 띠 빨강·경고 아이콘·Cancel 회색)
  - UI_GUIDE 4.1~4.3(메뉴 버튼·상단 바·알림 규칙), KNOWN_ISSUES KI-040 갱신·KI-041(테스트 도구가 플레이 모드 옵션을 바꿔 놓음 — 이번에도 되돌림, 커밋 안 함)
- 테스트 결과: 컴파일 오류 0 / EditMode 771/771 통과 / PlayMode 전체 304개 중 297 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / Android 빌드 step121.apk 오류 0(78.6 MB) / 실기기 Galaxy A52s(개발자 저장 백업 → 확인 → 되돌리고 파일 비교로 같음 확인): 오늘 생산량 칸·아이콘 메뉴 버튼이 보임, Hire·Crew·Shop·Stats·Build 다섯 창이 모두 열리고 X로 닫힘, **30.1 FPS(3번 잼)**, 오류 로그 0
- 알려진 점: 큰 창 안쪽은 아직 예전 모습(KI-040 — STEP 122·123). 오늘 금 칸은 좁아서 글자가 조금 작게 줄어듦
- 커밋: STEP 121 커밋(`git log --grep "STEP 121"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 122 광부·장비·경영 상세 UI

## STEP 121 — 메인 HUD 및 메뉴 (완료)
- 날짜: 2026-12-30
- 변경 내용: 개발자가 휴대폰에서 새 상단 바(오늘 생산량)와 아이콘 메뉴 버튼을 확인하고 "확인완료". ROADMAP 갱신
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: 2deb62b(구현), 이 기록 커밋
- 다음 작업: STEP 122 광부·장비·경영 상세 UI — 사전 분석 후 개발자 승인 대기

## STEP 122-A — 광부 화면 상세 UI (TEST_PENDING)
- 날짜: 2026-12-30
- 개발자 결정("추천대로", 계획 "확인완료"): STEP 122를 122-A(광부)·122-B(장비·경영)로 나눔(ROADMAP 계획 변경 기록), Crew 목록 줄에 능력치 막대 4개 + 피로도 막대 + 위에 정렬 버튼, 막대 + 숫자 + 상태 색, Hire·Crew 두 버튼 그대로
- 변경 내용:
  - 공통 막대 부품 UiBar(바탕 회색, 채움은 테마 색 역할, 숫자 글자 선택, 같은 값이면 다시 그리지 않음). ThemedButton.SetRole(고른 정렬 버튼을 노랑으로)
  - 피로도 색은 게임 규칙 값을 그대로 씀: 50 미만 초록 → 50~79 노랑(일이 느려짐) → 80 이상 빨강(쉬러 감). 경험치 막대는 다음 숙련도 +1까지(1,000 XP마다), 더 자랄 수 없으면 가득 + "Max"(CrewFormat)
  - 채용 창: 테마 패널·노란 줄·제목·X 아이콘, 카드 바탕·능력치 막대 색·급여 초록, Hire 노란 주 버튼
  - Crew 창: 목록 위 정렬 버튼(Sort · Mining · Wage · Fatigue, 240 × 96 — 고른 것 노랑, 다시 누르면 고용 순서). 순서는 버튼을 누를 때·사람이 바뀔 때만 다시 정해 창이 열린 동안 줄이 움직이지 않음(CrewSort, 같으면 고용 순서). 목록 칸 548 × 148로 줄이고 줄마다 이름·하는 일 / 유형·채굴 / 능력치 막대 4개("STR 62") / 피로도 막대. 상세: 경험치 글자("XP 1,250 · 750 to +1 SKL") + 막대, 피로도 막대, 빨간 Fire, 확인 창은 빨간 Fire·회색 Cancel. 해고 후에는 예전 목록에서 바로 아래(없으면 위) 광부 선택(정렬되어 있어도)
  - 광부 선택 창: 테마, X 96, 줄마다 채굴 효율(운전원 자리는 기술력) 막대와 피로도 막대(색 규칙) — 지친 광부를 고르기 전에 보임
  - 창이 열려 있으면 개발용 버튼(Grid·Save·Load·New game)도 숨김 — 새 창 바탕이 살짝 투명해서 비쳐 보였음. 채용·Crew 창은 닫을 때 **자기가 숨긴 것만** 다시 켬(정식 빌드에서 꺼져 있던 개발용 버튼은 계속 꺼짐 — 휴대폰에서 확인)
  - WorkerUiSetup(Set Up UI Theme이 함께 실행, 다시 실행하면 바뀌는 것 0). 채용·고용·해고·배치 규칙과 숫자는 그대로
  - 테스트: CrewBarsTests(피로도 색 경계 49/50/79/80·규칙 카드와 일치, 경험치 막대·Max, 막대 부품), CrewSortTests(정렬 3가지·같으면 고용 순서·명부 그대로), WorkerUiSceneTests(PlayMode 새 7개: 세 창 테마·버튼 크기, 목록 막대·색, 정렬 버튼, 열린 동안 순서 고정·해고 후 선택, 상세 막대, 광부 선택 창 막대, 숨긴 버튼 복원). CrewPanelTests의 경험치 글자 기대값을 새 형식으로 고침
  - UI_GUIDE 4.4(막대·정렬 규칙), PROJECT_STRUCTURE, KNOWN_ISSUES KI-040 갱신
- 테스트 결과: 컴파일 오류 0 / EditMode 784/784 통과 / PlayMode 전체 311개 중 303 통과 · 실패 1 · 건너뜀 7(원래 수동 전용) — 실패 1개는 예전 CrewPanelTests가 "XP 0" 글자를 기대한 것(이번에 일부러 바꾼 글자), 기대값을 고친 뒤 관련 PlayMode 30개 다시 실행 30/30 통과 / Android 빌드 step122a.apk 오류 0(78.7 MB) / 실기기 Galaxy A52s(개발자 저장 백업 → 확인 → 되돌리고 파일 비교로 같음 확인): Crew 창 목록 막대·상세 막대가 실제 저장 값으로 보임, Fatigue 정렬 동작(71 → 62 → 61 → 39%), 채용 창 테마, 닫으면 메뉴 버튼만 돌아오고 개발용 버튼은 꺼진 채, **30.0~30.1 FPS(3번 잼)**, 오류 로그 0. 광부 선택 창은 에디터에서만 확인(휴대폰 미확인)
- 알려진 점: 작은 막대 글자(Small 22)는 칸이 좁아 조금 줄어듦. 채용·Crew 창은 아직 열기/닫기 전환 없음(KI-040). PC 에디터에서 화면을 확인하며 에디터용 저장(PC의 save.json)에 광부 4명이 생김 — 휴대폰 저장과는 무관
- 커밋: STEP 122-A 커밋(`git log --grep "STEP 122-A"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 122-B 장비·경영 화면

## STEP 122-A — 광부 화면 상세 UI (완료)
- 날짜: 2026-12-30
- 변경 내용: 개발자가 휴대폰에서 새 채용·Crew 창(막대·정렬)과 광부 선택 창을 확인하고 "확인완료". ROADMAP 갱신(STEP 122는 122-B가 남아 IN_PROGRESS)
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: bf0198a(구현), 이 기록 커밋
- 다음 작업: STEP 122-B 장비·경영 화면 — 계획 승인 대기

## STEP 122-B — 장비·경영 화면 상세 UI (TEST_PENDING)
- 날짜: 2026-12-30
- 개발자 결정(계획 "확인완료"): 연료 막대 50% 이상 초록·20~49% 노랑·20% 미만 빨강, 내구도 막대 60 이상 초록·30~59 노랑·30 미만 빨강(30 = 정비 규칙의 고장 위험선), 새 병목 → Stats 버튼 빨간 "!" + 한 줄 알림(같은 병목은 끝난 뒤 1시간 안에 다시 알리지 않음), 연료 없음 → 빨간 한 줄 알림(누르면 그 장비 창), 광맥 창 작은 X(58)는 크기 그대로
- 변경 내용:
  - 상점 창: 테마 패널·제목·X 아이콘, 카드 바탕, Buy 노란 주 버튼
  - 통계 창: 글꼴·색만 테마로(표·병목 내용은 그대로)
  - 장비 정보 창: 제목·X·행 이름 흐린 글자, Refuel·Repair·Upgrade 노랑, Release·Pick·Drive 회색. 연료·적재(트럭만, 노랑)·내구도 행에 막대(EquipmentInfoFormat의 색 규칙 — 내구도 기준은 정비 규칙 값을 그대로 읽음)
  - 광맥 정보 창: 남은 양 막대(처음 매장량 대비), Assign 노랑·Stop 회색. 굴착기 Send 버튼이 예전 코드에서 매 프레임 어두운 초록으로 다시 칠해져 글자가 안 보이던 것을 고침 — 테마 버튼이면 Send 노랑·Recall 빨강(VeinExcavatorView)
  - 알림(KI-035 해결): AlertNotice(HUD) — 게임 1분마다 병목을 확인해 새 병목이면 한 줄 알림(Panel 바탕 + 노란 글자, "Bottleneck: Hauling — Ore waits in storage: add trucks or drivers")과 Stats 버튼 빨간 "!"(Stats 창을 열거나 병목이 풀리면 사라짐, BottleneckAlert 규칙). 장비가 연료가 떨어져 멈추면 빨간 알림 "Basic Dump Truck is out of fuel — tap to refuel", 누르면 그 장비가 선택되어 창이 열림. 6초 뒤 사라지고 다른 알림 위(y 328)에 뜸
  - 상점·통계 창도 열린 동안 개발용 버튼을 숨기고 닫을 때 자기가 숨긴 것만 다시 켬
  - ManagementUiSetup(Set Up UI Theme이 함께 실행, 다시 실행하면 바뀌는 것 0). 가격·연료·수리 규칙·병목 계산·버튼 기능은 그대로
  - 테스트: ManagementUiTests(EditMode 새 8개: 연료 색 19/20/49/50, 내구도 색 29/30/59/60·규칙 값 30, Fill, 병목 알림 — 새 병목·같은 것·1시간 안·다른 병목·표시 지움, 문구), ManagementUiSceneTests(PlayMode 새 7개: 네 창 테마·버튼 색, 트럭 창 막대 3개와 색 변화, 굴착기 창 적재 막대 없음, 광맥 남은 양 막대·Send 노랑, 병목 알림과 "!" → Stats 열면 사라짐, 연료 없음 빨간 알림 → 누르면 장비 창, 상점·통계 창 버튼 복원)
  - UI_GUIDE 4.5(장비 막대 색·알림 규칙), PROJECT_STRUCTURE, KNOWN_ISSUES(KI-035 해결, KI-040 갱신 — 남은 것은 건설·건물·습격 결과 창, KI-042 광맥 창 작은 X 버튼)
- 테스트 결과: 컴파일 오류 0 / EditMode 792/792 통과 / PlayMode 전체 318개 중 311 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / Android 빌드 step122b.apk 오류 0(78.7 MB) / 실기기 Galaxy A52s(개발자 저장 백업 → 확인 → 되돌리고 파일 비교로 같음): 켜자마자 Stats에 빨간 "!"(원광석 저장소 가득 → 운반 병목), Stats 창을 열면 "!" 사라짐, 상점 창 테마, 광맥 창 남은 양 막대(676/800 t)·Send 노랑, 트럭을 사서 장비 창 연료·적재·내구도 막대 확인, 닫은 뒤 개발용 버튼 계속 꺼짐, 30.1/30.1/30.1 FPS, 오류 로그 0
- 미실행: 휴대폰에서 실제로 연료가 떨어지는 장면(에디터·자동 테스트로만 확인). 휴대폰 병목 알림 글 한 줄은 켠 직후 6초 안에 지나가 화면으로는 "!"만 확인
- 알려진 점: 알림 글은 화면 가운데 아래쪽(메뉴 위)에 떠서 잠깐 지도를 가림(6초). 에디터 확인 중 PC 에디터 저장에 트럭 1대가 생김 — 휴대폰 저장과는 무관
- 커밋: STEP 122-B 커밋(`git log --grep "STEP 122-B"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 122 완료 처리 → STEP 123 건설·전투 UI

## STEP 122-B — 장비·경영 화면 상세 UI (완료) · STEP 122 완료
- 날짜: 2026-12-30
- 변경 내용: 개발자가 휴대폰에서 새 상점·통계·장비·광맥 창과 병목 "!" 표시를 확인하고 "확인완료". 122-A와 함께 STEP 122 COMPLETED. ROADMAP 갱신
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: 721cfbf(구현), 이 기록 커밋
- 다음 작업: STEP 123 건설 및 전투 UI — 사전 분석 후 개발자 승인 대기

## STEP 123-A — 건설 화면 UI (TEST_PENDING)
- 날짜: 2026-12-30
- 개발자 결정("추천대로", 계획 "확인완료"): STEP 123을 123-A(건설 화면)·123-B(전투·시설 화면)로 나눔(ROADMAP 계획 변경 기록), 생산 알림은 창 아래에 그림, 123-B에서 금 창고 채움 막대(80% 미만 초록·80~99% 노랑·가득 빨강)와 경비원 체력 막대(60% 이상 초록·30~59% 노랑·30% 미만 빨강)
- 변경 내용:
  - 건설 메뉴: 큰 창 모양(패널·노란 줄·제목·X 아이콘), 건물 카드 바탕·이름 Oswald·정보 흐린 글자, Place 노란 주 버튼(높이 80 → 96)
  - 설치 중 버튼 줄: Build 노랑(놓을 수 없으면 흐림), Rotate·Cancel 회색, 뒤에 반투명 띠(누름은 받지 않아 지도 끌기 그대로). 안내 글은 굵은 글꼴, 놓을 수 있으면 테마 초록·없으면 테마 빨강. 개발 중 글 "Build (STEP 094)" → "Build"(설치할 때는 원래대로 가격 표시)
  - 건물 창: 테마 패널·제목·X, Upgrade 노랑, Move 회색, Demolish·확인 Demolish 빨강, Keep 회색, 상태 글 초록/흐림
  - 건설 메뉴가 열린 동안과 건물을 놓는 동안 개발용 버튼(New game·Save·Load·Grid) 숨김, 끝나면 숨긴 것만 다시 켬
  - 병목·연료 알림을 모든 창 아래로 옮김(122-B에서 알림이 열린 창 위에 겹치던 것 해결) — 알림이 뜰 때도 더 이상 맨 위로 올라가지 않음
  - ConstructionUiSetup(Set Up UI Theme이 함께 실행, 다시 실행하면 바뀌는 것 0). 가격·설치 조건·회전·이동/철거 규칙·업그레이드 효과·미리보기 상자 색은 그대로
  - 테스트: ConstructionUiSceneTests(PlayMode 새 5개: 두 창 테마·버튼 색·띠는 누름 안 받음·"Build" 글, 터치 크기 96 이상, 안내 글 초록/빨강, 숨긴 버튼만 복원, 알림이 모든 창 아래)
  - UI_GUIDE 4.5(알림 순서)·4.6(건설 화면), PROJECT_STRUCTURE, KNOWN_ISSUES(KI-040 갱신 — 남은 것은 123-B 창들, KI-043 자정 타이밍 테스트)
- 테스트 결과: 컴파일 오류 0 / EditMode 792/792 통과 / PlayMode 전체 323개 중 315 통과 · 실패 1 · 건너뜀 7(원래 수동 전용) — 실패 1개는 UpgradeSceneTests의 반복 건설 테스트가 도중에 게임 자정을 넘어 하루 운영비 $65가 빠진 것(이번 변경과 무관, 그 테스트 묶음만 다시 돌려 6/6 통과, KI-043) / Android 빌드 step123a.apk 오류 0(78.7 MB) / 실기기 Galaxy A52s(개발자 저장 백업 → 확인 → 되돌리고 파일 비교로 같음): 건설 메뉴 테마·Place 96, 경비 초소 미리보기 빨간 안내("the truck road is in the way") → 빈 땅으로 끌면 초록 안내·밝은 Build, Cancel 후 개발용 버튼 계속 꺼짐, 원광석 저장소 건물 창(노란 Upgrade·회색 Move·빨간 Demolish), 30.1/30.1/30.1 FPS, 오류 로그 0
- 미실행: 휴대폰에서 실제로 짓기·옮기기·철거 확인 창(자동 테스트와 기존 테스트로 기능 확인, 확인 창 버튼 색은 장면 테스트로만)
- 알려진 점: 시작 건물은 옮기기·철거가 안 돼서 건물 창의 Move·Demolish가 흐리게 보임(원래 규칙). 창 바탕이 살짝 투명해 카드 사이 틈으로 뒤의 알림 색이 희미하게 비칠 수 있음
- 커밋: STEP 123-A 커밋(`git log --grep "STEP 123-A"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 123-B 전투·시설 화면

## STEP 123-A — 건설 화면 UI (완료)
- 날짜: 2026-12-30
- 변경 내용: 개발자가 휴대폰에서 새 건설 메뉴·설치 버튼 줄·건물 창을 확인하고 "확인완료". ROADMAP 갱신(STEP 123은 123-B가 남아 IN_PROGRESS)
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: eabbeb6(구현), 이 기록 커밋
- 다음 작업: STEP 123-B 전투·시설 화면 — 계획 승인 대기

## STEP 123-B — 전투·시설 화면 UI (TEST_PENDING)
- 날짜: 2026-12-30
- 개발자 결정(계획 "확인완료"): 금 창고·분쇄기 저장 막대 80% 미만 초록·80~99% 노랑·가득 빨강, 경비원 체력 막대 60% 이상 초록·30~59% 노랑·30% 미만 빨강, 고른 경비 명령만 노랑
- 변경 내용:
  - 경비 초소 창: 테마 정보 창(패널·노란 줄·제목·X), 임금을 경비원 수 줄 오른쪽에 함께 써서 줄 하나를 줄임, 경비원 줄마다 얇은 체력 막대, Fire 빨강 110 × 64(96 × 52에서 키움, 이름이 길어도 줄어들지 않음), Hire 노랑, 확인 Fire 빨강·Keep 회색, 명령 버튼은 고른 것만 노랑·나머지 회색(예전 그림 색칠 대신 테마 버튼 역할). 경비원 4명일 때 창이 메뉴 버튼과 6픽셀 겹쳐서 힌트 줄(54 → 40)과 아래 여백을 줄여 메뉴 위에서 끝나게 함
  - 금 창고 창: 테마, 채움 막대 80/100 색, Sell·Sell all·Repair·Upgrade 노랑, 상태·문 글 테마 초록/빨강
  - 분쇄기 창: 테마, 투입구·결과물 막대(같은 색 규칙), 켜기/끄기·자동 요청 회색 96 높이(72에서), 운송 요청 Priority·Cancel 140 × 64(120 × 58에서). 요청 3개일 때 창이 화면 아래로 18픽셀 나가서 요청 줄 높이를 72가 아닌 64로 하고 아래 여백을 줄임(계획의 72에서 바뀐 점)
  - 금 공장 창: 테마, 켜기/끄기 회색, Upgrade 노랑, 상태 글 테마 색
  - 습격 결과 창: 테마, OK 노랑, 숫자만 색(잡은 수·되찾은 금 초록 / 도망친 수·도둑맞은 금·잃은 금 빨강, 0이면 색 없음). 문장은 그대로
  - FacilityUiSetup(Set Up UI Theme이 함께 실행, 다시 실행하면 바뀌는 것 0), StorageFormat(막대 색), GuardFormat.HealthColor·HealthFill, RaidFormat.ResultBody(색 넣는 판). 가격·규칙·버튼 기능은 그대로
  - 테스트: FacilityUiTests(EditMode 새 4개: 저장 막대 색 79/80/99/100·용량 0, 체력 색 29/30/59/60·최대 0, 체력 채움, 습격 결과 색과 같은 문장), FacilityUiSceneTests(PlayMode 새 6개: 다섯 창 테마·버튼 색, 고른 명령만 노랑, 경비 4명 메뉴 위·체력 막대 색·Fire 크기, 금 창고 막대 색 변화, 분쇄기 막대·버튼 크기·요청 3개 화면 안, 습격 결과 색). 기존 GuardCommandSceneTests(그림 색 → 버튼 역할로 확인)·RaidSceneTests(색 태그를 빼고 문장 비교) 수정
  - UI_GUIDE 4.7, PROJECT_STRUCTURE, KNOWN_ISSUES(KI-040 해결 — 남은 전환·아이콘 모양만 모바일 완성도 단계로)
- 테스트 결과: 컴파일 오류 0 / EditMode 796/796 통과 / PlayMode 전체 329개 중 322 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / Android 빌드 step123b.apk 오류 0(78.7 MB) / 실기기 Galaxy A52s(개발자 저장 백업 → 확인 → 되돌리고 파일 비교로 같음): 분쇄기 창(요청 2개, 노란 "Waiting", 큰 버튼), 금 공장 창, 금 창고 창(빈 막대·흐린 노란 Sell 버튼·초록 문 글), 경비 초소 창(경비원 2명 초록 체력 막대·빨간 Fire·노란 Auto → Retreat 누르면 Retreat만 노랑), 30.0/30.0/30.0 FPS, 오류 로그 0
- 미실행: 휴대폰에서 경비원 4명·습격 결과 창·가득 찬 창고(장면 테스트와 에디터 화면으로만 확인 — 휴대폰 저장을 바꾸지 않으려고)
- 알려진 점: 휴대폰에서 지도를 한 번 끌었을 때 끝난 뒤 금 창고 창이 열린 적이 있음(1번, 다시 끌었을 때는 안 생김). 원인 미확인, 이번 변경과 관계있는지 모름 — 다시 나타나면 조사
- 커밋: STEP 123-B 커밋(`git log --grep "STEP 123-B"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 123 COMPLETED, 다음 STEP 124 게임 시각 효과

## STEP 123-B — 전투·시설 화면 UI (완료) · STEP 123 완료
- 날짜: 2026-12-30
- 변경 내용: 개발자가 새 경비 초소·금 창고·분쇄기·금 공장·습격 결과 창을 확인하고 "확인완료". 123-A와 함께 STEP 123 COMPLETED. ROADMAP 갱신
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: 2c180be(구현), 이 기록 커밋
- 다음 작업: STEP 124 게임 시각 효과 — 사전 분석 후 개발자 승인 대기

## STEP 124-A — 효과 풀·품질 옵션·생산 효과 (TEST_PENDING)
- 날짜: 2026-12-30
- 개발자 결정("추천대로", 계획 "시작해"): STEP 124를 124-A(공통 장치 + 생산 효과)·124-B(금 판매·건설·전투 효과)로 나눔(ROADMAP 계획 변경 기록), 효과는 Unity 기본 입자 기능(Particle System)으로 직접 만듦, 품질 버튼은 통계 창 아래
- 변경 내용:
  - 효과 4종(프리팹 `Prefabs/Effects/FX_*`, 재질 `Art/Materials/Effects/M_EffectParticle`): 채굴 먼지(광맥을 캐는 동안 계속, 밝은 흙색), 원광석 조각(트럭이 싣기·내리기를 시작할 때 한 번 약 20개), 분쇄 먼지(분쇄기가 돌아가는 동안 계속, 회색), 금 반짝임(금이 만들어질 때 한 번 약 15개)
  - GameEffects(장면의 "Effects" 물체): 게임 상태를 읽기만 함(생산량·속도·가격·저장 파일 그대로). 게임이 멈추면 효과도 멈추고 2배·3배 속도면 빨라짐
  - 효과 풀 EffectPool: 종류마다 최대 8개를 만들어 다시 씀, 모두 쓰는 중이면 가장 오래된 것을 다시 씀
  - 품질 High / Low / Off(EffectQuality·EffectRules·EffectSettings): 기기 설정(PlayerPrefs)에 저장, 저장 파일과는 별개, 처음은 High. Low는 터지는 효과 개수 절반·계속 나오는 먼지 끔, Off는 생산 효과 없음
  - 통계 창 오른쪽 아래 "Effects: High" 버튼(회색, 높이 96): 누를 때마다 High → Low → Off → High
  - EffectsSetup(메뉴 Tools/Gold Mine Frontier/Set Up Effects, 다시 실행하면 바뀌는 것 0)
  - 테스트: EffectsTests(EditMode 새 5개: 개수 High/Low/Off, 먼지는 High만, 버튼 순서와 글, 선택 기억·처음 High, 풀 재사용·최대·가장 오래된 것), EffectsSceneTests(PlayMode 새 6개: 장면 연결·아무것도 안 할 때 효과 없음, 광부가 캐면 먼지, 분쇄기 따라 먼지, 트럭 적재 시작에 조각, 금 생산에 반짝임·Low 절반·Off 없음, 통계 버튼 순서·기억)
  - ART_GUIDE 2.1 시각 효과 규칙, PROJECT_STRUCTURE
- 테스트 결과: 컴파일 오류 0 / EditMode 801/801 통과 / PlayMode 전체 335개 중 328 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / Android 빌드 step124a.apk 오류 0(79.3 MB) / 실기기 Galaxy A52s(개발자 저장 백업 → 확인 → 되돌리고 파일 비교로 같음): 휴대폰 저장은 원광석 저장소가 가득(200/200)이라 처음엔 아무것도 돌지 않아 효과 없음(맞는 동작). 확인을 위해 덤프트럭을 사고 일꾼 1명을 고용해 운전·자동 운반을 켬 → 광맥 채굴 먼지, 분쇄 먼지, 금 공장 금 반짝임이 보임. 통계 창 버튼 High → Low → Off → High. Off에서 같은 장면(트럭 내림·금 생산)에 효과 없음. FPS High 30.1/30.0/30.1, Off 30.0/30.1/30.0. 오류 로그 0. 효과 설정은 High로 되돌려 둠
- 미실행: 휴대폰 사진으로 원광석 조각 장면 잡기(조각이 1초 안에 사라지고 사진 간격이 약 1.6초라 못 찍음 — 에디터 화면과 장면 테스트로 확인)
- 알려진 점: 분쇄기는 10 t씩 빨리 처리하고 다음 트럭을 기다려서 분쇄 먼지가 잠깐씩만 보임(실제 작동 시간과 같음)
- 커밋: STEP 124-A 커밋(`git log --grep "STEP 124-A"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 124-B 금 판매·건설·전투 효과

## STEP 124-A — 효과 풀·품질 옵션·생산 효과 (완료)
- 날짜: 2026-12-30
- 변경 내용: 개발자가 채굴 먼지·원광석 조각·분쇄 먼지·금 반짝임과 통계 창 Effects 버튼을 확인하고 "확인완료". ROADMAP 갱신(STEP 124는 124-B가 남아 IN_PROGRESS)
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: 8861930(구현), 이 기록 커밋
- 다음 작업: STEP 124-B 금 판매·건설·전투 효과 — 계획 승인 대기

## STEP 124-B — 금 판매 글자·건설 먼지·전투 효과 (TEST_PENDING)
- 날짜: 2026-12-30
- 변경 내용:
  - 금을 팔면 금 창고 위에 초록 "+$6,000" 글자가 1.2초 동안 떠올랐다가 사라짐(테마 돈 색, Oswald 64). 효과 품질 Off에서도 보임. 돈이 나가는 거래·환불에는 안 보임
  - 건물을 짓기·옮기기·업그레이드하면 건물 둘레에 흙먼지(FX_BuildDust), 철거하면 흙먼지에 돌 조각(원광석 조각 효과 재사용)이 더해짐
  - 경비원·도둑이 맞으면 맞은 자리에 불꽃 약 8개(FX_HitSpark), 쓰러지면 발밑에 흙먼지 약 10개
  - 124-A의 효과 풀(종류마다 최대 8개)과 품질 규칙을 그대로 씀: Low는 개수 절반, Off는 +$ 글자만 남기고 모두 끔
  - ActionEffects(장면 "Effects" 물체)·FloatingText(떠오르는 글자) 새로 만듦, EffectRules에 금 판매 판단·글자 추가. 게임 상태를 읽기만 함(돈·건설·전투·저장 파일 그대로)
  - 글자 층 EffectTextLayer는 HUD 맨 위에 있고 터치를 막지 않음
  - EffectsSetup이 새 효과 2개와 장면 연결을 만듦(다시 실행하면 바뀌는 것 0)
  - 테스트: ActionEffectsTests(EditMode 새 4개: +$ 글자와 쉼표, 돈이 들어오는 금 판매에만 글자, 글자는 0.6까지 그대로였다가 사라짐, 품질별 개수), ActionEffectsSceneTests(PlayMode 새 4개: 연결·글자 층 맨 위·터치 안 막음, 금 판매에 창고 위 글자·Off에서도, 짓기·철거에 먼지·Off 없음·지불에는 글자 없음, 맞으면 불꽃·쓰러지면 먼지·Low 절반·Off 없음)
  - ART_GUIDE 2.1, PROJECT_STRUCTURE
- 테스트 결과: 컴파일 오류 0 / EditMode 805/805 통과 / PlayMode 전체 339개 중 332 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / Android 빌드 step124b.apk 오류 0 / 실기기 Galaxy A52s(개발자 저장 백업 → 확인 → 되돌리고 파일 비교로 같음): 연료 탱크를 지으면 건물 둘레 흙먼지, 철거하면 먼지가 보임. 트럭·일꾼으로 금을 만든 뒤 금 창고에서 100 g 판매 → 창고 위에 "+$6,000" 보임(보통 속도). 우연히 도둑 습격이 와서 2명 모두 잡힘(오류 없음). FPS 30.1, 오류 로그 0
- 미실행: 휴대폰 사진으로 맞을 때 불꽃·쓰러질 때 먼지 잡기(습격이 3배 속도로 기다리는 동안 끝나 사진 없음 — 에디터 화면과 장면 테스트로 확인)
- 알려진 점: 금 창고가 화면 위쪽 끝에 있으면 글자가 위쪽 막대 아래 끝에 조금 겹침(화면 밖으로 나가지 않게 위 10%에서 멈춤)
- 기타: 첫 휴대폰 확인 중 다른 사람이 휴대폰을 쓰고 있어 바로 멈추고 개발자에게 알림. 개발자가 다 썼다고 해서 저장을 백업본으로 되돌리고(파일 비교로 같음) 다시 확인함
- 커밋: STEP 124-B 커밋(`git log --grep "STEP 124-B"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 124 완료 기록, STEP 125 소리

## STEP 124-B — 금 판매 글자·건설 먼지·전투 효과 (완료) · STEP 124 완료
- 날짜: 2026-12-30
- 변경 내용: 개발자가 금 판매 "+$" 글자와 건설·철거 먼지를 확인하고 "확인완료". STEP 124(124-A·124-B) COMPLETED, ROADMAP 갱신
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: d69d2ed(구현), 이 기록 커밋
- 다음 작업: STEP 125 사운드 및 배경 음악 — 계획 승인 대기

## STEP 125-A — 소리 시스템·음량 설정·버튼·습격·총소리·배경 음악 (TEST_PENDING)
- 날짜: 2026-12-30
- 변경 내용:
  - 소리 파일 6개(모두 CC0 — 누구나 자유롭게, 상업적 사용 가능, 출처 표기 필요 없음, 비용 0원): 버튼 딸깍(Kenney Interface Sounds), 습격 예고 종·습격 경보·소총·권총·배경 음악 "Desert Settlement"(5분 기타 곡)(OpenGameArt). 총소리는 여러 발이 든 파일에서 첫 발만 잘라냄. 파일마다 출처 주소·라이선스·받은 날을 DEPENDENCIES.md 4절에 적음. 개발자가 내려받을 것 없음
  - GameAudio(장면 Audio 물체, 게임을 읽기만 함): 습격 예고 → 종, 습격 시작 → 경보, 경비원이 쏘면 소총·도둑이 쏘면 권총(총구 불꽃과 같은 순간), 배경 음악 반복. 같은 소리 동시 개수 총 4·버튼 3·습격 1, 세상 소리 원천 10개
  - 일시정지면 총·습격 소리만 멈추고 버튼·음악은 계속, 2배·3배 속도에도 소리 높이 그대로
  - ClickSound: 장면의 모든 버튼(119개)에 붙음, 누를 수 있는 버튼만 딸깍
  - 통계 창 오른쪽 아래 Effects 왼쪽에 "Sound: 100%"·"Music: 100%"(회색, 높이 96), 누를 때마다 100 → 50 → 0 → 100%, 폰에 기억(저장 파일과 별개)
  - AudioSetup(메뉴 Tools/Gold Mine Frontier/Set Up Audio, 다시 실행하면 바뀌는 것 0): 짧은 소리 모노·풀어 둠, 음악 흘려 읽기
  - 테스트: AudioTests(EditMode 새 5개), AudioSceneTests(PlayMode 새 6개)
  - ART_GUIDE 2.2 소리 규칙, DEPENDENCIES, PROJECT_STRUCTURE
- 테스트 결과: 컴파일 오류 0 / EditMode 810/810 통과 / PlayMode 전체 345개 중 338 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / Android 빌드 step125a.apk 오류 0(82.6 MB, 음악 때문에 약 3.3 MB 늘어남) / 실기기 Galaxy A52s(개발자 저장 백업 → 확인 → 되돌리고 파일 비교로 같음): 게임이 소리를 내는 중으로 폰에 보고됨(미디어 음량 7/15, 무음 아님), 통계 창 Music·Sound 버튼 100 → 50 → 0 → 100%, FPS 30.0/30.0/30.1, 오류 로그 0
- 테스트 중 고친 것: 처음 고른 버튼 소리(click_002)가 0.01초뿐이라 0.1초짜리(click_001)로 바꿈. 세상 소리 원천이 8개라 총 8발과 경보가 겹치면 경보가 안 날 수 있어 10개로 늘림(EditMode 테스트가 찾음)
- 미실행: 귀로 듣는 확인(Claude는 소리를 들을 수 없음 — 개발자가 직접 들어 봐야 함), 휴대폰에서 실제 습격 중 총소리
- 커밋: STEP 125-A 커밋(`git log --grep "STEP 125-A"`), GitHub push
- 다음 작업: 개발자가 소리를 들어 보고 확인 후 STEP 125-B 기계·채굴 소리

## STEP 125-A — 소리 시스템·음량·버튼·습격·총소리·배경 음악 (완료)
- 날짜: 2026-12-30
- 변경 내용: 개발자가 소리를 들어 보고 "확인완료". ROADMAP 갱신(STEP 125는 125-B가 남아 IN_PROGRESS)
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: 8d0fa8d(구현), 이 기록 커밋
- 다음 작업: STEP 125-B 기계·채굴 소리 — 계획 승인 대기

## STEP 125-B — 기계·채굴 소리 (TEST_PENDING)
- 날짜: 2026-12-30
- 변경 내용:
  - 반복 소리 파일 4개(모두 CC0 — 누구나 자유롭게, 상업적 사용 가능, 출처 표기 필요 없음, 비용 0원, OpenGameArt): 트럭 엔진(car_engine_loop_1), 굴착기(pump_01), 분쇄기(machine_08), 곡괭이(mining_1 — 모노로 바꾸고 끝 0.5초를 처음과 겹쳐 이음매 없이 20.4초 반복). 출처·라이선스·받은 날은 DEPENDENCIES.md 4절
  - MachineAudio(장면 Audio 물체, 게임을 읽기만 함): 일꾼이 캐는 광맥 → 곡괭이, 일하는 굴착기 → 굴착기 소리, 달리는 트럭 → 엔진, 돌아가는 분쇄기 → 분쇄기 소리. 1초마다 다시 찾음
  - 화면 가운데에서 15 m까지 크게, 60 m에서 0이 되도록 점점 작게, 화면 왼쪽·오른쪽에 있으면 그쪽 귀로(최대 60%). 가장 가까운 6개만 동시에 남. 같은 소리가 겹쳐 똑같이 들리지 않게 시작 위치를 무작위로
  - 일시정지면 멈춤, Sound 0%면 모두 끔, 기계가 없어지거나 일을 멈추면 그 소리도 멈춤
  - AudioSetup: 반복 소리는 모노·압축된 채로 메모리에 둠(다시 실행하면 바뀌는 것 0)
  - 테스트: AudioTests(EditMode 새 3개: 거리별 음량, 좌우 위치, 가까운 6개만), MachineAudioSceneTests(PlayMode 새 6개: 연결·조용함, 곡괭이, 분쇄기와 거리, 트럭 엔진은 달릴 때만, 굴착기 일할 때·돌려보내면 멈춤, 일시정지)
  - ART_GUIDE 2.2, DEPENDENCIES, PROJECT_STRUCTURE
- 테스트 결과: 컴파일 오류 0 / EditMode 813/813 통과 / PlayMode 전체 351개 중 344 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / Android 빌드 step125b.apk 오류 0(82.9 MB) / 실기기 Galaxy A52s(개발자 저장 백업 → 확인 → 되돌리고 파일 비교로 같음): 트럭 구매·일꾼 고용·운전자 지정·자동 운반 → 트럭이 달리고 광맥 채굴(금 0 → 50.21 g), 게임이 소리를 내는 중으로 폰에 보고됨, FPS 30.1/30.0/30.1, 오류 로그 0
- 테스트 중 고친 것: 없어진 기계의 소리가 자리를 계속 차지하지 않게 멈추도록 함. 장면 테스트가 광맥을 이전 번호로 찾다 실패해서 광맥 이름(test_a)으로 찾게 고침
- 미실행: 귀로 듣는 확인(Claude는 소리를 들을 수 없음 — 개발자가 직접 들어 봐야 함). 확인 때 폰 미디어 음량이 1/15로 매우 작았음
- 커밋: STEP 125-B 커밋(`git log --grep "STEP 125-B"`), GitHub push
- 다음 작업: 개발자가 소리를 들어 보고 확인 후 STEP 125 완료 기록, STEP 126

## STEP 125-B — 기계·채굴 소리 (완료) · STEP 125 완료
- 날짜: 2026-12-30
- 변경 내용: 개발자가 처음 들었을 때 배경 음악만 들렸다고 함 → 원인 확인: 개발자 저장에 트럭·굴착기가 없고 광석 저장소가 200/200 t로 꽉 차서 일하는 것이 없었음(고장 아님, 배경 음악은 원래 거리와 상관없이 같은 크기). 버튼 딸깍 소리는 들림을 확인. 트럭을 사고 운전자를 붙여 자동 운반을 켜고 다시 들은 뒤 "확인완료". STEP 125(125-A·125-B) COMPLETED, ROADMAP 갱신
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: 791641c(구현), 이 기록 커밋
- 다음 작업: STEP 126 튜토리얼 및 다국어 — 계획 승인 대기

## STEP 126-A — 튜토리얼 (TEST_PENDING)
- 날짜: 2026-12-30
- 개발자 결정("추천대로"): 직접 해 보며 넘어가는 안내 상자 + 버튼 반짝임, 이미 한 단계는 게임 상태를 보고 건너뜀, 언어는 폰 언어를 따르고 통계 창에서 바꿈(126-B), 한글은 자주 쓰는 2,350자 고정 그림판(126-B)
- 변경 내용:
  - 튜토리얼 8단계(영어): 광부 고용 → 광맥 배정 → 첫 광석 → 첫 운송(트럭 사기·운전자·Auto haul) → 첫 금 → 첫 판매 → 첫 건설 → 첫 습격(경비원 안내)
  - TutorialGuide(장면 HUD/SafeArea/Tutorial, 게임을 읽기만 함): 위쪽 막대 아래 왼쪽 상자에 "1 / 8"·문장·닫기 X, Hire·Shop·Build 버튼에 노란 틀이 천천히 반짝임. 0.5초마다 게임을 보고(일꾼 수·광맥 배정·광맥 생산량·찧은 광석과 금 재고·오늘과 어제 운송량·금 생산량), 금 판매·건설·습격 끝은 이벤트로 앎. 한 단계를 끝내면 1.5초 "Done!"
  - 1~6단계는 한 줄: 뒤 단계를 하면 앞 단계도 끝난 것으로 봄(오래된 저장은 한 데까지 건너뜀). 건설·습격은 따로
  - 닫으면 안 나옴 → 통계 창 맨 아래 "Tutorial: On / Off / Done" 버튼으로 다시 켬. 큰 창(Hire·Crew·Shop·Build·Stats)이 열리면 상자를 숨김(창이 살짝 비쳐 겹쳐 보이므로). 닫기 버튼 말고는 터치를 막지 않음
  - 진행은 저장 파일에 함께(tutorial.progress: 끝낸 단계·닫음). 새 게임이면 처음부터, 이 단계 전 저장은 1단계부터 시작해 게임 상태로 건너뜀
  - TutorialSetup(메뉴 Tools/Gold Mine Frontier/Set Up Tutorial, 다시 실행하면 바뀌는 것 0)
  - 테스트: TutorialTests(EditMode 새 4개), TutorialSceneTests(PlayMode 새 4개), SaveIntegrationSceneTests 저장 목록 19 → 20개
  - UI_GUIDE 4.8, PROJECT_STRUCTURE
- 테스트 결과: 컴파일 오류 0 / EditMode 817/817 통과 / PlayMode 전체 355개 중 347 통과 · 실패 1 · 건너뜀 7(원래 수동 전용) — 실패 1은 저장 목록 개수 테스트(19개를 기대, 튜토리얼이 더해져 20개)라 테스트의 목록을 고치고 그 테스트 묶음과 튜토리얼 테스트를 다시 돌려 8/8 통과(전체를 다시 돌리지는 않음) / Android 빌드 step126a.apk 오류 0(82.9 MB) / 실기기 Galaxy A52s(개발자 허락을 받고 뒤에 켜져 있던 게임을 끔, 저장 백업 → 확인 → 되돌리고 파일 비교로 같음): 개발자 저장(11일차, 금 있음)에서 "6 / 8 Tap the gold vault and sell your gold."부터 나옴, 100 g 팔자 "Done!" → "7 / 8" + Build 버튼 노란 틀, 통계 창이 열리면 상자 숨김, Tutorial: Off → 상자 없음 → On → 다시 보임, X로 닫힘, FPS 30.0/30.0/30.1, 오류 로그 0
- 테스트 중 고친 것: 처음에는 금 생산을 오늘·어제 통계로만 봐서, 금이 이미 창고에 있는 저장이 "첫 금 기다리기"에 멈춤 → 금·찧은 광석 재고도 봄. 창이 살짝 비쳐 상자가 통계 창 뒤로 보임 → 큰 창이 열리면 숨김
- 미실행: 처음 하는 사람처럼 새 게임에서 1~8단계를 차례로 따라 해 보는 확인(개발자 확인 필요), 실제 습격으로 8단계 끝내기(장면 테스트로만 확인)
- 커밋: STEP 126-A 커밋(`git log --grep "STEP 126-A"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 126-B 한국어

## STEP 126-A — 튜토리얼 (완료)
- 날짜: 2026-12-31
- 변경 내용: 개발자가 휴대폰에서 튜토리얼을 확인하고 "확인완료". ROADMAP 갱신(STEP 126은 126-B가 남아 IN_PROGRESS)
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: 9b2ab43(구현), 이 기록 커밋
- 다음 작업: STEP 126-B 한국어 — 계획 승인 대기

## STEP 126-B1 — 한국어 1부: 언어 기능·고정 글자·한글 글꼴 (TEST_PENDING)
- 날짜: 2026-12-31
- 개발자 결정: 계획 승인("시작해") — 126-B를 B1(언어 기능·장면 고정 글자·위쪽 막대·튜토리얼·데이터 이름·한글 고정 글꼴·언어 버튼)과 B2(코드가 만드는 문장 약 400개·길이 맞춤)로 나눔
- 변경 내용:
  - 언어 기능(UI/Localization): GameLanguage(English·Korean), LanguageSettings(처음엔 폰 언어 — 한국어 폰이면 한국어, 나머지 영어. 바꾸면 폰의 설정 settings.language에 기억, 저장 파일과 별개), Loc.T(영어 → 한국어를 고르면 한국어, 표에 없으면 영어 그대로), LocalizedText(장면 고정 글자가 영어 원문을 기억하고 언어가 바뀌면 다시 씀)
  - 한국어 표 Resources/Localization/ko.txt(한 줄에 "영어[탭]한국어", 약 94줄): 메뉴(고용·일꾼·상점·통계·건설), 창 제목과 항목 이름, 위쪽 막대(11일차 23:14 · 금 · 오늘 + · 광석), 튜토리얼 8문장과 완료!, 건물·장비·광맥·일꾼 종류 이름과 설명
  - 한국어일 때 제목·버튼 글자는 굵게(Noto 보통 굵기가 Oswald 옆에서 얇아 보여서)
  - 통계 창 맨 아래 줄 왼쪽에 "Language: English / 언어: 한국어" 버튼
  - KI-039 결정: Noto Sans KR을 같은 파일 그대로 고정 그림판으로 — 영문·기호 108자 + 자주 쓰는 한글 2,350자(KS X 1001), 36 pt, 2048 그림판 1장(Art/Fonts/NotoSansKR-Characters.txt). 앱에 글꼴 파일이 안 들어감
  - LocalizationSetup(메뉴 Tools/Gold Mine Frontier/Set Up Localization): 장면 고정 글자 101개에 LocalizedText, 언어 버튼, 글꼴 변환. 다시 실행하면 바뀌는 것 0
  - 테스트: LocalizationTests(EditMode 새 7개), LocalizationSceneTests(PlayMode 새 2개), EnglishDuringTests(개발 PC가 한국어여도 모든 테스트는 영어로 돌고 끝나면 되돌림), UiThemeTests(본문 글꼴이 고정 방식인지)
  - UI_GUIDE·PROJECT_STRUCTURE·KNOWN_ISSUES(KI-039 해결, KI-044 새로)
- 테스트 결과: 컴파일 오류 0 / EditMode 824/824 통과 / PlayMode 전체 357개 중 349 통과 · 실패 1 · 건너뜀 7(원래 수동 전용) — 실패 1은 새 언어 장면 테스트: 앞 테스트가 남긴 일꾼 때문에 튜토리얼 1단계가 끝나 "완료!"가 떠 있었음(게임은 맞게 동작). 튜토리얼의 어떤 한국어 문장이든 통과하게 고치고 언어·튜토리얼·저장·일꾼 화면 테스트 17/17 통과(전체를 다시 돌리지는 않음) / 테스트 뒤 장면·설정 그대로, 글꼴 2,458자 그대로 / Android 빌드 step126b1.apk 오류 0, 82.9 → 79.1 MB / 실기기 Galaxy A52s(한국어 폰, 개발자 허락을 받고 켜져 있던 게임을 끔, 저장 백업 → 확인 → 되돌리고 파일 비교로 같음): 켜자마자 위쪽 막대·메뉴가 한국어, 통계 창 제목 "통계"와 언어·튜토리얼 버튼 한국어, 언어 버튼 → 모두 영어로 → 다시 한국어, 금 창고 창 "기본 금 창고·유지비·개선·이동", FPS 30.1/30.0/30.1, 오류 로그 0
- 휴대폰 확인 중 발견(이번 단계와 무관, KI-044): adb의 아주 짧은 터치로 창 X를 누르면 뒤쪽 건물이 선택됨
- 아직 영어인 것(126-B2에서): 코드가 만드는 문장 — 통계 표의 항목, 상태 글자(can be moved…, Not working yet), Demolish·Auto haul·Music·Sound·Effects 버튼 글자 등
- 미실행: 개발자가 직접 보는 한국어 화면 확인
- 커밋: STEP 126-B1 커밋(`git log --grep "STEP 126-B1"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 126-B2

## STEP 126-B1 — 한국어 1부 (완료)
- 날짜: 2026-12-31
- 변경 내용: 개발자가 휴대폰에서 한국어 화면과 언어 버튼을 확인하고 "확인완료". ROADMAP 갱신(STEP 126은 126-B2가 남아 IN_PROGRESS)
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: fd53502(구현), 이 기록 커밋
- 다음 작업: STEP 126-B2 코드가 만드는 문장 한국어와 길이 맞춤 — 계획 승인 대기

## STEP 126-B2-a — 한국어 2부 a: 큰 창의 문장 (TEST_PENDING)
- 날짜: 2026-12-31
- 개발자 결정("시작해", 추천대로): B2를 a(큰 창)·b(나머지와 전체 길이 점검)로 나눔, 번역은 Claude가 하고 개발자가 휴대폰에서 확인, 개발용 글자(Grid·저장 테스트 버튼·로그)는 영어 그대로
- 변경 내용:
  - Loc.F: 숫자·이름이 들어가는 문장은 {0} 자리가 있는 영어 문장으로 표를 찾아 한국어 순서대로("+{0} today" → "오늘 +{0}", "Waiting for {0} ({1})" → "{0} 대기 ({1})"). Loc.HoursMinutes("5시간 07분"), 순서 "2번째"
  - 고용·일꾼(상세·확인·결과), 상점·장비 정보(상태·자동 운반·시험 운전·주유·수리·개선), 건설(카드·배치 미리보기·이유·건물 정보·철거·개선·알림), 통계(표·병목·이유), 소리·음악·효과 버튼 글자를 한국어로 — 표에 약 150줄 추가(회전 포함)
  - 일꾼 모듈이 영어로 만드는 일 설명("Mining Test Vein A")은 화면에서 "시험 광맥 A 채굴"로 바꿈(아래층은 그대로)
  - 굵게 규칙 다듬기: 한글이 들어간 제목·버튼 글자만 굵게, 영어 이름·숫자는 그대로. 창이 코드로 쓰는 글자도 TMP가 글자가 바뀔 때마다 알려 주면 다음 그리기 직전에 적용(바뀌는 그 순간에 바꾸면 반영이 안 되는 것을 확인하고 고침). 이 기능이 붙인 굵게만 영어로 돌아갈 때 뗌
  - 플레이 중이 아니면(에디터 설정 메뉴) 글자는 항상 영어 — 컴퓨터가 한국어라도 장면 파일에 한국어가 저장되지 않음
  - LocalizationSetup: 코드가 직접 쓰는 버튼만 정확히 빼도록 고쳐 배치 미리보기의 취소·회전 버튼도 번역(고정 글자 103개)
  - 일꾼 목록 줄의 상태("쉬는 중")가 언어를 바꾼 뒤에도 다시 쓰이게 함
  - 테스트: LocalizationTests 새 4개(코드의 모든 Loc.T/Loc.F 문장이 표에 있고 {0} 자리가 같음, 창이 쓰는 고정 낱말·상태가 표에, 창 문장 한국어, 플레이 중이 아니면 영어), LocalizationSceneTests 새 1개(고용 창·통계 표 한국어, 한글 버튼 굵게·영어 이름 그대로, 바로 영어로)
  - PROJECT_STRUCTURE·UI_GUIDE·KNOWN_ISSUES(KI-045)
- 테스트 결과: 컴파일 오류 0 / EditMode 828/828 통과 / PlayMode 전체 358개 중 350 통과 · 실패 1 · 건너뜀 7(원래 수동 전용) — 실패 1은 경비원 테스트(GuardBehaviourSceneTests.LowHealth…, 이번 변경과 무관)로 그 묶음과 언어 테스트를 다시 돌려 9/9 통과(KI-045, 전체를 다시 돌리지는 않음) / 테스트 뒤 장면·설정 그대로, 글꼴 2,458자 그대로 / 에디터에서 한국어로 고용·일꾼·상점·건설·통계·배치 미리보기 화면을 찍어 넘침 없음 확인 / Android 빌드 step126b2a.apk 오류 0(79.1 MB) / 실기기 Galaxy A52s(게임이 꺼져 있었음, 저장 백업 → 확인 → 되돌리고 파일 비교로 같음): 고용·일꾼·상점·통계 창이 한국어로 넘침 없이 나옴, 언어 버튼 → 통계 표까지 바로 영어 → 다시 한국어, FPS 30.1/30.0/30.0, 오류 로그 0
- 휴대폰 확인 중 다시 본 것(KI-044): adb의 짧은 터치로 창 X를 누르면 뒤의 금 창고가 선택되어, 그 정보 창이 살짝 비치는 큰 창 뒤에 보임
- 아직 영어인 것(126-B2-b에서): 운반·분쇄기·금 공장·금 창고·연료 탱크·경비원·습격·광맥 창과 알림·경고 띠의 문장
- 미실행: 개발자가 직접 보는 한국어 창 확인, 트럭·굴착기 정보 창의 상태 글자를 휴대폰에서 보기(장면 테스트·코드 검사로만 확인)
- 커밋: STEP 126-B2-a 커밋(`git log --grep "STEP 126-B2-a"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 126-B2-b

## STEP 126-B2-a — 한국어 2부 a (완료)
- 날짜: 2026-12-31
- 변경 내용: 개발자가 휴대폰에서 한국어 창을 확인하고 "확인완료". ROADMAP 갱신(STEP 126은 126-B2-b가 남아 IN_PROGRESS)
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: 703dd10(구현), 이 기록 커밋
- 다음 작업: STEP 126-B2-b 나머지 문장과 전체 길이 점검 — 계획 승인 대기

## STEP 126-B2-b — 한국어 2부 b: 나머지 문장과 전체 길이 점검 (TEST_PENDING)
- 날짜: 2026-12-31
- 개발자 결정("시작해"): 126-B2-a와 같은 방법으로 나머지 문장을 한국어로, 전체 창 길이 점검, 개발용 글자(Grid·Save·Load·Dev·로그)는 영어 그대로
- 변경 내용:
  - 분쇄기·금 처리장·금고·연료 탱크·경비 초소·습격(경고 띠·결과·문)·광맥(상태·일꾼 자리·굴착기·운전자)·일꾼 고르기·운전자 고르기 창의 문장과 알림(연료 없음·하루 비용·저장 실패·경비원 고용/해고·도둑) 을 Loc.T/Loc.F로 — 표에 약 130줄 추가
  - 이 창들이 쓰는 고정 낱말(상태·버튼·경비원 행동·방향 북/동/남/서)은 창의 글자 쓰기 함수에서 한 번에 번역(이미 번역된 문장·숫자·사람 이름은 그대로 지나감)
  - 굴착기 줄의 "작업 중" 색을 영어 글자 앞부분("Digging")으로 판단하던 것을 문장 전체 비교로 바꿈(한국어에서도 초록색)
  - 습격 결과의 색: "2 caught" 묶음째 색칠하던 방식을 그대로 두도록 "{0} caught"/"{0} got away" 조각으로 번역
  - 표 정리: "Defend vault" 창고 방어 → 금고 방어, 비용 알림의 "Owed" 밀린 임금 → 밀린 금액(비용에도 쓰여서), 켬/끔으로 통일, 화살표(글꼴에 없음) 대신 "A에서 B(으)로"
  - 광맥 창의 고정 글자 "Hard · Diff" → "경도 · 난이도"(장면 고정 글자 103 → 104개, TestMine 장면 저장)
  - 테스트: LocalizationTests 새 1개(경비원·습격·분쇄기·처리장·광맥 문장 한국어와 숫자 자리), LocalizationSceneTests 새 1개(금고·경비 초소·분쇄기·광맥 창이 한국어로 쓰고 버튼 굵게, 다시 영어로)
- 테스트 결과: 컴파일 오류 0 / EditMode 829/829 통과(처음 1개 실패: 습격 결과 색이 숫자만 칠해짐 → 고치고 통과) / PlayMode 전체 359개 중 352 통과 · 실패 0 · 건너뜀 7(원래 수동 전용) / "경도 · 난이도" 추가(장면 변경) 뒤 언어 테스트 EditMode 12/12 · PlayMode 4/4 다시 통과(전체를 다시 돌리지는 않음) / 장면 설정 메뉴 두 번째 실행은 바뀐 것 없음 / 테스트 뒤 장면·설정 그대로, 글꼴 2,458자 그대로 / 에디터에서 한국어로 금고·경비 초소·분쇄기·금 처리장·광맥·일꾼 고르기·연료 탱크·긴 비용 알림을 찍어 넘침 없음 확인 / Android 빌드 step126b2b.apk 오류 0(79.1 MB, 그대로) / 실기기 Galaxy A52s(게임이 꺼져 있었음, 저장 백업 → 확인 → 되돌리고 파일 비교로 같음): 굴착기 정보 창·건물 창·연료 탱크·광맥 창(경도 · 난이도, 일꾼 "이동 중", 보내기·고르기) 한국어로 넘침 없음, FPS 30.1/30.1/30.1, 오류 로그 0
- 알아 둘 것: 광맥 상태 "Mining"은 통계의 단계 이름과 같은 표 줄을 써서 "채굴"로 나옴(짧고 뜻이 통해 그대로 둠). 금고의 수리 버튼은 문이 부서졌을 때만 보이고 그때 한국어로 쓰임
- 미실행: 개발자가 직접 보는 한국어 창 확인, 습격 경고 띠·결과 창과 트럭 정보 창을 휴대폰에서 보기(코드 검사·장면 테스트로만 확인)
- 커밋: STEP 126-B2-b 커밋(`git log --grep "STEP 126-B2-b"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 126 완료, STEP 127 계획

## STEP 126-B2-b — 한국어 2부 b (완료) · STEP 126 완료
- 날짜: 2026-12-31
- 변경 내용: 개발자가 휴대폰에서 나머지 창의 한국어를 확인하고 "완료". ROADMAP 갱신 — STEP 126 튜토리얼 및 다국어 COMPLETED(126-A·126-B1·126-B2-a·126-B2-b 모두 개발자 확인)
- 테스트 결과: 개발자 실제 작동 확인 통과(자동 테스트는 위 TEST_PENDING 기록 그대로)
- 커밋: 2803b6e(구현), 이 기록 커밋
- 다음 작업: STEP 127 실제 모바일 성능 측정 — 계획 승인 대기

## STEP 127 — 실제 모바일 성능 측정 (TEST_PENDING)
- 날짜: 2026-12-31
- 개발자 결정("시작해", 추천대로): 결과는 새 문서 PERFORMANCE_REPORT.md, 20분 발열 측정 포함
- 변경 내용:
  - Editor/PerformanceCapture(메뉴 Tools > Gold Mine Frontier > Performance): 측정용 개발 빌드(빌드 동안만 Frame Timing Stats를 켜고 되돌림 — GPU 시간용), 휴대폰 연결(adb forward tcp:55000, Profiler 창을 열고 CPU·Rendering·Memory 영역을 다시 켜야 숫자가 옴 — 측정하며 알아냄), 기록 요약표(평균/95%/최대), 메인 스레드 시간 순위. Editor/PerformanceStats(순수 계산)와 PerformanceStatsTests
  - PERFORMANCE_REPORT.md: 측정 조건, 장면 5개(일시정지·1배속·3배속·고용 창·습격) 표, 메인 스레드 시간 나눔, 20분 연속 플레이, 병목 순위와 STEP 128~131에서 할 일, 재지 못한 것, 다시 재는 방법
  - PROJECT_STRUCTURE(도구·테스트 줄, 루트 문서)
- 측정 결과 요약: GPU 약 23 ms(한도 33.3 ms의 70%, 가장 무거움), 메인 스레드 CPU 약 12 ms(그중 그리기 준비 4.8 ms, 게임 코드 1.3 ms), 렌더 스레드 3 ms, 드로우콜 142~180, 삼각형 약 23만, 메모리 약 353 MB, 매 화면 쓰레기 메모리 7~9 KB(가끔 109 KB), 40 ms 넘게 끊긴 화면 0% / 보통 빌드 20분 3배속: FPS 30.0~30.1, 배터리 24.1 → 25.9 ℃, 발열 단계 0, 메모리 330~339 MB로 늘지 않음, 오류 0
- 테스트 결과: 컴파일 오류 0 / EditMode 832/832 통과(새 PerformanceStatsTests 3개 포함) / PlayMode는 게임 코드를 바꾸지 않아 돌리지 않음(미실행) / 측정용 빌드 오류 0 / 휴대폰: 게임이 꺼져 있었음, 저장 백업 → 측정 → 되돌리고 파일 비교로 같음, 보통 빌드(step126b2b) 다시 설치됨
- 알아 둘 것: 설정 파일(ProjectSettings.asset)에 커밋되지 않은 채 남아 있던 "preloadedAssets: InputSystem_Actions" 한 줄이 이번 빌드 뒤 사라짐 — Input System이 Android 빌드 때 넣었다가 빌드가 끝나면 빼는 항목으로, 예전 빌드가 덜 정리하고 남긴 것으로 보임(입력은 그대로 동작, 빌드 때마다 다시 넣음). Frame Timing Stats는 원래대로 꺼짐
- 미실행: 가장 멀리 뺀 화면(adb로 두 손가락 축소 불가), 배터리 사용량, 개발자 확인
- 커밋: STEP 127 커밋(`git log --grep "STEP 127"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 128

## STEP 127 — 실제 모바일 성능 측정 (완료)
- 날짜: 2026-12-31
- 변경 내용: 개발자가 측정 결과(PERFORMANCE_REPORT.md)를 확인하고 "확인완료". ROADMAP 갱신
- 테스트 결과: 개발자 확인 통과(자동 테스트·측정은 위 TEST_PENDING 기록 그대로)
- 커밋: 3b70ab6(구현), 이 기록 커밋
- 다음 작업: STEP 128 메시 및 렌더링 최적화 — 계획 승인 대기

## STEP 128 — 메시 및 렌더링 최적화 (TEST_PENDING)
- 날짜: 2026-12-31
- 개발자 결정("추천대로"): 겉모습이 바뀌는 설정은 전·후 사진과 숫자를 보고 개발자가 고름, 멀리 본 화면은 그때만 휴대폰을 두 손가락으로 축소해 달라고 부탁. 비교 뒤 "단순 확대에 Bloom 꺼줘"(D안)
- 변경 내용:
  - UI/Effects/DevRenderSwitches(개발 빌드의 휴대폰에서만 생기는 측정 도구): 저장 파일 옆 perf.txt의 이름=값으로 그림자·HDR·렌더 크기·확대 방식·카메라 거리·LOD·화면 효과·Bloom·비네트·톤 매핑을 앱을 다시 만들지 않고 바꿈. UI asmdef에 URP 참조 2개 추가
  - 휴대폰 그리기 설정(개발자 선택 D): Mobile_RPAsset의 확대 방식 FSR → Linear, SampleSceneProfile의 Bloom 끔(기본 프로필 Bloom 세기 0). 톤 매핑·비네트·HDR·그림자·렌더 크기 0.8은 그대로. PC 품질 설정은 확대 방식 그대로(Bloom은 같은 장면 효과라 PC에서도 꺼짐)
  - Editor/PerformanceCapture: 빌드 뒤 Frame Timing Stats를 되돌린 값을 파일에도 저장(전에는 메모리에서만 되돌려 설정 파일에 켜진 값이 남을 수 있었음)
  - 테스트: DevRenderSwitchesTests(perf.txt 읽기), MobileRenderSettingsTests(확대 방식 Linear·렌더 크기 0.8·Bloom 끔·톤 매핑과 비네트 켬·기본 Bloom 세기 0). 테스트 asmdef에 URP 참조 2개 추가
  - PERFORMANCE_REPORT.md 7절(무엇이 GPU를 쓰는지 하나씩 바꾼 표, 바꾼 뒤 장면별 표, 다시 재는 방법에 perf.txt), PROJECT_STRUCTURE(도구·테스트 줄, UI 참조 표)
- 측정 결과 요약: GPU는 삼각형이 아니라 칠하는 점 수와 화면 효과에 시간을 씀 — 그림자 끄기·그림자 거리 30 m·LOD 0.5는 삼각형·드로우콜만 줄고 GPU는 거의 그대로. 무거웠던 것은 Bloom(약 2.8 ms)과 화면 효과가 켜졌을 때만 도는 FSR 확대(약 2.1 ms). 바꾼 뒤 STEP 127과 같은 저장 파일로 장면 A·B·C·E·F의 GPU 22.5~23.8 ms → 15.6~17.1 ms(약 30% 줄임, 30 FPS 여유 약 10 → 16 ms), 드로우콜 16~19개·메모리 약 28 MB 줄임, 메인 스레드는 그대로, 끊긴 화면 0%
- 모델(메시)은 이번에 바꾸지 않음(삼각형을 줄여도 GPU가 빨라지지 않아서). 산 기계 모델 4개는 손대지 않음
- 테스트 결과: 컴파일 오류 0 / EditMode 835/835 통과 / PlayMode 352 통과·0 실패·7 건너뜀(원래 건너뛰는 느린 보고서 테스트) / 테스트 뒤 장면 바뀜 없음, 설정 PlayerPrefs 없음, 한글 글꼴 2,458자 그대로 / 측정용 빌드·보통 빌드(Builds/step128.apk, 79.1 MB) 오류 0 / 휴대폰 오류 로그 0
- 휴대폰에서 있었던 일: 비교 사진을 찍는 동안 습격 결과 창을 확인으로 닫았고, 제 터치로 광석 저장소·금 창고·금 처리장 창이 열려 X로 닫음(산 것·철거한 것 없음). 측정 전에 원래 저장 파일로 되돌렸고, 단계 끝에 다시 되돌림
- 알아 둘 것: 개발 빌드를 다시 설치하면 앞 실행이 포트 55000을 잡고 있어 55001로 열릴 수 있음(휴대폰 로그의 [Port]로 확인). 보통 빌드 뒤 ProjectSettings.asset에 Input System의 preloadedAssets 한 줄이 다시 생김(STEP 127에 적은 것과 같음, 커밋하지 않음). QualitySettings.asset의 커밋 안 된 변경은 Unity가 파일 형식을 새로 고친 것(serializedVersion 5, meshLodThreshold 등)으로 이번 단계에서 커밋하지 않음
- 미실행: 가장 멀리 뺀 화면 측정(개발자가 외출 중이라 나중에), 개발자 확인
- 커밋: STEP 128 커밋(`git log --grep "STEP 128"`), GitHub push
- 다음 작업: 멀리 본 화면 측정 → 보통 빌드 설치·저장 되돌림 → 개발자 확인

## STEP 128 — 메시 및 렌더링 최적화 (완료)
- 날짜: 2026-12-31
- 변경 내용: 가장 멀리 뺀 화면 측정(개발자가 두 손가락으로 끝까지 축소, 측정용 앱, 일시정지): 바꾼 설정(단순 확대 + Bloom 끔) GPU 17.0 ms(95% 18.6), FSR 확대만 되살리면 20.8 ms, 드로우콜 약 264, 삼각형 90.8k, 끊긴 화면 0%. 이 앱은 Bloom을 꺼서 넣어 스위치로 되살릴 수 없어서(세기만 바꿈) 예전 설정 전체 값은 약 23~24 ms로 추정(직접 잰 값 아님). PERFORMANCE_REPORT.md 7-3에 기록. 측정 뒤 휴대폰 설정을 다시 D로 돌려놓음
- 마무리: 측정용 앱을 닫고 보통 빌드(Builds/step128.apk) 설치, 저장 파일(save.json·save.bak)을 백업으로 되돌리고 파일 비교로 같음 확인, 휴대폰 오류 로그 0. adb 포트 연결 해제, Profiler 끄고 창 닫음, Frame Timing Stats 꺼짐. 휴대폰의 빈 perf.txt는 보통 빌드가 읽지 않아 그대로 둠
- 테스트 결과: 개발자 확인 통과("확인완료"). 자동 테스트는 위 TEST_PENDING 기록 그대로(이번에 코드 변경 없음)
- 커밋: ad0ac4f(구현), 이 기록 커밋
- 다음 작업: STEP 129 텍스처 및 메모리 최적화 — 계획 승인 대기

## STEP 129 — 텍스처 및 메모리 최적화 (TEST_PENDING)
- 날짜: 2026-12-31
- 개발자 결정: 계획 "추천대로"(측정·누수 검사 중심, 화면이 바뀌는 변경은 비교 사진으로 고름) / AI Inference 패키지 "추천대로 지워줘" / 캐릭터 그림 비교 사진을 보고 "512로 줄여줘"
- 사전 분석: 게임 그림 34장은 이미 Android ASTC·1024 이하, 모델 44개 읽기/쓰기 꺼짐, 음악 Streaming·효과음 Vorbis. 마지막 빌드 보고서에서 게임이 쓰지 않는 AI Inference(Sentis) 셰이더가 압축 전 약 28 MB 들어 있음을 찾음(이 패키지를 쓰는 다른 패키지 없음)
- 변경 내용:
  - Packages: com.unity.ai.inference 2.6.1 제거(함께 빠진 간접 의존은 App UI 2.3.1뿐). 빌드 셰이더 경고 약 970개 → 0개. 측정용 앱 크기는 거의 같았음(글자 셰이더라 압축이 잘 되어 있었음 — 처음에 "앱이 1/3 작아진다"고 한 예상은 틀림)
  - 캐릭터 그림 20장(광부·경비원·도둑 BaseColor·Normal)의 Android 최대 크기 1024 → 512. 땅·바위·건물·기계 그림은 그대로. 산 기계 모델 4개는 손대지 않음
  - Editor/MemoryLog(새, 개발 전용): Profiler가 휴대폰에 연결된 동안 정해진 간격마다 메모리 숫자(전체·시스템·앱 상주·GC·그래픽·소리·텍스처·메시, 머티리얼·텍스처·메시·게임 오브젝트·오브젝트 수)를 파일에 적고, Report로 처음·마지막·최고·분당 증가량
  - Editor/PerformanceCapture.BuildContents(마지막 빌드에 든 것을 종류별·큰 에셋 순 MB), PerformanceStats.SlopePerMinute(분당 증가량, 최소제곱)
  - 테스트: AssetImportRulesTests(새 — 게임 그림 ASTC·1024 이하·읽기 꺼짐, 캐릭터 그림 512 이하, 모델 읽기 꺼짐, 음악 Streaming·소리 Vorbis), PerformanceStatsTests에 분당 증가량 2개
  - 문서: PERFORMANCE_REPORT.md 8절과 다시 재는 방법 6번, DEPENDENCIES(제거 기록), KNOWN_ISSUES KI-004, PROJECT_STRUCTURE(MemoryLog·BuildContents·새 테스트)
- 측정 결과(측정용 앱, 47분): 전체 메모리 324.6 → 328.7 MB(분당 +0.07), 앱 상주 393 → 407 MB(처음 3분에 늘고 그 뒤 평평), 텍스처 78.3 MB·소리 3.1 MB 그대로. 메시·오브젝트 수는 처음 할 때만 늘고(첫 12분, 통계 창 첫 열기, 처음 두 번의 습격 — 효과 재사용 묶음이 최대 8개까지 참) 통계 창 15번·습격 3번을 더 해도 그대로 → 누수 없음. 끊긴 화면 0%, 휴대폰 오류 로그 0
- 캐릭터 그림 비교: 게임에서 가장 가까이 확대한 화면(에디터 플레이, 1024와 512)을 나란히 — 실제 크기로는 구분 안 됨, 3배 확대에서 무늬가 조금 흐림. 사진: Builds/tex129/STEP129_char_compare.png, STEP129_char_compare_x3.png. 사진을 찍은 뒤 설정을 원래대로 돌렸다가 개발자 선택 뒤 512로 적용
- 결과: 빌드 속 그림 32.1 → 21.5 MB, 보통 앱 79.1 → 62.2 MB(Builds/step129.apk), 새 앱을 켠 직후 앱 메모리(dumpsys PSS) 약 336 MB
- 테스트 결과: 컴파일 오류 0 / EditMode 841/841 통과 / PlayMode 352 통과·0 실패·7 건너뜀(원래 건너뛰는 느린 테스트) / 테스트 뒤 장면 바뀜 없음, 설정 PlayerPrefs 없음, 한글 글꼴 2,458자 그대로 / 측정용 빌드(step129_profiling.apk)·보통 빌드(step129.apk) 오류 0
- 휴대폰에서 있었던 일: 측정 전 저장 백업 → 측정용 앱 → 보통 앱으로 되돌리고 저장 파일 비교로 같음, 마지막에 다시 백업 → step129.apk 설치 → 되돌리고 같음. 측정 중 결과 창의 확인·X 터치가 뒤 건물까지 눌려 금 창고 창이 열린 적이 있음(X로 닫음, 산 것·철거한 것 없음). 시험 습격으로 측정용 앱의 금 0.02 g를 도둑맞았으나 저장 파일을 되돌려 원래대로. 에디터 플레이로 사진을 찍는 동안 바뀐 에디터 저장 파일도 백업으로 되돌림
- 알아 둘 것: ProjectSettings/TimeManager.asset에 Unity가 파일 형식을 새로 고친 변경(Fixed Timestep 0.02를 분수로 적음, 값은 같음)이 생김 — QualitySettings.asset과 같은 종류라 커밋하지 않음
- 미실행: 개발자 확인
- 커밋: STEP 129 커밋(`git log --grep "STEP 129"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 130 AI 및 생산 로직 최적화

## STEP 129 — 텍스처 및 메모리 최적화 (완료)
- 날짜: 2027-01-01
- 변경 내용: 개발자가 휴대폰에서 새 앱(step129.apk, 캐릭터 그림 512·AI Inference 제거)을 확인하고 "확인완료". ROADMAP 갱신
- 테스트 결과: 개발자 확인 통과(자동 테스트·측정은 위 TEST_PENDING 기록 그대로)
- 커밋: bc78205(구현), 이 기록 커밋
- 다음 작업: STEP 130 AI 및 생산 로직 최적화 — 계획 승인 대기

## STEP 130 — AI 및 생산 로직 최적화 (TEST_PENDING)
- 날짜: 2027-01-01
- 개발자 결정: 계획 "추천대로" / 시험 인원은 사전 분석 뒤 고친 계획 "추천대로" — 게임 최대 인원(일꾼 8·장비 6·경비원 4·도둑 최대 3)으로 재고, 1명당 비용으로 예측, 광부만 30명 시험(원래 안의 장비 10대·경비원 8명은 주차 자리까지 늘려야 해서 제외)
- 사전 분석: 게임 코드 전체는 휴대폰에서 약 1.3 ms(STEP 127)라 CPU 여유가 큼. 에디터에서 최대 인원으로 재 보니 시간보다 **매 화면 쓰레기 메모리(GC)** 가 문제 — 게임 최대에서 프레임당 약 10 KB, Profiler의 할당 위치 기록으로 원인 줄을 찾음
- 변경 내용:
  - UI/Effects/DevCrowd(새, 개발용 앱·에디터만): 게임 규칙 그대로 돈 → 장비 구입 → 운전원 고용·배치 → 광부 고용·광맥 배치 → 경비원 고용으로 광산을 채움, 습격 시작. 보통 빌드에서는 거절
  - Workers/WorkerHiring.DevSetMaxWorkers: 시험용으로 일꾼 한도를 메모리에서만 올림(개발용 앱·에디터만, 저장 안 됨, 고용된 수보다 작게·카드 최대 100보다 크게는 안 됨)
  - UI/Effects/DevRenderSwitches: perf.txt에 `crowd=`(채울 일꾼 수)와 `raid=`(습격) 추가
  - 쓰레기 없애기(결과는 그대로): Inventory.StorageIdAt로 저장고 찾기 5곳(InventorySystem·TransportStorages 2·CrusherStorage·EquipmentService), TruckRoute는 자식이 바뀔 때만 지점을 다시 모음, EntityRegistry.At(번호 순서 목록)과 All의 형식 변경·OreVeins 찾기 4곳, 장비 목록·광맥 일꾼 목록·주차 자리·전투 인물·습격 목표·경비원·도둑·입력 명령 목록을 번호로 읽기(EquipmentOperators·EquipmentJobs·MiningProduction·EquipmentService·ThiefController·GuardBehaviourController·ActionEffects·GameAudio·RaidLink·QuarterViewCameraController·SelectionController), MachineAudio·AudioRules.Nearest는 만들어 둔 목록을 다시 씀, CombatUnit 상태 검사는 0~4 범위 비교, LogisticsSystem은 TryGetComponent
  - Editor/PerformanceCapture.GameCode(): 게임 스크립트별 메인 스레드 시간과 그 안에서 만든 쓰레기 순위, ScriptName()
  - 테스트: NoGarbageLookupTests(새, EditMode 7개 — 번호 순서·같은 답·쓰레기 없음을 Unity의 GC 검사로, 옛 방식은 쓰레기가 잡히는지도 확인), DevCrowdSceneTests(새, PlayMode 2개 — 게임 최대가 규칙대로, 30명은 한도를 메모리에서만)
  - 문서: PERFORMANCE_REPORT.md 9절, PROJECT_STRUCTURE
- 측정 결과:
  - 에디터: 쓰레기 평소 4,312 → 212 B/프레임, 게임 최대 10,229 → 218 B/프레임, 광부 30명 272 B/프레임. 게임 코드 시간은 거의 그대로(0.26~0.47 ms)
  - 휴대폰(측정용 앱, 3배속): 쓰레기 7.4 KB → 0.52 KB/프레임(STEP 127 장면 C와 비교), 습격 9.0 → 0.92 KB. 게임 최대: 메인 스레드 12.2 ms·GPU 16.9 ms, 일꾼 30명: 13.7 ms·21.1 ms(삼각형 28만 → 63만), 30명+습격도 끊긴 화면 0%
  - 결론: 사람 AI·생산 계산은 가벼움(광부 1명당 약 0.01 ms). 사람이 늘 때 느는 것은 그리기(1명당 GPU 약 0.19 ms) → AI를 몇 프레임에 한 번으로 줄이는 변경은 하지 않음. 한도를 늘린다면 사람 모델 LOD가 먼저(STEP 131에서 다시 봄)
- 테스트 결과: 컴파일 오류 0 / EditMode 848/848 통과 / PlayMode 354 통과·0 실패·7 건너뜀(원래 건너뛰는 느린 테스트) / 테스트 뒤 장면 바뀜 없음, 설정 PlayerPrefs 없음, 한글 글꼴 2,458자 그대로, EditorSettings 원래대로 / 측정용 빌드(step130_profiling.apk)·보통 빌드(step130.apk, 62.2 MB) 성공, 보통 앱을 켠 직후 게임 오류 로그 0, 앱 메모리(PSS) 약 339 MB
- 휴대폰에서 있었던 일: 측정 전 저장 백업(개발자가 STEP 129 뒤에 플레이한 저장) → 측정용 앱으로 최대 인원·30명·습격 → 게임 종료, 저장·perf.txt(upscale=1, bloom=0) 되돌리고 md5 같음 → step130.apk 설치 → 잠깐 켜서 오류 확인 후 종료, 저장 md5 같음. 에디터 저장 파일도 측정마다 백업으로 되돌림
- 알아 둘 것: perf.txt의 crowd·raid 줄(DevRenderSwitches)은 PlayMode 전체 실행 뒤에 넣음 — 개발용 휴대폰 앱에서만 도는 부분이라 휴대폰 측정에서 작동을 확인했고, 넣은 뒤 EditMode 848/848을 다시 통과
- 미실행: 개발자 확인
- 커밋: STEP 130 커밋(`git log --grep "STEP 130"`), GitHub push
- 다음 작업: 개발자 확인 후 STEP 131

## STEP 130 — AI 및 생산 로직 최적화 (완료)
- 날짜: 2027-01-01
- 변경 내용: 개발자가 휴대폰에서 새 앱(step130.apk, 매 화면 쓰레기 메모리 줄임)을 확인하고 "확인완료". ROADMAP 갱신
- 테스트 결과: 개발자 확인 통과(자동 테스트·측정은 위 TEST_PENDING 기록 그대로)
- 커밋: ee1a737(구현), 이 기록 커밋
- 다음 작업: STEP 131 모바일 안정성 및 부하 테스트 — 계획 승인 대기

## STEP 131 — 모바일 안정성 및 부하 테스트 (TEST_PENDING)
- 날짜: 2027-01-01
- 개발자 결정: 계획 "추천대로"(60분 장시간 플레이, 휴대폰 화면 크기를 잠깐 바꿨다 되돌리기) / 경비원이 길을 계속 다시 찾는 문제 A안(1초 기다렸다 다음 지점, 경고 한 번만) / 화면 비율 문제 A안(16:9보다 좁으면 너비 맞춤 + 오늘 생산량 최소 너비)
- 변경 내용:
  - UI/Effects/DevCrowd(개발용): Build()가 건물 6종을 번갈아 빈자리마다 지음(한 화면 검사 200번씩, 더 못 지을 때까지), Thieves()가 도둑을 바로 들여보냄
  - UI/Effects/DevRenderSwitches: perf.txt에 `build=`·`thieves=` 추가
  - Editor/MemoryLog: 기록마다 한 화면 시간·95%·끊긴 비율·메인 CPU·GPU 칸 추가
  - Workers/GuardTactics: 순찰·복귀 걸음이 실패하면 PatrolRetrySeconds(1초) 서 있다가 다음 지점(그동안 도둑은 바로 쫓음)
  - AI/CharacterMover: 같은 이유의 거절 경고는 한 번만(QuietRefusals로 셈), 이동이 받아들여지면 다시 남김
  - UI/Hud/CanvasAspectMatch(새): 16:9 이상은 높이, 더 좁은 화면은 너비에 맞춤. Editor/UiThemeSetup.FitNarrowScreens가 HUD에 붙이고 오늘 생산량 최소 너비 160(장면 TestMine에 적용, 다시 실행하면 바뀌는 것 없음)
  - 테스트: CanvasAspectMatchTests(새, EditMode 12개), GuardTacticsTests(새 테스트 — 계속 실패해도 새 지점은 기다림마다 한 번·기다리는 중 도둑 추적, 기존 테스트는 "바로 다른 지점" → "1초 뒤 다른 지점"으로 바꿈), NavigationTests(거절 경고 한 번만), MainHudSceneTests(새 테스트 — 16:9 너비에서 상단 바가 모두 화면 안, 오늘 생산량이 가장 작은 글자에서 들어감)
  - 문서: PERFORMANCE_REPORT.md 10절, KNOWN_ISSUES(KI-046 빽빽한 건물에서 도둑이 모두 달아남, KI-047 건물 정보 창 쓰레기), PROJECT_STRUCTURE, UI_GUIDE 8절
- 측정 결과(자세한 숫자는 PERFORMANCE_REPORT.md 10절):
  - 가장 무겁게(건물 85채·일꾼 30·장비 6·경비원 4·도둑 3, 3배속): 30 FPS 유지, 끊긴 화면 0%, GPU 약 21 ms, 메모리 332 MB. 경비원 계산 1.592 ms·5,253 B/프레임 → 고친 뒤 0.076 ms·4 B
  - 60분 연속: 한 화면 33.2 ms 그대로, 끊긴 화면 0%, 메모리 332.4 → 335.0 MB(분당 +0.025 MB, 새는 것 없음), 온도 25.3 → 32.7 °C, 과열 단계 0, 꺼짐 없음
  - 앱 전환: 홈 10번·화면 끄기 10번 모두 같은 프로세스로 돌아옴, 나갈 때마다 저장. 잠금 해제 뒤 이어지는 것은 개발자가 확인
  - 저장 중 강제 종료 20번: 21번 켠 것 모두 저장 파일에서 정상으로 이어감(예비 저장본·깨진 파일·임시 파일 없음)
  - 화면 비율: 16:9 오늘 생산량 잘림·4:3 배속 버튼 화면 밖 → 고친 뒤 모두 화면 안(에디터 사진 aspect_*_fixed.png), 20:9 이상은 바뀌는 것 없음
  - 30 FPS에 못 미친 곳 없음
  - 배터리(개발자가 충전기 없이 보통 앱 30분): 100% → 95%, 화면 켜진 29분 34초 동안 198 mAh(평균 약 400 mA, 시간당 약 9~10%), 끝난 뒤 26.7 °C·과열 단계 0
- 테스트 결과: 컴파일 오류 0 / EditMode 861/861 통과 / PlayMode 355 통과·0 실패·7 건너뜀(원래 건너뛰는 느린 테스트) / 테스트 뒤 EditorSettings 바뀜(KI-041)은 원래 값으로 되돌림, 장면 바뀜 없음, 한글 글꼴 2,458자 그대로, 에디터 저장 파일 그대로 / 측정용 빌드(step131_profiling.apk·step131_fix.apk)·보통 빌드(step131.apk, 62.2 MB) 성공
- 휴대폰에서 있었던 일: 측정 전 저장 백업(STEP 130 뒤 저장과 같음) → 측정용 앱으로 부하·60분·앱 전환·강제 종료 시험 → 화면 크기 1920×1080으로 잠깐 바꿨다 `wm size reset`(1080×2400 확인) → 저장·perf.txt(upscale=1, bloom=0) 되돌리고 md5 같음 → step131.apk 설치, 포트 연결 해제. 설치 뒤 잠깐 켰을 때 휴대폰이 잠겨 있어 화면은 못 봤고 게임 오류 로그 0, 저장 md5 그대로
- 알아 둘 것: 측정 중 장면을 실수로 "바뀜" 표시하고 상단 바 글자 5개의 기준 글자 크기(m_fontSizeBase)를 바꿨으나 원래 값(40)으로 되돌려, 장면 변경은 최소 너비와 새 부품뿐
- 미실행: 개발자 확인
- 커밋: STEP 131 커밋(`git log --grep "STEP 131"`), GitHub push
- 다음 작업: 개발자 확인 후 완료

## STEP 131 — 모바일 안정성 및 부하 테스트 (완료)
- 날짜: 2027-01-01
- 변경 내용: 개발자가 충전기 없이 보통 앱(step131.apk)으로 30분 플레이해 배터리 시험(100% → 95%)을 하고, 게임이 정상이며 상단 바의 오늘 생산량이 잘리지 않는 것을 확인한 뒤 "확인완료". ROADMAP 갱신
- 테스트 결과: 배터리 시험 통과, 개발자 확인 통과(자동 테스트·측정은 위 TEST_PENDING 기록 그대로)
- 커밋: 996bcdf(구현), 2377c7f(배터리 결과), 이 기록 커밋
- 다음 작업: STEP 132 경제 및 인력 밸런스 — 계획 승인 대기

## STEP 132 — 경제 및 인력 밸런스 (TEST_PENDING)
- 날짜: 2027-01-02
- 개발자 결정: 계획 승인 + 목표 A안(굴착기+트럭 첫 세트가 게임 2~3일에 본전) / 조정 1안 "추천대로"(금값을 내리고 비용을 올림) / 휴대폰 확인은 "추천대로"(저장 백업 → 새 게임)
- 측정(바꾸기 전, 새 게임 $10,000에서 게임 3일·10배속, 금은 매시간 판매·연료는 사서 보충): 본전 트럭+신입 3명 0.9일 · 트럭+베테랑 3명 0.6일 · 굴착기+트럭 0.7일 · 굴착기+트럭+광부 3명 0.6일 · 장비 2세트 1.5일, 비용이 판매의 8~13% → 돈을 어디에 써도 거의 상관없음(KI-029)
- 변경 내용:
  - Data: Economy_Default 금 $60 → $25/g · WorkerRules_Default 급여 기본 $50 → $120, 능력치 평균 1점당 $1 → $2 · Equipment 유지비 굴착기 $40 → $150, 트럭 $30 → $100
  - Scenes/TestMine: VehicleSystem 연료 100 L $150 → $200 (코드 기본값 VehicleSystem·ServiceRules.Default도 $200)
  - 시작 자금·건설비·구입가·업그레이드 비용·경비원·습격 수치는 그대로
  - Tests/PlayMode/BalanceReportTests([Explicit]): 게임 3일·조합 6개(신입·베테랑 손 광부, 돈 $0에서 시작 추가), 돈 변화를 사유별로 더한 비용 내역·본전 기간·가장 낮은 잔고·채굴/운반/금 생산량 출력
  - 새 숫자에 맞춰 고친 테스트: EditMode(CandidateGenerator 고정 후보 급여, EquipmentModel 유지비, EquipmentService 연료 $200, WorkerAbility·WorkerType 급여 범위), PlayMode(GoldVault 판매 금액, CoreLoop·MvpJourney $25/g, Stats 매출, EquipmentService 연료 창, OperatingCosts 유지비·자정 알림, ShopPanel 유지비 문구). MvpJourney는 끝부분에 남은 돈이 $500보다 적어져 저장 뒤 "돈 바꾸기"를 $500 쓰기 → $500 벌기로 바꿈
  - 문서: GAME_DESIGN 시간과 돈(새 수치와 측정 결과), KNOWN_ISSUES(KI-029 → 해결 KR-029), PROJECT_STRUCTURE
- 측정(바꾼 뒤, 같은 방법): 본전 트럭+신입 3명 4.8일(비용이 판매의 61%) · 트럭+베테랑 3명 2.0일(38%) · 굴착기+트럭 2.6일(34%) · 굴착기+트럭+광부 3명 1.8일(31%) · 장비 2세트 4.5일(44%, 두 번째 굴착기가 금이 절반도 안 되는 광맥 A를 팜) · 굴착기+트럭을 사고 남은 돈 $1,950을 모두 뺀 $0 시작: 첫 자정 전 금 판매로 비용을 내고 3일 뒤 $10,586(적자 탈출 가능)
- 테스트 결과: 컴파일 오류 0 / EditMode 861/861 통과 / PlayMode 355 통과·0 실패·8 건너뜀(원래 건너뛰는 느린 테스트와 비교표 7개) — 처음 전체 실행에서 3개 실패(새 금값·남은 돈) → 고친 뒤 해당 3묶음 7/7, 전체 다시 355/0/8 / 테스트 뒤 EditorSettings 되돌림, 장면 바뀜 없음, 한글 글꼴 2,458자, 에디터 저장 파일 그대로 / 보통 빌드 step132.apk(62.2 MB) 성공
- 휴대폰: 실행 중이던 게임을 홈으로 저장 후 닫고 저장 2개 백업(Builds/phone132_before, md5 같음) → step132.apk 설치 → 저장 지우고 새 게임 → 개발자가 새 게임으로 플레이하고 "확인완료"
- 알아 둘 것: 급여는 고용할 때 정해져 저장되므로 예전 저장의 광부는 예전 급여 그대로
- 커밋: STEP 132 커밋(`git log --grep "STEP 132"`), GitHub push
- 다음 작업: 완료 기록

## STEP 132 — 경제 및 인력 밸런스 (완료)
- 날짜: 2027-01-02
- 변경 내용: 개발자가 휴대폰에서 새 게임으로 새 밸런스(step132.apk)를 확인하고 "확인완료". ROADMAP 갱신
- 테스트 결과: 개발자 확인 통과(자동 테스트·측정은 위 기록 그대로)
- 커밋: 이 기록 커밋
- 다음 작업: STEP 133 습격 및 전체 게임성 밸런스 — 계획 승인 대기

## STEP 133 — 습격 및 전체 게임성 밸런스 (TEST_PENDING)
- 날짜: 2027-01-02
- 개발자 결정: "시작해"(휴대폰은 지금 게임 유지, A안) / "추천대로 해주고 테스트는 미룰께" — 습격 1안(도둑이 날짜와 함께 늘고 경비원 $800·하루 $180), 광맥 4배, KI-038·KI-046 그대로 둠, 외부 이용자 테스트는 STEP 147로 미룸 / "설치해줘"(지금 저장 유지)
- 측정(바꾸기 전, 습격 5번씩·창고 500 g·1일째): 경비원 없음 도둑 14명 중 0명 잡음·한 번에 $3,500 손실 · 1명 $1,500 · 2명 $250 · 2명 창고 방어 $0 · 4명 $0 / 게임 15일(굴착기+트럭+광부 3명+경비원 2명): 5일째 $2,800 → 19일째 $63,117, 습격 4번 모두 잡음, 광맥 B 하루 약 25 t 줄어 약 24일에 바닥
- 변경 내용:
  - Raid/RaidRules: 선택 인자 ExtraThiefEveryDays·MaxExtraThieves와 ThievesOn(day) 추가, 기본값 7일마다 1명씩 최대 2명 더(1~7일 2~3명 · 8~14일 3~4명 · 15일부터 4~5명) / RaidSchedule: 그날의 도둑 수 범위로 계획 / ThiefSpawner 최대 6명
  - Workers/GuardSystem·GuardRules: 경비원 고용비 $500 → $800, 하루 $120 → $180 (장면 TestMine도 같은 값, 도둑 최대 3 → 6)
  - Data/Configs/OreVeins: 시험 광맥 A 800 t → 3,200 t, B 500 t → 2,000 t (B 약 80일)
  - Tests: EditMode TestVeinCards(규칙 테스트용 예전 크기 광맥 복사본) 새로 만들고 광맥 규칙 테스트가 사용, 광맥 크기·습격 기본값 테스트 갱신, 도둑 증가 테스트 2개 추가 / PlayMode GuardPost·MiningSystem·Raid·VeinInfoPanel 새 숫자, MvpJourney 경비원 2명 고용 전 개발용 돈 $2,000 / RaidReportTests([Explicit]) 새로 만듦, BalanceReportTests에 15일 측정과 자동 수리 추가
  - 문서: GAME_DESIGN(광맥 크기·습격 밸런스), KNOWN_ISSUES(KI-038 → KR-038 그대로 둠, KI-046 STEP 147에 다시 확인, 새 KI-048 오래 할 거리 부족, 새 KI-049 Oswald 글꼴 말줄임표 경고), PROJECT_STRUCTURE
- 측정(바꾼 뒤): 1일째는 위와 같음(경비원 임금 하루 $180·$360·$720) / 15일째 경비원 2명 도둑 21명 중 14명·한 번에 $1,750 · 4명 22명 중 21명·$250 · 4명 창고 방어 23명 모두·$0 → 초반엔 2명으로 충분, 후반엔 3~4명이나 창고 방어 명령 필요
- 테스트 결과: 컴파일 오류 0 / EditMode 868/868 통과 / PlayMode 처음 전체 354 통과·1 실패(MvpJourney 경비원 살 돈 부족) → 고친 뒤 해당 묶음과 RaidReportTests 10/10 → 전체 다시 355 통과·0 실패·18 건너뜀(원래 건너뛰는 느린 테스트와 측정표) / 테스트 뒤 EditorSettings 되돌림, 장면 바뀜 없음, 화질 단계 1, 한글 글꼴 2,458자, 에디터 저장 파일 그대로 / 보통 빌드 step133.apk(62.2 MB) 성공
- 휴대폰: 실행 중이던 게임을 홈으로 저장 후 닫고 저장 2개 백업(Builds/phone133_before, md5 같음) → step133.apk 덮어 설치, 저장 md5 그대로 → 실행, 게임 오류 로그 0(Oswald 말줄임표 경고 4번은 STEP 121부터 있던 설정, KI-049)
- 알아 둘 것: 광맥 크기는 새 게임부터 적용(지금 저장의 광맥은 예전 크기), 이미 고용한 경비원은 예전 임금 그대로
- 미실행: 외부 이용자 테스트(STEP 147로 미룸), 개발자의 자세한 휴대폰 확인 결과
- 다음 작업: 개발자 승인 후 완료

## STEP 133 — 습격 및 전체 게임성 밸런스 (완료)
- 날짜: 2027-01-02
- 변경 내용: step133.apk 설치 뒤 개발자가 "다음 진행해줘"로 진행을 승인(자세한 휴대폰 확인 결과는 따로 받지 않음). ROADMAP 갱신
- 테스트 결과: 자동 테스트·측정은 위 기록 그대로, 개발자 진행 승인
- 커밋: STEP 133 커밋(`git log --grep "STEP 133"`), GitHub push
- 다음 작업: STEP 134 온라인 서비스 및 보안 설계 — 계획 승인 대기

## STEP 134 — 온라인 서비스 및 보안 설계 (완료)
- 날짜: 2027-01-02
- 개발자 결정: 계획 "시작해" / 결정 4개 "추천대로" — ① 서비스 Unity Gaming Services ② 시즌 매주 월요일 0시 UTC(한국 오전 9시) ③ 서버 검사 방식(Cloud Code) ④ 게스트로 시작, 원하면 Google Play Games 연결
- 조사(공식 페이지, 2027-01-02): UGS 가격(Authentication·Leaderboards 무료, Cloud Code 월 100만 번·20시간 무료), Cloud Code 서버 권한·부정행위 방지·Access Control(플레이어의 랭킹 쓰기 금지), Leaderboards 기능(합계 방식·예약 초기화·지난 시즌 보관), Authentication(게스트·Google Play Games·계정 연결·삭제·닉네임) / PlayFab 가격(개발 모드 평생 1,000명, Standard 월 $99), CloudScript는 Azure 구독 따로, Unity SDK 문서 이전 중
- 변경 내용: 새 문서 ONLINE_DESIGN.md(서비스 비교·비용 예상·점수 보고 흐름·서버 검사 7가지·남는 한계·데이터 보호·결정) / GAME_DESIGN 온라인 경쟁, DEPENDENCIES 온라인 서비스 줄, PROJECT_STRUCTURE 루트 문서, CLAUDE.md 참고 문서 목록에 ONLINE_DESIGN.md
- 테스트 결과: 설계 단계라 코드·빌드·테스트 없음(미실행 — 해당 없음)
- 확인하지 못한 것: 서비스별 호출 속도 제한 숫자, 랭킹 예약 초기화 설정 방법·보관 개수, UGS 신용카드 필요 여부 → STEP 135
- 커밋: STEP 134 커밋(`git log --grep "STEP 134"`), GitHub push
- 다음 작업: STEP 135 온라인 프로젝트 연결 — 계획 승인 대기
