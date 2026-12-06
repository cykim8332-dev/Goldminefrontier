# ROADMAP — 150단계 개발 계획과 진행 상태

> 각 단계의 세부 작업 항목과 완료 기준은 **MASTER_PLAN_150.md "단계별 상세 계획"**에 원문 그대로 있다. 이 문서는 진행 상태와 계획 변경을 관리한다.
> 상태: `NOT_STARTED` · `IN_PROGRESS` · `TEST_PENDING` · `BLOCKED` · `COMPLETED`. 단계 완료 시 상태와 날짜를 갱신하고 DEVELOPMENT_LOG.md에 기록한다.

## 현재 위치
- 마지막 완료: STEP 031 (2026-12-06)
- 진행 중: STEP 032 (TEST_PENDING — 개발자 화면 확인 대기)
- 다음 예정: STEP 032 (공통 입력 시스템)

## 승인된 계획 변경 기록

| 날짜 | 변경 내용 | 사유 |
|---|---|---|
| 2026-12-01 | STEP 017(Git 저장소 초기화)을 STEP 009 직후로 앞당겨 진행 | 규칙 54(Git 백업 확인 후 주요 변경 시작) 준수. STEP 013·014 설정 변경 전 백업 필요 |
| 2026-12-02 | STEP 010(Android 실기기 연결)을 보류하고 STEP 011~016을 먼저 진행(B안) | 테스트 기기 미보유. 2026-12-06 기기 준비되어 STEP 010 완료 |
| 2026-12-06 | STEP 016에서 원본 계획을 역할별 문서 10개로 분리, MASTER_PLAN_150.md는 원문 보존용으로 유지 | PART G 문서 관리 기준 |

## 마일스톤
| 완료 단계 | 마일스톤 |
|---|---|
| 020 | 최초 모바일 실행 |
| 028 | 오류 예방 기반 |
| 044 | 게임 핵심 기반 (카메라, 시간, 자금, 재고) |
| 067 | 광부 전략 시스템 |
| 089 | 금광 경영 핵심 / **핵심 재미 검증** |
| 097 | 자유 건설 |
| 110 | **최초 플레이 가능한 MVP** |
| 119 | 반실사 3D 그래픽 |
| 133 | 모바일 게임 완성도 |
| 140 | 온라인 경쟁 |
| 149 | **상업적 성공 가능성 검증** |
| 150 | 북미 정식 출시 |

## 단계별 상태

### PHASE 01. 개발 환경 및 AI 설정 (STEP 001~010)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 001 | 개발 PC 환경 분석 | COMPLETED | 2026-12-01 |
| 002 | Unity Hub 설치 및 계정 설정 | COMPLETED | 2026-12-01 |
| 003 | Unity 6 버전 확정 및 설치 | COMPLETED | 2026-12-01 |
| 004 | Android 개발 모듈 설치 | COMPLETED | 2026-12-01 |
| 005 | C# 코드 편집기 설정 | COMPLETED | 2026-12-01 |
| 006 | Claude Code 설치 및 인증 | COMPLETED | 2026-12-01 |
| 007 | Claude Code 작업 권한 설정 | COMPLETED | 2026-12-01 |
| 008 | 터미널 기본 사용법 | COMPLETED | 2026-12-02 |
| 009 | Git 설치 및 기본 설정 | COMPLETED | 2026-12-02 |
| 010 | Android 실기기 연결 | COMPLETED | 2026-12-06 |

### PHASE 02. 프로젝트 및 안전 관리 (STEP 011~020)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 011 | Unity URP 프로젝트 생성 | COMPLETED | 2026-12-02 |
| 012 | Unity 에디터 기본 학습 | COMPLETED | 2026-12-02 |
| 013 | 모바일 기본 프로젝트 설정 | COMPLETED | 2026-12-02 |
| 014 | 프로젝트 폴더 구조 생성 | COMPLETED | 2026-12-06 |
| 015 | 패키지 및 의존성 관리 | COMPLETED | 2026-12-06 |
| 016 | AI 개발 지침 파일 생성 | COMPLETED | 2026-12-06 |
| 017 | Git 저장소 초기화 | COMPLETED | 2026-12-02 |
| 018 | 백업 및 복구 체계 | COMPLETED | 2026-12-06 |
| 019 | 자동 검사 및 테스트 환경 | COMPLETED | 2026-12-06 |
| 020 | 최초 Android 빌드 | COMPLETED | 2026-12-06 |

### PHASE 03. 공통 코드 및 데이터 설계 (STEP 021~028)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 021 | 전체 시스템 의존 관계 설계 | COMPLETED | 2026-12-06 |
| 022 | 네임스페이스 및 코드 규격 | COMPLETED | 2026-12-06 |
| 023 | 게임 초기화 시스템 | COMPLETED | 2026-12-06 |
| 024 | 공통 고유 ID 시스템 | COMPLETED | 2026-12-06 |
| 025 | 정적 설정 데이터 구조 | COMPLETED | 2026-12-06 |
| 026 | 런타임 데이터 구조 | COMPLETED | 2026-12-06 |
| 027 | 저장 데이터 기본 규격 | COMPLETED | 2026-12-06 |
| 028 | 공통 이벤트 및 진단 시스템 | COMPLETED | 2026-12-06 |

### PHASE 04. 광산 맵과 카메라 (STEP 029~036)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 029 | 테스트 광산 Scene 제작 | COMPLETED | 2026-12-06 |
| 030 | 월드 좌표 및 에셋 크기 규격 | COMPLETED | 2026-12-06 |
| 031 | 쿼터뷰 카메라 구성 | COMPLETED | 2026-12-06 |
| 032 | 공통 입력 시스템 | TEST_PENDING |  |
| 033 | 카메라 이동 | NOT_STARTED |  |
| 034 | 카메라 확대 및 축소 | NOT_STARTED |  |
| 035 | 카메라 회전 | NOT_STARTED |  |
| 036 | 오브젝트 선택 및 모바일 테스트 | NOT_STARTED |  |

### PHASE 05. 게임 시간·자금·재고 (STEP 037~044)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 037 | 공통 게임 시간 관리자 | NOT_STARTED |  |
| 038 | 일시 정지 및 배속 | NOT_STARTED |  |
| 039 | 자금 데이터 및 단위 | NOT_STARTED |  |
| 040 | 중앙 경제 시스템 | NOT_STARTED |  |
| 041 | 자원 데이터 규격 | NOT_STARTED |  |
| 042 | 중앙 재고 및 저장 용량 | NOT_STARTED |  |
| 043 | 안전한 자원 이전 시스템 | NOT_STARTED |  |
| 044 | 경제·재고 HUD 및 자동 테스트 | NOT_STARTED |  |

### PHASE 06. 광맥 및 기본 채굴 (STEP 045~051)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 045 | 광맥 설정 데이터 | NOT_STARTED |  |
| 046 | 광맥 런타임 상태 | NOT_STARTED |  |
| 047 | 광맥 Prefab 및 배치 | NOT_STARTED |  |
| 048 | 광맥 상세 정보 UI | NOT_STARTED |  |
| 049 | 기본 채굴 계산 로직 | NOT_STARTED |  |
| 050 | 광석 배치 및 품위 보존 | NOT_STARTED |  |
| 051 | 채굴 및 광석 재고 통합 테스트 | NOT_STARTED |  |

### PHASE 07. 광부 채용 및 능력치 (STEP 052~060)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 052 | 광부 기본 데이터 | NOT_STARTED |  |
| 053 | 광부 능력치 범위 및 검증 | NOT_STARTED |  |
| 054 | 광부 유형 설정 | NOT_STARTED |  |
| 055 | 채용 후보 생성 | NOT_STARTED |  |
| 056 | 채용 시장 및 후보 갱신 | NOT_STARTED |  |
| 057 | 광부 채용 거래 | NOT_STARTED |  |
| 058 | 채용 및 능력치 비교 UI | NOT_STARTED |  |
| 059 | 고용 광부 목록 및 해고 | NOT_STARTED |  |
| 060 | 급여 및 인력 경영 테스트 | NOT_STARTED |  |

### PHASE 08. 광부 작업 AI 및 성장 (STEP 061~067)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 061 | 캐릭터 이동 기반 | NOT_STARTED |  |
| 062 | 광부 Prefab 및 데이터 연결 | NOT_STARTED |  |
| 063 | 광부 상태 머신 | NOT_STARTED |  |
| 064 | 광부 작업 배정 | NOT_STARTED |  |
| 065 | 능력치 기반 자동 채굴 | NOT_STARTED |  |
| 066 | 피로도 및 자동 휴식 | NOT_STARTED |  |
| 067 | 경험치·성장 및 통합 테스트 | NOT_STARTED |  |

### PHASE 09. 산업 장비 및 차량 (STEP 068~075)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 068 | 산업 장비 설정 데이터 | NOT_STARTED |  |
| 069 | 장비 런타임 상태 | NOT_STARTED |  |
| 070 | 장비 구매 및 등록 | NOT_STARTED |  |
| 071 | 굴착기 기본 기능 | NOT_STARTED |  |
| 072 | 장비 운전원 배정 | NOT_STARTED |  |
| 073 | 덤프트럭 기본 Prefab | NOT_STARTED |  |
| 074 | 차량 경로 이동 | NOT_STARTED |  |
| 075 | 연료·내구도·수리 | NOT_STARTED |  |

### PHASE 10. 자동 운송 시스템 (STEP 076~082)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 076 | 물류 작업 및 운송 요청 | NOT_STARTED |  |
| 077 | 적재 및 하역 위치 예약 | NOT_STARTED |  |
| 078 | 광석 적재 | NOT_STARTED |  |
| 079 | 광석 하역 | NOT_STARTED |  |
| 080 | 차량 자동 운송 상태 머신 | NOT_STARTED |  |
| 081 | 차량 충돌 및 정체 처리 | NOT_STARTED |  |
| 082 | 물류 통합 및 무결성 테스트 | NOT_STARTED |  |

### PHASE 11. 광석 가공 및 금 생산 (STEP 083~089)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 083 | 쇄석기 기본 시스템 | NOT_STARTED |  |
| 084 | 금 추출 및 회수 계산 | NOT_STARTED |  |
| 085 | 금 창고 및 생산 완료 처리 | NOT_STARTED |  |
| 086 | 금 판매 거래 | NOT_STARTED |  |
| 087 | 통합 운영비 | NOT_STARTED |  |
| 088 | 경영 통계 및 생산 병목 | NOT_STARTED |  |
| 089 | 핵심 경영 게임성 검증 | NOT_STARTED |  |

### PHASE 12. 자유 건설 및 확장 (STEP 090~097)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 090 | 건물 설정 및 런타임 데이터 | NOT_STARTED |  |
| 091 | 숨겨진 건설 그리드 | NOT_STARTED |  |
| 092 | 건설 미리보기 | NOT_STARTED |  |
| 093 | 건설 가능 여부 검증 | NOT_STARTED |  |
| 094 | 건설 거래 및 시설 등록 | NOT_STARTED |  |
| 095 | 도로 및 동적 이동 경로 | NOT_STARTED |  |
| 096 | 건물 이동 및 철거 | NOT_STARTED |  |
| 097 | 시설 업그레이드 및 건설 통합 테스트 | NOT_STARTED |  |

### PHASE 13. 도둑 습격 및 전략 디펜스 (STEP 098~106)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 098 | 전투 데이터 및 진영 | NOT_STARTED |  |
| 099 | 공격·피해·제압 처리 | NOT_STARTED |  |
| 100 | 경비원 채용 및 배치 | NOT_STARTED |  |
| 101 | 경비원 자동 행동 AI | NOT_STARTED |  |
| 102 | 도둑 침입 AI | NOT_STARTED |  |
| 103 | 자동 전투 및 전략 명령 | NOT_STARTED |  |
| 104 | 금 탈취 거래 | NOT_STARTED |  |
| 105 | 금 회수 및 도난 확정 | NOT_STARTED |  |
| 106 | 랜덤 습격 및 방어 통합 | NOT_STARTED |  |

### PHASE 14. 저장·복원 및 MVP 검증 (STEP 107~110)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 107 | 전체 저장 데이터 통합 | NOT_STARTED |  |
| 108 | 안전한 저장 및 자동 저장 | NOT_STARTED |  |
| 109 | 불러오기 및 데이터 복원 | NOT_STARTED |  |
| 110 | 최초 MVP 전체 통합 테스트 | NOT_STARTED |  |

### PHASE 15. 반실사 3D 그래픽 (STEP 111~119)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 111 | 최종 아트 디렉션 확정 | NOT_STARTED |  |
| 112 | AI 3D 모델 제작 파이프라인 | NOT_STARTED |  |
| 113 | Unity 모델 임포트 및 검증 | NOT_STARTED |  |
| 114 | 광부 캐릭터 모델 적용 | NOT_STARTED |  |
| 115 | 경비원 및 도둑 모델 적용 | NOT_STARTED |  |
| 116 | 리깅 및 이동 애니메이션 | NOT_STARTED |  |
| 117 | 작업 및 전투 애니메이션 | NOT_STARTED |  |
| 118 | 산업 장비 모델 및 작동 연출 | NOT_STARTED |  |
| 119 | 건물·광산 환경·조명 통합 | NOT_STARTED |  |

### PHASE 16. UI·사운드·튜토리얼 (STEP 120~126)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 120 | 최종 UI 디자인 규격 | NOT_STARTED |  |
| 121 | 메인 HUD 및 메뉴 | NOT_STARTED |  |
| 122 | 광부·장비·경영 상세 UI | NOT_STARTED |  |
| 123 | 건설 및 전투 UI | NOT_STARTED |  |
| 124 | 게임 시각 효과 | NOT_STARTED |  |
| 125 | 사운드 및 배경 음악 | NOT_STARTED |  |
| 126 | 튜토리얼 및 다국어 | NOT_STARTED |  |

### PHASE 17. 모바일 최적화 및 밸런스 (STEP 127~133)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 127 | 실제 모바일 성능 측정 | NOT_STARTED |  |
| 128 | 메시 및 렌더링 최적화 | NOT_STARTED |  |
| 129 | 텍스처 및 메모리 최적화 | NOT_STARTED |  |
| 130 | AI 및 생산 로직 최적화 | NOT_STARTED |  |
| 131 | 모바일 안정성 및 부하 테스트 | NOT_STARTED |  |
| 132 | 경제 및 인력 밸런스 | NOT_STARTED |  |
| 133 | 습격 및 전체 게임성 밸런스 | NOT_STARTED |  |

### PHASE 18. 온라인 서버 및 랭킹 (STEP 134~140)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 134 | 온라인 서비스 및 보안 설계 | NOT_STARTED |  |
| 135 | 온라인 프로젝트 연결 | NOT_STARTED |  |
| 136 | 플레이어 인증 및 계정 | NOT_STARTED |  |
| 137 | 주간 생산량 및 시즌 데이터 | NOT_STARTED |  |
| 138 | 랭킹 서버 및 화면 | NOT_STARTED |  |
| 139 | 서버 검증 및 부정행위 방지 | NOT_STARTED |  |
| 140 | 시즌 보상 및 온라인 통합 테스트 | NOT_STARTED |  |

### PHASE 19. 수익화 및 이용자 분석 (STEP 141~145)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 141 | 보상형 광고 | NOT_STARTED |  |
| 142 | 인앱 결제 | NOT_STARTED |  |
| 143 | 이용자 행동 분석 | NOT_STARTED |  |
| 144 | 오류 수집 및 개인정보 보호 | NOT_STARTED |  |
| 145 | 수익화 및 공정성 통합 테스트 | NOT_STARTED |  |

### PHASE 20. 해외 테스트 및 정식 출시 (STEP 146~150)

| 단계 | 이름 | 상태 | 완료일 |
|---|---|---|---|
| 146 | Google Play 출시 준비 | NOT_STARTED |  |
| 147 | 비공개 테스트 및 출시 후보 빌드 | NOT_STARTED |  |
| 148 | 해외 소프트런치 | NOT_STARTED |  |
| 149 | 시장 데이터 분석 및 개선 | NOT_STARTED |  |
| 150 | 북미 정식 출시 및 운영 | NOT_STARTED |  |

