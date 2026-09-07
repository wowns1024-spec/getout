# GetOut Join / Invalid Code Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 `Join / Match In Progress`의 Panel·Input Error·Focus·Disabled Primary 구조를 재사용한 입력 검증 시안
- 검증 문맥: 입력한 값이 현재 교체 가능한 방 코드 검증 정책을 통과하지 못한 상태
- 정적 검토본: `GetOut_Join_InvalidCode_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-join-invalid-code-v1.html`

## 목적

방 참가 요청을 보내기 전에 입력값이 현재 방 코드 형식 정책에 맞지 않음을 Input 문맥에서 설명한다. 오류 원인을 서버·방 상태로 오인하지 않게 하고, 사용자가 값을 수정하거나 새 코드를 붙여넣어 검증을 다시 받을 수 있게 한다.

## 구성

- 배경·Panel·이전 탐색·제목·안내 문구: 승인된 `Join / Default`와 동일
- Input 예시: `A7K9!`. 명백한 오류 상태를 보여주기 위한 시각 예시이며 실제 허용 문자·길이를 확정하지 않는다.
- Error Border: Error `#E66050`, `2px`
- Focus Ring: Playful Yellow `#F1D66A`, `2px`, Error Border 바깥에 동시 표시
- Field 상태 아이콘: 오른쪽 `20×20px` 원형 느낌표
- Inline Error: `방 코드 형식이 올바르지 않습니다. 코드를 다시 확인해 주세요.`
- 붙여넣기: 승인된 `56×56px` Clipboard Icon Button 유지
- Primary Button: `참가`, Disabled. 현재 입력값이 검증 정책을 통과하지 못했기 때문이다.

## 상태·상호작용 규칙

- 참가 Button은 `CanRequestJoin=true`, `JoinRoomState!=Loading`, UI 방 코드 형식 검증 통과 조건을 모두 만족할 때만 활성화한다.
- 방 코드 형식 규칙은 기획 확정 전까지 교체 가능한 Validation Policy로 유지하며 화면에 고정 길이·허용 문자 규칙을 임의로 작성하지 않는다.
- Network가 `JoinRoomFailure.InvalidCode`를 반환한 경우에도 같은 Variant를 사용하고 방 코드 Input으로 Focus를 이동한다.
- 오류 상태에서는 Input Focus, Error Border, Error Icon과 해결 방법 Text를 함께 표시한다.
- 사용자가 입력값을 수정하거나 붙여넣으면 기존 검증 결과를 제거하고 현재 Validation Policy로 다시 검사한다.
- 수정된 값이 검증을 통과하면 `참가`를 활성화하고, 통과하지 못하면 Disabled와 오류를 유지한다.
- 대화형 검토본에서 다른 값 입력과 붙여넣기는 오류 제거·Button 전환을 확인하기 위한 시연이며 실제 Production Validation Policy를 정의하지 않는다.
- 검증을 통과한 뒤 참가를 요청하면 승인된 `Loading Indicator / Inline Join`으로 전환한다.
- 같은 내용을 Modal, Toast나 전체 화면 Error State로 중복 표시하지 않는다.

## 접근성

- Input은 `aria-invalid=true`와 Inline Error의 설명 관계를 제공한다.
- 오류는 `role=alert`에 해당하는 한 번의 상태 변경으로 전달한다.
- Error Color만 사용하지 않고 Field Icon과 문구를 함께 표시한다.
- Focus는 오류가 있는 Input에 유지되어 사용자가 즉시 수정할 수 있다.
- Disabled Button만으로 실패 이유를 전달하지 않고 가까운 Inline Error에서 수정 행동을 설명한다.

## 검토 기준

- 승인된 Join Panel과 오류 정보의 위치·크기가 유지되는가
- 서버·방 상태 오류가 아니라 입력 형식 오류로 이해되는가
- 정확한 형식이 미확정인 상태에서 길이·허용 문자를 임의로 확정하지 않았는가
- 오류가 있는 동안 `참가`가 비활성화되는가
- 값을 수정하면 현재 검증 정책에 따라 오류와 Button 상태를 다시 계산하는가
- 736, 360, 320px 폭에서 가로 넘침이 없는가

## 승인 기록

- 사용자가 `방 참가 / 잘못된 코드` 화면을 승인했다.
- 교체 가능한 Validation Policy, 형식 수치 미확정, Input Error, Disabled 참가와 수정 후 재검증 흐름을 v1 기준으로 확정한다.
