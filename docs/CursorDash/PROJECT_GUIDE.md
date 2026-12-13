# CursorDash 프로젝트 안내

## 1. 저장소 구성

| 경로 | 내용 |
|---|---|
| `Cursor-Dash-master/` | Unity 프로젝트(6000.3.23f1, WebGL). Unity Hub에는 이 폴더를 등록한다. |
| `firebase/` | Realtime Database 규칙(`database.rules.json`)과 `firebase.json`. 로그인·랭킹·지갑·결제가 이 규칙에 의존한다. 결제 상품을 바꾸면 규칙도 같이 바꾸고 배포해야 한다(`ServerRulesAcceptEveryBundle` 테스트가 대조). |
| `docs/CursorDash/` | `GAME_SPEC.md`(게임 규칙), 이 문서. |
| `AGENTS.md`, `README.md` | 작업 규칙, 두 PC 인계 방법. |

`Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`는 Git에 넣지 않는다.

## 2. 실행 흐름

1. `Assets/Scenes/Cyberpunk.unity` — 빌드 씬은 이것 하나다. 로그인·메인·시작·플레이·결과·불꽃 모드가 모두 이 씬에서 동작한다.
2. 로그인은 로비의 한 상태다(`CursorDashMenuEconomy.Login.cs`). 앱 실행 후 첫 로비에서 한 번 묻고, 설정의 로그아웃은 씬을 바꾸지 않고 같은 화면을 다시 연다. 로비 장식(지갑·화살표·성능·시작 문구·하단 막대)은 `Lobby chrome` 묶음 하나로 사라지고 나타난다. 글리치는 `CursorDashGlitch`(TMP 글자 메쉬를 가로 띠로 잘라 밀기, UI는 `CursorDashGlitchGraphic`, 월드 BEST는 `CursorDashGlitchMesh`, 로그인 중 BEST는 `BestHeld`로 숨김).

`Login.unity`는 없앴다(로그인이 로비 안으로 들어옴).

## 3. 코드 구조 (`Assets/Scripts`)

| 영역 | 주요 파일 |
|---|---|
| 라운드 진행 | `StageManager`(+`.Ads`), `CursorDashSpaceFlow`, `CursorDashStartTimeline`, `PatternReader`, `NodeCreator` |
| 피버·배율·불꽃 | `CursorDashFever`, `FeverState`, `FeverBonusField`, `FeverWorldTransition`, `CursorDashOverdrive`, `CursorDashFlameCombat` |
| 노드 | `Gameplay/Object/Node/` — `NormalNode`(원형), `ArrowNode`(육각), `FeverBonusNode`, `DefenceNode`, `LaserNode` |
| 플레이어 | `PlayerCharacterController`, `PlayerCharacterAfterImage`(꼬리), `VirtualJoyStick` |
| 연출 | `CursorDashCircuits`, `CircuitPathGraph`, `LocalImpactDistortion`, `CursorForeground`, `NexusEnergy` 등 |
| 조정값 | `CursorDashTuning`(허용 목록 파라미터), `Resources/CursorDash/VisualPrototype.asset`, `MultiplierDifficulty.asset` |
| UI | `CursorDashMenuEconomy*`(메인·하단 랭킹/상점/설정 막대(`.Tabs`)·상점·구매 확인·결과 보상 줄·결과→잔액 재화 날림과 잔액 롤(`.Collect`), 코드로 생성), `CursorDashUiKit`(390×693 기준 프레임·공통 색·사각 버튼·선 아이콘), `CursorDashSettingsUI`·`CursorDashSettingsView*`(랭킹·설정 시트·Pause, `.Theme`이 실행 중 메인과 같은 모양으로 바꾸고 랭킹 내 줄(순위 칸)·언어 펼침 목록을 만듦. 프리팹의 2탭 막대는 메인에서 숨기고 그 자리에 메인의 3탭 막대가 놓임), `CursorDashTypography`(글꼴) |
| 아이콘 | `CursorDashLineIcon`은 `Resources/CursorDash/Icons/<Glyph>.png`(Lucide 1.91.0 ISC, Google G 공식, 튜토리얼 손은 Phosphor 2.1.1 MIT)가 있으면 그 그림을 그리고 없으면 선으로 그린다. 출처·라이선스는 `Icons/ThirdPartyNotices.txt`. 설정의 `MenuIcons`(트로피·설정·되돌리기·지구본·⌄)도 같은 Lucide 그림. 새 아이콘은 SVG를 256px 흰색 PNG로 렌더해 같은 이름으로 넣는다(스프라이트, 밉맵, 무압축). |
| 로비 부품 | `CursorDashMenuEconomy`(+`.Layout` `.Tabs` `.Collect` 재화 비행 `.Login` 로그인 상태 `.Unlock` 자물쇠·깨짐 `.NoAds` 광고 제거 보상 화면), `CursorDashLanguageList`(로그인·설정 공용 언어 목록). 설정 시트 캔버스는 실행 중 로비 위(메뉴+170)로 올린다. |
| 튜토리얼 | `CursorDashPractice`(+`.Guide`: 이동·원형·육각 단계와 판정), `CursorDashGhostDemonstration`(회색 고스트, 현재 행동 `Current`), `CursorDashTutorialOverlay`(왼쪽 위 단계 표시·손 안내·고스트 설명·진행 점, 코드로 생성), `CursorDashGuideFlow`(진행·마무리 시계) |
| 계정·결제 | `Services/CursorDashGuestSession*`(Firebase REST: 게스트·Google·랭킹·진행·지갑), `DummyIAP`, `CursorDashDeviceShop` |
| 광고 | `Scripts/Ads/CursorDashRoundAds`(asmdef `CursorDash.Ads`), `DummyAds`, `DummyAdView` |
| 공통 | `Services/GameManager`(GameManager·SoundManager), `Services/System/ExtensionMethods` |

## 4. 웹 연동 파일 (삭제 금지)

- `Assets/Plugins/WebGL/CursorDashGoogle.jslib` — Google 로그인 팝업.
- `Assets/Plugins/WebGL/CursorDashBridge.jslib` — HTML 개발자 패널 연결.
- `Assets/WebGLTemplates/CursorDash/` — 빌드 템플릿(`PROJECT:CursorDash`).
- `Assets/StreamingAssets/cursordash-firebase.json`, `cursordash-google.html` — Firebase 설정과 Google 로그인 페이지.
- `Assets/Resources/` 전체 — 코드가 이름으로 불러오는 셰이더·폰트·커서 스프라이트·프로필.

## 5. 개발 도구 (`Assets/Editor/CursorDashTools`, 메뉴 `Tools → CursorDash`)

| 메뉴 | 하는 일 |
|---|---|
| WebGL 빌드 | buildId(`cursordash-날짜-시각-커밋`)를 `Resources/CursorDash/BuildIdentity.txt`에 기록하고 빌드 씬으로 WebGL을 빌드한다. 출력은 `<저장소>/Builds/WebGL/<buildId>/`(Git 제외)이고 `build-summary.md`, `size-report.md`가 함께 생긴다. 압축(Brotli/Gzip/끄기)과 Decompression Fallback은 이번 빌드에만 적용하고 원래 설정으로 되돌린다. 빌드가 실패하면 buildId도 되돌린다. |
| 용량 리포트 → 최근 빌드 기준 | 마지막 빌드에 실제로 들어간 에셋을 크기순으로 보여 준다. `Builds/Reports/size-latest-build.md` |
| 용량 리포트 → 빌드 없이 예상 | 빌드 씬·Resources 의존성의 원본 크기(텍스처는 가져온 뒤 크기)를 보여 준다. `Builds/Reports/size-estimate.md` |
| 미사용 에셋 검사 | 빌드 씬·Resources·기본 셰이더·아이콘에서 닿지 않는 에셋과, 아무도 이름을 부르지 않는 스크립트를 찾는다. 선택한 파일을 휴지통으로 옮길 수 있다. 문자열 경로로만 쓰는 파일은 찾지 못한다. |

회귀 테스트는 `Assets/Editor/Tests/CursorDashRuleTests.cs`다(Window → General → Test Runner → EditMode). 피버 게이지·배율·불꽃 진입, 전면/보상형 광고 간격, 커서 표·재화 정산·기기 상점을 Play 없이 검사한다. 지갑·상점 내부 규칙은 `Scripts/Shared/CursorDashAssemblyInfo.cs`의 `InternalsVisibleTo`로 테스트에서 접근한다.

## 6. 빌드와 배포

- 빌드: 위 `WebGL 빌드` 메뉴를 쓴다.
- WebGL 플레이어 설정: 압축 Brotli + Decompression Fallback(GitHub Pages·Cloudflare 공용), IL2CPP 코드 생성 OptimizeSize, 관리 코드 스트리핑 Low.
- 배경음악은 없다. `SoundManager.PlayBGM`은 정지만 하고 맵 정보·BGM AudioSource에 곡을 연결하지 않는다. 설정의 배경음 음량 항목은 남아 있다.
- 공개 위치:
  - GitHub Pages(`gh-pages` 브랜치): 루트, `/web/`, `/wasm-size/`, `/flame/`.
  - Cloudflare Workers 운영판: https://cursordash.edan2251.workers.dev/ (`gh-pages`의 `wrangler.jsonc`가 `./web` 제공)
  - 13강 결제판: https://lecture13-iap-cursordash.edan2251.workers.dev/

## 7. 현재 상태와 다음 작업

- 2026-12-12: 실제 게임에 쓰이지 않는 씬·스크립트·에셋, 이전 Editor 도구·테스트 전체, 작업 기록 폴더, 이력 문서를 삭제했다. 위 개발 도구 4종을 새로 만들었다(회귀 테스트 22/22 PASS, 미사용 검사 0건).
- 기준 빌드 `cursordash-20261212-2134-1c99be2-dirty`(압축 Disabled, 879초, 오류 0·경고 14): `.wasm` 42.3MB, `.data` 36.4MB, 전체 83.2MB. 빌드에 들어간 에셋(묶기 전 크기) 70.1MB 중 Paperlogy SDF 2개 33.6MB, BGM 3개 13.7MB(BGM은 `SoundManager.PlayBGM`이 재생하지 않음), 같은 Flash 배경 PNG 2장 4MB. 경고는 `ArrowNode` 미사용 필드 6개와 셰이더 경고 8개다.
- 용량 1차: Paperlogy SDF 2개(옛 HUD 텍스트 14개는 실행 중 이사만루로 바뀌므로 저장 폰트를 이사만루 View SDF로 교체), 재생되지 않는 BGM 3곡, 불꽃 맵의 쓰이지 않는 배경 PNG를 삭제했다. 메뉴 아이콘 최대 크기 128, IL2CPP OptimizeSize, 압축 Brotli + Fallback을 적용했다. 빌드 없이 예상한 에셋 합계 121.3MB → 약 29MB.
- 검증 빌드 `cursordash-20261212-2313-1c99be2-dirty`(Brotli, 361초, 오류 0·경고 8 셰이더): 출력 전체 83.2MB → 15.9MB(`.wasm` 6.9MB, `.data` 4.7MB, 압축 후). 압축 헤더 없는 로컬 서버에서 로그인 화면까지 로드 확인.
- 남은 큰 항목: 텍스처 약 15MB(로고·노드 효과 시트 일부 무압축), 이사만루 TTF 2개 4MB(런타임 동적 아틀라스 원본), Sarasa 일·중 SDF 4.2MB, TMP 기본 LiberationSans SDF 2.2MB.
- 런타임 1차(에디터 Play 측정, 메뉴/라운드): 프레임 6.66/6.96ms → 3.96/4.02ms, 프레임당 GC 27.8/48.7KB → 1.9/2.3KB.
  - `CursorDashTuning` 읽기: 키 사전 조회, 값이 바뀔 때만 복사, 대체값 토큰 재사용(읽기당 400~1100B 할당 제거).
  - 회로(`CursorDashCircuits`, `CircuitStrokeBuffer`): 화면 좌표를 정점마다 네이티브 호출 대신 행렬로 계산, 이웃 조각의 끝점·색 재사용, 피버 진입 때만 밀어내기 계산. 회로 준비 4.3ms → 2.0ms.
  - WebGL: 개발자 모드가 꺼져 있으면 HTML 도구 스냅샷(0.25초마다 전체 파라미터 JSON)을 한 번만 보낸다. `CursorDashRuntimeUI.OnGUI`는 WebGL에서 제외.
- 남은 런타임 비용: 회로 색 계산(`At`/`Tint`, 프레임당 약 2ms), `LocalImpactDistortion` 후처리 합성(약 0.5ms), OnGUI 2개(피버 진단·가짜 광고, 프레임당 약 0.7KB).
- 2026-12-13: 메인 로비·결과 화면 개편(`fa77ca9`). 빌드 `cursordash-20261213-0636-fa77ca9`(Brotli + Fallback, 290초, 오류 0·경고 14 기존과 같음, 출력 16MB)를 GitHub Pages 루트와 `/web/`에 올렸다. Cloudflare 운영 Worker와 Firebase 규칙(새 커서 묶음)은 로그인이 필요해 아직 배포하지 않았다.
- 다음: Cloudflare 운영 Worker·Firebase 규칙 배포, 실기기 터치(스와이프·누른 손가락 이어받기) 검수.
