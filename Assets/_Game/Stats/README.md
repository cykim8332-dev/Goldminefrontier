# Stats (경영 통계, STEP 088)

서비스 계층(L4). 게임 알림(재고·돈·1분·자정)을 듣고 숫자만 센다. **게임 상태(돈·재고·작업)를 바꾸지 않는다.**

- StatsSystem: 시작 순서 Services + 10. 알림 구독, 매분 장비·광부·병목 표본
- StatsBook: 오늘·어제 기록(DailyStats), 저장 "stats.daily"
- BottleneckRules / BottleneckTracker: 매분 막힌 단계를 판정하고 최근 게임 60분 중 가장 오래 막힌 단계를 고름
