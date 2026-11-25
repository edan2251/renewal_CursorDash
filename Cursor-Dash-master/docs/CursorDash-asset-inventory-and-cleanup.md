# CursorDash 에셋 정리와 제작 목록

기준: `D:\renewal_CursorDash\Cursor-Dash-master`의 2026-10-13 작업본. 아래 `Assets/...` 경로는 모두 이 폴더 안의 실제 경로입니다. Git 시작점은 `main`의 `90ec860`이며, 시작 당시 변경 파일은 없었습니다. 이번 작업은 파일 정리와 조사만 했고 게임 동작·아트·씬은 바꾸지 않았습니다.

**현재 재확인(2026-10-13 17:15 UTC):** Git `main`은 `1abffb3`입니다. 정리된 `Assets`, `Packages`, `ProjectSettings` 1,297개 파일이 검증용 프로젝트와 바이트 단위로 일치합니다. 이동 기록의 804개 파일은 모두 존재하고 GUID 변경·중복·남은 옛 경로·빠진 빌드 씬은 0건입니다. 복구 보관한 94개 원본 파일도 SHA-256이 모두 일치합니다. 같은 파일 구성에서 Unity 누락 참조 검사 0건, Editor 테스트 8개 통과를 확인했습니다. 이 재확인에서 에셋이나 게임 동작을 추가로 바꾸지 않았습니다.

## 먼저 보면 좋은 제작 순서

1. **버튼과 화면 패널**: 타이틀 시작·설정, 일시정지, 결과 화면은 현재 색상 사각형과 글자로 구성됩니다. 게임의 최종 시각 언어를 정하면 가장 눈에 띄는 개선 지점입니다. 각 화면의 버튼 기본/눌림 상태와 어두운 패널 배경을 준비하면 됩니다.
2. **플레이어와 피격·파괴 효과**: 현재 플레이어는 흰 화살표이고, 피격 반응은 화면 색 플래시·흔들림에 크게 의존합니다. 플레이어 투명 PNG와 원형 노드 파괴, 육각형 빔 차단, 코어 피격 효과의 방향을 정하면 됩니다.
3. **타이틀 로고**: 지금은 폰트로 만든 `CURSOR DASH` 글자입니다. 브랜드 로고가 필요할 때만 별도 투명 이미지로 제작하면 됩니다.

배경, 노드 본체, Paperlogy 폰트는 현재 재사용 가능합니다. 위 제작 제안은 디자인 판단이며, 게임 실행에 새 그림이 필요하다는 뜻은 아닙니다.

## 현재 쓰이는 에셋과 준비할 것

분류는 **기존 그대로**(재사용), **기존 수정**, **임시 제작**(현재 프로그램 도형·색상으로 대체), **신규 제작**(원하면 준비할 그림) 중에서 적었습니다. `높음`은 지금 화면에서 자주 보인다는 뜻입니다. 모습은 `Captures/main-runtime.png`, `play-runtime.png`, `pause-runtime.png`, `result-runtime.png`의 기존 캡처로 확인했습니다. 그 캡처에 나타나지 않은 순간 효과는 추측 또는 미확인으로 표시했습니다.

| 이름 | 사용 화면·상황 | 실제 경로 | 현재 모습·문제 | 분류 | 우선순위 | 사용자가 준비하면 되는 것 |
| --- | --- | --- | --- | --- | --- | --- |
| 타이틀 로고 `CURSOR DASH` | 시작 화면 중앙 | `Assets/Scenes/01.StageSelectScene.unity`의 `RemakeMenu`, 제작 코드 `Assets/Editor/CursorDashRemakeSetup.cs` | 흰 글자에 청록·분홍 어긋남 효과. 별도 로고 파일은 없음 | 임시 제작 → 선택 시 신규 제작 | 높음 | 최종 로고를 원하면 투명 PNG와 색·크기 기준. 현재 글자를 계속 써도 됨 |
| 타이틀·인게임 배경 | 시작 화면과 Cyberpunk 플레이 | `Assets/Art/Backgrounds/Cyberpunk/Remake/Cyberpunk_Background.png` | 기존 캡처에서 남색 회로 무늬와 작은 빛점. 화면 전체에 사용 | 기존 그대로 | 높음 | 당장 없음. 바꾸려면 세로 화면용 원본과 안전 여백 |
| 배경 번쩍임용 이미지 | 화면 배경의 강조 표현 | `Assets/Art/Backgrounds/Cyberpunk/Remake/Cyberpunk_Background_Flash.png` | 씬·맵 데이터에 연결. 캡처만으로 실제 발동 모습은 미확인 | 기존 그대로 | 낮음 | 효과 교체를 원할 때만 같은 배경 구성의 밝은 버전 |
| 글꼴 보통·굵게 | 타이틀, 시간, 메뉴, 일시정지, 결과 | `Assets/TextMesh Pro/Fonts/Paperlogy-5Medium SDF.asset`, `Assets/TextMesh Pro/Fonts/Paperlogy-7Bold SDF.asset` | 캡처에서 한글과 영문이 정상 표시됨 | 기존 그대로 | 높음 | 없음. 글꼴 변경 시 한글·영문·숫자 포함 폰트 파일과 사용 권한 정보 |
| 시작·설정 버튼 | 시작 화면 아래쪽 | `Assets/Scenes/01.StageSelectScene.unity`의 `RemakeMenu/Start`, `RemakeMenu/Settings`; 설정 아이콘은 `Assets/Art/UI/Settings/Ui_Down/Ui_Down_Settings.png` | 시작은 글자 중심, 설정은 기존 톱니 그림 | 기존 수정 / 임시 제작 | 높음 | 버튼 기본·눌림 상태와 톱니 아이콘 최종안. 현재 상태 유지도 가능 |
| 타이틀 곡선·중앙 배지 | 시작 화면 하단 | `Assets/Art/UI/Settings/Ui_Down/Ui_Down_Design.png`, `Assets/Art/Characters/Player/cursor.png`, `Assets/Scenes/01.StageSelectScene.unity` | 흰 곡선, 원형 배지와 화살표 | 기존 수정 | 보통 | 타이틀 장식 교체가 필요할 때만 통일된 배지·곡선 그림 |
| 메뉴 설정 화면 | 타이틀의 설정 버튼 | `Assets/Scenes/01.StageSelectScene.unity`의 `RemakeMenu/SettingsPanel` | 코드가 만든 어두운 패널과 단색 버튼. 기존 캡처에는 열림 상태 없음 | 임시 제작 → 선택 시 신규 제작 | 보통 | 패널 배경, BGM·SFX 켜짐/꺼짐 아이콘, 닫기 버튼 |
| 시간·규칙·일시정지 아이콘 | 플레이 화면 위·아래 | `Assets/Scenes/Cyberpunk.unity`의 `RemakeHUD`; 제작 코드 `Assets/Editor/CursorDashRemakeSetup.cs` | 흰 시간·일시정지 막대와 옅은 규칙 글자 | 임시 제작 | 높음 | 최종 HUD가 필요하면 시간 배지와 일시정지 아이콘. 문구 자체는 그림으로 굽지 않아도 됨 |
| 플레이어 화살표 | Cyberpunk 플레이어, 타이틀 배지 | `Assets/Art/Characters/Player/cursor.png` | 캡처에서 흰 화살표. 옛 폴더지만 현재 사용 중 | 기존 수정 | 높음 | 새 캐릭터가 필요하면 투명 PNG, 방향·크기·피벗 기준. 이 파일은 삭제·이동 대상이 아님 |
| 이동 조이스틱 | 터치·마우스로 드래그할 때 | `Assets/Scenes/Cyberpunk.unity`의 `VirtualJoyStick` 오브젝트, `Assets/Scripts/Gameplay/Object/Character/VirtualJoyStick.cs` | 손가락을 대면 나타나는 씬의 SpriteRenderer. 기본 캡처에는 숨겨져 있어 모습 미확인 | 기존 수정 | 보통 | 실제 기기에서 보고 결정. 교체할 경우 바깥 원·안쪽 손잡이 2개 |
| 중앙 코어·체력 고리 | 플레이 화면 중앙 | `Assets/Art/Nodes/Cyberpunk/Core/Central.png`, `Inside.png`, `Outside.png`; `Assets/Scenes/Cyberpunk.unity` | 캡처에서 하늘색 원과 원형 고리 | 기존 그대로 | 높음 | 없음. 변경 시 3개 층을 분리해 준비 |
| 원형 노드 | 다가오며 터치로 파괴 | `Assets/Prefabs/Nodes/Cyberpunk/NormalNode.prefab`, `Assets/Art/Nodes/Cyberpunk/Types/Cyberpunk_NormalNode/` | 캡처에서 청록색 원형 장치 | 기존 그대로 | 높음 | 바꿀 경우 중앙·안쪽·바깥쪽 레이어별 투명 그림 |
| 육각형 공격 노드 | 빔을 쏘고 잔상으로 막는 대상 | `Assets/Prefabs/Nodes/Cyberpunk/ArrowNode.prefab`, `Assets/Art/Nodes/Cyberpunk/Types/Cyberpunk_AttackNode/` | 캡처에서 분홍빛 보라색 링. 발사 순간은 기존 캡처에 없음 | 기존 그대로 | 높음 | 바꿀 경우 중앙·안쪽·바깥쪽 레이어와 준비/발사 구분안 |
| 공격 빔 | 노드가 코어로 발사 | 위 두 노드 프리팹의 `LineRenderer`; 동작 코드 `Assets/Scripts/Gameplay/Object/Node/NormalNode.cs`, `ArrowNode.cs` | 선을 실시간으로 그림. 발사 장면 캡처는 없어 미관 미확인 | 임시 제작 → 선택 시 신규 제작 | 보통 | 선형 색·폭·끝 모양 기준. 텍스처가 필요하면 짧은 반복용 투명 이미지 |
| 이동 잔상·차단선 | 플레이어가 지나간 길, 육각 빔 차단 | `Assets/Scenes/Cyberpunk.unity`의 플레이어 `TrailRenderer`; `Assets/Scripts/Gameplay/Object/Character/PlayerCharacterAfterImage.cs` | 코드가 그리는 점차 사라지는 선이며 충돌 판정에도 사용 | 임시 제작 | 높음 | 실제 움직이는 화면을 보고 색·폭·끝 모양 결정. 그림 없이 코드 설정만으로도 조정 가능 |
| 원형 노드 파괴 효과 | 원형 노드 접촉 후 | `Assets/Prefabs/Nodes/Cyberpunk/NoramlNode_Effect.prefab`, `NormalNode_Explosion.prefab`; `Assets/VFX/Cyberpunk/Particles/Cyberpunk_NormalNode.png` | 프리팹·재질·애니메이션 연결 확인. 캡처에 발동 모습 없음 | 기존 수정 | 보통 | 효과를 바꾸려면 폭발의 시간 흐름이 있는 스프라이트 시트 또는 색·크기 레퍼런스 |
| 육각형 노드 파괴·차단 효과 | 공격 노드 처리 시 | `Assets/VFX/Cyberpunk/Remake/Cyberpunk_AttackNode_Effect/Cyberpunk_AttackNode_Effect_Burst_Sheet.png`, `Assets/Animations/Nodes/AttackNode_Destroy_new.anim` | 연결 확인. 실제 효과의 시각 품질은 미확인 | 기존 수정 | 보통 | 빔 차단 순간과 소멸 순간을 구분한 효과 레퍼런스·시트 |
| 코어 피격·죽음 효과 | 빔이 코어에 닿거나 게임 종료 | `Assets/Prefabs/Nodes/Cyberpunk/Death Effect.prefab`, `Assets/VFX/Cyberpunk/Particles/Cyberpunk_Core.png`; `Assets/Scripts/Gameplay/StageManager/CameraFlash.cs` | 코드가 빨강 계열 화면 플래시·흔들림을 사용. 캡처에는 진행 순간 없음 | 기존 수정 | 높음 | 피격·종료 효과를 다르게 할지 결정. 필요하면 짧은 효과 시트 |
| 일시정지 화면 | 플레이 중 멈춤 | `Assets/Scenes/Cyberpunk.unity`의 `RemakeHUD/PausePanel` | 캡처에서 어두운 오버레이, 청록 제목·계속 버튼, 남색 버튼 | 임시 제작 → 선택 시 신규 제작 | 높음 | 패널 배경과 계속·다시 시작·메인·소리 버튼의 기본/눌림 상태 |
| 결과 화면 | 코어 체력 소진 후 | `Assets/Scenes/Cyberpunk.unity`의 `RemakeHUD/ResultPanel` | 캡처에서 분홍 `ROUND OVER`, 큰 점수, 청록·남색 버튼 | 임시 제작 → 선택 시 신규 제작 | 높음 | 결과 패널 배경, 시간 강조 장식, 다시 도전·메인 버튼. 숫자는 폰트로 유지 권장 |
| 배경음과 효과음 | 타이틀·게임·피격·노드 처리 | `Assets/Audio/Music/bensound-summer.mp3`, `Assets/Audio/Music/bensound-inspire.mp3`, `Assets/Audio/SFX/attackdefence.mp3`, `Assets/Audio/SFX/coreAttack.mp3`, `Assets/Audio/SFX/node_explosion.mp3`, `Assets/Audio/SFX/Original/Lazer.mp3` | 현재 씬·맵 데이터에 연결. 듣기 시험은 하지 않음 | 기존 그대로 | 보통 | 교체할 경우 타이틀/플레이 음악과 원형 파괴/빔 차단/코어 피격 소리. 사용 권한도 확인 |
| 도움말·튜토리얼 이미지 | 예전 선택 화면 UI | `Assets/Art/UI/TutorialCards/`, `Assets/Art/UI/TutorialPages/` | 씬에 참조는 있으나 현재 리메이크 메뉴에서 해당 옛 UI 루트는 비활성. 메인 루프 표시 여부 미확인 | 기존 그대로 | 낮음 | 현재 두 화면 작업에는 준비 불필요. 튜토리얼을 다시 열 때 검토 |

## 폴더에서 찾는 방법

게임 에셋의 예전 최상위 폴더는 `00.Scenes`, `01.Scripts`, `02.Sprites`, `03.Prefabs`, `04.Animations`, `05.Musics`, `07.Shaders`, `Effect`, `Flame map Particle`였습니다. 지금은 아래 역할별 폴더로 정리했습니다.

| 찾는 것 | 현재 폴더 | 참고 |
| --- | --- | --- |
| 게임 화면 | `Assets/Scenes` | 빌드 씬은 선택 화면과 Cyberpunk. Flame·이전 씬도 삭제하지 않음 |
| 게임 코드 | `Assets/Scripts/Gameplay`, `Menu`, `Services`, `Shared` | 플레이·메뉴·공용 관리 기능별 |
| 플레이어·선택 모양 | `Assets/Art/Characters/Player`, `Variants`, `OriginalSelection` | `OriginalSelection`의 흰색 설정 아이콘은 현재 선택 씬에서 참조 |
| 배경 | `Assets/Art/Backgrounds/Cyberpunk/Remake`, `Original`, `Assets/Art/Backgrounds/Fire` | `Original`은 출처 구분이며 일부는 현재 씬에서도 참조됨 |
| 메뉴·설정·도움말 그림 | `Assets/Art/UI` | `Settings`, `CharacterSelect`, `OriginalMenu`, `TutorialCards` 등으로 찾기 |
| 코어·노드 그림 | `Assets/Art/Nodes` | Cyberpunk·Fire·기존 원본 구분 |
| 이펙트 | `Assets/VFX` | Cyberpunk·Fire·캐릭터 선택 효과, 파티클·시트 포함 |
| 프리팹 | `Assets/Prefabs` | `Nodes/Cyberpunk`, `Nodes/Flame`, `UI`, `VFX` |
| 음악·효과음 | `Assets/Audio/Music`, `Assets/Audio/SFX` | `Audio/Reference`는 예전 설명 자료 |
| 애니메이션·셰이더 | `Assets/Animations`, `Assets/Shaders` | 노드와 코어 애니메이션 구분 |
| 맵·설정 데이터 | `Assets/Resources/Maps`, `Assets/Resources/PlayerSetting` | Unity의 동적 로딩 경로라 그대로 유지 |

`Original`·`Remake`는 출처와 버전을 구분하는 폴더명입니다. **`Original`이라고 해서 미사용 파일이라는 뜻은 아닙니다.** 이전에 보관한 에셋은 Unity가 임포트하지 않는 프로젝트 바깥쪽 `LegacyAssetArchive`에 그대로 있습니다.

## 이동 기록과 보존 원칙

- Unity `AssetDatabase.MoveAsset`으로 **64번의 이동**을 적용했습니다. 에셋 파일 **356개**, 기존 `.meta` 파일 **448개**의 경로가 바뀌었고 GUID 값은 유지됐습니다. 새 역할 폴더 20개에는 새 폴더 메타가 생성됐습니다.
- 내용이 빈 예전 분류 폴더 6개의 메타는 `LegacyAssetArchive/ReorgEmptyFolders`에 보관했습니다. 이동 전에 수정해야 했던 에디터·테스트·빌드 설정 파일 4개의 원본은 `LegacyAssetArchive/ReorgTextBackup`에 있습니다.
- 처음 이동 방식의 중단 후 생성된 **빈 폴더 메타만** `LegacyAssetArchive/ReorgInterrupted`에 보관했습니다. 그때 옮겨진 7개 폴더는 모두 원위치로 되돌린 뒤 새 방식으로 전체 이동을 완료했습니다.
- 앞서 참조가 없는 것으로 확인해 보관한 파일은 에셋 **94개**, 짝 메타 **103개**, `.DS_Store` **2개**입니다. 이 중 90개는 중복 색상 선택 이미지, 4개는 중복 음원입니다. `Assets/Audio/Reference`의 `Lazer.mp3`와 Flame 음악은 고유 자료라 남겨뒀습니다.
- 파일별 이전·현재 경로, GUID, 새 폴더, 복구용 텍스트 위치는 `docs/folder-reorg-manifest.json`에 있습니다. 복구 시에는 해당 기록을 **역순**으로 적용하고 텍스트 백업을 원래 위치로 돌리면 됩니다. 이전 미사용 파일 보관 기록인 `LegacyAssetArchive/restore-manifest.json`도 유지했습니다. 영구 삭제·Git 커밋·푸시는 하지 않았습니다.

## 특수 폴더와 남겨둔 자료

| 폴더·자료 | 그대로 둔 이유 |
| --- | --- |
| `Assets/Resources` | 코드가 `Maps`, `PlayerSetting/PlayerData`, `PlayerSetting/Language`를 이름으로 로드합니다. 상대 경로를 유지했습니다. DOTween 설정도 이 폴더에 있습니다 |
| `Assets/Editor`, `Assets/Tests/Editor` | Unity의 Editor 전용 컴파일 규칙과 테스트 어셈블리 위치를 지키고, 내부의 씬·그림 경로 문자열만 갱신했습니다 |
| `Assets/WebGLTemplates` | WebGL 템플릿 이름 `PROJECT:CursorDash`를 유지합니다 |
| `Assets/Demigiant`, `NaughtyAttributes`, `TextMesh Pro`, `Plugin`, `Plugins` | DOTween·TMP·외부 DLL·asmdef·플랫폼 임포트 설정이 있는 외부 도구 내부 구조는 그대로 두었습니다 |
| Flame·이전 시작/리플레이 씬, 선택 캐릭터 색상 | 현재 두 화면 외의 자료도 실제 참조 또는 향후 사용 가능성이 있어 보존했습니다 |

## 사용 여부를 더 판단해야 하는 자료

아래는 지금 빌드에 직접 들어가지 않거나 참조가 적어 보이지만, 코드의 동적 로딩·에디터 도구·예전 씬·향후 선택 메뉴에서 쓰일 수 있어 남겨둔 자료입니다. 폴더 이름만으로 미사용으로 판단하지 않았습니다.

| 자료 | 확인된 사실과 판단 |
| --- | --- |
| `Assets/Scenes/Flame.unity`, `Assets/Prefabs/Nodes/Flame`, `Assets/Art/Backgrounds/Fire` | 현재 빌드 씬은 아니지만 맵 데이터와 Flame 관련 자료가 남아 있습니다. 삭제 후보로 확정하지 않았습니다 |
| `Assets/Scenes/00.StartScene.unity`, `Assets/Scenes/ReplayScene.unity` | 현재 빌드 씬은 아닙니다. 이전 시작·리플레이 흐름의 재사용 여부는 게임 방향 결정 후 판단할 수 있습니다 |
| `Assets/Art/Characters/Variants`와 선택 메뉴 그림 | 현재 선택 메뉴 참조와 별도로 향후 캐릭터 선택 확장 가능성이 있어 보존했습니다 |
| `Assets/Prefabs/VFX/NodeEffect.prefab`, 일부 기존 애니메이션·효과 자료, `Assets/Resources/0.txt` | 정적 참조만으로 미사용을 확정하기 어렵습니다. 실행과 도구 경로 확인 후에 판단할 수 있습니다 |
| `Assets/Demigiant`, `Assets/TextMesh Pro`, `Assets/Plugins` | 외부 패키지·플러그인 내부 파일은 이번 정리 대상에서 제외했습니다 |

## 검사 결과와 남은 확인

복제본을 Unity 6000.3.23f1의 숨김 배치 모드로 열어 스크립트 컴파일, 누락 참조 검사를 통과했습니다. 결과는 **씬 6개·프리팹 13개, 누락 스크립트 0·누락 참조 0·누락 셰이더 0·빌드 씬 누락 0**입니다. 기존 Editor 회귀 테스트 **3개 모두 통과**했습니다. 테스트 중 DOTween Safe Mode 경고가 기록됐지만 실패는 없었으며 경고 원인은 별도로 확인하지 않았습니다.

원본에서 이동 파일 **804개**의 기존 GUID 유지, 중복 GUID 0, 옛 경로 문자열 0, 빌드 씬 누락 0을 확인했습니다. 열린 Unity는 새로고침·컴파일 후 준비 상태이며 오류 콘솔 항목은 **0개**였습니다. 사용자의 화면 포커스·마우스·키보드를 쓰는 시험과 실제 기기·WebGL 빌드는 하지 않았습니다. 이전 캡처 4장은 폴더 이동 전의 모습으로, 미관 설명의 참고 자료입니다.
