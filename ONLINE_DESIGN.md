# ONLINE_DESIGN — 온라인 서비스 및 보안 설계 (STEP 134)

> 주간 금 생산량 랭킹(STEP 135~140)을 만들기 위한 설계 문서다. 실제 연결·코드는 STEP 135부터.
> 조사일: 2027-01-02, 공식 페이지 기준(아래 "출처"). 가격·한도는 바뀔 수 있으므로 **STEP 135 연결 전에 다시 확인**한다.
> 상태: **확정** (2027-01-02, 개발자 결정 "추천대로" — 6절)

## 1. 무엇을 만드는가 (GAME_DESIGN 온라인 경쟁)
- 플레이어는 게스트로 자동 로그인 → 닉네임 → 한 주 동안 **새로 만든 금(g)**으로 순위 경쟁
- 점수 = 금 가공 시설이 금 창고에 넣은 금의 합. **판매·도난 회수는 빼고**, 앱을 꺼 둔 동안은 생산이 없음(GAME_DESIGN 저장 — 앱 종료 중 생산 없음)
- 시즌 보상은 외형·명예 중심(STEP 140). 게임은 지금처럼 **오프라인에서도 전부 동작**하고, 온라인은 점수를 보내고 순위를 보는 부분만

## 2. 서비스 비교

| 항목 | Unity Gaming Services (UGS) | PlayFab (Microsoft) |
|---|---|---|
| 로그인 | Authentication **무료**. 게스트(익명) 로그인, Google Play Games 로그인(안드로이드), 게스트 계정에 나중에 연결, 계정 삭제 기능(DeleteAccountAsync), 닉네임(최대 50자, 뒤에 #12345 자동) | 게스트·플랫폼 로그인 있음 |
| 랭킹 | Leaderboards **무료**(공정 사용: 조직당 월 1,000만 명까지). 높은순/낮은순, 최고 점수·최근 점수·**합계** 방식, **예약 초기화와 지난 시즌 보관**, 등급(골드/실버 등) | Leaderboards v2: 초기화할 때마다 새 버전, 지난 버전은 조회만. 쓰기 100만 건당 $0.50 |
| 서버 계산 | Cloud Code: 월 **100만 번 호출·20 계산 시간 무료**, 넘으면 100만 번당 $1.50·계산 1초당 $0.00002 | CloudScript(Azure Functions): **Azure 구독을 따로 만들어야 함**(별도 청구) |
| 무료 범위 | 서비스마다 무료 한도가 따로 | 개발 모드는 **게임당 평생 플레이어 계정 1,000개**까지, 그 뒤 종량제·Standard 월 $99 |
| 점수 조작 막기 | Access Control로 **플레이어가 랭킹에 직접 쓰지 못하게** 막고, Cloud Code만 씀(공식 권장 방식) | 확인한 페이지에 안내 없음 |
| Unity 연결 | Package Manager의 Unity Registry에서 설치(com.unity.services.leaderboards, Authentication 자동 포함), Unity 6 지원 | GitHub에서 SDK 내려받기, Unity 6 지원 여부가 확인한 페이지에 없음. 문서가 docs.xbox.com으로 옮겨 가는 중 |
| 신용카드 | 가격 페이지에 적혀 있지 않음 → STEP 135에서 확인 | 가격 페이지에 적혀 있지 않음 |

**추천: UGS.**
- 필요한 세 가지(로그인·랭킹·서버 검사)가 한곳에 있고, 모두 무료 한도 안에서 시작할 수 있다.
- PlayFab은 무료로는 플레이어 1,000명에서 막히고, 서버 계산에 Azure 계정이 하나 더 필요하다.
- Unity Registry에서 설치하므로 1인 개발자가 관리하기 쉽다.

## 3. 비용 예상 (UGS)
- 가정: 플레이 중 5분마다 점수 보고 1번, 한 사람이 하루 1시간 → 월 약 360번 호출, 호출당 계산 0.1초
- 무료 한도 안: 호출 기준 약 2,700명, 계산 시간 기준 약 2,000명까지 **월 $0**
- 1만 명이면: 호출 360만 번(넘는 260만 번 ≈ $3.9) + 계산 약 80시간(넘는 약 60시간 ≈ $4.3) → **월 약 $8**
- 로그인·랭킹·닉네임은 무료. 돈 드는 부분은 서버 검사(Cloud Code)뿐이고 STEP 140에서 실제로 잰다
- Analytics(STEP 143)는 월 5만 명 무료, 그 뒤 1명당 $0.0036 — 이번 범위가 아님

## 4. 점수 검증 방식 (서버 권한)

### 4-1. 기본 원칙
- 이 게임은 생산을 **폰 안에서** 계산한다. 그래서 폰이 보내는 숫자는 조작할 수 있다. 서버가 게임 전체를 대신 계산하는 방식(완전한 서버 권한)은 게임 전체를 서버에 다시 만들어야 해서 MVP 이후 범위다.
- 그래서 **"있을 수 있는 숫자인지" 서버가 검사**하는 방식을 쓴다. 조작을 완전히 막을 수는 없지만, 한계 이상으로 부풀리는 것은 막는다(MASTER_PLAN STEP 139: 클라이언트 데이터만으로 완전한 방지는 불가능).

### 4-2. 흐름
1. 게임은 금이 만들어질 때마다 **보고 대기 목록**에 더해 둔다(저장 파일에 함께 저장, 인터넷이 없어도 쌓임)
2. 약 5분마다(또는 앱을 내릴 때) 인터넷이 되면 Cloud Code에 보고: 시즌 ID · **보고 번호**(1, 2, 3…) · 게임 시간 범위(시작~끝 분) · 그동안 만든 금(mg)
3. Cloud Code가 검사한 뒤 통과한 만큼만 **서버에 저장된 그 플레이어의 시즌 합계**(Cloud Save)에 더하고 랭킹에 쓴다
4. 플레이어 앱은 랭킹에 **직접 쓸 수 없다**(Access Control: 플레이어 쓰기 금지, 읽기 허용)

### 4-3. 서버 검사 목록
| 검사 | 내용 | 막는 것 |
|---|---|---|
| 서버 시간 | 시즌은 **서버 시각**으로 정함. 폰 시계는 믿지 않음 | 폰 시계 바꾸기 |
| 보고 번호 | 이미 받은 번호는 무시(같은 보고를 다시 보내도 한 번만 더함) | 중복 제출·재시도 중복 |
| 게임 시간 속도 | 지난 보고 뒤 흐른 게임 시간 ≤ 흐른 실제 시간 × 최대 배속(3배, 현실 1초 = 게임 6분) + 여유 10% | 속도 조작(10배속 등) |
| 게임 하루 생산 한도 | 게임 하루 금 ≤ 시설을 다 키운 광산의 최대 생산량 × 여유(숫자는 STEP 139에서 측정) | 비정상 생산량 |
| 광맥 총량 | 한 광산의 누적 금 ≤ 광맥에 든 금 전부 × 회수율(지금 A 12,800 g + B 18,000 g → 최대 약 26,180 g) | 끝없는 생산 |
| 보고 빈도 | 1분에 1번까지(넘으면 거절, 게임은 다음에 다시 보냄) | 서버 과부하·비용 |
| 계정 분리 | 플레이어 ID는 로그인 토큰에서 서버가 읽음(앱이 보내는 ID는 안 믿음) | 남의 점수 바꾸기 |

- 검사에 걸리면 그 보고는 더하지 않고 기록만 남긴다(자동 차단은 하지 않고 STEP 139에서 기준을 정함)
- 인터넷 없이 오래 한 경우: 실제로 흐른 시간만큼의 한도 안이면 나중에 보내도 같은 시즌에 인정된다. 시즌이 끝난 뒤 도착한 지난 시즌 보고는 버린다

### 4-4. 남는 한계 (숨기지 않고 적어 둠)
- 앱을 고쳐서 **한도 바로 아래의 그럴듯한 숫자**를 보내는 것은 막을 수 없다
- 그래서 시즌 보상은 **외형·명예만**(돈이 되거나 게임을 유리하게 하는 보상 없음)으로 두고, 상위권의 이상한 기록은 STEP 139의 기록을 보고 직접 제외할 수 있게 한다
- 더 엄격한 경쟁(같은 조건의 온라인 모드 등)이 필요해지면 소프트런치(STEP 148~149) 결과를 보고 다시 정한다

## 5. 데이터 보호
- 모으는 정보: **익명 플레이어 ID · 닉네임 · 시즌별 금 생산량과 보고 기록**뿐. 실명·이메일·위치·연락처는 모으지 않음
- 닉네임: 공백 없이 최대 50자(UGS 규칙), 뒤에 #12345가 자동으로 붙음. 욕설 걸러내기는 STEP 136에서 정함
- 계정 삭제: 게임 안에서 삭제하면 로그인 계정(DeleteAccountAsync)과 **Cloud Save·랭킹 기록도 같이 지움**(UGS는 로그인 계정만 지우므로 나머지는 직접) — STEP 136·144
- 비밀 정보: 앱에는 **공개 프로젝트 ID만** 들어감. 서버 열쇠(서비스 계정 키)·Google 로그인 비밀값은 앱과 Git에 넣지 않고 Unity 대시보드에만 둠
- 개인정보 처리방침·Google Play 데이터 안전 신고는 STEP 144·146

## 6. 개발자 결정 (2027-01-02, "추천대로" — 굵은 글씨가 정해진 것)
1. 온라인 서비스: **UGS (추천)** / PlayFab
2. 시즌 기준 시각: **매주 월요일 0시 UTC, 한국 시각 월요일 오전 9시 (추천 — 북미·한국 모두 같은 시각에 끝남)** / 한국 시각 월요일 0시
3. 점수 검증: **4절의 서버 검사 방식 (추천)** / 앱이 직접 랭킹에 쓰기(가장 쉽지만 조작 가능) / 서버가 게임 전체 계산(MVP 이후 범위라 지금은 어려움)
4. 로그인: **게스트로 시작, 원하면 Google Play Games 연결 (추천)** / 처음부터 Google Play Games 로그인 필수

## 출처 (조사일 2027-01-02)
- https://unity.com/products/gaming-services/pricing
- https://docs.unity.com/en-us/cloud-code/server-authority · https://docs.unity.com/en-us/cloud-code/3.2/cheat-prevention.md · https://docs.unity.com/en-us/cloud-code/3.2/server-access-control
- https://docs.unity.com/en-us/leaderboards/get-started · https://docs.unity.com/en-us/leaderboards/features
- https://docs.unity.com/en-us/authentication/approaches-to-authentication · https://docs.unity.com/en-us/authentication/platform-signin/google-play-games · https://docs.unity.com/en-us/authentication/anonymous-auth-and-linking · https://docs.unity.com/en-us/authentication/delete-accounts · https://docs.unity.com/en-us/authentication/player-name-management
- https://developer.microsoft.com/en-us/games/products/playfab/pricing · https://learn.microsoft.com/en-us/gaming/playfab/features/automation/cloudscript-af/ · https://learn.microsoft.com/en-us/gaming/playfab/features/social/tournaments-leaderboards/ · https://learn.microsoft.com/en-us/gaming/playfab/sdks/unity3d/
- 확인하지 못한 것: 서비스별 호출 속도 제한 숫자, 랭킹 예약 초기화의 정확한 설정 방법·보관 개수, UGS 신용카드 필요 여부 → STEP 135에서 대시보드로 확인
