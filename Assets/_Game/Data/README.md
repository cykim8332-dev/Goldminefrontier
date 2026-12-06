# Data

ScriptableObject config data (veins, workers, equipment, buildings, economy) / 고정 설정 데이터

- Definitions/ : C# classes for each config type (GameDefinition base, OreVein / WorkerType / Equipment / Building / Economy)
- Configs/ : the config assets (the numbers). MVP values are temporary until each feature step.

## 설정 카드 사용법 (개발자용)
1. Project 창에서 `Assets/_Game/Data/Configs/` 아래 카드(.asset)를 클릭하면 Inspector에 숫자가 보인다. 바로 고치면 저장된다.
2. 새 카드: 원하는 폴더에서 우클릭 → **Create → Gold Mine Frontier → (종류)**.
   - `Definition Id`는 `종류.이름` 형식(소문자·숫자·밑줄), 예: `vein.big_river`. 출시 후에는 바꾸지 않는다(저장 파일이 이 키로 카드를 찾음).
3. 잘못된 값(음수, 범위 밖, 최소>최대)을 넣으면 Console에 노란 경고 `[Data] ...`가 뜬다.
4. 전체 검사: 메뉴 **Tools → Gold Mine Frontier → Validate All Definitions** → `All N definitions are valid.`가 나오면 정상.
