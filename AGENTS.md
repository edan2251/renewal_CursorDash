# CursorDash 저장소 작업 규칙

## 기본

- 한국어로 보고한다.
- Git 루트는 `git rev-parse --show-toplevel`로 확인한다. Unity 프로젝트 루트는 그 아래 `Cursor-Dash-master/`이고 버전은 `ProjectSettings/ProjectVersion.txt`(6000.3.23f1)를 따른다.
- 먼저 읽을 문서: `docs/CursorDash/PROJECT_GUIDE.md`(구조·빌드·현재 상태) → `docs/CursorDash/GAME_SPEC.md`(게임 규칙).
- 두 PC 간 인계는 [README](README.md)를 따른다.

## 작업 전후

- 작업 전 HEAD·브랜치·변경 목록을 확인한다. 기존 변경과 미추적 파일은 사용자 작업으로 보존한다.
- 현재 사용자 요청 범위 안에서만 작업한다. 커밋·push·빌드·배포는 사용자가 요청할 때만 한다.
- 게임 규칙이 바뀌면 `GAME_SPEC.md`, 구조·배포가 바뀌면 `PROJECT_GUIDE.md`를 함께 갱신한다. 문서는 현재 상태만 짧게 유지하고 이력은 Git 커밋 메시지에 남긴다.
- 검증 결과는 `PASS`/`FAIL`/`NOT_RUN`/`BLOCKED`로 구분하고 컴파일·Play·시각·웹 검수를 섞지 않는다.

## Unity 작업

- Unity MCP를 쓸 때 대상 인스턴스가 `Cursor-Dash-master`인지 확인한다.
- `AssetDatabase.SaveAssets()` 같은 포괄 저장을 하지 않는다. Play 중 채워진 동적 폰트 아틀라스(`Resources/CursorDash/Fonts/* View SDF.asset`)가 함께 저장된다. 필요한 에셋만 저장한다.
- 에셋은 `.meta`와 함께 다루고 GUID를 보존한다. 씬 재생성·광범위한 YAML 치환으로 작은 수정을 대신하지 않는다.
- 로그인·결제·광고 관련 파일(`Services/`, `Scripts/Ads/`, `Plugins/WebGL/*.jslib`, `StreamingAssets/`, `WebGLTemplates/CursorDash/`, `firebase/`)은 실제 게임에 필요하다.
- 풀 재사용 시 상태·트윈·코루틴·충돌·렌더러·잔상·피해 가드를 복원한다.
- `Library/`, `Temp/`, `obj/`, 빌드 출력은 탐색하지 않는다.

## 보안

- API 키·토큰·인증 파일을 출력하거나 복사하지 않는다. 전역 설정과 보안 정책을 바꾸지 않는다.
- force push·이력 재작성·자동 reset/clean/stash를 하지 않는다.
