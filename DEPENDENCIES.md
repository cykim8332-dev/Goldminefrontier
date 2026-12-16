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
| com.unity.ai.inference | 2.6.1 | 미사용 | 유지(개발자 결정) |
| com.unity.collab-proxy | 2.14.0 | 미사용(Git 사용) | 유지(개발자 결정) |
| com.unity.multiplayer.center | 1.0.1 | 미사용 | 유지(개발자 결정) |
| com.unity.ide.rider | 3.1.0 | 미사용 | 유지(개발자 결정) |
| ~~com.unity.visualscripting~~ | ~~1.9.13~~ | — | **STEP 015에서 제거** |

주요 간접 의존: Burst 1.8.31, Collections 2.7.1, Mathematics 1.3.3, Newtonsoft Json 3.2.2, Shader Graph 17.3.0, Render Pipelines Core 17.3.0, App UI 2.3.1, Test Framework Performance 3.7.0.

## 4. 에셋 (Assets 안의 서드파티)
| 에셋 | 위치 | 용도 | 라이선스 |
|---|---|---|---|
| 금 창고 모델·건물 공용 텍스처(STEP 112) | Assets/_Game/Art/Models/Buildings (원본 ArtSource) | 게임 건물 | **자체 제작** — Blender 코드로 만들고 텍스처도 코드로 그림. 외부 그림·모델·생성 서비스를 쓰지 않음 |
| Claude Code for Unity (DropBearGames) | Assets/DropBearGames/ClaudeCodeForUnity | 에디터 보조 도구(자체 MCP 서버 포함) | 출시 전 이용 조건 확인 |

## 5. 개발 도구
| 도구 | 버전 | 비고 |
|---|---|---|
| Git / Git LFS | 2.56.1 / 3.8.1 | 기본 브랜치 main, 원격 origin = GitHub |
| Git Credential Manager | 2.9.1 (Git for Windows 포함) | GitHub 로그인 정보를 Windows에 안전하게 저장 |
| VS Code + C# Dev Kit 3.40 + C# 2.160 + Unity 확장(vstuc) 1.3.2 | — | Unity 기본 편집기 |
| Visual Studio 2022 Community 17.12 | — | 설치되어 있으나 미사용(Unity 워크로드 없음) |
| Blender | 5.2.2 LTS | 모델 제작·검사(화면 없이 실행). 무료(GPL) — 만든 결과물은 자유롭게 상업적 이용 가능 |
| Claude Code CLI | 2.1.332 (자동 업데이트) | Pro 요금제 |
| Unity MCP 서버 | mcpforunityserver==10.3.0 (uvx 실행) | .mcp.json |

## 6. 서비스 · 비용
| 항목 | 상태 | 비용 |
|---|---|---|
| Unity Personal 라이선스 | 사용 중 | 무료 (출시 전 조건 재확인 — KI-007) |
| Claude Pro | 사용 중 | 월 정액. 추가 사용량(Extra usage)은 승인 없이 켜지 않음 |
| 3D 모델 생성 Tripo AI | 미가입. 방향만 결정(STEP 111): 무료로 시험 → 품질이 괜찮으면 필요한 달만 유료. 가입·결제는 따로 승인 | **미확인** — 공식 요금·약관 페이지가 자동 접속을 막아 읽지 못함(2026-12-16). 아래 6.1 확인 후 결정 |
| 온라인 서비스(UGS/PlayFab) | 미정(STEP 134) | — |
| 광고·결제 SDK | 미정(STEP 141~142) | — |
| Google Play 개발자 계정 | 미가입(STEP 146) | 유료(가입 시 승인 필요) |
| 원격 Git 저장소 | GitHub 비공개 저장소 cykim8332-dev/Goldminefrontier (STEP 018) | 무료(Free 플랜). LFS 무료 한도는 큰 에셋 추가 시(STEP 111~) 재확인 |

### 6.1 AI 3D 모델 서비스 결제 전 확인 목록 (STEP 111)
개발자가 브라우저로 공식 요금·약관 페이지를 열어 확인하고, 날짜와 함께 여기에 적는다. 하나라도 불분명하면 결제하지 않는다.
| 확인할 것 | 결과 |
|---|---|
| 요금제 이름·월 요금·세금·자동 갱신과 해지 방법 | 미확인 |
| 한 달 크레딧과 모델 1개에 드는 크레딧 | 미확인 |
| 유료로 만든 모델을 유료 게임·광고 게임에 쓸 수 있는지 | 미확인 |
| 해지한 뒤에도 만든 모델을 계속 쓸 수 있는지 | 미확인 |
| 무료로 만든 모델의 이용 조건(상업적 이용·출처 표시) | 미확인 — 확인 전에는 게임에 넣지 않음 |
| 만든 모델이 남에게 공개되는지 | 미확인 |
| FBX로 저장할 수 있는지 | 미확인 |

게임에 넣는 모델마다 4절 표에 이름·위치·만든 서비스와 요금제·만든 날짜·이용 조건을 적는다.
