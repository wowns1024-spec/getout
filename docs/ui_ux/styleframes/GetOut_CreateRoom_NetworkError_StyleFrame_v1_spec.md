# GetOut 방 만들기 / 네트워크 오류 Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 Main Menu와 `Inline Message v1`, 공용 Loading Indicator를 조합한 결정형 UI 시안
- 검증 문맥: 방 생성 요청이 `NetworkError`로 실패한 직후
- 정적 검토본: `GetOut_CreateRoom_NetworkError_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-create-room-network-error-v1.html`

## 목적

연결·인증·시간 초과 등 방 생성 과정의 일반 네트워크 실패를 하나의 이해 가능한 메시지로 안내한다. 사용할 수 있는 Main Menu를 유지하고, 사용자가 네트워크 상태를 확인한 뒤 같은 `방 만들기` Action으로 직접 재시도하게 한다.

## 화면 구성과 문구

- Main Menu 배경과 전체 메뉴는 그대로 유지한다.
- `방 만들기` 선택 상태와 Keyboard Focus를 유지한다.
- 선택 항목 오른쪽에 승인된 Inline Error의 세로 Error Rule, `28px` Error Icon, 제목과 설명을 배치한다.
- 제목: `방을 만들지 못했습니다.`
- 설명: `네트워크 연결을 확인한 뒤 방 만들기를 다시 선택해 주세요.`
- 별도 Error Card, Modal, Toast, 전체 화면 Dim, 기술 오류 코드와 원인 추측 문구는 표시하지 않는다.

## 공용 컴포넌트 재사용

- 승인된 `방 만들기 / 서비스 수용량 초과`와 동일한 Main Menu·Inline Error·Focus·재시도 구조를 사용한다.
- Error 색상과 원형 느낌표 Icon은 승인된 Error State Foundation을 그대로 사용한다.
- 재시도 요청이 시작되면 승인된 `Loading Indicator / Full-screen Overlay v1`로 다시 전환한다.
- 화면 전용 오류 그림이나 별도 재시도 Button을 만들지 않는다. 선택된 `방 만들기` 메뉴 항목이 재시도 Action을 겸한다.

## 상태·상호작용 규칙

- `CreateRoomStateChanged(Error)`를 받은 뒤 `LastCreateRoomFailure=NetworkError`일 때 표시한다.
- 오류 진입 시 Loading Overlay를 제거하고 Main Menu 입력을 복원한다.
- Focus는 `방 만들기`에 복원하며 Enter, Space 또는 Pointer 선택으로 `RequestCreateRoom()`을 다시 한 번 요청한다.
- 재시도 시 오류 문구를 숨기고 `CreateRoomState=Loading`의 공용 Full-screen Loading Overlay로 전환한다.
- 자동 재시도, 임의 Cooldown, Countdown과 서버에서 제공하지 않은 진단 정보는 추가하지 않는다.
- 같은 실패가 다시 오면 Layout과 Focus를 흔들지 않고 동일한 Inline Error만 갱신한다.
- 다른 Menu Item으로 이동하면 오류는 제거하되, 다시 `방 만들기`를 실행할 수 있다.
- 서비스 전체 수용량 초과는 승인된 `ServiceCapacityReached` Variant의 별도 문구를 사용한다.

## 접근성

- 오류 정보는 `role=alert`, `aria-live=assertive`에 해당하는 한 번의 상태 변경으로 전달한다.
- Error Color만으로 상태를 전달하지 않고 Icon, 제목과 설명을 함께 제공한다.
- 오류 발생 뒤 Focus를 새로운 비정상 요소로 이동하지 않고 원래 실행한 `방 만들기`에 복원한다.
- `방 만들기`의 접근성 이름은 오류 상태에서 `방 만들기 다시 시도`로 제공한다.
- 736px 이하에서는 오류 묶음을 하단 Safe Area로 옮기고 짙은 Navy 배경으로 대비를 보강한다.

## 검토 기준

- 네트워크 실패라는 원인과 사용자가 할 다음 행동이 즉시 이해되는가
- 서비스 수용량 초과와 구조는 같지만 문구로 원인이 구분되는가
- 메인 메뉴와 풍경을 과도하게 가리지 않는가
- 기술 오류 코드·자동 재시도·원인 추측처럼 계약에 없는 정보가 추가되지 않았는가
- 1920, 736, 360, 320px 폭에서 가로 넘침이 없는가

## 승인 기록

- 사용자가 `방 만들기 / 네트워크 오류` 화면을 승인했다.
- 승인된 수용량 초과 Layout 유지, 네트워크 확인 안내, `방 만들기` 재선택 수동 재시도와 기술 오류 코드 미노출을 v1 기준으로 확정한다.
