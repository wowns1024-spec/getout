# GetOut Join / Service Capacity Reached Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 `Join / Network Error`의 Panel·Input Error·Focus·활성 Primary Button을 그대로 재사용한 결정형 UI 시안
- 검증 문맥: 방 참가 요청 후 서버가 `ServiceCapacityReached`와 `PreserveRoomCode=true`, `CanRetry=true`를 전달하고 기존 참가 재시도 제한이 끝난 상태
- 정적 검토본: `GetOut_Join_ServiceCapacityReached_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-join-service-capacity-v1.html`

## 목적

입력한 특정 방이 아니라 서비스 전체의 동시 접속 수용량이 초과되어 참가할 수 없다는 사실을 입력 문맥에서 설명한다. 입력 코드는 보존하고, 사용자가 잠시 후 같은 코드로 직접 다시 참가할 수 있게 한다.

## 구성

- 배경·Panel·이전 탐색·제목·안내 문구: 승인된 `Join / Default`와 동일
- Input 값: `A7K9Q` 유지. 계약에 따라 `PreserveRoomCode=true`다.
- Error Border: Error `#E66050`, `2px`
- Focus Ring: Playful Yellow `#F1D66A`, `2px`, Error Border 바깥에 동시 표시
- Field 상태 아이콘: 오른쪽 `20×20px` 원형 느낌표
- Inline Error: `현재 접속 인원이 많습니다. 잠시 후 다시 시도해 주세요.`
- 붙여넣기: 승인된 `56×56px` Clipboard Icon Button 유지
- Primary Button: `참가`, 활성 상태. 계약에 따라 `CanRetry=true`이며 본 검토본은 기존 재시도 제한이 끝난 시점을 표시한다.

## 상태·상호작용 규칙

- `Failure=ServiceCapacityReached`를 특정 방의 정원 초과인 `RoomFull`과 다른 서비스 전체 수용량 문제로 안내한다.
- 계약에 따라 입력한 방 코드를 보존하고 같은 코드의 수동 재시도를 허용한다.
- 기존 참가 요청의 1초 재시도 제한만 따르고 Photon 전용 추가 Cooldown이나 화면 전용 대기시간을 만들지 않는다.
- 재시도 제한 중에는 공용 Disabled Button을 사용하되 Countdown이나 임의 남은 시간을 표시하지 않는다.
- 제한이 끝난 뒤 `참가`를 선택하면 승인된 `Loading Indicator / Inline Join`으로 전환한다.
- 입력값을 수정하거나 붙여넣으면 현재 응답과 값의 연결이 끊기므로 오류를 제거한다.
- 같은 코드에서는 기존 1초 제한과 `CanRetry`, 수정한 새 코드에서는 `CanRequestJoin`·Validation·Loading 공통 조건으로 `참가` 상태를 다시 계산한다.
- 같은 실패가 돌아오면 Layout과 Focus를 흔들지 않고 동일 Inline Error를 갱신한다.
- 자동 재시도, 기술 오류 코드, `Photon`, `CCU`, 요금제와 서버 수치 정보를 표시하지 않는다.

## 접근성

- Input은 `aria-invalid=true`와 Inline Error의 설명 관계를 제공한다.
- 오류는 `role=alert`에 해당하는 한 번의 상태 변경으로 전달한다.
- Error Color만 사용하지 않고 Field Icon과 문구를 함께 표시한다.
- 오류 응답으로 Focus를 다른 요소로 강제 이동하지 않는다.
- 재시도 제한 중 Disabled 상태의 이유는 동일 Inline Error 문맥과 시스템 상태로 전달하며 Countdown을 요구하지 않는다.

## 검토 기준

- 승인된 Join Panel과 오류 정보의 위치·크기가 유지되는가
- `방이 가득 찼습니다`가 아니라 전체 접속 인원이 많다는 의미로 이해되는가
- 입력한 방 코드가 보존되고 제한 이후 같은 코드로 재시도할 수 있는가
- 추가 Cooldown·자동 재시도·서버 수치처럼 계약에 없는 요소가 추가되지 않았는가
- 긴 안내 문구가 1920px에서 어색하게 한 글자만 줄바꿈되지 않는가
- 736, 360, 320px 폭에서 가로 넘침이 없는가

## 승인 기록

- 사용자가 `방 참가 / 서비스 수용량 초과` 화면을 승인했다.
- 전체 접속 인원 초과 안내, 코드 보존, 기존 재시도 제한 이후 같은 코드 수동 재시도와 추가 Countdown 미표시를 v1 기준으로 확정한다.
