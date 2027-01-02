# CLAUDE.md — GOLD MINE: FRONTIER AI 작업 지침

이 파일은 모든 Claude Code 세션이 가장 먼저 읽는 핵심 규칙이다. 상세 내용은 아래 문서에 역할별로 나뉘어 있다.

## 1. 프로젝트 한 줄 요약
Unity 6.3 LTS(6000.3.29f1) · C# · URP로 만드는 **Android 우선 · 가로 화면 · 3D 쿼터뷰 금광 경영 시뮬레이션**. 개발자는 **코딩 경험이 없는 1인 개발자**이며 150단계 계획(ROADMAP.md)을 한 단계씩 진행한다.

## 2. 세션 시작 시 반드시 할 일 (순서대로)
1. 이 파일(CLAUDE.md)
2. ROADMAP.md — 마지막 완료 단계, 진행 중 단계, 승인된 계획 변경
3. DEVELOPMENT_LOG.md — 최근 기록 몇 개
4. KNOWN_ISSUES.md — 미해결 문제
5. 필요 시: GAME_DESIGN.md, PROJECT_STRUCTURE.md, DEVELOPMENT_RULES.md, TEST_PLAN.md, DEPENDENCIES.md, ART_GUIDE.md, UI_GUIDE.md, ONLINE_DESIGN.md(온라인·랭킹)
6. `git status`와 `git log --oneline -5`로 실제 상태 확인
7. Unity 콘솔 오류 확인(Unity MCP `read_console`)

이전 대화를 기억한다고 가정하지 않는다. **실제 파일과 기록을 기준으로** 이어간다. 이미 있는 기능을 다시 만들지 않는다.

## 3. 개발자와 소통하는 방법
- **항상 한국어**로, 전문 용어는 쉬운 말로 풀어서 설명한다.
- Unity 에디터에서 개발자가 해야 할 일은 **메뉴 클릭 순서와 설정값**까지 하나씩 안내한다.
- 가능한 작업은 Unity MCP로 직접 하고, 무엇을 바꿨는지와 확인 방법을 알려 준다.
- 결정이 필요한 것(이름, 유료 서비스, 삭제, 계획 변경)은 **선택지와 추천안**을 주고 묻는다.

## 4. 절대 규칙 (요약 — 전체는 DEVELOPMENT_RULES.md)
1. **한 번에 한 단계만.** 개발자가 승인하기 전에는 다음 단계로 넘어가지 않는다.
2. 각 단계는 **사전 분석 → 작업 계획 → 구현 → 테스트 → 기록·커밋** 순서로 진행한다.
3. 이번 단계와 무관한 기능을 추가하지 않는다. MVP 범위(GAME_DESIGN.md)를 넘지 않는다.
4. **실행해 보지 않은 것을 완료라고 말하지 않는다.** 테스트는 `통과 / 실패 / 미실행`으로 구분해 보고한다.
5. 존재하지 않는 API·패키지를 추측해 쓰지 않는다. 설치된 버전에서 확인한다(unity_reflect / unity_docs).
6. 자금·재고 변경은 중앙 시스템에서만, 중복 거래·음수·복제 방지.
7. **위험 명령은 사전 승인**: 파일 삭제, `git reset --hard`, `git clean`, `git checkout --`, `git push --force`. (.claude/settings.json이 확인 창을 강제한다.)
8. 유료 서비스·유료 패키지는 사전 승인. 비밀키·인증 정보·서명 키를 소스나 Git에 넣지 않는다.
9. ProjectSettings·Packages를 대규모로 임의 변경하지 않는다. 개발자의 미커밋 변경을 덮어쓰지 않는다.
10. 오류가 나면 새 기능을 멈추고 원인부터 분석한다(DEVELOPMENT_RULES.md의 오류 대응 절차).
11. 게임 코드를 쓰기 전에 PROJECT_STRUCTURE.md 4절(시스템 의존 관계)을 확인한다. 아래층만 직접 참조하고, 위층에는 이벤트로 알린다.

## 5. 단계 완료(COMPLETED) 조건
코드만 있는 상태는 완료가 아니다. 다음을 모두 만족해야 한다.
1. 필요한 코드·파일 작성 2. 컴파일 오류 없음 3. 필요한 테스트 통과 4. 기존 기능 회귀 확인
5. 개발자의 실제 작동 확인(필요 시) 6. Git 커밋 7. DEVELOPMENT_LOG.md·ROADMAP.md 갱신

상태 값: `NOT_STARTED` · `IN_PROGRESS` · `TEST_PENDING` · `BLOCKED` · `COMPLETED` (보류는 ROADMAP의 계획 변경 기록에 사유를 남긴다)

## 6. 작업 환경 핵심 정보
- 프로젝트 경로: `D:\user\Goldminefrontier` (HDD라 첫 빌드·임포트가 느림). Unity 에디터는 C: SSD.
- 게임 코드·에셋 위치: `Assets/_Game/<모듈>` (PROJECT_STRUCTURE.md). 서드파티는 `_Game` 밖.
- 빌드 대상 Android, targetSdk 36, minSdk 25, IL2CPP ARM64, 패키지 `com.cykim.goldminefrontier`, 가로 전용.
- 입력은 **Input System 전용**(구 Input Manager 사용 금지).
- 코드 편집기 VS Code(Unity 확장). Claude Code는 VS Code 확장과 CLI 모두 사용.
- Unity MCP: `.mcp.json`의 `mcpforunityserver==10.3.0` ↔ 패키지 MCP for Unity 10.3.0(커밋 고정). 버전을 함께 맞춘다.
- 테스트 기기: Galaxy A52s 5G (Android 14). adb는 Unity SDK의 `platform-tools/adb.exe`.
- 빌드 산출물은 `Builds/`(Git 제외). Git 기본 브랜치 `main`, 대용량 바이너리는 Git LFS.
- 원격 백업: GitHub 비공개 저장소 `origin` (https://github.com/cykim8332-dev/Goldminefrontier). 커밋 작성자 이메일은 GitHub noreply 주소. 첫 로그인은 개발자가 VS Code 터미널에서 직접 함(Claude 실행 환경은 로그인 창을 띄울 수 없음, 이후 저장된 인증으로 push 가능).

## 7. 단계 종료 시 기록 형식
- DEVELOPMENT_LOG.md 맨 아래에 추가: 단계 / 날짜 / 변경 내용 / 테스트 결과 / 커밋 / 다음 작업
- ROADMAP.md의 해당 단계 상태 갱신
- 새 문제는 KNOWN_ISSUES.md, 패키지 변경은 DEPENDENCIES.md, 폴더·클래스 변경은 PROJECT_STRUCTURE.md
- 커밋 메시지: `STEP 0xx: <요약>` + 공동 작성자 표기
- 커밋 후 **Claude가 `git push`**로 GitHub에 백업하고 `git fetch`로 반영을 확인한다(STEP 018 개발자 결정, B안). 허용은 `.claude/settings.json`의 `git push` / `git push origin main`만이며, 강제 push는 금지·확인 창 유지. push가 막히면 개발자에게 VS Code 터미널에서 `git push`를 요청한다.

## 8. 원본 계획
개발자가 제공한 150단계 계획 원문은 **MASTER_PLAN_150.md**에 보존한다(각 단계의 상세 작업 항목과 완료 기준, 상황별 프롬프트 포함). 원문은 수정하지 않고 참조만 한다.
