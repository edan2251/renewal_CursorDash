# renewal_CursorDash

## 데스크탑과 노트북에서 이어서 작업하기

두 PC에서 같은 `main`을 사용한다. 저장소를 둘 폴더와 Windows 사용자 이름은 달라도 된다. Unity Hub에는 저장소 안의 `Cursor-Dash-master` 폴더를 등록하고, `ProjectSettings/ProjectVersion.txt`에 적힌 **6000.3.23f1**로 연다. 처음 열었을 때 빈 씬이 보이면 `Assets/Scenes/Login.unity`가 게임의 진입 씬이다.

| 시점 | 할 일 |
|---|---|
| 새 PC에 처음 받을 때 | Git을 사용할 수 있는 터미널에서 `git clone https://github.com/edan2251/renewal_CursorDash.git`을 실행한다. 첫 패키지 복원에는 GitHub와 Unity 레지스트리에 접속할 수 있어야 한다. |
| 한 PC에서 작업을 마칠 때 | Unity에서 작업 중인 씬·에셋을 저장하고 닫는다. `git status`로 변경을 확인해 소스와 대응하는 `.meta`를 함께 커밋한 뒤 `git push origin main`을 실행한다. |
| 다른 PC에서 이어갈 때 | Unity를 열기 전에 저장소에서 `git status --short --branch`를 확인한다. 로컬 변경이 있으면 먼저 보존한다. 깨끗한 `main`에서 `git pull --ff-only origin main` 후 Unity를 연다. 두 PC의 `git rev-parse --short HEAD` 값으로 인계한 커밋을 확인할 수 있다. |

`Assets`, `Packages/manifest.json`, `Packages/packages-lock.json`, `ProjectSettings`는 Git으로 전달한다. `Library`, `Temp`, `Logs`, `UserSettings`는 각 PC에서 관리한다. `--ff-only`가 분기된 이력을 보고하면 양쪽의 로컬 커밋을 보존한 상태에서 차이를 먼저 확인한다.

MCP for Unity는 공식 `v10.0.0` Git 태그, Newtonsoft Json은 Unity 레지스트리 `3.2.1`에서 복원된다. 두 설정 파일을 함께 커밋하면 Unity가 같은 MCP 커밋을 사용한다. MCP 서버는 AI로 에디터를 조작할 때 별도로 연결한다. [MCP 패키지 원본](https://github.com/CoplayDev/unity-mcp/blob/v10.0.0/MCPForUnity/package.json)
