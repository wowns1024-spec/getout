# GetOut UI–Network 데이터 계약 v1.1

> 문서 상태: **Agreed**
> 최초 합의일: 2026-08-21
> v1.1 합의일: 2026-08-25
> UI 담당: E / UX·UI
> Network 담당: J1 / Network
> 관련 Jira: [S15P21E101-30](https://ssafy.atlassian.net/browse/S15P21E101-30), [S15P21E101-53](https://ssafy.atlassian.net/browse/S15P21E101-53)
> 관련 Story: [S15P21E101-17](https://ssafy.atlassian.net/browse/S15P21E101-17)
> 관련 Epic: [S15P21E101-5](https://ssafy.atlassian.net/browse/S15P21E101-5)
> 기준 UI 문서: `docs/UI_UX_STRATEGY.md`
> 검토한 Network 계약: `Network 계약 코드 v4 — 최종본`
> v1.1 변경 근거: [UI_NETWORK_DATA_CONTRACT_v1_1_PROPOSAL.md](./UI_NETWORK_DATA_CONTRACT_v1_1_PROPOSAL.md)

## 1. 목적

이 문서는 시작 화면, 방 참가 화면과 3D 파티 로비를 Unity uGUI로 구현할 때 UI와 Network 모듈 사이에서 사용하는 데이터, 요청, 결과 이벤트와 책임 경계를 정의한다.

UI는 이 계약을 기준으로 바인딩 코드를 작성하고, Network는 합의된 의미와 시그니처를 유지한다. 어느 한쪽에서 계약 변경이 필요하면 상대 담당자에게 먼저 알리고 합의한 뒤 이 문서의 버전과 변경 기록을 갱신한다.

## 2. 계약 상태

| 단계 | 현재 상태 | 의미 |
| --- | --- | --- |
| Agreed | 완료 | UI와 Network가 타입, 의미, 이벤트와 책임 경계에 합의함 |
| Implemented | 미완료 | Network 정식 코드와 UI 바인딩 코드가 저장소에 반영됨 |
| Verified | 미완료 | Host·Client 환경에서 성공, 거절, 오류와 연결 해제 흐름을 검증함 |

`Agreed`는 구현 완료를 뜻하지 않는다. v1 계약 코드는 `Network/dev`에 반영됐지만 v1.1의 `ServiceCapacityReached` 계약과 UI 바인딩은 아직 구현되지 않았다. Network와 UI는 각각 별도 Task와 기능 브랜치에서 구현한 뒤 이 문서의 통합 기록과 상태를 갱신한다.

### 합의 시 검토한 계약 파일

- `NetworkEnums.cs`
- `PlayerId.cs`
- `LobbyDataTypes.cs`
- `ISessionService.cs`
- `ILobbyService.cs`
- `ILobbyLoadoutService.cs`

Network 전달본의 `README.md`는 변경 이력과 검토 상태를 설명하는 참고 자료이며 런타임 계약 파일에는 포함하지 않는다.

### v1.1 합의 시 검토한 Network 구현

- 기준 브랜치와 커밋: `origin/Network/dev` `fbbf18d3`
- `Contracts/NetworkEnums.cs`
- `Contracts/ISessionService.cs`
- `Contracts/LobbyDataTypes.cs`
- `Session/SessionStartOutcome.cs`
- `Session/SessionCoordinator.cs`
- `Session/FusionSessionBackend.cs`
- `Session/SessionServiceDebugGUI.cs`
- `Tests/SessionCoordinatorTests.cs`

### 통합 기록

| 항목 | 링크 또는 값 |
| --- | --- |
| Network v1 구현 | `Network/dev` 반영 완료 |
| Network v1.1 구현 | 미반영 — 별도 Network Task 필요 |
| Network v1.1 MR | 미생성 |
| UI 바인딩 커밋 | 미반영 |
| UI MR | 미생성 |
| 통합 검증 일자 | 미검증 |

## 3. 적용 범위

### 포함

- 시작 화면의 방 만들기 가능 여부와 비동기 상태
- 방 참가 입력 검증, 요청 상태와 오류 결과
- 파티 로비의 방 정보와 플레이어 목록
- 희망 역할, 준비·준비 해제와 게임 시작 요청
- 최종 역할 배정과 5초 카운트다운
- 로비 이탈과 Host 이탈에 따른 방 종료 안내
- 로비 연습용 무기 탄약과 함정 수량
- Network 상태를 UI 문구, 아이콘과 입력 표시로 변환하는 책임
- Scene 전환 시 서비스와 UI 이벤트 구독 생명주기

### 제외

- 본게임 역할별 HUD 데이터 계약
- 설정 저장과 현지화 시스템 자체의 구현
- Steam 친구 초대와 Steam 프로필 이미지 연동
- 공개 서버 브라우저와 자동 매칭
- Host Migration과 재접속
- Player·Interaction 모듈의 실제 이동, 사격, 함정 설치 구현

## 4. 공통 원칙과 책임 경계

| 구분 | 책임 |
| --- | --- |
| Network | Host가 확정한 세션, 방, 플레이어, 권한, 카운트다운과 로비 장비 상태 제공 |
| Network | UI 요청을 검증하고 승인된 상태 또는 명시적인 거절 결과 전달 |
| UI | 전달받은 확정 상태를 표시하고 사용자 입력을 요청 메서드로 전달 |
| UI | 방 코드 입력값과 형식 검증, 모달 표시 여부 등 화면 내부 상태 관리 |
| UI | enum과 식별자를 현지화 키, 사용자 문구, Sprite와 화면 슬롯으로 변환 |
| UI 또는 공통 플랫폼 유틸리티 | 방 코드 복사·붙여넣기 처리 |
| Unity Input System | 현재 키 바인딩을 UI 표시 문자열로 제공 |
| Player·Interaction·입력 시스템 | 이동, 사격, 함정 설치와 카운트다운 입력 잠금의 실제 적용 |
| Host | 우회 요청을 포함한 모든 게임 상태 변경 요청의 최종 검증 |

### 필수 불변 조건

1. UI는 버튼을 눌렀다는 이유만으로 역할, 준비, 경기 시작과 장비 수량을 확정하지 않는다.
2. 요청 성공 후 전달된 확정 상태만 화면에 반영한다.
3. UI 계층에 `PlayerRef`, `NetworkRunner` 등 Photon Fusion 타입을 노출하지 않는다.
4. 사용자 문구는 Network에서 전달하지 않는다. UI가 enum과 식별자를 Unity Localization 키로 변환한다.
5. 내부 예외 메시지와 네트워크 오류 원문을 사용자 화면에 직접 표시하지 않는다.
6. UI는 상태를 매 프레임 폴링하지 않고 이벤트를 받은 뒤 관련 속성을 다시 읽는다.
7. 이벤트 구독은 서비스 주입 이후 시작하고 `OnDisable`에서 반드시 해제한다.
8. `LobbyPermissions.CanStartGame`이 게임 시작 가능 여부의 유일한 기준이다.
9. `CanStartGame == true`이면 `StartBlockedReason == None`이어야 한다.
10. `CanStartGame == false`이면 `StartBlockedReason`은 `None`이 아닌 구체적인 사유여야 한다.
11. `CreateRoomState == Error`이면 `LastCreateRoomFailure`는 `None`이 아니어야 하며, 그 외 상태에서는 `None`이어야 한다.

## 5. 공통 타입

모든 타입의 namespace는 `GetOut.Network`를 사용한다.

### 5.1 열거형

| 타입 | 값 | UI 의미 |
| --- | --- | --- |
| `AsyncOperationState` | `Idle`, `Loading`, `Success`, `Error` | 방 생성·참가 비동기 상태 |
| `RolePreference` | `Homeowner`, `Thief` | 희망 역할이며 최종 역할이 아님 |
| `FinalRole` | `Unassigned`, `Homeowner`, `Thief` | Host가 확정한 최종 역할 |
| `ReadyState` | `Waiting`, `Ready` | 대기 중·준비 완료 |
| `LobbyPhase` | `Waiting`, `Countdown`, `TransitionToGame` | 로비 진행 단계 |
| `CreateRoomFailure` | `None`, `ServiceCapacityReached`, `NetworkError` | 방 생성 결과의 실패 원인 |
| `JoinRoomFailure` | `None`, `InvalidCode`, `NotFound`, `RoomFull`, `MatchInProgress`, `NetworkError`, `ServiceCapacityReached` | 방 참가 결과와 실패 원인 |
| `LobbyExitReason` | `SelfLeft`, `HostLeft`, `NetworkError` | 로비를 벗어난 이유 |
| `StartBlockedReason` | `None`, `NotEnoughPlayers`, `PlayersNotReady`, `NotHost`, `PhaseNotAllowed` | 게임 시작 불가 사유. `NotEnoughPlayers`의 경계는 `LobbyRules.MinPlayersToStart`(현재 2)다 |
| `CountdownAbortReason` | `NotEnoughPlayers`, `SceneTransitionFailed` | 카운트다운 중단 사유. `NotEnoughPlayers`는 머릿수 부족뿐 아니라 집주인 이탈로 구성(집주인 1명·도둑 1명 이상)이 깨진 경우를 포함한다. 코드 조건은 `homeowners == 1 && thieves >= 1`로 문서보다 넓어 집주인이 둘 이상인 배정 오류도 같은 사유로 걸린다 — 배정 규칙을 바꾸는 날 이 줄을 함께 본다. `SceneTransitionFailed`는 카운트다운이 끝난 뒤 Host의 경기 씬 전환이 실패한 경우다 (v1.2, S15P21E101-459 · Network 확인 2026-09-19) |
| `LobbyRequestKind` | `ChangePreferredRole`, `SetReady`, `UnsetReady`, `StartGame`, `LeaveLobby` | 거절된 요청 종류 |
| `RequestRejectionReason` | `NotInLobby`, `PhaseNotAllowed`, `AlreadyReady`, `NotReady`, `NotHost`, `ConditionNotMet` | 요청이 거절된 이유 |

### 5.2 `PlayerId`

- Photon Fusion 플레이어 식별자를 UI에 노출하지 않기 위한 값 타입이다.
- `PlayerId.None`은 미지정 상태이며 값은 `0`이다.
- `IsValid`는 `Value != 0`일 때 `true`다.
- 값은 Host가 부여하며 클라이언트나 UI가 임의로 생성하지 않는다.
- 값 비교를 지원하고 화면에는 원시 숫자 대신 표시 이름을 사용한다.

## 6. 세션 계약

### 6.1 `ISessionService`

| 종류 | 이름 | 의미 |
| --- | --- | --- |
| 속성 | `bool CanCreateRoom` | Network 관점에서 현재 방 생성 요청을 받을 수 있는지 |
| 속성 | `bool CanRequestJoin` | Network 관점에서 현재 방 참가 요청을 받을 수 있는지 |
| 속성 | `AsyncOperationState CreateRoomState` | 방 생성 처리 상태 |
| 속성 | `CreateRoomFailure LastCreateRoomFailure` | 마지막 방 생성 실패 원인. 상태 이벤트를 받은 뒤 조회 |
| 속성 | `AsyncOperationState JoinRoomState` | 방 참가 처리 상태 |
| 이벤트 | `SessionAvailabilityChanged` | 두 가능 여부 중 하나 이상이 바뀌었음을 알림 |
| 이벤트 | `CreateRoomStateChanged` | 방 생성 처리 상태 변경 |
| 이벤트 | `JoinRoomStateChanged` | 방 참가 처리 상태 변경 |
| 이벤트 | `JoinRoomCompleted` | 방 참가 시도의 최종 결과 전달 |
| 이벤트 | `LobbyEntered` | 방 생성 또는 참가 성공 후 로비 진입 요청 |
| 요청 | `RequestCreateRoom()` | 비공개 방 생성 요청 |
| 요청 | `RequestJoinRoom(string roomCode)` | 방 코드 참가 또는 같은 코드 재시도 요청 |

`CanCreateRoom`과 `CanRequestJoin`은 고정값이 아니다. 네트워크 초기화 전과 연결 해제 시 `false`, 초기화 또는 연결 복구 후 `true`로 바뀔 수 있다. UI는 `SessionAvailabilityChanged`를 받으면 두 속성을 함께 다시 읽는다. 개별 변경 이벤트로 나누지 않는다.

`LastCreateRoomFailure`는 새 생성 요청 시작과 `NotifyLobbyExited()`에서 `None`으로 초기화한다. 실패 경로에서는 원인을 먼저 확정한 뒤 `CreateRoomStateChanged(Error)`를 발생시켜, UI가 이벤트 처리 중 확정된 값을 읽을 수 있게 한다. `CreateRoomAsync`의 예외 경로는 `NetworkError`로 확정한다.

### 6.2 UI 버튼 판정

- 방 만들기 버튼 활성화: `CanCreateRoom == true`이고 `CreateRoomState != Loading`
- 방 참가 버튼 활성화: `CanRequestJoin == true`이고 UI 방 코드 형식 검증을 통과했으며 `JoinRoomState != Loading`
- `Loading` 중에는 코드 입력, 붙여넣기와 중복 참가 요청을 막는다.
- 방 코드 형식 규칙은 기획 확정 전까지 UI에서 교체 가능한 검증 정책으로 유지한다.

### 6.3 방 생성 실패 처리

| 실패 | 사용자에게 전달할 의미 | 기본 다음 행동 |
| --- | --- | --- |
| `ServiceCapacityReached` | 서비스 전체의 동시 접속 수용량 초과 | 잠시 후 방 만들기 재시도 |
| `NetworkError` | 일반 연결·인증·타임아웃 또는 그 밖의 생성 실패 | 네트워크 확인 후 재시도 |

UI는 `CreateRoomStateChanged(Error)`에서 `LastCreateRoomFailure`를 읽는다. 생성 경로에는 자동 재시도와 추가 쿨다운을 적용하지 않으며, 버튼 활성화는 기존 `CanCreateRoom`과 `CreateRoomState` 기준을 유지한다.

## 7. 방 참가 결과 계약

### 7.1 `JoinRoomResult`

| 필드 | 의미 |
| --- | --- |
| `JoinRoomFailure Failure` | `None`이면 성공, 그 외 값이면 실패 원인 |
| `bool PreserveRoomCode` | 실패 후 입력한 코드를 유지할지 |
| `bool CanRetry` | 같은 코드로 재시도할 수 있는지 |
| `bool IsSuccess` | `Failure == JoinRoomFailure.None`에서 계산 |

UI는 `Failure`를 사용자 문구로 변환하고 `PreserveRoomCode`, `CanRetry`를 그대로 사용한다. 실패 종류만 보고 두 bool 값을 다시 추론하지 않는다.

### 7.2 사용자 피드백 매핑

| 결과 | 사용자에게 전달할 의미 | 기본 다음 행동 |
| --- | --- | --- |
| `None` | 참가 성공 | 파티 로비로 이동 |
| `InvalidCode` | 방 코드 형식이 올바르지 않음 | 입력창 포커스 후 수정 |
| `NotFound` | 해당 코드의 방을 찾을 수 없음 | 코드 확인 후 재입력 |
| `RoomFull` | 방 정원이 가득 참 | 다른 방 코드 입력 |
| `MatchInProgress` | 이미 경기가 진행 중 | 다른 방 코드 입력 |
| `NetworkError` | 네트워크 문제로 참가 실패 | `CanRetry`가 참이면 재시도 |
| `ServiceCapacityReached` | 서비스 전체의 동시 접속 수용량 초과 | 기존 1초 쿨다운 뒤 같은 코드로 재시도 |

문구는 한국어와 영어 Localization 테이블에서 관리한다.

`ServiceCapacityReached`는 `PreserveRoomCode == true`, `CanRetry == true`로 전달한다. 입력한 방 코드가 오류 원인이 아니므로 보존하고, Photon 전용 추가 쿨다운이나 자동 재시도는 적용하지 않는다. `RoomFull`은 특정 방의 5인 정원이 찬 상태이며 서비스 전체 수용량 초과와 합치지 않는다.

### 7.3 수용량 초과 Localization

| 키 | 한국어 | 영어 |
| --- | --- | --- |
| `ui.session.failure.service_capacity_reached` | 현재 서버 이용자가 많아 접속할 수 없습니다. 잠시 후 다시 시도해 주세요. | The server is currently at capacity. Please try again shortly. |
| `ui.session.failure.network_error` | 연결에 실패했습니다. 네트워크 상태를 확인한 뒤 다시 시도해 주세요. | Connection failed. Check your network and try again. |

`Photon`, `CCU`, `MaxCcuReached`와 요금제 정보는 사용자 문구에 노출하지 않는다.

## 8. 파티 로비 데이터 계약

### 8.1 `LobbyRoomInfo`

모든 클라이언트가 동일하게 보는 방 자체의 사실만 포함한다.

| 필드 | 의미 |
| --- | --- |
| `RoomCode` | 항상 표시하는 방 코드 |
| `RoomName` | 로비 상단에 표시하는 방 이름 |
| `HostPlayerId` | 로비 생명주기 동안 변경되지 않는 방장 식별자 |
| `CurrentPlayerCount` | 현재 참가 인원 |
| `MaxPlayerCount` | 최대 참가 인원, 현재 기준 5명 — 상수는 `LobbyRules.SessionCapacity`(459에서 `RequiredPlayerCount`를 개명) |
| `Phase` | 현재 로비 단계 |
| `AllPlayersReady` | 모든 참가자가 준비 완료인지 |
| `HasDuplicatedHomeownerPreference` | 집주인 희망자가 2명 이상인지 |

Host가 나가면 방장을 교체하지 않고 세션을 종료하며 `LobbyExited(HostLeft)`를 전달한다.

### 8.2 `LobbyPlayerInfo`

| 필드 | 의미 |
| --- | --- |
| `Id` | 플레이어 고유 식별자 |
| `DisplayName` | Host에서 길이, 제어문자와 Rich Text 태그 처리가 끝난 표시 이름 |
| `IsHost` | 방장 표시 기준 |
| `IsSelf` | 자신의 행 강조 기준 |
| `PreferredRole` | 현재 희망 역할 |
| `Ready` | 준비 상태 |
| `FinalRole` | 카운트다운 전 `Unassigned`, 이후 Host가 확정한 역할 |
| `WasRandomlyAssigned` | 희망 역할 중복 또는 집주인 희망자 없음으로 무작위 배정됐는지 |
| `StableOrder` | 모든 클라이언트에서 동일한 플레이어 표시 순서 |

Network는 `Players`를 `StableOrder` 기준으로 정렬해 전달한다. UI는 목록을 다시 정렬하지 않는다. `PlayerListChanged`를 받으면 전체 `Players` 목록을 다시 읽고 화면 행을 갱신한다.

### 8.3 `LobbyPermissions`

현재 클라이언트가 지금 할 수 있는 행동을 Host가 확정해 전달한다.

| 필드 | UI 사용처 |
| --- | --- |
| `CanChangePreferredRole` | 희망 역할 전환 버튼 |
| `CanSetReady` | 준비 버튼 |
| `CanUnsetReady` | 준비 해제 버튼 |
| `CanStartGame` | 게임 시작 버튼 |
| `StartBlockedReason` | 게임 시작 불가 안내 |
| `CanMove` | 이동 입력 상태 표시 |
| `CanShoot` | 사격 입력과 무기 HUD |
| `CanPlaceTrap` | 함정 설치 입력과 함정 HUD |
| `IsInputLocked` | 카운트다운 전체 입력 잠금 표시 |

UI는 `LobbyPhase`나 플레이어 목록을 보고 권한을 재계산하지 않는다. 실제 게임 입력 차단은 UI 버튼만으로 처리하지 않고 Player·Interaction·입력 시스템에서도 적용하며 Host가 우회 요청을 최종 거절한다.

### 8.4 게임 시작 불가 사유 우선순위

앞에 있는 사유가 우선한다.

```text
PhaseNotAllowed
→ NotEnoughPlayers
→ PlayersNotReady
→ NotHost
→ None
```

- 인원이 부족하면 방장 여부와 관계없이 `NotEnoughPlayers`를 받는다.
- 준비가 끝나지 않았으면 방장 여부보다 `PlayersNotReady`를 먼저 받는다.
- `NotHost`는 방 전체의 시작 조건이 충족됐지만 현재 클라이언트가 방장이 아닐 때 사용한다.
- 게임 시작 버튼의 노출 여부는 자신의 `IsHost`로 판단한다. 비방장에게 버튼을 숨기더라도 전체 로비 상태 안내에는 시작 불가 사유를 사용할 수 있다.

## 9. `ILobbyService`

### 9.1 읽기 속성

| 이름 | 의미 |
| --- | --- |
| `Room` | 현재 방 정보 |
| `Players` | `StableOrder`로 정렬된 전체 플레이어 목록 |
| `Permissions` | 현재 클라이언트의 행동 권한 |
| `IsCountdownActive` | 카운트다운 활성 여부 |
| `CountdownRemainingSeconds` | UI가 `5, 4, 3, 2, 1`로 표시할 남은 초 |

### 9.2 상태 이벤트

| 이벤트 | UI 처리 |
| --- | --- |
| `RoomChanged(LobbyRoomInfo)` | 방 정보 갱신 |
| `PlayerListChanged` | 전체 `Players` 재조회 |
| `PermissionsChanged(LobbyPermissions)` | 버튼과 게임 플레이 입력 상태 갱신 |
| `CountdownTicked(int)` | 카운트다운 숫자 갱신 |
| `CountdownAborted(CountdownAbortReason)` | 카운트다운 오버레이와 전환 오버레이를 내리고 로비 조작을 복원한 뒤 사유별 안내 표시. `SceneTransitionFailed`와 `GameSceneTransitionRequested`의 순서 — **Client·Host 모두 중단 사유가 전환 요청 뒤에 온다. 정확히는 한 프레임 뒤다**(S15P21E101-470: Host 에서 전환 실패 알림을 한 프레임 미뤄, 그 프레임의 구독자가 전부 돈 뒤에 나간다. 구독 순서를 바로잡은 것이 아니라 순서에 기대지 않게 만든 것이며, 구독 순서를 뒤집은 판으로 확인했다). **그 한 프레임 동안은 전환 오버레이가 켜져 있다** — 실측에서 화면에 나타나지는 않았으나 존재한다. 그래서 UI 는 중단을 받으면 안내 문구뿐 아니라 **전환 오버레이도 내린다**(v1.2, S15P21E101-459·470 · Network 확인 2026-09-19) |
| `FinalRoleAssigned(FinalRole, bool)` | 현재 클라이언트의 최종 역할과 무작위 배정 여부 표시 |
| `GameSceneTransitionRequested` | 본게임 Scene 전환 시작 |
| `LobbyExited(LobbyExitReason)` | 이탈 이유에 맞는 화면으로 전환 |
| `RequestRejected(LobbyRequestRejection)` | 거절된 요청 종류와 사유에 맞는 피드백 표시 |

### 9.3 사용자 요청

| 메서드 | 의미 |
| --- | --- |
| `RequestChangePreferredRole(RolePreference)` | 희망 역할 변경 요청 |
| `RequestSetReady(bool)` | `true` 준비, `false` 준비 해제 요청 |
| `RequestStartGame()` | Host의 경기 시작 요청 |
| `RequestLeaveLobby()` | 로비 이탈 요청 |

요청 메서드는 결과를 보장하지 않는다. 승인되면 상태 이벤트로, 거절되면 `RequestRejected`로 결과가 돌아온다.

## 10. 요청 거절 계약

`LobbyRequestRejection`은 다음 두 값을 함께 전달한다.

- `Kind`: 어떤 요청이 거절됐는지
- `Reason`: 왜 거절됐는지

UI는 마지막으로 누른 버튼만 보고 거절 대상을 추론하지 않는다. `Kind`와 `Reason` 조합을 Localization 키로 변환해 현재 화면에 짧은 피드백을 표시한 뒤 Network의 확정 상태를 다시 사용한다.

## 11. 최종 역할과 카운트다운

1. 최소 인원(`LobbyRules.MinPlayersToStart`, 현재 2명) 이상 정원(`LobbyRules.SessionCapacity`, 현재 5명) 이하가 입장하고 전원이 준비한다 (2026-09-19 팀 합의, S15P21E101-459).
2. Host가 `RequestStartGame()`을 호출한다.
3. Host가 인원, 준비, 권한과 단계를 검증한다.
4. Host가 최종 역할을 한 번 확정한다.
5. 현재 클라이언트의 역할과 무작위 배정 여부를 `FinalRoleAssigned`로 전달한다.
6. 5초 카운트다운을 시작한다.
7. 카운트다운 동안 이동, 사격, 함정 설치, 역할 변경, 준비 해제와 게임 시작을 모두 잠근다.
8. 5초 후 `GameSceneTransitionRequested`를 전달하고 본게임으로 전환한다.
9. 카운트다운 중 집주인으로 배정된 플레이어가 나가 구성이 깨지면 `CountdownAborted(NotEnoughPlayers)`, 카운트다운이 끝난 뒤 Host의 경기 씬 전환이 실패하면 `CountdownAborted(SceneTransitionFailed)`로 대기 단계에 되돌린다. 두 경우 모두 Host가 신규 접수를 다시 열고 확정 역할을 지운다. `SceneTransitionFailed`가 나오는 경로는 둘뿐이다 — 씬 번호가 빌드 목록 밖, 러너 없음. **`LoadScene` 이후의 비동기 실패는 아직 잡지 않는다** — 전환이 실패해도 이 사유가 오지 않는 경우가 있다 (v1.2, S15P21E101-459 · Network 확인 2026-09-19).

최종 역할은 UI가 무작위로 선택하지 않는다. 로비 장비 구성은 최종 역할 확정으로 바뀌지 않으며, 역할별 장비는 본게임 Scene 진입 시 초기화한다.

## 12. 로비 장비 계약

### 12.1 `WeaponSlotState`

| 필드 | 의미 |
| --- | --- |
| `SlotIndex` | Weapons 목록 안의 안정적인 슬롯 위치 |
| `WeaponId` | UI 에셋과 현지화 이름 조회용 식별자 |
| `CurrentAmmo` | Host가 확정한 현재 탄약 |
| `MaxAmmo` | 인게임 기준 최대 탄약 |
| `CanUse` | 현재 사격 가능 여부 |

### 12.2 `TrapSlotState`

| 필드 | 의미 |
| --- | --- |
| `SlotIndex` | Traps 목록 안의 안정적인 슬롯 위치 |
| `TrapId` | UI 에셋과 현지화 이름 조회용 식별자 |
| `RemainingCount` | Host가 확정한 현재 수량 |
| `MaxCount` | 인게임 기준 최대 수량 |
| `CanPlace` | 현재 설치 가능 여부 |

### 12.3 `SlotIndex` 규칙

1. Weapons와 Traps에서 각각 `0`부터 시작한다.
2. 두 목록은 독립적이므로 무기 0번과 함정 0번이 동시에 존재할 수 있다.
3. 한 목록 안에서 중복되지 않는다.
4. 항목이 N개면 `0`부터 `N-1`까지 빈틈 없이 존재한다.
5. 목록은 `SlotIndex` 오름차순으로 전달되므로 UI가 다시 정렬하지 않는다.
6. 로비 세션 동안 같은 장비는 같은 `SlotIndex`를 유지한다.
7. 수량, `CanUse` 또는 `CanPlace`가 변해도 번호는 바뀌지 않는다.
8. 최종 역할 확정으로 로비 장비 구성이나 슬롯 번호를 바꾸지 않는다.

UI는 로비 진입 시 `SlotIndex`와 화면 슬롯의 매핑을 한 번 만들고 로비를 벗어날 때까지 재사용할 수 있다.

### 12.4 `ILobbyLoadoutService`

| 종류 | 이름 | 의미 |
| --- | --- | --- |
| 속성 | `IReadOnlyList<WeaponSlotState> Weapons` | 슬롯 순으로 정렬된 무기 상태 |
| 속성 | `IReadOnlyList<TrapSlotState> Traps` | 슬롯 순으로 정렬된 함정 상태 |
| 이벤트 | `LoadoutChanged` | 수량 또는 사용 가능 상태 변경 |

`LoadoutChanged`로 장비 목록 구성이 바뀌거나 `SlotIndex`가 다시 부여되지 않는다. UI는 기존 화면 슬롯에 값만 갱신한다.

### 12.5 에셋과 입력 표시

- Network는 `Sprite`, 표시 이름, `iconKey`와 `ShortcutKey`를 전달하지 않는다.
- UI는 `WeaponId`, `TrapId`를 프로젝트 UI 에셋과 Localization 키에 매핑한다.
- UI는 Unity Input System의 현재 바인딩을 읽어 단축키를 표시한다.
- 키 재지정 후에는 Input System의 바인딩 변경을 반영해 표시를 갱신한다.

### 12.6 로비 장비 규칙

- 로비 탄약과 함정 최대 수량은 인게임 지급 수량과 같다.
- 로비에서는 사용한 수량이 자동 충전되지 않는다.
- 수량을 모두 사용하면 더 이상 사격하거나 설치할 수 없다.
- UI는 수량을 직접 차감하거나 보관하지 않는다.
- 플레이어는 무적이지만 상태 이상 효과는 적용된다.
- 본게임 진입 시 로비에서 사용한 수량과 관계없이 역할별 인게임 수량으로 초기화한다.

초기 구현 단계에서는 실제 사격·설치 시스템이 연결되기 전까지 다음 임시 값을 허용한다.

- `CurrentAmmo == MaxAmmo`
- `RemainingCount == MaxCount`
- `CanUse == false`
- `CanPlace == false`
- `LoadoutChanged` 미발생

이는 단계적 구현 상태이며 최종 로비 동작 규칙을 변경하지 않는다.

## 13. 로비 이탈 처리

| 이유 | UI 처리 |
| --- | --- |
| `SelfLeft` | 사용자가 요청한 이탈로 시작 화면 복귀 |
| `HostLeft` | `방이 종료되었습니다.` 안내 후 시작 화면 복귀 |
| `NetworkError` | 네트워크 오류 안내와 가능한 다음 행동 제공 |

MVP에서 Host Migration은 지원하지 않는다.

## 14. Scene과 이벤트 생명주기

| 항목 | 계약 |
| --- | --- |
| 서비스 생성 | `Bootstrap`에서 명시적으로 초기화 |
| 서비스 수명 | 애플리케이션 종료까지 유지하며 Scene 전환 시 파괴하지 않음 |
| 중복 생성 | Bootstrap을 다시 거쳐도 인스턴스 하나만 유지 |
| UI 객체 수명 | 각 Scene에 속하며 Scene 언로드 시 파괴 |
| 서비스 전달 | 각 Scene의 UI 루트에 명시적으로 주입 |
| 구독 | 서비스 주입 이후 또는 `OnEnable`에서 등록 |
| 구독 해제 | `OnDisable`에서 반드시 해제 |
| 접근 방식 | 전역 정적 접근과 Service Locator를 사용하지 않음 |

UI는 처음 구독할 때 현재 속성을 한 번 읽어 화면을 초기화하고, 이후 이벤트를 받은 뒤 관련 속성을 다시 읽는다. 이벤트가 먼저 발생한 뒤 UI가 구독하는 경우에도 현재 속성 조회로 최신 화면을 구성할 수 있어야 한다.

## 15. 구현 및 검증 체크리스트

### Network 구현 확인

- [x] 합의된 v1의 6개 `.cs` 계약 파일이 `Network/dev`에 정식 커밋됐다.
- [ ] `SessionAvailabilityChanged`가 초기화, 연결 해제와 복구 시 발생한다.
- [ ] 플레이어 목록이 모든 클라이언트에서 같은 순서로 전달된다.
- [ ] 요청 승인과 거절 경로가 모두 구현됐다.
- [ ] `CanStartGame`과 `StartBlockedReason` 불변 조건이 유지된다.
- [ ] 카운트다운 중 Host가 게임 플레이 요청을 거절한다.
- [ ] 로비 장비 수량과 사용 가능 상태가 Host 기준으로 전달된다.
- [ ] `ShutdownReason.MaxCcuReached`가 `ServiceCapacityReached`로 변환된다.
- [ ] 매핑되지 않은 `ShutdownReason`이 `[Session]` 경고 로그로 기록된 뒤 `NetworkError`로 변환된다.
- [ ] `SessionServiceDebugGUI`가 개발 빌드에서 `LastCreateRoomFailure`를 표시한다.

### UI 바인딩 확인

- [ ] 이벤트 구독과 해제를 중복 없이 처리한다.
- [ ] `SessionAvailabilityChanged`에서 두 가능 여부를 다시 읽는다.
- [ ] 참가 버튼에 Network 가능 여부와 UI 입력 검증을 함께 적용한다.
- [ ] enum을 한국어·영어 Localization 키로 변환한다.
- [ ] `WeaponId`, `TrapId`를 UI 에셋과 표시 이름에 매핑한다.
- [ ] 단축키를 Input System의 현재 바인딩에서 읽는다.
- [ ] 요청 직후 화면 상태를 낙관적으로 확정하지 않는다.
- [ ] Host 이탈, 네트워크 오류와 요청 거절 피드백을 표시한다.
- [ ] 생성 오류에서 `LastCreateRoomFailure`를 읽어 수용량 초과와 일반 오류를 구분한다.
- [ ] 참가 오류에서 `ServiceCapacityReached` 문구를 표시하고 방 코드를 유지한다.

### 통합 검증

- [ ] 방 생성 성공과 실패 상태를 확인한다.
- [ ] 방 참가 성공과 오류 6종을 확인한다.
- [ ] 2명과 5명의 목록 순서, 희망 역할과 준비 상태를 확인한다.
- [ ] 집주인 희망 중복과 무작위 최종 배정을 확인한다.
- [ ] 비방장, 인원 부족과 준비 미완료 시작 거절을 확인한다.
- [ ] 카운트다운 5초와 전체 입력 잠금을 확인한다.
- [ ] Host 이탈 시 남은 플레이어의 방 종료 안내를 확인한다.
- [ ] 로비 장비 수량 소진과 본게임 진입 시 초기화를 확인한다.
- [ ] 가짜 `ISessionBackend`로 생성·참가 `ServiceCapacityReached` 경로와 기존 1초 참가 쿨다운을 확인한다.

Photon 100 CCU를 실제로 채운 검증은 수행되지 않았다. 실제 환경에서 `ShutdownReason.MaxCcuReached`가 아닌 다른 종료 사유가 관측되면 경고 로그를 근거로 Network 매핑과 이 계약을 다시 검토한다.

## 16. 변경 관리

계약 변경이 필요하면 다음 순서로 처리한다.

1. 변경을 원하는 담당자가 관련 Jira 이슈에 이유와 UI·Network 영향을 기록한다.
2. 양쪽 담당자가 변경할 타입, 의미와 마이그레이션 순서를 합의한다.
3. 이 문서의 버전을 올리고 변경 기록을 추가한다.
4. Network 코드와 UI 바인딩을 정해진 순서로 반영한다.
5. Host와 Client에서 회귀 검증한 뒤 `Verified` 상태를 갱신한다.

합의 없이 필드 이름, enum 값의 의미, 이벤트 발생 시점 또는 책임 주체를 변경하지 않는다.

## 17. 변경 기록

| 버전 | 날짜 | 상태 | 변경 내용 |
| --- | --- | --- | --- |
| v1 | 2026-08-21 | Agreed | UI 연동 요구사항과 Network 계약 코드 v4의 최종 합의 내용 문서화 |
| v1.1 | 2026-08-25 | Agreed | 서비스 전체 수용량 초과를 생성·참가에서 구분하고 디버그 표시·미매핑 종료 사유 경고 로그 범위 확정 |
| v1.2 | 2026-09-20 | UI 반영·Network 확인 완료. ② 순서는 S15P21E101-470(Network) 으로 해소 — Client·Host 모두 「전환 요청 → 한 프레임 뒤 중단」 | 시작 최소 인원 2~5(S15P21E101-459, MR !519)를 반영. `CountdownAbortReason` 표와 `CountdownAborted` 이벤트 행 추가, `NotEnoughPlayers` 뜻 확장과 `SceneTransitionFailed` 신설 기록, 11장 인원 조건과 중단 경로 갱신. Network 코드가 먼저 들어간 변경을 문서가 뒤따른 것이라 합의 절차(16장)와 순서가 다르다 |
