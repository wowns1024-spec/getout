# Lobby UI 통합 전달서

> 관련 Story: S15P21E101-81
> 관련 Task: S15P21E101-82
> 대상 MR: GitLab !57
> UI 소유 Scene: `Assets/Scenes/UI/Lobby.unity`

## 1. 전달 범위

- `Lobby.unity`: Main Menu, Join Room, Party Lobby, Countdown, Transition Loading 진입점
- `LobbyUiRoot.prefab`: UI Controller와 Network 바인딩 위치
- `GetOut.UI`: `GetOut.Network` 계약만 참조하며 Fusion은 참조하지 않음
- `LobbyUiController.Local Preview Enabled`: Network 없이 화면을 확인하는 로컬 더미 모드

UI는 `Bootstrap`, `NetworkServices`, `NetworkRunner`, `NetworkObject`, `GAME.unity`를 소유하거나 생성하지 않는다.

## 2. 개발자 연결 위치

`LobbyUiRoot.prefab`의 루트에는 다음 두 컴포넌트가 있다.

1. `LobbyUiController`
2. `LobbyUiIntegrationSlot`

Network 담당자가 제공하는 얇은 바인더는 같은 루트에 추가한다. 바인더 코드는 `GetOut.UI` 어셈블리 안에 두며, `LobbyUiIntegrationSlot.Controller`를 참조한다. 실제 서비스 연결 시 `LobbyUiController`의 `Local Preview Enabled`를 해제한다.

바인더는 `OnEnable`에서 이벤트를 구독하고 `OnDisable`에서 반드시 해제한다. Network 서비스와 Fusion 컴포넌트를 `Lobby.unity`에 추가하지 않는다.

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
| `SessionAvailabilityChanged` | `CanCreateRoom`, `CanRequestJoin`을 다시 읽어 버튼 상태 갱신 |
| `CreateRoomStateChanged` | 생성 로딩·오류 표시. 오류에서는 `LastCreateRoomFailure`를 읽음 |
| `JoinRoomStateChanged` | 참가 로딩 상태 표시 |
| `JoinRoomCompleted` | 실패 문구, 방 코드 보존, 재시도 가능 여부 반영 |
| `LobbyEntered` | `PresentLobbyEntered()` |
| `RoomChanged`, `PlayerListChanged`, `PermissionsChanged` | 방 정보·머리 위 플레이어 상태·버튼 권한 갱신 |
| `CountdownTicked` | `PresentCountdownTick(seconds)` |
| `CountdownAborted` | 사유를 Localization 문구로 바꿔 `PresentCountdownAborted(ko, en)` |
| `FinalRoleAssigned` | 카운트다운 역할 문구 갱신 |
| `GameSceneTransitionRequested` | `PresentGameSceneTransitionRequested()` 후 Network 전환 코드가 Game 씬 로드 |
| `LobbyExited`, `RequestRejected` | 사유를 Localization 문구로 바꿔 안내 표시 |

현재 Task는 정적 UI와 연결 지점 전달 범위다. 플레이어 목록·권한·세션 오류를 실제 데이터로 그리는 얇은 바인더는 Network 담당 제공 뼈대에 맞춰 Step 8에서 연결한다.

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

- [ ] `Lobby.unity`가 단독으로 열림
- [ ] `LobbyUiRoot.prefab` 인스턴스가 Scene 루트에 있음
- [ ] Local Preview에서 Main → Join 또는 Party Lobby → Countdown → Transition 확인
- [ ] 실제 바인더 연결 전 `Local Preview Enabled` 해제
- [ ] 바인더가 UI 어셈블리 안에 있고 `GetOut.Network`만 참조
- [ ] `OnEnable`/`OnDisable` 이벤트 구독 대칭 확인
- [ ] `Lobby.unity`에 Network/Fusion 컴포넌트가 없는지 확인
- [ ] Bootstrap·Game 씬은 각 소유자가 수정
- [ ] Host 1명과 Client 4명으로 생성·참가·준비·시작·이탈 검증

## 7. 현재 검증 범위와 남은 작업

완료:

- Unity C# 컴파일
- `LobbyUiController` 1개
- `LobbyUiIntegrationSlot` 1개와 Controller 참조
- Network/Fusion 컴포넌트 0개
- UI Scene과 Prefab 생성

Step 8 이후 검증:

- 실제 Session/Lobby 이벤트 바인딩
- Bootstrap(0) → Lobby(1) → Game(2) 전환
- Host 이탈과 생성·참가 오류 표시
- 5인 접속 및 카운트다운 중 입력 잠금
