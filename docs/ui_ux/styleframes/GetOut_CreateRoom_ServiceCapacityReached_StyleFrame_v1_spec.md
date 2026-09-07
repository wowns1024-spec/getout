# GetOut 방 만들기 / 서비스 수용량 초과 Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 Main Menu와 `Inline Message v1`, 공용 Loading Indicator를 조합한 결정형 UI 시안
- 검증 문맥: 방 생성 요청이 `ServiceCapacityReached`로 실패한 직후
- 정적 검토본: `GetOut_CreateRoom_ServiceCapacityReached_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-create-room-capacity-error-v1.html`

## 목적

서비스 전체 동시 수용량을 초과해 방을 만들 수 없다는 사실과 다음 행동을 현재 `방 만들기` 문맥에서 설명한다. 사용할 수 있는 메인 메뉴를 오류 화면이나 Modal로 덮지 않고, 사용자가 잠시 후 같은 메뉴 항목을 다시 선택해 재시도할 수 있게 한다.

## 화면 구성과 문구

- Main Menu 배경과 전체 메뉴는 그대로 유지한다.
- `방 만들기` 선택 상태와 Keyboard Focus를 유지한다.
- 선택 항목 오른쪽에 승인된 Inline Error의 세로 Error Rule, `28px` Error Icon, 제목과 설명을 배치한다.
- 제목: `지금은 방을 만들 수 없습니다.`
- 설명: `접속 인원이 많습니다. 잠시 후 방 만들기를 다시 선택해 주세요.`
- 별도 Error Card, Modal, Toast, 전체 화면 Dim, 오류 코드와 고정 대기시간은 표시하지 않는다.

## 공용 컴포넌트 재사용

- 화면을 계속 사용할 수 있는 단일 행동 실패이므로 전체 Content Error State가 아니라 `Inline Message v1 / Error`를 사용한다.
- Error 색상과 원형 느낌표 Icon은 승인된 Error State Foundation을 그대로 사용한다.
- 재시도 요청이 시작되면 승인된 `Loading Indicator / Full-screen Overlay v1`로 다시 전환한다.
- 화면 전용 오류 그림, 배너 또는 새로운 재시도 Button을 만들지 않는다. 선택된 `방 만들기` 메뉴 항목이 재시도 Action을 겸한다.

## 상태·상호작용 규칙

- `CreateRoomStateChanged(Error)`를 받은 뒤 `LastCreateRoomFailure=ServiceCapacityReached`일 때 표시한다.
- 오류 진입 시 Loading Overlay를 제거하고 Main Menu 입력을 복원한다.
- Focus는 `방 만들기`에 복원하며 Enter, Space 또는 Pointer 선택으로 `RequestCreateRoom()`을 다시 한 번 요청한다.
- 재시도 시 오류 문구를 숨기고 `CreateRoomState=Loading`의 공용 Full-screen Loading Overlay로 전환한다.
- 자동 재시도, 임의 Cooldown, Countdown과 서버에서 제공하지 않은 남은 시간은 추가하지 않는다.
- 같은 실패가 다시 오면 Layout과 Focus를 흔들지 않고 동일한 Inline Error만 갱신한다.
- 다른 Menu Item으로 이동하면 오류는 제거하되, 다시 `방 만들기`를 실행할 수 있다.
- `NetworkError`는 같은 구조에서 원인 문구만 교체하는 다음 Variant로 분리한다.

## 접근성

- 오류 정보는 `role=alert`, `aria-live=assertive`에 해당하는 한 번의 상태 변경으로 전달한다.
- Error Color만으로 상태를 전달하지 않고 Icon, 제목과 설명을 함께 제공한다.
- 오류 발생 뒤 Focus를 새로운 비정상 요소로 이동하지 않고 원래 실행한 `방 만들기`에 복원한다.
- `방 만들기`의 접근성 이름은 오류 상태에서 `방 만들기 다시 시도`로 제공한다.
- 736px 이하에서는 오류 묶음을 하단 Safe Area로 옮기고 짙은 Navy 배경으로 대비를 보강한다.

## 검토 기준

- 메인 메뉴와 풍경을 과도하게 가리지 않으면서 실패 원인이 읽히는가
- 오류가 `방 만들기` Action에 연결된 것으로 이해되는가
- 별도 재시도 Button 없이 선택된 `방 만들기`를 다시 누르는 흐름이 자연스러운가
- 자동 재시도·고정 대기시간·오류 코드처럼 계약에 없는 정보가 추가되지 않았는가
- 1920, 736, 360, 320px 폭에서 가로 넘침이 없는가

## 승인 기록

- 사용자가 `방 만들기 / 서비스 수용량 초과` 화면을 승인했다.
- Main Menu 유지, Inline Error, `방 만들기` 재선택 수동 재시도와 계약에 없는 대기시간 미표시를 v1 기준으로 확정한다.
