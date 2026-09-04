# GetOut Join / Network Error Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 `Join / Room Full`의 Panel·Input Error·Focus·활성 Primary Button을 그대로 재사용한 결정형 UI 시안
- 검증 문맥: 방 참가 요청 후 서버가 `NetworkError`와 `PreserveRoomCode=true`, `CanRetry=true`를 전달한 상태
- 정적 검토본: `GetOut_Join_NetworkError_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-join-network-error-v1.html`

## 목적

연결·인증·시간 초과 등 방 참가 과정의 일반 네트워크 실패를 입력 문맥에서 설명한다. 입력한 방 코드는 유지하고, 네트워크 상태를 확인한 사용자가 같은 코드로 직접 다시 참가할 수 있게 한다.

## 구성

- 배경·Panel·이전 탐색·제목·안내 문구: 승인된 `Join / Default`와 동일
- Input 값: `A7K9Q` 유지. 본 검토 Payload는 `PreserveRoomCode=true`다.
- Error Border: Error `#E66050`, `2px`
- Focus Ring: Playful Yellow `#F1D66A`, `2px`, Error Border 바깥에 동시 표시
- Field 상태 아이콘: 오른쪽 `20×20px` 원형 느낌표
- Inline Error: `연결에 실패했습니다. 네트워크 상태를 확인한 뒤 다시 시도해 주세요.`
- 붙여넣기: 승인된 `56×56px` Clipboard Icon Button 유지
- Primary Button: `참가`, 활성 상태. 본 검토 Payload는 `CanRetry=true`다.

## 상태·상호작용 규칙

- `Failure=NetworkError`에서는 사용자가 조치할 수 있는 네트워크 확인과 수동 재시도만 안내한다.
- UI는 실패 종류만으로 입력값 보존과 재시도 가능 여부를 추론하지 않고 `PreserveRoomCode`, `CanRetry`를 그대로 사용한다.
- 본 검토본은 `PreserveRoomCode=true`, `CanRetry=true` Payload를 명시적으로 사용한다.
- 실패 직후 입력한 코드와 Input Focus를 유지하고 `참가`를 활성화한다.
- `참가`를 다시 선택하면 승인된 `Loading Indicator / Inline Join`으로 전환한다.
- 입력값을 수정하거나 붙여넣으면 현재 응답과 값의 연결이 끊기므로 오류를 제거한다.
- 같은 코드에서는 `CanRetry`, 수정한 새 코드에서는 `CanRequestJoin`·Validation·Loading 공통 조건으로 `참가` 상태를 다시 계산한다.
- 같은 실패가 돌아오면 Layout과 Focus를 흔들지 않고 동일 Inline Error를 갱신한다.
- 자동 재시도, 추가 Cooldown, 기술 오류 코드, 인증 세부 정보와 원인 추측 문구를 표시하지 않는다.
- `CanRetry=false` Payload에서는 같은 Layout을 유지하고 `참가`만 Disabled로 표시한다.

## 접근성

- Input은 `aria-invalid=true`와 Inline Error의 설명 관계를 제공한다.
- 오류는 `role=alert`에 해당하는 한 번의 상태 변경으로 전달한다.
- Error Color만 사용하지 않고 Field Icon과 문구를 함께 표시한다.
- 오류 응답으로 Focus를 다른 요소로 강제 이동하지 않는다.
- 재시도 가능 여부는 Button 상태뿐 아니라 안내 문구와 함께 이해할 수 있어야 한다.

## 검토 기준

- 승인된 Join Panel과 오류 정보의 위치·크기가 유지되는가
- 입력한 방 코드가 보존되고 즉시 재시도할 수 있는가
- 네트워크 상태 확인과 다음 행동이 기술 용어 없이 이해되는가
- 특정 방 정원 초과·이미 시작된 경기와 원인 문구가 구분되는가
- 자동 재시도·기술 오류 코드·진단 정보처럼 계약에 없는 요소가 추가되지 않았는가
- 736, 360, 320px 폭에서 가로 넘침이 없는가

## 승인 기록

- 사용자가 `방 참가 / 네트워크 오류` 화면을 승인했다.
- `PreserveRoomCode=true`, `CanRetry=true` 검토 Payload, 입력 코드 보존, 네트워크 확인 안내와 같은 코드 수동 재시도를 v1 기준으로 확정한다.
