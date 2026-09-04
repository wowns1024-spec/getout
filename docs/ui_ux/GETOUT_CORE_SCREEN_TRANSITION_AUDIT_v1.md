# GetOut 핵심 화면 연결 규칙 점검 v1

- 상태: 사용자 승인
- 점검일: 2026-09-02
- 승인일: 2026-09-03
- 범위: Main Menu, Create Room, Join Room, Lobby Waiting·Ready·Countdown, Role Intro
- 제외: 설정(사용자 요청으로 보류), Match Result(경기 기록 데이터 계약 확정 뒤 재설계)

## 1. 목적

승인된 화면이 개별 시안으로만 남지 않도록 실제 Network 상태, Focus, 입력 잠금과 Scene 전환 규칙을 한 흐름으로 연결한다. 이 문서는 새 화면이나 새 게임 규칙을 추가하지 않으며, `GAME_RULES.md`, `UI_NETWORK_DATA_CONTRACT_v1.md`와 승인된 Style Frame 사이의 중복·누락·충돌을 점검한 결과를 기록한다.

## 2. 적용 우선순위

구현 중 표현이 충돌하면 다음 순서로 판단한다.

1. 사용자가 마지막으로 확정한 규칙
2. `GAME_RULES.md`
3. `docs/contracts/UI_NETWORK_DATA_CONTRACT_v1.md`
4. 이 연결 규칙 점검 문서
5. 승인된 화면별 Specification과 `UI_UX_TONE_AND_MANNER.md`
6. 과거 Wireframe·Prompt·정적 Style Frame

정적 Style Frame의 예시 Payload나 화면 문구가 Network 계약의 동적 값을 고정하지 않는다.

## 3. 전체 연결 요약

| 시작 상태 | 발생 조건 | 표시 상태 | 입력·Focus | 다음 상태 |
| --- | --- | --- | --- | --- |
| Main Menu | `방 만들기` 실행 가능 | Create Room Loading | 모든 메뉴 입력 즉시 잠금 | `LobbyEntered` 또는 생성 실패 |
| Create Room Loading | `LobbyEntered` | Loading 유지 후 Lobby 적용 | 중복 요청 차단 | Lobby 현재 Snapshot |
| Create Room Loading | `CreateRoomState=Error` | Capacity 또는 Network Inline Error | `방 만들기` Focus 복원 | 수동 재시도 또는 다른 메뉴 |
| Main Menu | `코드로 참가` 선택 | Join Default | 방 코드 Input 초기 Focus | Invalid 또는 Join Loading |
| Join Default·Error | 유효 코드 제출 | Inline Join Loading | Input·붙여넣기·참가 잠금 | `LobbyEntered` 또는 Join 실패 |
| Join Loading | `JoinRoomCompleted(IsSuccess)` | Loading 유지 | 중복 입력 차단 | `LobbyEntered` 대기 |
| Join Loading | 실패 결과 | 해당 Inline Error | Payload 기준 코드·재시도·Focus | 수정 또는 수동 재시도 |
| Lobby Waiting | 준비 요청 승인 | Lobby Ready | 역할 변경만 잠금, 연습 조작 유지 | 준비 해제 또는 Countdown |
| Lobby Waiting·Ready | Host 시작 승인 | Countdown Shell + Role Intro | 모든 로비·Gameplay 입력 잠금 | 5초 뒤 Scene 전환 |
| Countdown | `GameSceneTransitionRequested` | Scene 전환 | 잠금 유지 | 역할별 60초 준비 단계 |
| Lobby | `LobbyExited` | 이유별 복귀·안내 | 로비 입력 종료 | Main Menu 또는 Network 안내 |

## 4. 방 만들기 연결 규칙

1. 화면 활성화 때 `CanCreateRoom`과 `CreateRoomState`를 먼저 읽고 이후 상태 이벤트를 구독한다.
2. `CanCreateRoom == true && CreateRoomState != Loading`일 때만 `RequestCreateRoom()`을 한 번 호출한다.
3. 요청 접수 즉시 Main Menu의 Pointer·Keyboard·언어 변경·`Esc`를 잠근다. Overlay는 `200ms`가 넘을 때만 표시하지만 입력 잠금은 지연하지 않는다.
4. `LobbyEntered`가 오면 Lobby Scene과 UI Root가 최신 Snapshot을 적용할 때까지 Loading을 유지한다. 전환 직전 Main Menu가 잠깐 다시 보이지 않게 한다.
5. 실패하면 Overlay를 제거하고 `LastCreateRoomFailure`를 읽어 `ServiceCapacityReached` 또는 `NetworkError` Inline Error로 전환한다.
6. 실패 Focus는 `방 만들기`로 복원한다. 다만 재요청은 그 시점의 `CanCreateRoom`과 `CreateRoomState` 조건을 다시 통과해야 한다.
7. 새 생성 요청과 `NotifyLobbyExited()`에서 이전 생성 실패 표시를 초기화한다.
8. 자동 재시도, 임의 Cooldown, 진행률과 남은 시간은 추가하지 않는다.

## 5. 방 참가 연결 규칙

### 5.1 진입과 제출

1. Join 진입 시 방 코드 Input에 초기 Focus를 둔다.
2. UI Validation Policy를 통과하지 못하면 요청을 보내지 않고 `Invalid Code`를 표시한다.
3. Network가 `InvalidCode`를 반환한 경우에도 같은 시각 Variant를 사용하고 방 코드 Input으로 Focus를 이동한다.
4. 제출 가능 조건은 `CanRequestJoin == true`, `JoinRoomState != Loading`, 현재 Validation 통과를 모두 만족해야 한다.
5. 유효 코드 제출 즉시 Input·붙여넣기·참가를 잠그고 Inline Loading으로 전환한다.

### 5.2 성공과 실패

1. `JoinRoomCompleted(IsSuccess=true)`는 성공 결과 확정에 사용하고, 실제 화면 이동은 `LobbyEntered`에서 한 번만 실행한다.
2. 성공 Toast나 중간 성공 화면은 만들지 않는다. Lobby가 적용될 때까지 Inline Loading과 입력 잠금을 유지한다.
3. 실패하면 Loading을 종료하고 `Failure`에 맞는 승인된 Inline Error를 표시한다.
4. 입력값 보존은 `PreserveRoomCode`, 같은 코드 재시도 가능 여부는 `CanRetry`를 그대로 사용한다. 실패 종류만으로 재계산하지 않는다.
5. 같은 실패 코드가 그대로 입력된 경우 `CanRetry=false`면 참가를 비활성화한다. 사용자가 다른 유효 코드로 바꾸면 새 요청으로 판단해 공통 제출 조건으로 다시 계산한다.
6. `PreserveRoomCode=false`면 Input을 비우고 Focus를 Input에 둔다. `true`면 현재 Focus를 불필요하게 이동하지 않는다. 단, `InvalidCode`는 계약에 따라 Input Focus를 보장한다.
7. 수정·붙여넣기로 값이 달라지면 이전 서버 오류를 제거하고 현재 Validation 결과를 표시한다.
8. `ServiceCapacityReached`는 계약의 `PreserveRoomCode=true`, `CanRetry=true`와 기존 1초 재시도 제한을 사용한다. 추가 Countdown·자동 재시도는 만들지 않는다.

### 5.3 실패 Variant 누락 점검

| `JoinRoomFailure` | 승인된 화면 | 점검 결과 |
| --- | --- | --- |
| `InvalidCode` | Join / Invalid Code | 있음. Client·Server 형식 오류 공용 |
| `NotFound` | Join / Room Not Found | 있음 |
| `RoomFull` | Join / Room Full | 있음 |
| `MatchInProgress` | Join / Match In Progress | 있음 |
| `NetworkError` | Join / Network Error | 있음 |
| `ServiceCapacityReached` | Join / Service Capacity Reached | 있음 |

`None`은 별도 성공 화면 없이 Lobby로 이동하므로 누락으로 보지 않는다.

## 6. Lobby에서 Role Intro까지 연결 규칙

1. `LobbyEntered` 뒤 UI는 이벤트만 기다리지 않고 `Room`, `Players`, `Permissions`, `IsCountdownActive`, `CountdownRemainingSeconds`를 즉시 읽는다. 늦게 구독해도 최신 상태로 구성한다.
2. Waiting에서는 권한 Metadata에 따라 희망 역할, 준비와 Host 시작 Action을 표시한다. UI가 인원·준비 상태를 보고 권한을 자체 계산하지 않는다.
3. Ready에서는 희망 역할 변경만 잠그고 이동·사격·함정 설치를 포함한 로비 연습 Gameplay는 Countdown 전까지 유지한다.
4. Host 시작 승인이 완료되면 Host가 최종 역할을 한 번 확정하고 `FinalRoleAssigned`를 전달한 뒤 5초 Countdown을 시작한다.
5. Countdown 시작 즉시 이동·사격·함정 설치·역할 변경·준비 해제·게임 시작을 모두 잠근다. Crosshair와 하단 Interactive HUD는 숨기고 주변 Lobby 정보는 Context 수준으로 약화한다.
6. **Lobby Countdown과 Role Intro는 두 개의 연속 5초 화면이 아니다.** Lobby Countdown은 입력 잠금·HUD 약화·배경 Dim을 담당하는 기반 상태이고, 승인된 Role Intro가 같은 5초 동안 표시되는 실제 전면 콘텐츠다.
7. Role Intro의 Compact Countdown 하나만 `5→1`로 갱신한다. 과거 Lobby Countdown Style Frame의 큰 중앙 숫자·별도 최종 역할·입력 잠금 묶음을 동시에 겹쳐 표시하지 않는다.
8. 역할 안내를 위해 별도 대기시간을 추가하거나 닫기·건너뛰기 Action을 만들지 않는다.
9. 5초 뒤 `GameSceneTransitionRequested`에서 Scene 전환을 시작하고 입력 잠금을 유지한다. Scene 적용 뒤 역할별 장비를 초기화하고 60초 준비 단계로 진입한다.
10. UI는 최종 역할, 무작위 배정 여부, Countdown 종료와 Scene 전환 시점을 자체 추론하지 않는다.

## 7. Scene·Focus·중복 이벤트 공통 규칙

- 각 Scene UI는 서비스 주입 뒤 이벤트를 구독하고 즉시 현재 속성을 한 번 읽는다.
- `OnDisable`에서 구독을 해제해 Scene 재진입 때 같은 전환이 중복 실행되지 않게 한다.
- 성공 결과 이벤트와 Scene 전환 이벤트가 함께 오더라도 화면 이동은 전용 전환 이벤트에서 한 번만 처리한다.
- 화면 이동이 시작되면 이전 화면의 Pointer·Keyboard Input Scope를 즉시 닫고, 새 UI Root가 준비된 뒤 새 화면의 초기 Focus를 설정한다.
- 요청 중 `Esc`, Enter 연타, Pointer Double Click과 붙여넣기 반복으로 같은 Network 요청이 두 번 전달되지 않게 한다.
- Reduce Motion은 Fade·Spinner 표현만 바꾸며 입력 잠금, Focus, 상태 판정과 이벤트 순서는 바꾸지 않는다.

## 8. 점검 결과

### 완료

- Create Room의 Loading·성공 이동·실패 2종과 Focus 복원 연결이 모두 마련됐다.
- Join의 Default·Inline Loading·실패 6종과 성공 Lobby 이동이 모두 마련됐다.
- Waiting·Ready·Countdown의 권한 차이와 5초 전체 입력 잠금이 Network 계약과 일치한다.
- Role Intro의 60초 준비 안내는 `GAME_RULES.md`와 일치한다.
- Countdown과 Role Intro가 같은 5초를 공유하도록 정리해 중복 대기시간과 중복 콘텐츠를 제거했다.

### 승인 완료 및 구현 QA

1. `LobbyExited(HostLeft)`의 `방이 종료되었습니다.` 전용 Style Frame v1이 사용자 승인됐다.
2. `LobbyExited(NetworkError)`의 로비 문맥 전용 Style Frame v1이 사용자 승인됐다.
3. `RequestRejected(Kind, Reason)`의 Localization 문구·표시 위치·Focus 규칙을 `GETOUT_LOBBY_REQUEST_REJECTION_MAPPING_v1.md`로 작성했고 사용자 승인됐다.
4. 실제 Unity 연결 뒤 키보드 연타, 늦은 이벤트 구독, Scene 전환 직전 Loading Flash와 Countdown 중 입력 우회에 대한 통합 QA가 필요하다.

## 9. 다음 권장 작업

핵심 화면 재설계와 문서 연결 점검은 완료됐다. 실제 Unity 연결 뒤 키보드 연타, 늦은 이벤트, Scene 전환과 입력 우회 통합 QA는 구현 단계에서 진행한다.
