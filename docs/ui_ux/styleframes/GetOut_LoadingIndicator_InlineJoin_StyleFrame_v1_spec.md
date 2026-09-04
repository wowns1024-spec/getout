# GetOut Loading Indicator / Inline Join Style Frame v1

- 상태: 사용자 승인
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 Panel·Input Field·Primary Button·Spinner v1을 조합한 결정형 UI 시안
- 검증 문맥: 방 코드 참가 요청
- 정적 검토본: `GetOut_LoadingIndicator_InlineJoin_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-join-inline-loading-v1.html`

## 목적

서버 응답 시간을 알 수 없는 방 참가 요청에서 현재 화면과 입력값을 유지하면서 요청이 접수되었고 처리 중임을 알린다. 전체 화면 Overlay를 열지 않고 참가 Panel 안의 Primary Button 영역에서만 Inline Loading을 표시한다.

## 구성

- Panel: `560px`, Warm Ivory Surface, Ink Navy Border
- Input: 입력한 방 코드 `A7K9Q` 유지, Loading 중 편집·Focus 비활성화
- Primary Button: `184×56px`, Loading 전후 크기 고정
- Spinner: `24×24px`, Warm Ivory Contrast Variant, `800ms` Linear Rotation
- Button Label: `참가 중…`
- 기본 상태 문구: `방 정보를 확인하고 있어요.`
- 장기 대기 문구: `평소보다 오래 걸리고 있어요.`

## 상태 규칙

- 요청 접수 즉시 Input과 Button의 중복 입력을 차단한다.
- 요청 시작 후 `200ms` 안에 완료되면 Spinner를 표시하지 않는다.
- `200ms`가 지나면 Button Label을 Spinner와 `참가 중…` 조합으로 전환한다.
- 한 번 나타난 Indicator는 최소 `400ms` 동안 유지한다.
- `5초` 이상 지속되면 Helper Text만 장기 대기 문구로 바꾸고 실패로 단정하지 않는다.
- Reduce Motion에서는 Spinner 회전을 제거하고 정적인 Ring과 상태 Text를 유지한다.
- 성공 결과가 확정돼도 중간 화면으로 돌아가지 않고 `LobbyEntered`에서 로비 UI 적용이 끝날 때까지 Loading과 입력 잠금을 유지한다. 별도 성공 Toast는 표시하지 않는다.
- 실패하면 Loading을 종료하고 기존 Input Error·Inline Message 규칙으로 전환한다. 입력값 보존과 같은 코드 재시도 여부는 `JoinRoomResult.PreserveRoomCode`, `CanRetry`를 그대로 따른다.

## 검토 기준

- 참가 요청 때문에 전체 화면을 불필요하게 가리지 않는가
- Loading 전후 Panel·Input·Button 위치와 크기가 움직이지 않는가
- 방 코드가 Loading 중에도 읽을 수 있는가
- Spinner와 `참가 중…`이 하나의 처리 상태로 읽히는가
- 장기 대기 문구가 실패나 남은 시간을 추측하지 않는가
- 모션 감소 상태에서도 Loading임을 Text로 판단할 수 있는가
