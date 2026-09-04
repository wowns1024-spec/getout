# GetOut Join / Room Not Found Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 `Join / Default`에 Input Error+Focus와 활성 Primary Button을 적용한 결정형 UI 시안
- 검증 문맥: 방 참가 요청 후 서버가 `NotFound`, `PreserveRoomCode=true`, `CanRetry=true`를 전달한 검토 Payload
- 정적 검토본: `GetOut_Join_RoomNotFound_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-join-room-not-found-v1.html`

## 목적

참가 실패 뒤 화면·Panel·입력값을 그대로 유지하고, 실패 원인과 사용자가 바로 할 수 있는 다음 행동을 방 코드 Input에 가장 가까운 문맥에서 설명한다. 전체 화면 Error State·Modal·Toast를 추가하지 않아 코드 수정과 재시도를 막지 않는다.

## 구성

- 배경·Panel·이전 탐색·제목·안내 문구: 승인된 `Join / Default`와 동일
- Input 값: `A7K9Q` 유지. Style Frame 검토용 예시이며 실제 코드 길이·형식을 확정하지 않음
- Error Border: Error `#E66050`, `2px`
- Focus Ring: Playful Yellow `#F1D66A`, `2px`, Error Border 바깥에 동시 표시
- Field 상태 아이콘: 오른쪽 `20×20px` 원형 느낌표
- Inline Error: 원형 느낌표와 `방을 찾을 수 없습니다. 코드를 다시 확인해 주세요.`
- 붙여넣기: 기존 `56×56px` Clipboard Icon Button 유지
- Primary Button: `참가`, 활성 상태, `176×56px`

## 상태·상호작용 규칙

- 본 검토 Payload의 `PreserveRoomCode=true`에 따라 서버 응답 전 입력한 방 코드를 유지한다. 다른 Payload에서는 전달값을 그대로 따른다.
- 존재하지 않는 방은 화면 전체 Error State가 아니라 방 코드 Field의 Inline Error로 표시한다.
- 오류는 Error Border·상태 아이콘·원인과 해결 방법 Text를 함께 사용하며 색상만으로 전달하지 않는다.
- Error와 Focus가 겹치면 Error Border를 유지하고 외부 Yellow Focus Ring을 함께 표시한다.
- 서버 오류 응답 자체가 Focus를 강제로 빼앗지 않는다. Style Frame은 사용자가 코드 수정을 시작해 Input에 Focus가 있는 상태를 보여준다.
- 사용자가 입력값을 수정하거나 새 값을 붙여넣으면 이전 서버 응답이 더 이상 현재 값에 해당하지 않으므로 Inline Error를 제거한다.
- 같은 코드에서는 `CanRetry`, 수정한 새 코드에서는 `CanRequestJoin`·Validation·Loading 공통 조건으로 `참가` 상태를 다시 계산한다.
- 다시 참가를 요청하면 승인된 `Loading Indicator / Inline Join` 상태로 전환한다.
- 동일 실패가 돌아오면 Layout과 Focus를 흔들지 않고 같은 Error Border와 Inline Message를 다시 표시한다.
- 같은 내용을 Modal이나 Toast로 중복 표시하지 않는다.

## 오류 Variant 확장 원칙

같은 Layout과 Input 상태를 유지하고 Inline Message만 서버의 구분 가능한 실패 이유에 맞게 교체한다.

- 잘못된 코드: 코드 형식 또는 입력 누락을 직접 설명하고 수정 요청
- 방을 찾을 수 없음: `방을 찾을 수 없습니다. 코드를 다시 확인해 주세요.`
- 인원 초과: 방이 가득 찼음을 설명하고 다른 방 코드 요청
- 이미 시작된 경기: 이미 경기가 시작되어 참가할 수 없음을 설명
- 네트워크 오류: 연결 상태 확인과 재시도 안내

서버가 실패를 구분하지 못하는 경우 임의 원인을 단정하지 않고 일반 네트워크 오류 문구를 사용한다.

## 검토 기준

- Default 화면과 Panel 위치·크기가 바뀌지 않는가
- 입력한 코드를 그대로 읽고 즉시 수정할 수 있는가
- Error Border·아이콘·문구와 Yellow Focus Ring이 서로 충돌하지 않는가
- 오류 문구가 원인과 다음 행동을 한 문맥에서 설명하는가
- 활성 `참가` Button이 재시도 행동으로 자연스럽게 읽히는가
- 오류 때문에 저택 배경이나 화면 전체를 불필요하게 가리지 않는가
