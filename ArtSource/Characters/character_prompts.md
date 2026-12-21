# 캐릭터 설명문 — 광부 8명 · 경비원 · 도둑 (STEP 112 준비, STEP 114에서 바꿈)

- **유료(Pro) 기간에 만든 것만** 게임에 쓴다(DEPENDENCIES.md 6.1). 무료로 만든 모델은 쓰지 않는다.
- **광부 8명은 서로 다른 사람**이고 어느 유형에나 쓰인다(STEP 114 개발자 결정). 유형은 안전모 색으로만 구별한다: 신입 파랑, 근력형 노랑, 지구력형 카키, 베테랑 빨강, 장비 전문가 보라(여성만). 남성 5명(신입 포함), 여성 3명.
- **안전모는 모두 파란색으로 만든다.** 게임이 파란색만 찾아 유형 색으로 칠하므로(`Tools/split_helmet.py`), 안전모 말고는 파란색이 없어야 한다.
- 손에 드는 물건은 따로 만든다. 긴 머리가 어깨를 덮으면 움직일 때 찢어지므로 짧거나 묶은 머리로 한다.
- **아래 인물 문장은 참고용이다.** 개발자가 직접 생각한 모습으로 만들며, Miner05~08은 설명과 다를 수 있다(개발자 알림 2026-12-21). 받은 모습을 기준으로 등록하고, 설명과 다르다고 고쳐 달라고 하지 않는다. 지켜야 할 것은 파란 안전모·빈손·뼈대뿐이다.
- 1번(신입)은 완성됨: `RookieMiner/`

## 만드는 순서 (한 명마다)
1. ChatGPT 새 대화에 `ArtSource/Characters/RookieMiner/RookieMiner_concept.png`를 첨부한다.
2. 아래 **공통 문장**과 그 사람의 **인물 문장**을 이어서 붙여 넣는다. 마음에 들 때까지 고쳐 달라고 한다.
3. Tripo에서 이미지로 3D 만들기 → 신입과 같은 설정, 비공개 → **자동 뼈대 넣기(Rig)** → 뼈대가 든 모델을 **GLB**로 저장한다. 뼈대가 없으면 팔을 내리거나 걷게 할 수 없다.
4. 이미지와 GLB를 `D:\user\GoldmineTrial` 폴더에 넣는다. 파일 이름은 표의 이름.

## 공통 문장 (광부 7명 모두 맨 앞에)
```
첨부한 그림의 인물과 완전히 같은 그림체, 같은 비율, 같은 구도로 새로운 인물 한 명을 그려줘.
흰 배경에 같은 인물의 앞, 왼쪽, 뒤, 오른쪽 전신 모습을 나란히. 다리는 조금 벌리고, 팔은 몸에서 떨어지게 비스듬히 내린 자세, 손은 빈손.
안전모와 헤드램프는 첨부 그림과 똑같은 모양, 똑같은 진한 파란색.
안전모 말고는 파란색을 어디에도 쓰지 마(옷, 청바지, 장갑, 신발, 머리끈 모두).
글자, 로고, 들고 있는 도구, 가방, 망토는 넣지 마. 얼굴은 안전모에 가려지지 않게.
```

## 2. 여성, 30대 — `Miner02`
**가장 먼저 만들어 주세요.** 장비 전문가가 바로 이 모습이 됩니다.
```
인물: 30대 여성, 보통 체형, 침착하고 똑똑한 인상, 갈색 머리를 목 뒤로 낮게 묶음.
옷: 주황색 안전 조끼, 안에 회색 긴팔 작업복, 갈색 가죽 공구 벨트(빈 주머니), 짙은 회색 바지, 검은 작업화, 회색 장갑.
```

## 3. 남성, 30대, 건장함 — `Miner03`
어깨가 넓고 팔이 굵음.
```
인물: 30대 남성, 어깨가 아주 넓고 팔이 굵은 근육질, 짧은 검은 수염, 자신 있는 표정.
옷: 소매를 팔꿈치까지 걷은 빨강 체크 셔츠, 갈색 멜빵, 베이지 바지, 갈색 작업화, 갈색 장갑.
```

## 4. 남성, 20대 후반, 날씬함 — `Miner04`
다리가 길고 탄탄함.
```
인물: 20대 후반 흑인 남성, 날씬하고 탄탄한 몸, 짧은 검은 곱슬머리, 밝고 의지 있는 표정.
옷: 주황색 얇은 패딩 조끼, 안에 밝은 회색 긴팔 셔츠, 목에 짧은 크림색 수건, 올리브색 바지, 밝은 갈색 등산화, 검은 장갑.
```

## 5. 남성, 60대 — `Miner05`
회색 수염.
```
인물: 60대 남성, 배가 조금 나온 단단한 체형, 짧고 풍성한 회색 수염, 눈가 주름, 지혜롭고 차분한 표정.
옷: 낡은 황갈색 가죽 조끼, 안에 크림색 털셔츠, 빛바랜 갈색 바지, 오래된 짙은 갈색 부츠, 갈색 장갑.
```

## 6. 남성, 40대, 통통함 — `Miner06`
콧수염.
```
인물: 40대 남성, 통통하고 키가 조금 작은 체형, 짙은 갈색 콧수염, 푸근하게 웃는 표정.
옷: 앞을 잠근 짙은 초록 작업 점퍼, 은색 반사 띠 두 줄, 짙은 갈색 바지, 검은 장화, 베이지 장갑.
```

## 7. 여성, 20대 — `Miner07`
빨간 짧은 머리, 주근깨.
```
인물: 20대 여성, 날씬하고 활발한 인상, 턱까지 오는 짧은 빨간 머리, 주근깨, 씩씩한 미소.
옷: 크림색 두꺼운 니트, 위에 갈색 멜빵 작업바지, 소매 걷음, 갈색 작업화, 노란 장갑.
```

## 8. 여성, 50대 — `Miner08`
회색 단발.
```
인물: 50대 여성, 튼튼한 체형, 턱까지 오는 회색 단발머리, 단호하지만 따뜻한 표정.
옷: 짙은 빨강 누빔 점퍼, 은색 반사 띠 한 줄, 짙은 회색 바지, 검은 작업화, 갈색 장갑.
```

# 경비원 · 도둑 (게임 적용은 STEP 115)
안전모를 쓰지 않는다. 광부와 같은 그림체가 되도록 ChatGPT에 신입 그림을 함께 첨부하고 "첨부한 그림과 같은 그림체와 비율로"라고 적는다.

## 경비원 (Guard)
곧은 자세 40대. 남색 제복, 챙 모자, 어깨 무전기. 저장할 파일 이름: `Guard.glb`
```
Full body realistic game character with slightly simplified shapes, fit adult man, security guard, 40 years old, upright posture, natural adult human proportions, small head, body height 7.5 heads tall, realistic adult face with natural skin, small eyes, clean shaven, serious alert expression. Navy blue uniform jacket with two chest pockets, small black radio on the left shoulder, black duty belt, dark navy trousers, polished black boots, navy blue peaked cap, black gloves. Standing in A-pose, arms away from the body, legs slightly apart, empty hands, facing forward. Clear silhouette, matte fabric, muted natural colors, no text, no logo, no tools, no base, no background.
```

## 도둑 (Thief)
마른 체형. 온몸이 검고 얼굴을 빨강 두건으로 가림. 저장할 파일 이름: `Thief.glb`
```
Full body realistic game character with slightly simplified shapes, slim adult man, thief character for a mining game, 30 years old, natural adult human proportions, small head, body height 7.5 heads tall, small suspicious eyes. Black hooded jacket with the hood up, dark red bandana covering the nose and mouth, black trousers, soft black boots, black gloves, everything dark except the red bandana. Standing in A-pose, arms away from the body, legs slightly apart, empty hands, facing forward. Clear silhouette, matte fabric, muted natural colors, no text, no logo, no tools, no base, no background.
```
