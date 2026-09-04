# GetOut 방 만들기 / 생성 중 Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 Main Menu와 `Loading Indicator / Full-screen Overlay v1`을 그대로 조합한 결정형 UI 시안
- 검증 문맥: Main Menu에서 `방 만들기`를 실행하고 `CreateRoomState=Loading`이 된 상태
- 정적 검토본: `GetOut_CreateRoom_Loading_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-create-room-loading-v1.html`

## 목적

별도 설정 Form 없이 비공개 방 생성 요청을 즉시 시작하고, 요청이 끝날 때까지 Main Menu의 모든 입력과 중복 생성을 차단한다. 진행률이나 성공 시점을 추측하지 않고 현재 작업만 짧게 전달한다.

## 화면 구성과 문구

- 배경: 승인된 Main Menu, `방 만들기` 선택 상태 유지
- Overlay: 화면 전체 Ink Navy `60%` Dim, Background Blur 없음
- 중앙 Indicator: 공용 Spinner `24×24px`, Warm Ivory, `800ms` Linear Rotation
- 기본 문구: `방을 만드는 중…`
- 5초 이상 장기 대기 문구: `평소보다 오래 걸리고 있어요.`
- 별도 Card·입력 Form·진행률·취소 Button·재시도 Button 없음

## 공용 컴포넌트 재사용

- `Loading Indicator / Full-screen Overlay v1`의 Dim·Spinner·Text Stack·Motion·장기 대기 규칙을 그대로 사용한다.
- 화면별 Spinner, Loading Card 또는 Progress Bar를 새로 만들지 않는다.
- 방 생성은 전체 Main Menu 입력을 잠그므로 Join의 Button 내부 Inline Loading Variant를 사용하지 않는다.

## 상태·상호작용 규칙

- 사용자가 `방 만들기`를 확정하면 `RequestCreateRoom()`을 한 번 요청한다.
- `CreateRoomState=Loading` 동안 `방 만들기`, 다른 Menu Item, 언어 전환과 `Esc`를 포함한 Pointer·Keyboard 입력을 모두 차단한다.
- `CanCreateRoom == true`이고 `CreateRoomState != Loading`일 때만 새 요청이 가능하다.
- Loading이 `200ms` 이상 지속될 때만 Overlay를 `160ms` Fade In으로 표시한다.
- 한 번 표시된 Indicator는 최소 `400ms` 유지해 짧은 Flash를 막는다.
- 5초 이상 지속되면 장기 대기 문구만 추가하고 남은 시간·진행률·실패를 추측하지 않는다.
- 자동 재시도와 추가 Cooldown은 적용하지 않는다.
- 성공 시 `LobbyEntered`를 받아 파티 로비로 전환하고, Scene 적용이 끝난 뒤 Overlay를 제거한다.
- 실패 시 Overlay를 제거하고 `LastCreateRoomFailure`에 맞는 오류 상태로 전환한다.
- `ServiceCapacityReached`와 `NetworkError`의 실패 화면은 다음 Variant에서 별도로 검토한다.
- Reduce Motion에서는 Spinner 회전을 제거하고 정적인 Ring과 상태 Text를 유지한다.

## 접근성

- 상태 Text Stack은 `role=status`, `aria-live=polite`에 해당하는 한 번의 상태 변경으로 전달한다.
- Spinner만으로 진행 상태를 전달하지 않고 `방을 만드는 중…` Text를 항상 함께 표시한다.
- 장기 대기 문구가 추가되어도 Focus를 이동하거나 반복해서 읽지 않는다.
- Background 메뉴는 시각적으로 남지만 접근성 Tree와 입력 대상에서는 비활성화한다.

## 검토 기준

- 별도 설정 화면 없이 방 생성이 즉시 시작된다는 흐름이 자연스러운가
- Main Menu의 `방 만들기` 선택 상태가 남으면서도 조작 불가능한 대기 상태로 읽히는가
- 공용 Full-screen Loading Overlay와 Dim·Spinner·Text 위치가 동일한가
- 중앙 Indicator가 화면을 과도하게 점유하지 않는가
- 5초 전에는 불필요한 보조 문구가 보이지 않는가
- 취소·재시도·진행률·성공 추측처럼 계약에 없는 기능이 추가되지 않았는가

## 승인 기록

- 사용자가 전체적인 모양을 승인하고 다음 상태로 진행했다.
- 입력 Form 없는 즉시 생성, Full-screen Loading Overlay, 5초 장기 대기 문구와 전체 입력 차단 규칙을 v1 기준으로 확정한다.
