# D-109 불꽃 미리보기 릴리스 기록

사용자가 승인한 대상은 `edan2251/renewal_CursorDash`의 소스 `main`과 GitHub Pages의 `/renewal_CursorDash/flame/`이다. 검수한 게임 변경은 십자의 정지 예고와 짧은 회전, 레이저 한 변씩 충전, 정규 라운드 첫 득점 피버 및 앞서 구현한 불꽃 전투·피격 연출이다. [사양](MASTER_SPEC.md) · [결정](DECISIONS.md)

| 항목 | 결과 |
|---|---|
| 프로젝트 | CursorDash, `D:/renewal_CursorDash/Cursor-Dash-master`. PC `DESKTOP-5T44THK`, Unity MCP `Cursor-Dash-master@6cde4df4002de875`. 별도 스튜디오 프로필·Slack·Claude 독립 QA 미설정 |
| 소스 | `main` 기준 `0684a9f90953ef79e68be7cef11dbd2bd0f7ee59` → 빌드 소스 `5d2da7c954515c0a6af26fc0de2be18fc642b4c7` |
| Pages | 직전 배포 `17c62bbaa9f90e0f9cc914efe2640d503b1d109b` → 준비한 배포 `c2328f0b5fa789ed19eddfad6a35cffe4db0b362`, 로컬 보존 브랜치 `codex/flame-pages-d109` |
| 빌드 | Unity 6000.3.23f1 WebGL, Brotli와 로더 내 압축 해제, `cursordash-flame-20261205-d109`, 510.96초, 오류 0·경고 14 |
| 산출물 | 전용 오프라인 미리보기 24파일, 40,198,302바이트. `Builds/LocalDevPreview/cursordash-flame-20261205-d109`에서 런타임·템플릿만 선별하고 버전 파일을 추가했다. 게시용 묶음과 해시 목록은 `Cursor-Dash-master/Library/FlameD109/Pages/flame`, `public-files.json`에 있다. 목록 SHA-256 `b8fd1e692b930794fd25183f32d7237cd56fce7bb28efba11ebc82ffdcea1748` |
| 범위 대조 | Git 차이는 모두 `flame/` 아래 11경로. 루트 게임, `web/`, `wasm-size/`, Worker 설정을 포함한 나머지 최상위 항목 8개의 Git 객체 ID 일치 |
| 빌드 후 편집기 | Login 씬 clean, Play OFF. 임시 압축 설정은 기존 값으로 복원했다. 프로젝트 설정 파일과 점검한 폰트 4개가 작업 전 SHA-256과 일치한다. |

`PASS` — 편집 모드 78/78, 격리 전투 81,570개 단언. 내보낸 파일 24개의 SHA-256, 로더·프레임워크 JS 구문, Brotli 압축 해제, WebAssembly 모듈 유효성, UnityFS 안의 런타임 빌드 ID를 확인했다. 전용 Chrome 프로필에서 네 런타임 파일을 읽고 게임을 초기화했으며 오프라인 플레이 버튼이 보이는 로그인 화면을 확인했다.

`PASS` — 사용자 재인증 후 Windows Git Credential Manager로 소스와 Pages를 함께 푸시했다. Pages 작업 47471253218이 커밋 `c2328f0`으로 성공했다. 일반 공개 주소에서 새 로더가 선택되고 파일 24개 모두 HTTP 200 및 로컬 SHA-256 일치를 확인했다. 루트는 기존 빌드 `cursordash-20261105-difficulty-f70fb565edb7`을 제공한다. [불꽃 미리보기](https://edan2251.github.io/renewal_CursorDash/flame/)

`PASS` — 공개본이 Chrome에서 WebGL을 초기화하고 오프라인 플레이 버튼이 있는 로그인 화면을 표시했다. 실행 예외와 콘솔 오류는 0건이었다.

`NOT_RUN` — 손으로 조작하는 전투 체감과 모바일.
