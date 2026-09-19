# GetOut Lobby Request Rejection UI Mapping v1

- 상태: 사용자 승인
- 작성일: 2026-09-03
- 승인일: 2026-09-03
- 대상 이벤트: `RequestRejected(LobbyRequestRejection)`
- 기준 계약: `docs/contracts/UI_NETWORK_DATA_CONTRACT_v1.md`

## 1. 목적

로비 요청이 Host에서 거절됐을 때 UI가 마지막으로 누른 Button이나 현재 화면만 보고 원인을 추측하지 않도록 `LobbyRequestKind`와 `RequestRejectionReason`을 함께 사용한다. 별도 오류 화면·Modal·Toast를 만들지 않고 승인된 Lobby 상단 안내와 Action 인접 Inline Message를 재사용한다.

## 2. 핵심 원칙

1. 요청 직후 역할·준비·게임 시작·이탈 상태를 낙관적으로 바꾸지 않는다.
2. `RequestRejected`를 받으면 `Kind`로 피드백 위치를 선택하고 `Reason`으로 문구를 선택한다.
3. 피드백을 표시한 뒤 `Room`, `Players`, `Permissions`와 관련 속성을 다시 읽어 Host의 확정 상태를 적용한다.
4. 오류 때문에 Focus를 임의로 빼앗지 않는다. 상태 갱신으로 기존 Control이 사라지면 같은 Action Slot의 대체 Control로 옮긴다.
5. 같은 내용을 Toast·Modal·Banner로 중복 표시하지 않는다.
6. 원인을 조합에서 추론할 수 없으면 일반 거절 문구를 사용하고 원시 enum·예외·기술 코드는 화면에 표시하지 않는다.

## 3. `Kind`별 표시 위치

| `LobbyRequestKind` | 기본 표시 위치 | Focus·복귀 |
| --- | --- | --- |
| `ChangePreferredRole` | 하단 역할 선택 Cluster 바로 위 Action Feedback Slot | 현재 역할 선택 Focus 유지 |
| `SetReady` | 하단 `준비` Action 바로 위 Action Feedback Slot | `준비` Focus 유지 |
| `UnsetReady` | 하단 `준비 해제` Action 바로 위 Action Feedback Slot | `준비 해제` Focus 유지 |
| `StartGame` | 방장용 `경기 시작` Action 바로 위 Action Feedback Slot | `경기 시작` Focus 유지 |
| `LeaveLobby` | 우측 상단 로비 나가기 Control 아래 Inline Message Slot | 로비 나가기 Focus 유지 |

- 해당 Control이 현재 Layout에서 사라졌으면 상단 중앙 Lobby Guidance Slot 아래의 공용 Slim Error Notice를 Fallback으로 사용한다.
- Action Feedback Slot은 Error 아이콘+한 문장으로 구성하고 Layout 공간을 예약해 등장할 때 Button 위치가 움직이지 않게 한다.
- Fallback Slim Notice도 기존 Lobby Guidance와 겹쳐 쌓지 않고 해당 Rail의 한 Slot을 사용한다.

## 4. `Reason` 기본 문구

| `RequestRejectionReason` | 한국어 | 영어 | 처리 |
| --- | --- | --- | --- |
| `NotInLobby` | `현재 로비에 참여 중이 아닙니다.` | `You are no longer in this lobby.` | 현재 Session·Lobby 상태 재조회 |
| `PhaseNotAllowed` | Kind별 현재 단계 문구 사용 | Kind-specific phase message | 권한 재조회, Action 상태 갱신 |
| `AlreadyReady` | Kind별 준비 완료 문구 사용 | Kind-specific already-ready message | 플레이어·권한 재조회 |
| `NotReady` | Kind별 준비 전 문구 사용 | Kind-specific not-ready message | 플레이어·권한 재조회 |
| `NotHost` | Kind별 방장 권한 문구 사용 | Kind-specific host-only message | 방장 정보·권한 재조회 |
| `ConditionNotMet` | Kind별 조건 부족 문구 사용 | Kind-specific unmet-condition message | 관련 확정 상태 재조회 |

## 5. 조합별 Localization 매핑

### 5.1 역할 변경

| Reason | Localization Key | 한국어 | 영어 |
| --- | --- | --- | --- |
| `NotInLobby` | `ui.lobby.request_rejected.change_role.not_in_lobby` | `현재 로비에 참여 중이 아닙니다.` | `You are no longer in this lobby.` |
| `PhaseNotAllowed` | `ui.lobby.request_rejected.change_role.phase` | `지금은 역할을 변경할 수 없습니다.` | `You can't change roles right now.` |
| `AlreadyReady` | `ui.lobby.request_rejected.change_role.already_ready` | `준비를 해제한 뒤 역할을 변경해 주세요.` | `Cancel ready before changing roles.` |
| `ConditionNotMet` | `ui.lobby.request_rejected.change_role.condition` | `현재 조건에서는 역할을 변경할 수 없습니다.` | `You can't change roles in the current state.` |

### 5.2 준비

| Reason | Localization Key | 한국어 | 영어 |
| --- | --- | --- | --- |
| `NotInLobby` | `ui.lobby.request_rejected.ready.not_in_lobby` | `현재 로비에 참여 중이 아닙니다.` | `You are no longer in this lobby.` |
| `PhaseNotAllowed` | `ui.lobby.request_rejected.ready.phase` | `지금은 준비할 수 없습니다.` | `You can't ready up right now.` |
| `AlreadyReady` | `ui.lobby.request_rejected.ready.already_ready` | `이미 준비를 완료했습니다.` | `You are already ready.` |
| `ConditionNotMet` | `ui.lobby.request_rejected.ready.condition` | `준비 조건이 충족되지 않았습니다.` | `The ready requirements are not met.` |

### 5.3 준비 해제

| Reason | Localization Key | 한국어 | 영어 |
| --- | --- | --- | --- |
| `NotInLobby` | `ui.lobby.request_rejected.unready.not_in_lobby` | `현재 로비에 참여 중이 아닙니다.` | `You are no longer in this lobby.` |
| `PhaseNotAllowed` | `ui.lobby.request_rejected.unready.phase` | `지금은 준비를 해제할 수 없습니다.` | `You can't cancel ready right now.` |
| `NotReady` | `ui.lobby.request_rejected.unready.not_ready` | `현재 준비 상태가 아닙니다.` | `You are not ready.` |
| `ConditionNotMet` | `ui.lobby.request_rejected.unready.condition` | `현재 조건에서는 준비를 해제할 수 없습니다.` | `You can't cancel ready in the current state.` |

### 5.4 경기 시작

| Reason | Localization Key | 한국어 | 영어 |
| --- | --- | --- | --- |
| `NotInLobby` | `ui.lobby.request_rejected.start.not_in_lobby` | `현재 로비에 참여 중이 아닙니다.` | `You are no longer in this lobby.` |
| `PhaseNotAllowed` | `ui.lobby.request_rejected.start.phase` | `지금은 경기를 시작할 수 없습니다.` | `You can't start the match right now.` |
| `NotHost` | `ui.lobby.request_rejected.start.not_host` | `방장만 경기를 시작할 수 있습니다.` | `Only the host can start the match.` |
| `ConditionNotMet` | 아래 `StartBlockedReason` 문구 사용 | 구체적인 시작 불가 사유 | Specific start-blocked reason |

`StartGame + ConditionNotMet`에서는 일반 문구를 바로 표시하지 않고 최신 `Permissions.StartBlockedReason`을 다시 읽는다.

| `StartBlockedReason` | Localization Key | 한국어 | 영어 |
| --- | --- | --- | --- |
| `NotEnoughPlayers` | `ui.lobby.start_blocked.not_enough_players` | `인원이 부족해 아직 경기를 시작할 수 없습니다.` | `Not enough players to start the match yet.` |
| `PlayersNotReady` | `ui.lobby.start_blocked.players_not_ready` | `모든 플레이어가 준비해야 합니다.` | `All players must be ready.` |
| `NotHost` | `ui.lobby.start_blocked.not_host` | `방장만 경기를 시작할 수 있습니다.` | `Only the host can start the match.` |
| `PhaseNotAllowed` | `ui.lobby.start_blocked.phase` | `지금은 경기를 시작할 수 없습니다.` | `You can't start the match right now.` |
| `None` 또는 알 수 없음 | `ui.lobby.request_rejected.start.condition` | `경기 시작 조건이 충족되지 않았습니다.` | `The match-start requirements are not met.` |

`NotEnoughPlayers` 문구에는 숫자를 적지 않는다. 시작 최소 인원이 5명에서 2명(2~5명 시작)으로 바뀌었고(S15P21E101-459, 2026-09-19 팀 합의), 그 값의 주인은 Network의 `LobbyRules.MinPlayersToStart`다. 숫자를 보여 주려면 그 상수를 읽어 문구를 만들고, 문서에는 숫자를 박지 않는다.

### 5.5 로비 나가기

| Reason | Localization Key | 한국어 | 영어 |
| --- | --- | --- | --- |
| `NotInLobby` | `ui.lobby.request_rejected.leave.not_in_lobby` | `현재 로비에 참여 중이 아닙니다.` | `You are no longer in this lobby.` |
| `PhaseNotAllowed` | `ui.lobby.request_rejected.leave.phase` | `지금은 로비를 나갈 수 없습니다.` | `You can't leave the lobby right now.` |
| `ConditionNotMet` | `ui.lobby.request_rejected.leave.condition` | `로비 나가기 요청을 처리하지 못했습니다.` | `The leave-lobby request could not be completed.` |

### 5.6 카운트다운 중단 안내 (참고)

`CountdownAborted(CountdownAbortReason)`는 `RequestRejected`가 아니지만 같은 Toast 슬롯을 쓰므로 문구를 여기 함께 둔다. UI는 이 이벤트에서 카운트다운 오버레이와 전환 오버레이를 내리고 로비 조작을 복원한 뒤 아래 문구를 표시한다.

| `CountdownAbortReason` | Localization Key | 한국어 | 영어 |
| --- | --- | --- | --- |
| `NotEnoughPlayers` | `ui.lobby.countdown_aborted.not_enough_players` | `플레이어가 나가서 카운트다운이 취소되었습니다.` | `The countdown was cancelled because a player left.` |
| `SceneTransitionFailed` | `ui.lobby.countdown_aborted.scene_transition_failed` | `경기 화면을 불러오지 못해 카운트다운이 취소되었습니다. 방장에게 알려 주세요.` | `The countdown was cancelled because the match scene could not be loaded. Please let the host know.` |
| 그 외 | `ui.lobby.countdown_aborted.generic` | `경기 시작 카운트다운이 취소되었습니다.` | `The match countdown was cancelled.` |

`NotEnoughPlayers`는 머릿수 부족뿐 아니라 집주인 이탈로 구성이 깨진 경우에도 온다(S15P21E101-459). 두 경우 모두 「플레이어가 나가서」가 참이라 문구를 나누지 않는다. `SceneTransitionFailed`의 원인은 빌드 목록·러너 같은 설정 문제라 플레이어가 고칠 수 없다 — 「다시 시도」가 아니라 「방장에게 알린다」를 다음 행동으로 적는다. 코드 반영은 UX/UI/dev에 그 열거값이 동기화된 뒤다(2026-09-19 문구 확정).

## 6. 정의되지 않은 조합

enum 타입상 전달 가능하지만 위 표에 없는 조합은 UI가 의미를 만들어내지 않는다.

- Localization Key: `ui.lobby.request_rejected.generic`
- 한국어: `요청을 처리하지 못했습니다.`
- 영어: `The request could not be completed.`
- 화면에는 원시 `Kind`, `Reason`, Exception과 Network 내부 메시지를 표시하지 않는다.
- 개발 로그에는 `[UI][LobbyRequestRejected] Unexpected combination: {Kind}/{Reason}`를 한 번 기록해 Network 계약 불일치를 확인할 수 있게 한다.
- 일반 문구 표시 뒤에도 해당 `Kind`와 관련된 최신 확정 상태를 다시 읽는다.

## 7. 표시 수명과 반복 처리

- Inline Message와 Fallback Slim Notice는 기본 `2초` 동안 표시한다.
- 같은 `Kind+Reason`이 표시 중 다시 오면 새 항목을 쌓거나 Motion을 다시 실행하지 않고 표시 시간만 다시 시작한다.
- 다른 거절이 오면 기존 Slot 내용을 즉시 교체한다. 여러 오류를 Queue하지 않는다.
- 관련 상태가 먼저 바뀌어 사유가 해소되면 `2초`를 기다리지 않고 피드백을 제거한다.
- `LobbyExited`가 오면 거절 피드백을 즉시 제거하고 Host Left 또는 Network Error Exit Notice가 우선한다.
- Countdown·Role Intro 중 늦은 요청 거절이 오면 상단 중앙 Fallback Slot에만 표시하며 Role Intro의 Focus·Countdown을 바꾸지 않는다.
- Reduce Motion에서는 Fade를 제거하되 `2초` 확인 시간과 중복 억제 규칙은 유지한다.

## 8. Focus와 접근성

- 요청 거절 자체는 Keyboard Focus를 이동시키지 않는다.
- 상태 재조회 뒤 기존 Focus Control이 비활성·제거되면 같은 Slot의 현재 유효 Control로 Focus를 옮긴다. 예: `준비`가 `준비 해제`로 교체되면 그 위치를 유지한다.
- 같은 Slot에 대체 Control이 없으면 Lobby UI의 첫 번째 유효 Action으로 이동하며 World-space Marker에는 Focus를 주지 않는다.
- 피드백은 Error 아이콘과 Text를 함께 사용하고 색상만으로 전달하지 않는다.
- Screen Reader에는 같은 문구를 한 번만 알리고 반복 이벤트는 횟수로 다시 읽지 않는다.
- Exit Notice 또는 Scene 전환이 시작되면 해당 화면의 Focus·입력 규칙이 이 문서보다 우선한다.

## 9. 구현·QA 체크리스트

- [ ] `Kind`를 마지막 클릭 Control로 추론하지 않는다.
- [ ] `Kind`별 표시 위치와 `Reason`별 Localization Key를 함께 사용한다.
- [ ] 요청 직후 역할·준비·게임 시작 상태를 낙관적으로 확정하지 않는다.
- [ ] 거절 뒤 최신 `Room`, `Players`, `Permissions`를 다시 읽는다.
- [ ] `StartGame + ConditionNotMet`에서 `StartBlockedReason`을 구체적으로 표시한다.
- [ ] 같은 피드백을 Toast·Modal로 중복 표시하지 않는다.
- [ ] 같은 이벤트 반복 시 Slot을 쌓거나 Motion을 Queue하지 않는다.
- [ ] 정의되지 않은 조합은 일반 문구와 개발 로그로 처리한다.
- [ ] Host Left·Network Error Exit Notice가 거절 피드백보다 우선한다.
- [ ] 한국어·영어 장문, Keyboard·Pointer와 Reduce Motion 상태를 확인한다.

## 10. 승인 기록

- 2026-09-03 사용자 승인
- 2026-09-19 사용자 확정: 5.6 카운트다운 중단 안내 문구(`SceneTransitionFailed` 포함). 코드 반영은 동기화 뒤
- `Kind`별 표시 위치, `Reason`별 한·영 문구, `StartBlockedReason` 구체화, 2초 표시·반복 억제와 Focus 유지 규칙을 구현 기준으로 확정한다.
