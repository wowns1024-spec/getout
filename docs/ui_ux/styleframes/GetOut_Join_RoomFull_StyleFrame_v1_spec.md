# GetOut Join / Room Full Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 `Join / Room Not Found`의 Panel·Input Error·Focus·Primary Button을 그대로 재사용한 결정형 UI 시안
- 검증 문맥: 방 참가 요청 후 서버가 `RoomFull`로 응답하고 `PreserveRoomCode=true`, `CanRetry=true`를 전달한 상태
- 정적 검토본: `GetOut_Join_RoomFull_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-join-room-full-v1.html`

## 목적

입력한 특정 방의 5인 정원이 가득 차 참가할 수 없다는 사실을 입력 문맥에서 설명한다. 서비스 전체 수용량 초과와 혼동하지 않고, 기존 코드를 보존한 채 다른 방 코드를 바로 입력하거나 계약이 허용하면 같은 코드로 다시 시도할 수 있게 한다.

## 구성

- 배경·Panel·이전 탐색·제목·안내 문구: 승인된 `Join / Default`와 동일
- Input 값: `A7K9Q` 유지. Style Frame의 Payload는 `PreserveRoomCode=true`를 가정한다.
- Error Border: Error `#E66050`, `2px`
- Focus Ring: Playful Yellow `#F1D66A`, `2px`, Error Border 바깥에 동시 표시
- Field 상태 아이콘: 오른쪽 `20×20px` 원형 느낌표
- Inline Error: 원형 느낌표와 `방이 가득 찼습니다. 다른 방 코드를 입력해 주세요.`
- 붙여넣기: 승인된 `56×56px` Clipboard Icon Button 유지
- Primary Button: `참가`, 활성 상태, `176×56px`. Style Frame의 Payload는 `CanRetry=true`를 가정한다.

## 상태·상호작용 규칙

- `Failure=RoomFull`을 기술 용어 없이 특정 방이 가득 찬 상태로 안내한다.
- UI는 `RoomFull` 값만 보고 코드를 보존하거나 재시도를 활성화하지 않는다. 서버가 전달한 `PreserveRoomCode`, `CanRetry`를 그대로 따른다.
- 본 검토본은 `PreserveRoomCode=true`, `CanRetry=true` Payload를 명시적으로 사용한다.
- 오류는 Input의 Error Border·상태 아이콘·원인과 해결 방법 Text를 함께 사용한다.
- Error와 Focus가 겹치면 Error Border를 유지하고 외부 Yellow Focus Ring을 함께 표시한다.
- 사용자가 입력값을 수정하거나 새 값을 붙여넣으면 기존 오류를 제거한다.
- 같은 코드에서는 `CanRetry`, 수정한 새 코드에서는 `CanRequestJoin`·Validation·Loading 공통 조건으로 `참가` 상태를 다시 계산한다.
- 참가를 다시 요청하면 승인된 `Loading Indicator / Inline Join` 상태로 전환한다.
- 같은 코드로 재시도해 다시 `RoomFull`이 돌아오면 Layout과 Focus를 흔들지 않고 동일 오류만 갱신한다.
- 같은 내용을 Modal, Toast나 서비스 수용량 초과 문구로 중복 표시하지 않는다.

## 접근성

- Input은 `aria-invalid=true`와 Inline Error의 설명 관계를 제공한다.
- 오류는 `role=alert`에 해당하는 한 번의 상태 변경으로 전달한다.
- Error Color만 사용하지 않고 Field Icon과 문구를 함께 표시한다.
- Focus는 방 코드 Input에 유지되어 사용자가 곧바로 다른 코드를 입력할 수 있다.
- 오류가 사라진 뒤에도 Label과 입력 목적은 바뀌지 않는다.

## 검토 기준

- 승인된 Join Panel의 위치·크기·구조가 변하지 않았는가
- 특정 방의 정원 초과와 서비스 전체 수용량 초과가 명확히 구분되는가
- 입력한 코드를 보존하면서 다른 코드 입력을 자연스럽게 유도하는가
- 활성 `참가` Button이 `CanRetry=true` Payload와 일치하는가
- 입력 수정 시 오류가 제거되고 빈 값에서만 Button이 비활성화되는가
- 736, 360, 320px 폭에서 가로 넘침이 없는가

## 승인 기록

- 사용자가 `방 참가 / 정원 초과` 화면을 승인했다.
- 특정 방의 5인 정원 초과 안내, 코드 보존, 다른 코드 입력 유도와 `PreserveRoomCode=true`, `CanRetry=true` 검토 Payload를 v1 기준으로 확정한다.
