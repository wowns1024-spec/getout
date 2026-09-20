# Lobby UI 통합 전달서

> 관련 Story: S15P21E101-81
> 관련 Task: S15P21E101-82
> 최초 구현 MR: GitLab !57
> 바인더 통합 브랜치: `fix/S15P21E101-82-lobby-network-binder`
> UI 소유 Scene: `Assets/Scenes/UI/Lobby.unity`

## 1. 전달 범위

- `Lobby.unity`: Main Menu, Join Room, Party Lobby, Countdown, Transition Loading 진입점
- `LobbyUiRoot.prefab`: UI Controller와 Network 바인딩 위치
- `GetOut.UI`: `GetOut.Network` 계약만 참조하며 Fusion은 참조하지 않음
- `LobbyUiController.Local Preview Enabled`: Network 없이 화면을 확인하는 로컬 더미 모드

UI는 `Bootstrap`, `NetworkServices`, `NetworkRunner`, `NetworkObject`, `GAME.unity`를 소유하거나 생성하지 않는다.

## 2. 개발자 연결 위치

`LobbyUiRoot.prefab`의 루트에는 다음 세 컴포넌트가 있다.

1. `LobbyUiController`
2. `LobbyUiIntegrationSlot`
3. `LobbyNetworkBinder`

Network 담당자가 제공한 얇은 바인더를 같은 루트에 추가했다. 바인더 코드는 `GetOut.UI` 어셈블리 안에 있으며, `LobbyUiIntegrationSlot.Controller`를 참조한다. `NetworkServices`를 찾으면 `LobbyUiController`의 Local Preview를 자동으로 끄고, Lobby Scene을 단독 실행해 서비스를 찾지 못하면 미리보기를 유지한다.

바인더는 `Start`에서 이벤트를 구독하고 `OnDestroy`에서 해제한다. Network 서비스와 Fusion 컴포넌트를 `Lobby.unity`에 추가하지 않는다.

## 3. UI 요청 → Network 호출

| `LobbyUiController` 이벤트 | Network 호출 |
| --- | --- |
| `CreateRoomRequested` | `ISessionService.RequestCreateRoom()` |
| `JoinRoomRequested(roomCode)` | `ISessionService.RequestJoinRoom(roomCode)` |
| `PreferredRoleRequested(role)` | `ILobbyService.RequestChangePreferredRole(role)` |
| `ReadyStateRequested(ready)` | `ILobbyService.RequestSetReady(ready)` |
| `StartGameRequested` | `ILobbyService.RequestStartGame()` |
| `LeaveLobbyRequested` | `ILobbyService.RequestLeaveLobby()` |

요청 직후 UI 상태를 성공으로 확정하지 않는다. 확정 화면은 Network 이벤트를 받은 뒤 갱신한다.

## 4. Network 이벤트 → UI 표시

| Network 이벤트 또는 값 | UI 처리 |
| --- | --- |
| `SessionAvailabilityChanged` | 값을 다시 읽어 `PresentSessionAvailability(canCreateRoom, canRequestJoin)` |
| `CreateRoomStateChanged` | `PresentCreateRoomState(state, LastCreateRoomFailure)` |
| `JoinRoomStateChanged` | `PresentJoinRoomState(state)` |
| `JoinRoomCompleted` | `PresentJoinRoomCompleted(result)` |
| `LobbyEntered` | `PresentLobbyEntered()` |
| `RoomChanged` | `PresentRoom(room)` |
| `PlayerListChanged` | `PresentPlayers(players)` — Network가 전달한 순서를 그대로 사용 |
| `PermissionsChanged` | `PresentPermissions(permissions)` |
| `CountdownTicked` | `PresentCountdownTick(seconds)` |
| `CountdownAborted` | `PresentCountdownAborted(reason)` — enum을 UI가 한영 문구로 변환. 사유는 `NotEnoughPlayers`(머릿수 부족 또는 집주인 이탈)와 `SceneTransitionFailed`(씬 전환 실패) 둘이다. 뒤엣것은 `GameSceneTransitionRequested` 뒤에 오므로 UI가 전환 오버레이도 내린다 (S15P21E101-459) |
| `FinalRoleAssigned` | `PresentFinalRole(role, wasRandomlyAssigned)` |
| `GameSceneTransitionRequested` | `PresentGameSceneTransitionRequested()` 후 Network 전환 코드가 Game 씬 로드 |
| `LobbyExited` | `PresentLobbyExited(reason)` |
| `RequestRejected` | `PresentRequestRejected(rejection)` |

`LobbyUiController`는 Network 계약 타입을 그대로 받지만 서비스를 직접 소유하지 않는다. 실제 이벤트 구독과 서비스 메서드 호출은 Network 담당자가 제공하는 얇은 바인더가 수행한다.

`JoinRoomResult.PreserveRoomCode`가 `false`일 때만 입력한 코드를 지운다. `RoomFull`처럼 코드가 유효한 실패에서는 코드를 유지해 재입력 부담을 만들지 않는다. `CanRetry`가 `false`이면 같은 입력으로 즉시 재요청하지 못하게 하고, 사용자가 코드를 수정하면 새 요청을 허용한다.

## 5. Scene 및 Build 순서

통합 담당자가 최종 확정할 Build 목록은 다음 순서다.

```text
Bootstrap (0) → Lobby (1) → Game (2)
```

- `Bootstrap`: Network 담당 또는 팀에서 확정한 소유자가 `NetworkServices`를 배치
- `Lobby`: UI 소유. Network 오브젝트 없음
- `Game`: Leveldesign 소유. UI 담당자가 직접 수정하지 않음

Fusion 전환 코드는 Scene 이름을 추측하지 않고 팀에서 확정한 Build Index 또는 SceneRef를 사용한다.

## 6. 개발자 전달 체크리스트

- [x] `Lobby.unity`가 단독으로 열림
- [x] `LobbyUiRoot.prefab` 인스턴스가 Scene 루트에 있음
- [x] Local Preview에서 Main → Join 또는 Party Lobby → Countdown → Transition 확인
- [x] 바인더가 서비스 연결 시 Local Preview를 자동으로 해제
- [x] 바인더가 UI 어셈블리 안에 있고 `GetOut.Network`만 참조
- [x] `Start`/`OnDestroy` 이벤트 구독과 해제 대칭 확인
- [x] `Lobby.unity`에 Network/Fusion 컴포넌트가 없는지 확인
- [ ] Bootstrap·Game 씬은 각 소유자가 수정
- [ ] Host 1명과 Client 4명으로 생성·참가·준비·시작·이탈 검증

## 7. 현재 검증 범위와 남은 작업

완료:

- Unity C# 컴파일
- `LobbyUiController` 1개
- `LobbyUiIntegrationSlot` 1개와 Controller 참조
- `LobbyNetworkBinder` 1개를 Integration Slot과 같은 Prefab 루트에 부착
- `UX/UI/dev`와 `Network/dev` 결합 상태에서 Unity C# 컴파일 및 Prefab 설치 검증
- Network/Fusion 컴포넌트 0개
- UI Scene과 Prefab 생성

Step 8 이후 검증:

- Bootstrap(0) → Lobby(1) → Game(2) 전환
- Host 이탈과 생성·참가 오류 표시
- 5인 접속 및 카운트다운 중 입력 잠금

현재 `UX/UI/dev` 단독에는 바인더가 사용하는 `NetworkServices.Lobby`, `NetworkServices.LobbyAvailable` 구현이 없다. 이 API는 `Network/dev`의 `8bd0206f`에 포함되어 있으므로, MR 병합과 CI 검증은 해당 Network 변경이 공통 기준 브랜치에 반영된 뒤 진행한다.

## 8. UI 리소스 보완 (2026-08-31)

이번 보완 파일을 받을 때 스크립트만 복사하지 말고 다음 에셋과 `.meta`를 함께 포함한다.

* `Assets/TextMesh Pro`: 현재 uGUI 패키지에 동봉된 TMP Essential Resources. Examples & Extras는 제외.
* `Assets/UI/Fonts`: Noto Sans KR 원본, OFL 라이선스, 출처·해시 기록.
* `Assets/UI/Resources/UI/Fonts`: 프로젝트 원본을 참조하는 Dynamic TMP 폰트.
* `Assets/UI/Resources/UI/Sprites`: 프로젝트 소유 RoundedPanel 9-slice.
* `Assets/StreamingAssets/ThirdPartyNotices`: 게임 배포에 포함되는 Noto 라이선스.

OS 폰트 생성과 `UI/Skin/UISprite.psd` 조회를 제거했다. TMP Settings/폰트가 없으면 구체적인 오류를 남기고 UI 루트를 비활성화해 연쇄 예외를 막는다. 패널 스프라이트만 누락된 경우 경고 후 단색 사각형으로 표시한다. 정상 배포에서는 에셋 누락을 허용하지 않으며 에디터 검증에서 실패 처리한다.

Unity 메뉴:

1. `GetOut > UI > Prepare Lobby Resources`: 처음 준비하거나 누락 에셋을 복구. 기존 폰트와 패널은 덮어쓰지 않는다.
2. `GetOut > UI > Validate Lobby Resources`: 설정·폰트 원본·9-slice·라이선스 확인.
3. `GetOut > UI > Validate Lobby Text Coverage`: UI 소스의 한·영 및 기호 글리프 확인.
4. `GetOut > UI > Validate Lobby View Construction`: 모든 로비 텍스트 생성 확인.

리소스가 커밋에 포함되면 팀원이 매번 TMP를 수동 임포트하거나 폰트를 OS에 설치할 필요가 없다. `Prepare Lobby Resources`는 패키지 버전/manifest를 변경하지 않는다. 배치 실행에서는 비동기 임포트를 기다리는 `GetOut.UI.Editor.LobbyUiResourceBuilder.PrepareBatch`를 사용하고 `-quit`를 넣지 않는다.

검증 환경·범위·남은 제약은 [UI 리소스 수정 검증 기록](UI_RESOURCE_FIX_VALIDATION.md)을 따른다. Bootstrap, GAME, 기존 Prefab, Network 소스와 UI/Network 계약은 이번 보완에서 변경하지 않았다.

### Task 102: 2-Font 기반 확장

Task 82의 위 리소스 보완을 보존한 별도 로컬 작업본에서 Noto Sans KR 400/500/700과 Black Han Sans 400 원본 및 TMP 에셋을 준비했다. `Assets/UI/Fonts`와 `StreamingAssets/ThirdPartyNotices`에는 두 폰트의 라이선스가 모두 있어야 한다. `Prepare Lobby Resources`는 기존 GUID를 유지하고 Noto의 400/500/700 Weight Table을 실제 원본 에셋으로 연결한다.

`GetOut > UI > Validate Font Foundations`로 원본·라이선스 해시, 타입 토큰 7개와 실제 굵기 연결을 검사한다. 로비가 빌드 목록에 포함되면 빌드 전에도 이 검사를 수행한다. `LobbyUiTokens.TypeStyle.LineHeight`는 디자인 명세 값이며 TMP의 추가 행간 값에 그대로 대입하면 안 된다. 화면별 타입 적용은 Task 103 범위다.

검증 결과와 Git 전달 상태를 구분한다. Task 82 리소스 변경은 선행 커밋 `caf9a76d`로 분리했으며 Task 102 파일은 그 위에 전달한다. 위 Task 82 기록과 구별되는 검증 결과·의존 변경·후속 작업은 [폰트 기반 정비 검증 기록](UI_FONT_FOUNDATIONS_VALIDATION.md)을, 최신 푸시·MR 상태는 Task 102 Jira 댓글과 실제 Git 이력을 따른다.
