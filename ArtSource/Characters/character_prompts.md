# 캐릭터 7명 — AI 생성 설명문 (STEP 112 준비, 게임 적용은 STEP 114·115)

- **유료(Pro) 기간에 처음부터 새로 만든 것만** 게임에 쓴다(DEPENDENCIES.md 6.1). 무료로 만든 모델은 쓰지 않는다.
- 구별 색은 ART_GUIDE.md 1.4절을 따른다. 7명 모두 같은 문장 틀을 써서 그림체를 맞춘다.
- 경비봉·곡괭이·금 자루처럼 손에 드는 물건은 **따로 만든다**(손에 붙어 나오면 움직임을 넣기 어렵다). 도둑의 웅크린 자세도 애니메이션에서 만든다(STEP 116).
- **신입 광부는 완성됨(2026-12-17):** 아래 설명문 대신 개발자가 ChatGPT로 만든 이미지로 제작(`RookieMiner/`). 나머지 6명도 같은 그림체로 맞춘다. 아래 설명문은 이미지를 만들 때 참고용.

## 고를 값 (칸이 있을 때만)
| 항목 | 값 |
|---|---|
| 메뉴 | 글로 3D 모델 만들기 (Text to 3D) |
| 공개 설정 | **비공개(Private)** |
| 자세(Pose) | A-Pose (T자세로 나와도 괜찮음) |
| 텍스처 | 켬 (PBR이 있으면 켬) |
| 면 수 | 8,000 (삼각형) |
| 뼈대·애니메이션 | 넣지 않음 (STEP 116에서 결정) |
| 저장 형식 | GLB, 없으면 FBX |

## 빼고 싶은 것 (Negative prompt 칸이 있을 때만, 7명 공통)
```
cartoon, chibi, toy, big head, big eyes, doll face, holding objects, weapon, backpack, cape, base, pedestal, text, logo, multiple characters, sitting, crossed arms
```

## 1. 신입 광부 (Rookie)
젊고 마른 20대. 흰 새 안전모, 하늘색 재킷, 베이지 바지. 저장할 파일 이름: `Rookie.glb`
```
Full body realistic game character with slightly simplified shapes, young slim adult man, gold miner, 22 years old, natural adult human proportions, small head, body height 7.5 heads tall, realistic adult face with natural skin, small eyes, calm friendly expression. Clean sky blue waterproof work jacket, plain beige work trousers without leg pockets, brown leather boots, white hard hat with a small headlamp, brown work gloves. Standing in A-pose, arms away from the body, legs slightly apart, empty hands, facing forward. Clear silhouette, matte fabric, muted natural colors, no text, no logo, no tools, no base, no background.
```

## 2. 근력형 광부 (Strongman)
어깨가 넓고 팔이 굵은 30대. 회색 안전모, 빨강 체크 셔츠, 멜빵. 저장할 파일 이름: `Strongman.glb`
```
Full body realistic game character with slightly simplified shapes, very muscular adult man, gold miner, 35 years old, very broad shoulders, thick arms, strong neck, natural adult human proportions, small head, body height 7.5 heads tall, realistic adult face with natural skin, small eyes, short dark stubble, confident expression. Brick red shirt with a large simple plaid pattern, sleeves rolled up to the elbows, dark brown suspenders, light tan work trousers, heavy brown boots, scratched light grey hard hat, brown work gloves. Standing in A-pose, arms away from the body, legs slightly apart, empty hands, facing forward. Clear silhouette, matte fabric, muted natural colors, no text, no logo, no tools, no base, no background.
```

## 3. 지구력형 광부 (Enduring)
날씬하고 탄탄한 20대 후반. 하늘색 조끼, 목 수건, 허리 물통, 비니. 저장할 파일 이름: `Enduring.glb`
```
Full body realistic game character with slightly simplified shapes, lean athletic adult man, gold miner, 28 years old, long legs, natural adult human proportions, small head, body height 7.5 heads tall, realistic adult face with natural skin, small eyes, determined expression. Sky blue thin padded vest over a light grey long sleeve shirt, small cream towel around the neck, one metal water bottle fixed tightly on the side of the belt, beige work trousers, light brown hiking boots, dark blue knitted beanie, brown work gloves. Standing in A-pose, arms away from the body, legs slightly apart, empty hands, facing forward. Clear silhouette, matte fabric, muted natural colors, no text, no logo, no tools, no base, no background.
```

## 4. 베테랑 광부 (Veteran)
60대, 짧은 회색 수염. 귀덮개 털모자, 황토색 가죽 조끼. 저장할 파일 이름: `Veteran.glb`
```
Full body realistic game character with slightly simplified shapes, sturdy older man, experienced gold miner, 60 years old, slightly round belly, natural adult human proportions, small head, body height 7.5 heads tall, realistic adult face with natural skin, small eyes, wrinkles, short full grey beard, wise calm expression. Ochre yellow-brown worn leather vest over a cream wool shirt, faded beige work trousers, old dark brown leather boots, brown fur trapper hat with the ear flaps tied up, brown work gloves. Standing in A-pose, arms away from the body, legs slightly apart, empty hands, facing forward. Clear silhouette, matte fabric, muted natural colors, no text, no logo, no tools, no base, no background.
```

## 5. 장비 전문가 (Technician)
보통 체형 30대. 보라색 작업복, 공구 벨트, 이마 위 고글. 저장할 파일 이름: `Technician.glb`
```
Full body realistic game character with slightly simplified shapes, average build adult man, heavy equipment mechanic, 32 years old, natural adult human proportions, small head, body height 7.5 heads tall, realistic adult face with natural skin, small eyes, clean shaven, focused expression. Purple one piece work coverall with a front zipper, wide brown leather tool belt with closed pouches, clear safety goggles pushed up on a grey cap, black work boots, grey work gloves. Standing in A-pose, arms away from the body, legs slightly apart, empty hands, facing forward. Clear silhouette, matte fabric, muted natural colors, no text, no logo, no tools, no base, no background.
```

## 6. 경비원 (Guard)
곧은 자세 40대. 남색 제복, 챙 모자, 어깨 무전기. 저장할 파일 이름: `Guard.glb`
```
Full body realistic game character with slightly simplified shapes, fit adult man, security guard, 40 years old, upright posture, natural adult human proportions, small head, body height 7.5 heads tall, realistic adult face with natural skin, small eyes, clean shaven, serious alert expression. Navy blue uniform jacket with two chest pockets, small black radio on the left shoulder, black duty belt, dark navy trousers, polished black boots, navy blue peaked cap, black gloves. Standing in A-pose, arms away from the body, legs slightly apart, empty hands, facing forward. Clear silhouette, matte fabric, muted natural colors, no text, no logo, no tools, no base, no background.
```

## 7. 도둑 (Thief)
마른 체형. 온몸이 검고 얼굴을 빨강 두건으로 가림. 저장할 파일 이름: `Thief.glb`
```
Full body realistic game character with slightly simplified shapes, slim adult man, thief character for a mining game, 30 years old, natural adult human proportions, small head, body height 7.5 heads tall, small suspicious eyes. Black hooded jacket with the hood up, dark red bandana covering the nose and mouth, black trousers, soft black boots, black gloves, everything dark except the red bandana. Standing in A-pose, arms away from the body, legs slightly apart, empty hands, facing forward. Clear silhouette, matte fabric, muted natural colors, no text, no logo, no tools, no base, no background.
```
