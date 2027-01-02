| TMP Essential Resources(TextMeshPro 기본 자원, Unity 기본 제공 com.unity.ugui 2.0.0 안의 패키지에서 가져옴) | Assets/TextMesh Pro | 기본 글꼴 LiberationSans SDF·TMP 설정·셰이더(STEP 044 HUD). 영어·숫자만 들어 있음 — 한국어 현지화 때 한글 글꼴 별도 추가 | 무료(LiberationSans: SIL OFL 1.1, Unity 패키지 라이선스) |
# DEPENDENCIES — 버전·패키지·도구·서비스

> 패키지·도구·서비스를 추가·변경·제거하면 이 문서를 갱신한다. 유료 항목은 설치 전 개발자 승인 필요. (기준일 2026-12-06, STEP 015 점검 결과)

## 1. 엔진
| 항목 | 버전 | 비고 |
|---|---|---|
| Unity Editor | **6000.3.29f1** (6.3 LTS, 지원 2027-12까지) | CVE-2025-59489 패치 포함. 설치 위치 C:\Program Files\Unity\Hub\Editor |
| Unity Hub | 3.20.1 | |
| 렌더 파이프라인 | URP 17.3.0 | Android = Mobile_RPAsset |
| 스크립팅 | IL2CPP, ARM64 | |

## 2. Android 빌드 도구 (Unity Hub 모듈, Unity 내장 사용)
| 항목 | 버전 |
|---|---|
| Android SDK Platforms | API 34, 35, 36, 37 |
| Build-tools | 36.0.0 |
| NDK | 27.2.12479018 |
| OpenJDK | 17.0.21 |
| 프로젝트 설정 | targetSdk **36**, minSdk 25, Vulkan + OpenGLES3 |

## 3. Unity 패키지 (Packages/manifest.json 직접 의존)
| 패키지 | 버전 | 용도 | 상태 |
|---|---|---|---|
| com.coplaydev.unity-mcp (MCP for Unity) | 10.3.0 (git 커밋 81542a7e 고정) | Claude ↔ Unity 연결 | 필수 |
| com.unity.render-pipelines.universal | 17.3.0 | URP 렌더링 | 필수 |
| com.unity.inputsystem | 1.20.1 | 입력(유일하게 사용) | 필수 |
| com.unity.ai.navigation | 2.0.16 | NavMesh 이동(STEP 061) | 필수 |
| com.unity.test-framework | 1.6.0 | 자동 테스트 | 필수 |
| com.unity.ugui | 2.0.0 | UI | 필수 |
| com.unity.ide.visualstudio | 2.0.26 | VS Code 연동 | 필수 |
| com.unity.timeline | 1.8.13 | 연출·튜토리얼(예정) | 유지 |
| com.unity.collab-proxy | 2.14.0 | 미사용(Git 사용) | 유지(개발자 결정) |
| com.unity.multiplayer.center | 1.0.1 | 미사용 | 유지(개발자 결정) |
| com.unity.ide.rider | 3.1.0 | 미사용 | 유지(개발자 결정) |
| ~~com.unity.visualscripting~~ | ~~1.9.13~~ | — | **STEP 015에서 제거** |

주요 간접 의존: Burst 1.8.31, Collections 2.7.1, Mathematics 1.3.3, Newtonsoft Json 3.2.2, Shader Graph 17.3.0, Render Pipelines Core 17.3.0, Test Framework Performance 3.7.0.

제거 기록: com.unity.ai.inference 2.6.1(Sentis, 미사용)을 STEP 129에 개발자 결정으로 제거 — 함께 빠진 간접 의존은 App UI 2.3.1뿐. 앱 속 셰이더 약 28 MB(압축 전)와 빌드 셰이더 경고 약 970개가 없어짐(실제 APK 크기는 거의 같음 — 글자 셰이더라 압축이 잘 되어 있었음).

## 4. 에셋 (Assets 안의 서드파티)
| 에셋 | 위치 | 용도 | 라이선스 |
|---|---|---|---|
| 글꼴 Oswald SemiBold(STEP 120) | Assets/_Game/Art/Fonts/Oswald-SemiBold.ttf (+ Oswald SDF.asset) | 제목·숫자·버튼 글자 | **SIL Open Font License 1.1** — 상업적 사용·앱에 넣기 가능, 글꼴만 따로 팔 수 없음. 라이선스 파일 Oswald-OFL.txt를 함께 둠. 출처: github.com/googlefonts/OswaldFont (2026-12-30 받음) |
| 글꼴 Noto Sans KR(STEP 120) | Assets/_Game/Art/Fonts/NotoSansKR-Variable.ttf (+ NotoSansKR SDF.asset) | 본문·한글 | **SIL Open Font License 1.1** — 조건은 Oswald와 같음. NotoSansKR-OFL.txt. 출처: github.com/google/fonts ofl/notosanskr (2026-12-30) |
| 아이콘 글꼴 Material Symbols Outlined(STEP 120) | Assets/_Game/Art/Fonts/MaterialSymbolsOutlined-Variable.ttf (+ MaterialSymbols SDF.asset — 쓰는 아이콘 29개만) | UI 아이콘 | **Apache License 2.0** — 상업적 사용 가능, 라이선스 사본을 함께 둠(MaterialSymbols-LICENSE.txt). 출처: github.com/google/material-design-icons (2026-12-30) |
| 금 창고 모델·건물 공용 텍스처(STEP 112) | Assets/_Game/Art/Models/Buildings (원본 ArtSource) | 게임 건물 | **자체 제작** — Blender 코드로 만들고 텍스처도 코드로 그림. 외부 그림·모델·생성 서비스를 쓰지 않음 |
| 신입 광부 모델·텍스처 RookieMiner(STEP 112) | Assets/_Game/Art/Models/Characters (원본 ArtSource/Characters/RookieMiner) | 게임 캐릭터 | **AI 생성** — 이미지: ChatGPT(개발자 제작), 3D: Tripo **Pro 결제 후** 생성(개발자 확인, 2026-12-17), 다듬기: 자체 도구. Tripo 유료 모델은 상업적 사용 가능(6.1), ChatGPT 결과물의 권리는 이용자에게 있고 상업적 사용 가능(OpenAI 이용약관·도움말을 검색 요약으로 확인, 원문 직접 확인은 못 함). 사람이 만든 것처럼 표시하지 않는다 |
| 여성 광부 모델·텍스처 Miner02(STEP 114) | Assets/_Game/Art/Models/Characters (원본 ArtSource/Characters/Miner02) | 게임 캐릭터 | **AI 생성** — 3D: Tripo, 2026-12-21에 받음(Pro 이용 기간), 다듬기: 자체 도구. 이미지: ChatGPT(개발자 확인, 2026-12-21, 그림 파일은 받지 않음). 조건은 신입 광부와 같음 |
| 덩치 큰 남성 광부 모델·텍스처 Miner03(STEP 114) | Assets/_Game/Art/Models/Characters (원본 ArtSource/Characters/Miner03) | 게임 캐릭터 | **AI 생성** — 3D: Tripo, 2026-12-21에 받음(Pro 이용 기간), 다듬기: 자체 도구. 이미지: ChatGPT(개발자 확인, 2026-12-21, 그림 파일은 받지 않음). 조건은 신입 광부와 같음 |
| 날씬한 남성 광부 모델·텍스처 Miner04(STEP 114) | Assets/_Game/Art/Models/Characters (원본 ArtSource/Characters/Miner04) | 게임 캐릭터 | **AI 생성** — 3D: Tripo, 2026-12-21에 받음(Pro 이용 기간), 이미지: ChatGPT(개발자 확인, 2026-12-21, 그림 파일은 받지 않음), 다듬기: 자체 도구. 조건은 신입 광부와 같음 |
| 안경 쓴 남성 광부 모델·텍스처 Miner05(STEP 114) | Assets/_Game/Art/Models/Characters (원본 ArtSource/Characters/Miner05) | 게임 캐릭터 | **AI 생성** — 3D: Tripo, 2026-12-21에 받음(Pro 이용 기간), 노멀맵 없음, 이미지: ChatGPT(개발자 확인, 2026-12-22, 그림 파일은 받지 않음), 다듬기: 자체 도구. 조건은 신입 광부와 같음 |
| 빨간 셔츠 남성 광부 모델·텍스처 Miner06(STEP 114) | Assets/_Game/Art/Models/Characters (원본 ArtSource/Characters/Miner06) | 게임 캐릭터 | **AI 생성** — 3D: Tripo, 2026-12-22에 받음(Pro 이용 기간), 노멀맵 없음, 이미지: ChatGPT(개발자 확인, 2026-12-22, 그림 파일은 받지 않음), 다듬기: 자체 도구. 조건은 신입 광부와 같음 |
| 검은 단발 여성 광부 모델·텍스처 Miner07(STEP 114) | Assets/_Game/Art/Models/Characters (원본 ArtSource/Characters/Miner07) | 게임 캐릭터 | **AI 생성** — 3D: Tripo, 2026-12-22에 받음(Pro 이용 기간), 노멀맵 있음, 이미지: ChatGPT(개발자 확인, 2026-12-22, 그림 파일은 받지 않음), 다듬기: 자체 도구. 조건은 신입 광부와 같음 |
| 회색 후드 여성 광부 모델·텍스처 Miner08(STEP 114) | Assets/_Game/Art/Models/Characters (원본 ArtSource/Characters/Miner08) | 게임 캐릭터 | **AI 생성** — 3D: Tripo, 2026-12-22에 받음(Pro 이용 기간), 노멀맵 있음, 이미지: ChatGPT(개발자 확인, 2026-12-22, 그림 파일은 받지 않음), 다듬기: 자체 도구. 조건은 신입 광부와 같음 |
| 남성 경비원 모델·텍스처 GuardMan(STEP 115) | Assets/_Game/Art/Models/Characters (원본 ArtSource/Characters/GuardMan) | 게임 캐릭터 | **AI 생성** — 3D: Tripo, 2026-12-22에 받음(Pro 이용 기간), 노멀맵 있음, 이미지: ChatGPT(개발자 확인, 2026-12-22, 그림 파일은 받지 않음), 다듬기: 자체 도구. 조건은 신입 광부와 같음 |
| 여성 경비원 모델·텍스처 GuardWoman(STEP 115) | Assets/_Game/Art/Models/Characters (원본 ArtSource/Characters/GuardWoman) | 게임 캐릭터 | **AI 생성** — 3D: Tripo, 2026-12-22에 받음(Pro 이용 기간), 노멀맵 있음, 이미지: ChatGPT(개발자 확인, 2026-12-22, 그림 파일은 받지 않음), 다듬기: 자체 도구. 조건은 신입 광부와 같음 |
| 도둑 모델·텍스처 Thief(STEP 115) | Assets/_Game/Art/Models/Characters (원본 ArtSource/Characters/Thief) | 게임 캐릭터 | **AI 생성** — 3D: Tripo, 2026-12-22에 받음(Pro 이용 기간), 노멀맵 있음, 이미지: ChatGPT(개발자 확인, 2026-12-22, 그림 파일은 받지 않음), 다듬기: 자체 도구. 조건은 신입 광부와 같음 |
| 사람 동작 A_Idle·A_Walk·A_Run(STEP 116), A_Mine·A_Rest·A_ShootRifle·A_ShootPistol·A_Hit·A_Fall(STEP 117) | Assets/_Game/Art/Animations/Characters | 대기·걷기·달리기, 채굴·휴식·소총 사격·권총 사격·맞기·쓰러짐 애니메이션(사람 11명 공용) | **Mixamo**(Adobe) — Breathing Idle·Walking·Running, Digging(STEP 118에 Great Sword Slash로 바꿈, 개발자가 2026-12-29에 받음)·Idle·Firing Rifle·Shooting·Big Hit To Head·Falling Back Death, 개발자가 2026-12-22에 받음(FBX for Unity, Without Skin, 30 fps, In Place). Mixamo 캐릭터·애니메이션은 개인·상업 프로젝트에 무료(로열티 없음)로 쓸 수 있고, 애니메이션 파일만 따로 재배포·판매하는 것은 안 됨. 출시 전 Adobe 이용 조건 다시 확인 |
| 덤프트럭 모델 DumpTruck(STEP 118) | Assets/_Game/Art/Models/Vehicles (제작 코드 ArtSource/Vehicles/equipment_models.py) | 게임 장비 | **구매** — TurboSquid "광산 트럭"(판매자 一月一日 Model shop, $25, 개발자가 2026-12-29 결제), TurboSquid 표준 라이선스(Royalty Free, Editorial 아님): 게임 안에 넣어 판매 가능, 모델 파일 자체의 재배포·판매 금지. **원본 파일은 프로젝트 밖 `D:\user\GoldmineTrial`에만 두고 Git에 넣지 않는다(재배포 금지).** 게임에는 Claude가 Blender로 다듬은 FBX만 넣는다. **AI 서비스(Tripo 등)에 모델·그림을 올리거나 AI 학습에 쓰지 않는다**. 공용 재질 M_BuildingTrim으로 다시 칠하고 삼각형을 줄이고 광석 더미 Load를 더함 |
| 굴착기 모델 Excavator(STEP 118) | Assets/_Game/Art/Models/Vehicles (제작 코드 ArtSource/Vehicles/equipment_models.py) | 게임 장비 | **구매** — TurboSquid "유압식 광산 삽"(상품 번호 2421508, $8, 2026-12-29 결제), TurboSquid 표준 라이선스(Royalty Free, Editorial 아님). 조건은 덤프트럭과 같음 |
| 쇄석기 모델 Crusher(STEP 118) | Assets/_Game/Art/Models/Processing (제작 코드 ArtSource/Processing/processing_models.py) | 게임 시설 | **구매** — CGTrader "실물 크기 조 크러셔"(IGES, 개발자가 2026-12-29 결제, 금액 미기록), Royalty Free 라이선스, 판매 페이지에 **AI 사용 불가** 표시. **원본 파일은 프로젝트 밖 `D:\user\GoldmineTrial`에만 두고 Git에 넣지 않는다(재배포 금지).** 게임에는 Claude가 Blender로 다듬은 FBX만 넣는다. **AI 서비스(Tripo 등)에 모델·그림을 올리거나 AI 학습에 쓰지 않는다**. FreeCAD로 OBJ로 바꾼 뒤 바닥 통로를 빼고 안 보이는 부품을 빼고 작은 부품을 덩어리로 바꿈. 받은 모델의 판매자 글자(CADCAM3D)가 덮개에 점무늬로 남아 있음 |
| 금 가공 시설 모델 GoldPlant(STEP 118) | Assets/_Game/Art/Models/Processing (제작 코드 ArtSource/Processing/processing_models.py) | 게임 시설 | **구매** — CGTrader "120톤 전기로(EAF) 로우폴리"(2026-12-29 결제, 금액 미기록), Royalty Free 라이선스, **AI 사용 불가** 표시. 기울어지는 노 몸통(Tilting Shell)과 그 먼 모양(LOD2)만 쓰고 받침 바닥은 직접 만듦. **원본 파일은 프로젝트 밖 `D:\user\GoldmineTrial`에만 두고 Git에 넣지 않는다(재배포 금지).** 게임에는 Claude가 Blender로 다듬은 FBX만 넣는다. **AI 서비스(Tripo 등)에 모델·그림을 올리거나 AI 학습에 쓰지 않는다** |
| 버튼 소리 sfx_ui_click.ogg(STEP 125) | Assets/_Game/Audio/Sfx | 버튼을 누를 때 | **CC0**(누구나 자유롭게, 상업적 사용 가능, 출처 표기 필요 없음) — Kenney "Interface Sounds"의 click_001.ogg, https://kenney.nl/assets/interface-sounds (2026-12-30 받음, 묶음 안 License.txt로 CC0 확인) |
| 습격 예고 종 sfx_raid_warning.wav(STEP 125) | Assets/_Game/Audio/Sfx | 습격 예고 | **CC0** — OpenGameArt "Bell dings/chimes"의 bell_ding3.wav, https://opengameart.org/content/bell-dingschimes (2026-12-30 받음, 페이지 라이선스 CC0) |
| 습격 경보 sfx_raid_alarm.ogg(STEP 125) | Assets/_Game/Audio/Sfx | 도둑이 들어올 때 | **CC0** — OpenGameArt "Alarm"(ezduzziteh)의 alarm_2.ogg, https://opengameart.org/content/alarm-1 (2026-12-30 받음, 페이지 라이선스 CC0) |
| 소총 소리 sfx_shot_rifle.wav(STEP 125) | Assets/_Game/Audio/Sfx | 경비원이 쏠 때 | **CC0** — OpenGameArt "Gunshots"(kurt)의 Black Powder.wav에서 첫 발(0.13~0.73초)만 잘라 끝을 줄임, https://opengameart.org/content/gunshots (2026-12-30 받음, 페이지 라이선스 CC0) |
| 권총 소리 sfx_shot_pistol.wav(STEP 125) | Assets/_Game/Audio/Sfx | 도둑이 쏠 때 | **CC0** — OpenGameArt "Gunshots"(kurt)의 22 Pistol.wav에서 첫 발(0.12~0.55초)만 잘라 끝을 줄임, https://opengameart.org/content/gunshots (2026-12-30 받음, 페이지 라이선스 CC0) |
| 배경 음악 mus_desert_settlement.mp3(STEP 125) | Assets/_Game/Audio/Music | 반복되는 서부 분위기 기타 곡(5분 4초) | **CC0** — OpenGameArt "Desert Settlement"의 desert_settlement.mp3, https://opengameart.org/content/desert-settlement (2026-12-30 받음, 페이지 라이선스 CC0) |
| 트럭 엔진 반복음 sfx_loop_truck.ogg(STEP 125-B) | Assets/_Game/Audio/Sfx | 트럭이 달리는 동안 | **CC0** — OpenGameArt "Car Sound Effects Pack (Low Quality)"(GGBotNet)의 car_engine_loop_1.ogg, https://opengameart.org/content/car-sound-effects-pack-low-quality (2026-12-30 받음, 페이지 라이선스 CC0) |
| 굴착기 반복음 sfx_loop_excavator.ogg(STEP 125-B) | Assets/_Game/Audio/Sfx | 굴착기가 캐는 동안 | **CC0** — OpenGameArt "30 CC0 SFX loops"(rubberduck)의 pump_01.ogg, https://opengameart.org/content/30-cc0-sfx-loops (2026-12-30 받음, 페이지 라이선스 CC0) |
| 쇄석기 반복음 sfx_loop_crusher.ogg(STEP 125-B) | Assets/_Game/Audio/Sfx | 쇄석기가 돌아가는 동안 | **CC0** — OpenGameArt "30 CC0 SFX loops"(rubberduck)의 machine_08.ogg, https://opengameart.org/content/30-cc0-sfx-loops (2026-12-30 받음, 페이지 라이선스 CC0) |
| 곡괭이 반복음 sfx_loop_pickaxe.wav(STEP 125-B) | Assets/_Game/Audio/Sfx | 광부가 광맥을 캐는 동안 | **CC0** — OpenGameArt "Mining sample"(jordan4ibanez)의 mining_1.ogg를 모노로 바꾸고 끝 0.5초를 처음과 겹쳐 끊김 없이 반복되게 만듦(20.4초), https://opengameart.org/content/mining-sample (2026-12-30 받음, 페이지 라이선스 CC0) |
| Claude Code for Unity (DropBearGames) | Assets/DropBearGames/ClaudeCodeForUnity | 에디터 보조 도구(자체 MCP 서버 포함) | 출시 전 이용 조건 확인 |

## 5. 개발 도구
| 도구 | 버전 | 비고 |
|---|---|---|
| Git / Git LFS | 2.56.1 / 3.8.1 | 기본 브랜치 main, 원격 origin = GitHub |
| Git Credential Manager | 2.9.1 (Git for Windows 포함) | GitHub 로그인 정보를 Windows에 안전하게 저장 |
| VS Code + C# Dev Kit 3.40 + C# 2.160 + Unity 확장(vstuc) 1.3.2 | — | Unity 기본 편집기 |
| Visual Studio 2022 Community 17.12 | — | 설치되어 있으나 미사용(Unity 워크로드 없음) |
| FreeCAD | 26.3 | 구매한 쇄석기 IGES를 OBJ로 바꿈(STEP 118, `ArtSource/Processing/iges_to_obj.py`, 화면 없이 `freecadcmd`). 무료(LGPL) — 결과물 이용 제한 없음 |
| Blender | 5.2.2 LTS | 모델 제작·검사(화면 없이 실행). 무료(GPL) — 만든 결과물은 자유롭게 상업적 이용 가능 |
| Claude Code CLI | 2.1.332 (자동 업데이트) | Pro 요금제 |
| Unity MCP 서버 | mcpforunityserver==10.3.0 (uvx 실행) | .mcp.json |

## 6. 서비스 · 비용
| 항목 | 상태 | 비용 |
|---|---|---|
| Unity Personal 라이선스 | 사용 중 | 무료 (출시 전 조건 재확인 — KI-007) |
| Claude Pro | 사용 중 | 월 정액. 추가 사용량(Extra usage)은 승인 없이 켜지 않음 |
| 3D 모델 생성 Tripo AI | **Pro 사용 중**(개발자가 직접 결제, 2026-12-17). 캐릭터를 모두 받은 뒤 자동 결제 해지 예정 | 첫 달 17,820원, 이후 29,700원/월(세금 별도일 수 있음, 실제 결제액 미확인) |
| 온라인 서비스 Unity Gaming Services | STEP 134 결정, 연결은 STEP 135(아직 가입·설치 안 함). ONLINE_DESIGN.md | Authentication·Leaderboards 무료, Cloud Code 월 100만 번·20시간 무료 뒤 종량제(예상 1만 명 월 약 $8). 신용카드 필요 여부 STEP 135에서 확인, 유료가 되면 사전 승인 |
| 광고·결제 SDK | 미정(STEP 141~142) | — |
| Google Play 개발자 계정 | 미가입(STEP 146) | 유료(가입 시 승인 필요) |
| 원격 Git 저장소 | GitHub 비공개 저장소 cykim8332-dev/Goldminefrontier (STEP 018) | 무료(Free 플랜). LFS 무료 한도는 큰 에셋 추가 시(STEP 111~) 재확인 |

### 6.1 AI 3D 모델 서비스 결제 전 확인 목록 (STEP 111)
개발자가 브라우저로 공식 요금·약관 페이지를 열어 확인하고, 날짜와 함께 여기에 적는다. 하나라도 불분명하면 결제하지 않는다.
| 확인할 것 | 결과 |
|---|---|
| 요금제 이름·월 요금·세금·자동 갱신과 해지 방법 | Pro: 첫 달 17,820원, 다음 달부터 29,700원/월 · Max: 첫 달 66,950원, 이후 133,900원 (요금 페이지 화면, 2026-12-16). **세금은 별도**일 수 있음(약관 2026-11-13판 6.3). 언제든 해지 가능, 해지해도 낸 기간은 사용(6.2·10.4), 환불은 원칙적으로 없음(6.4), 남은 월 크레딧은 매달 사라짐(6.4) |
| 한 달 크레딧과 모델 1개에 드는 크레딧 | Free 200(약 13개) · Pro 3,000(약 200개) → 모델 1개 약 15 (요금 페이지 화면, 2026-12-16). 설정에 따라 달라질 수 있음 |
| 유료로 만든 모델을 유료 게임·광고 게임에 쓸 수 있는지 | **가능** — 유료 기간에 만든 것은 수정·배포·수익 활동 허용(약관 2026-11-13판 5.2.2). 요금 페이지에도 Pro 이상 "상업적 사용" |
| 해지한 뒤에도 만든 모델을 계속 쓸 수 있는지 | **가능** — 구독이 끝나거나 해지해도 권리 유지(약관 2026-11-13판 5.2.2(a)). 파일은 직접 받아 보관해야 함(10.5) |
| 무료로 만든 모델의 이용 조건(상업적 이용·출처 표시) | 약관은 누구나 상업적으로도 쓸 수 있게 공개된다고 하고(5.2.1), 요금 페이지는 "비상업적 사용"이라고 해 **서로 다름**. 나중에 결제해도 유료 모델로 바뀌지 않음(5.2.2(b)) → **무료 모델은 게임에 넣지 않음** |
| 만든 모델이 남에게 공개되는지 | Free는 공개, Pro 이상은 비공개 (요금 페이지 화면, 2026-12-16) |
| 무료로 모델 파일을 받을 수 있는지 | 개발자 확인(2026-12-16): 유료라서 막힘 |
| FBX로 저장할 수 있는지 | 미확인 |

**지킬 것(약관 2026-11-13판, 개발자가 붙여 준 전문을 Claude가 읽음. 법률 자문 아님):**
- 게임용 모델은 **유료 기간에 처음부터 새로 만든다**(무료 모델을 고쳐 쓰지 않는다). 공개 설정은 비공개로 둔다.
- AI 생성 표시(워터마크·메타데이터)를 일부러 지우지 않는다(3.2). 받은 원본 파일을 그대로 보관하고, AI로 만들었다는 사실을 4절에 적는다.
- 설명문에 실제 인물·상표·개인정보를 넣지 않는다(3.1·3.5). 남과 비슷한 모델이 나올 수 있고 저작권이 인정되지 않을 수도 있다(3.2).
- 만든 모델을 Tripo와 경쟁하는 AI를 학습시키는 데 쓰지 않는다(3.2).

게임에 넣는 모델마다 4절 표에 이름·위치·만든 서비스와 요금제·만든 날짜·이용 조건을 적는다.
