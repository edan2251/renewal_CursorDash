# 10강 · CursorDash 로그인과 최고점

계정 최고점과 튜토리얼 이어하기는 [CursorDash 운영판](https://cursordash.edan2251.workers.dev/)에서 이용한다. 아래 10강 제출 자료에는 별도 과제 주소로 확인한 당시 결과가 들어 있다.

WebGL 로그인 화면에서 **게스트 로그인**, **Google 로그인**, **오프라인 플레이**를 선택한다. 메인 로고 아래에는 현재 플레이어 이름이 나온다. 게스트의 손님 번호는 Firebase UID 앞 여섯 글자다. 랭킹의 가운데 표는 서버 상위 10명, 하단의 **내 기록**은 마지막으로 확인한 본인의 서버 최고점이다. 아직 서버에 등록된 점수가 없으면 내 기록에 대시가 표시된다.

| 로그인 방식 | 메인 BEST · 랭킹 상단 | 튜토리얼 |
|---|---|---|
| Google | 계정 최고 점수. 같은 Google 계정으로 다른 기기에서도 이어간다. | 원형 파괴와 육각 수비를 각각 2회까지 저장한다. 두 항목을 끝낸 뒤의 튜토리얼 완료와 첫 피버 안내 완료도 각각 저장한다. |
| 게스트 | 기기 최고 점수. 개인 서버 최고점은 아래의 **내 기록**에서 확인한다. | 같은 브라우저의 같은 손님으로 이어간다. 이 손님에게 Google을 연결하면 본인의 체크리스트도 함께 동기화한다. |
| 오프라인 | 이 사이트를 연 브라우저 프로필의 기기 최고 점수. | 기존 브라우저의 튜토리얼·첫 피버 완료 설정을 사용한다. |

다른 브라우저에서 만든 손님도 같은 주소의 랭킹을 열면 같은 목록을 본다. 표는 열 때마다 갱신된다. 동점에는 같은 순위를 매기며 예를 들어 두 명이 1위이면 그다음은 3위다. 청록색은 로그인한 손님의 행을 뜻한다. 별칭이 비슷해도 전체 UID로 식별한다. 내 기록이 상위 10개에 들지 않아도 아래에서 확인할 수 있다.

## 내 기록을 Google에 연결하기

| 원하는 동작 | 게임에서 선택할 항목 | 표시·저장 결과 |
|---|---|---|
| 기존 손님의 최고점을 다른 기기에서도 사용 | 원래 기록을 낸 브라우저에서 **게스트 로그인 → 랭킹 → Google 계정 연결** | 기존 UID와 최고점을 유지한다. 랭킹에 있는 내 기록은 같은 행에서 Google 표시 이름으로 바뀐다. |
| 이미 연결한 기록을 다른 기기에서 열기 | 로그인 화면에서 **Google 로그인** 후 같은 계정을 선택 | 메인 BEST와 랭킹 상단에 계정 최고점이 표시된다. 미완료 튜토리얼은 저장된 체크리스트부터 시작한다. |
| Google로 처음 시작 | 로그인 화면에서 **Google 로그인** | 선택한 Google 계정으로 입장한다. 기존 게스트 기록을 가져오려면 첫 행의 연결 절차를 사용한다. |
| 손님으로 계속 플레이 | **게스트 로그인** | 연결하기 전까지 원래 브라우저에서 같은 손님 번호를 사용한다. Google에 연결한 다음 다시 게스트를 선택하면 새 손님으로 플레이할 수 있다. |

인증 창은 Google 표시 이름이 순위표에 공개된다는 점을 먼저 안내한다. 표시할 이름을 받을 수 없거나 이메일 형태이면 손님 번호를 사용할 수 있다. 공개 점수 행의 필드는 `name`, `score` 두 개다. 다른 손님이 이미 연결한 Google 계정을 선택하면 안내를 표시하고 현재 손님의 기록을 보존한다.

## 10강 제출 자료

| 항목 | 확인 결과 |
|---|---|
| 게임 주소 | [CursorDash 10강 WebGL](https://lecture10-guest-cursordash.edan2251.workers.dev/) |
| 선택적 Google 연결 | 배포판에서 게스트의 랭킹 패널을 통해 Google의 로그인 화면까지 열고 취소 후 같은 손님으로 복귀했다. 격리 Firebase에서는 연결 전후 및 다른 브라우저 로그인 후 같은 37점 기록을 확인했다. [게임의 Google 연결 화면](evidence/lecture10-google-link.png) |
| 공용 랭킹 | 서로 다른 손님으로 공개 WebGL을 열어 기존 기록 3개가 같은 순서로 표시되는 것을 확인했다. [공개 버전의 상위 순위표](evidence/lecture10-webgl-top10.png) |
| 실제 플레이 기록 | 손님 `hObCTD`가 정식 라운드에서 1점, 다음 판에서 0점을 얻었다. 서버 최고점은 1점이다. |
| 게스트 복원 | 같은 브라우저에서 로그아웃 후 다시 로그인하고 페이지를 새로고침해도 같은 Firebase UID와 1점이 표시됐다. [개인 기록 화면의 이전 버전](evidence/lecture10-webgl-ranking.png) |
| 제출용 캡처 | [Firebase 콘솔에서 순위표 열기](https://console.firebase.google.com/project/cursordash/database/cursordash-default-rtdb/data/~2Fscores). 데이터 탭의 `name` 값 `손님 hObCTD`와 숫자 `score` 값 `1`이 함께 보이게 캡처한다. |

## Firebase 콘솔에서 설정하기

11강 광고까지 포함한 환경에는 공개 점수 `scores`, 개인 진행도 `progress`, 개인 광고 통계 `adstats` 세 경로의 규칙을 함께 적용한다. [현재 규칙 파일](../../firebase/database.rules.json) · [11강 통계 확인](LECTURE11_ADS_PLAN.md)

현재 `cursordash` 프로젝트에는 웹 앱, 익명·Google 인증, 싱가포르 Realtime Database, 실제 운영 도메인과 10강 제출 도메인을 설정했다. 과제 제출 시 **데이터 → scores → 손님 UID**에서 `name`과 `score`를 확인할 수 있다. 아래 표는 새 환경에서 연결을 재현할 때 사용한다. [현재 프로젝트의 데이터 탭](https://console.firebase.google.com/project/cursordash/database/cursordash-default-rtdb/data)

| 순서 | 위치 | 할 일 |
|---|---|---|
| 1 | 프로젝트 개요 → 앱 추가 → 웹 아이콘 `</>` | 웹 앱을 등록하고 SDK 구성의 `apiKey`를 복사한다. 기존 웹 앱이 있으면 프로젝트 설정 → 일반 → 내 앱에서 찾을 수 있다. |
| 2 | 빌드 → Authentication → 시작하기 → 로그인 방법 | **익명**과 **Google**을 각각 사용 설정한다. Google에는 지원 이메일을 지정하고 웹 SDK 구성에서 공개 웹 클라이언트 ID를 확인한다. |
| 3 | 빌드 → Realtime Database → 데이터베이스 만들기 | 새 과제용 DB라면 싱가포르를 선택할 수 있다. 잠금 모드로 만들고 데이터 탭 맨 위에 표시되는 **DB 루트 HTTPS URL**을 복사한다. |
| 4 | Realtime Database → 규칙 | `rules` 안에 공개 순위표 `scores`와 소유자 전용 `progress`를 같은 깊이에 둔다. `scores`의 점수 인덱스와 쓰기 검증을 유지한다. [게시할 규칙](../../firebase/database.rules.json) |
| 5 | Firebase Authentication → 설정 → 승인된 도메인 | 실제 운영 주소 `cursordash.edan2251.workers.dev`와 과제 주소 `lecture10-guest-cursordash.edan2251.workers.dev`를 등록한다. |
| 6 | Google Cloud → Google 인증 플랫폼 → 클라이언트 → 해당 웹 애플리케이션 | 두 주소를 각각 `https://`로 시작하고 끝에 슬래시가 없는 승인된 자바스크립트 원본으로 등록한다. |

이 프로젝트의 클라이언트 설정은 공개 웹 API 키, 같은 Firebase 프로젝트의 DB 주소, Google 웹 클라이언트 ID 세 값으로 구성한다. Firebase가 Google 자격을 검증하며 사용자의 인증 정보는 Google 로그인 화면에서 입력한다. [Firebase 로그인 REST API](https://firebase.google.com/docs/reference/rest/auth) · [Google 웹 클라이언트 설정](https://developers.google.com/identity/gsi/web/guides/get-google-api-clientid)

Unity는 `StreamingAssets/cursordash-firebase.json`에서 `apiKey`, `databaseURL`, `googleWebClientId`를 읽는다. 서버 URL은 콘솔의 데이터베이스 루트까지만 입력한다. 공식 Google 버튼은 플레이어가 Google을 선택할 때 웹 게임에서 열린다. [설정 파일](../../Cursor-Dash-master/Assets/StreamingAssets/cursordash-firebase.json)

Unity에서 전체 흐름을 확인하려면 [Login 씬](../../Cursor-Dash-master/Assets/Scenes/Login.unity)을 열고 Play를 누른다. `Guest login`에서 로그인 화면을 편집할 수 있다. 메인 손님 번호는 [MainMenuView](../../Cursor-Dash-master/Assets/Prefabs/UI/MainMenuView.prefab)의 `Guest number`, 서버 기록과 로그아웃 버튼은 기존 [SettingsView](../../Cursor-Dash-master/Assets/Prefabs/UI/SettingsView.prefab)의 `Ranking content`에 있다. 에디터와 배포 사이트는 게스트 저장 공간을 각각 사용한다.

## 저장 동작

| 상황 | 동작 |
|---|---|
| 첫 게스트 로그인 | 익명 UID를 발급한다. 화면에는 짧은 손님 번호, DB 경로에는 전체 UID를 사용한다. |
| 연결하지 않은 손님이 같은 브라우저에서 게스트로 재로그인 | 같은 사이트와 브라우저 프로필의 저장된 자격으로 원래 UID를 복원한다. 브라우저 데이터 삭제, 새 시크릿 세션, GitHub Pages와 Workers 사이에서는 별도 손님이 생길 수 있다. |
| 정상 라운드 종료 | 기존 정수 점수 정산값을 `scores/{전체 UID}`의 `name`, 숫자 `score`에 연결한다. 낮은 점수와 훈련·개발자 라운드가 서버 최고점을 떨어뜨리지 않는다. |
| 전송 실패 | 손님별 전송 대기 최고점을 기기에 보관한다. 랭킹 다시 열기, 다음 정산, 재로그인 시 서버와 비교해 재시도한다. 동기화 실패는 패널 상태에 표시한다. |
| 기존에 진행한 기기 | 귀속된 적이 없는 기존 기기 최고점은 첫 게스트 로그인 시 한 번 가져올 수 있다. 직접 Google로 로그인하면 해당 Google UID의 기록을 읽는다. 업데이트 전 브라우저의 완료 표시만 남은 경우 기존 기기 기록을 귀속받은 손님이 그 브라우저에서 로그인해 Google에 연결할 수 있다. 이전 버전은 실습 중간 횟수를 저장하지 않았다. |
| 튜토리얼 중 브라우저 변경 | 실제 플레이어의 실습 성공만 누적한다. 다시보기는 처음부터 시작한다. 서버의 개인 경로 `progress/{uid}`는 달성한 단계만 추가하며 두 기기의 서로 다른 달성 항목을 합친다. 네트워크 오류 시 같은 UID의 기기 대기 기록을 보존하고 재로그인·랭킹 열기 등에서 재전송한다. |
| 처음 사용하는 기기에서 계정 기록을 읽을 수 없음 | 로그인 화면에 재시도 안내를 표시한다. 해당 계정 기록을 이미 받아 둔 브라우저에서는 저장된 값으로 이어갈 수 있다. |
| 명시적으로 로그아웃하고 오프라인으로 플레이 | 이후 한 판의 점수는 기기 최고점에만 반영한다. 다른 사람의 손님 기록에 적립하지 않는다. |

규칙은 본인 UID에 대한 쓰기만 허용하고, 감소·삭제·음수·소수·예상 외 필드를 거부한다. 점수는 웹 JSON이 정확하게 표현하는 정수 범위에서 저장한다. 클라이언트가 정산한 점수를 전송하는 과제 구조이므로 경쟁 서비스의 부정 점수 검증은 별개다.

개인 진행도에는 `circle1`, `circle2`, `hex1`, `hex2`, `tutorial`, `fever` 중 달성한 항목만 `true`로 기록한다. 클라이언트는 새 항목을 PATCH하며, 공개 `scores`의 데이터는 그대로 사용한다. [Firebase 부분 업데이트 문서](https://firebase.google.com/docs/database/rest/save-data#updating_data), [Realtime Database 규칙 문법](https://firebase.google.com/docs/database/security/core-syntax)

### 두 기기에서 이어하기 확인

1. 첫 번째 브라우저에서 Google로 로그인해 튜토리얼의 원형이나 육각 하나를 성공시킨다.
2. 두 번째 브라우저에서 같은 운영 주소와 Google 계정으로 입장한다. 메인 BEST와 랭킹의 **계정 최고 점수**를 비교한 뒤 게임을 시작해 체크리스트를 확인한다.
3. 두 항목과 첫 피버 안내까지 끝낸 뒤 다시 로그인한다. 일반 시작은 본게임으로 이어지며, 설정의 튜토리얼 다시보기는 0/2부터 자유롭게 이용할 수 있다.

격리 WebGL 검수에서 기기 최고점 0인 새 브라우저가 Google 계정 최고점 37을 읽었다. 육각 1/2 상태에서 실제 조이스틱으로 원형 하나를 파괴한 다음 다른 브라우저를 열자 두 항목 모두 1/2였다. Google 자격과 최초 육각 기록은 검수용 Firebase 에뮬레이터 데이터를 사용했다. [랭킹의 계정 최고점](evidence/lecture10-account-best.png), [다른 브라우저에서 이어진 체크리스트](evidence/lecture10-account-checklist.png)

## 과제 확인 순서

1. 같은 브라우저에서 배포 주소를 열고 **게스트 로그인**을 누른다. 메인의 손님 번호를 기록한다.
2. 필요한 경우 튜토리얼을 끝내고, 정식 플레이에서 점수를 얻어 한 판을 마친다. 이번 점수 확인 후 메인에서 **랭킹**을 연다.
3. **서버에 저장됨**과 최고점을 확인한다. Firebase 콘솔의 **Realtime Database → 데이터 → scores → 해당 UID**에서 `name`과 숫자 `score`가 보이게 캡처한다.
4. **로그아웃 → 게스트 로그인** 후 같은 손님 번호와 서버 기록인지 확인한다. 새로고침 뒤에도 반복한다. 이어서 더 낮은 점수로 한 판을 끝내도 최고점이 유지되어야 한다.
5. 다른 브라우저에서도 같은 주소로 로그인해 랭킹을 연다. 새 손님은 다른 번호를 받으며, 기존 손님의 상위 기록은 동일하게 표시되어야 한다. 두 손님 모두 상위 10위에 들었다면 각각 자기 행만 청록색으로 보인다.
6. 과제 5.1에 위의 `workers.dev` 주소와 Firebase 콘솔 데이터 탭 캡처 한 장을 제출한다. 본인 플레이로 확인하려면 2단계에서 얻은 손님 번호와 일치하는 행을 펼친다.

재로그인 검수는 주소를 하나로 고정한다. Cloudflare의 버전별 미리보기 URL도 호스트 이름이 바뀌면 브라우저에서 다른 사이트로 취급한다.

개발 중에는 저장소 루트에서 Firebase CLI로 아래 회귀 검사를 반복할 수 있다. `demo-cursordash`의 로컬 에뮬레이터에서 소유권·최고점 보호, 손님 12명의 상위 10개 제한, 서로 다른 계정에서 동일한 목록 조회를 검사한다.

```sh
firebase emulators:exec --config firebase/firebase.json --project demo-cursordash --only auth,database "node --test firebase/test-records.mjs"
```
