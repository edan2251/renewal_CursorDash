# CursorDash 프로젝트 안내

## 1. 저장소 구성

| 경로 | 내용 |
|---|---|
| `Cursor-Dash-master/` | Unity 프로젝트(6000.3.23f1, WebGL). Unity Hub에는 이 폴더를 등록한다. |
| `firebase/` | Realtime Database 규칙(`database.rules.json`)과 `firebase.json`. 로그인·랭킹·지갑·결제·데이터 추적(`events`, 추가만 가능)이 이 규칙에 의존한다. 결제 상품을 바꾸면 규칙도 같이 바꾸고 배포해야 한다(`ServerRulesAcceptEveryBundle` 테스트가 대조). |
| `analytics/` | 지표 페이지. `cursordash-metrics.html`(우리 게임 전용: 접속 종료·판 도중 이탈·광고 도중 종료 계산), 수업용 `지표 보기.html`, 예시 `sample_events.json`. 콘솔에서 `events`를 JSON으로 내보내 넣는다. |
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
| UI | `CursorDashMenuEconomy*`(메인·하단 랭킹/상점/설정 막대(`.Tabs`)·상점·구매 확인·결과 보상 줄·결과→잔액 재화 날림과 잔액 롤(`.Collect`), 코드로 생성), `CursorDashUiKit`(390×693 기준 프레임·공통 색·사각 버튼·선 아이콘·글자 크기 6단계 `Type*`·시트 단위 `SheetUnit`·왼쪽 시작선 `EdgeMargin`), `CursorDashSettingsUI`·`CursorDashSettingsView*`(랭킹·설정 시트·Pause, `.Theme`이 실행 중 메인과 같은 모양·글자 크기 단계로 바꾸고 랭킹 내 줄(순위 칸)·언어 펼침 목록을 만듦. 프리팹의 2탭 막대는 메인에서 숨기고 그 자리에 메인의 3탭 막대가 놓임), `CursorDashTypography`(글꼴) |
| 아이콘 | `CursorDashLineIcon`은 `Resources/CursorDash/Icons/<Glyph>.png`(Lucide 1.91.0 ISC, Google G 공식, 튜토리얼 손은 Phosphor 2.1.1 MIT)가 있으면 그 그림을 그리고 없으면 선으로 그린다. 출처·라이선스는 `Icons/ThirdPartyNotices.txt`. 설정의 `MenuIcons`(트로피·설정·되돌리기·지구본·⌄)도 같은 Lucide 그림. 새 아이콘은 SVG를 256px 흰색 PNG로 렌더해 같은 이름으로 넣는다(스프라이트, 밉맵, 무압축). |
| 로비 부품 | `CursorDashMenuEconomy`(+`.Layout` `.Tabs` `.Collect` 재화 비행 `.Login` 로그인 상태 `.Unlock` 자물쇠·깨짐 `.NoAds` 광고 제거 보상 화면), `CursorDashLanguageList`(로그인·설정 공용 언어 목록). 설정 시트 캔버스는 실행 중 로비 위(메뉴+170)로 올린다. |
| 튜토리얼 | `CursorDashPractice`(+`.Guide`: 이동·원형·육각 단계, 첫 시연 멈춤 → 체크 한 번 → 슬로모션 → 연습 순서와 판정, `StageManager.SetGuideTimeScale`를 부드러운 트윈으로 조절), `CursorDashGhostDemonstration`(하늘색 고스트·시연 노드, 멈출 순간 `MomentDue`, 멈춤 강조 `Highlight`/`PresentHighlight`: UI 카메라 층의 어두운 막(페이드 인/아웃) 위로 고스트·노드 계층을 옮기고 막이 걷히면 되돌림. 넥서스·내 커서는 보드 카메라 이미지 효과로 합성되므로 월드 막으로는 덮이지 않음), `CursorDashTutorialOverlay`(체크리스트·곡선 손 안내·고스트 고리·육각 점선 길·멈춤 문구와 체크 버튼(누름 연출), 코드로 생성. `CursorDashRingLine` 그림), `CursorDashGuideFlow`(진행·마무리 시계). 멈춤은 `StageManager.SetGuideTimeScale` |
| 계정·결제 | `Services/CursorDashGuestSession*`(Firebase REST: 게스트·Google·랭킹·진행·지갑), `DummyIAP`, `CursorDashDeviceShop` |
| 광고 | `Scripts/Ads/CursorDashRoundAds`(asmdef `CursorDash.Ads`, 광고 표시·닫힘·보상 이벤트를 밖으로 알림), `DummyAds`, `DummyAdView`(KnockBox 하우스 광고 그리기), `KnockBoxAdReel`(보상형 영상: VideoPlayer 2개 교차), `CursorDashExternalLink`(새 탭 링크). 그림은 `Resources/CursorDash/Ads/`, 영상은 `StreamingAssets/CursorDash/Ads/knockbox_*.mp4`(WebGL은 URL로만 영상을 재생; 832×720·4초·소리 없음, 너비는 16의 배수여야 Windows에서 깨지지 않음) |
| 데이터 추적 | `Assets/DummyAnalytics/`(수업 모듈, 고치지 않음), `Services/CursorDashAnalytics`(어디서 무엇을 기록할지, 모듈 오브젝트를 코드로 만듦). 초기화는 `CursorDashGuestSession.SetTokens`(로그인·토큰 갱신마다) |
| 공통 | `Services/GameManager`(GameManager·SoundManager), `Services/System/ExtensionMethods` |
| 사운드 | `Services/GameManager/CursorDashAudio`(SoundManager가 Awake에서 붙임: 효과음 14보이스 풀·`SoundCue`별 음량/동시 재생 수/최소 간격, 라운드 상태로 고르는 배경음 2소스 교차, 볼륨 더킹). 음원은 `Resources/CursorDash/Audio/SFX`(wav 24, 모노, Decompress On Load)·`BGM`(ogg 4, Compressed In Memory). 예전 `PlaySFX(ClipTag)`는 새 소리로 연결되고 `BGMSource`는 지금 들리는 배경음 소스를 돌려준다(일시정지·사망 피치 연출 유지). WebGL에는 오디오 필터가 없어 더킹은 음량만 쓴다 |

## 4. 웹 연동 파일 (삭제 금지)

- `Assets/Plugins/WebGL/CursorDashGoogle.jslib` — Google 로그인 팝업.
- `Assets/Plugins/WebGL/CursorDashBridge.jslib` — HTML 개발자 패널 연결.
- `Assets/Plugins/WebGL/CursorDashAnalytics.jslib` — 탭이 가려지거나 닫힐 때 `session_end` 한 건 보내기.
- `Assets/Plugins/WebGL/CursorDashLinks.jslib` — 광고 버튼 링크를 새 탭으로 열기(페이지가 이미 활성화됐으면 바로, 손가락이 아직 눌려 있으면 뗄 때 열어 팝업 차단을 피함).
- `Assets/WebGLTemplates/CursorDash/` — 빌드 템플릿(`PROJECT:CursorDash`). 파비콘·홈 화면 아이콘(`icon-192/512`, `apple-touch-icon`)·`manifest.webmanifest`·링크 미리보기(`og-image.png`, 절대 주소는 Worker)를 넣는다. 로딩 화면(`#cd-loader`)은 어두운 남색 단색(#020511, 게임의 불 꺼진 배경과 같은 색) 위에 아이콘 하나를 로그인 커서 자리에 두고, 진행은 아이콘 둘레를 따라 차오르는 선 하나다(전체 그라데이션 외곽선 위의 배경색 덮개 두 장이 회전하며 드러남). Unity가 다운로드(0~0.9)만 알려 주므로 다운로드는 0~70%(보고 사이에도 조금씩 진행), 엔진 시작은 시간 기준으로 95%까지 점점 느려지며, 표시값은 목표를 속도 제한으로 따라가고 최소 0.6초는 보인다. 엔진 코드 준비 직후 페이지가 두 번(엔진 시작·첫 장면) 통째로 멈추므로 `WebAssembly.instantiate` 결과 전달 시점부터는 회전을 Web Animation(transform)으로 넘겨 멈춤 중에도 97% 쪽으로 계속 차오르고, 완료 시 나머지 채움과 아이콘 사라짐도 Web Animation으로 이어진다. 애니메이션 시작 시각은 `performance.now()`로 고정한다(대기 상태로 두면 멈춤 뒤 처음부터 다시 시작해 선이 되돌아간다). 상수는 `index.html`의 `DOWNLOAD_SHARE` 등. 로드가 끝나면 아이콘이 쏙 작아지며 사라지고, 페이지가 `SendMessage("CursorDashWebBridge","LoaderGone")`를 보내면 Unity의 `CursorDashAppIntro`가 등장 연출을 시작한다(신호가 없으면 3초 뒤 스스로 시작). 앱 시작 등장 순서·시간은 `CursorDashAppIntro`의 상수에 있다. Unity 스플래시는 끈다. 원본 아이콘은 `Art/UI/Branding/cursordashICON.png`.
- `Assets/StreamingAssets/cursordash-firebase.json`, `cursordash-google.html` — Firebase 설정과 Google 로그인 페이지.
- `Assets/Resources/` 전체 — 코드가 이름으로 불러오는 셰이더·폰트·커서 스프라이트·프로필.
- `Assets/Editor/Fonts/SarasaUI/` — 일본어·중국어 메뉴 아틀라스(`Sarasa UI J/SC Menu SDF`, 정적 2048×1024, 48pt, 패딩 6)를 다시 굽는 원본 TTF. 빌드에는 들어가지 않으며 미사용 에셋 검사에 잡혀도 지우지 않는다. 플레이어 문구는 `CursorDashUiKit.T(ko, en, ja, zh)`로 쓰고 ja/zh에서는 `RegionalFont`로 글꼴을 바꾼다(이사만루에는 한자가 없다). 문구를 추가하면 아틀라스를 다시 구워 □를 막는다. 모의 광고 화면(IMGUI)은 TMP를 못 써서 `Resources/CursorDash/Fonts/Sarasa UI J Ad.ttf`·`SC Ad.ttf`(광고 문구 글자만 남긴 약 15KB 부분 글꼴, fontTools로 이 원본에서 잘라냄)를 쓰고, 없으면 영어로 나온다. 광고 문구를 바꾸면 이 두 파일도 다시 만든다(KnockBox 광고의 두 버튼은 일·중에서 영어로 그려 이 글꼴을 쓰지 않는다).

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
- 사운드 출처: 효과음은 Mixkit 무료 효과음(게임 사용 가능, 출처 표기 불필요, 원본 파일 재배포 금지)과 OpenGameArt CC0을 가공·합성한 것. 배경음은 Bleak Terminal(메인, CC0)·New Factory(사이버펑크, Alexander Ehlers, CC0)·System Overload(피버, CC0, 오류 세상 가공)·Soul Ripper(불꽃, Alexandr Zhelanov, CC BY 4.0 — 게임 설정 화면에 출처 표시 필수). Mixkit 음악은 게임에 쓸 수 없어 쓰지 않는다.
- 공개 위치:
  - GitHub Pages(`gh-pages` 브랜치): 루트, `/web/`, `/wasm-size/`, `/flame/`.
  - Cloudflare Workers 운영판: https://cursordash.edan2251.workers.dev/ (`gh-pages`의 `wrangler.jsonc`가 `./web` 제공)
  - 13강 결제판: https://lecture13-iap-cursordash.edan2251.workers.dev/

## 7. 현재 상태와 다음 작업
- 2026-12-16: 광고 화면을 KnockBox 하우스 광고로(`b6d72ab`): 전면 썸네일, 보상형 영상 8개 교차, STOVE·트레일러 버튼. 빌드 `cursordash-20261216-0108-b6d72ab-dirty`(Brotli + Fallback, 256초, 오류 0·경고 16, 출력 22MB; `-dirty`는 미추적 `presentation/` 때문)를 GitHub Pages 루트·`/web/`와 Cloudflare 운영 Worker에 올렸다. Firebase 규칙은 바뀌지 않아 배포하지 않았다. 웹 빌드에서 실제 광고를 띄워 영상 교차와 버튼 새 탭 열기를 눌러 보는 검수, 휴대폰 확인은 아직 하지 않았다.
- 2026-12-16: 사운드 적용(`0c95a88`): 무거운 효과음 24종과 배경음 4곡(메인·사이버펑크·피버·불꽃), 육각 충전·불꽃 경고 박자음, 설정 시트에 CC BY 출처. 빌드 `cursordash-20261216-0016-0c95a88-dirty`(Brotli + Fallback, 275초, 오류 0·경고 17, 출력 20MB; `-dirty`는 미추적 `presentation/` 때문)를 GitHub Pages 루트·`/web/`와 Cloudflare 운영 Worker에 올렸다. Firebase 규칙은 바뀌지 않아 배포하지 않았다. 휴대폰 스피커로 실제로 들어 보는 검수는 아직 하지 않았다.
- 2026-12-15: 앱 아이콘·링크 미리보기, 단순한 로딩 화면, 앱 시작 등장 연출(`64d8b9e`). 빌드 `cursordash-20261215-2014-64d8b9e-dirty`(Brotli + Fallback, 307초, 오류 0·경고 16, 출력 17MB; `-dirty`는 미추적 `presentation/` 때문)를 GitHub Pages 루트·`/web/`와 Cloudflare 운영 Worker에 올렸다. Firebase 규칙은 바뀌지 않아 배포하지 않았다. 실제 휴대폰 홈 화면 추가·카카오톡 링크 미리보기는 아직 확인하지 않았다.
- 2026-12-15: 불꽃 테마 피드백(`690a41f`, 튜토리얼·글꼴 정리 `667b247` 포함). 빌드 `cursordash-20261215-0623-690a41f-dirty`(Brotli + Fallback, 323초, 오류 0·경고 14, 출력 17MB; `-dirty`는 미추적 `presentation/` 때문)를 GitHub Pages 루트·`/web/`와 Cloudflare 운영 Worker에 올렸다. Firebase 규칙은 바뀌지 않아 배포하지 않았다.
- 2026-12-14: 14강 데이터 추적(`b7690da`). 빌드 `cursordash-20261214-0130-b7690da`(Brotli + Fallback, 847초, 오류 0·경고 14, 출력 15MB)를 GitHub Pages 루트·`/web/`와 Cloudflare 운영 Worker에 올렸고, Firebase 규칙에 `events`를 더해 배포했다. 배포에는 `Build`·`TemplateData`·`StreamingAssets`(로그인용 Firebase 웹 설정·Google 창)·`index.html`·`version.json`이 모두 들어가야 한다. 지표는 Firebase 콘솔에서 `events`를 JSON으로 내보내 `analytics/cursordash-metrics.html`에 넣는다(개발 중 테스트 계정 uid는 제외 칸에).
- 다음: 실기기 터치(스와이프·누른 손가락 이어받기) 검수.
