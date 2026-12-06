# KNOWN_ISSUES — 알려진 문제와 할 일

> 새 문제는 아래 표에 추가하고, 해결되면 상태를 `해결`로 바꾸고 해결 단계를 적는다.
> 심각도: 높음(진행 차단) / 중간(특정 단계 전 해결 필요) / 낮음(동작 영향 없음)

## 미해결
| ID | 내용 | 관련 파일/위치 | 심각도 | 해결 시점 | 상태 |
|---|---|---|---|---|---|
| KI-001 | ClaudeCodeForUnity의 구식 API 경고 CS0618 4건 (GetApplicationIdentifier 등). 서드파티라 수정하지 않음 | Assets/DropBearGames/ClaudeCodeForUnity/Editor/Tools/ProjectSettingsTool.cs | 낮음 | 도구 업데이트 시 | 미해결 |
| KI-002 | 30FPS 목표는 설정 메뉴가 없어 코드로 지정해야 함 (`Application.targetFrameRate = 30`) | Assets/_Game/Core (예정) | 중간 | STEP 023 게임 초기화 | 미해결 |
| KI-003 | 안전 영역 밖까지 렌더링(renderOutsideSafeArea = on) → 노치·펀치홀에 UI가 가려질 수 있음 | ProjectSettings (Android) | 중간 | UI 단계(STEP 044 HUD / 120) | 미해결 |
| KI-004 | 미사용 패키지 유지 중: AI Inference, Version Control(collab-proxy), Multiplayer Center, Rider (개발자 결정) | Packages/manifest.json | 낮음 | 필요 시 재검토 | 미해결 |
| KI-005 | 프로젝트가 HDD에 있어 첫 빌드 약 25분, 이후 약 7분. C: SSD 여유 약 54GB | D:\user\Goldminefrontier | 낮음 | 필요 시 SSD 이전 검토 | 미해결 |
| KI-006 | Git 작성자 이메일이 로컬 전용 가짜 주소(goldminedev@users.noreply.local) | 전역 git config | 낮음 | STEP 018 원격 저장소 연결 시 GitHub noreply로 교체 | 미해결 |
| KI-007 | Unity Personal 라이선스 조건(매출·투자 한도)을 출시 전 공식 문서로 재확인 필요 | — | 중간 | STEP 146 출시 준비 | 미해결 |
| KI-008 | 테스트 기기(Galaxy A52s) 보안 업데이트 종료(2025-09) → 테스트 전용으로만 사용. 엑시노스/Mali 기기 추가 테스트 권장 | — | 낮음 | STEP 131 / 147 | 미해결 |
| KI-009 | Target API 36 고정. 출시 시점 Google Play 요구 수준(API 37 가능성) 재확인 | ProjectSettings (Android) | 중간 | STEP 146 | 미해결 |
| KI-010 | Unity 창이 비활성일 때 에디터가 절전되어 MCP로 플레이 모드를 돌려도 프레임이 거의 진행되지 않음 → 시간 의존 자동 검증 시 주의 | — | 낮음 | STEP 019 테스트 환경 설계 시 고려 | 미해결 |
| KI-011 | Git이 텍스트 파일 줄바꿈 LF→CRLF 경고를 표시함(동작 영향 없음) | .gitattributes | 낮음 | 필요 시 정리 | 미해결 |

## 해결됨
| ID | 내용 | 해결 단계 |
|---|---|---|
| KR-001 | Active Input Handling = Both로 Android 빌드 경고 → Input System 전용으로 전환 | STEP 004 추가 정리 (2026-12-01), STEP 013 빌드에서 경고 미표시 확인 |
| KR-002 | MCP for Unity 패키지가 git #main 추종 → 10.3.0 커밋으로 고정 | STEP 015 |
| KR-003 | 장면 이동 후 EditorBuildSettings.asset에 옛 경로 잔존 → 새 경로로 저장 | STEP 014 |
