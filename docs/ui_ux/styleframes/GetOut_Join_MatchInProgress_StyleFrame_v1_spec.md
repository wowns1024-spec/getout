# GetOut Join / Match In Progress Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 `Join / Room Full`의 Panel·Input Error·Focus 구조를 재사용하고, `CanRetry=false` 상태의 공용 Disabled Primary를 적용한 결정형 UI 시안
- 검증 문맥: 방 참가 요청 후 서버가 `MatchInProgress`와 `PreserveRoomCode=true`, `CanRetry=false`를 전달한 상태
- 정적 검토본: `GetOut_Join_MatchInProgress_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-join-match-in-progress-v1.html`

## 목적

입력한 방의 경기가 이미 시작되어 현재 코드로는 참가할 수 없다는 사실을 입력 문맥에서 설명한다. 기존 코드는 실패한 대상을 확인할 수 있도록 보존하되, 같은 코드의 즉시 재시도를 막고 다른 방 코드를 입력하면 새 참가 요청이 가능해지게 한다.

## 구성

- 배경·Panel·이전 탐색·제목·안내 문구: 승인된 `Join / Default`와 동일
- Input 값: `A7K9Q` 유지. 본 검토 Payload는 `PreserveRoomCode=true`다.
- Error Border: Error `#E66050`, `2px`
- Focus Ring: Playful Yellow `#F1D66A`, `2px`, Error Border 바깥에 동시 표시
- Field 상태 아이콘: 오른쪽 `20×20px` 원형 느낌표
- Inline Error: `이미 경기가 시작되었습니다. 다른 방 코드를 입력해 주세요.`
- 붙여넣기: 승인된 `56×56px` Clipboard Icon Button 유지
- Primary Button: `참가`, Disabled. 본 검토 Payload는 `CanRetry=false`다.

## 상태·상호작용 규칙

- `Failure=MatchInProgress`를 이미 경기가 시작된 방으로 설명하며 관전 참가나 대기열을 임의로 제안하지 않는다.
- UI는 실패 종류만으로 입력값 보존과 재시도 가능 여부를 추론하지 않고 `PreserveRoomCode`, `CanRetry`를 그대로 사용한다.
- 본 검토본은 `PreserveRoomCode=true`, `CanRetry=false` Payload를 명시적으로 사용한다.
- 실패 직후 입력한 코드는 유지하고 `참가`를 Disabled해 같은 값의 중복 요청을 막는다.
- 사용자가 입력값을 수정하거나 다른 코드를 붙여넣으면 기존 오류를 제거한다.
- 같은 코드에서는 `CanRetry=false`로 Disabled를 유지하고, 수정한 새 코드에서는 `CanRequestJoin`·Validation·Loading 공통 조건을 통과할 때만 `참가`를 활성화한다.
- 새 코드를 제출하면 승인된 `Loading Indicator / Inline Join` 상태로 전환한다.
- 새 요청이 다시 `MatchInProgress`로 실패하면 동일 Error Layout을 유지하고 전달받은 Flags에 따라 Input과 Button을 갱신한다.
- `CanRetry=true`가 전달되는 구현에서는 같은 Layout을 유지한 채 `참가`만 활성 상태로 표시한다.
- Modal, Toast, 자동 재시도, 관전 참가 Button과 대기시간을 추가하지 않는다.

## 접근성

- Input은 `aria-invalid=true`와 Inline Error의 설명 관계를 제공한다.
- 오류는 `role=alert`에 해당하는 한 번의 상태 변경으로 전달한다.
- Error Color만 사용하지 않고 Field Icon과 문구를 함께 표시한다.
- Focus는 방 코드 Input에 유지되어 사용자가 곧바로 다른 코드를 입력할 수 있다.
- Disabled Button만으로 이유를 전달하지 않고 가까운 Inline Error에서 해결 방법을 설명한다.

## 검토 기준

- 승인된 Join Panel과 오류 정보의 위치·크기가 유지되는가
- 정원 초과와 달리 같은 코드의 즉시 재시도가 막힌 상태로 이해되는가
- 입력 코드는 보존되지만 다른 코드를 입력해야 한다는 다음 행동이 명확한가
- 새 코드를 입력하면 오류가 사라지고 `참가`가 활성화되는가
- 관전 참가·대기열·경기 종료시간처럼 계약에 없는 기능이나 정보가 추가되지 않았는가
- 736, 360, 320px 폭에서 가로 넘침이 없는가

## 승인 기록

- 사용자가 `방 참가 / 이미 시작된 경기` 화면을 승인했다.
- `PreserveRoomCode=true`, `CanRetry=false` 검토 Payload, 같은 코드 참가 비활성화와 다른 코드 입력 시 활성화 동작을 v1 기준으로 확정한다.
