# CursorDash 현재 상태와 다음 한 작업

## 2026-11-29 — 전면 광고 닫기 후 다음 판 자동 시작 운영 배포

게임 소스 `1729c2c`, 운영 Worker `15e9c0f1-355d-47b9-9ad0-c0fea2b68036`에 트래픽 100%를 연결했다. 광고가 닫힌 뒤 손을 떼는 프레임까지 게임 UI 입력을 막고, 이어지는 업데이트에서 예약된 시작을 한 번만 실행한다.

- PASS. 기존 공개판의 원형 닫기는 이번 비교에서 정상 동작했다. 앞선 간헐 현상과 구분한다. 수정판 미리보기의 원형 × 및 실제 운영 사이트의 원형 ×와 닫기 문구를 각각 별도 Chrome 오프라인 세션에서 확인했다. 각 세션에서 일반 3판·120초를 채워 광고를 띄우고 닫기가 표시된 뒤 해당 위치만 한 번 눌러 추가 입력 없이 다음 판의 플레이 화면에 진입했다.
- PASS. Unity 편집 검사 23/23. 입력 시스템을 등록한 별도 검사에서 닫기 프레임의 입력 차단·지연된 시작 1회·광고 없는 즉시 시작 확인. 최초 검사에서는 편집기 입력 시스템이 등록되지 않아 검사 준비를 수정했다. 공개 직후 HTML이 한 차례 이전 버전이었으며 재확인에서 공개 파일 8개 해시 일치.
- 실기기 터치 검수는 NOT_RUN. 운영 주소 https://cursordash.edan2251.workers.dev/ . Git은 로컬 커밋까지만 진행했다.


## 2026-11-29 — 120초·3판 전면 광고 운영 검증

11월 28일 실제 게임 사이트 https://cursordash.edan2251.workers.dev/ 에 게임 커밋 `aa70a96`을 게시했다. Worker `d16db261-076d-43fb-ae80-0745c50f7c52` 트래픽 100%. Unity WebGL 오류 0·경고 1. 전환 직후 운영 version.json이 이전 값을 한 차례 반환했고 재확인에서 미리보기와 운영 각각 8개 파일 SHA-256이 빌드와 일치했다.

- PASS. 운영 Chrome 오프라인 세션 2회에서 3판 완료·120초 경과 후 ×2 광고 시청 → 4판 즉시 시작 → 4판 완료 → 5판 시작 전 전면 광고를 확인했다. 두 번째 실행에서 보상 광고를 닫고 약 63초 만에 전면 광고가 나왔으며 닫기 문구를 누른 뒤 추가 시작 탭 없이 5판에 진입했다. 첫 검사에서 원형 닫기를 누른 뒤에는 메인이 관찰돼 5판 자동 진입은 그 실행에서 확인되지 않았다. 기존 운영판 비교에서는 같은 순서에서 5판도 광고 없이 시작했다.
- 독립 브라우저의 튜토리얼 완료 표시만 설정하고 판수·광고 시계는 실제 플레이로 누적했다. 실제 모바일 기기와 실광고 SDK는 검수 범위 밖이다. 소스와 검증 기록은 요청대로 로컬에 커밋했고 GitHub 푸시는 사용자가 진행한다.


## 2026-11-28 — 전면 광고와 보상 광고 시계 분리 (로컬)

3판·120초 정책과 보상 광고 표시 직후 한 번 건너뛰기를 적용했다. PASS: Unity 편집 모드 23/23, 119.999초·120초 경계, 보상 완주·중단 후 누적 판수와 기존 시계 유지, 미준비와 다음 전면 광고 종료 기준 확인. 운영 사이트에는 기존 180초 정책이 적용 중이다. 다음 확인은 일반 게임에서 보상 직후 한 판을 진행하는 것이다.


## 2026-11-28 — 결과 복귀와 점수 반응 운영 배포

운영 사이트 https://cursordash.edan2251.workers.dev/ 에 게임 소스 `c8defb8`, Worker `2bdf11f4-5e15-471a-9aa9-aba328caf10e`를 100% 배포했다. 결과 배경 탭의 0.45초 메인 복귀를 복원하고 보상 숫자의 도달 시간과 확대 반응을 통일했다. 긴 숫자의 양끝은 숫자 높이 기준으로 이동한다.

- PASS. 60fps에서 1점·19점·999점·40자리 모두 60번째 프레임에 보상 도달, 최대 확대 반응 동일. 폭 1·4·12의 양끝 이동 동일. 보상 전후 탭·중복 탭·전환 중간/끝 검증, Unity 결과 화면 13/13.
- PASS. WebGL 빌드 오류 0·경고 7. 미리보기와 운영 각각 8개 파일 SHA-256 대조. 공개 Chrome에서 오프라인 한 판을 마치고 0점 결과 → 배경 탭 → 메인 화면을 확인했다. 큰 점수 비교는 편집기 검사이며 실기기 검수는 NOT_RUN.
- BLOCKED. GitHub 계정의 외부 앱 승인 제한으로 이번 소스와 릴리스 기록은 로컬에 보관했다. 다음 작업은 계정 제한 해제 후 main을 푸시하는 것이다.


## 2026-11-28 — 결과 화면에서 메인으로 돌아가는 연출 복원 (로컬)

공개 소스 59e5884에서 배경 탭이 Home을 즉시 호출해 기존 0.45초 전환을 생략했다. 배경 탭으로 복귀 연출을 시작하고 로고·시작 안내·BEST 숫자와 글자 크기를 이어 준다. 보상 집계 도중 나가면 현재 표시 중인 숫자에서 시작한다.

- PASS. 별도 프로젝트에서 Unity 결과 화면 편집 모드 13/13. 비그래픽 실행에서 건너뛴 링 픽셀 검사도 DX11 재실행에서 통과했다. 보상 전후 배경 탭, 표시 점수 연속성, 중복 탭 차단, 전환 절반과 완료를 별도 재현했다.
- NOT_RUN. 실제 플레이와 웹 재배포. 다음 확인은 결과의 빈 곳을 눌렀을 때 메인 로고와 점수가 돌아오는 속도를 직접 보는 것이다.


## 2026-11-28 — 광고 업데이트 운영 배포

[실제 게임 사이트](https://cursordash.edan2251.workers.dev/)에 게임 소스 `59e5884`, 빌드 `cursordash-prod-20261128-59e5884`를 게시했다. Cloudflare 버전 `6a393cd4-f88f-4f9c-8260-ef6958667d2d`에 운영 트래픽 100%를 연결했다.

- PASS. Unity 6000.3.23f1 WebGL 빌드 오류 0건, 경고 8건. 공개 파일 8개의 SHA-256이 로컬과 일치했다.
- PASS. 공개 사이트에서 새 Chrome 세션으로 로그인 화면 → 오프라인 플레이 → 메인 → 튜토리얼 진입을 확인했다. 처리되지 않은 페이지 오류 0건.
- PASS. Firebase의 기존 점수·진행 규칙을 대조한 뒤 개인 광고 통계 규칙을 게시했다. 운영 규칙을 다시 읽어 저장소와 일치함을 확인했다.
- NOT_RUN. 이번 공개 검수에서 모바일 실기기 및 광고 완주 후 랭킹 반영은 실행하지 않았다. 다음 확인 항목은 로그인 후 한 판의 보상 정산이다.


## 2026-11-28 — 결과 A안 적용과 메인 로고 검토 (D-094)

시작은 깨끗한 `main e13d9cd`였다. 결과의 다시하기 버튼을 제거하고, 큰 숫자 아래에 준비된 **▷ 광고 보고 점수 ×2**만 배치했다. 숫자·빈 배경을 새로 누르면 해당 프레임에 메인으로 돌아간다. 보상 정산 뒤 숫자가 오르는 도중에도 같은 조작이 가능하다. 메인에서는 다음 입력으로 새 판을 시작하며 기존 전면 광고 조건이 적용된다. [적용한 결과 화면](evidence/lecture11-result-single-line.png)

- **PASS · Unity 6000.3.23f1 편집 모드 47/47.** 결과·광고 표시 13건, 광고 정책 10건, 전투 득점·피버 24건을 별도 사본에서 실행했다. 세로와 가로에서 글자 위의 실제 UI 히트가 1회 보상 동작을 호출하고, 점수·화면 가장자리·예전 다시하기 자리와 숨겨진 문구는 배경 탭에 열려 있음을 확인했다.
- **PASS · 입력 경로와 시각 검토.** 최초 검사에서 투명 배경의 히트가 잡히지 않아 문구 자체에 터치 판정을 연결했다. 추가 검사에서 배경의 누름과 광고 문구의 누름이 겹치는 경우를 찾아, 같은 문구 영역을 배경 복귀에서 제외했다. 수정 후 광고 중 배경 차단, 광고를 닫은 손가락 차단, 보상 12→24가 정산된 뒤 새 탭으로 즉시 Main 진입, 한 탭으로 다음 판이 시작되지 않는 것을 편집기 사본에서 재현했다. 실제 프리팹으로 세로 24점과 가로 9자리 배치, 메인 현재 화면과 로고 세 가지 시안을 렌더링했다. [메인 로고 비교와 추천](MAIN_LOGO_OPTIONS_20261128.md)
- **NOT_RUN · 실제 플레이와 배포.** 손으로 하는 Play, 휴대폰 터치, WebGL 빌드와 공개 배포는 이번에 실행하지 않았다.

다음 한 작업은 메인에서 **로고 생략**, **좌상단의 작은 원본**, **시작 안내에 화살표** 중 원하는 배치를 고르는 것이다.

## 2026-11-28 — 광고 진행 링, 보상 점수 연출, 결과 조작 시안 (D-093)

시작은 깨끗한 `main 0b3d2c1`이었다. 더미 광고의 우측 상단에 실제 남은 시청 시간과 연동한 청록색 링을 붙였다. 보상 완주 후 기존 점수에서 2배 점수까지 전투의 숫자 롤과 탄성을 적용한다. 결과의 다시하기·광고 버튼 배치는 세 가지 시안으로 비교할 수 있다. [확인 순서와 시안](LECTURE11_ADS_PLAN.md)

- **PASS · Unity 6000.3.23f1 편집 모드 46/46.** 결과·광고 표시 12건, 광고 정책 10건, 전투 득점·피버 24건을 분리한 프로젝트 사본에서 실행했다. Direct3D 11로 빈 링부터 ¼·½·¾·완료까지 네 방향의 픽셀을 읽었다. 세로·가로·고밀도 화면의 우측 상단 배치, 지연된 첫 프레임, 12→24의 중간 숫자, 0·1·40자리 점수와 다음 판 초기화를 확인했다.
- **PASS · 편집기 시각 검토.** Cyberpunk 결과 배경·서체 위에 버튼 배치 세 안을 비교했다. 실제 결과 표시 값과 탄성을 사용해 12→24 구간을 프레임으로 렌더링했다. [결과 버튼 비교](evidence/lecture11-result-designs.png) · [점수 연출 미리보기](evidence/lecture11-reward-score.gif)
- **NOT_RUN · 실제 조작과 배포.** 이번 검증은 편집 모드와 그래픽 렌더링까지 진행했다. 손으로 누르는 Unity Play, 휴대폰, WebGL 빌드와 운영 배포는 미실행이다.

다음 한 작업은 결과 화면에서 **점수 아래 한 줄**, **하단 서랍**, **넥서스 원호** 중 어느 배치를 쓸지 고르는 것이다.

## 2026-11-28 — 11강 광고 구현 및 검증 (D-092)

시작은 깨끗한 `main 27ffddf`였다. 사용자가 확정한 재시작 전면 광고와 결과 보상형 광고를 Cyberpunk 씬에 연결했다. 결과 배경을 눌러 메인으로 돌아가는 조작은 계속 쓸 수 있다. 다시하기 직전의 3판·180초·준비 조건, 완주 시 최종 점수 2배와 기존 최고점·공용 랭킹 반영, 비딩 더미, 로그인 UID별 Firebase 횟수를 구현했다. 판수와 마지막 노출 시각은 기기에 보관한다. [설정과 시연 순서](LECTURE11_ADS_PLAN.md)

- **PASS · Unity 6000.3.23f1 편집 모드 37/37.** 별도 프로젝트 사본에서 광고 정책 10건, 실제 씬·결과 UI·점수 관련 4건, 기존 피버·득점 23건을 실행했다. 180초 경계, 미준비·표시 실패, 중도 종료, 중복 통지, 직후 재시작 억제, 전면 제거 권한과 보상 독립성을 확인했다. 원래 점수 렌더러가 읽는 최종 값은 즉시 24점이 되고 표시 숫자는 12→18→24로 변했다. 사본과 작업 폴더의 변경된 Unity 입력 파일 27개가 일치했다.
- **PASS · 로컬 Firebase 인증·Realtime Database 38/38.** 두 로그인 세션의 동시 노출 합산, 재전송 중복 차단, 소유자 접근, 조기 종료와 구분되는 보상 카운터, 12→24점의 같은 개인 기록 및 공개 순위 쿼리를 확인했다. 기존 계정·튜토리얼 검사도 통과했다.
- **NOT_RUN · 실제 플레이와 게시.** 손으로 누르는 광고 흐름, 모바일 터치, WebGL 빌드·배포, 운영 데이터베이스 규칙 반영, 실제 광고사 결제·보상은 이번 검증 범위 밖이다.

다음 한 작업은 **테스트 계정으로 한 판을 마치고 보상 광고를 일찍 닫은 결과와 완주한 결과를 비교하는 것**이다. 제출 시에는 준비되지 않은 버튼 상태, 전면 광고 시점, 개인 통계도 캡처한다.

## 2026-11-26 — 노트북 패키지 복구와 11강 광고 적용안

시작 시 노트북과 GitHub `main`은 `f2985cb`이었고 작업 트리는 깨끗했다. Unity 로그에서 데스크탑 사용자 폴더를 가리키는 두 `file:` 의존성과 그에 따른 Newtonsoft 컴파일 오류를 확인했다. 열린 Unity 6000.3.23f1이 공식 Git의 MCP 10.0.0과 Unity 레지스트리의 Newtonsoft Json 3.2.1을 복원하고 잠금 파일을 다시 생성했다. 직접 의존성 47개와 잠금 항목 50개를 대조했다. 변경된 잠금 항목은 두 개이며 MCP 해시 `d49ae2953580f3481beb1e084a1da2682f0b5610`은 공식 태그의 커밋과 일치한다. [두 PC 인계 절차](../../README.md)

- **PASS · 열린 Unity.** 패키지 등록 뒤 게임·에디터·검사 어셈블리 컴파일 성공, 이 구간 C# 오류 0개, 도메인 다시 로드 완료. 패키지 자체 시작 로그에는 클라이언트 설정 상태 4건 갱신이 표시됐다. 서버 통신은 시험하지 않았다.
- **PASS · 새 경로에서 복원.** 같은 노트북의 공백을 포함한 다른 Git 경로에 `Library`가 없는 임시 프로젝트를 만들었다. 같은 Unity가 MCP 10.0.0을 Git에서, Newtonsoft 3.2.1을 레지스트리에서 등록했다. 잠금 파일의 전체 의존성 그래프가 열린 프로젝트와 같았고, 실제 Unity API에서 체크아웃 판별도 통과했다. 첫 실행은 임시 검사 코드의 동명 `PackageInfo` 타입 때문에 FAIL이었고, 타입의 네임스페이스를 명시한 재검사에서 종료 코드 0을 확인했다.
- **PASS · 소스 위치 검사.** 패널 정리, 피버 진단, 과거 릴리스 빌드 도구의 드라이브 경로 검사 6곳을 공통화했다. 실제 소스와 씬 메타를 사용한 관리형 검사 7건에서 현재 경로·이름이 다른 저장소·Git worktree는 허용하고, Git 표시가 없는 사본·다른 씬 GUID·누락된 씬·다른 폴더 구조는 거부했다. Unity 컴파일러와 프로젝트 참조로 에디터 소스 21개를 별도 컴파일해 오류 0개를 확인했다.
- **NOT_RUN.** 데스크탑 실기기에서의 pull·Unity 실행, 게임 Play, WebGL 빌드·배포, 편집 도구의 에셋 저장·빌드 동작. 광고는 적용안 검토 단계다.

다음 한 작업은 11강 보너스 점수의 공용 랭킹 반영 여부를 정하는 것이다. 전면 광고 빈도, 두 기기에서의 Firebase 합산, 제출 장면도 함께 정리했다. [11강 적용안과 시연 체크리스트](LECTURE11_ADS_PLAN.md)

## 2026-11-25 — 계정·랭킹 소스 정리

시작 시 로컬과 원격 `main`은 `ad6a2c6`으로 같았다. 수정된 추적 파일 22개와 미추적 항목 9,793개를 확인했다. 로그인 씬, 공용 순위표, 계정 최고점·튜토리얼 동기화, Firebase 규칙·테스트, 해당 설정과 검수 문서를 선별했다. 참조 영상·복구 씬·작업 전 사본은 원래 경로에 보관했다. macOS Finder의 `.DS_Store` 두 개는 Git 추적에서 제외했다. 테스트 출력 중 피버 미리보기가 실제 읽는 `Captures/node-alignment-runtime.png`는 소스에 포함했다. 10월 검수 캡처 묶음 6개는 이 체크아웃의 로컬 제외 목록에만 등록했다.

커밋 대상 검사 PASS. 등록된 빌드 씬 3개, 새 Unity 메타 14개, 로그인 씬과 메인·설정 프리팹의 외부 GUID 27개를 대조했다. Firebase 웹 설정은 운영 빌드의 공개 설정과 일치했다. 로컬 Auth·DB 에뮬레이터 회귀 검사 25/25 PASS. Git 공백 경고 85개는 Unity가 생성한 YAML의 값이 빈 필드에서만 발생했다. 이번 작업은 소스 체크포인트이며 Unity 재빌드·Play·운영 재배포는 NOT_RUN. 다음 사용자 검수는 같은 Google 계정으로 두 번째 기기에서 최고점과 튜토리얼 진행도를 대조하는 것이다.

## 2026-11-25 — 10강 Google 계정 최고점과 튜토리얼 이어하기

메인 BEST와 랭킹 상단, 신기록 판정을 Google 계정 최고점에 연결했다. 튜토리얼 원형·육각 실습 횟수와 완료 여부, 첫 피버 안내 완료를 같은 계정으로 복원한다. 격리 Unity EditMode 33/33 PASS, Firebase Auth·DB 에뮬레이터 25/25 PASS. 첫 운영 규칙 검사 두 번은 FAIL. 사용자가 규칙을 다시 게시한 뒤 본인 진행도 조회 200, 미인증·타 UID 조회 거부 PASS. 세 임시 익명 계정은 각각 정리했고 운영 DB에는 쓰지 않았다. [사용 방법](FIREBASE_GUEST_WEBGL.md)

WebGL 빌드 PASS. Unity 6000.3.23f1, 38분 50초, 오류 0·경고 7, Brotli 핵심 파일 및 로더 13,040,369바이트. 같은 빌드로 격리 Chrome 네 개와 로컬 Firebase 사이에서 실제 표시·입력을 확인했다. 기기 최고점 0인 새 브라우저에 메인·랭킹 계정 최고점 37을 표시했고, 육각 1/2로 재개해 실제 조이스틱으로 원형을 파괴하자 세 번째 브라우저가 원형 1/2·육각 1/2를 복원했다. 완료된 서버 검수 데이터를 받은 네 번째 브라우저는 곧바로 일반 전투를 시작했다. Google 자격은 로컬 에뮬레이터용이었다. [계정 최고점 화면](evidence/lecture10-account-best.png), [이어서 시작한 체크리스트](evidence/lecture10-account-checklist.png)

사용자 최종 지시로 배포 대상을 10강 별칭에서 실제 운영 주소로 변경했다. Firebase에 운영 도메인이 등록됐고 해당 원본에서 Google 공식 계정 선택 화면 진입을 확인했다. Worker 버전 `bcbe902e-fe1c-465a-95de-a006454032ae`, 운영 배포 `88eb2c94-0f8d-465f-8261-dee940e7419a`의 트래픽 100%를 확인했다. 버전 고정 주소와 운영 주소의 빌드 ID, 파일 일곱 개의 SHA-256, Brotli·WASM MIME이 모두 일치했다. 10강 제출 별칭은 D-089를 유지한다. 직전 9강 버전 고정 주소에서 이전 빌드 ID도 확인했다. [현재 운영판](https://cursordash.edan2251.workers.dev/), [이전 9강판](https://ee508255-cursordash.edan2251.workers.dev/), [10강 제출판](https://lecture10-guest-cursordash.edan2251.workers.dev/)

운영 WebGL PASS. 격리 Chrome에서 실제 게스트로 랭킹을 열고 Google 계정 선택 화면을 확인했다. 로그인을 취소한 뒤 같은 게스트로 복귀했다. 운영 DB에 검수 기록을 쓰지 않았고 임시 인증 계정을 삭제했다. 이번 Cloudflare CLI 세션도 로그아웃했다. 실제 개인 Google 계정의 최종 동의, 두 휴대폰 사이의 복원, 모바일 성능은 NOT_RUN. 다음 사용자 검수는 같은 Google 계정으로 두 번째 기기에 로그인해 최고점과 진행 중이던 체크리스트를 대조하는 것이다.

## 2026-11-25 — 10강 Google 로그인과 기존 손님 기록 연결

게스트·오프라인 입장을 유지하고 로그인 화면에 Google 로그인, 랭킹 패널에 손님의 Google 계정 연결 버튼을 추가했다. 연결한 손님의 서버 경로와 최고점은 보존하며 기존 점수가 있으면 표시 이름만 갱신한다. 인증을 취소하거나 이미 다른 손님이 사용한 Google 계정을 선택해도 기존 손님으로 계속 플레이할 수 있다. [사용 순서와 콘솔 설정](FIREBASE_GUEST_WEBGL.md)

격리 Unity 6000.3.23f1 EditMode 29/29 PASS. 로컬 Firebase Auth·Realtime Database 14/14 PASS. 37점인 손님의 UID 보존, 이름 변경, 다른 로그인 세션에서 같은 기록 복원, 이미 연결된 계정 충돌 시 기록 분리를 확인했다. 사용자가 Firebase 도메인과 OAuth 원본을 추가한 뒤 승인 도메인을 조회했다. 등록한 10강 원본에서 배포 후보 인증 화면을 열어 한국어·영어·일본어·중국어 공식 버튼 표시와 취소를 확인했다. 버튼을 누르면 Google의 이메일·휴대전화 입력 화면이 열렸다. 초기 검사가 이메일 입력의 HTML 타입을 잘못 가정해 시간 초과됐고 실제 페이지를 확인해 검사 조건을 수정한 후 전체 통과했다.

WebGL 빌드 PASS. Unity 6000.3.23f1, 오류 0·경고 7, 1시간 4분 29초, Brotli 핵심 파일과 로더 합계 13,039,881바이트. 같은 WebGL을 로컬 Auth·DB 에뮬레이터에 연결했다. 게스트로 입장해 랭킹에서 Google을 연결하자 기존 37점 행의 이름이 ‘민지 Kim’으로 바뀌었다. 새 손님의 11점 기록과 충돌하는 연결을 시도한 뒤에도 두 행이 보존됐고, 독립 Chrome에서 Google 로그인으로 원래 37점을 불러왔다. 화면 버튼부터 Firebase까지 실행했으며 Google 자격은 로컬 검수용 응답을 사용했다.

10강 빌드 ID `cursordash-lecture10-google`, Worker 버전 `009f0a5e-4ef1-45d0-9306-e2ced7110613`. 배포 직후 인증 HTML이 한 차례 HTTP 404를 반환했다. 같은 별칭에서 다시 조회해 리디렉션·쿼리 전달과 최종 200, 공개 파일 일곱 개의 SHA-256 및 Brotli·WASM MIME을 확인했다. 업로드 전후 9강의 배포 `832665f3-2c1b-4252-8007-b79d0ff6b28d`와 운영 버전 `ee508255-07d0-40bb-a856-addc345e4378`의 트래픽 100%를 대조했다. [10강 WebGL](https://lecture10-guest-cursordash.edan2251.workers.dev/)

공개 WebGL PASS. 격리 Chrome에서 실제 Firebase 게스트 로그인, 공용 랭킹, 로그인·연결 양쪽의 공식 Google 버튼을 확인했다. 랭킹에서 버튼을 누르자 Google 로그인 페이지가 열렸으며, 계정 정보를 입력하기 전에 닫아도 같은 손님으로 돌아왔다. 공개 DB에는 검수 점수를 등록하지 않았다. 전용 Cloudflare CLI 세션은 로그아웃했다. 실제 개인 Google 계정 동의 완료와 휴대폰 실기기 동작은 NOT_RUN. 다음 사용자 검수는 원래 기록을 낸 브라우저에서 게스트를 Google에 연결하고, 다른 브라우저에서 같은 Google 계정으로 로그인해 랭킹의 **내 기록**을 비교하는 것이다. [배포판의 Google 연결 화면](evidence/lecture10-google-link.png)

## 2026-11-24 — 10강 공용 상위 10명과 내 행 강조

기존 랭킹은 로그인한 손님의 `scores/{uid}`만 조회했다. 서로 다른 브라우저에서 기록을 남겨도 상대방의 기록이 패널에 표시되지 않았던 원인이다. D-088은 같은 데이터를 서버 점수순으로 최대 10개 조회한다. 패널을 열면 미전송 개인 최고점부터 동기화하고 순위표를 갱신한다. [규칙과 사용 방법](FIREBASE_GUEST_WEBGL.md)

사용자가 `score` 인덱스를 게시한 뒤 실제 Firebase의 제한 조회가 HTTP 400에서 200으로 바뀌었고 기존 기록 3개가 반환됐다. 로컬 Auth·DB 에뮬레이터 13/13 PASS. 임시 손님 12명의 점수에서 두 계정이 같은 상위 10개를 받고 10위 밖 개인 기록도 보존됨을 확인했다. 격리 Unity 6000.3.23f1의 게스트·하단 패널 EditMode 검사 23/23 PASS. 동점 순위와 전체 UID 기준 강조, 10개 화면 행의 참조·배치를 포함한다.

10강 별칭 업로드를 사용자가 승인했다. 게시 전 10강은 `cursordash-lecture10-guest`, 9강은 `cursordash-20261110-cloudflare-62c7d31-wasm-size`를 제공했다. 기본 씬과 경량 배포 복사본 사이에 있던 글꼴·배경음 참조 차이를 기존 경량화 절차와 대조했다. 이번 런타임 입력·메타 28개는 그 기존 치환을 반영한 양쪽 격리 프로젝트와 일치하고, 편집기 전용 검사·메타 2개는 실제 검사한 프로젝트와 일치한다.

11월 25일 WebGL 빌드 PASS. Unity 6000.3.23f1, 오류 0·경고 7, 1시간 13분 28초, Brotli 핵심 파일과 로더 합계 12,996,901바이트. 실제 WebGL과 로컬 Firebase에서 두 독립 브라우저가 서로 다른 UID로 로그인해 동일한 10개 행을 표시했다. 12명의 임시 기록에서 1위(91점)와 2위(63점)의 로그인 주체만 바꾸자 청록색 행이 각각 1위와 2위로 이동했다. 10개 행 전부 양쪽 캡처에서 글자 위치와 강조를 픽셀로 대조했다. 검수 점수는 로컬 에뮬레이터에만 기록했다.

10강 전용 Worker 버전 `b0aca474-c423-46d4-8786-9daec83e2fc9`, 빌드 ID `cursordash-lecture10-ranking`. 고정 별칭에서 HTML·로더·Firebase 설정·압축 파일 3개의 SHA-256 및 Brotli·WASM MIME을 확인했다. 업로드 전후 9강 운영 배포 `832665f3-2c1b-4252-8007-b79d0ff6b28d`, 운영 버전 `ee508255-07d0-40bb-a856-addc345e4378`의 트래픽 100%가 일치했다. [10강 공용 순위표](https://lecture10-guest-cursordash.edan2251.workers.dev/)

공개 WebGL·실제 Firebase PASS. 별도 저장 공간의 Chrome 두 개에서 실제 게스트 로그인과 랭킹 버튼을 눌렀다. 두 UID가 서로 달랐고 양쪽 화면에 기존 손님 3명의 기록이 같은 순서로 표시됐다. 캡처에서 세 행과 빈 일곱 행을 대조했다. 검수 중 실제 DB의 점수 쓰기는 차단했고 기록을 수정하지 않았다. 과제 전용 Cloudflare CLI 로그아웃을 확인했다. 실제 휴대폰·Android·서로 다른 브라우저 엔진 간 비교는 NOT_RUN. 다음 사용자 확인은 원래 점수를 남긴 브라우저에서 랭킹을 다시 열고 자기 행을 확인하는 것이다. [공개판 화면](evidence/lecture10-webgl-top10.png)

## 2026-11-24 — 10강 WebGL 게스트와 서버 최고점

Login 씬, 메인 손님 번호, 기존 랭킹 패널의 서버 최고점 행·로그아웃을 연결했다. 정상 라운드 정산 시 기존 최고점 저장과 같은 지점에서 손님의 최고점을 전송한다. 같은 주소로 재로그인 시 익명 UID를 복구하며, 손님을 묵시적으로 새로 발급하지 않는다. [콘솔 설정 · UI 편집 · 과제 확인 절차](FIREBASE_GUEST_WEBGL.md)

공식 로컬 Firebase Auth·Realtime Database 에뮬레이터 12/12 PASS. 원래 UID 복원, 0→7→14 정수 기록, 감소·타인·비로그인·잘못된 자료형·삭제 거부를 확인했다. 격리된 Unity 6000.3.23f1에서 최종 로그인 씬 및 양쪽 하단 패널 검사 20/20 PASS. 첫 WebGL 빌드와 로컬 Firebase를 연결해 일반 판에서 실제 1점 획득 → 정산 → 같은 손님 재로그인·새로고침 → 랭킹에서 1점 재조회까지 확인했다.

사용자가 `cursordash` 익명 인증과 싱가포르 RTDB 규칙 게시를 완료했다. 지정한 DB에 대한 읽기 응답은 게시 전 401에서 게시 후 200이 됐다. 로컬 WebGL에서 정산 순간 DB 연결을 끊고 새로고침·재로그인해도 그 판의 실제 1점이 복구됐다.

최종 WebGL 빌드 PASS(오류 0, 경고 7, 39분 41초). Brotli 압축 핵심 파일과 로더 합계 12,959,786바이트. 10강 전용 Worker 버전 `fbd0fcef-5735-4ae6-afa7-55b99b71f414`의 고정 별칭에서 HTML·로더·Firebase 설정과 압축 파일 3개의 SHA-256, 실제 WASM MIME·Brotli 헤더를 확인했다. Cloudflare의 `/index.html`은 `/`로 307 이동한다. 업로드 전후 9강 운영 배포 `832665f3-2c1b-4252-8007-b79d0ff6b28d` 및 버전 `ee508255-07d0-40bb-a856-addc345e4378` 트래픽 100%가 일치한다. [10강 WebGL](https://lecture10-guest-cursordash.edan2251.workers.dev/)

공개 주소 + 실제 Firebase PASS. 전용 Chrome 프로필에서 손님 `hObCTD`로 일반 게임을 조작해 1점을 얻었고, 다음 판 0점 후에도 DB와 랭킹에 최고점 1이 표시됐다. 로그아웃·새로고침 후 전체 UID 동일, 최종 검사 중 익명 신규 발급 1회·토큰 복원 4회·기록 쓰기 1회. 실제 점수를 주입하지 않았고 새 검사 프로필에서만 튜토리얼 완료 표식을 사용했다. 첫 공개 화면 검사는 로그아웃 직후 대기가 부족해 후속 입력이 다른 화면에 전달됐다. 임의 좌표 재클릭을 없애고 실제 프레임·씬 전환을 기다린 뒤 최종 6개 항목 모두 PASS. 과제 전용 Cloudflare 인증은 종료했다. Android·실제 휴대폰 및 Firebase 관리자 콘솔 캡처 NOT_RUN. 다음은 사용자가 데이터 탭에서 `name`·`score`를 함께 캡처해 URL과 제출하는 것이다. [캡처할 기록과 제출 안내](FIREBASE_GUEST_WEBGL.md#10강-제출-자료)

## 2026-11-24 — 10강 과제와 Android 서비스 검토

강의 5.1(31쪽)은 Cloudflare의 `workers.dev` 주소와 Firebase 콘솔 캡처 한 장을 요구한다. 게스트로 다시 로그인했을 때 같은 손님 번호가 표시되고 `scores/{uid}`에서 최고점이 확인되어야 한다. CursorDash에는 `StageManager.Death()`에서 기록 대상 판의 정수 점수를 확정하는 지점이 있다. 기존 로컬 기록을 살리고 여기에 서버 동기화를 연결하는 방안을 제안했다.

정적 조회 PASS. 프로젝트 버전 6000.3.23f1의 로컬 설치에는 Android 빌드 모듈이 없고, 저장된 Android 설정은 대상 API 29 및 ARMv7이다. Unity 실행, Firebase 연결, Android 빌드와 실기 검수는 NOT_RUN. 권장 순서는 과제용 WebGL에 게스트 로그인과 최고점 저장을 먼저 적용하고 같은 프로젝트에 Android 실기용 APK를 추가하는 것이다. 다음 구현을 선택하면 게스트 재로그인 후 동일한 UID가 복원되는지부터 확인한다.

## 2026-11-10 — GitHub Pages 경량 빌드 게시와 로딩 비교

**GITHUB_PAGES_DEPLOY_PASS / PUBLIC_FILES_MATCH / SAME_BUILD_CHROME_COMPARISON_PASS.** [GitHub Pages 비교판](https://edan2251.github.io/renewal_CursorDash/wasm-size/)에 Cloudflare 운영판과 동일한 최종 빌드의 게임 파일 24개를 게시했다. `gh-pages` `683a99b`, [Pages 배포 42823268311](https://github.com/edan2251/renewal_CursorDash/actions/runs/42823268311) 성공. 공개 파일 24개 전부 산출물과 바이트 일치. 기존 루트와 `/web/`의 빌드 ID, 과제용 [Cloudflare 운영판](https://cursordash.edan2251.workers.dev/)의 빌드 ID 유지 확인. Cloudflare 운영 자동 빌드는 이미 비활성화 상태였다.

같은 PC의 Chrome에서 매회 새 컨텍스트를 열고 브라우저 캐시를 끈 상태로 페이지 이동부터 Unity `ready`까지 측정했다. GitHub Pages 3.18초·1.99초, Cloudflare 11.89초·7.04초. 두 사이트 모두 네 번의 실행에서 각각 해당 핵심 파일이 HTTP 200으로 전달됐으며 브라우저 오류가 없었다. Cloudflare 요청은 모두 LAX였고, 별도 IPv4 trace에서도 LAX를 확인했다. 이 PC에서 IPv6 trace는 연결 불가였다. 새 비교의 실기 휴대폰 시간은 미측정이다. 측정 원본은 `Builds/LocalDevPreview/cloudflare-wasm-size-20261110/pages-benchmark.json`에 있다.

## 2026-11-10 — WASM 최적화판 운영 배포와 과제 6.1

**PRODUCTION_DEPLOY_PASS / PUBLIC_CHROME_TOUCH_EMULATION_PASS / MOBILE_COMPLETION_USER_CONFIRMED.** 사용자 요청으로 기존 Cloudflare Worker `cursordash`에 검증한 빌드를 다시 빌드하지 않고 업로드했다. [운영 주소](https://cursordash.edan2251.workers.dev/)의 버전 `ee508255-07d0-40bb-a856-addc345e4378`에 100%를 연결했다. 배포 ID `832665f3-2c1b-4252-8007-b79d0ff6b28d`, 직전 운영 버전 `b6244022-170f-40f1-a9b2-90fbdffebefc`. `wrangler versions upload`와 `versions deploy`로 직접 반영했다. `gh-pages`의 Git 연동 빌드 입력은 기존 `9ca5555`다.

운영 HTML과 버전 파일 SHA256 일치. 공개 주소를 새 Chrome 터치 에뮬레이션 세션에서 열어 로더·프레임워크·WASM·데이터 HTTP 200, 압축 3개 Brotli와 MIME, 게임 준비 완료와 튜토리얼 진입을 확인했다. 브라우저 오류 0건. 이 검사는 휴대폰 완주나 휴대폰 로딩 시간 측정을 포함하지 않는다.

6.1 보고서는 `Builds/LocalDevPreview/cloudflare-wasm-size-20261110/report-6-1/CursorDash_과제_6.1_보고서.pdf`에 있다. 기존 `Cursor-Dash-master/docs/play` 17개 파일 68,614,728 B와 최종 `web` 25개 파일 16,923,940 B를 비교했다. 시작 핵심 4개는 12,696,161 B다. Unity Build Report의 초기 배포판과 에셋 정리판 로그 캡처를 첨부했다. 2026-11-10 사용자가 운영판에서 실제 휴대폰으로 한 판을 완주했다고 확인했으며, 이 결과를 6.1 보고서에 반영했다.

## 2026-11-10 — WASM 용량 우선 WebGL 비교 빌드

**ISOLATED_BUILD_PASS / LOCAL_CHROME_AND_TOUCH_EMULATION_PASS / PREVIEW_PUBLISHED / MOBILE_TIMING_PENDING.** 13.31 MB 경량판의 격리 빌드에서 Unity Web Code Optimization만 `BuildTimes`에서 `DiskSizeLTO`로 바꿨다. Unity 6000.3.23f1, 1,754.36초, 오류·경고 0. Brotli와 브라우저 압축 해제 대체 경로를 유지했다. 실제 빌드 입력에서 스레드, WebAssembly 2023, BigInt, 엔진 코드 제거, 예외 설정이 이전과 동일하다. 효과음 4개의 해시도 같다. 압축 WASM은 8,011,242→7,398,699 B, 시작 핵심 4개는 13,306,285→12,696,161 B다.

로컬 Chrome에서 시작 화면과 설정 4개 언어를 확인했다. Android 화면·터치 에뮬레이션에서 탭으로 튜토리얼에 진입하고 드래그로 흰 커서와 궤적이 움직이는 것을 확인했다. 두 실행에서 브라우저 오류는 없었다. 실제 휴대폰·Safari·전체 전투 및 프레임 성능은 미검증이다. 로그와 캡처는 `Builds/LocalDevPreview/cloudflare-wasm-size-20261110`에 있다. 격리 빌드 입력 5개를 복원했다. 원본 Unity 프로젝트와 Git 브랜치는 변경하지 않았다.

새 로그인 승인 후 재빌드 없이 [WASM 최적화 미리보기](https://wasm-size-phone-test-cursordash.edan2251.workers.dev/)에 업로드했다. 배포 `6e9ffda1`, HTML·버전·프레임워크 전체 해시 일치. WASM HTTP 200, `application/wasm`, `Content-Encoding: br` 확인. 원격 WASM·데이터 전송은 검사 시간 안에 완료되지 않았고 수신 구간은 각각 로컬 파일과 일치했다. 데이터 HEAD는 시간 초과였다. 운영 `b6244022` 100% 확인, 배포용 로그인 종료. 다음은 같은 폰과 회선에서 이전 13.31 MB 미리보기와 시작 시간 및 조작감을 비교하는 것이다.

## 2026-11-10 — 구형 크레딧·글꼴 제외 WebGL 비교 빌드

**ISOLATED_BUILD_PASS / LOCAL_CHROME_FOUR_LANGUAGES_PASS / PREVIEW_PUBLISHED / MOBILE_TIMING_PENDING.** 구형 `01.StageSelectScene`의 비활성 크레딧 이미지 참조 2곳을 비우고, 두 빌드 씬의 Paperlogy 글꼴·재질 참조 23쌍을 기존 이사만루 View 글꼴·재질로 바꿨다. 격리 빌드에서만 적용했다. Unity 의존성 검사와 Build Report에서 이미지 2개·Paperlogy 4096 아틀라스 2개가 제외됐음을 확인했다. 새로 연결된 라벨의 기존 문자와 숫자 및 로컬 Chrome 시작 화면과 한국어·영어·일본어·중국어 설정 화면 확인. 원본 파일에는 구형 씬·복구본 참조가 있어 보존했다.

Unity 6000.3.23f1, 오류 0·경고 1, Brotli + Decompression Fallback. 배경음 제외판 대비 `.data` 13,039,032→5,098,145 B, 초기 핵심 4개 21,247,172→13,306,285 B. 효과음 4개 및 해제한 WASM·프레임워크 동일. 기록 `Builds/LocalDevPreview/cloudflare-lean-20261110`. 격리 빌드 입력 5개 복원 확인. 새 로그인 승인 후 기존 산출물을 [경량 Cloudflare 미리보기](https://lean-phone-test-cursordash.edan2251.workers.dev/)에 업로드했다. 배포 `4bff3bf6`, HTML·버전 HTTP 200 및 해시 일치, 핵심 응답 Brotli와 WASM MIME 확인. 프레임워크 전체와 데이터·WASM의 받은 부분은 검증 파일과 일치했다. 원격 검사에서 큰 파일 2개 전송은 각각 24초 이내에 끝나지 않았다. 운영 `b6244022` 100% 유지 확인. 다음은 같은 폰·회선에서 배경음 제외판과 첫 로딩을 비교하는 것이다.

## 2026-11-10 — 미사용 배경음 제외 WebGL 비교 빌드

**ISOLATED_BUILD_PASS / SFX_AND_WASM_IDENTICAL / PREVIEW_PUBLISHED / MOBILE_TIMING_PENDING.** `SoundManager.PlayBGM()`은 배경음 재생 대신 정지를 호출한다. 격리 Web 빌드 입력에서만 두 등록 씬의 `m_Resource`와 두 맵의 `audioClip` 참조 4곳을 비워, 이전 빌드에 들어 있던 배경음 3곡을 제외했다. Unity 6000.3.23f1 WebGL, Brotli + Decompression Fallback, 212.65초, 오류 0·경고 1. `.data` 24,970,939→13,039,032 B, 시작 핵심 4개 33,179,079→21,247,172 B. AAC 컨테이너에서 효과음 4개 해시 동일과 배경음 제외를 확인했다. 해제한 WASM·프레임워크도 동일하다.

작업 증거와 빌드 산출물은 `Builds/LocalDevPreview/cloudflare-no-bgm-20261110`에 있다. 격리 빌드 입력 파일 5개를 해시 확인 후 복원했다. 원본 Unity 소스·음원·배포 브랜치 변경 없음. [배경음 제외 미리보기](https://no-bgm-phone-test-cursordash.edan2251.workers.dev/) `af67a63a`, HTML·버전·핵심 응답 HTTP 200과 Brotli/WASM 헤더 확인. 프레임워크 전체 및 데이터·WASM의 받은 부분은 원본과 일치했으나, 큰 파일 2개는 원격 검사 16초 내 전송이 끝나지 않았다. 기존 운영 `b6244022` 100% 확인. 로컬 및 실제 폰 플레이는 미실행. 다음은 이전 Brotli 미리보기와 같은 폰·회선에서 모바일 로딩 비교다.

## 2026-11-10 — Web 빌드 오디오·텍스처 용량 조사

**AUDIO_PAYLOAD_INSPECTED / OPTIMIZED_BUILD_NOT_RUN.** 사용자 폰에서 모바일 데이터가 Wi-Fi보다 조금 빠르다고 확인했다. 기존 `.data.unityweb`의 실제 AAC 컨테이너를 읽어 배경음 3곡 약 9분 56초가 12,034,859 B, 효과음 4개가 42,453 B임을 확인했다. `Flame` 씬은 빌드 목록에 없지만 `Resources/Maps/Flame.asset` 참조가 3,340,395 B의 배경음을 포함시킨다. 해당 AAC를 별도로 재압축하면 3,319,347 B이며 이는 정리 시 절감량의 추정 근거다. 현재 Web 배경음은 AAC, 품질 70, 스테레오다. 이전 100→70 비교에서 `.data`는 27,348,067 B→24,970,939 B였다.

Build Report에서 Paperlogy 4096 아틀라스 2개가 압축 전 각 16.8 MB이며, 레거시 `01.StageSelectScene`의 크레딧 이미지 2장은 합계 약 5.8 MB로 기록됐다. 첫 실험 후보는 별도 Web 빌드 사본에서 미사용 Flame 배경음 참조 확인 및 배경음 품질 50·모노 비교, 다음 후보는 레거시 씬 의존성과 글꼴 아틀라스 정리다. 절감 실측·청감·문자 검수는 새 빌드 이후에 가능하다. 코드·에셋·배포 변경과 과제 보고서는 미실행이다.

## 2026-11-10 — Cloudflare 첫 로딩 병목 재검사

**SAME_BUILD_TRANSFER_BOTTLENECK_REPRODUCED.** 사용자 폰 Wi-Fi/Chrome 시크릿에서 비교 미리보기의 로딩 막대가 차는 중 2분 이상 대기했다. 같은 폰과 Wi-Fi의 미리보기 trace는 `colo=LAX`, `http=http/2`로 사용자 확인했다. [GitHub Pages 동일 빌드](https://edan2251.github.io/renewal_CursorDash/web/)의 buildId, WASM 및 게임 데이터 SHA256이 Cloudflare 배포본과 일치한다. 직접 HTTP/2 검사의 동일 WASM 8,011,242 B는 GitHub에서 0.969초에 완료했고 Cloudflare 운영과 미리보기는 각각 12초 시점 376,809 B(MISS)와 294,908 B(HIT)였다. HTTP/1.1에서도 GitHub는 동일 데이터 24,970,939 B를 1.75~1.90초에 완료했고 Cloudflare 운영·미리보기는 11초 내 완료하지 못했다. Cloudflare 두 배포 요청은 LAX, Cloudflare 자체 속도 측정은 ICN에서 8,000,000 B를 0.14~0.26초에 전송했다. LAX 선택의 내부 원인은 미확인이다.

현재 첫 다운로드는 데이터·WASM만 약 33 MB다. 빌드 데이터의 오디오 컨테이너 두 개는 약 12.08 MB이며 별도 Brotli 재압축 검사에서도 약 12 MB다. 신규 빌드·배포 없이 원인 조사만 했다. 다음은 다른 네트워크에서 같은 미리보기의 `colo`와 첫 로딩을 대조하고, 필요시 기존 배포와 분리된 시작 파일 경량화를 실험하는 것이다. 과제 보고서는 보류한다.

## 2026-11-10 — Cloudflare Brotli 비교 미리보기

**PREVIEW_HEADERS_PASS / PRODUCTION_UNCHANGED / MOBILE_TIMING_PENDING.** [비교 미리보기](https://brotli-phone-test-cursordash.edan2251.workers.dev/) 배포 `2e2d5f39`. `gh-pages` `9ca5555`의 게임 파일 24개를 SHA256으로 대조해 그대로 사용했다. 게임 빌드 설정은 Brotli + Decompression Fallback이다. 작업용 사본 `Builds/LocalDevPreview/cloudflare-native-brotli-20261110`에서만 세 압축 파일의 응답을 수정했다. 브라우저가 `br`을 지원하면 원래 Brotli 바이트에 `Content-Encoding: br`과 각 MIME을 제공하고, 지원하지 않으면 Unity fallback에 원본을 넘긴다. 이 빌드의 로더는 WASM을 다 받은 뒤 실행한다.

미리보기 HTML·버전·세 응답 헤더 HTTP 200, 프레임워크 원본 SHA256·한 번 해제·fallback 확인. WASM과 데이터는 각각 55초 내에 전체 전송이 완료되지 않았으며 받은 앞부분은 원본과 일치했다. 기존 Cloudflare 활성 버전 `b6244022` 100%와 기존 응답 유지 확인. Git 커밋·푸시 및 Unity 빌드는 미실행. 다음 한 작업은 같은 폰에서 미리보기와 GitHub Pages의 첫 화면 시간 및 Cloudflare 한 판을 확인하고 6.1 보고서에 반영하는 것이다.

## 최신 — D-085 과제용 Cloudflare 배포 완료 (2026-11-10)

**CLOUDFLARE_DEPLOY_PASS / PUBLIC_VERSION_CHROME_PASS / USER_PLAY_PENDING.** 대시보드에서 이전 실패 실행이 `main`을 읽었음을 확인했다. 사용자가 GitHub 본인 확인을 마친 뒤 Git 연결과 빌드 토큰이 유효해졌다. 별도 사용자 승인으로 파일이 동일한 빈 커밋 `9ca5555` 한 개를 `gh-pages`에 정상 푸시해 `gh-pages`의 새 Cloudflare 빌드를 시작했다. Worker 버전 `b6244022` 활성 100%, Chrome 공개 `version.json`에서 `cursordash-20261110-cloudflare-62c7d31-audio70` 확인. 자동 HTTP 전체 파일 대조는 Cloudflare 1010으로 BLOCKED, 실제 게임 실행과 폰 완주는 NOT_RUN. 같은 계정의 `starlit-camp`는 전체 목록에서 Pages 프로젝트로 확인했다. [공개 게임](https://cursordash.molphone0328.workers.dev/) · [배포 기록](CLOUDFLARE_ASSIGNMENT_20261110.md). 다음 한 작업은 사용자가 공개 주소를 폰에서 열고 한 판, 배경음, 로딩 시간을 확인하는 것이다.

### 과제용 최초 빌드 및 푸시

**WEBGL_BUILD_PASS / GH_PAGES_PUSH_PASS.** 사용자 승인으로 기존 `gh-pages`에 `web/`과 `wrangler.jsonc`만 추가해 `033d6c0`을 푸시했다. 기존 루트 25개 파일의 Git blob과 Unity 원본 입력 1,680개 해시 일치. Brotli + Decompression Fallback, 최종 `web/` 약 37.41 MB, 최대 `.data` 23.81 MiB로 한도 통과. 첫 압축 `.data` 26.08 MiB는 보존했고 과제용 사본의 Web 배경음 3개 품질 70%로 재빌드했다. 최종 오류 0건, 셰이더 경고 1건. [용량 비교·설정·검증](CLOUDFLARE_ASSIGNMENT_20261110.md).

기존 공개 파일 25개 HTTP 200 및 SHA256 일치. 이번 GitHub Pages 작업 `42780739390`은 build 성공 및 deploy 진행 중에 마지막 확인했다. `main`에는 인계 문서만 로컬 변경으로 남겼다.

## 최신 — D-084 현본 WebGL 릴리스 완료 (2026-11-05)

**RELEASE_COMPLETE / WEBGL_BUILD_PASS / PUBLIC_ARTIFACTS_PASS / USER_PLAY_PENDING.** D081/082 하단 고정 버튼과 D083 배율 난이도 현본을 선별소스 main `62c7d31`(32파일) / gh-pages `cd36b3f`로 정상 푸시했다. buildId `cursordash-20261105-difficulty-f70fb565edb7`, Unity6000.3.23f1/234.413초/오류0·기존경고8, Pages41861139546 success/built·동일SHA. 공개25파일 HTTP200·Git SHA256·WASM MIME 일치. [릴리스·보존·미검증](RELEASE_DIFFICULTY_20261105.md).

요청대로 이번 Play/Test Runner/브라우저 게임 조작은 **NOT_RUN**, 사용자 직접 WebGL 검수 대기다. 사본1,755파일 보존/삭제0·예상 밖 변경0, 빌드입력1,680파일 전후동일/필수1,676개 커밋대조(기존 제외 심볼4개), 보호 저장12값·persistent3파일 동일. Cyberpunk clean/PlayOFF/compileOFF/buildOFF·기존dirty8보존, MCP per-call CursorDash/Project_Brawl·서버 불변. 소스62c7d31과 사후 완료 문서 커밋은 구분하고 문서만으로 재빌드하지 않는다. **다음 한 작업:** 사용자가 기존 공개 URL에서 패널/×1~×4 전투·피버/피격복귀·Pause/Retry/Home 확인. 추가 기능·재게시 자동 진행 없음.

## 최신 — D-083 현재 배율별 일반 전투 조합·난이도 (2026-11-05)

**LOCAL_IMPLEMENTED / REFERENCE_COMPILE_PASS / MANAGED_LOGIC_PASS / USER_PLAY_PENDING.** 사용자 구현 승인과 연속 수비·원형 처치 추가 요구에 따라 기존 PatternReader/NodeCreator 풀에 ×1~×4 생성 프로필을 연결했다. 12조합/압박2→느린1, 생성 간격1/.9/.8/.7·전체상한4/4/5/6·육각2/2/2/3, 배율별 방향 분산. 피격은 기존 배율1을 따라 새 공급도1로 복귀, ×4 무한 가산 없음. 기존 공격 박자·레이저/반사·커서·보상·피버8초/공급·튜토리얼·승인 연출은 바꾸지 않았다. 일반 전투 시계로 대기하고 피버/피격 때 미생성 이벤트를 폐기·복귀 .8초 여유, 새 공급만 최소 배치 간격 검사. [조합·설정·정확한 검수/복구](MULTIPLIER_DIFFICULTY_20261105.md).

참조 컴파일 Runtime137/Editor20/Tests26 오류0(Runtime 경고172, 새 파일 경고0), 실제 선택기/시계+기존 FeverState의 관리형 반복 검사 PASS, 실제 윤곽을 쓴 화면비5종 빈 화면 배치 산술 PASS. 이는 Unity 물리/화면·재미 검증이 아니다. Unity 실행/MCP/자산 import/Editor Test Runner·Play·모바일/WebGL성능·빌드 NOT_RUN. 시작 사본 `Backups/difficulty-multiplier-20261104` 1,786파일·기존 D081/082/폰트/미추적 보존·삭제0. Git main d7cabbe/index 불변, 커밋/push/배포 없음. **다음 한 작업:** 사용자 Cyberpunk 정상 플레이로 ×1→피버→×2~4의 연속 동작/여유, 피격 복귀·Pause/Retry/Home 확인. D082 패널 검수 대기·새Flash/별도재구축 보류도 유지한다. 아래 조사 전용/미구현 문단은 이전 상태다.

## 조사 — 일반 노드 생성과 난이도 상승 검토 (2026-11-04)

사용자 요청은 현행 조사와 개선 제안이며 구현 승인이 아니다. Unity를 열지 않고 현재 Cyberpunk 씬·Map 에셋/GUID·PatternReader·NodeCreator·FeverState·Tuning을 대조했다. 일반 생성은 메인 13패턴 중 하나 → 서브 8패턴 중 하나 → 1.4초 대기를 반복하며, 점수/피버 완료/경과 시간에 따른 난이도 증분은 없다. 메인 평균 2.769개/대기 2.4초, 서브 1개/대기 3.4초: 기본 설정의 장기 평균은 일반 전투 시계 60초당 약 31.4개(풀·프레임·피버 정리 영향 제외한 산술값, 실측 아님). 씬 생성 중심은 (±1.5, ±2), 흔들림 .35world, 화면 12~88% 내부로 제한하며 진행에 따른 위치 변화가 없다. 원형/육각 풀은 각 10개, 논리 상한은 기본128로 난이도 조절용 제한이 아니다.

피버는 처치당 기본 .125 충전(감소·피격 없으면 8회), 8초 보상/일반 위협 정리·생성 및 일반 전투 시계 정지, 완료 후 배율 최대4다. CompletedFevers는 피격으로 초기화되지 않는 누적 완료 수이며 연속 성공 카운터가 아니다. 점수/배율/완료 수는 일반 패턴에 연결되지 않는다. 제안(미확정): 피버 완료를 주 단계로 일반 생성 대기만 1/.90/.82/.75/.70까지 점진 조절하고, 기존 공격 박자·레이저·피버 규칙은 유지한다. 위치는 근접 강제 생성보다 방향 분산·원형/육각 조합을 다양화한다. 원점수는 피버 대량 득점·배율에 영향을 받으므로 독립적인 난이도 가산으로 중복 적용하지 않는다. 고밀도화에 필요한 최소 배치 간격은 보류된 일반 노드 겹침 개선과 경계를 나눠 후속 승인 시 결정한다.

PASS: 저장 소스·씬/Prefab 연결·패턴 산술 조사. NOT_RUN: Unity/MCP·Play·GPU·모바일/실제 난이도 검수·컴파일/빌드. 게임 코드·에셋·설정 변경 없이 이 조사 기록만 추가했으며 기존 D081/082 및 폰트 미커밋 변경을 보존했다. Git 작업·게시 없음. 다음은 사용자 난이도 방향 선택이며 자동 구현하지 않는다. D082 패널의 사용자 화면 검수 대기는 별도로 유지한다.

## 최신 — D-082 랭킹 버튼도 하단 고정 (2026-11-03)

**LOCAL_IMPLEMENTED / REFERENCE_COMPILE_PASS / STATIC_LAYOUT_PASS.** 랭킹에도 D-081 설정과 같은 동작을 적용했다. 본문은 상단까지 채우고 열린 패널의 버튼은 하단 원래 위치에서 본문 앞으로 표시된다. 랭킹 안내 영역은 고정 버튼 위에 들어오도록 맞췄다. 화면 편집의 임시 표시가 끝나면 버튼의 그리기 순서를 복원한다.

main `d7cabbe`의 D-081 로컬본 위에 반영했다. 참조 컴파일 런타임 133개·Editor 20개·검사 25개 소스 오류 0. 프리팹 참조, 하단 좌우 앵커, 두 패널의 그리기 순서 전환·복원과 5개 화면 배치 산술 PASS. 증거는 `Cursor-Dash-master/Logs/fixed-ranking-button-20261103`에 있다. Unity Editor 검사 실행·Play·실제 클릭/터치·빌드/게시 NOT_RUN. 다음 작업은 Cyberpunk 메인에서 좌측 랭킹과 우측 설정을 각각 열고 같은 자리에서 닫아 보는 사용자 검수다.

## D-081 설정 버튼 하단 고정 (2026-11-03)

**LOCAL_IMPLEMENTED / REFERENCE_COMPILE_PASS / STATIC_LAYOUT_PASS.** 설정 본문을 단차 없이 safe area 상단까지 채우고, 같은 설정 버튼을 하단 오른쪽에 고정했다. 열림·닫힘 중 버튼이 본문 위에 그려지고 클릭으로 닫을 수 있다. 랭킹의 기존 상승 제목·본문 가림 방식을 유지했다. 튜토리얼과 언어 버튼을 48 기준 단위 위로 배치해 하단 72단위 버튼 영역과 분리했다.

main `d7cabbe`에서 시작. 기존 폰트 변경 2개와 미추적 항목을 보존했다. SettingsView 표시·레이아웃 코드와 프리팹, 화면 미리보기 복원, 기존 BottomPanel 검사만 수정했다. 참조 컴파일 런타임 133개·Editor 20개·검사 25개 소스 오류 0, 프리팹 부모 참조·정렬 순서·5개 화면 배치 산술·`git diff --check` PASS. Unity Editor·Play·실제 클릭/터치·빌드/게시 NOT_RUN. 다음 작업은 Cyberpunk 메인에서 우측 하단 설정 클릭 → 본문 상단 도달과 하단 고정 확인 → 같은 버튼으로 닫기 → 랭킹 열고 닫기 확인이다.

## 최신 — D-080 하단 패널 현본 릴리스 완료 (2026-11-03)

**RELEASE_COMPLETE / EDITOR29_PASS / WEBGL_BUILD_PASS / LOCAL_WEB_PASS / PUBLIC_WEB_PASS.** D077~079 현본 선별소스 main `8c3e267`(93파일), gh-pages `9128925` 정상push·Pages41473536940 success/built·동일SHA. buildId `cursordash-20261103-panels-a2436cc6417d`, Unity6000.3.23f1/270.805초/오류0·경고10(기존8+빌드중MCP연결2). [릴리스·문맥·검사·한계](RELEASE_BOTTOM_PANELS_20261103.md). 로컬23/공개25 HTTP200·SHA256·WASM MIME, 실제IAB1280×720 새메뉴·4언어·시작/커서잔상/Pause/Home·warn/error0·새loader PASS, 로컬 slider100→70→reset100·드래그열닫기/계속 포함. Native Play0/다른프로젝트·서버불변/사용자미저장자산저장폐기없음. 시작1741사본·기존사용자변경보존/보호6문자열3float동일·Cyberpunkclean/PlayOFF/timeScale1. 폰트파생cache2직전복원뒤1668빌드입력동일/필수1664커밋대조·기존제외심볼4분리. 소스8c3e267와 이사후Docs기록은 구분·문서만재빌드없음. 모바일·터치/성능·전투/튜토리얼/피버완주·앱재실행저장·독립QA NOT_RUN. 다음한작업은사용자공개검수이며추가개발/게시자동진행없음. 육각제외/일반겹침·새Flash·별도재구축보류유지.

## 최신 — D-079 패널 덮기·상단 도달·본문 간격 보완

**LOCAL_IMPLEMENTED / NATIVE_COMPILE_PASS / EDITOR29_PASS / USER_PLAY_REVIEW_PENDING.** 반대 헤더/divider fade 제거·본문 뒤의 제자리 버튼을 불투명 sheet가 덮음, 열린높이95→100%(safe area), 설정 block은 직전 패널내Y보다16아래/행간유지. Footer는1:1/JP·CN·크기 유지·높이증가 보정/fit bounds 확장. [값·파일·실패정정·검수](BOTTOM_PANELS_20261102.md) 최신D079절.

사본1741 D:/CursorDash_Backups/bottom-panels-cover-20261102/Before/main d2801e8/index빈·미커밋 사용자작업/Scene/meta/폰트보존. 최종Editor29/29·Console0, 편집GPU10·초반/열림/가로 확인. 검사2개의 첫TMP 선택오류는 본문/실surface 명시로 수정 후 같은 저장 단언PASS. 실제Sceneclean/PlayOFF/compileOFF/timeScale1/previewOFF. 모든MCP per-call CursorDash·재연결뒤경로재확인/다른프로젝트·서버불변. Play/손드래그·모바일/WebGL성능·저장재실행NOT_RUN·빌드/Git게시없음. 다음은사용자 천천히드래그/역드래그·끝까지열기·본문여백/하단/Pause·Home검수다.

## 최신 — D-078 하단 패널 모양·정렬 보완 (2026-11-02)

**LOCAL_IMPLEMENTED / NATIVE_COMPILE_PASS / EDITOR27_PASS / EDITOR_GPU_CAPTURED / USER_PLAY_REVIEW_PENDING.** 닫힌 화살표 제거/열린 선택 제목만 표시, 전체사각형 배경을 본문 surface로 분리해 선택한 절반만 솟는 상단, 표시 JP/CN(내부키불변), footer230×60 좌우1:1·글자18/globe18/flag24×18·간격6, 설정7행·heading/reset 위18 이동. 기존controller/드래그/설정저장·게임룰·D077번역/라이선스 유지. [정확한 변경 전후·편집/검수](BOTTOM_PANELS_20261102.md).

새 사본1741파일 `D:/CursorDash_Backups/bottom-panels-polish-20261102/Before`/main d2801e8·빈index·기존미커밋/사용자Scene·font·미추적보존. 비Play27/27·Console0, 편집GPU8(세로/가로·양쪽half/open/JP/CN), Cyberpunkclean/PlayOFF/compileOFF/timeScale1/previewOFF/missing0. Play·실클릭/드래그·모바일/WebGL·성능 NOT_RUN/빌드·Git게시없음. MCP per-call CursorDash 명시·Project_Brawl/서버불변. **다음 한 작업:** 사용자 닫힌 상태→각 패널드래그단차→Footer/JP·CN→상단여백→Pause/Home 확인. 추가개발 자동진행없음.

## 최신 — D-077 하단 랭킹·설정 개편 / 사용자 Play 검수 대기 (2026-11-02)

**LOCAL_IMPLEMENTED / EDITOR26_PASS / EDITOR_GPU_CAPTURED / USER_PLAY_REVIEW_PENDING.** [구현·실패정정·파일·사용법·미검증](BOTTOM_PANELS_20261102.md). 기존 SettingsView/SettingsUI/Tuning에 랭킹|설정 두 헤더·선택한 제목만 이동·음향/효과별 초기화·튜토리얼/국기 언어 선택을 연결했다. 실제 최고점+온라인 준비중 랭킹 틀이며 SDK/로그인/실랭킹은 구현하지 않았다. 최신 회신대로 새 하단·랭킹·설정만 KO/EN/JA/간체4언어, JA/SC는 선택한 Sarasa UI/한국어·영어 이사만루체 유지. Google 공식 아이콘/flag-icons SVG 원본·Sprite·라이선스 보존.

사본 D:/CursorDash_Backups/bottom-panels-20261102/Before(1686파일), 사용자저장Scene·기존font2/STATUS·미추적보존/main d2801e8/빈index. 최종 컴파일 Console0/비Play26/26, 1080×1920/1920×1080 편집 GPU PNG9와 4언어 실제glyph·원문복원 확인. 초기 Canvas3FAIL/아이콘/임시표시 저장 혼입은 수정·사본복원/재검사 이력이며 숨기지 않는다. Reload 알림 사용자가 처리 후 대상재확인, Cyberpunkclean/PlayOFF/compileOFF/timeScale1/previewOFF/missing0/보호6문자열3float동일. MCP는 매번 CursorDash 명시/Project_Brawl·기본선택·서버 불변. 실제 Play·저장재실행·손/모바일·WebGL·성능 NOT_RUN. 이번 빌드/커밋/push/배포 없음. **다음 한 작업:** 사용자 클릭·드래그/섹션reset·4언어저장/튜토리얼·Pause/Home 검수. 추가 구현·게시로 자동 진행하지 않는다.

## 조회 기록 — 메인 하단 바·설정 UI 작업 전 MCP 연결 재확인 (2026-11-02)

사용자 요청은 UI 수정 가능 여부와 다른 Claude 프로젝트와 혼선 없는 MCP 연결 확인이다. 이번에는 Unity 읽기 전용 진단만 실행했다. 기존 `http://127.0.0.1:8080/mcp`(서버10.3.0)에 Cursor-Dash-master@6cde4df4002de875 / Project_Brawl@d67741550f30280e 두 인스턴스가 연결되어 있다. 현재 세션 기본대상은 Project_Brawl이므로 기본대상으로 프로젝트 조회하지 않고, 서버의 per-call routing 구현을 읽어 확인한 뒤 **모든 대상 조회에 unity_instance=Cursor-Dash-master@6cde4df4002de875를 명시**했다. 실제 project=D:/renewal_CursorDash/Cursor-Dash-master·Cyberpunk·Unity6000.3.23f1 확인 PASS. 이후 기본대상 Project_Brawl 불변도 서버 진단으로 확인했다. Project_Brawl Editor에는 명령을 보내지 않았다. 서버 설정·재시작·인스턴스 기본선택 변경 없음.

현재 Cyberpunk dirty=true, Play/compile/build=false다. 미저장 씬은 저장·폐기하지 않았다. 시작/종료 main d2801e8, 기존 추적변경 View SDF font2개·미추적7972개는 보존했고, 이번 파일변경은 이 STATUS 연결기록뿐이다. 씬/에셋/코드/UI 수정·Play·테스트·빌드·Git게시 NOT_RUN. **다음 한 작업:** 사용자 하단 메뉴 구성·설정창 배치 요구를 확인하고, 실제 씬 수정 전 미저장 변경의 사용자 보존 여부를 재확인한다. 이전 배포/Play 권한을 새 UI 작업에 재사용하지 않는다.

## 최신 — D-076 현재 로컬본 WebGL·기존 Pages 릴리스 완료 (2026-11-02)

**RELEASE_COMPLETE / EDITOR25_PASS / WEBGL_BUILD_PASS / LOCAL_WEB_PASS / PUBLIC_WEB_PASS.** 현본 선별소스 main `9bd15ba`(145파일), gh-pages `404818e` 정상push/Pages작업41357603103 success·built/동일SHA. buildId `cursordash-20261102-editor-069d35f8b4b9`, Unity6000.3.23f1/WebGL오류0·기존경고8/233.063초. 로컬23·공개25파일HTTP200/해시·WASM MIME, 실제IAB1280×720 메인/설정7개·로컬100→70→100·시작/커서드래그·잔상/Pause/Home·로컬계속, warn/error0/쿼리없는공개URL 새loader/framework확인. [릴리스·정확한미검증/증거](RELEASE_EDITOR_20261102.md), [편집사용법](EDITOR_AUTHORING_GUIDE.md).

1720파일사본 `D:/CursorDash_Backups/release-editor-20261102`·기존사용자작업보존/삭제0·예상외변경0, 빌드가비운파생cache2만직전사본복원뒤1606입력동일. source9bd15ba와이사후문서커밋은구분/문서만재빌드없음. 최종Cyberpunkclean/PlayOFF/timeScale1/보호6문자열3float동일·미저장imported저장폐기없음·이번NativePlay0·다른프로젝트/서버불변/임시서버정리. 실모바일/터치·전체전투/튜토리얼/피버완주·정지꼬리실반사·성능·앱재실행저장·독립QA NOT_RUN. 새Flash그림/별도재구축·일반겹침보류/육각재검토제외유지. **다음 한 작업:** 사용자공개PC/실모바일검수. 이번게시권한완료, 추가개발/빌드/Git/배포 새지시대기.

## 최신 — D-075 Hierarchy 가독성·미사용 씬 오브젝트 정리 (2026-11-02)

**LOCAL_IMPLEMENTED / NATIVE_COMPILE_PASS / EDITOR25_PASS / AUTHORIZED_NATIVE6_PASS / USER_REVIEW_PENDING.** Cyberpunk에 Manager / Camera & Input / Background / Gameplay / Pool & Spawn / UI 빈 루트 구분선6개를 추가하고 기존 부모·이름·좌표/렌더순서를 유지한 채 나열했다. 외부참조0·코드경로미사용의 옛 DeathUI/Pause UI/EnemyArrows/Hold Achivement/빈 GameObject/교체된 빈 Cyberpunk_Background 인스턴스38개 제거. 실제풀·생성위치·Stage의호환UI/최종파괴·PNG비교참조 유지, 원본Prefab/이미지/스크립트/다른씬 파일삭제0. [정확한 목록·검수·복구](HIERARCHY_CLEANUP_20261102.md).

사용자dirty직접저장후외부 `D:/CursorDash_Backups/hierarchy-cleanup-20261102`(1717manifest/SceneDelta1/baseD074Final)보존. 생존362개 부모/변환/active/컴포넌트·참조불변, 저장YAML 생존문서는SceneRoots순서만변경. 초기혼합27PASS는Editor25+Native로고2이며승인대기중Play포함실수를발견·보고/종료·보호값복원확인. 이후사용자이번Play허용회신뒤집중Native6/6PASS. 사전실행을승인후실행으로기록하지않음. 최종PlayOFF/timeScale1/clean/표시OFF/missing0·fixture6문자열3float동일·루트접힘/Transform정렬그대로. main9121b78/index빈·미커밋/빌드Git게시없음·다른프로젝트/서버불변. 다음은사용자Hierarchy/기존화면편집·Play회귀검수, 추가자동개발없음.

## 최신 — D-074 상태 버튼 기반 실제 Scene 편집 / 사용자 검수 대기 (2026-11-02)

**LOCAL_IMPLEMENTED / NATIVE_COMPILE_PASS / EDITOR_GPU27_PASS / NATIVE_PLAY9_DISTINCT_PASS / USER_REVIEW_PENDING.** Tools→CursorDash→화면 편집을 메인·메인옵션·인게임·Pause·게임종료점수대기(+튜토리얼/첫피버) 버튼 중심으로 정리했다. 실제 Scene View/TMP/Image/Placement를 함께 표시하고 편집/Undo/Save, 저장·Play 전 표시만 복원한다. 실제 배경 quad/material/profile를 BoardView에 저장·런타임 복사 재사용, NexusBody 실제 기본shader 연결·기하 유지, SceneView 회로 localUV 보정/runtime기본0, 임시 게임상태/새매니저 없음. [단일 진행·검증·전체 변경](EDITOR_REFACTOR_STATUS.md) / [바로 편집하는 방법](EDITOR_AUTHORING_GUIDE.md).

정적배경 PNG와 옛 배경회로 Image 표시슬롯만 제외, **Remake Flash는 실제 성공타격에 사용하므로 유지**, Original Flash는 명확한 비교/복구전용 참조로 유지했다. 다른 Scene/Maps/_Recovery·노드/Nexus기하 참조 보존/삭제0. 광범위한 최초 migration 자동승인거부 뒤 Native로 비활성표시·동적사용을 증명하고 범위를 두 슬롯으로 한정했다. Native9는8PASS+낡은검사경로/시점 정정후1PASS의고유합계, Editor/GPU27도별도run; 전체게임/손·모바일·WebGL성능 통과로 확대하지 않는다.

시작사본 `D:/CursorDash_Backups/scene-screen-authoring-20261102`(1701manifest·사용자직접저장SceneDelta/base D073Final), 현재 main9121b78/index빈·기존미커밋보존. 최종PlayOFF/timeScale1/Cyberpunkclean/표시·임시root0/missing0, fixture6문자열/3float동일. 소스·문서미커밋/빌드·Git게시없음·다른Project_Brawl/서버변경없음. **다음 한 작업:** 사용자가 상태버튼으로 실제화면 편집→저장→Play 반영을 검수한다. 추가자동개발/게시권한없음.



## 최신 — D-073 화면 편집 사용성 보완·사용자 검수 대기 (2026-11-02)

사용자: 게임/전투/전환·설정·저장·WebGL정상USER_VERIFIED, 실제Editor편집은FAIL. 현재로컬수정: Settings/Menu root0·disabled Canvas/Scene0 Override22정리, 실제원본을편집중만flatCanvas로표시/저장·Play전Overlay복원, Inspector설정/Pause·안내/점수표시와원본선택, runtime/preview동일ApplyFrame/PlaceField·배경시간/흐름미리보기. Placement·글꼴·이미지·문구보존, 기존연출·규칙/완료D~G보존. nativecompile0/확장Edit89PASS·최종Editor11PASS/실제FileSave4PASS·NativePlay4PASS(서로다른run), 실제원본SceneView캡처3+NativeMain/설정/Pause확인. 최초검사준비오류와shade알파부작용은원인확인후정정/이력보존. [진행·증거·파일·복구](EDITOR_REFACTOR_STATUS.md)/[정확한편집순서](EDITOR_AUTHORING_GUIDE.md).

착수dirty는사용자저장회신뒤clean기준, 외부Backups/editor-usability-20261102(1697manifest/Delta2/DGFinalbase)보존. 사용자기록초기화없음/보호fixture복원·Editor전후prefs일치. 폰트cache2만glyph추가(이전문자·Material/서체유지). main9121b78/index빈/삭제0·최종PlayOFF/timeScale1/Cyberpunkclean/표시세션·검수사본정리. 이번모바일/터치·WebGL재실행/성능·앱재실행저장/연속영상NOT_RUN. commit/push/빌드/배포·다른Project_Brawl/서버변경없음. 다음은사용자PrefabMode설정/Pause/안내·편집/저장/Play검수. 다른자동구현없음.


## 최신 — D-072 D~G 편집 구조 구현·로컬 검수 완료, 사용자 시각 검수 대기 (2026-11-01)

**LOCAL_IMPLEMENTED / NATIVE_COMPILE_PASS / EDIT_85_PASS / INTEGRATION_18_DISTINCT_PASS / LOCAL_WEBGL_BUILD_PASS / PARTIAL_VALIDATED.** C 사용자검수PASS를 기반으로 기존 화면 창7상태·실제View/Prefab원본 선택·정적 회로/숫자획가림·노드Mesh/Nexus/커서/팔레트/회로좌표·튜토리얼안내 편집 구조를 확장했다. 게임 규칙·완료A~C/로고·사용자미커밋 보존, 불필요한Manager/대규모이동/JSON·기록정책 변경 없음. [단일 진행·전체파일/검사/복구](EDITOR_REFACTOR_STATUS.md) / [직접 편집 위치](EDITOR_AUTHORING_GUIDE.md) / [698자산분류](EDITOR_ASSET_AUDIT.md).

main9121b78/index빈·시작추적21수정/미추적 보존. 외부 DG시작사본1664파일(base BC milestone)과 E/Final증분, 삭제0. Native 통합18고유항목은 여러 실행의 최종PASS이며 단일18PASS run은 아님. 최종Edit85/85·Native컴파일Console0·private GPU전후기본InGame 픽셀차0·실NativePause/첫안내PNG확인. 모든NativePlay뒤 저장값Editor12/standalone0/Persistent3동일, 빌드뒤추가조회는 자동승인차단으로BLOCKED. WebGL오류0/기존경고8/670.613초/23산출파일hash·로더참조확인, **로컬전용** `Builds/LocalDevPreview/editor-refactor-DG-20261101-local`; browser실행/배포없음.

최종Cyberpunkclean/PlayOFF/compileOFF/timeScale1/missing0·6View명시연결. 기존dirty6와 자체BoldViewAtlas메모리cache1은 저장폐기하지 않음(강제재임포트자동승인차단). 두View폰트의빌드자동cache변경은시작사본해시로복구/원본디스크불변. 마지막GameView픽셀캡처는환경BLOCKED, 손플레이·모바일/터치·브라우저WebGL/성능·앱재실행저장·연속영상NOT_RUN. 전체시각보존PASS로확대하지않는다. Git커밋/브랜치/push/배포·다른프로젝트/서버변경없음. **다음 한 작업:** 사용자가Cyberpunk에서7상태편집→Play시기준유지→전투/피버/튜토리얼→Pause/Retry/Home·렌더순서를검수한다. 추가자동개발없음.

아래 D-071의 C대기/Play불가·D~G미착수는 이력이며 D-072가 대체한다.

## 최신 — D-071 편집 구조 전환 B/C 대표 구현·사용자 Play 관문 대기 (2026-11-01)

**PARTIAL_IMPLEMENTED / NATIVE_COMPILE_PASS / EDITMODE_10_PASS / REPRESENTATIVE_EDIT_VISUAL_PASS / PLAY_NOT_RUN.** [단일 진행 기록](EDITOR_REFACTOR_STATUS.md) / [사용자 편집·Play 검수 안내](EDITOR_AUTHORING_GUIDE.md).

최신 첨부 Full_Refactor_Instructions로 로고-only/읽기전용 제한을 해당 승인 범위에서 대체했으나 실제 Play는 사용자 담당이다. main9121b78·기존19추적수정/미추적/완료된로고 보존. 외부 증분 시작점 `D:/CursorDash_Backups/editor-refactor-20261101-2050`(base D070사본 +Delta15, 현재1632파일)과 저장데이터 보존. 메인문구/설정(Pause 공통외형)/공용점수1개를 실제Prefab/View로 연결하고 작은 Tools→CursorDash→화면 편집 창은 Main/MainSettings 조합만 지원한다. 기준Placement/TMP/pose와 자식연출/fit 분리·기존설정 저장/슬라이더/입력12메서드 원문동일·Tuning/JSON/기록정책 불변. 새글꼴자산은 기존공식TTF/같은SDF규격, 사적렌더복사본 사용. 기존로고소스·외형/노드·피버·카메라·배경/회로/점수규칙 등 시작해시동일(점수 표시 연결만수정).

nativecompile/Console0·집중Edit10PASS(새7+로고3)/실제Scene원본임시편집·UndoRedo·저장재열기·선택유지→기본복원/세로·가로합성GPU캡처확인. 새Prefab nullMonoScript 실패를 독립cs+GUID연결로 수정하고 asset/scene 재열기 sliders9/handle1/missing0로 재검증; 실패이력보존/skip없음. Play/실입력/전체게임/모바일/WebGL/성능 NOT_RUN. 미리보기 회로·획가림·후처리·애니메이션 미지원명시. **C의 실제 실행 비교는 통과로 간주하지 않는다.** D/E/F/G 미착수·에셋격리0/빌드0/Git게시0·다른프로젝트/서버변경없음. 다음한작업은사용자Main→설정→시작→득점→Pause/Retry/Home 및 편집값Play유지 검수다. 이후 통과한기반에서 연속구현을 재개한다.

## 최신 — D-070 메인 로고만 Scene/Prefab View 이전 (2026-11-01)

**LOCAL_IMPLEMENTED / NATIVE_COMPILE_PASS / FOCUSED_NATIVE_5_PASS / 제한된 시각 비교 PASS / 사용자 검수 대기.** [보존·변경·검사·편집/복구 방법](MAIN_LOGO_VIEW_20261101.md).

저장소 밖 `D:/CursorDash_Backups/main-logo-view-20261101-1710`에 Assets(미추적/.meta 포함)·Packages·ProjectSettings·관련 문서/tools·CursorDash 저장 데이터를 보존했다(1,625파일/152,033,705바이트). main9121b78·기존 추적17수정/미추적 보존. 기존 게임 파일 변경은 Cyberpunk/StageManager 참조/SpaceFlow 로고 연결3개뿐, 새 MainLogo prefab/View/검사와 문서 추가. 기존 VisualPrototype·꼬리·고스트·점수/피버/입력은 작업 직전 사본과 동일하다.

정식 기준은 `MainLogo/PlacementRoot` RectTransform·자식 Logo Image다. AnimationRoot만 기존150단위 오른쪽 이동/0.297초 fade·화면폭86% 대응을 받는다. 기본840×236.61972/앵커Y.79/White/원본Logo/Overlay25/Layer0 보존. Play 없는 Scene/Game View 표시·선택, 위치/크기/다른Sprite 임시 편집→Play/Home 반복/종료 유지→기본 복원 확인. 최종 정상TestRunner5PASS·XML/JSON 확인(외부 job 추적 domain reload 정지는 결과와 구분). 실제1080×1920 전후 프레임·곡선 비교/Console 오류·경고0. 손 입력·다른 화면비/모바일/WebGL/성능·전체 전투는 NOT_RUN.

종료 PlayOFF/timeScale1/Cyberpunkclean/PlacementRoot 선택·CursorDash registry12/standalone0 사본과 동일·기존파일 삭제0. imported TMP dirty와 runtime Font Texture는 저장/폐기하지 않았고 디스크 변경 없음. Scene만 승인 범위에서 저장/SaveAssets 없음. Project_Brawl 요청/서버 설정·재시작·빌드·커밋/push/배포 없음. **다음 한 작업: 사용자 Cyberpunk 로고 편집 검수.** 다른 UI/전체 리팩터링으로 이어가지 않는다.

## 참조 기록 — 핵심 팔레트 추출 (2026-10-31)

사용자 요청으로 Unity를 실행하지 않고 저장된 LivingBackground 셰이더·VisualPrototype·Cyberpunk 씬·실제 노드/설정UI/피버 코드에서15개 기본색을 추렸다. [색상표](artifacts/cursordash-palette-20261031.png) / [HEX·원본 경로·해시](artifacts/cursordash-palette-20261031.json). PASS: 저장 소스 확인/색상표 RGB 대조. NOT_RUN: 실제 실행 화면색·개별 저장 프리셋/후처리·기기 검증. 배경색은 혼합 전 기준색이며 실제 픽셀 추출이 아니다. 게임 파일/규칙 변경·Unity 조작/실행·Play·빌드·Git게시 없음. main9121b78/기존 미커밋을 유지하고 참조표·이 기록만 추가했다. 다음 개발 작업은 기존 D-069 사용자 검수 대기를 유지한다.

## 최신 — D-069 정지 후 남은 꼬리의 실제 방어 연결 (2026-10-29)

**LOCAL_IMPLEMENTED / STATIC_PASS / REFERENCE_COMPILE_PASS / NATIVE_PLAY_NOT_RUN / 사용자 Unity 검수 대기.** [수정 근거·검사·검수 절차](RETAINED_TAIL_DEFENSE_20261029.md).

사용자는 정지 후 남는 꼬리도 육각 레이저를 막아야 한다고 명확히 했다. 기존 Arrow는 시간 제한 샘플만 조회해 표시 꼬리를 무시하던 상태였다. 기존 `TryBlockBeam`을 실제 표시 리본의 머리→꼬리 경로와 연결했으며, 현재 머리/시계를 조회 때 갱신해 Update 순서 차이도 줄였다. 실제 플레이어20%(.78world)/고스트50%(1.95world)의 남은 경로도 방어·기존 반사가 가능하다. 화면에서 잘린 옛 경로는 막지 않으며 Clear/비활성화 시 함께 제거된다. D-067/068의 ‘남은 꼬리는 표시 전용/시간 만료 후 방어 불가’만 이 결정으로 대체한다.

참조118/test17/Editor2 오류0·기존133경고, 관리형 실제 꼬리 소스에서 장기정지 방어/옛 경로 제거/이동·머리 연결·초기화/고스트 고정 길이/제어된 수비 경로24 PASS. 이는 실제 Unity/물리·GPU 검수가 아니다. 공식 회귀 단언은 새 규칙에 맞게 보강하고 컴파일만 했다. 사용자 직접 검수 선택을 유지하여 Unity 조작/실행·Play/빌드·커밋/push/배포 없음. main9121b78/빈index·기존1649파일/미추적7966 보존, 백업 `Backups/retained-tail-defense-20261029`.

**다음 한 작업:** 사용자 Cyberpunk에서 육각 레이저 길을 가로지른 뒤 정지해 기존.678초 이상 지나도 남은 꼬리로 반사되는지, 이동하면 옛 위치는 방어하지 않는지, Pause/Retry/Home 정리가 정상인지 확인한다. 이동값·고스트.375/표시50%·육각타이밍/공격·반사 콜백·나머지 D-067/068 변경은 그대로다. 미커밋 상태로 대기한다.

아래 D-067/068의 표시전용 방어 제약은 과거 이력이며 현재 규칙으로 적용하지 않는다.

## 최신 — D-068 잔상 표시 복구·고스트 25% 감속/50% 고정 꼬리 (2026-10-29)

**LOCAL_FIX_IMPLEMENTED / STATIC_PASS / REFERENCE_COMPILE_PASS / NATIVE_DISPLAY_NOT_RUN / 사용자 Unity 검수 대기.** [원인·한계·검수·수치](TRAIL_DISPLAY_GHOST_SPEED_20261029.md).

사용자 D-067 잔상 미표시 FAIL 보고. 지난 수동 TrailRenderer 정점 재구성 경로를 기존 AfterImage 안의 거리 기반 LineRenderer 자식 하나로 교체/재질·색·폭·정렬 재사용·Fever 꼬리 마스크 연결, 실제 방어 풀/수명은 유지한다. 고스트 입력.50→.375(25%감속), 표시 꼬리는 속도와 분리해 처음부터50%(기본1.95world) 고정/시드 무판정·표시기록 별도. 실제 플레이어 Controller/Tuning은 HEAD와 동일해 이동값은 바꾸지 않았다. 기존 원형90%·실반사/소유권·D-067 문구/점수 전환·게임규칙 보존.

참조118/test17/Editor2 오류0·기존133경고, 관리형 꼬리길이/초기화·표시와 방어분리/일정.375 입력·제어된 수비 교차24 PASS. 실제 Unity/GPU/물리 표시 검수는 사용자가 직접 담당 선택으로 NOT_RUN이다. 컴퓨터조작/Unity실행·Play·빌드/Git게시 없음. main9121b78/index·기존1648파일/미추적7952경로/이전미커밋 보존, 사본 Backups/trail-display-repair-20261029.

**다음 한 작업:** 사용자 Cyberpunk에서 실제 흰 꼬리/정지20%→고스트 최초·이동중50%/25%감속→실수비→피버 검은꼬리/정상복원→Pause/Retry/Home 검수. 수정은 미커밋 상태로 유지한다. D-067 계산PASS를 실제 잔상표시 해결 확인으로 사용하지 않는다.

## 최신 — D-067 튜토리얼 행동·정지 꼬리·점수 동시 전환 (2026-10-29)

**IMPLEMENTED / STATIC_PASS / REFERENCE_COMPILE_PASS / NATIVE_PLAY_NOT_RUN / 사용자 검수 대기.** [원인·설정·검수 인계](TUTORIAL_CLARITY_20261029.md).

문구는 원형노드 파괴/육각노드로부터 수비, 기존 실제 성공 집계 유지. 기존 이동 샘플/TR로 정지 뒤 최대 길이의20%(.78world) 표시·방어수명 불변. 점수 숫자/색/크기·위치는 같은 시작/전체1.35초, 투명도만55%(.7425초)에 완료하며 양수표시는 끝에0. 고스트 입력.70→.50 일정 순항·길이 기준 곡선/별도 접촉·수비 대시 제거, 실제 Nexus반경+.60world 앞 수비/고스트 준비.65초(실제 공격 불변). 원형90% 게이트·실습/첫피버·설정UI/공급·점수·보류 범위 유지.

main9121b78/시작 tracked·index변경0/기존1647파일·미추적7933경로 보존, 사본 Backups/tutorial-clarity-20261029. 참조118/test17/Editor2 오류0·기존133경고/순수 점수·꼬리/일정입력·제어된 수비 경로24 PASS는 Unity 물리/화면 검증과 구분한다. 실제Unity 실행·조작/공식TestRunner·Play·GPU·모바일/WebGL·성능 NOT_RUN. 이번 빌드·커밋·push·배포 없으며 공개본D-066 그대로다.

**다음 한 작업:** 사용자 Cyberpunk에서 메인점수→이동/정지꼬리→튜토리얼 문구·순항/넥서스 앞 반사→Pause/Retry/Home·본게임/첫피버를 직접 검수한다. 미커밋 상태로 대기한다.

## 최신 — D-066 설정·일시정지 최신본 릴리스 완료 (2026-10-28)

**RELEASE_COMPLETE / USER_VERIFIED UI / WEBGL_BUILD_PASS / LOCAL_WEB_PASS / PUBLIC_WEB_PASS.** [최신 릴리스·검수·보존·인계](RELEASE_SETTINGS_20261028.md).

실제빌드소스 main `0ad2e9945435bfcb5e900e069995fb8fa0f6039a`(31선별파일)/gh-pages `6909ed2c187e4e221e798b45ba4b513b6aed99c0` 정상push,Pages40576817544 success·built/SHA동일. buildId `cursordash-20261028-settings-bb06638d1e46`,공개 https://edan2251.github.io/renewal_CursorDash/ . Unity6000.3.23f1 WebGL오류0/경고8·312.175초/입력1518파일동일. 로컬24·공개25HTTP200/Git SHA256·WASM MIME·bare URL새ID동일. 실제IAB메인/설정7·로컬드래그100→70→100/시작·커서/Pause2/계속/Home와warn/error0. 사용자UI정상확인과기존동일게임소스Native고유7PASS는별도집계.

기존파일1609개보존/예상외변경0·Play/저장폐기없음,imported6시작보존·사용자PC재개후빌드뒤메모리재조회NOT_RUN. 임시서버정상종료·공개Main반환. 실모바일/터치/전체전투·튜토리얼완주/피버/성능/재실행저장·독립QA NOT_RUN. 경고8세부분류미조회. 새Flash그림/별도사이버재구축·일반겹침보류/육각재검토제외/D-014유지. 사후문서[Docs]는빌드소스뒤로구분하며재빌드없음.

**다음 한 작업:** 사용자공개PC/모바일UI·저장/튜토리얼검수. 이번한정게시권한완료/새기능·추가빌드·커밋/push/배포는새승인필요.

아래 D-065 미커밋/Git금지는이번릴리스범위에서만대체한다. 기존사용자보존·보류범위는유지한다.


## 최신 — D-065 후속 패널 입력 복구·슬라이더·Unity 검수 (2026-10-28)

**FIX_IMPLEMENTED / NATIVE_COMPILE_PASS / FOCUSED_NATIVE_PLAY_PASS / 사용자 검수 대기.** [원인·수치·7항목과 실패수정/조절·증거](SETTINGS_PAUSE_UI_20261028.md).

사용자 패널무반응은 Safe area 뒤에 생성한 전체 Menu shade가 UI보다앞에서클릭을가로챈원인→같은Canvas 첫형제로이동. Slider세로stretch의42+14=56손잡이를0높이이동영역+12×12표시로고정, Track/Fill2→4/Track알파.60→.82·터치42→48. 원래전투입력차단·Pause시간/기존게임·기록·튜토리얼/피버보존. 이번시작해시1573개 중 게임변경은SettingsUI1/테스트2+문서뿐·삭제0/기존미커밋보존,사본Backups/settings-input-fix-20261028.

사용자이번Unity검수허용으로 실제6000.3.23f1/DX11컴파일오류0/참조118-test17-Editor2오류0·기존133경고. 정상Focused 최초5PASS/2검사준비FAIL→기존정상생성과비동기GPU캡처로검사만수정/핵심단언유지→재검사2PASS(04:46:47KST), 고유7항목최종PASS. 실제화면좌표raycast최상단/모든메인조작·실Slider포인터·PauseContinue/Retry/Home/공유설정·완화/기록·튜토리얼2+2/첫피버회귀를내부이벤트·실물리로확인,GameViewPNG39장/동영상아님. 손·실터치/모바일/WebGL·성능·재실행저장/전체테스트NOT_RUN.

최종JSON/XML/새DLL/PlayOFF·timeScale1/Cyberpunkclean/prefs6·imported6동일교차확인. 추가OS입력은사용자입력감지로전송되지않았고포커스를되가져오지않고즉시컴퓨터조작반환/그뒤문서만정리. 저장폐기/다른프로젝트조작없음. main bded6a4·index빈·후속커밋/push·빌드/배포없음.

**다음 한 작업:** 사용자 Cyberpunk에서메인열기·조절·닫기→시작→Pause계속하기/Retry/Home 직접검수. 전투Pause는의도이며UI는계속동작해야함. 이번컴퓨터조작종료/추가조작은새지시필요. 육각제외/겹침·새Flash·별도재구축보류/D-014유지.

아래 최초D-065의UnityNOT_RUN은이전중단이력이며위실행결과로대체한다.


## 최신 — D-065 UI 전 완성본 원격 보존·메인 설정/일시정지 로컬 구현 (2026-10-28)

**CHECKPOINT_PUSH_PASS / UI_IMPLEMENTED_UNVERIFIED / REFERENCE_COMPILE_PASS / NATIVE_PLAY_NOT_RUN.** [현재 파일·설정·검수 인계](SETTINGS_PAUSE_UI_20261028.md).

현재 main 기준 `bded6a49a0292bb49302d6d59e4045e70d54bec5`는 UI 전 완료 게임 변경67파일만 선별 커밋·기존원격 source main 정상push/remoteSHA일치·ahead/behind0/0 확인 후 UI작업을 시작했다. 기존미푸시0/예상원격일치, gh-pages de9ec5f 변경없음/빌드·배포없음. 사본 Backups/settings-pause-20261028/checkpoint, 진단 Logs/settings-pause-20261028. Cyberpunkclean/PlayOFF·기존imported6 보존/저장폐기없음.

기존 Tuning/Storage 한 저장소에 user.master=1/user.vfxReduction=0 추가, 기존세부값과별도출력1회곱/오디오사건배율보존·선택적7개초기화·171키이전full호환. Stage뷰하나에서 메인하단7슬라이더·손잡이/중앙Pause2슬라이더·기존Retry/Home/튜토리얼재보기/입력해제게이트 연결. 필수표시/흑백안내/평상시회로·기존전투보존, 외부에셋편입없음. UI수정은미커밋이며후속Git/빌드/게시없음.

참조컴파일118/test17/Editor2 오류0, diff check PASS. 실제Unity검수 시작 시 도구가 **physical Escape 사용자중단**을 반환하여 이후컴퓨터조작중지. 새native컴파일·TestRunner7개·실제화면/Play·마우스/터치·모바일/WebGL·성능/재실행저장 NOT_RUN, 수정후캡처없음. 이전D-064통과를이번UI검수로대체하지않는다.

**다음 한 작업:** 사용자재개지시후Unity상태재확인→Run Settings UI Focused/실제화면검수. UI모양·동작은검수대기이며완료검증으로간주하지않는다. 육각재검토제외/겹침·새Flash·별도재구축보류/D-014유지.

아래 D-064 및 이전은 이력이다. UI 권한과 현재 미검증은 D-065와 최신 사용자 지시를 따른다.


## 최신 — D-064 고스트 늦은 접촉·전원 복귀·첫 피버 즉시 안내 (2026-10-28)

**IMPLEMENTED / REFERENCE_COMPILE_PASS / PURE_LOGIC_PASS / FOCUSED_NATIVE_PLAY_PASS / 사용자 시각 검수 대기.** [변경·전후값·검수 절차](TUTORIAL_POWERON_FEVER_ORDER_20261028.md). main8d26194/빈index·시작1827파일/이전미커밋·미추적 보존, 사본 `Backups/tutorial-poweron-fever-order-20261028`.

고스트 .70(최종사용자변경; 이전.51대체)/조금어두운회색·고정가벼운손그림(팝업승인), 넓은단일곡선·원형90%부근실접촉/실제잔상반사, 양쪽Nexus생성여유.22→.85world다. 마지막2+2뒤최소.35초+실제파편종료→고스트.4fade→기존2.2초회로/점수전환. Nexus수축·확대는제거하고고스트와동일회색본체/점선/게이지가회로복원중점선가속과함께정상색으로전원복귀한다.

**추가 최신 결정:** 첫흰확산시작(Entering66%)부터Nexus/게이지/숫자숨김·정확두줄안내·조작차단. 구축을기다리는동안Nexus가보였다사라지는구간없음. 실제회로완성뒤2초유지→2초문구fade와개별노드공급→기존노드보존/조작·Nexus/게이지재등장/실제8초시작. 미리생긴노드는안내중수명·판정/점수진행없음. D-063의만충직후3초정지/3초슬로복귀는대체한다.

최종참조117/test16/Editor2오류0·기존133경고, 순수4107+4672999+106885/JS모의19 PASS. 기존Unity6000.3.23f1/DX11/정상TestRunner **18/18 PASS(04:05:30 KST, 순수12·Play6)**. 내부조작/실제물리·실제GameView PNG를손/모바일검수와구분한다. 최종JSON/XML/실Editor상태·prefs6/imported6동일, PlayOFF/timeScale1/Cyberpunkclean. 중간실패는접근기하/반환대기경로·무작위검사배치간섭을수정하고로그유지. 일반전투·육각타임라인/파편/피버8초/점수·저장/사망대기보존, 빌드·Git게시없음.

**다음 한 작업:** 사용자Cyberpunk에서곡선고스트/약90%접촉→2+2마지막파괴·fade/고스트와동일회색Nexus전원복귀→첫피버즉시안내/2초·2초/노드선행공급·조작복귀/중단경로를시각검수한다. 실제손/모바일·WebGL·성능/앱재시작저장NOT_RUN. 추가구현·빌드·커밋/push/배포승인없음. D-014 및기존미저장보존·노드겹침/새Flash/별도재구축보류유지.

아래 D-063 및 이전은 이력이며 첫 피버 순서·고스트값·Nexus 인계는 D-064가 대체한다.

## 최신 — D-063 튜토리얼 템포·첫 피버 정지/곡선 복귀 (2026-10-28)

**IMPLEMENTED / REFERENCE_COMPILE_PASS / PURE_LOGIC_PASS / FOCUSED_NATIVE_PLAY_PASS / 사용자 검수 대기.** [변경 원인·전후값·시간표·검수 절차](TUTORIAL_PACE_FEVER_NOTICE_20261028.md). main `8d26194`/빈index, 이전1826파일과 미커밋/미추적을 보존했다. 사본 `Backups/tutorial-pace-notice-20261028`.

일반 처치의 강렬한 전체 회로 전파(.44/2.6/.32/동시4)를 복원하고 피격 우선은 유지했다. 실제 실습은 원형부터 한개씩 교대/제거뒤1.2초 간격, 고스트는 독립3.1초/최대2·곡선순항/부드러운추종/실제접촉·반사. 튜토리얼에서 공격을 놓치면 HP는 보존하고 기존 실제피격의 붉은 공간/원호/회로/접촉파편만 재사용한다. 점수는 실습중 숨기고 2.2초 전환의 작은Nexus→링/본체/점수0 재등장에 연결했다.

첫 피버는 **만충 즉시 정지·흰 안내3초 → 패널2초 페이드아웃 + 같은시점부터3초 SmoothStep 배속복귀 → 공간구축완료/본래8초·공급**이다. 실제 피버 시간을 안내로 소비하지 않는다. 다시보기 메뉴는 메인/실습에서 기록제외 검수로 재생하며 Pause/중단도 처리한다. 손·모바일·WebGL·성능/실앱재시작 저장은 이번 검수와 구분한다.

참조117/test16/Editor2 오류0·기존134경고, 순수3989+4672999+106885/JS모의19 PASS. 사용자 이번 Unity검수조작 승인으로 기존Editor/정상TestRunner **최종18/18 PASS(로직12·Play6, 02:55:28 KST)**. 최종JSON/XML·Editor상태·prefs/dirty를 확인했다. 종료PlayOFF/timeScale1/Cyberpunkclean·확인6키/imported dirty6동일이다. 첫실행16/2의 검수대기/격리 오류와 수정 이력은 로그에 보존한다. 상세 최신 결과는 같은 Logs의 `native-final-summary.json` 참조.

**다음 한 작업:** 사용자 Cyberpunk에서 새 공급·곡선고스트→실습실패 무피해피격→2+2/느린본게임전환→일반처치 강한회로→Tools첫피버안내/Pause·Retry·Home 검수. 이번은 로컬 수정/승인된 집중검수까지만, 미커밋 유지/빌드·커밋/push/배포없음. 육각타이밍·일반 전투/승인파편/피버8초/점수·저장·사망대기 보존, 일반겹침·새Flash/별도재구축·새패널 보류.

아래 D-062의 실제고스트·판정분리는 유지하며 공급 템포/전환/안내 관련 이전값은 위 D-063이 우선한다.

## 최신 — D-062 독립 자동 플레이 고스트·자유 순서 2+2 실습 (2026-10-28)

**IMPLEMENTED / NATIVE_COMPILE_PASS / FOCUSED_PLAY_PASS / 사용자 시각·손 조작 검수 대기.** D-061 미커밋 위에서 이어서 실제 커서/잔상·원래 풀 Node를 사용하는 회색 고스트로 교체했다. [원인·CP0~6·파일·조절값·수동 절차](AUTONOMOUS_GUIDE_20261028.md). 순백 시각 모사/원형 다음 육각/반대편 동시 생성은 현재 요구가 아니다.

육각 0/2는 실제 반사 뒤 `Resolving`이 된 노드를 실습이 즉시 회수해 반환탄의 Impact를 취소하던 경로였다. 반환 중에는 유지하고 실제 처치만 집계한다. 원형·육각은 처음부터 독립 공급하며 각2회/순서자유·동일 실행1회다. 고스트는 실제 이동·접촉·소유 잔상 반사로만 처치하고 실점수/HP/배율/게이지/전역 효과에서 분리한다. 같은 실제 크기/실루엣·충전/공격을 유지하며 원본 재질은 반환 시 복원한다.

**검사:** 기존 대상Unity6000.3.23f1의 정상 TestRunner·Play에서 **최종 NativeRun4 14/14 PASS(2026-10-28 02:12:41 KST)**. 고스트 원형/육각 각각≥2 실제 처치·반사≥2/실습진행0, 플레이어 내부 조작으로 실제2+2 완료→1.1초초기화→본게임0점→실원형8접촉→첫피버 안내/8초보존→두번째 안내없음, Pause/Home/풀색·재질복원을 확인했다. 교차 소유 원형 접촉/잔상 반사 무효, 실제 실패 회수와 Retry 새 고스트/진행0까지 확인했다. 참조117/test16/Editor2 오류0·기존134경고, 순수3431+4672999+106885/JS모의19 PASS. NativeRun1/2의 실패와 수정 근거도 남겼다. [실행 로그](../../Cursor-Dash-master/Logs/autonomous-guide-20261028).

**보존·한계:** main `8d26194`/빈index·시작1819파일/기존변경·미추적·씬/프리팹/설정 보존, 사본 `Backups/autonomous-guide-20261028`. Native 전후 Cyberpunk clean/PlayOFF/timeScale1·확인6저장키와imported dirty6동일, 저장·폐기없음. 새GameView PNG에서 실제 회색/실제색/반사·첫피버 흰화면·정확두줄을 확인했으며 연속 녹화는 아니다. 제공010703영상은 파일존재만·디코딩정책차단/관람못함. 실손·터치/모바일/WebGL성능·앱재실행 저장 지속성은 NOT_RUN. 다시보기 flag 검사는 실제 최초 저장 검사를 대신하지 않는다.

**다음 한 작업:** Cyberpunk Play→필요 시 Tools/고스트 튜토리얼 다시 보기(기록 보존)→가만히 시범 반복→실제 색 노드 자유순서2+2→초기화/첫피버→Pause/Retry/Home을 사용자가 검수한다. 이번 한정 Unity 검수 조작은 승인됐으나 빌드·커밋/push/배포는 금지, 미커밋 상태로 대기한다. 육각 타이밍·일반 게임/승인 파편·사망 결과 클릭대기 보존, 일반 겹침·새Flash/별도재구축/새패널은 보류다.

아래 D-061은 교체 전 이력이며 시범 형태·생성/집계 방식과 실행 권한은 위 D-062가 우선한다.

## 최신 — D-061 고스트 실습·최초 피버 안내·공개 도구 숨김 (2026-10-28)

**IMPLEMENTED / REFERENCE_COMPILE_PASS / PURE_LOGIC_PASS / NATIVE_PLAY_NOT_RUN / 사용자 검수 대기.** 기존 배포 D-060은 완료된 별도 기준이다. 착수 HEAD main `8d26194dc2c7940145c4c394a5d3ad56eb15c9bc` / 빈 index에서 로컬 수정만 진행한다. [CP0~7 인계·변경 파일·조절값·검수 순서](GHOST_GUIDE_20261028.md).

기존 Practice/Stage/Fever/NodeCreator를 확장해 시작 연출 뒤 **순백 시범과 반대편 실제 실습을 동시에 제공 → 원형 접촉 2회 → 육각 실제 반사 2회 → 1.1초 링·게이지 회수/회로 걷기·재구축 → 점수0/배율1/정상HP/게이지0/정식시계0 본게임**으로 연결했다. 시범은 Collider/Node·공식점수·전역 피드백을 사용하지 않는다. 실습은 기존 판정·피드백을 쓰며 무사망/무피버/기록 제외, 실패 후 재공급한다. 완료는 초기화 연출까지 정상 종료한 때만 별도 기존 tutorial 키에 저장한다.

최초 피버는 기존 진입 뒤 기존 HUD의 **불투명 흰 화면/검정 두 줄**을 자동 표시한다. 기본 .10/.80/.32/.24초=1.46초, 최소속도 .06, 실제 피버8초/게이지·공급은 안내 중 정지하며 종료 뒤 재개한다. 저장 키 `CursorDash.v3.feverGuide`를 C#/WebGL bridge 동일 허용 목록에 추가했다. 일반 공개 도구/설정과 옛 버튼 가이드는 숨기고 Pause/Retry/Home·개발 전용 진입은 보존한다. 일반 처치 회로만 전체 전파에서 근처 연결 경로/탐색.11·길이.19·강조배율.58로 줄였다. 피격 우선/피버 처치·평상시 흐름/기본 회로·승인 효과는 보존한다.

**실제 검사:** 참조 C# runtime116/test15/Editor2 오류0·기존134경고; 신규 순수 안내/시계 1029단언, 기존 생산 회귀4672999+106885, JS 구문/모의 DOM·메모리 저장 bridge19단언, 회로 전후 수학 표본 PASS. 공식 NUnit 8신규/기존 실습·숨김UI 기대값 수정은 작성·컴파일만, 실행하지 않았다. [로그](../../Cursor-Dash-master/Logs/ghost-tutorial-20261028) / 복구 사본 `Backups/ghost-tutorial-20261028` / 시작1808파일 해시. 실제 Unity 저장·폐기/Play/빌드/Git 게시 없음.

**최신 권한:** 사용자가 실제 Play를 직접 맡으며 필요할 때만 목적을 설명하고 컴퓨터 사용 요청. 이번 최초 창 확인은 Play OFF/Console 오류0을 본 범위뿐이고, 이후 창 조작을 중단했다. 현재 dirty 객체 재조회·Native 컴파일/Shader/GPU/Physics/공식 테스트·Play·실제 손/모바일·WebGL·저장 재실행/성능은 NOT_RUN. 요청 영상은 파일 존재만 확인했으며 디코딩/관람하지 못했다. 과거 영상/릴리스 화면을 이번 시각 검수로 사용하지 않는다.

**다음 한 작업:** 사용자 Cyberpunk에서 최초/다시보기 실습 → 초기화 → 첫 피버/두 번째 피버 → Pause/Retry/Home·사망 대기 검수. 구현·문서 모두 미커밋 유지. 추가 Unity 조작/자동 Play·빌드·커밋/push/배포는 재승인 필요. 육각 타이밍·일반 공격/반사·점수/저장 규칙 보존, 노드 겹침·새 Flash 그림/별도 사이버 재구축·새 설정 패널은 보류한다.

아래 D-060은 공개 배포본 이력이며 D-061 로컬 수정은 아직 공개되지 않았다.

## 최신 — D-060 현재 누적본 빌드·선별 Git·공개 배포 완료 (2026-10-27)

**DEPLOYED / WEB_RUNTIME_SMOKE_PASS / 사용자 공개 PC·모바일 검수 대기.** D-055~059 현재 로컬본을 게임 동작 추가 변경 없이 선별했다. 소스 main `2c8ad699fc0138513f8112f2ec0703194438c575`(41파일), 산출물 gh-pages `de9ec5fae6394f2dc64c36166206667b69f4ec53`, buildId **cursordash-20261027-feedback-4694b4ff0c22**. [공개 게임](https://edan2251.github.io/renewal_CursorDash/) / [Pages 작업 성공](https://github.com/edan2251/renewal_CursorDash/actions/runs/40516160868) / [릴리스·현재 상태·미검증](RELEASE_FEEDBACK_20261027.md).

**PASS:** Unity6000.3.23f1 기존 Editor의 No Play WebGL 빌드 오류0·경고8·259.308초(86,214,605바이트), 입력1489파일 전후동일. 참조112/test14/Editor2 오류0·기존134경고/순수4672999+집중106885. 로컬24·공개25파일 HTTP200/배포Git SHA256·WASM MIME일치, 실제IAB 메인/시작입력·넥서스/커서 등장·실마우스이동/궤적·훈련/Dev/JSON/보고서의새ID와 .15/.20/.60·turn1800 확인, warn/error0·DevOFF/메인복귀. 전체전투/피버 연출 시각승인이나 모바일 검증을 뜻하지 않는다.

**보존:** Cyberpunk clean·PlayOFF/compileOFF/timeScale1·imported dirty6/확인prefs동일. 기존4573파일(배포 checkout 교체 제외) 삭제0·미추적/Recovery/영상/백업·로컬 진단 보존·커밋/공개배포 제외. 기존 빌드 helper에 이번 ID용 메뉴만 추가, 등록 씬/설정 그대로. 이전 Build4파일만 백업 후교체/.nojekyll·폰트라이선스 유지, force/이력재작성·새연결/설치 없음. 자기 루프백 서버 정상 종료·Unity/다른 프로젝트 종료 없음.

**NOT_RUN:** 이번 Native Play/공식 NUnit 실행, 전체 전투·피버·최고점 저장 재실행/클립보드·파일저장 재검증, 실제 모바일/터치·다른 브라우저·장시간 성능. 과거 native70 PASS를 이번 재실행으로 집계하지 않는다. 경고8(기존 미사용 직렬화6·NexusGameboard gradient DX11/GLES3 각1)은 별도 후속. 1280×720 웹상단 도구바/Pause 일부겹침 기존 관찰도 유지한다.

**다음 한 작업:** 사용자 공개 PC/모바일에서 회로 처치/피격우선·피버 점수RGB·HP0공용피격/기존파괴·이번점수 확인/BEST저장·Pause/Home 반복 검수. 육각타이밍 재검토 제외, 일반겹침·새Flash그림/별도사이버재구축·설정창개편 보류. 이번 한정 빌드/Git/게시 승인은 완료 후 연장하지 않는다. 사후 문서 커밋은 위 실제 빌드 소스와 구분하며 문서만으로 재빌드하지 않는다.

## 최신 — D-059 전체 회로 득점 전파·피버 점수RGB·이번점수 호흡·치명피격 통일 (2026-10-27)

**IMPLEMENTED / REFERENCE_COMPILE_PASS / PURE_LOGIC_PASS / NATIVE_VISUAL_NOT_RUN / 사용자검수대기.** 원형/육각·피버보너스 처치는 실제타격점의 공간전면이 독립회로까지 지나가도록 기존8슬롯/동시4 풀을 확장했다(속도2.6/폭.32·강조.44). 기존 방어의 국소연결·기본회로/평상시흐름·숫자획가림·피버가시길이/퇴장 유지. 기존 Max밝기/색혼합만으로는 우선권이 확실하지 않아 **같은 Tint 안에서 피격 붉은전면이 가시구간의 처치/quiet강조를 억제**하게 했다. 별도관리자/매타격메시·재질 생성 없음.

피버RGB 타격.006→.008/유지.0012→.0018·기본상한.012, 실제점수획 RGB배율3/상한.024·기존동적글자마스크재사용/회로가림OFF와분리·안정HUD/일반피해획보호유지. 이번점수 이동/회로복원 뒤 클릭대기에서 ±2.5%/2.4초 호흡, BEST확인 전환에서1로복귀/공유숫자·Scale1/중앙·저장불변.

**치명피격의 예전 DamageSignal(false)/전체red .26·RGB.0055/waveOFF를 공용 DamageSignal(contact)로 대체**했다. 모든 확정공격은 기존일반피해의.48초/RGB.018/wash0/실제접촉점굴절·동일흔들림, 치명타회로도중앙red를기존바깥퇴장과함께표시한다. 중복옛왜곡삭제·최종파괴파편/방향·슬로모션/정산·복귀시계는그대로다. 강제수동Death는실제HP감소와구분한다.

**PASS** 참조112/14/Editor2오류0·기존134경고, 순수생산.NET4672999+집중106885(3원점각82/82경로도달/동시4·Pause/정리·피격우선/호흡상한·복귀), 정적보존/백업. 신규공식4작성·컴파일만/기존2개피버GPU·치명통일단언보완. **NOT_RUN** 이번NativeUnity/Shader/GPU/Play·수정후화면/손조작/모바일/WebGL성능. 기존PASS/PNG는이번결과가아니다. 1547시작파일/사용자미커밋·미추적보존, main18b25da/index빈상태·Unity조작/저장폐기·빌드/Git게시없음. [구현13파일·전후값·검사/수동절차](SCORE_WAVE_FINAL_HIT_20261027.md); 근거Logs/global-scorewave-final-hit-20261027·사본Backups/global-scorewave-final-hit-20261027.

**다음한작업:** 사용자Cyberpunk타격점→전체회로/피격겹침우선→피버점수RGB→HP3→2→1→0공용피격/기존파괴→이번점수호흡/확인클릭→Pause/Retry/Home검수. 육각타이밍재검토·노드겹침/새Flash그림·별도사이버재구축/설정개편은계속제외·보류한다.

## 최신 — D-058 원호 시간차·피격 되감기·피버 RGB·중앙 점수·회로 반응 (2026-10-27)

**IMPLEMENTED / REFERENCE_COMPILE_PASS / PURE_LOGIC_PASS / UNITY_VISUAL_NOT_RUN / 사용자 검수 대기.** 사용자가 긍정한 Nexus 본체 호흡.04/충전.24/압축.32와 기존 반응길이·밝기를 보존했다. 바깥 충전 원호만 고정된 각도별 시간차/작은 강도 차이로 움직이고 이동 배율.8/시차.12초를 적용했다. 매 프레임 랜덤·새회전 없음. 피격 표시 되감기는 **.16초 cubic초반급감→.38초 SmoothStep 역감소**, 첫 렌더 보존/최신실값 재독·재피격/재충전 처리이며 실제Gauge즉시0/배율1은 불변이다.

실제 설정/소스의 배경점수Y .58→.5(화면중앙), Rect4×4/Scale1/Auto1~3.5·득점반응/저장 유지. 기존 완료게임판 경로의 피버 RGB 타격.0042→.006/유지.0008→.0012/피버합성상한.008로 점수도 함께 처리하고 안정HUD는 제외한다. 일반피해 글자보호·승인피버종료는 유지한다. 처치회로 강조.18→.32/길이.24→.34초·거리감쇠.26→.40/탐색.13→.18, 동시4/전달속도·기본회로·평상시흐름 동일. 확정 비치명HP감소에서 실제 Nexus 중심의 단일 붉은 회로 전파(.44/속도2.6/폭.26/최대.80초)를 연결했다. 신규선/메시·재질생성없음·기존가시길이/숫자획가림/접근성·정리경로 사용.

**PASS** 참조runtime112/test14/Editor2 오류0·기존134경고/순수생산.NET 기존4672999+집중19855(원호위상/80%변위·읽히는역감소·재충전·붉은파동전파/상한·Gauge실값/점수불변)·정적보존/백업. **NOT_RUN** 이번소스의NativeUnity컴파일/Shader/GPU/Play·손조작·모바일/WebGL성능·새화면. 신규공식6사례 작성/참조컴파일만이며 D-057의70PASS/117PNG는 이번결과로 재사용하지 않는다. Unity창조작/저장폐기·앱재시작/빌드/Git게시 없음, 미커밋/main18b25da/index비어있음·작업전1546파일/사용자미추적보존. [변경13파일·전후값·검사/수동절차](ARC_REWIND_FEVER_CIRCUIT_20261027.md). 근거 `Logs/arc-rewind-fever-circuit-20261027`, 작업전 사본 `Backups/arc-rewind-fever-circuit-20261027`.

**다음 한 작업:** 사용자 Cyberpunk에서 중앙점수→충전 원호 시간차→충전중피격/역감소·재충전·붉은회로→피버RGB/점수→Pause/Retry/Home/최종파괴 검수. 육각재검토·노드겹침/새Flash그림·별도사이버재구축·설정개편 제외/보류 유지. 본체 크기 승인을 공통 타격감 전체 승인으로 확대하지 않는다.

## 최신 — D-057 BEST0 추가 원인 수정·강한 붉은 굴절 피격 시안 (2026-10-27)

**IMPLEMENTED / NATIVE_FOCUSED_70_PASS / 사용자 시각·손조작 검수 대기.** D-056 숫자 조회 수정 뒤에도 남은 실제 원형 처치의 **효과 색상 조회**가 정상 라운드를 기록 제외시켰다. 실제 ContactAt→HitFeedback→ColorValue의 #BF4CFFFF/메타 #BF4DFFFF 차이(1/255)를 원본에서 재현해 실패 스택을 보존하고 FeedbackColorValue로 읽기만 분리했다. 효과 색·파편/훈련·명시DEV·게임규칙 변경의 제외 규칙은 유지한다. **Editor도 저장한다:** 정상 게임오버 정산의 기존 PlayerPrefs.Save 경로이며 Stop 중단 자동정산은 추가하지 않았다. 과거 미저장 점수를 가짜로 복원하지 않는다.

일반 피해 전체red wash .025→0, 실제 접촉점(없으면 실제 Nexus)의 압축→바깥 굴절 전파에 붉은 빛/RGB .0055→.018을 연결했다. 변위/RGB 상한은 이 경로만 .035/.024, .48초/빛1.15·강도.03/폭.24/속도4.2/범위1.25. 넥서스 호흡±4%/충전24%/피격압축32%·.48초/arc .028/gap .08은 요청한 **과장 비교 시안·최종 미승인**이다. 히트스톱 중 표시 반응, 실제 Pause에서는 정지한다. 모든 확정 HP 감소의 원형/레이저 비치명 피해에 연결·무효/중복 방지, 성공/최종파괴는 보존한다.

**PASS 실제 Unity6000.3.23f1/DX11:** 정상 TestRunner 70/70·0실패·0skip, 2026-10-27 20:33:34 KST JSON/XML·현재DLL·Editor상태 교차확인. 실제 원형처치→일반피격→고유QA키 정산1→Main BEST1→Play종료/재진입 뒤1 유지/사용자 키 보호, 양쪽 실제 피해 경로·강한 진폭/경계불변·GPU RGB/국소red/획보호·기존피버/회로 PASS. 실제 GameView PNG117장(내부호출/표본, 연속영상·손전투 아님). 참조112/14/Editor2 오류0·기존134경고/순수.NET4672999. 종료PlayOFF/compileOFF/timeScale1/Cyberpunkclean/imported6·확인prefs7동일/작업전1588파일 삭제0·씬/프리팹/meta/설정·노드/입력 그대로. main18b25da/index비어있음·기존미커밋 보존/빌드·Git게시없음.

**NOT_RUN:** Editor 앱 전체 재시작·실사용자기록 정상손전투·모바일/터치·WebGL/성능·최종시각승인. [상세 원인·절대값·변경12파일·검수](NEXUS_HIT_RECORD_FIX_20261027.md) / 근거 `Cursor-Dash-master/Logs/nexus-hit-save-20261027`, 작업전 사본 `Backups/nexus-hit-save-20261027`. **다음 한 작업:** 사용자 Cyberpunk 정상라운드 저장/Play재진입·강한 넥서스/RGB 시각 검수. 육각재검토·노드겹침/새Flash그림·별도재구축/설정개편 제외·보류 유지. D-056의 검사 한계를 이번 재현으로 보완했으며 이전 PASS를 전체 기록 경로 해결로 확대하지 않는다.

## 최신 — D-056 최고점 저장 오류·점수/넥서스/확인 클릭 보완 (2026-10-27)

**IMPLEMENTED / NATIVE_FOCUSED_67_PASS / 사용자 검수 대기.** 실제 정상 비치명 피격의 효과 fallback .008과 메타 .006 차이를 규칙 변경으로 오인해 기록을 제외하는 오류를 Unity에서 재현(0/1 FAIL)한 뒤, **피드백 수치 읽기만** 자격 판정에서 분리했다. 명시 Dev/훈련·게임 규칙 fallback의 제외는 유지한다. 고유QA맵 피격→정산/저장3→Main읽기·중복정산/제외 보호 PASS. 사용자 실제 BEST를 가짜로 채우거나 미저장 과거 점수를 추정 복구하지 않는다.

시작의 같은 TMP는 끝의 AutoSize 재설정을 없애고 크기·위치·색을 전체1.35초 한 진행으로 연결했다(.945초 조기 정지 제거). 득점 탄성은 D-053 감쇠/하강으로 복원, +1 즉시/+2이상 .24초 표시roll·정산 불변. CP3 맥동 정규화/표시진폭 보완, CP4 실제접촉점의 굴절/RGB·붉은 국소광과 낮은 wash로 분리, 승인된 처치/최종파괴 보존. 파괴뒤 같은 최종점수 이동·회로복원→**새 클릭 대기**→숫자BEST roll/로고복귀 .45초이며 D-055 자동BEST복귀를 대체한다.

**PASS 실제 Unity6000.3.23f1/DX11:** 최종 오류0/기존경고7, 정상 TestRunner 집중67/67(0실패/0skip), 19:34:10KST JSON/XML·DLL/상태 교차확인. 실제 픽셀굴절/점수획 보호·국소redGPU/0·8·20자리 실제 TMP handoff·표시용 충전/피격/경계불변·기록/대기/중단·기존 피버/회로를 검사했다. GameView PNG93장(연속영상·손플레이아님), 참조112/14/2 오류0/기존134경고·순수.NET4672999. 종료 PlayOFF/compileOFF/timeScale1/Cyberpunk clean/imported dirty6·확인prefs7 동일·삭제0/씬·메타·승인노드/입력/설정 보존. 전부 미커밋/main18b25da/index비어있음.

**NOT_RUN:** 실손전투·모바일/터치·WebGL/성능·실사용자 기록의 앱 재실행 지속성/시각최종승인. [변경13파일·전후값·원인·수동절차](SCORE_NEXUS_REVIEW_20261027.md). 작업전 사본 `Backups/score-nexus-review-20261027`, 근거 `Cursor-Dash-master/Logs/score-nexus-review-20261027`. **다음 한 작업:** 사용자 Cyberpunk 정상라운드 기록·전환끝·CP3/4·클릭대기 검수. 빌드/커밋/push/배포 없음·추가구현 대기. 육각재검토 제외/노드겹침·새Flash·별도사이버재구축/설정창개편 보류유지.


## 최신 — D-055 연속 공간 CP6 로컬 검수 완료 (2026-10-27)

**IMPLEMENTED / NATIVE_FOCUSED_62_PASS / 사용자 시각·입력 검수 대기.** 같은 점수 TMP의 무반동 시작·득점 roll/작은undershoot·표시 전용 자성Nexus/원호·낮고 짧은red+실공간굴절·국소ambient·기존finale뒤결과창대신Returning→Main 구현을 최종소스로 검수했다. [현재 인계·조절값·수동순서](CONTINUOUS_FLOW_20261027.md).

**PASS 실제 Unity6000.3.23f1/DX11:** 최종 DLL은 소스보다 새롭고 컴파일오류0(기존native경고7), 정상메뉴 TestRunner **62/62·실패0·skip0**(회로15/피버규칙23/공유수학·GPU14/Play통합10). 최종JSON/XML **2026-10-27 18:23:51 KST**/완료로그·실제Editor상태 교차확인. 실제GameView1080×1920 PNG65장: 0/8/20자리중심·하나의숫자/countdown/충전·피해red제외표본·피버·기존파괴/최종점수→BEST복원. [실제화면 갤러리](../../Cursor-Dash-master/Logs/continuous-flow-20261027/evidence.html) — 연속영상/손플레이아님.

발견·수정: 기존Out/DrainHead의 부동소수점 끝값2개 정확포화(단언유지), Play종료중Nexus legacyRotator재활성화→[DOTween]재생성 경로만 Suspend/Release(false)·외곽정지유지로보완(공유Rotator/육각파일미수정). 1차57/59·2차60/61 실패근거도 보존했다. 사용자기록과분리한 고유QA맵/키로 정상정산·신기록/제외·중복Death를 확인하고 해당QA키만정리했다. 실제사용자최고점을가짜값으로덮지않았다.

**PASS 보존/순수:** .NET4,672,999/참조112·14·2오류0, 시작CP6 3104파일 삭제0·씬/프리팹/meta·프로젝트설정·노드/입력·참고원본미수정. 종료PlayOFF/compileOFF/timeScale1/Cyberpunkdirty=false·확인prefs전후동일·Assets imported dirty6동일, 저장·폐기없음. main18b25da/index비어있음/전부미커밋. 빌드·커밋·push·배포없음.

**NOT_RUN/제약:** 실제모바일·터치·WebGL/성능/전체전투·실기록재실행지속성·연속영상. 실제UI훈련클릭성공, 도구의짧은마우스drag는커서변위확인못해이동통과로표시하지않음. Native모델/내부호출·GPU/실제손입력을구분한다. **다음 한 작업:** 사용자가Cyberpunk에서실제조작·시각검수. 육각재검토제외·노드겹침/설정창개편/새Flash그림·별도사이버재구축은보류.

## 최신 — D-054 현재 로컬 누적본 공개 배포 완료 (2026-10-27)

**DEPLOYED_PUBLIC_RUNTIME_VERIFIED / 사용자 공개 버전 검수 대기.** 소스 main **f6e5f8a6c9f1d10946ba35f7a4381f8088408168**(선별68파일), 웹 gh-pages **3195915a14e1e06b3867ed4cc0db530f3260b81a**, [Pages 작업40422372912 성공](https://github.com/edan2251/renewal_CursorDash/actions/runs/40422372912). 공개 [https://edan2251.github.io/renewal_CursorDash/](https://edan2251.github.io/renewal_CursorDash/), buildId **cursordash-20261027-space-e0c721d84748**. D-046~053 누적본이며 새 게임/디자인/밸런스 변경은 없다. build helper의 옛 고정 씬 순서만 현재 enabled 설정 Cyberpunk→legacy01로 읽게 수정했다. [완료 결과·소스/배포 구분·미검증](RELEASE_20261027.md).

**PASS** Unity6000.3.23f1 WebGL 빌드 오류0/경고7/326.289초·입력1489파일해시전후동일, 로컬24/공개25파일 HTTP200·Git SHA256/wasm MIME일치, 실제IAB 메인·시작클릭/마우스이동·궤적/안내진행·훈련·개발자패널·JSON/보고서의같은buildId/원형.15/.20/.60·turn1800, browser warn/error0·DevOFF/메인복귀. D-053 native집중30PASS는동일게임소스해시로연결하며 이번재실행이아니다. **NOT_RUN** 실제모바일/다른브라우저·장시간성능/전체전투·정상기록재실행·실저장/클립보드/파일입출력재검증. 현재847×856에서웹도구바와게임Pause일부겹침은기존문제로보고하고수정하지않았다. 경고7/종료JobTempAlloc진단도기록했다.

시작Unity Editor/lock없음·저장폐기없음, 시작1881파일/기존사용자·미추적·Recovery/Archive/참고영상등은보존·커밋제외했다. 소스/배포/사후문서커밋을구분하고 문서만추가되어게임재빌드는없다. 로컬검수서버정상종료·자기빌드프로세스종료, 다른프로젝트종료없음. **다음 한 작업:** 사용자공개PC/모바일검수(메인/입력인계·피격/회로/기존피버/Retry/Home·HUD겹침). 이번한정승인완료, 추가기능·빌드/커밋/push/배포는새지시를기다린다. 육각재검토제외·일반겹침/새Flash그림·별도사이버재구축보류유지.

## 최신 — D-053 공유 점수·등장 박자·공간 피격·회로 흐름 (2026-10-27)

**IMPLEMENTED / 사용자 시각·조작 검수 대기.** 기존 Projected total score **하나**로 메인의 흰 최고점→확대/이동/변색/표시용 자릿수 감소→현재0/실제득점을 연결했다. D-052의 별도 텍스트 교차·countdown금지는 이번 명시 결정으로 대체한다. 실제 기록/점수/보상은 건드리지 않는다. Rect4×4world/Scale1/Auto1~3.5 유지·전환 중 font잠금/이후 smooth복원, main.82/alpha.85/lift.28·logo840/.79·작은 BEST다.

피해의 붉은 회로선은 CameraFlash의 실제 Remake Flash PNG artwork 착색이 원인이었다. 실제피해만 같은 Canvas의 **plain Image**로 분리해 원본 성공 흰 플래시를 보존했다. 기존 최종 게임판 shader에서 실제 Nexus 위치의 압축→바깥 전파→감쇠를 구현하고 core/점수획·HUD를 보호한다. Gauge실제즉시0/표시.16초 역감소는 보존·재검사했다. 시작1.35/Retry.24초 유지, ring.432→body.567~.945→cursor.864~1.242초(기본 계산값), 입력해제 뒤 실제플레이 인계. Quiet flow만 .055→.10/3.4→2.6초·앞/꼬리/휴지 보완, 회로구도/폭/기본색·대비·fast hit는 유지한다. [파일·조절값·검사·실제 캡처·검수](SHARED_SCORE_SPACE_POLISH_20261027.md).

**PASS** 대상 Unity6000.3.23f1/DX11 최종 컴파일 오류0·정상 TestRunner **집중30/30**(전체 아님), 실제 GPU 픽셀 변위/획보호·Play 내부호출의 같은숫자/기록보호·시작중복/HP피해/되감기·Pause/사망/Retry/Home/피버종료중Pause·복원. 최종 JSON/XML08:09:52KST/새DLL/실제Editor종료상태 교차확인, 실제GameView PNG24장. **PASS** 참조112/14/Editor2 오류0·기존134경고, 순수.NET4,668,342단언·시작1880파일 보존. **NOT_RUN** 실제 손 입력·모바일/WebGL/성능·정상기록 재실행 지속성·전체전투/접근성전체조합. 내부 함수와 실제 손 플레이를 구분한다. 073054 영상 일부 시점만 실제 관람했고 연속 분석/오디오 검수는 아니다.

main/HEAD1d11743/빈index 유지. 이번기존게임15파일+문서만 변경, 기존scene/meta/승인게임·사용자미추적 보존. PlayOFF/timeScale1/Cyberpunkdirty=false·imported6개와prefs 전후동일, 저장/폐기 없음/D-014확대없음. 기존 외부34파일 백업 유지·이번 Before/해시/최종근거는 `Logs/space-polish-20261027`.

**다음 한 작업:** 사용자 Cyberpunk에서 Main flow→숫자하나/링·본체·커서/입력인계→실제득점·HP피해/역감소·재충전→Pause/사망/Retry/Home→기존피버/획가림/다중비율을 검수한다. 빌드·커밋/수정/push/배포 없이 미커밋 대기. 육각 타이밍 검토 제외·일반겹침/새Flash그림·별도사이버재구축 보류. D-052 아래는 과거 실행 기록이며 현재 차단으로 재적용하지 않는다.

## 최신 — D-052 공유 공간 메인·실제 피격·회로 흐름 (2026-10-27)

**IMPLEMENTED / 사용자 Unity 검수 대기.** 기존 StageManager/카메라·그라데이션·회로에 Main/Starting 상태를 연결해 **Cyberpunk 한 씬**에서 시작·플레이·Retry/Home을 처리한다. 원본 로고/최고점/안내 → 회로 경로 후퇴·재구축/최고점 후퇴와 현재0 교차 → 넥서스/실제 커서 등장 → 입력 해제 후 플레이 시계·공격 시작이다. 기본 전환1.35초, 빠른Retry/명시훈련 .24초. 기존 최초 가이드·기록 제외와 설정/훈련 경로를 보존한다. [변경 파일·정확한 타임라인/값·검수](SPACE_DAMAGE_FEEDBACK_20261027.md).

실제 HP 감소 통지에만 붉은 플래시(.26/.24초)·RGB(.0055)·기존 게임판의 넥서스 바깥 전파 annulus(.008)를 연결했다. 성공 흰 플래시·파편/최종파괴는 보존, 마지막 일격에는 새 annulus를 중첩하지 않는다. 실제 게이지는 즉시0/표시만.16초 되감고 매 프레임 새 충전 목표를 읽는다. 회로12묶음82선/주20·보조15/색·대비는 유지하고 평상시 flow만4.5→3.4초/.025→.055. 기존 점수 획 가림을 메인 최고점과 현재점수의 실제 메시 인계에도 연결했다.

**PASS** 참조C#112/테스트14/Editor2 오류0·기존134경고, 실제 생산소스 순수.NET4,655,320단언·허용범위/기존파일/34백업 해시·HEAD/빈index 보존. 신규 공식9사례는 작성·컴파일만. **BLOCKED/NOT_RUN** 실제 Unity 재컴파일·Shader/GPU/Physics/Play·공식 실행·입력/모바일/WebGL·최고점 실저장/재실행 유지. 기존 대상 Unity 읽기 진단은 성공했으나 컴퓨터 재사용 허용 뒤에도 fresh 호출이 physical Escape stop을 반환해 이후 입력을 중단했다.90영상은 파일 확인만 성공/디코딩·오디오 관람 실패, 수정 후 짧은 영상 없음. 과거 Play/USER_VERIFIED를 이번 결과로 쓰지 않는다.

씬·설정의 수정 전 외부 사본은 `D:/renewal_CursorDash/Backups/space-feedback-20261027`(34파일/manifest), 근거는 `Cursor-Dash-master/Logs/space-feedback-20261027`. 최초 Cyberpunk 씬dirty=false/미저장imported Assets6개는 저장·폐기·재임포트하지 않았다. main/HEAD1d11743·빈index/시작1872파일·사용자 씬/프리팹/meta·미추적 보존. 최고점 저장 구현은 유지하고 결과에 기록 제외 이유만 표시했으며 영상36/최고0의 실제 원인은 **미확정**이다.

**다음 한 작업:** 사용자가 Cyberpunk.unity에서 Main→시작/길게누르기→피격/되감기→회로·피버→Pause/Retry/Home/사망→정상모드 최고점 저장을 검수한다. 빌드·커밋/수정/push/배포 없이 미커밋 대기. 이번 Unity QA 승인은 미래 작업의 무제한 승인이 아니다. 육각 타이밍 검토 제외, 일반 겹침·새Flash그림·무관한 사이버 재구축은 보류다.

## 최신 — D-051 회로 밀도·보조 폭 보완 (2026-10-27)

**IMPLEMENTED / 사용자 Unity 검수 대기.** 사용자는 D-050 디자인 방향에 긍정했으나 밀도가 부족하다고 보고했다. 실제 첨부 원본PNG(1080×1920/보존된 Original 에셋과 같은 해시)를 열어 긴 평행선/엇갈린 깊이를 참고했다. 주4묶음의 대각/Y 경로를 유지하고 보조 연장/평행선으로 **8→12묶음·56→82선**, 보조 **11→15px**(1080기준)를 적용했다. 주20px·기본 색/대비는 그대로다. 전체 작성 선 길이는 약48% 증가했다. [변경5파일·절대값·검수](CIRCUIT_DENSITY_20261027.md).

기존 게이지 후퇴/Gauge0·점수 획 가림/평상시·타격/구축·복원·바깥 퇴장과 승인된 다른 게임 요소를 보존했다. **PASS** 실제 생산 소스 .NET4,652,129단언·참조C#110/13/Editor2 오류0/기존경고134·오프라인 도형 전후 육안 검토/정적 보존. 공식 회로15사례는 컴파일만. **NOT_RUN** 실제 Unity/Shader·GPU/Play·공식 실행·게임화면·모바일/WebGL성능·빌드/Git게시. 이전 미검수를 승인으로 바꾸지 않는다.

main/HEAD1d11743/빈 스테이징·시작1870파일 보존, 근거 `Logs/circuit-density-20261027/Before`·이번만의diff/결과. **다음 한 작업:** 사용자 Cyberpunk.unity에서 밀도/두께·여백→일반/피버·다중비율→기존 회로 동작/획 가림→Pause·Retry·Home/사망을 검수한다. 자동 Unity실행/Play·빌드·커밋/수정/push/배포 없이 미커밋 대기. 육각 재검토 제외/일반 겹침·새Flash/무관한 공간 재구축 보류.

## 최신 — D-050 회로 디자인 재정리 (2026-10-27)

**IMPLEMENTED / 사용자 Unity 시각 검수 대기.** 첨부167×430 현재 문제 이미지를 실제 확인하고, 회로만 긴 줄기·45도 이하 방향 전환/Y분기·짧은 보조선·엇갈린 여백으로 다시 구성했다. 직각 L/T·짧은 되돌림·큰 원 장식은 없다. 기본10묶음/62선→**8묶음/56선**, 주23→**20px**, 보조12→**11px**(1080기준)의 절대 시안값이며 기본 대비/팔레트는 그대로다. [변경5파일·설정·전후 도형·검수](CIRCUIT_DIAGONAL_DESIGN_20261027.md).

기존 D-049의 게이지 후퇴/Gauge0제거·실제 점수 획 가림, 평상시/타격 흐름·구축/복원/사망 퇴장을 새 그래프에 그대로 연결했다. 앞선 기능을 이번에 승인된 것으로 처리하지 않는다. 점수/배율·배경·노드/커서·전투/피버·승인 파편/링·공간·최종파괴·씬/meta/사용자 작업은 보존, 육각 타이밍은 검토 제외다.

**PASS** 실제 생산 소스 .NET4,128,135단언(직각/교차 없음·새Y전달/기존게이지후퇴), 참조C#110/13/Editor2 오류0/기존경고134, 실제 경로의 오프라인 도형 전후 육안 검토·정적 보존. 공식 회로15사례는 컴파일만. **NOT_RUN** Unity/Shader·GPU/Play·공식 실행·수정 게임 화면·모바일/WebGL 성능·빌드/Git 게시. 오프라인 도형은 실제 게임 캡처가 아니다.

main/HEAD1d11743·빈 스테이징/시작1869파일 기준으로 보존했다. 근거 `Logs/circuit-design-45-20261027/Before`와 이번만의diff/검사. **다음 한 작업:** 사용자 Cyberpunk.unity에서 정지/확대 디자인→여러 비율→새 경로의 흐름/구축/게이지 후퇴·점수 획 가림→Pause·Retry·Home/사망을 검수한다. 자동 Unity실행/Play·빌드·커밋/수정/push/배포 없이 기다린다. 일반 겹침/새Flash그림·사이버재구축은 보류다.

## 최신 — D-049 게이지 회로 후퇴·점수 실제 획 가림 (2026-10-27)

**IMPLEMENTED / 사용자 Unity 검수 대기.** 최신 요청으로 **회로의 피버 종료 순간 중앙 흡입을 폐기·대체**했다. 기존 구축→읽기→실제 Gauge의 감소에 맞춘 연결 경로 바깥 후퇴→Gauge0에서 피버 회로0→기존 컬러 복원이다. 경로별 계획은 진입 때 한 번 고정하고 구축/읽기 조건·서로 다른 시작/완료·곡선·Pause/사망 우선순위·화면비 변경 진행을 보존한다. 검정 노드·흑백 공간·점선 링/광학의 기존 종료는 바꾸지 않는다.

점수의 실제 TMP 메시·UV/아틀라스·현재 변환을 카메라 onPreCull에서 별도 획 마스크로 읽어 **회로만** 가린다. 표시 알파/점수·획득 펄스는 변경하지 않고0/6/8구멍·숫자 사이 공간을 남긴다. 주회로23/보조12px(1080기준), 일반/피버 대비.075/.065·중성색/flow .025를 절대 시험값으로 적용했다. 개별 비교 토글과 기존 프로필45필드를 사용한다. [전후값·구현 선택·파일·검수](CIRCUIT_GAUGE_RETREAT_GLYPH_MASK_20261027.md).

**PASS** 실제 생산 수학 .NET4,011,673단언·실제 이사만루 TTF6예제의 오프라인 획/구멍 계약·참조 C#110/13/Editor2 오류0/기존 경고134·정적 보존. 공식 회로13사례는 컴파일만. **NOT_RUN** Unity/Shader·GPU/Play·공식 실행·수정 게임 화면·모바일/WebGL 성능·빌드/Git 게시. TTF 래스터는 런타임 SDF/GPU 증거가 아니다. 최신042144의 최종 정상 디코딩9시점에서 실제 게임/흰 피버·점수 가림 문제·컬러 복귀를 읽었으며040532는 제외했다.

main/HEAD1d11743/빈 스테이징·시작1866파일 기준 기존 사용자 씬/PNG/meta·점수/배경·커서/노드/파편·전투/피버/종료·기록 보존. 기존 게임8파일+새shader/meta·관련 문서만 미커밋 변경이다. 근거/Before: Logs/circuit-fever-retreat-scoremask-20261027.

**다음 한 작업:** 사용자 Cyberpunk.unity에서 두께/대비 → 점수0/8/10/99→100·연속 펄스의 획 가림 → 구축/읽기/게이지 후퇴·흐름/타격 → Gauge0/기존 노드·공간·링 종료/컬러 복원 → Pause·Retry·Home/사망/다중비율을 확인한다. 자동 Unity실행/Play·빌드·새 커밋/기존 커밋 수정/push/배포 없이 기다린다. 육각 타이밍 재검토/일반 겹침/무관한 후보는 시작하지 않는다.

## 최신 — D-048 회로 접합·개별 흡입·평상시 흐름 보완 (2026-10-27)

**IMPLEMENTED / 사용자 Unity 검수 대기.** 승인된10묶음/62선 구도·등장/구축·컬러 복원·바깥 퇴장을 유지했다. 반투명 조각의 중첩 농도는 회로 전용 Max 합집합→게임판 한 번 합성으로 처리하고, 큰 원/중앙점/받침은 동적 회로에서 제거했다. 실제 분기/비연결 인덱스와 기존 타격 전달은 그대로다.

회로판 공통 축소를 개별 선의 끝 선행/경로를 따른 뒤쪽 이동·한 번의 곡선 흡입으로 교체했다. A링등장 .20초는 이동0/B .51초 내 제한 시차·실제 점선 반경 소멸/C .24초 유지. 흰 경계가 아직 남은 선을 먼저 지우지 않도록 점수/게임 아래 컬러 원본에도 같은 회수 선을 교차 합성한다. 링·검정 노드/흑백 공간·광학·8초/점수 시계는 변경하지 않는다.

가장 굵은 선60→46.5/1080(77.5%)·일반/피버 기본 대비 .15/.16→.1125/.12(75%)를 이번 한 번의 시험값으로 적용했다. 중간/가는 선과 이벤트 강조는 유지, 기본색은 저채도 중성색으로 분리했다. 위치 변형 없는 평상시 흐름 .24속도/4.5초간격/.035강조/동시2(하드3)를 추가했다. [변경 파일·전후 값·자료 관찰 범위·검수 인계](CIRCUIT_JOINTS_INTAKE_FLOW_20261027.md).

**PASS** 실제 생산 수학 .NET720,060단언·참조 C#110/13/Editor2 오류0/기존 런타임 경고134/테스트·Editor 경고0·정적 보존. 공식 회로 테스트13사례는 컴파일만. **NOT_RUN** 실제 Unity/Shader·GPU/Play/물리·모바일/WebGL 성능·빌드/Git 게시.70 영상 디코딩 표본은 타이틀 화면이었으며 흡입을 봤다고 하지 않는다.71/72 이미지+소스로 원인을 확인했다. 오프라인 도형은 실제 게임 캡처가 아니다.

main/HEAD1d11743·스테이징 없음·시작1863파일/기존 사용자 씬/PNG/meta·미추적 보존. 이번 게임 변경9파일+신규 합성shader/meta, 관련 문서만 미커밋으로 남긴다. **다음 한 작업:** 사용자 Cyberpunk.unity에서 확대 접합·끝 → 점수 대비/평상시 흐름 → 단발/연속 타격 → 기존 진입 → A정지/B끝 선행/뒤 잔존·링소멸/복원 → 사망/퇴장 → Pause·Retry·Home/여러 화면비를 확인한다. 자동 Unity실행·Play·빌드·커밋 수정/push/배포 없이 기다린다. 육각/일반 겹침/무관한 후보로 확장하지 않는다.

## 최신 — D-047 원본 PNG 기반 회로 형태·굵기·밀도 보완 (2026-10-27)

**IMPLEMENTED / 사용자 Unity 검수 대기.** 실제 씬 GUID를 따라 `Art/Backgrounds/Cyberpunk/Original/Cyberpunk_Background_Flash.png`의 이미지·알파/굵기/설정을 확인했다. 긴 주회로·평행선·대각 꺾임·비대칭 분기·원형 단자9개를 작성 경로로 옮겼다. 기본10묶음/62선(상한12/67)·상하좌우 진입이며 반복된 짧은 가지를 대체한다. 원본 PNG를 겹쳐 띄우지 않고 OFF/ON 비교 경로를 보존한다.

주회로28/1080·넓은 버스60/1080·가지10/1080(일부12)·단자반경32/1080·테두리7/1080을 독립 적용한다. 제한된 miter/끝 캡·명시적 단자와 선 양 끝의 국소 반응을 연결했다. 일반/피버 대비 .15/.16·진행 끝 강조 .14, 기존 국소 전파/분기·동시상한/밀려남·구축·A흡입0/B공유회수·컬러 복원·바깥 퇴장은 유지한다. 기존 검수창에 임시 대비 옵션(기본OFF)을 추가했다.

**PASS** 실제 그래프/펄스/miter·기존 종료 수학 .NET506,217단언, 참조 C#110/13/Editor2 오류0·기존 런타임 경고134/테스트·Editor 경고0. 테스트는 실제 Unity-generated csproj의271참조·게임 직접 참조0을 유지한다. **NOT_RUN** 실제 Unity/Shader·GPU/Physics·Play·공식 테스트 실행·신규 게임 화면·모바일/WebGL 성능/빌드/Git 게시. 오프라인 정지 도형 비교는 실제 게임 화면 증거가 아니다.

main/HEAD1d11743 유지·스테이징/새 커밋 없음. 시작1859파일 기준으로 기존 사용자 씬·원본/meta/미추적과 점수·배율·일반배경·파편/커서·피버 규칙/노드·링 종료/최종파괴를 보존했다. 육각 타이밍은 검토·조정에서 제외했다. 근거/Before는 `Logs/circuit-original-layout-20261027`, [원본·조절값·변경7파일·검수 인계](CIRCUIT_ORIGINAL_LAYOUT_20261027.md).

**다음 한 작업:** 사용자 `Cyberpunk.unity`에서 PNG/정지 형태 비교 → 단발·연속 타격 → 피버 진입/구축 → A 대기/B 흡입·복원 → 사망/바깥 후퇴 → Pause·Retry·Home/여러 비율을 확인한다. 자동 Unity 실행·Play·빌드·커밋/push/배포 없이 미커밋 상태로 기다린다. 일반 노드 겹침/새 Flash 그림·무관한 공간 개편은 계속 보류다.

## 최신 후속 — D-046 테스트 어셈블리 CS0246 수정 (2026-10-27)

사용자 Unity 컴파일 **FAIL**: CursorDashCircuitTests.cs:5의 CircuitPathGraph 직접 참조 때문에 Play가 차단됐다. 게임은 기본 Assembly-CSharp, 테스트는 references=[]/overrideReferences=true인 별도 CursorDash.EditorTests 어셈블리다. 기존 테스트의 런타임 조회 방식을 따르지 않은 구현 실수이며, 앞선 검사에서 임시 게임 DLL 참조를 추가하여 이 구조적 오류를 놓쳤다. 그 이전 테스트 참조 컴파일 통과는 실제 Unity 구성의 통과 증거가 아니다.

**수정:** 새 회로 테스트의 직접 참조/별칭·제네릭 생성을 기존과 같은 런타임 Type/필드/메서드 조회로 변경했다.8사례/32단언을 유지하며 삭제/Ignore/기대값 완화는 없다. 테스트 asmdef·게임 코드/회로 값·씬·에셋·기존 사용자 변경은 수정하지 않았다.

**PASS** 저장된 Unity-generated CursorDash.EditorTests.csproj의 실제271참조(게임 어셈블리 직접 참조0)로 이전 파일의 동일 CS0246 재현→수정 후 테스트13파일 오류0/경고0. **NOT_RUN** 실제 Unity 재컴파일/공식 테스트 실행·Play/GPU·빌드·커밋/푸시/배포. 근거/Before: Logs/circuit-test-assembly-fix-20261027.

**다음 한 작업:** 사용자가 Unity의 자동 스크립트 컴파일 완료 뒤 Console에서 해당 오류가 사라졌는지 확인하고 기존 회로 Play 검수를 이어간다. 실제 Editor에서 해결 확인을 대신 선언하지 않는다. [원인·검사 보완](DYNAMIC_CIRCUITS_20261027.md).

## 최신 — D-046 동적 배경 회로 로컬 구현 (2026-10-27)

사용자 붙여넣은 지시문에 따라 **기준 main/HEAD `1d11743d9417597d009c1f92aecb430eb5180b37`을 유지**하고 경로 기반 회로만 구현했다. 새 커밋/수정·스테이징·push/빌드/배포는 하지 않는다. 기존 사용자 Cyberpunk 씬 변경과 복구/보관·참고·진단 파일은 보존한다.

기존 `Background_Flash`는 Original/Cyberpunk_Background_Flash.png(GUID f04ddfcc3b07b4bdfb99d6eef12f15e7, 씬 알파87/255)의 별도 장식 합성이다. 승인된 LivingBackground 색면과 분리됨을 소스/PNG로 확인했다. 원본/참조·기존 비교 합성은 유지하고 동적 기능을 켰을 때만 PNG 합성을 억제한다.

고정 외곽 트리8개/분기40개(상한12/60), 작은 빈 접점, 메시2개·재질2개/한 월드 Renderer로 순차 구축·후퇴와 국소 전달을 처리한다. 정상 회로는 색면(-1000) 위 -950/배경점수(-900) 아래, 피버 회로는 전용 투명 레이어를 기존 흰 세계의 요소 마스크 아래에 합성한다. 실제 타격점의 가까운 선만 시드로 사용하고 그래프 거리·분기 감쇠/최강값·동시4상한을 적용한다. 피버 흡입은 기존 Exit.Suction/Travel/실제 NexusPosition을 사용하며 A 등장 동안0, 기존 .20/.51/.24초·8초 게임 규칙을 바꾸지 않는다. 마지막 타격에는 회수/복원 대신 바깥 루트로 선 끝이 후퇴하고 기존 .64초 결과 전환을 기다리게 하지 않는다.

**PASS** 회로 수학/연결·반대편 비연결 반응0·분기 지연/감쇠·고정 상한·Pause/취소·여러 화면비 경로 분리·A 흡입0/중심 수렴·바깥 후퇴의 실제 순수 .NET 검사. 참조 C# 게임110/테스트13/Editor2 오류0·기존 경고134(공식 테스트는 컴파일만). 제공 승인 영상26.6333초의0.4/4/8/12/16/20/24초 디코딩 표본을 실제 읽었다. **NOT_RUN** 수정 게임의 Unity 실행/Play·공식 테스트 실행·Shader/GPU/Physics·새 화면·모바일/성능·빌드/게시. 제한된 셸에서는 Unity 프로세스0으로 보였으나 앱 목록에는 대상 Unity 창이 있어 실행 안 됐다고 단정하지 않는다. 미저장 dirty 상태는 확인 불가였고 창/저장/폐기 조작은 없다.

**다음 한 작업: 사용자 Unity에서 PNG 비교→국소/연속 타격→피버 밀려남·구축→A 정지/B 흡입·컬러 복원→전환 중 사망/바깥 퇴장→Pause·Retry·Home/여러 비율→승인 점수·파편·링 회귀를 확인한다.** 프로필 Dynamic circuits와 기존 넥서스 수동 검수창을 사용한다. [원인·표현 방식·파일·조절값·미검수/인계](DYNAMIC_CIRCUITS_20261027.md). 근거/Before: `Logs/dynamic-circuits-20261027`. 새 Flash 그림/무관한 공간 개편·일반 노드 겹침은 계속 보류다.

## 이력 — D-045 회로 수정 전 로컬 체크포인트 (2026-10-27)

사용자가 현재 로컬 상태를 **회로 수정 전 기준 버전**으로 확정했다. 게임 동작·디자인을 추가 변경하지 않고 D-039~044의 관련 소스/시각 프로필/기존 개발자 도구·테스트/문서를 선별해 `[Checkpoint] Preserve CursorDash baseline before circuit changes` 로컬 커밋으로 보존한다. 이 문서를 포함하는 체크포인트 커밋이 기준이며, 시작 main/HEAD는 `8c357b876f03e805e3a0f0544fbbf1bb00f4bb2d`다. 정확한 새 해시는 커밋 완료 보고와 로컬 실행 기록에 남긴다.

기존 사용자 `Assets/Scenes/Cyberpunk.unity`의 직렬화 필드 삭제 한 줄과 복구본/캡처/보관·참고 자료/로컬 진단 도구·로그/배포 폴더는 제외하고 그대로 둔다. Git 작업 전 Unity Editor 실행 프로세스는 **0개**였다. Unity를 열거나 미저장 상태를 저장·폐기하지 않았으며, 복구 파일도 건드리지 않는다.

검사는 커밋 범위·의심 비밀값 패턴·스테이징·파일 보존·diff 형식 확인이다. 이전 참조 컴파일 오류0 기록은 유지하되 이번에 컴파일/공식 테스트/Unity·GPU·Play를 다시 실행하지 않는다. 사용자 기준 버전 확정을 미실행 항목의 PASS로 바꾸지 않는다. 상세 파일/제외 범위와 결과는 [체크포인트 인계](CHECKPOINT_BEFORE_CIRCUIT_20261027.md), 로컬 근거는 `Logs/checkpoint-before-circuit-20261027`이다.

**다음 한 작업: 사용자의 회로 수정 지시문을 기다린다.** 회로 수정·새 기능·추가 튜닝은 시작하지 않는다. 이번 승인은 로컬 커밋만이며 Push·빌드·배포는 하지 않는다. D-014와 기존 보류 항목(일반 노드 겹침/새 Flash Background 그림/사이버 공간 재구축)은 유지한다.

## 이력 — D-044 배경 점수 World 단위·상단 총점 제거 (2026-10-27)

최신 사용자 스크린샷/글과 후속 ‘화면 위 하얀색 점수텍스트 제거’를 반영했다. `Projected total score`는 **Local Scale(1,1,1) / Rect Width4·Height4 / TMP Auto Size ON·Min1·Max3.5**이며 화면 중앙(.5,.5)을 유지한다. D-043의200×250/50~150을 대체한다.

이전 Scale은 화면 폭/높이 맞춤과 획득 탄성에 쓰였다. 이번에는 자동 화면 맞춤을 제거하고 World Rect/TMP 단위를 우선한다. 획득 반응은 기존 단일 탄성값을 **TMP OnPreRenderText의 글자 정점**에 적용하여 Transform Scale·Rect·AutoSize 범위를 바꾸지 않는다. 새 기본 메시에서 적용해 확대가 누적되지 않으며, 비활성화·종료 때 이벤트를 해제한다. 이전 backgroundScoreSize/Width 값은 호환 보존하되 Inspector에서 숨기고 더 이상 적용하지 않는다. 긴 점수의 폭은 이제4×4/Min1 범위이므로 극단 자릿수는 실제 화면 검수가 필요하다.

상단 총점은 TMP와 legacy Text 컴포넌트 두 경로 모두 Play 중 숨긴다. 글꼴 원본·점수 데이터·기록·결과 점수는 보존하고, **×2~×4와 Pause 버튼은 유지**한다. 숨긴 총점 폭을 예약하지 않아 배율만 상단 중앙에 배치한다. 배경 점수 토글을 꺼도 상단 총점이 자동으로 다시 나타나지 않는다. 씬/원본 객체를 삭제·저장하지 않고 Play 종료/해제 때 원래 사용자 표시 상태를 복원한다.

변경: FeverScoreHud.cs(설정/정점반응/상단표시), CursorDashFever.cs와StageManager.cs(legacy 표시 참조 전달만), CursorDashVisualProfile.cs(옛자동맞춤필드숨김), 기존FeverPolishTests의관련기대값1개. 새테스트없음/공식103은작성·컴파일만. **PASS** 정적설정·범위/기존파일보존·참조C#게임108·테스트12·Editor2 오류0/기존런타임경고134. **NOT_RUN** 실제 Unity·TMP/GPU·Play·공식실행·빌드·커밋/push/배포·컴퓨터UI. 근거/Before/이번만패치: `Logs/score-world-units-20261027`.

**다음 한 작업:** 사용자 새 Play에서 배경 점수 Scale1/Rect4×4/AutoSize1~3.5·화면중앙 → 단발/연속 획득 때 Scale과 Min/Max 고정/글자 반응 → 상단 총점 없음·배율/Pause 유지 → 일반/피버·Pause/Retry/Home·긴 점수를 검수한다. 피버 종료·육각/승인VFX·점수 규칙은 이번에 변경하지 않았고 기존D-042 미검수/보류는 유지한다. 자동 Unity실행/Play·빌드·Git/배포를 시작하지 않는다.

## 이력 — D-043 Projected total score 텍스트 설정 (2026-10-26)

최신 사용자 지시로 런타임 생성되는 배경 점수의 Rect Transform을 **Width200/Height250**, 중앙 pivot/가운데 정렬, 위치를 **카메라 뷰포트(.5,.5)**로 설정했다. TMP **Auto Size ON / Min50 / Max150**이며 수동 fontSize 시작값은150이다. 매 프레임 preferred 크기로 sizeDelta를 덮던 코드를 제거하고 고정 Rect에서 Auto Size를 먼저 계산하도록 했다. 기존 글꼴·재질/표시 순서·점수 데이터·획득 탄성/화면 폭맞춤은 유지한다.

변경 소스는 `Assets/Scripts/Gameplay/StageManager/FeverScoreHud.cs`, `CursorDashVisualProfile.cs`, `Assets/Resources/CursorDash/VisualPrototype.asset`의 배경점수Y .58→.5뿐이다. 런타임 생성 객체이므로 씬/프리팹 저장이나 미저장 상태 조작은 하지 않았다. **PASS** 정적 설정·범위 보존 및 참조 C#108/12/Editor2 오류0/기존 런타임 경고134. 새 테스트는 추가하지 않았으며 공식103 실행/Unity·TMP 실제 화면·Play·빌드/Git/배포는 **NOT_RUN**이다. 근거/Before는 `Logs/score-text-layout-20261026`.

**다음 한 작업:** 사용자가 새 Play에서 `Projected total score`를 선택해 Rect200×250/화면중앙/Auto Size50~150을 확인한다. 기존 점수 획득 반응·긴 숫자와 일반↔피버 가독성은 직접 검수한다. 이전 D-042의 피버종료/점수 검수 대기는 유지하며 다음 구현을 자동 시작하지 않는다.

## 이력 — D-042 피버 종료 단계 분리·배경 총점 (2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_PURE_CHECKED / 수정 후 사용자 Unity 검수 대기**. 이번은 종료/배경 점수만이다. 육각 타이밍 내용 검토·조정·관련 시점 시험은 제외했고 원본 파일 해시만 보존했다. 공개 D-038은 그대로다.

- 제공50영상(현재/특히28~30초),51영상(배경숫자참고)을 실제 로컬 디코딩 프레임으로 확인. 잘못 적힌 CursorDash_incoming 대신 실제 `_incoming/references` 동명 파일 사용. 참고의 내부 구현/확대공식 추정 없음/음성 미검수.
- Gauge0/8초 판정·공급 종료 뒤 A .20초 링180도초 등장·준비(노드/공간흡입·광학0)→B .51초 같은 진행으로 가속·곡선이동/타원·내부회로압축→C .24초. 마지막.71초 링88%수축/압력정점→.06초유지→.95초복원. 총.95 유지. 노드축소는 시간 대신 링까지 남은 반경거리22%부터. RGB.006/렌즈.012·흔들림.0035·접근성/상한/중단정리 유지.
- 기존 Bold/일치하는 전용 아틀라스재질의 World TMP 숫자만 추가. 컬러배경(-1000) 위 -900/전투요소 아래, 위치(.5,.58)/짧은축높이.42·최대폭.8/알파.105. 실제획득 통지로 정확한총점 즉시갱신/한 개 탄성상태/획득량에만 반응·크기1.22/알파.24상한. 상단HUD/기록·보상·배율/승인파편·커서·공급·일반배경 설정 보존. 기존 검수창/웹템플릿에 현재라운드 표시토글만 연결. 새관리시스템/아트·폰트파일 없음.
- **PASS** 정적31/실제순수 FeverState·FeverFlowMath .NET3,126(육각사례제외)/JS모의DOM5·구문/참조C#108·12·Editor2 오류0·기존경고134. 공식103작성·컴파일만/실행**NOT_RUN**. Unity실행/실컴파일·Shader/게임GPU/Physics/Play·새화면·모바일/실저장·빌드/게임브라우저·커밋/push/배포 **NOT_RUN**. 브라우저는고지후제공영상열람만/임시서버종료.
- main/HEAD8c357b8·기존1847파일 기준 보존. 게임/도구/테스트17+기존문서8 변경/새인계1개, 씬·프리팹/meta·기존 사용자/미추적·스테이징 유지. 근거/Before/이번패치는 Logs/fever-exit-score-20261026. [변경 원인·수치·조절·0/소수/상한 검수](FEVER_EXIT_PROJECTED_SCORE_20261026.md).

**다음 한 작업: 사용자 Unity에서 자연0소진→링등장/흡입분리→덩어리·공간압축/수축유지→0·소수·상한/무보상→배경점수 단발·연속·큰획득/비율·레이어→Pause·Retry·Home·사망 검수. 추가구현·자동Unity실행/Play·빌드/Git/배포는 시작하지 않는다.**

## 이력 — D-041 육각 사용자 기본값·링 주도 피버 회수 (2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_UNIT_CHECKED / 수정 후 사용자 Unity 검수 대기**. 로컬 구현이며 공개 D-038은 그대로다. 기존 D-039/040·사용자 변경/미추적은 보존한다.

- 사용자 육각값을 실제 기본으로 승격: 속도10경로/초(비행.1), 생성10%, 충전 .95→60%/.2박·1.95→100%/.2박, 변형2.8/기존길이.3125, 발사3.15. Outside1의-60도 이동+정지=1박/기본.8초 유지. 명목 .76~.92/1.56~1.72 충전·2.24~2.49 변형·2.52발사/2.62도달(실측아님). 표시뿐 아니라 ArrowNode fallback에도 반영, 옛 prefab .06은 이력으로 보존. 명시 프리셋 자동 변경/적용 없음.
- 실제 Gauge0/8초 판정·공급 종료 후, .18초 점선 등장·가속→.55초 실제 위치 노드/흑백 공간 곡선 가속 흡입→.22초 안정화=기존총.95초. 마지막.73초에 흡수·링90% 수축·RGB/흔들림 정점 동기화, 이후 크기/24도초·효과0 복원. 실제 Node는 종료 즉시 무보상 Reset/표시 복사본만 회수. 고유수명2.8·퇴장.55 유지/라운드 잔여시간 때문에 미리 줄이던 항목만 제거했다.
- 기존 VisualPrototype에 종료12값/다음종료 캡처, 기존 최종 게임판 광학/HUD분리·효과상한·접근성 존중. 승인 피버파편·커서/공급·머리판정/일반 아트·반사·피해·점수/×4·배경·기록 보존. 배치겹침/새Flash그림·사이버공간재구축 계속보류.
- **PASS** 정적28 / 실제순수.NET2,293(수학·규칙1,953+Tuning 메모리어댑터340) / 실제JS 모의DOM23+구문 / 참조C#108·12·Editor2 오류0·런타임경고134(기존133+옛필드미사용1). 공식99 작성·컴파일만/실행**NOT_RUN**. Unity실행/실컴파일·Shader/GPU/Physics/Play·모바일/실화면/실저장·빌드/git/배포·컴퓨터UI **NOT_RUN**.
- 25개 게임/도구/테스트+기존문서8개 변경/새인계1개. main/HEAD8c357b8·스테이징 없음. Before/이번만 패치·실행 근거는 Logs/fever-ring-recall-20261026. [정확한 값·파일·조절 위치·0/소수/14개 검수](HEX_DEFAULTS_FEVER_RECALL_20261026.md).

**다음 한 작업: 사용자 Unity에서 새 육각값/잔상 방어 → 자연8초 Gauge0 → 0/소수/상한 노드 회수 → 마지막 압축 동기화/HUD → 종료 중 Pause·Retry·Home·체력0/복원 검수. 결과 전 다음 작업·자동Unity실행/Play·빌드/커밋/push/배포를 하지 않는다.**

## 이력 — D-040 육각 회전 타임라인 직접 튜닝 (2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_UNIT_CHECKED / 수정 후 사용자 Unity 검수 대기**. 이번은 기존 개발자 도구 확장/로컬 수정이다. D-039의 피버·배경/player.turn1800 등 기존 변경은 보존했으며 실제 화면 승인을 추정하지 않는다. 공개는 여전히 D-038이다.

- 기존 육각3키 spin/morph/attack 재사용+신규10키로 같은 Unity/웹 도구에 ‘육각 회전·공격 타이밍’을 추가했다. 생성량/두 충전의 시점·목표·길이/변형 시점·길이/발사/레이저속도/꺼진 검수 표시를 편집한다. 다음 생성 시 불변 구성으로 캡처하며 진행 중 노드는 유지한다.
- 좌표 선택: 첫 Outside 1의60도 시계방향 이동+정지=1연속박자/생성0. 기본1박.8초, 첫끝.5박/둘째끝1.5박/셋째끝2.5박/넷째시작3박을 패널에 각도·초와 표시한다. 기본 충전 시작.5/1.5박·각.15박, 변형시작2.5/길이.3125박, 발사3박이다. 명목 변형2.0~2.25초/발사2.4/도달2.46초, 실제 측정 아님. 최신 요청의 ‘변형 시작’이 D-039의 ‘변형 완료’를 대체한다.
- hex.spin은 육각만 이동·정지를 함께 배율로 나눈다(전체 박자 속도). 레이저는 기존hex.attack 도달초를 유지하면서 화면에 역수 경로/초로 표시/입력하며 회전과 독립이다. 순서충돌은 경고/새육각 생성·저장 보류, 발사 자동 지연/길이 자동 자르기 없음. 같은 트윈 시계/지난문턱 비트로 누락·중복을 막는다.
- 기존 프리셋/JSON/기본 복원 재사용, 임시/로컬저장/불러옴 상태 표시. defaultsVersion hex-timeline-v1-20261026/171키, 구141·157·161 full의 초 단위 morph만 박자로 환산한다. 사용자 저장값 자동 덮어쓰기/삭제·재실행 자동 적용 없음.
- **PASS** 정적21/실제 .NET1,615(수학1,277+Tuning 메모리 어댑터338)/실제JS+모의DOM23/구문·참조C#108·12·2 오류0. 경고133(기존130+과거직렬화미사용3). 공식95 작성·컴파일만/실행NOT_RUN. **NOT_RUN** Unity실행/실제컴파일·nativeDOTween/Physics/GPU·Play/실제패널·브라우저/모바일·실제저장지속성·빌드/커밋/push/배포·컴퓨터UI.
- 승인 피버파편/커서·공급/판정·일반형상/반사/피해/점수·기록·피버설정·배경·씬/프리팹/meta/패키지·사용자기존변경 유지. 노드겹침배치·새Flash Background그림/사이버재구축은 계속보류. Before/이번만패치/결과: Logs/hex-timeline-tools-20261026. [11변경파일·초기값·사용법·검수](HEX_TIMELINE_TOOLS_20261026.md).

**다음 한 작업: 사용자 Unity에서 기존 도구의 회전기준/소수·환산 → 새 육각·검수표시 → 진행 중 설정 고정/충돌 경고 → 속도 독립·잔상 방어 → 프리셋/복원·Pause/Retry/Home 검수. 결과 전 추가 기능/배포를 시작하지 않는다.**

## 이력 — D-039 육각 4박·완전소모 후 피버 회수·배경 반응 (2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_PURE_CHECKED / 수정 후 사용자 Unity 검수 대기**. 이번은 로컬 수정만이며 공개 D-038을 재빌드/교체하지 않았다.

- 최신 사용자 결정이 육각 D-037/038 박자를 대체: 생성1/3 → 첫60도 회전 끝2/3 → 둘째 끝완충 → 셋째 끝공격형 변형완료 → **넷째 시작 발사**. 기존 첫 링 트윈 누적시간/이동.4·정지.4를 재사용, 기본 명목0/.4/1.2/1.75변형시작/2.0완료/2.4발사/2.46도달초. 실제 프레임 측정 아님. 변형.25 상한/레이저비행.06·조준/반사·피해·파괴/원형은 보존한다.
- player.turn **540→1800도/초**: 도구/실제 이동 fallback 공유상수. 씬의 옛540 필드는 더 이상 바인딩하지 않아 씬을 수정/저장하지 않았다. 명시 적용한 사용자 Dev프리셋은 유지하므로 검수 때1800인지 확인한다. 다른 입력/이동값 불변.
- 규칙8초/공급·득점은 그대로 종료, 실제Gauge0 뒤 기존종료.95초 안에서.057초 빈게이지 표시→비선형 중앙가속회수→일반복귀. 마지막.18초 광학 선행감쇠 제거, 실제Gauge로 원호소모. 복귀 점선이 나타나는 진행.56에 기존+800 회전반응1회/감쇠24 재사용, 취소는잔여가속정리. 실제NexusPosition·CPU/공통셰이더 회수장 일치.
- 일반 배경 .16→.22속도/.66→.84색혼합/.22→.30굽힘, 타격속도1.8→2.6/복귀.26→.38·색영역반응.65/밀림.075·상한.14. 기존 남색·청록·보라 대비와 영역변화 강화/회로대비.72→.62, 피버흰세계·정지/연속상한 유지. GPU/모바일 강도 확인은 사용자 검수 대기다.
- **USER_APPROVED** 현재 피버 파편 크기·강도·분포/커서 표현은 수정하지 않았다. 해결된 공급/머리판정·일반 아트/등장·VFX·공격/반사·점수/HP/기록·최종파괴 보존. **노드끼리 겹치는 배치, 새Flash Background그림/사이버 공간재구축은 보류**. 기존 공개상단HUD겹침/경고/BGM도 이번범위밖이다.
- **PASS** 정적21 / 실제순수3소스.NET5,425단언 / 참조C#게임108·테스트12·Editor2 오류0(기존경고130). 공식93개 작성·컴파일만/실행NOT_RUN. **NOT_RUN** Unity실행/실제컴파일·Shader/GPU/Physics/Play·실제시각/시간·모바일·빌드/웹·커밋/push/배포·컴퓨터UI. 미저장 메모리 상태를 읽거나 저장한 작업도 없다.
- Before/이번차이/근거: Logs/hex4-fever-exit-20261026. main/HEAD8c357b8·스테이징없음, 기존 사용자·미추적/씬/프리팹/meta/패키지/설정 유지. [변경20파일·주요값·시간·사용자검수](HEX4_FEVER_EXIT_20261026.md).

**다음 한 작업: 사용자 Unity에서 육각4박·회전1800 → 피버완전소모/중앙회수/점선복귀 → 종료 중 Pause·Retry·Home·체력0 → 일반배경/타격·실모바일 검수. 결과 전 새기능/배치보류/빌드·배포를 진행하지 않는다.**

## 이력 — D-038 배포 완료·사후 인계 (2026-10-26)

상태: **DEPLOYED_PUBLIC_RUNTIME_VERIFIED / 사용자 다음 지시 대기**.

- 공개: https://edan2251.github.io/renewal_CursorDash/ · buildId **cursordash-20261026-hex6-c430e822d9a1**.
- 실제 빌드 소스main **e6d297fb6e764fee06221bf294c4c39c1198d19a** / gh-pages **416255354068e8455185a7e719afcb09349068f8**. 이후 `[Docs] Record CursorDash release and context handoff`는 사후 문서 전용이며 게임을 재빌드하지 않는다.
- 실제Unity6000.3.23f1 WebGL **Succeeded/오류0/경고4/308.324초**. 로컬23파일과 공개25파일 HTTP/전체해시PASS, 실제공개JSON·보고서 buildId일치/Pages액션40245318532 success. 게임 입력파일1,471개 빌드전후동일. 소스240파일선별/이전원격README만정상fast-forward, 무관한 복구·보관·참고·로그는미포함/보존.
- 실제 로컬 메인·시작/안내/마우스드래그·훈련/정규·설정/메인복귀, 공개메인·훈련/개발자·JSON/보고서, **내부훈련버튼** 피버GPU출력/자연종료×2·완료1회 확인. 로컬/공개수집Console warn/error0. 자연전투/공식90·UnityPlay/실휴대폰·전체회귀는NOT_RUN.
- 현재 확정: 승인외형/일반VFX·원형.15/.05/.20/.60, 육각 **1/3/5회 회전종료 충전→5.5변형→6회종료 발사**(명목4.4초/비행.06), 점수/상한×4·피격×1/피버8초·지속보너스/흰세계·검정요소·기존타이틀/이사만루 유지. 중앙배율/시작선/빈원호는현재요구아님.
- 미해결: 공개847×856에서HTML상단도구바가점수일부를가림(미수정), 빌드경고4/기존Nexus셰이더경고/종료JobTempAlloc진단·장시간성능미검수, 기존BGM비활성. **새Flash Background그림과사이버공간재구축은보류**. 게임규칙·디자인을릴리스중수정하지않았다.
- 인계 상세: **[RELEASE_20261026.md](RELEASE_20261026.md)**. 실제값/파일/검사/커밋/근거/미검수/권한을통합했으며아래이력은현재요구가아니다. 빌드·검사·HTTP서버정리뒤실행중작업을남기지않는다.
- 직접압축도구없음: 명시적컨텍스트압축은미실행. 사용자같은대화에서 `/compact` 실행필요. 압축후AGENTS→STATUS→RELEASE를읽고현재버전·미해결·보류·다음작업만확인한다.

**다음 한 작업: 사용자 공개PC/모바일 검수와상단HUD겹침확인. 새기능·게임수정·추가빌드·커밋/push·배포는새지시를기다린다.**

## 과거 이력

아래는 이전 단계의 근거/실패·수정 기록이다. 이미 대체된 박자·디자인과 과거 단발 승인은 현재 요구나 계속되는 실행 권한이 아니다.

## 이력 — D-037 육각 1·3·5회 충전 / 6번째 회전 종료에 발사 (2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_PURE_CHECKED / 사용자 Unity 검수 대기**. 최신 사용자 요청은 회전이 **끝나는 순간**을 박자로 정의한다. 1·3·5회 종료에1/3·2/3·완충, 변형 이후6번째 회전 종료에 레이저를 발사한다. 이전 D-036의2/4/6회 충전·7회 발사는 이 요청으로 대체한다. 생성 순간은0이고 첫 이동 중1/3까지 차서 첫 종료에 도달한다.
기존60도 이동.4초/정지.4초/회전배율1에서 충전완료.4/2.0/3.6초 → 5.5회(4.2초) 변형 → 6회 **종료**(4.4초) 발사 → 4.46초 도달이다. 명목 계산이며 실제 측정은 아니다. 6회 시작4.0초에는 발사하지 않는다. 기존 마지막 반회전 슬롯의 변형.175/예비.025, 같은 회전시계/취소·정지·풀재사용 가드는 유지한다. 실제 회전/휴지 속도와 레이저 비행.06·반사·반동·피해/파괴는 바꾸지 않았다.
발사/변형 기준을 작은 공유상수 FireTurn6/MorphStartTurn5.5로 두어 회전없음 대체/문턱이 서로 달라지지 않게 했다. 원래hex.prepare는 회전없음일 때 발사까지의 대체시간(기본3.5초)이다. 테스트의 짧은 회전 설정도6회 종료 기준으로 갱신했다. 수치 도구의 키/기본값/스키마·저장 프리셋은 보존했다.
**PASS** 정적49 / 실제NodeRhythmMath.NET1,135단언 / 참조컴파일 게임108·테스트12·Editor2 오류0(기존 경고130 동일). 공식90 작성·기대값 갱신·컴파일만, 실제 실행은 **NOT_RUN**. 6회 시작에는 미발사/6회 종료에 발사하는 단언을 포함한다. **NOT_RUN** 실제Unity컴파일·Shader/GPU·DOTween/Physics·Play/시각·실제타이밍·모바일. 이전 미검수 항목을 승인으로 올리지 않는다.
Before/이번만의차이/검사: `Logs/hex-charge-135-fire6-20261026`. main/HEAD8ceedbb·스테이징없음/기존 사용자·미추적 파일·씬/프리팹/meta·설정/패키지 보존. 피버·승인노드 외형/VFX·커서/기록은 변경하지 않았다. 자동Play·빌드·커밋/push·배포·컴퓨터UI조작 없음. [값·변경 파일·검수](HEX_CHARGE_135_FIRE6_20261026.md).
**다음 한 작업: 사용자 Unity 훈련 — 새 육각의 1·3·5회 종료 충전→변형→6회 종료 발사→일시정지/취소·재사용→잔상 반환·Retry/Home 확인. 검수 전 다음 단계로 진행하지 않는다.**


## 이력 — D-036 육각 2·4·6회 충전 / 6.5회 변형 / 7회 발사 (2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_PURE_CHECKED / 수정 후 사용자 Unity 검수 대기**. 최신 사용자가 D-035의 충전/변형·발사 시점을 대체했다. 생성과 첫 회전은0/3, 2·4·6회째에1/3·2/3·완충, 6.5회부터 기존 변형을 시작하고7회 완료에 실제 발사한다. 한 회는 기존60도 이동 동작이며 두 링을 합산하지 않는다.
기본.4초이동+.4초정지/회전배율1에서 충전완료1.2/2.8/4.4초→변형5.0초→발사5.2초→넥서스도달5.26초(저장값의 명목 계산/실제측정아님). 이전발사5.475/도달5.535보다.275초앞당긴다. 마지막 반회전.20초 안에 실제변형.175/예비.025를 배치한다. 기존morph.25 저장값은상한으로사용하며프리팹을덮어쓰지않았다. 레이저비행.06/반사·반동/뒤→앞배출/피해는유지한다.
Warning에도같은회전tween을계속읽고7회에자기두Rotator만중지하므로별도변형/예비타이머가발사뒤에추가되지않는다. 흡수시현재각도를기록해부분회전이갑자기초기각도로돌아가지않게한다. 일시정지·취소/풀재사용가드는유지,첫링누락은둘째/둘다회전없음은기존hex.prepare를7회까지의안전대체시간으로쓴다. 기본회전없음이면3.25변형/3.5발사다.
**PASS** 정적48 / 실제NodeRhythmMath.NET1,200단언 / 참조컴파일 게임108·테스트12·Editor2 오류0(경고기존130동일). 공식90작성·컴파일/실제실행 **NOT_RUN**. 시간관련검사를새2/4/6·6.5/7로갱신하고속도별마지막반회전배분검사1개추가. 짧은변형을관찰하던기존검사는테스트의회전속도/관찰시점만맞췄고반사·피해/형상단언은보존했다. **NOT_RUN** Unity컴파일/Shader·GPU/실제DOTween/Physics·Play/실제화면·타이밍/모바일.
기존사용자·미추적/씬·프리팹·meta·설정/패키지와승인외형·원형/육각파괴·넥서스최종·피버광학/공급/점수/입력보존. Before/이번만의차이/검사: `Logs/hex-charge-246-20261026`. main/HEAD8ceedbb·스테이징없음유지,자동Play/빌드·커밋/push·배포·컴퓨터UI조작없음. [변경·수치·검수](HEX_CHARGE_246_20261026.md).
**다음 한 작업: 사용자 직접 Unity 훈련 — 새 육각0→2/4/6회 충전→6.5회 변형/7회 발사→일시정지·취소/재사용→잔상 반환 및 Retry/Home. 확인 전 다음 단계로 진행하지 않는다.**

## 이력 — D-035 육각 실제 테두리 회전 연동·피버 광학 소폭 강화 (2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_PURE_CHECKED / 수정 후 사용자 Unity·GPU 검수 대기**. 최신 사용자가 실제 회전 속도에 충전량을 맞추도록 변경했다. 따라서 D-034의 ‘회전미연동/3.5초 고정’은 이번 범위에서 대체하며, 이전 미검수 결과를 승인으로 올리지 않는다.
첫 테두리의 기존 **60도 움직임을1회**로 세고 반대방향 두 링을 합산하지 않는다. 실제 회전 tween의 진행/멈춤을 읽어 1·3·5회 끝에1/3·2/3·완충, 이후2회 더 움직여7회 끝에 변형을 시작한다. 짝수회에는 충전량이 정지하고 각 충전 완료에 기존 짧은 탄성을 유지한다. 기본 저장값60도/.4초이동/.4초정지/배율1 →1/3=.4초,2/3=2.0초,완충=3.6초,변형=5.2초. 기존 준비3.5에서1.7초 늘어나는 최신 요청의 영향이다. 변형.25/예비.025/비행.06은 그대로여서 발사5.475/도달5.535초(명목 합계·실제 측정 아님). 회전배율을 바꾸면 다음 생성부터 충전도 함께 변경, 첫 링 누락시 둘째/둘 다정지·누락시 기존hex.prepare를 안전 대체 시간으로 사용한다.
피버는 렌즈/국소수평슬립 계수 .014→.0175(+25%), 타격RGB .0035→.0042(+20%), 유지RGB .00065→.0008(약+23%)만 높였다. 단일 최종게임판 패스/HUD제외·.30초/.58범위·최강필드선택/변위.018·RGB.006상한·쉐이크.45/파편강도2.5·정지/간격은 유지한다. 검정원 수명2.8/퇴장.55/생성량·보상 및 일반 파괴/레일건 비행/넥서스 최종 효과는 보존했다.
**PASS** 정적53 / 실제 NodeRhythmMath .NET782단언 / 참조컴파일 게임108·테스트12·Editor2 오류0. 공식89 작성·컴파일(기존87 중 시간기반 충전 검사를 회전기반으로 교체, 신규2) / 실제실행은 **NOT_RUN**. 기존 공격·반사/VFX 테스트의 준비값 설정만 실제7회 회전으로 바꾸고 핵심단언은 보존했다. Unity컴파일·Shader/GPU/실제DOTween/Physics/Play·실제시간/모바일·시각/부하는 **NOT_RUN**. 미사용인 옛 충전 직렬화 필드2개를 숨겨 보존한 참조컴파일 경고2개가 추가되며 오류는 아니다.
시작1,838파일 중1,817동일/허용21수정·1신규문서, 누락·범위밖변경·백업불일치0. Before·이번만의 차이·결과: `Logs/hex-rotation-charge-20261026`. main/HEAD8ceedbb·스테이징없음/기존사용자·미추적·씬·프리팹·meta/설정·패키지 보존. 자동Play·빌드·커밋/push·배포·컴퓨터UI 조작 없음. [변경·수치·사용자 검수](HEX_ROTATION_CHARGE_20261026.md).
**다음 한 작업: 사용자 직접 Unity 훈련 — 육각1/3/5회 충전과7회 후 변형·공격→회전 속도 변경 후 새 육각→일시정지/재사용·취소→피버 단발·연속 렌즈/수평슬립/RGB와 고정HUD→종료·Retry/Home. 확인 전 다음 단계로 진행하지 않는다.**


## 이력 — D-034 육각 완충 대기·느린 퇴장·피버 왜곡/색수차 (2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_PURE_CHECKED / 사용자 Unity·GPU 검수 대기**. 테두리2회는 박자 설명으로 해석하며 회전 속도/각도/이벤트와 연동하지 않는다. 기존3.5초 준비 안에2/3 뒤와 완충 뒤 각각.95초 정지를 배치했다. 새 시작.11/.96/2.23, 마지막 탄성 정착2.55→3.5초 완충 대기. 변형.25/예비.025/비행.06 및 발사설정합계3.775/도달3.835초는 유지(실제 측정 아님). 이전D-033의 완충즉시변형 표시가 이번 대기로 대체된다.
검정 원은 마지막 축소 .24→.55초, 기존2.8초 수명/마지막.14초페이드/표시와판정공유·공급/점수 불변. 일반 노드의 피버진입퇴장.18은 그대로다.
기존 피버는 강도2.5의18파편/.48초·정지기본.03/상한.035/.18간격·방향카메라쉐이크기본.40월드/.14초/.10간격·점선가속·접촉점명암/효과음과 아주 좁은 미세왜곡만 있었다. 회로는 그 미세왜곡을 받지 않았고 색수차가 없었다(코드기준/현재사용자Prefs실측아님). 좁은왜곡을0으로 대체하고 **넥서스→흰세계/노드/파편→실제커서→최종게임판광학→고정HUD**로 연결했다. 타격점부터 넓은 렌즈 압축/확산/국소수평미끄러짐+.30초 RGB채널분리, 흰배경/검정내부는유지한다. 최강필드선택/변위.018·RGB.006 짧은화면축UV상한으로 반복누적방지. 일반효과불변, 피버쉐이크만.45배(기본.40→.18월드)로 줄이고 파편2.5/히트스톱·간격/소리는 유지한다. 얕은 유지색수차/진입.12·끝.18초감쇠, 진단옵션/왜곡0/FXoff/일반모드에서는 광학우회. 새패키지/URP전환 없음.
**PASS** 정적46/실제순수3소스.NET116,402단언/참조컴파일108-12-2 오류0. 공식87 작성·컴파일(기존85의대기/퇴장기대값갱신+신규2), 실제실행·Unity컴파일/Shader·GPU/Physics/Play·모바일·광학픽셀/부하·음향·저장/빌드·git·배포는 **NOT_RUN**. 광학호출카운터는 사용자 검수창에 추가했으며 Codex가 실제호출한 결과는 아니다.
시작1,835파일 중1,816동일/허용19수정·3신규, 누락·범위밖변경·백업불일치0. main/HEAD8ceedbb·스테이징없음 유지. Before/이번차이/근거: `Logs/fever-optics-hold-20261026`. [기존·신규효과/정확한값/검수](FEVER_OPTICS_HOLD_20261026.md). 기존 사용자 변경·씬/프리팹·기존meta·입력/HP/점수·반사/공격·승인VFX·기존Vector4수정 보존, 자동 Play·빌드·커밋/push·배포·UI조작 없음.
**다음 한 작업: 사용자 직접 Play — 육각2/3/완충정지→검정원느린축소→진단끔/왜곡1에서 피버렌즈·RGB와HUD분리→연속타격/휴지→일시정지·종료/취소·Retry/Home. 확인 전 다음 단계로 진행하지 않는다.**

## 이력 — D-033 노드 퇴장과 육각 3박자 충전 (2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_PURE_CHECKED / 사용자 Unity 검수 대기**. 최신 요청으로 피버의 축소 퇴장·가벼운 등장 반응, 육각 충전 표시3박자만 수정했다. 이전 D-032의 다른 검수 완료/승인을 추정하지 않는다. 피버 D단계/새 전투 시스템으로 진행하지 않았다.
사라짐의 기존 의도는①피버 진입의 일반 적·레이저 무보상 정리②검정 보너스의2.8초 자연 만료③피버 종료/취소 정리다. 생성 자리를 만들기 위한 강제 교체는 없다. 검정 원은 .12초 한 번 튕겨 안착(최대약3%), 수명 끝/피버 종료 전 마지막.24초에 실제 원·충돌 반경이 함께 축소되고 기존 만료 시점에 복귀한다. 일반 위협은 진입 때 기존대로 즉시 중지·풀 복귀하되, 공격/판정이 없는 몸체 표시만 .18초 축소한다. 원본Mesh/재질은 복사해 보존하고 레이저·동작컴포넌트·콜라이더는 복제하지 않는다. 일시정지 때 보류/취소·게임오버·Retry/Home·비활성화 때 정리한다.
육각은 기존3.5초 중 .11/1.59/3.18초에 .18초씩 표시값이1/3씩 빠르게 차고, .14초 한 번 탄성 후 정지한다. 세 번째는 약1.35배의 내부 반응/잠깐 눌림 후3.5초에 완충한다. 테두리·전체 실루엣·회전은 그대로/채워진 내부만 짧은 밝기 반응. 변형.25/예비.025/비행.06과 실제상태 전환 조건은 불변, 설정상 발사3.775/도달3.835초도 전후 동일(실제 프레임 측정 아님). 효과음 추가 없음.
**PASS** 정적41/순수 실제 NodeRhythmMath.NET161,907단언/참조컴파일108·12·2 오류0. 공식85 작성·컴파일(기존82+신규3), 공식실행·Unity컴파일/Shader·GPU·Physics/이번Play·모바일·실제 표시/저장·빌드·커밋·push·배포는 **NOT_RUN**. 일반 원형동작·입력/점수/피해/반사·생성량/수명·FeverState·육각공격 및 원형/육각/최종 파괴·이전Vector4수정은 보존한다. 씬·프리팹·기존meta/설정·패키지 저장 없음.
시작1,832파일 중1,815동일/허용17수정·3신규, 누락/범위밖변경/백업불일치0. main/HEAD8ceedbb·스테이징없음 유지. Before·검사·이번 차이: `Logs/node-rhythm-retire-20261026`. [값·변경 파일·검수 순서](NODE_RHYTHM_EXIT_20261026.md).
**다음 한 작업: 사용자 직접 Play — 검정 원을 건드리지 않고 등장/만료 관찰→줄어드는 원 접촉/빠른 통과→일반 노드가 남은 상태에서 피버 진입→육각3박자/기존발사→Pause·취소·Retry/Home. 이번 결과 확인 전 다음 단계/자동 Play·빌드/git/배포 금지.**

## 이력 — D-032 후속: 피버 첫 충돌 Vector4 범위 예외 수정 (2026-10-26)

상태: **USER_REPORTED_RUNTIME_FAIL → SOURCE_FIXED / 사용자 재검수 대기**. 사용자가 다른 항목은 검수하지 못했고, 검정 보너스와의 실제 접촉 때 `IndexOutOfRangeException: Invalid Vector4 index!`를 보고했다. 따라서 피버 충돌/VFX는 사용자 실패 보고, 나머지 D-032는 계속 미검수이며 승인으로 올리지 않는다.
확인된 원인: FeverBonusBurst.Initialize의 12각형 압축 shell을 기존3/4변 Polygon에 전달하면서 Vector4[4] 이상에 접근했다. 이전 정적·수치/참조컴파일은 실제 메시 생성 루틴을 실행하지 않아 잡지 못했다. 12각형은 중심 fan으로 나누고 각 삼각형에는 실제 바깥 변 거리1개만 전달한다. 내부 방사선은 AA 경계로 만들지 않으며, 기존 삼각/사각 파편 데이터는 수치상 동일하다. 공유 ImpactFlat.shader·강도/크기/수명/점수·생성값은 변경하지 않았다.
피버 노드는 Collect 중 예외가 나도 finally에서 풀로 복귀한다. 초기화에 실패해 소유 목록 등록 전이던 파괴 오브젝트는 정리 후 같은 예외를 다시 전파한다. 예외를 숨기거나 보상을 재시도하지 않는다.
**PASS** 실제 이전/현재 함수 본문+Unity 관리형 Vector3/Vector4의 격리.NET 검사: 이전 예외 동일 재현/수정후640경우·96,001단언 통과. 삼각/사각 데이터 동일성·12변 면적/내부 가림 없음·CW/CCW·회전/추가 인덱스 확인. **PASS** 참조컴파일107/12/2 오류0. 공식 회귀1개 추가(총82 작성·컴파일만). **NOT_RUN** Unity 컴파일/전체 Initialize native Mesh·Material/Physics·GPU·이번 Play·공식실행·빌드·git·배포. 순수 함수 검사를 Unity 화면 성공으로 취급하지 않는다.
보존/차이/검사: `Logs/fever-burst-vector-fix-20261026`의 Before/geometry-check.py/Geometry/result.json/Compile. [상세와 재검수](FEVER_STREAM_ALIGNMENT_20261026.md).
**다음 한 작업: 사용자가 기존 Play를 종료하고 컴파일 완료 뒤 새 훈련 라운드→피버에서 한 원 접촉/빠른 통과/연속 접촉을 재검수한다. 이미 예외로 멈춘 이전 런타임 객체를 정상 상태로 간주하지 않는다. 자동 Play·빌드·커밋·push·배포/다음 단계 금지 유지.**

## 이력 — D-032 피버 머리 정합·개별 지속 공급·파괴·배율·응축·배경 (2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_PURE_CHECKED / 수정 후 사용자 Unity·영상 검수 대기**. 최신 사용자40녹화/41문제 이미지 피드백이 D-031의 묶음 공급을 대체한다. 자동 Play/빌드/커밋·push·배포/Unity UI/씬 저장은 하지 않았다. D단계로 진행하지 않는다.
40영상19~21초의 머리와 검정 꼬리·노드·파편의 위아래 분리,23~26초의 배율 글자 깨짐을 실제 프레임으로 확인했다. 마스크에 미리 GPU 변환한 투영을 다시 넣던 경로를 논리 카메라 투영으로 수정했다. 이는 영상의 대칭 위치와 맞는 원인 후보이며 **수정 후 실제 GPU 해결 확인은 NOT_RUN**이다. 머리 이동/Box/일반 잔상은 유지, 피버 수집만 LateUpdate의 실제 이전→현재 머리 경로로 옮겼다. Trigger+경로는 동일 실행/removed 가드, 효과는 타격 당시 노드 원점/접촉점을 저장한다. 작은 접촉 왜곡은 본체·마스크·커서가 같은 함수/좌표를 공유하며 큰 회색 확장 고리는 제거했다.
배율은 두 TMP의 재질을 점수에서 함께 가져오던 경로 대신 이사만루 Bold/각 글꼴 아틀라스에 맞는 별도 재질로 연결하고 재활성화 때 재연결한다. ×1숨김/작은 ×2~4/자릿수·safe area/1회 펄스는 유지. 이전 오류의 정확한 런타임 재질 상태는 캡처하지 못했으므로 글자 오류 해결을 확정하지 않는다.
보너스는 .12초마다 개별1개/동시14/노드 외곽 간격.22/커서 추가여백.28, 넥서스·실제 HUD·가장자리 배제/모두 같은.205 반경이다. 처치 비의존/상한 또는 안전 공간 부족 때 대기/생성용 강제 삭제 없음. 수명2.8초·기본 처치점수1×현재배율·피버8초·상한4 불변. 기하 배치 실패가 없는 순수 공급 모델에서 빠른 수집 최대67기회(이전72 대비약-7%), 무수집42/동시최대14이며 실제 점수 예측/보장치가 아니다.
전용18파편의 독립 난수 채널/직선 감속·양옆 분포/접촉 압축을 사용하고 강도2.5·크기 범위·.48초 수명을 유지한다. 오래된 파편은 연속 타격 때 제한 감쇠하고 신규를 위해 통째로 지우지 않는다. 응축은 최대11.5% 시각 수축/밝기 집중→약63ms 해제, 진입총1.05초/바깥 선행·점선후행/HP·공격경계는 유지한다. 수축 여부와 무관하게 원래 본체 뒤로 선을 가린다. 일반 배경의 큰 색 경계 대비/회로 기본 대비.72와 제한적인 흐름 가속1.8·회복.26초를 연결, 피버는 흰 전면 유지/색 시계는 계속된다.
**PASS** 정적63/실제 순수4소스.NET34,512단언/참조컴파일 게임107·테스트12·Editor2 오류0. 공식81개 작성·컴파일(기존76+신규5), 실제 공식 실행/Unity·셰이더·GPU·Physics·이번 Play/음향/저장 동작/모바일·웹은 **NOT_RUN**. 일반 외형·등장·공격·반사·VFX·최종/입력 수치·점수/기록 코드와 씬·프리팹·기존meta·패키지/설정 해시 보존. 새 Flash Background/회로 재구축 전환은 후보만 기록/미구현.
시작1,831파일 중1,800동일/허용31수정·1신규문서, 누락·범위밖변경·백업불일치0. main/HEAD8ceedbb·스테이징없음 유지. Before/이번만의 차이/자료 근거: `Logs/fever-stream-alignment-20261026`. [원인·변경 파일·조절 위치·사용자 검수 순서](FEVER_STREAM_ALIGNMENT_20261026.md).
**다음 한 작업: 사용자 Unity Play·영상 검수 — 무수집 지속공급→느린접촉/빠른통과→머리·꼬리/실제 원/첫 파편 위치→연속 파괴→종료/배율→Pause·Retry·Home·HP0. 확인 전 다음 단계 금지.**

## 이력 — D-031 피버 충돌·HUD·흡수·배경·일반 등장 보완 (2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_PURE_CHECKED / 사용자 Unity 검수 대기**. 이번 요청이 D-030의 중앙 ×N/시작선/빈 트랙을 대체한다. 점수 오른쪽 ×2~4만, 0% 외곽 없음/충전된5호만, 검은5호 시간 소모를 연결했다. D로 진행하지 않았다.
판정 먼저 확인: 보너스 물리 루트의 DontSave 위험·시각이 남는 마지막.14초 조기 collider 해제·스텝 사이 sweep 부재를 수정했다. 이미 예약된 실제 Box 몸체 경로의 연속 교차/정지 겹침+Trigger가 같은 removed/실행ID 가드를 공유한다. DontSave 파편을 장면 검색에서 놓쳐 흰 합성에서 지우던 경로는 필드의 소유 목록/실제 renderer 전달로 교체했다. 실제 Physics/GPU 재현 성공은 아직 미확인이다.
링은 HP와 무관한 본체 원 뒤로 가리고 시각 본체만 최대7% 압축/발광한다. 점선 후행 흡수·느린 기본/제한 가속 유지. 상단 검은판/중앙 텍스트 RT를 제거하고 safe area/실제 글자폭/작은 배율·1회 펄스/별도 HUD 대비를 적용했다. 흰 세계는 불투명하게 전체출력, 둥근 전면의 합류와 종료 곡선 유입, 원래 리본 알파를 쓰는 검은 궤적·파편을 연결했다. 보너스는3개 그룹/간격/넥서스 배제,18조각/.014압축/.48정리·시각강도2.5/정지·흔들림 상한이다. 개수·주기·수명·점수/전투 정책은 유지한다.
일반 원형·육각은 기존 생성/공격 시계 안에서 .20초 등장·테두리 후행·한 번 안착. 완성 크기의 판정이 먼저 붙지 않고 장식 초과는 판정에 반영하지 않는다. 승인 일반 형상/공격/파괴·레일건·최종/입력·피해·반사/기록·×4는 보존했다. 살아 있는 기존 팔레트 배경의 큰 경계 흐름은 .16속도/.66혼합/.22굽음. 새 VisualPrototype.asset의4값과 기존 노드 Inspector Entrance Seconds에서 시험한다.
자료 경로는 실제 _incoming/references를 사용했다(요청 D:/renewal_CursorDash_incoming/references는 없음). 현재30영상/31·32문제이미지/기존06·07 표본 프레임을 실제 확인했으며 이번 구현 화면은 아니다. 사용자가 별도 배경 참고 영상은 없다고 정정했다.
**PASS** 정적62/실제 순수4소스.NET27,501단언/참조컴파일107-12-2 오류0. 공식76 작성·컴파일(68+8), 실제 공식 실행/Unity·셰이더·GPU·Physics/Play·모바일·오디오·기록 저장/빌드·웹·커밋·push·배포는 **NOT_RUN**. 기존 두 시각 테스트의 등장 시점 단언만 갱신했다. 네이티브 성공/시각 해결을 선언하지 않는다.
Before/이번 차이/근거: Logs/fever-contact-polish-20261026. main/HEAD8ceedbb·스테이징 없음 유지, 시작1,814파일 중1,781동일/허용33수정·15신규, 누락/범위밖변경/백업불일치0. [변경 원인·값·검수 순서](FEVER_CONTACT_POLISH_20261026.md).
**다음 한 작업: 사용자 직접 Play — 일반 등장→충전→흡수/전체 화면→실제 피버 충돌/파편/검은 궤적→종료/상단 배율→Pause·Retry·Home. 결과 확인 전 다음 단계 금지.**

## 이력 — 넥서스·흰 세계 피버·살아 있는 배경 보완 (D-030, 2026-10-26)

상태: **IMPLEMENTED_STATIC_AND_PURE_CHECKED / 사용자 Unity 시각 검수 대기**. 사용자 lastVersion.mp4/이전 넥서스 이미지와 기존06/07 영상을 구분해 실제 프레임을 확인했다. 사용자 영상에서 이전 C 게임/피버 진입·소모·색 복귀/×2가 보이지만 이번 D-030의 실행 증거는 아니다. D-029 진입 실패 이력을 현재 차단으로 재적용하지 않는다. D단계는 시작하지 않았다.

흰 배경/옅은 회로와 검은 보너스·파편·커서를 실제 렌더러 알파 마스크로 분리했다. 넥서스는 검은 수위·빈 부분의 짙은 명암/짧은 수위선·중앙 흰 ×N으로 읽히게 하며, 일반 모드에는 본체 외곽선을 보완한다. 실제 UI/HUD는 별도 카메라에 유지하고 피버 중 상단에만 고정 대비판을 둔다. 합성 순서는 넥서스→새 피버/중앙 배율→실제 커서→HUD이며 검은 넥서스와 겹친 피버 커서만 흰 가장자리로 구분한다.
하단 배율·글자 지우기·연속 원 닫기를 제거하고 고정 5개 원호 안의 연속 충전으로 교체했다. 바깥부터 순차 나선 흡수→점선 동반 흡수→응축/빠른 둥근 전면 확산→종료의 곡선 유입/색 복귀를 연결했다. **피버 중 검은 5원호가 다시 펼쳐져 남은 시간을 시계방향으로 지우는 표현은 임시 시안/최종 확정 아님**이다. 점수/충전량/×4/피격초기화/피버8초/일반 위협·보상·시간 규칙은 유지한다.

공게임즈 공식 TTF Bold/Medium을 원본 그대로 내장하고 공식 이용 조건/출처를 Assets/ThirdParty/Gonggames에 보관했다. 숫자/배율 Bold, 한글 안내 Medium. 기존 TMP 자산·타이틀 이미지/OS 폰트는 수정·설치하지 않았다. 구형 메뉴의 생존시간 표시를 점수 키로 연결하고 결과에 이번/최고 점수를 분리했다. 기존 기록 저장 코드는 그대로다.
사용자 목록8번이7번의 배경 보류를 대체한다. 게임판의 큰 남색/청록/보라 곡선 색 영역을 천천히 흐르게 했고 기존 회로/일반 피격 후처리는 보존했다. 배경 시계는 피버 중 이어가고 일시정지 때 멈춰 복귀 때 리셋하지 않는다. 기존 원형·육각 공격/외형/파괴·레일건·최종 파괴·입력/피해·반사·씬/프리팹/설정/기존meta는 보존했다.

검사 **PASS**: 정적47항목, 순수 실제 소스.NET11,289단언, 참조 컴파일 게임103/테스트11/Editor2 오류0, JS 문법, 공식 폰트 원본 해시/주요 한글·숫자·× 글리프. **NOT_RUN**: 공식68개 실행, Unity 실제 컴파일/셰이더/GPU·이번 화면·전투/오디오/모바일·빌드/웹·커밋·push·배포. 폰트 비교 PNG는 CPU 래스터이며 Unity 화면이 아니다. 자동 Play/Unity UI/포괄 저장·폐기 없음.
근거/Before/이번만의 차이는 `Logs/fever-white-world-20261026`. main/HEAD8ceedbb·스테이징 없음 유지. 사전1,779파일 중1,748개 동일/허용31개 수정·32개 신규이며 누락/예상 밖 변경/백업 불일치0이다. [변경 파일·임시값·검수 순서](NEXUS_WHITE_FEVER_20261026.md).
**다음 한 작업: 사용자가 Unity에서 중앙 배율/수위·5원호·흰 세계의 대비/커서 겹침·진입/종료·배경/기록을 검수한다. 이번 결과 승인 전 D로 진행하지 않는다.**

## 이력 — 피버 보너스 생성의 컴포넌트 충돌 수정 (D-029 후속, 2026-10-25)

상태: **USER_REPORTED_FAIL → 코드 수정·참조 컴파일 완료 / 사용자 재검수 대기**. 사용자가 Play 진입에서 `FeverBonusNode.Bind:12`의 SpriteRenderer/MeshFilter 충돌과 후속 NullReferenceException을 제공했다. 앞선 정적/순수 검사 통과는 실제 Unity 진입 성공을 뜻하지 않았으며, 실제 진입 실패로 기록한다.
원인은 보너스 루트의 SpriteRenderer와 같은 오브젝트에 MeshFilter/MeshRenderer를 추가한 생성 코드다. MeshFilter 추가가 실패해 반환된 null의 sharedMesh 접근에서 초기화가 중단됐다. 표시용 MeshFilter/MeshRenderer만 자식으로 옮기고 루트 Node/SpriteRenderer/충돌체·위치/스케일·실행 토큰/보상·수치는 유지했다. 기존 일반 노드/VFX/씬/프리팹/설정은 수정하지 않았다.
게임100/테스트11/Editor2 소스 참조 컴파일 오류0. 기존64개 유지+새 독립 EditMode 구성/풀 재사용 테스트1개를 작성·컴파일했으며 공식65개 실행 및 수정 후 Unity/GPU/Play는 **NOT_RUN**이다. 컴퓨터 UI/저장/폐기·빌드·커밋·배포 없음. 보존/이번만의 차이는 `Logs/fever-bonus-bind-fix-20261025`에 기록했다.
**다음 한 작업: 사용자가 기존 Play를 종료하고 컴파일 후 메인→훈련 재진입에서 같은 두 오류가 새로 발생하지 않는지 확인한 뒤 만충/보너스 생성·접촉을 검수한다. 실제 진입 성공 전 해결 확인으로 처리하지 않으며 D는 시작하지 않는다.**

## 이력 — 피버 C 전투·곡선 흑백 전환 (D-029, 2026-10-25)

상태: **C_IMPLEMENTED_STATIC_AND_PURE_RULES_CHECKED / 사용자 Unity 검수 2 대기**. 사용자가 B 동작을 확인하고 C를 승인했다. 게이지 외형 최종 승인은 아직 아니다. 이번 C는 기존 원형 VFX·육각 레일건·넥서스 최종 파괴를 재튜닝하지 않았다.

진입 때 기존 원형·육각/레이저를 무보상으로 풀 반환하고 일반 생성·피해·늦은 보상 통지를 막는다. 일반 패턴의 남은 대기는 전투 시계로 보존한다. 진입/피버/종료 동안 그 시계만 멈추며 기존 생존초는 계속 간다. 실제 소스에 별도 난이도 상승 곡선은 없어 새 곡선을 만들지 않았다.
비공격 흑백 보너스 풀은 실제 커서 본체 접촉만 1×현재배율로 지급한다. 잔상/만료/정리 보상과 재충전은 없다. 고정 소모 후 종료 완료 때만 x1→2→3→4→4, 피격은0·x1/누적점수 보존이다.

기존 점선의 회전 흡수/복귀와 넥서스 기준 5갈래 넓은 곡선 에너지의 흑백 확산/바깥→중심 색 복귀를 연결했다. 합성된 게임판을 입력으로 쓰고 기존 고정 HUD 카메라는 보존해 향후 움직이는 배경도 같은 경로로 처리한다. 피버 파편/국소 파동은 전용 경로, 전체 반응은 시간 묶음/상한으로 관리한다. 링 선/화살표/시작표시/배율 간격 및 시각 충전 보간을 조정했으며 실제 값/만충 판정은 모델 그대로다.

임시값: 닫기.22초(유지), 진입1.05/피버8/종료.95초, 최초18개/추가6개·.85초/풀36개/수명2.8초. 보너스 stop.012초·간격.18초, 화면 묶음.10초, 파편16개·.38초. [정확한 수치·파일·5~10분 검수](FEVER_STAGE_C_20261025.md).

**PASS**: 정적48항목, 실제 순수 FeverState+FeverFlowMath .NET8,274단언, 참조 컴파일 게임100/테스트11/Editor2 오류0, 개발도구JS 문법. **NOT_RUN**: 공식64개 실행/Unity 실제 컴파일·셰이더/GPU/C 화면·입력·오디오/Play/빌드/웹·모바일/커밋·푸시·배포. 공식 테스트는 B56+순수5+전투3을 작성·컴파일했으며 실행 PASS로 집계하지 않는다.
참고 영상06/07을 진입·유지·종료 구간으로 재열람했다. 이는 C 게임 화면 근거가 아니다. 비Play GPU 미리보기용 메뉴도 작성·참조 컴파일했지만, Unity 조작이 사용자 입력으로 중단되어 실행하지 않았다. 사용자가 현재 PC 이용이 불가하다고 알려 파일 검사로 마무리했으며 추가 UI 조작은 하지 않았다.

사전1,758파일/Before와 이번만의 delta·허용 차이 대조는 `Logs/fever-c-20261025`. 기존 main/HEAD8ceedbb·사용자 작업·씬/프리팹/기존meta/원화/설정/패키지/레퍼런스는 보존한다. 씬·에셋 저장/폐기·TMP 초기화·새 설치/연결/전역 변경 없음. 실제 메모리 dirty/저장값을 재확인했다고 주장하지 않는다.
**다음 한 작업: 사용자가 Unity 훈련에서 한 주기의 연결감·명암/보너스 통과·시간 정지/복귀를 검수한다. C 승인 전 D단계나 배경 개편을 시작하지 않는다.**

## 이력 — 점수·넥서스 통합 피버 A/B 구현 (D-028, 2026-10-25)

상태: **A/B_IMPLEMENTED_STATIC_AND_PURE_RULES_CHECKED / 사용자 Unity 검수 1 대기**. Fever_System_v1의00/08과4그림/2영상의 역할을 실제 확인했다. D-027은 로컬 구현 종료·기존 검수 대기였으며 이번에 재튜닝하지 않았다.
상단/결과를 정수 점수로 바꾸고 원형 저지·육각 반환 파괴당1×배율을 실행 토큰으로1회 지급한다. 반사/넥서스 도달/정리에는 보상 없음. 새 최고점수 키CursorDash_BestPoints_v1_<map>를 분리했고 기존 생존초/기록/프리셋은 보존한다. 훈련/Dev/내부검수는 기록 제외다.
정상 충전/유예 후 감소/피격0·x1/만충 닫기/진입/고정소모/종료·배율상승/취소·정지를 구현했다. 기존 HP/점선은 유지하고 바깥 정지 장식만 같은 게임판 중심의 게이지로 교체한다. 하단xN 마스킹/시계방향 소모/시작 | 복원을 연결했다. **최신 사용자 결정은 x4 상한**: x4 이후 정상 피버도x4로 반복한다.
정책1~3(일반적 정지·기존위협 무보상 정리/재충전없음/난이도시간 정지)은 채택됐다. 재충전없음만 B모델에 반영했고, 적/난이도·보너스/곡선 흑백·점선흡수/회수는 C로 보류한다. **B에서는 기존 일반적·패턴이 그대로 작동**한다.
검사 PASS: 정적36항목/실제 순수FeverState 소스 독립.NET3032단언/C#참조컴파일94-10-1 오류0/개발도구JS문법. **NOT_RUN**: Unity/GPU/실제처치·저장/공식56실행/Play·WebGL빌드/커밋·푸시·배포. 계산도식은 실제 화면이 아니다.
사전1745파일/기존main8ceedbb·사용자 변경·미추적 보존. 씬/프리팹/기존meta/프로젝트설정/패키지 새 차이0. D-027 VFX/발사수치·입력/HP/반사 보존. 근거/Before/이번delta는 `Logs/fever-b-20261025`. [파일·규칙·수치·5~10분 검수/되돌리기](FEVER_STAGE_B_20261025.md).
**다음 한 작업: 사용자가 Unity 훈련에서 점수·링·x4 반복·피격/자연감소·정지/Retry/Home을 검수한다. B 승인 및 다음 요청 전 C를 시작하지 않는다.**

## 이력 — 원형 개별 파편·넥서스 즉각 분리·육각 빠른 비행 (D-027, 2026-10-25)

상태: **IMPLEMENTED_STATIC_CHECKED / 수정 후 사용자 Unity 검수 대기**. 사용자 제공 현재 영상3개를 실제 MP4 디코딩 프레임으로 확인하고 A(커서→원형) 파편, 넥서스 최종 시계, 육각 발사/도달 구간만 로컬 수정했다. 영상은 목표 레퍼런스가 아니다.
원형의 두 큰 판을 제거하고 불규칙12개/기본.34초·빠른 확산 후 감속·늦은 축소/소멸로 변경했다. A/B화면반응·승인 B파괴·일반C/D·승인 외형/원형.15/.05/.20/.60·입력/피해/점수/잔상수명은 보존했다. 최종 방향은 사용자 승인한 D-026 그대로이며 .016초 분리→첫.05초2.2배→.16초.25배→정리, 결과.64초 유지다.
육각 준비3.5/변형.25 유지, 예비.08→.025초/비행.25→.06초/발사 순간 반동.08초/도달 후 무해한 선.06초. 명목 발사3.83→3.775/외곽도달4.08→3.835초다. 반환.06/전체 방어경로/피해1회는 유지하며 풀 취소·도달 플래그를 분리했다. 실제 시각은 수동창에서 읽을 수 있다.
**PASS**: 정적39항목, 원형32seed/전체경로24방향×4프레임간격 수치모델, C#참조컴파일90/9/1 오류0. **NOT_RUN**: Unity/GPU/Play/공식49개 실행·오디오·WebGL/웹/배포. 모델과 참조 컴파일을 실제 플레이 성공으로 표시하지 않는다.
사전1734파일/Before와 이번만의delta·보존은 `Logs/impact-rail-local-20261025`. main/HEAD8ceedbb·기존작업/.meta/씬/설정/패키지·기록/프리셋 보존. Unity 창·저장/폐기·Play·빌드·커밋·푸시·배포 없음. 공개 circlefx-20261025-60e4c4e52c0d는 이전 D-026이며 이번 수정은 포함하지 않는다.
[변경8파일·시간표·실행/미실행·Unity 절차](IMPACT_RAIL_LOCAL_20261025.md).
**다음 한 작업: 사용자가 Unity Cyberpunk 훈련에서 여러 방향 A/빠른 잔상방어 B/최종 C·D 및 Retry/Home을 검수한다.** 이번 로컬 수정에서 멈추며 추가 조정/빌드·커밋·배포는 새 요청을 기다린다.

## 이력 — 원형 새 통과 폭발·육각 기준 화면 반응·최종 방향 반전 배포 (D-026, 2026-10-25)

상태: **DEPLOYED_PUBLIC_LOADING_VERIFIED / 전투·시각 사용자 검수 대기**. [공개 게임](https://edan2251.github.io/renewal_CursorDash/). buildId **circlefx-20261025-60e4c4e52c0d**, gh-pages **7ead4b3fd6fccd9e44b7a796eda121ea54ec0db3**. 기존 main8ceedbb와 사용자 작업은 유지했고 별도 기존 배포 checkout의 웹 산출물만 커밋·정상push했다.
원형 A는 옛 시트 재생을 제거하고 처음부터 노드보다 넓은 단색 폭발2덩어리/.065초 정리·.035초 접촉섬광·진행/양옆 파편·빈 통과축을 사용한다. 실제 커서 입력/위치/물리는 바꾸지 않는다. 원형의 화면11기본값과 후처리 종류를 승인 B에 맞춰 .075초 stop/.18월드·.25초·24Hz shake/.05·2.2·.5초 wave/노출.65로 정렬하고 별도 배경 밝기를 겹치지 않는다. **B 승인 파편/수치/화면 코드·노드 외형/발사/피해·일반 C/D는 보존**.
최종 방향은 사용자 추가 답변 **“지그재그 쪽…글의 방향 지시 변경”, “지금…반대방향”**에 따라 현재 -incoming을 +incoming으로 반전했다. 첨부 예시 아래왼쪽 진입→새 주 분출 위오른쪽이다. 초기 글의 ‘진입 반대’로 다시 해석하지 않는다. 최종 .05초 압축/.20초·.25배 slow/.64초 결과 리듬은 그대로다.
검사: 정적30항목 PASS, 별도 참조 컴파일90/9/1 오류0, Editor에서 프로필11필드 일치/방향함수12방향 확인. **빌드 Succeeded/errors0/warnings2**,79,850,779bytes. 경고는 변경하지 않은 NexusGameboard의 gradient loop2건이다. 로컬19파일 전체해시/공개21파일HTTP200·WASM MIME/공개텍스트6개 커밋바이트/실제 공개메인·설정·JSON 새buildId·161키·.15/.20/.60·A/B값 일치/Console warn-error0 PASS. Pages40134356035 success/built/commit 일치. **자동 Play·공식48개 실행·전투 시각·실제 모바일/입력·오디오 검수는 NOT_RUN**.
사전1731파일/Before·이번만의 source delta·빌드/배포 로그는 `Logs/circle-punch-release-20261025`. 최종 Cyberpunk clean/Play·compile off/timeScale1, 기존 저장7키 동일, TMP imported4개 전후 dirty 동일. 씬/프리팹/원화/.meta/설정/패키지 보존. BuildIdentity.txt는 새 릴리스ID로 갱신했고 이전 바이트를 백업했다. [수치 비교·방향 결정·변경파일·Unity 검수/배포 근거](CIRCLE_PUNCH_RELEASE_20261025.md).
**다음 한 작업: 사용자가 Unity에서 새 원형의 ‘폭발을 뚫는’ 가독성/육각과 화면리듬 비교/여러 방향 최종 피격·Retry/Home을 검수한다.** 이번 구현·배포 종료. 추가 튜닝/다음 기능을 자동 진행하지 않는다.


## 이력 — 사건 A/B/C/D 분리·커서 재수정·넥서스 최종 파괴 (D-025, 2026-10-25)

상태: **IMPLEMENTED_STATIC_CHECKED / 수정 후 사용자 Unity 검수 대기**. D-024 커서 가림은 **USER_REPORTED_FAIL**이며 해결 확인으로 처리하지 않는다. main 월드 뒤에 그리는 넥서스 합성이 Sprite sortingOrder를 덮는 구조를 확인했고, 추정 텍스처 사각형 대신 실제 CursorVisual 렌더러를 투명RT에 렌더해 **넥서스 다음/HUD·설정 이전**에 합성하도록 바꿨다. 사용자 실패 프레임의 원본UI 재표시/packed 분기 여부는 Play 종료·실시간 도구 부재로 미확인이다.
A는 실제 옛 시트/클립/Controller(8프레임·12fps×1.5=약.444초)를 재사용해 원형 전용 방향 파편과 결합했다. **B 승인 육각 반환 파괴는 소스/수치/타이밍 보존**. C는 기존 화면 충격 수치를 유지하며 전용22조각을 **사용자 확정인 진입 반대쪽 넓은 분출**로 변경, D는18조각의 레이저 접촉점1회 효과로 분리했다. 바깥 HpFrame 회전은 완전히 끄고 안쪽/노드 회전은 보존했다.
최종 일격은 일반 C/D와 옛 coreDeathAnimation을 겹치지 않고, .05초 압축/섬광→12본체셀+24접촉칩의 전용 breakup→.20초 동안.25배 연출 시계→정리 후.64초에 결과로 연결한다. 결과 시작은 이전.45초보다.19초 늦다. 실제 HP/피해/공격 경계·사망/점수/노드 규칙은 유지, timeScale은 종료 시1로 정리하고 Retry/Home에서 남은 연출/결과 예약을 취소한다. 공통 타격감 일괄 강화 없음.
정적42항목 PASS, 별도 C# 참조 컴파일 게임90/테스트9/Editor창1파일 오류0. **공식48개 실행·Unity 셰이더/GPU/Play/최종 화면·입력·오디오·빌드/웹은 NOT_RUN**. 신규5개/기존3개 검증 수정 및 최종 결과 대기2곳 조정만 작성했고 실행하지 않았다. 이전43/35PASS를 이번 성공으로 집계하지 않았다. [사건별 변경·실제 원본 시트·커서 경로·Unity 검수표](EVENT_VFX_20261025.md).
사전1722파일/기존 사용자 작업·씬/프리팹/원화/기존.meta/설정/패키지·main/HEAD8ceedbb 보존 근거는 `Logs/event-vfx-20261025/Before`, `before.json`, `preservation-final.json`이다. 새 C/D 수치는 코드의 분리 프로필이며 기존161키는 유지한다. 기존 nexusDamage 파편키는 수동 진단에만 적용됨을 도구에 표시했다. UI/Unity 상태를 저장·폐기/조작하지 않았다.
**다음 한 작업: 사용자가 Cyberpunk 훈련에서 최종 커서/HUD 순서 → A → 승인 B 회귀 → C/D 접촉 → 최종 C/D → Retry/Home을 검수한다.** 이번 구현을 종료하고 다음 공통 튜닝·빌드·배포를 자동 시작하지 않는다.


## 이력 — 커서 앞 표시·육각 예비동작·넥서스 리듬·원형 전용 VFX (D-024, 2026-10-25)

상태: **IMPLEMENTED_STATIC_CHECKED / 사용자 Unity 검수 대기**. 승인된 노드 형상과 **육각 파괴 연출(USER_APPROVED)**을 보존했다. 둘째 육각 테두리만 어두운 노랑(.82RGB)으로 바꾸고, 변형 완료 후 **반동.05+멈칫.03=.08초**를 추가했다. 기본 명목 발사3.75→3.83초, 준비3.5/변형.25/발사 후 도달.25/반사.06은 유지한다. 예비동작은 Update 상태로 처리해 Reset/비활성화 후 늦은 발사가 없다.
커서는 기존 Sprite의 투영/색을 사용해 넥서스가 덮은 부분만 앞에 합성한다. 위치/콜라이더/입력은 그대로이며 HUD/설정창은 여전히 위다. 넥서스는 Canvas를 배치/참조 원본으로 유지하고 실제3이미지는 기존 게임판 후처리 경로에 표시하는 의도된 구조다. 소스 씬 UI는 ScreenSpaceCamera/Main Camera/정렬0, 실행 코드에서는 고정 UI 카메라에 연결하고3이미지만 별도 합성한다. 실제 실행 상태는 수동창에서 확인한다.
가장 바깥 HpFrame만 30/45/60도 회전(.24/.28/.30초)과 휴지(.22/.34/.16초)의1.54초 결정적 리듬으로 바꿨다. 기존 방향-1 유지, 평균87.66도/초로 기존 저장값90도/초보다 총 회전량을 늘리지 않았다. HpCentral/노드 Rotator는 유지한다.
원형은 전용 CircularBreakVfx로 분리해 .014초 압축/약.030초 잔상·.035초 접촉 섬광, 앞쪽 주 파편2개/불규칙 작은 파편/빠른 지수 감속을 적용했다. 기본 개수8·기존 수명/색/옵션을 재사용하고 최대12개다. 승인 육각 ImpactFragments/셰이더·공통 셰이크/왜곡·기본값은 바꾸지 않았다.
정적 보존·알파 합성/동작·감속 모델 PASS, 별도 C# 참조 컴파일 게임88파일/테스트8파일/수동창1파일 오류0. **Unity/GPU·공식43개 실행·Play·실제 화면·빌드/웹은 NOT_RUN**. 기존 결과를 재사용하지 않았다. 이 세션에 Unity MCP 읽기 도구가 없어 실시간 Inspector/Console도 조회하지 않았다. [여섯 항목 결과·렌더 설명·정확한 Unity 순서](TEST_POLISH_20261025.md).
사전1715파일/HEAD/허용 차이 대조는 `Logs/test-polish-20261025/preservation-final.json`, 백업은 `Before/`. main/HEAD8ceedbb·기존 사용자 작업·씬/프리팹/기존.meta/원화/설정/패키지는 보존했다. 자동 Play/테스트/씬 저장/빌드/커밋/푸시/배포 없음.
**다음 한 작업: 사용자가 Unity 훈련에서 커서 겹침·육각 예비 취소/발사·넥서스 리듬·원형 VFX와 승인 육각 파괴 보존을 검수한다.** 다음 구현/공통 효과 튜닝을 자동 시작하지 않는다.

## 이력 — 노드 외형 승인 / 옅은 노랑 한 겹·넥서스 게임판 연결 (D-023, 2026-10-25)

상태: **IMPLEMENTED_STATIC_CHECKED / 사용자 Unity 검수 대기**. 사용자가 원형·육각 현재 형태/동작을 승인했다. 육각은 한 겹 기존 노랑/다른 겹 흰색18% 혼합만 변경했다. 외형 좌표·두께·회전·충전·변형·발사는 유지한다. 공통 타격감은 **미승인**이며 원형/육각 파괴 효과의 추가 튜닝은 하지 않았다.
넥서스 `UI/HpBar`, `HpFrame`, `HpCentral`의 기존 이미지3장·회전·색/재질·원래 순서를 유지해 게임판 효과에 합성한다. 원본 RectTransform은 옮기지 않으며, 최초 확정된 기존 공격 중심/반경에 좌표를 정렬해 Canvas 재배치 시 표시와 판정의 이탈을 방지한다. 기존 배경 위/고정 HUD 아래에서 게임판과 같은 카메라 흔들림·왜곡·노출을 받는다. 공통 셰이더 식을 추출해 재사용했으며 기존 효과 수치/계산식은 유지했다.
수위는 실제 남은HP를 **즉시 반영**, 피격 감소 순간에만 최대.015로컬/.12초의 단조 감소 눌림 후 안정한다. 평상시 사인파·느린 보간·중첩 큐는 제거했다. HP0은 즉시 빈 수위이며 HP/피해/충돌/사망/결과/재시도 규칙은 유지한다. 기존161키/저장 프리셋은 보존하고 미사용 보간/물결 속도 키는 호환용으로 남겼다.
정적 식/좌표/단발·연속 모델 PASS. 별도 C# 참조 컴파일 게임86파일/테스트7파일/수동검수창1파일 오류0. **Unity 셰이더·공식39개 실행·Play·실제 화면·입력·빌드/웹은 NOT_RUN**. 검수창도 Codex가 열거나 실행하지 않았다. [변경 파일·수치·Unity 검수 절차](NEXUS_PRESENTATION_20261025.md).
사전1702파일/HEAD/허용 변경 대조는 `Cursor-Dash-master/Logs/nexus-presentation-20261025/preservation-final.json`, 백업은 `Before/`에 있다. 승인 노드 형상/공격 코드·원화·씬·프리팹·기존.meta·설정/패키지·기존 사용자 작업을 보존했다. 자동 Play/씬 저장/빌드/커밋/푸시/배포 없음. 이전 웹 미리보기는 이번 코드가 아니다.
**다음 한 작업: 사용자가 Unity 훈련에서 넥서스 최대·중간·낮음/단발·연속 피격/0·재시도와 HUD/공격경계를 검수한다.** 공통 타격감·다음 기능을 자동 시작하지 않는다.

## 이력 — 원형 외형 승인 / 육각 A 외형 복원 (D-022, 2026-10-25)

상태: **HEX_IMPLEMENTED_STATIC_CHECKED / 사용자 Unity 외형·동작 검수 대기**. 사용자 직접 **원형 외형만 승인(USER_APPROVED)**했으며 해당 코드/리소스는 그대로 보존한다. 타격감은 **미승인·개선 대기**로 유지하고 이번에는 수치 변경이나 육각 전용 확장을 하지 않았다. 넥서스도 변경하지 않았다.
육각은 실제 A 원본의 두 겹×각6개 끊어진 꼭짓점 윤곽을 복원했다. 노랑#FFD466을 기준으로 두 겹의 구분을 위한 같은 색상/채도의 명도차(두 번째 .82배)만 적용했다. 기존 Outside1/2 Transform과 Rotator(-/+60도/.4초)를 그대로 따라 반대 방향으로 회전한다. 본체 기준 반경.555349/외곽선.071768/충전비1.014927로 A 비율을 복원하고 기존 최종 반경.8/짧은 변.18의 여섯 꼭짓점 변형으로 이어진다. 기존3.5/.25/.25/.06초·발사 방향·빔/반사/피해·뒤→앞 배출은 유지했다.
정적12윤곽/250꼭짓점·삼각분할·101단계 볼록6각형/피스톤 면적 검사 PASS. 별도 C# 참조 컴파일 게임85파일/테스트6파일 오류0. **Unity 셰이더/공식37개 실행/Play/시각/빌드/웹은 NOT_RUN**. 실제 Unity 화면이라고 제시한 자료는 없다. [변경 파일·정적 비교·Unity 검수](HEXAGON_ORIGINAL_A_20261025.md).
보존 근거 `Cursor-Dash-master/Logs/hex-originalA-20261025/before.json`, `Before/`, `preservation-final.json`. main/HEAD8ceedbb·사전1694파일 보존 대조. 원형 전용 파일·타격감 전체 파일·넥서스/StageManager·씬/프리팹/기존.meta/원화/설정/패키지는 이번 새 차이0이다. Unity 창/미저장 상태를 조작하거나 저장하지 않았다. 자동 Play·빌드·커밋·푸시·배포 없음.
**다음 한 작업: 사용자가 Unity에서 육각의 두 겹 역회전·충전 비율과 기존 변형/발사/배출/재사용을 검수한다.** 타격감 개선·넥서스 작업을 자동 시작하지 않는다.

## 이력 — 원형 A 외형·공통 중심·기존 배경 타격감 구현 (D-021, 2026-10-25)

상태: **IMPLEMENTED_STATIC_CHECKED / 사용자 Unity Play·시각 검수 대기**. 사용자 직접 승인으로 원형만 수정했다. 실제 A PNG의 **다섯 화살촉 원호**, 본체/충전의 비율과 보라 명도차를 별도 원형 Mesh로 재현했다. 넓은 블러 대신 경계 AA를 사용한다. 기존 D-020의 “네 원호”와 바운딩 박스 중심 해석은 정정한다. 실제 원호 중심(원본 좌상단 기준100,96.5px)은 기존 커스텀 피벗과 일치하며, 본체/충전의 미세 중심 오차만 공통 로컬0으로 정렬했다.
추가 WorldCircuitBackdrop Mesh 자동 생성을 제거하고 **기존 RemakeHUD/Background_Flash 원본 이미지/위치/alpha87**을 카메라에 합성한다. 원형 접촉점 중심 렌즈 휨과 .25초 공간 마스크 밝기 응답,2초 실시간 렌즈 복귀를 연결했다. 원형 .15/.05/.20초/.60배·공격 판정/피해·원형 돌진 커서 끝 모양은 유지한다. 육각·넥서스 코드/프리팹/씬은 새로 수정하지 않았다. 공유 후처리의 기존 육각 분기와 수치는 보존했다.
정적 도형/삼각분할/중심/렌즈 연속성 PASS. 별도 C# 참조 컴파일(게임83파일/테스트5파일) 오류0. **Unity 셰이더 컴파일·공식36개 실행·Play·실제 화면·빌드·웹은 NOT_RUN**. 이전35PASS는 이번 결과가 아니다. [구현 파일·수치·검수 절차](CIRCLE_ORIGINAL_A_20261025.md), [정적 비교 그림](evidence/circle-originalA-20261025/original-vs-code-geometry.png). 그림은 Unity 캡처가 아니다.
보존 기준/로그: `Cursor-Dash-master/Logs/circle-originalA-20261025/Before`, `before.json`, `preservation-final.json`. main/HEAD8ceedbb와 기존 사용자 변경·미추적을 유지한다. 씬/기존.meta/원본 PNG/설정/패키지 저장, Unity 조작, Play/빌드/커밋/푸시/배포는 하지 않았다. 기존8879/8880·공개 웹은 이번 코드가 아니다.
**다음 한 작업: 사용자가 Unity에서 원형 충전 외형·중심과 파괴 한 번의 배경 휨/섬광을 검수한다.** 승인 없이 육각 복원·넥서스 이동·추가 조정을 시작하지 않는다.

<!-- original-wave-review:start -->
## 이력 — 원본 노드 복원·WaveGame 비교 분석 완료 (D-020, 2026-10-25)

상태: **ANALYSIS_AND_PLAN_COMPLETE / 구현 미실행**. 사용자 최신 요청에 따라 실제 A 원본 PNG·HEAD 프리팹 GUID·씬 참조20개·B 옛 시트·충전/회전 코드·클립을 대조했다. 원본 녹화4개×12프레임과 참고영상40프레임을 새로 열람했다. 실제 Unity 실행 캡처가 아닌 제공 영상/에셋 합성임을 구분한다.
사용자 확정: **A의 형태·비율 복원 + 육각 노란색 유지**, 원형 본체/충전/회전의 중심 오차 보정. Outside 피벗(.526316,.486702)과 반알파 윤곽 중심 차이를 확인했으며 정확한 원호 중심 보정은 후속 구현 항목이다. 원형 .15/.05/.20초/.60배와 육각6꼭짓점·방향·중앙충전·뒤→앞배출은 유지한다. 이번에는 게임/씬/.meta를 수정하지 않았다.
WaveGame6000.5.7f1/URP17.6/Renderer2D를 읽기 전용으로 추적했다. 실제 씬은 흔들림.35초/50/20,왜곡2초,Lens-.75+색수차1이다. 최초 접촉은.05초정지+타격음,clip.25 정산 이벤트에서별도셰이크/왜곡이며 Controller speed.9다. weight1→Start0→득점.8+.03n→OutCirc0의 코드 변경을 확인했으나 실행 중 Inspector 실측은 NOT_RUN. center overrideOff는 실제 렌더 중심 추가 확인 항목이다.
핵심 차이: 원본 회로 `RemakeHUD/Background_Flash`는Overlay/alpha87이며현재CameraFlash는별도FlashImage를참조한다. 추가회로Mesh보다기존그림을게임판후처리에연결하는안이우선이다. 넥서스는본체/체력수위를게임판에,점수/설정/조작은HUD에두는구조안을기록했다. Canvas 사용 여부와 게임 대상의 역할을 구분한다.
[원본 대비 차이·실제 호출/수치·UI분류·원형 한 개 최소 수정안](ORIGINAL_NODES_WAVE_REVIEW_20261025.md). 근거 `Cursor-Dash-master/Logs/original-wave-review-20261025`. 신규Unity실행/Play/컴파일/테스트/빌드/저장값변경/커밋/푸시/배포는 없다. 원본A 합성·B/영상프레임·문서/진단파일만생성했다. 레퍼런스443파일/기존Cursor1672파일보존은preservation-final.json을따른다.
**다음 한 작업: 사용자가 최소 수정안을 검토한 뒤, 원형 기본 외형·중심과 파괴 한 번의 효과 연결을 구현할 범위를 확정한다.** 이후 Play 검수는 사용자가 Unity에서 직접 수행하며 컴퓨터 사용 전 대상과 목적을 먼저 알린다. 분석에서 구현으로 자동 진행하지 않는다.
<!-- original-wave-review:end -->


<!-- feedback2:start -->
## 최신 작업 — 육각 노란색·파편 크기·중앙점 제거·전체 출렁임 (D-019, 2026-10-25 완료)

상태: **IMPLEMENTED_EDITOR_AND_LOCAL_WEB_VERIFIED / 사용자 시각·실기기 검수 대기 / 이번 구현 종료**. 사용자 후속 요청의 노란 육각·중앙점0·작은 방향 파편·타격점 중심 렌즈 킥/전파 파동/배경 밝기 응답을 연결했다. 원형 .15/.05/.20초/.60배와 육각 전투·반환 .06초는 유지했다.
이전 실제 WebGL에서 원형 파편 크기가 의도 .05 대신1월드로 전달되는20배 오류를 재현·수정했다. 크기 상한/AA/축소도 적용했다. 새 시각 수치는 임시이며 타격감 만족도를 사용자 확인으로 대신하지 않는다.
공식 **단일 전체 실행35 PASS / 0 FAIL / 0 SKIP**(기존32+신규3). 새 JSON/XML의35개 이름·결과와 완료 로그/Editor 종료 상태를 교차 확인했다. 실제 배경 GPU 검증은 밝아진114,132픽셀/평균1.77185559배/복귀 평균오차0이다. 전체 프로젝트 DOTween 문제 해결을 뜻하지 않는다.
새 로컬 **[시안8880](http://127.0.0.1:8880/)** / buildId **nodefx-20261025-565495e82312**. Succeeded/errors0/warnings0,79,685,334bytes. 빌드 입력1346개+identity 해시 일치/실행19파일HTTP200·동일바이트/WASM MIME 확인. 이전8879와 공개CP14는 보존했다.
실제 웹 PASS: 훈련/Dev, 기본161키·.05/.15/.20/.60/중앙점0,50키 시각 JSON 가져오기,노란 육각 충전→변형→반사 파괴/배경 파동·복귀,원형 접촉/작은 파편,변경 보고서·요청/적용대기 표시,390×844 가로넘침0. 최종 탭 Console warn/error0건. 내부 생성/잔상 재현이며 실제 새 마우스 이동·휴대폰 터치·오디오 실청·장시간 성능은 NOT_RUN. 클립보드는 이번에 다시 읽지 않았다.
보존: 기존1655파일 누락0,main/HEAD8ceedbb 유지,고정 출력13개와 기존 빌드 결과는 새 결과 보관 후 사전 백업 바이트로 복원했다. 사용자가 승인한 Cyberpunk 한 씬 저장본 SHA8404f908…631af0을 기준으로 유지한다. 그 이후 씬/프리팹/설정/패키지/기존.meta 새 차이0. 최종 Cyberpunk clean/Play·compile·pauseoff/timeScale1,기존 저장7키 일치. Assets dirty는 D-014 imported4개만이다.
[전후 실제 화면·변경 파일·검증·수치·남은 항목](FEEDBACK_REVISION_20261024.md), [강한 시각50키 프리셋](examples/feedback2-strong-visual.json), [실제 변경 보고서](examples/feedback2-strong-report.txt). 근거/백업 `Cursor-Dash-master/Logs/hitfeel2-20261024-231337`.
**다음 한 작업: 사용자와 앞으로의 개발 방식·작업 단위·시각 검수/종료 기준을 논의한다.** 사용자의2026-10-25 요청을 반영했으며 새 방식은 아직 결정하지 않았다. 추가 기능/수치 수정·커밋/푸시/공개 배포는 자동 진행하지 않는다.
<!-- feedback2:end -->

<!-- node-graphics:start -->
## 최신 작업 — 노드 그래픽·방향 파괴·강렬한 타격감 (D-018, 2026-10-24)

상태: **IMPLEMENTED_EDITOR_AND_LOCAL_WEB_VERIFIED / 사용자 시각·실기기 검수 대기**. 사용자 Esc 중단 후 “작업 이어가주세요”에 따라 재개해 구현·검증을 완료했다. 아래 CP14 공개 배포/완료는 이전 버전 이력이다. 이번 변경은 공개 배포하지 않았다.

승인 원문: `_incoming/references/00_CursorDash_Node_Graphics_Hitfeel_Instructions.txt`. 시트3장과 영상5개(타임스탬프12프레임씩)를 실제 열람했다. 프레임 추출은 오디오 청취·정확한 시간 분석·연속 재생과 구분한다.
원형 .15/.05/.20초와 .60배, 육각3.5/.25/.25/.06초의 저장값을 유지한다. 절차적 단색 도형, 여섯 꼭짓점 변형 육각/중앙 코어/피스톤 소모, 입사 방향 파괴, 성공 전용 넓은 왜곡/방향 셰이크를 연결했다. 비교 기준과 강렬한 시안은 별도 프리셋이다. 외형·타격감 사용자 승인은 아직 없다.

공식 검증 항목별 최신 **32 PASS(기존27+신규5)**. 단일32개 올패스 실행이 아니라 전체 Run-03(31PASS/1FAIL)과 실패/영향 항목 Run-04(3PASS),05(1PASS),06(2PASS)의 최신 집계다. 테스트/호환 목록/셰이더 경고·반경 잘림 보완의 실패 이력도 유지한다. 기존 MCP 호출 도구가 이 세션에 제공되지 않아 기존 Editor의 정식 TestRunner 메뉴를 사용했고 거부된 테스트 우회는 없다.
최종 로컬 buildId **`nodefx-20261024-a4818b5046e2`**, **Succeeded/errors0/warnings0**,79,632,633bytes.120개 입력 해시 일치/실행19파일HTTP200. [같은 PC 로컬 시안](http://127.0.0.1:8879/)은 훈련·Dev·두 시안·대표 외곽선 변경·157키/.15/.20/.60·46키 가져오기·프리셋 새로고침 보존·한국어 보고서/전체 선택 PASS, Console warn/error0건이다. **후속 클립보드 비교 PASS(줄바꿈 정규화)**: 사용자 “보고서 일치 검사 허용” 및 조작 중지 응답 후 화면 보고서를 다시 복사해 Windows에서 로컬 비교했다(UTC2026-10-24T13:54:14Z). LF/CRLF만 다르며 정규화한 문자열이 일치한다. 클립보드 내용은 출력/저장하지 않았다. 이전 자동 승인 검토 거부/BLOCKED 이력은 유지하며, 이번 새 명시 승인으로 정상 요청·허용된 비교만 수행했다. 근거 `Logs/node-graphics-20261024-192424/Clipboard-followup/comparison.json`. 게임 파일/수치 변경·테스트/빌드 재실행은 없다.
Editor 동일 조건 전후 GIF3개, 최종 웹 연속 캡처/GIF와390×844 화면을 실제 생성·열람했다. 보조 내부 전투 재현/공식 검증이며 이번 실제 마우스 이동·휴대폰 터치/오디오 실청/장시간 성능은 NOT_RUN이다. 외형·타격감을 USER_VERIFIED로 승격하지 않는다.
main/HEAD8ceedbb와 기존 변경20개/미추적294개 보존,467개 보호 파일 누락0. 기존 씬/프리팹/설정/이미지/.meta 새 차이0. 고정 출력13개·기존 빌드 결과는 새 결과 보관 후 원래 바이트로 복원했다. 시작 후 생긴 `_Recovery/0.unity`와.meta 등3개는 원인 미확정·현재 Cyberpunk와 내용 같음으로 보존했다. 최종 Cyberpunk clean, Play/compile/pauseoff,timeScale1; D-014 imported4개 dirty만 유지. 빌드 전후 저장7키 일치. 과거 DOTween26건의 전역 해결을 주장하지 않는다.
근거/원본 백업: `Cursor-Dash-master/Logs/node-graphics-20261024-192424`. [A~I 결과·변경 파일·실제 비교 화면](NODE_GRAPHICS_RESULTS_20261024.md), [도구·수치](TUNING_GUIDE.md), [강렬한 시각 프리셋](examples/nodefx-strong-visual.json).
**다음 한 작업: 사용자가 로컬 시안의 선명도·여섯 꼭짓점·방향 파괴·강한 왜곡/되튕김을 시각 검수하고 JSON/보고서로 조정값을 전달한다.** 구현은 여기서 멈춘다. 기본값 승격·다음 기능·커밋/푸시/공개 배포를 자동 진행하지 않는다.
<!-- node-graphics:end -->

<!-- deploy-cp14:start -->
## 최신 결과 — CP1~CP4 GitHub Pages 배포·공개 검증 완료 (2026-10-24)

상태: **DEPLOYED_PUBLIC_RUNTIME_VERIFIED / 실제 모바일 검수 대기**.
**플레이: https://edan2251.github.io/renewal_CursorDash/**
**다음 한 작업: 사용자가 공개 주소에서 모바일·시각 검수를 하고 변경 보고서/JSON으로 조정값을 전달한다.** 이번 배포에서 멈추며 새 기능/리디자인/후속 배포를 자동 시작하지 않는다.

D-017의 사용자 직접 승인으로 과거 배포 금지를 이번 gh-pages 테스트 배포에만 대체했다. 기존 최종 빌드의 소스/템플릿/설정85개 해시 일치·19개 실행 파일 완전성·무압축/상대 경로를 확인해 **재빌드 없이 재사용**했다.
공개 **buildId `cp14-20261024-031826-fe9e3b0bcb8d` / defaultsVersion `cp14-v2.1-20261024`**. 실제 게임이 내보낸141키JSON에서 원형 **.15초 / .20초 / .60배** 확인. .45 실험값을 기본값으로 배포하지 않았다.

별도 checkout에서 gh-pages **296a394 → c42faf5cbcb835c06c6392a4560251cffbe361e0** 정상 후속 커밋/push.
[Pages 실행40061981463](https://github.com/edan2251/renewal_CursorDash/actions/runs/40061981463) **success**, Pages **built**, 공개 version.json/런타임 ID 일치.
실행19파일+.nojekyll+공개 버전정보만 포함했다. Logs/백업/소스/개인 프리셋/인증정보는 배포하지 않았다. source/권한/URL 설정 변경·force push 없음.

공개 PASS: 메인 시작 클릭→최초 안내, 기본 정규 게임/일시정지·기록 가능, 훈련/Dev·기록 제외, 대표 전진.30의 다음 생성 실제 적용, JSON 내보내기/텍스트 가져오기, 한국어 보고서/실제 클립보드 일치. .20 복원 후 새 원형의 실제.20도 확인했다.
공개21파일 HTTP200/WASM application/wasm, Console warn/error0건. 데스크톱 반응형 확인은 실기기 터치/키보드/파일 권한/발열 검수와 구분한다. 공식27 PASS는 기존 결과 재사용이며 새 테스트 실행으로 집계하지 않는다.

원본 main HEAD8ceedbb와 원격 main413f842를 유지했다. 이번에 main 소스 commit/push/merge/rebase·Unity 호출/게임 파일 수정 없음. 로컬 문서만 갱신했고 기존20개 tracked 변경·283개 미추적 파일을 보존했다.
후속 수치 정합성 항목: 넥서스 왜곡 메타 기본.006/실행 fallback.008 차이가 실제 보고서에 나타남. 배포 범위에서 수정하지 않았다. 기존 BEST11.53 표시·BGM 제한·Editor 폰트 메시지도 상세 보고서에 구분했다.

[배포 이력·실제 화면·검증 범위](D:/renewal_CursorDash/docs/CursorDash/DEPLOYMENT_CP14_20261024.md) · [도구 사용법](D:/renewal_CursorDash/docs/CursorDash/TUNING_GUIDE.md).
로컬 근거: `Cursor-Dash-master/Logs/deploy-cp14-20261024-131718`. 아래 CP14 블록의 로컬 전용/배포 없음은 배포 전 이력이다.
<!-- deploy-cp14:end -->

<!-- cp14:start -->
## 최신 결과 — CP1~CP4 구현·통합 검증 완료 (2026-10-24)

상태: **CP14_IMPLEMENTED_EDITOR_AND_LOCAL_WEB_VERIFIED_MOBILE_REVIEW_PENDING**.
**다음 한 작업: 사용자가 로컬 시안의 반동/작아진 커서·0.06초 반환·타격감과 실제 모바일 조작을 검수하고 변경 보고서/JSON으로 조정값을 전달한다.** 이번 승인 범위에서 작업을 마치며 다음 기능을 자동 구현하지 않는다.

- CP1: 확정 변형0.15초 / 전진0.20초 / 변형 커서0.60배. 별도 반동0.05초·최종 월드 길이8%는 임시값이다. 충전/변형/반동 접촉 제거, Fired 잔상 무시·앞점 외곽 피해1회·풀 복원을 유지한다.
- CP2: 육각 테두리 흡수→정삼각형, 같은 빔의 접촉점→본체 반환0.06초→도착 파괴. 공통 안정 경계·즉시 HP/보간 에너지 수위, 사건별 제한된 히트스톱/셰이크/실제 화면 국소 왜곡을 구현했다.
- CP3: 동일 Cyberpunk 전투의 실제 성공조건 안내·자유 훈련·사용자 설정·패널 입력 차단·정규 기록 분리를 구현했다.
- CP4: **141개 허용 파라미터**의 한국어 WebGL/Editor 도구, 요청/실제/대기, 안전 재시험, 프리셋 저장/불러오기/복제/선택 삭제, 전체/변경 JSON 파일·텍스트 가져오기/내보내기와 한국어 보고서 복사를 구현했다.

최종 공식 **27 PASS / 0 FAIL / 0 SKIP**, 정상 MCP `run_tests` 실행의 새 JSON/XML27개 이름/상태와 완료 로그·실제 Editor 종료를 교차 확인했다. 완료 UTC `2026-10-23T17:59:31.4580605Z`. 최종 이후 게임 C# 변경은 없고 HTML 삭제 확인 UI만 보완해 다시 빌드했다.
최종 로컬 WebGL 빌드 **Succeeded / errors0 / warnings0**, buildId `cp14-20261024-031826-fe9e3b0bcb8d`, 79,591,684bytes. 새 전용 출력: `D:/renewal_CursorDash/Builds/LocalDevPreview/cp14-20261024-031826-fe9e3b0bcb8d`.
현재 [루프백 미리보기](http://127.0.0.1:8765/)만 제공한다. 휴대폰에서 접근 가능한 LAN/공개 배포는 만들지 않았다.

실제 웹: 마우스 이동/해제·잔상, 실제 전투 경로의 내부 보조 재현, 새로고침 후 프리셋/일반 설정 유지, 기본값 비자동 적용, JSON 왕복/잘못된 값 거부/파일 선택/실제 다운로드, 한국어 보고서 클립보드 일치와 선택 대안 PASS. 390×844 반응형 레이아웃 확인은 실기기 터치 검수가 아니다. Chrome 비활성 상태 약1FPS와 앱 브라우저 활성 상태 약125~179FPS 관측은 기기 성능 보증으로 해석하지 않는다.

Unity는 Cyberpunk clean, Play/compile/pause off, timeScale1. 사전 Resource SO10개 메모리·기존 최고/음량4키·새 v2키3개의 존재/값이 시작 상태와 같다. 기존 출력13개 바이트와 미추적241개를 보존했다. D-014 imported TMP4개 dirty는 유지했으며 전체 저장/초기화하지 않았다. Unity 빌드의 TimeManager 직렬화 자동 이관은 별도 기록했다. 최종 Console의 DOTween 집계는 관찰되지 않았지만 Editor Play 종료의 `Deleting invalid font reference.`는 별도 후속 조사 항목이다.

[전체 결과·변경 목록·실제 화면](D:/renewal_CursorDash/docs/CursorDash/CP14_RESULTS.md) · [도구 사용법/141개 목록](D:/renewal_CursorDash/docs/CursorDash/TUNING_GUIDE.md) · [전체 프리셋 예시](D:/renewal_CursorDash/docs/CursorDash/examples/cp14-full.json) · [변경 보고서 예시](D:/renewal_CursorDash/docs/CursorDash/examples/cp14-changes-ko.txt).
증거/시작 백업: `Cursor-Dash-master/Logs/autonomous-cp14-20261024-011805`. 최신 공식 결과는 그 안의 `CP3-CP4/Run-04`다. 기존 고정 출력 Logs/CursorDash-regression.*는 사용자 시작 바이트로 복원했으므로 최신 결과로 혼동하지 않는다.
아래 circle1/reload17 등은 과거 이력이다. 과거 차단·미승인 범위를 현재 결과에 다시 적용하지 않는다. 커밋/푸시/공개 배포/설치/패키지·전역 설정 변경 없음.
<!-- cp14:end -->

<!-- circle1:start -->
## 최신 결과 — 원형 노드 1차 시안 구현·공식16개 PASS (2026-10-24)

현재 상태: `CIRCLE_DRAFT_IMPLEMENTED_TESTS_PASS_VISUAL_REVIEW_PENDING`.
**다음 한 작업: 사용자가 원형 시안의 변형 모양·흡수 속도·돌진 속도·앞점 피격 타이밍을 시각 검수하고 피드백을 확정한다.**
이번 구현/검증/기록에서 멈춘다. 육각 변형이나 다음 단계는 시작하지 않았다.
아래 과거 기준선/TMP/테스트 보류 기록은 이력이며 현재 차단 조건으로 재적용하지 않는다.

### 구현된 동작과 적용 범위

D-015의 **1차 시안용 임시 기준 / 사용자 시각 검수 대기**다.
기존 NormalNode/NodeCreator/StageManager를 사용한다.
Preparing의 충전 게이지·회전 테두리 → Warning의 완전 흡수와 원/둥근 창/꼬리 파인 보라 커서 변형 →
Fired에서 본체가 넥서스로 이동 → 보이는 앞점 외곽 접촉 시 피해1회·파편 폭발 → 풀 복귀를 구현했다.
기존 원형 LineRenderer는 호환을 위해 남기되 항상 꺼져 있고 공격에 사용하지 않는다.
Preparing/Warning 접촉 제거·기존 폭발은 유지하며 Fired 접촉 제거·잔상 방어/반사는 불가다.

원형의 Rotator와 변형 회전이 같은 테두리를 동시에 제어하므로 해당 컴포넌트의 자기 트윈만
OnEnable/OnDisable/OnDestroy에서 관리하도록 최소 수정했다. 전역 KillAll/로그 숨김/Safe Mode 변경은 없다.
육각 레이저의 기존 NexusPosition, 이동·잔상 수치와 생성 패턴은 변경하지 않았다.

| 변경 파일 (Unity Assets 기준) | 내용 |
|---|---|
| Scripts/Gameplay/Object/Node/NormalNode.cs | 상태별 변형 메시·본체 이동·앞점 연속 충돌·1회 피해 가드·풀 초기화·소유 파편 연출 |
| Scripts/Gameplay/Object/Animator/Rotator.cs | 자기 회전 트윈만 시작/종료 관리 |
| Scripts/Gameplay/StageManager/StageManager.cs | 원형 전용 넥서스 위치/본체 반경 참조 |
| Prefabs/Nodes/Cyberpunk/NormalNode.prefab | 기존 시간 보존·신규 Inspector 초기값·lineDuration→dashDuration 이관 |
| Scenes/Cyberpunk.unity | StageManager의 normalNexusSolidFraction 한 필드 추가 |
| Tests/Editor/CursorDashSceneRegression.cs | 기존 원형 공격 기대 변경과 신규5개 검증 |

추가로 STATUS/MASTER_SPEC/DECISIONS/ENVIRONMENT/VALIDATION 5개를 갱신했다.
새 패키지·프로젝트 설정·원본 아트·.meta 변경 없음. 설치·빌드·커밋·푸시·배포 없음.

### Inspector 초기값과 실제 경계

NormalNode: 준비2.5초 / Warning(흡수·변형)0.25초 / dashDuration0.5초 /
cursorLength1.6 / cursorWidth1.05 (로컬 단위) / impactDuration0.4초 /
cursorColor RGBA(0.68,0.12,1,1).
기존 프리팹 저장값2.5/0.25/기존 레이저 도달0.5를 초기 비교 기준으로 유지했다.
StageManager: normalNexusSolidFraction0.59241706.
HpBar 중심(0,0), Rect211×211, scale0.00520833349, Inside.png 불투명 본체 지름 약125px →
임시 월드 반경0.3255208. 빛 번짐은 제외한다. 피격 직후 카메라 흔들림은 UI의 월드 좌표도 바꾸므로
검증은 피격 전 경계와 LastImpactPoint를 비교한다. 최종 게임 규칙/정밀 아트 경계 확정은 아니다.

### 실제 실행 결과·화면

기존 Unity6000.3.23f1/`Cursor-Dash-master@6cde4df4002de875`/기존 MCP에서 컴파일과 Play 성공.
최종 공식 EditMode 실행(Play 전환 포함)은 **16 PASS / 0 FAIL / 0 SKIP**다.
기존11개(원형 계약1개 갱신) + 신규5개이며 독립 검증 함수2개·이전 USER_VERIFIED와 합산하지 않는다.
Job `55e1719e6fc5416fbaa66a8064739a27`, native 완료 UTC `2026-10-23T15:44:12.908724Z`.
새 JSON/XML의16개 이름/Passed, RunFinished 16/0 로그, Editor Play/compile 종료를 교차 확인했다.
[최종 결과](D:/renewal_CursorDash/Cursor-Dash-master/Logs/circle-prototype-20261024-000641/tests-summary.json), [공식 JSON](D:/renewal_CursorDash/Cursor-Dash-master/Logs/circle-prototype-20261024-000641/Test-Outputs/Logs/CursorDash-regression.json),
[공식 XML](D:/renewal_CursorDash/Cursor-Dash-master/Logs/circle-prototype-20261024-000641/Test-Outputs/Logs/CursorDash-regression.xml).

별도 Play에서 저장된 기본값으로 원형을 한 개 실행해 실제 화면을 캡처·열람했다.
[충전](D:/renewal_CursorDash/Cursor-Dash-master/Logs/circle-prototype-20261024-000641/Play-Captures/01-charge.png) ·
[흡수/중간 변형](D:/renewal_CursorDash/Cursor-Dash-master/Logs/circle-prototype-20261024-000641/Play-Captures/02-absorb-morph.png) ·
[본체 돌진](D:/renewal_CursorDash/Cursor-Dash-master/Logs/circle-prototype-20261024-000641/Play-Captures/03-cursor-dash.png) ·
[앞점 충돌/폭발](D:/renewal_CursorDash/Cursor-Dash-master/Logs/circle-prototype-20261024-000641/Play-Captures/04-nose-impact.png).
[변형 연속 프레임](D:/renewal_CursorDash/Cursor-Dash-master/Logs/circle-prototype-20261024-000641/Morph-Frames), [Play 좌표·HP 로그](D:/renewal_CursorDash/Cursor-Dash-master/Logs/circle-prototype-20261024-000641/console-play.json).
메인 시작/Retry/Home은 버튼 콜백, 접촉은 Physics2D 겹침, 이동·잔상은 내부 입력/기록 경로를 통한 자동 검증이다.
이번 기능에 대한 Codex의 실제 마우스/터치 입력 검수나 신규 USER_VERIFIED 판정은 없다.

초기 실행13/3, 두 번째14/2의 실패 결과도 Run-01/Run-02에 보존했다.
피격 후 흔들린 좌표 비교, 플레이어와 겹친 사망 검증 배치, 캡처 보조 함수의 stale timeScale 복원을 수정했다.
2회차 반사 조회 NRE1건은 진단 단언 추가 후 최종 실행에서 재현되지 않았으며 독립 원인을 확정하지 않는다.
테스트 삭제/제외/핵심 단언 제거·무관한 기대값 수정은 하지 않았다. 상세는 VALIDATION 최신 항목을 따른다.

### 남은 문제·보존·종료

마지막 기준선의 DOTween Safe Mode 집계8건과 달리 이번 최종 종료 Console 및 결과 XML에는 DOTween 경고가 관찰되지 않았다.
원형 관련 Rotator 수명 경로 개선의 관측 결과이며 과거26건 전체 해결을 뜻하지 않는다.
MCP 진행 캐시는 도메인 재로드 뒤 running0으로 남고 재요청에 tests_running을 반환할 수 있다.
두 번의 거절 뒤 캐시 강제 변경/대체 runner/테스트 함수 직접 호출 없이 중단했고,
MCP 자체의 오래된 작업 자동 정리 로그 이후 정상 run_tests로 진행했다.
후속 재요청에서도 busy가 있었으며 모두 미시작으로 별도 취급했다. 성공한 실제 전체 실행은3회다.
Saving results to XML은 기존 도구 오분류이며 실제 Test Framework LogType.Log 출력과 구분한다.

Play 전후 최고36.93275/Flame 최고 키 없음/BGM0/SFX0을 유지했다.
별도 Play가 바꾼 MapInformation의 highScore/isUnlock 메모리만 Play 전 값으로 복원했고 디스크에는 저장하지 않았다.
게임 ScriptableObject9개와 DOTweenSettings는 별도 Play 전 스냅샷과 같고 clean이다.
원래 TMP Shader3개 dirty는 D-014대로 보존하며 저장/재임포트/dirty 해제하지 않았다.
Cyberpunk clean, Play/Pause/compile/update 꺼짐, timeScale1로 종료했다.
새 테스트 출력13개는 증거에 복사하고 기존13개는 시작 바이트로 복원했다(실제 덮어쓴12개).
기존 미추적240개·HEAD/main은 그대로다. 시작 파일1568개의 해시를 비교해 허용된 게임6개/문서5개만 변경,
누락0·범위 밖 차이0을 확인했다. 전역 설정/AGENTS/.gitignore의 해시3개도 같다.
최종 근거는 file-comparison.json이다. 기존 출력13개 및 원래 미추적 파일도 모두 남아 있다.
시각 선호·실제 장치 조작감은 사용자 검수 대기이며 현재 확인된 구현 차단 결함은 없다.
MCP 진행 캐시와 과거 DOTween의 미확정 범위는 별도 도구/회귀 추적 이슈다.

증거 루트: `D:/renewal_CursorDash/Cursor-Dash-master/Logs/circle-prototype-20261024-000641`.
<!-- circle1:end -->

<!-- reload17:start -->
## 최신 결과 — 대상 재임포트·기존11개 PASS (2026-10-23)

현재 상태: `BASELINE_REIMPORT_AND_EXISTING_TESTS_PASS_WITH_KNOWN_WARNINGS`.
기존 Unity6000.3.23f1과 MCP를 재사용했다. 게임 기능·씬·프리팹·설정·패키지 수정, 빌드·커밋·푸시·배포 없음.
2단계 구현은 시작하지 않고 이 결과 기록 후 중단한다.

### 적용된 보존 조건 — D-014

사용자가 `TMP_SDF SSD.shader`·`TMP_SDF.shader`·`TMP_SDF Overlay.shader`의 Shader와
`Fonts/LiberationSans.ttf`의 Font Texture 하위 오브젝트 **4개만** 미저장 내부 메모리 보존 조건을 해제했다.
현재 로컬 원본/.meta/임포트 설정 기준 재생성을 허용하며 원본/기존 사용자 수정과 백업은 보존한다.
다른 미저장 씬·프리팹·머티리얼·TMP Font .asset·별도 임포트 설정은 예외 밖이다.
전체 저장/폐기·원본 삭제·Git 복구·TMP/Atlas 전체 초기화·Library 삭제·패키지 재설치는 금지다.
개별 저장 API 반복·별도 메모리 추출/복원 도구·dirty 강제 해제는 하지 않는다.
이전 “위4개 메모리 보존 저장 입증 전 차단” 조건은 D-014로 대체됐다.
상세 범위는 DECISIONS D-014 및 MASTER_SPEC의 최신 작업 범위 예외를 따른다.

### 재로드·참조·표시 확인

AssetDatabase.ImportAsset(ForceUpdate|ForceSynchronousImport)를 위4개 파일에만 호출했다.
별도 dirty importer/다른 dirty 에셋/dirty 씬·프리팹 stage가 없음을 먼저 확인했다.
재시작/전체 Refresh/전체 저장 대신 이 경로를 선택했다.
재임포트 뒤 Font Texture는 clean, Shader3개 dirty는 남았지만 별도 저장 입증을 반복하지 않았다.
Shader3개+관련 Mobile Shader는 supported=true, GetShaderMessages0개(테스트 전·후).
원본/.meta22개 해시, importer JSON, 관련 FontAsset/Material/Atlas의 GUID/localID·참조와 clean 상태를 확인했다.
FontAsset/Material의 메모리 직렬화는 시작값과 같다. Atlas는 디스크 바이트·참조·크기로 비교했고 GPU 메모리 전체 보존을 주장하지 않는다.

새 Test-Outputs/Captures의 main/play/pause/result PNG를 실제 열람했다.
한글 시작 안내·일시정지/재시도/홈 버튼·결과 설명과 숫자가 정상 표시되고 해당 화면에 오류 재질은 관찰되지 않았다.
이는 기존 공식 테스트가 만든 화면 검수이며 이미 USER_VERIFIED인 전투를 새 실제 입력으로 재검수한 것이 아니다.

### 공식 테스트 실행·결과

정상 `run_tests(EditMode, assembly_names=[CursorDash.EditorTests])` **1회 승인·실행**.
필터 축소·테스트/기대값 변경·내부 메서드 우회 호출 없음.
Job ID `c4f2be8b96bc45ec92ca4358e6474d8e`.
새 native callback JSON과 XML의 완료 UTC는 `2026-10-23T14:42:28.0619936Z`,
총11개 모두Passed, 실패0·skip0다. 개별 결과는 아래/VALIDATION 또는 결과 JSON을 따른다.
이전 독립 검증 함수2개 PASS는 별도 이력이며 이번 공식11개와 합산하지 않는다.

MCP get_test_job은 도메인 재로드 중 session superseded 오류가 있었고 이후 running/completed0 캐시를 반환했다.
이를 완료 근거로 쓰지 않고, 새로운 native XML의11개 test-case/fullName/Passed와 JSON,
RunFinished 11 passed/0 failed 및 Interaction Mode restored 로그, 실제 Play 종료 상태를 교차 확인했다.
테스트 재실행이나 도구 상태 강제 조작은 하지 않았다. duration 필드는 도메인 전환을 포함한 전체 실시간으로 해석하지 않는다.

### Console·남은 이슈

재임포트 직후 새 셰이더/컴파일 오류 없음.
테스트 마지막 종료 Console에는 기존 계열 DOTween Safe Mode 집계8건 경고가 있다.
과거26건을 해결했다고 주장하지 않으며 개별 오류의 발생 시점/대상은 아직 미확정이다.
Safe Mode/로그 설정 변경·KillAll·게임 코드 수정 없음.
MCP가 `Saving results to: ...xml`을 Exception으로 분류했지만 공식 Test Framework의
ResultsWriter.cs:34는 LogType.Log/NoStacktrace로 이 문구를 출력한다. 게임 예외와 구분했다.

### 보존·종료와 다음 구현 영향

원래 TMP 백업22개를 유지했고 현재 로컬 파일22개도 새 Backup-Current-Disk에 보존했다.
테스트는 기존 출력13개 중12개를 바꿨다. 새로운 PNG/JSON/XML13개는 Test-Outputs에 보관하고,
Captures11개·기존 regression JSON/XML 원본13개는 시작 바이트로 복원했다.
이 출력 복원은 TMP 원본/과거 TMP 백업 덮어쓰기와 관계없다.
최고36.93275/Flame 최고 키 없음/BGM0·SFX0, 게임 ScriptableObject9개가 시작값·clean이다.
종료는 원래 Cyberpunk clean, Play/Pause/compile 꺼짐, timeScale1이다.
원본·참조·설정·기존 미추적240개·HEAD/main 및 전체 변경 비교는 file-comparison.json을 따른다.
Library/Temp/사용 중 캐시·로그 전체를 해시 조사한 것은 아니다.

**TMP 내부 상태 보존 입증과 공식11개 미실행이라는 기존 차단은 해소됐다.**
다음 수치 조정 기반 작업을 막는 확정된 TMP 표시/셰이더/게임 회귀 결함은 이번 범위에서 발견하지 못했다.
DOTween은 별도 후속 이슈로 관리하고 씬 전환·풀/트윈 수명 변경 및 최종 회귀 때 추적한다.
MCP 진행 조회 문제는 다음 자동 검증 전에 native 실행 상태와 함께 확인할 도구 한계다.
이미 사용자 확인한 이동/입력 해제·잔상·원형 제거/폭발·육각 방어/반사/파괴·Pause/Retry 정상은 USER_VERIFIED를 유지한다.
이 판정은 신규 구현·빌드/배포 승인으로 확대하지 않는다.

증거 루트: `D:\renewal_CursorDash\Cursor-Dash-master\Logs\tmp-reload-tests-20261023-233739`.
주요 파일: results.json, reimport-validation.json, Test-Outputs/Logs/CursorDash-regression.json/.xml,
Test-Outputs/Captures, output-preservation.json, file-comparison.json, generated-files.json.
<!-- reload17:end -->

---

## 이전 후속 조사 이력 — 당시 보존 조건이며 현재 위4개에는 적용하지 않음


갱신: 2026-10-23 KST. 상태: `FOLLOWUP_TMP_PRESERVATION_UNCONFIRMED_TESTS_BLOCKED_USER_VERIFIED`.
이번은 1.5단계 남은 항목의 후속 조사다. 새 기능·2단계 구현은 하지 않고 결과 기록 후 중단한다.
Git main / HEAD `8ceedbb7ead4c2b97417739f62fd7904e1a51497`, 시작 추적 변경0·기존 미추적240개.
적용 전역 빈 AGENTS/루트 AGENTS와 STATUS·ENVIRONMENT·VALIDATION을 재확인했다.
기존 Unity6000.3.23f1 / Cursor-Dash-master@6cde4df4002de875 / 정확한 프로젝트를 재사용했다.
환경 설치 조사를 반복하지 않았고 새 Editor·연결·Play·재컴파일·입력 자동화는 시작하지 않았다.

후속 근거: `D:\renewal_CursorDash\Cursor-Dash-master\Logs\baseline-followup-20261023-230507`.
`followup-results.json`, `tmp-before-inventory.json`, `tmp-disk-backup-manifest.json`,
`dotween-existing-log-excerpts.txt`, `manual-checklist.md`, `file-comparison.json`, `generated-files.json`을 함께 본다.

## A. TMP 대상·백업·저장 시도

| 실제 메모리 대상 | 경로 | 특성 |
|---|---|---|
| TextMeshPro/Distance Field SSD | `Assets/TextMesh Pro/Shaders/TMP_SDF SSD.shader` | ShaderImporter, Shader localID4800000, NotEditable |
| TextMeshPro/Distance Field | `Assets/TextMesh Pro/Shaders/TMP_SDF.shader` | ShaderImporter, Shader localID4800000, NotEditable |
| TextMeshPro/Distance Field Overlay | `Assets/TextMesh Pro/Shaders/TMP_SDF Overlay.shader` | ShaderImporter, Shader localID4800000, NotEditable |
| Font Texture | `Assets/TextMesh Pro/Fonts/LiberationSans.ttf` | TrueTypeFontImporter, Texture2D localID2800000, NotEditable, 0×0 Alpha8/isReadable=false |

같은 ttf에는 clean Font(localID12800000)와 Font Material(localID2100000)이 있고, Material의 mainTexture는 위 Font Texture다.
이는 clean한 별도 TMP SDF 아틀라스와 구분된다.
Paperlogy 5Medium/7Bold 아틀라스는 각각4096², LiberationSans SDF는1024², Fallback은1²이며
해당 폰트·내장 Material/Atlas와 Outline/Drop Shadow Material은 clean이었다.

대상4개 파일, 관련 폰트/Material/모바일 Shader7개 파일과 각 .meta를 합쳐 **22개**를
`Backup-Disk-Before-TMP/Assets/TextMesh Pro/...`에 복사하고 SHA-256을 대조했다.
정확한22개 경로와 해시는 tmp-disk-backup-manifest.json에 있다. 원본 이동/삭제 없음.
이 복사와 JSON은 디스크/조사 근거이며 현재 메모리의 완전 보존이라고 주장하지 않는다.
현재 dirty 상태가 사용자 편집인지 생성 데이터인지도 미확정이다.

백업 후 `AssetDatabase.SaveAssetIfDirty(Object)`를 위4개에만 각각 호출했다.
**호출은 오류 없이 반환했지만 4개 모두 dirty=true이고 디스크/메타 해시도 그대로다.**
기존 메모리 JSON·인스턴스·참조는 유지됐으나 보존 저장 완료를 입증하지 못했다.
따라서 새 “저장된 검증 기준선”을 확정하지 않았고 검증 전제는 미충족이다.
SaveAssets/전체 저장, 재임포트, 네이티브 아카이브 재로드, dirty 강제 해제,
TMP 초기화/Atlas 재생성/폰트 모드·참조 변경은 하지 않았다.
과거 백업을 원본에 덮어쓰지도 않았다.

현재 필요한 조치는 **위4개 imported 오브젝트의 내용을 복구 가능하게 내보내고 검증하는 지원 경로를 확정하는 것**이다.
이번에 확인한 개별 저장 경로로는 완료가 입증되지 않았다.
현재 Editor를 유지한 상태에서 해당 보존 경로를 별도 기술 조사하거나,
사용자가 안전한 보존을 실제로 완료한 경우 그 대상·방법을 확인해야 한다.
재시작·재임포트·Save All·삭제로 해결하도록 요구하지 않는다. 추가 권한이나 동일 승인 반복만으로 해결될 문제라고 보지 않는다.

## B. 공식 테스트11개

이번 실행 **0 / PASS0 / FAIL0 / BLOCKED11**.
사용자가 정한 “상태 보존 후 정상 경로 재요청” 전제가 충족되지 않아 이번에는 run_tests를 요청하지 않았다.
이전1.5단계 자동 승인 심사 거부와 이번 전제 미충족을 구분한다. 이번에 다시 거부됐다고 기록하지 않는다.
메서드 직접 호출·다른 러너·필터 축소·기대값/코드 수정·정책 우회 없음.

| 기존 테스트 | 이번 결과 | 실행 근거 |
|---|---|---|
| `CursorDashControlFeelTests.FloatingOrigin_FollowsOnlyBeyondTheStickRadius` | BLOCKED (미실행) | TMP 보존 저장 전제 미충족 |
| `CursorDashControlFeelTests.ReleaseCoastsThenStops_AndSmallInputSetsAProportionalSpeed` | BLOCKED (미실행) | TMP 보존 저장 전제 미충족 |
| `CursorDashControlFeelTests.ReverseAtSpeedCurves_ButNearStopRespondsPromptly` | BLOCKED (미실행) | TMP 보존 저장 전제 미충족 |
| `CursorDashControlFeelTests.CurveAndCoastStayCloseAcrossPhysicsStepSizes` | BLOCKED (미실행) | TMP 보존 저장 전제 미충족 |
| `CursorDashSceneRegression.RoundLifecycle_PauseEndRetryAndHomeRestoreState` | BLOCKED (미실행) | TMP 보존 저장 전제 미충족 |
| `CursorDashSceneRegression.NodeRoles_OnlyFiredHexBeamCanUseLiveTrail` | BLOCKED (미실행) | TMP 보존 저장 전제 미충족 |
| `CursorDashSceneRegression.CircularNode_WarnsUntilFire_CanBeDestroyedAndResetsForReuse` | BLOCKED (미실행) | TMP 보존 저장 전제 미충족 |
| `CursorDashSceneRegression.HexNode_WarnsWithoutBodyDestruction_AndKeepsOriginalBlockRadius` | BLOCKED (미실행) | TMP 보존 저장 전제 미충족 |
| `CursorDashSceneRegression.OutsideRing_PivotMatchesItsMeasuredCircularCenter` | BLOCKED (미실행) | TMP 보존 저장 전제 미충족 |
| `CursorDashSceneRegression.InputOwnership_UiPauseFocusReleaseAndDiagonalMotion` | BLOCKED (미실행) | TMP 보존 저장 전제 미충족 |
| `CursorDashSceneRegression.OppositeInput_ChangesThePhysicalPathGradually` | BLOCKED (미실행) | TMP 보존 저장 전제 미충족 |

이전 독립 함수 ValidateInput/ValidateTrailAndPatterns의 PASS2개는 그대로 별도 이력이다.
이번에는 재실행하지 않았으며 공식11개 통과로 계산하지 않는다.
기존 테스트 SetUp/TearDown의 Prefs3개·맵 score/unlock 복원과 기존 출력 덮어쓰기 경로를 재검토했다.
현재 최고36.93275 / Flame 최고 키 없음 / BGM0·SFX0가 이전 기록과 같다.
이번에는 Play/설정/Persistence 변경 함수를 호출하지 않아 테스트에 의한 저장값 변경도 없다.

## C. DOTween26건: 확인된 사실과 불명확한 부분

현재 Console과 기존 Editor.log를 읽었다. 원본 로그를 수정·clear하지 않았다.
동일 집계 메시지는1개, 분류는 `missing target or field`26건이다.
**26개 고유 대상/26개 개별 메시지를 발견한 것이 아니다.**
집계 stack은 DOTweenComponent.OnDestroy → Debugger.LogSafeModeReport다.

| 발생 범위 | 판정 |
|---|---|
| 일반 플레이 중 개별 오류 | 기존 로그만으로 판별 불가 |
| Pause/Retry/Home 등 전환 중 개별 오류 | 기존 로그만으로 판별 불가. 아래 소스 후보가 있으나 발생 증거와 다름 |
| Editor Play 종료 | 집계 로그 출력 시점만 확인. 개별26건이 모두 이때 발생했다는 뜻이 아님 |
| 개별 대상·최초 호출 스택·중복 횟수 | 기존 로그 부족으로 판별 불가 |

소스 후보:
- Rotator.Awake는 무한 Sequence/DORotate를 만들지만 소유 핸들·OnDisable/OnDestroy/SetLink 처리가 없다.
  현재 Cyberpunk에서 Normal Outside10개, Arrow Outside20개, UI/HpFrame·HpCentral2개, 총32개가 참조한다.
  씬 파괴 뒤 남는 회전 트윈의 후보이나 **32개 중 어떤 것이26건인지 확인되지 않았다**.
- DeathUIController의 CanvasGroup 없는 옛 분기는 Image/Text fade 핸들을 보관하지 않는다.
  현재 Remake ResultPanel은 CanvasGroup=true이고 tween 정리 코드가 있다.
  옛 DeathUI는 inactive/CanvasGroup=false이므로 문제 분기가 실제 실행됐다는 근거는 없다.
- RadialFill의 material.DOFloat도 핸들 정리가 없지만 현재 씬 컴포넌트0개로 낮은 우선순위 정적 후보다.
  NormalNode/ArrowNode가 보유한 트윈은 OnDisable에서 정리하며 Rotator의 별도 Sequence와 구분했다.

기존 DOTweenSettings.logBehaviour=2는 라이브 enum에서 ErrorsOnly, Safe Mode는 켜져 있다.
DLL XML도 ErrorsOnly가 warning을 기록하지 않는 분류임을 설명한다.
이는 세부 로그가 부족한 단서이며 누락의 유일 원인이라고 단정하지 않는다.
이번에 설정·로그 레벨·Safe Mode·게임 코드를 바꾸거나 KillAll을 호출하지 않았다.
TMP 보존 미완료 상태에서 추가 Play 재현도 하지 않았다.

후속 조사에는 개별 경고/예외, 생성 스택, 대상 instanceID/씬 경로, 단계별 증가량이 필요하다.
보존 완료 후 별도 허용된 진단에서 세부 warning을 수집할 수 있는 일시적 로깅 방법을 검토하고,
일반 플레이 → Pause → Retry → Home → 종료를 분리 기록한다. 기존 집계만으로 원인을 확정하거나 수정하지 않는다.

## D. 사용자 수동 확인 완료

| 사용자 확인 항목 | 상태 | 확인 주체·근거 |
|---|---|---|
| 플레이어 이동 및 입력 해제 | USER_VERIFIED (사용자 수동 확인) | 이번 대화에서 사용자가 직접 플레이 결과를 보고 |
| 이동에 따른 잔상 생성 | USER_VERIFIED (사용자 수동 확인) | 동일 |
| 원형 노드 접촉 제거 및 폭발 | USER_VERIFIED (사용자 수동 확인) | 동일 |
| 육각 노드 레이저 방어·반사 및 파괴 | USER_VERIFIED (사용자 수동 확인) | 동일 |
| 일시정지·재개와 재시도 후 정상 동작 | USER_VERIFIED (사용자 수동 확인) | 동일 |

출처는 **사용자의 이번 직접 보고**이며 Codex/MCP/자동 테스트 통과가 아니다.
완료 항목의 재검증 도구 설치·자동 입력은 하지 않았다.
최소 체크리스트는 manual-checklist.md에 있으며 완료5개와 별도 선택 항목을 구분했다.

## E. 실제 영향·차단과 별도 후속 관리

- **직접 차단:** 현재 메모리 보존이 입증되지 않아, dirty 저장/Play 전환이 포함되는 공식 테스트와
  재컴파일·재시작을 요구하는 수치 조정 기반의 코드 작업은 먼저 이 문제를 해결해야 한다.
- **일괄 차단 아님:** 기존 Inspector 수치 목록·목표/범위 정의·조정안 검토는 가능하다.
  별도 승인된 기존 직렬화 수치만의 작은 조정은 새 스크립트/재컴파일 없이 진행 가능한지 개별 판단할 수 있다.
  이 경우에도 미실행 공식 테스트의 공백을 명시하고 새 변경을 좁혀 비교해야 한다.
- **별도 후속 이슈:** DOTween 집계는 기존 증상이다. 원인 미확정을 모든 수치 작업의 필수 선행 수정으로 두지 않는다.
  단, 씬 전환·풀/트윈 수명·재시도 경로를 바꾸는 작업 및 최종 회귀/배포 판정에는 대상 특정과 영향 확인이 필요하다.
- **해소된 차단:** 사용자가 확인한 이동·잔상·접촉 제거·육각 반사/파괴·재시도 정상 동작은 더 이상 미확인으로 묶지 않는다.
  터치와 Result Home 등 사용자가 확인했다고 하지 않은 항목까지 확대하지 않는다.

게임 코드/씬/프리팹/에셋 원본/메타/설정/패키지의 이번 디스크 변경0.
문서3개와 새 Logs 증거/백업만 작성했다. Git/기존 미추적·기존 출력·설정 보존 비교는 file-comparison.json을 따른다.
처음/끝 Cyberpunk clean, Play 꺼짐, 기존 TMP dirty4개 메모리 동일이다.
이전1.5단계의 레이아웃·Worker 로그 자동 변경은 이번 새 변경으로 다시 세지 않는다.
문제 수정·2단계 작업으로 자동 진행하지 않고 여기서 중단한다.

---

## 이전 1.5단계 기록 — 아래는 당시 상태이며 현재 판정은 위 후속 기록을 따름


갱신: 2026-10-23 (KST). 상태: `BASELINE_1_5_PARTIAL_TESTS_BLOCKED`.
**1.5단계 검증·결과 문서화를 마치고 중단한다. 전체 기준선 통과 또는 신규 기능 구현 승인이 아니다.**
시작/종료: `main`, HEAD `8ceedbb7ead4c2b97417739f62fd7904e1a51497`.
현재 Unity는 기존 Cyberpunk 씬으로 돌아왔고 Play·Editor Pause 모두 꺼짐, 씬 dirty=false다.

적용 지침 `C:\Users\molph\.codex\AGENTS.md`(빈 파일), `D:\renewal_CursorDash\AGENTS.md`와
MASTER_SPEC·STATUS·ENVIRONMENT·VALIDATION을 이번 시작 시 다시 읽었다. 상위/하위 override 추가 지침은 없었다.
이번 직접 승인은 기존 연결·Play·기존 함수/테스트·입력·캡처 검증과 결과 기록만이다.
게임 파일, Packages/ProjectSettings, 전역 설정, 설치·새 연결·빌드·Git 변경 작업·배포는 수행하지 않았다.
원형 돌진·육각 변형·반사 개선·넥서스 체력 연출은 수정하지 않았다.

근거 폴더: `D:\renewal_CursorDash\Cursor-Dash-master\Logs\baseline-1_5-20261023-215203`.
주요 근거는 `verification-results.json`, `file-comparison.json`, `captures-manifest.json`, `manual-checks.md`다.

## A. 실제 성공한 도구와 제한

| 기능 | 결과 | 실제 근거 / 한계 |
|---|---|---|
| 프로젝트·씬·오브젝트 읽기 | PASS | 기존 unityMCP, 인스턴스 Cursor-Dash-master@6cde4df4002de875, Unity 6000.3.23f1, 정확한 프로젝트 경로 대조. 씬/노드/HP/런타임 상태 읽음 |
| Console 읽기 | PASS | 시작·실행 중·종료 스냅샷. Console clear 명령 안 씀. 기존 Clear on Play 동작으로 시작 로그가 사라져 별도 파일 보관 |
| Play 진입·종료 / Editor Pause | PASS | 기존 열린 Editor 한 개 사용. play/stop, pause/resume 실제 성공. 중복 Editor·batchmode 시작 안 함 |
| 기존 독립 검증 함수 | PASS | 코드·저장 부작용 검토 후 ValidateInput, ValidateTrailAndPatterns 두 함수 실행 |
| Test Runner | BLOCKED | 순수 EditMode 4개 요청부터 자동 승인 심사 거부. 실행/테스트 작업 ID 없음. 같은 위험의 씬 회귀 7개도 호출 안 함 |
| Game 화면 캡처 | PASS | MCP 실제 PNG 8개 생성·열람·크기/해시 확인. 요청 성공만으로 판정하지 않음 |
| 실제 입력 | 일부 PASS | 기존 Computer Use(@oai/sky)로 마우스 버튼 성공. drag 호출 성공과 게임 이동 성공은 다름. 실제 터치 주입 미검증 |
| Editor 종료 상태 캡처 | PASS | 같은 기존 Computer Use로 09-editor-after.png 보관. Play 꺼짐·Cyberpunk·DOTween 경고 확인 |

Play 중 editor/state 리소스가 과거 playmode_transition을 stale로 반환한 경우가 있었다.
직접 EditorApplication/씬 상태 읽기로 재확인했고 idle/ready만으로 합격 처리하지 않았다.

## B. 실행한 검증과 판정

| 대상 | 판정 | 내용 |
|---|---|---|
| ValidateInput | PASS | 기존 독립 함수, 13 math/ownership assertions, 9ms |
| ValidateTrailAndPatterns | PASS | 기존 독립 함수, 17 expiry/geometry/parser/asset assertions, 4ms |
| 순수 EditMode 4개 | BLOCKED / NOT_RUN | run_tests가 미저장 TMP 에셋 보존 위험으로 자동 승인 심사에서 거부됨 |
| 씬 회귀 7개 | BLOCKED / NOT_RUN | 같은 러너의 저장 부작용 때문에 호출 안 함. 테스트 메서드 직접 호출 등 우회 없음 |
| 참조 감사 MigrationValidation | NOT_RUN | 모든 씬을 Single로 여는 동작을 제외함 |
| Setup.Apply / WebGLSettings.Apply / BuildWeb | NOT_RUN | 생성·저장·설정 변경·빌드 범위 제외 |
| 별도 PlayMode 어셈블리 / WebGL | NOT_RUN | 기존 별도 어셈블리 없음. 빌드·브라우저·배포 안 함 |
| 저장값·기존 파일 보존 | PASS + 자동 변경 별도 보고 | 아래 E. 잠긴 로그 내용은 해시 검증 불가로 구분 |

독립 함수 2개의 PASS는 공식 테스트 11개의 PASS로 계산하지 않는다.
실제 Play는 실행됐지만 별도 강제 컴파일/전체 플랫폼 컴파일의 통과를 주장하지 않는다.

## C. 게임 동작과 화면 근거

| 항목 | 실제 확인 방법 / 판정 | 근거 |
|---|---|---|
| 메인 → 게임 시작 | 실제 마우스 Start PASS. Cyberpunk, HP3, 시간 진행 | 01-main.png, native_start |
| 이동·잔상 | 수동 확인 필요 / NOT_RUN. 자동 drag는 눌림 신호를 매우 짧게 전달했으나 유효 이동·잔상 관측 못 함 | input_trace_drag / input_trace_keyboard |
| 원형 접촉 제거 | 수동 확인 필요 / NOT_RUN. 이번엔 코드 기준만 확인 | MASTER_SPEC, manual-checks.md |
| 원형 방치 공격·넥서스 피해 | 내부 생성 함수로 노드 하나 격리 후 자연 공격 PASS. Fired 선과 HP1→0 확인. DamageNexus 강제 호출 없음 | 07-normal-laser.png, 08-normal-hit-result.png, normal_watch_outcome / normal_hit_result |
| 육각 기존 외형 | 실제 렌더링 PASS. 분홍 육각·회전 테두리, Preparing 상태 | 06-classic-combat.png, combat_snapshot |
| 육각 발사·잔상 방어/반사·파괴 | 수동 확인 필요 / NOT_RUN. 이번 실제 성공 증거 없음 | manual-checks.md |
| 자연 피해 → 게임 종료·결과 | 실제 진행 PASS. 최초 시간5.377994, HP0, 결과5.38 / 원형 격리 결과9.13 | 03-natural-game-over.png, 08-normal-hit-result.png |
| 일시정지·계속 | 실제 마우스 Continue·HUD Pause PASS. Paused, timeScale0 | 04-native-pause.png, native_pause |
| 결과 → 재시도 | 실제 마우스 Retry PASS. 새 라운드 시간 진행·자연 피해·새 노드 확인 | native_retry_move, combat_snapshot |
| 재시도 후 입력·잔상 | 수동 확인 필요 / NOT_RUN. 버튼 응답·시간/노드 재개와 구분 | input trace, manual-checks.md |
| 메인 복귀 | Pause Home 실제 마우스 PASS. Main, Stage 없음, timeScale1. 결과 Home 버튼은 NOT_RUN | 05-return-home.png, native_home |

진단을 위한 StageManager.SetPaused, 잠깐의 timeScale=0.1, PatternReader 비활성화/StopNodes,
NormalNodeGenerate 호출은 **내부 함수·메모리 조작**으로 분류했다.
입력 격리 라운드의 80.94초 점수는 정상 생존 시간/밸런스 근거가 아니며 게임 오버 전에 Home으로 나갔다.
원형의 현재 보라색 레이저와 육각의 기존 외형은 비교 기준이며 새 사양과 다르다는 이유로 결함 처리하지 않는다.
8개 Game PNG는 1080×1920, Editor PNG는 2048×1104다.

## D. 발견된 기존 상태·문제와 재현 범위

- **미저장 TMP 4개:** TMP_SDF SSD.shader, TMP_SDF.shader, TMP_SDF Overlay.shader,
  LiberationSans.ttf의 Texture2D 하위 오브젝트. 처음부터 dirty였으며 저장·폐기·clear dirty 하지 않았다.
  시작/종료 메모리 직렬화 해시와 dirty 상태가 모두 같다. Test Runner의 저장 동작이 이 상태를 덮어쓸 수 있어 차단됐다.
- **종료 시 DOTween Safe Mode 경고:** 이번 Play 세션의 시작/자연 사망/재시도/진단 정지·입력 격리/
  Home/재시작/원형 격리 공격 후 Play 종료에서 26 missing target or field errors 집계.
  Console stack은 DOTweenComponent.OnDestroy → LogSafeModeReport다.
  개별 트윈·대상 정보가 없어 원인 확정 불가. 정상 조작만의 최소 재현도 아직 분리하지 못했다.
  09-editor-after.png와 consoleAfter를 보관했다. 게임 코드 수정은 없다.
- **시작 Console:** 기존 Input Manager deprecation 1개와 기존 MCP 정보 로그 4개.
  MCP는 deprecation을 Error로 표시했으나 같은 초기 native Console은 warning 1/error 0이었다.
  새 컴파일 오류로 판정하지 않는다. 종료 경고와 별도 기록한다.
- **입력 자동화 한계:** 30초 수동 입력 관찰기에서 mouseDown1/held2/up1 프레임,
  MoveVector 최대0, 위치 변화 약2.38e-7, 살아 있는 잔상0. 실제 터치 미시도.
  자동 주입 시간 문제와 게임 입력 결함을 구분할 증거가 없어 확정 결함으로 보고하지 않는다.

설치·MCP 교체·설정 완화가 필요하다는 증거는 없다. 경고 조사와 남은 조작 검수는 별도 후속 작업이다.

## E. 파일·미저장 상태·저장 데이터 보존

- 변경 문서: 이 STATUS, ENVIRONMENT, VALIDATION 3개만. AGENTS·MASTER_SPEC·DECISIONS·SOURCES·보조 PS1은 보존했다.
  1단계 때 만든 8개는 이번 시작 시 이미 기존 미추적 파일이며 새로 생성한 것으로 다시 세지 않는다.
- 새 결과/로그/화면은 위 Logs 폴더 아래에만 기록했다. 상세 전체 파일 목록은 generated-files.json이다.
  기존 Captures PNG 11개와 기존 regression JSON/XML 2개를 별도 결과 폴더에 복사해 보존했고,
  원본 13개는 해시 동일하다. 원본 이동·삭제·덮어쓰기·복구 안 함.
- 시작/종료 추적 변경0, 미추적240 유지, 비무시 파일1568개 유지. 기존 미추적 목록 유실0.
  문서 3개 외 비무시 파일은 시작 해시와 같다. 게임 코드·씬·프리팹·에셋·메타·Packages·ProjectSettings 변경0.
- 자동 변경(되돌리지 않음): UserSettings/Layouts/CurrentMaximizeLayout.dwlt 1개 해시 변경.
  Logs/AssetImportWorker0.log, AssetImportWorker2.log, shadercompiler-AssetImportWorker0-0.log,
  shadercompiler-AssetImportWorker2-0.log는 사용 중인 파일로 크기/시간 변경만 확인했고 내용 해시 검증 불가.
  shadercompiler-UnityShaderCompiler.exe-0.log는 크기/시간 동일하나 역시 내용 미검증이다.
  Library/Temp 등 일반 Unity 캐시는 전체 해시 조사 대상이 아니며 파일 비교 범위는 files-before.json의1588개다.
- 전역 config.toml·빈 AGENTS·루트 .gitignore 해시 동일. 브랜치/HEAD 유지, Git 변형/원격 명령 없음.
- PlayerPrefs Cyberpunk 최고36.93275, Flame 최고 키 없음, BGM0/SFX0가 시작/종료 동일하다.
  초기화·DeleteAll·설정 토글 없음. 이번에 바뀐 맵 메모리값(Cyberpunk.highScore 0→9.1297598,
  Flame.isUnlock true→false)만 시작 스냅샷으로 되돌렸다. SaveAssets 없이 복원했고 game ScriptableObject9개 모두 같고 clean이다.
  기존 dirty TMP는 이 복원 대상에서 제외했다.
- 내가 시작한 Play를 종료하고 처음의 깨끗한 Cyberpunk 씬을 저장 없이 다시 열었다.
  사용자 프로세스 종료, 미저장 씬/에셋 저장·폐기는 하지 않았다. MCP floating 패널만 닫았으며 서버는 유지했다.

## F. 2단계 착수 판단과 다음 한 작업

**전체 기준선 완료를 전제로 2단계를 시작할 상태는 아직 아니다. 구현은 NOT_STARTED이며 이번에는 여기서 중단한다.**
기존 환경으로 읽기·Play·버튼·캡처·독립 검증은 가능하다.
차단 항목은 미저장 TMP 상태 때문에 보류된 공식 테스트11개, 실제 이동·잔상·원형 접촉·육각 반사/파괴 검수,
종료 DOTween 경고의 최소 재현/영향 확인이다.

다음에 사용자 보존 결정과 별도 재실행 승인이 있으면 테스트 경로의 저장 부작용을 재검토하고
manual-checks.md의 짧은 확인부터 진행한다. 새 설치·연결·기능 변경을 자동으로 제안/수행하지 않는다.

| 단계 | 상태 |
|---|---|
| 1 기준 문서·기존 환경 조사 | COMPLETE |
| 1.5 기존 환경·게임 기준선 | 결과 기록 COMPLETE / 일부 PASS, 공식 테스트 BLOCKED·조작 일부 NOT_RUN |
| 2 최소 조정 기반 / 3 원형 돌진 / 4 육각·반사 / 5 넥서스 HP | NOT_STARTED |
| 6 튜토리얼·훈련·설정 / 7 패턴·밸런스 / 8 UI·웹 | NOT_STARTED |

## 1단계 구조 조사 이력 — 기존 내용 유지

- Git 루트와 Unity 루트를 구분했다. Unity는 기존 Assets/Scripts의 Gameplay/Menu/Services/Shared,
  Scenes, Prefabs, Art, VFX, Audio, Resources 구조를 사용한다. 재배치·재구축하지 않았다.
- Unity 버전은 `6000.3.23f1 (09d2ecc7fb28)`이며 활성 빌드 씬은 `01.StageSelectScene`, `Cyberpunk` 두 개다.
- 자료 참고 `413f842`는 현재 로컬 HEAD 다음의 README 수정 1개다. 로컬 Git 객체로 비교한 게임 파일 차이는 없다.
  원격 현재 상태·배포본과의 동기화는 조사하지 않았고 로컬 HEAD를 이동하지 않았다.
- 기존 에셋 정리 문서는 2026-10-13의 과거 보고다. 당시 테스트 3/8개 통과 기록을 이번 PASS로 사용하지 않았다.
  현재 소스상 테스트는 11개(순수 조작감 4개 + 씬 회귀 7개)다.
- 원형은 경고까지 접촉 제거되며 이후 본체 돌진 대신 선을 발사한다. 테두리는 경고 중 0.08배로 줄지만
  완전히 흡수되지는 않고 원형 발사 때 다시 커진다.
- 육각은 본체 접촉으로 제거되지 않는다. 발사된 빔/살아 있는 잔상 교차 후 선을 접촉점 길이 0부터 늘린다.
  반환 도착 후 파괴와 generation 가드는 이미 존재하므로 새 목표와 중복 구현하지 않는다.
- 넥서스는 원점까지 선이 도달하면 피해를 받으며 HP 이미지 fillAmount를 즉시 갱신한다.
  가장자리 판정·에너지 수위·새 튜토리얼/자유 훈련/하단 설정은 아직 새 목표다.
- NormalNode의 저장된 선 도달 시간은 0.5초(C# 기본 0.6), ArrowNode의 공격 시간은 0.25초(C# 기본 0.6)다.
  씬의 이동 속도 5.75·잔상 수명 0.6782609·HP 3 등 실제 저장값을 MASTER_SPEC에 분리했다.
- Inspector 수치 필드와 NodeCreator 개발 생성 버튼은 이미 있다. 통합 조정 도구 추가가 필수라고 단정하지 않았다.

## 보류 게임 규칙 — 기존 내용 유지

| ID | 아직 결정하지 않은 내용 |
|---|---|
| O-01 | 공격 형태 전환 중·돌진 후 원형 접촉 제거 가능 시점 |
| O-02 | 기존 공격이 되돌아오는 레이저의 길이·형태·속도·판정 구간과 방어 타이밍 |
| O-03 | 넥서스 정확한 외곽선 및 원형 돌진에도 같은 접촉점을 적용할지 |
| O-04 | 돌진 속도·변형 시간·예고 시간의 새 목표값 |
| O-05 | 튜토리얼 첫 방문·완료·건너뛰기·중도 종료·저장 정책 |
| O-06 | 하단 설정 패널을 열 때 정지할지 |
| O-07 | 사용자 설정 범위와 정규 기록에 미치는 영향 |
| O-08 | 방어되지 않은 레이저 이후 삼각형 처리. 기존은 피해 후 풀 복귀 |

논리 HP 즉시 반영/표시만 보간, 이동 빔 방식, 돌진의 가장자리 공유 등은 여전히 제안이다.
미정 사항을 조사 단계에서 임의로 확정하지 않았다.
