# GetOut Join / Default Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 Main Menu 배경과 Panel·Input·Icon Button·Primary Button을 조합한 결정형 UI 시안
- 검증 문맥: 메인 메뉴에서 `코드로 참가`를 선택한 직후의 첫 화면
- 정적 검토본: `GetOut_Join_Default_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-join-default-screen-v1.html`

## 목적

승인된 Main Menu의 저택 배경과 시각 정체성을 유지하면서 방 참가에 필요한 행동만 왼쪽 Panel에 집중한다. 큰 중앙 화면이나 추가 Modal을 만들지 않아 저택과 배경을 계속 인지할 수 있게 한다.

## 구성

- 배경: 승인된 `GetOut_MainMenu_StyleFrame_v1.png` 유지
- 작업 영역: 왼쪽 `560px` Warm Ivory Panel, Ink Navy `2px` Border, `12px` Radius, 내부 Padding `32px`
- 이전 탐색: 왼쪽 화살표 아이콘과 `메인 메뉴` Text Button
- 화면 제목: Yellow Accent Bar와 `코드로 참가`
- 안내 문구: `친구에게 받은 방 코드를 입력하세요.`
- Input Label: `방 코드`
- Placeholder: `방 코드 입력`
- 보조 Action: Clipboard 아이콘만 사용하는 `56×56px` 붙여넣기 Icon Button
- Helper Text: `코드를 입력하거나 클립보드에서 붙여넣으세요.`
- Primary Button: `참가`, `176×56px`, 방 코드가 비어 있으므로 Disabled
- 언어 선택: 기존 Main Menu의 하단 위치와 상태 유지

## 상태·상호작용 규칙

- 화면 진입 시 Keyboard Focus는 방 코드 Input에 둔다.
- Focus는 승인된 Playful Yellow Ring으로 표시하고 입력 Border와 분리한다.
- Input이 비어 있으면 `참가` Button은 Disabled 상태를 유지한다.
- 유효한 형식의 코드가 입력되면 `참가` Button을 활성화한다. 코드 형식과 길이는 구현 Metadata를 따르며 이 Style Frame에서 임의로 확정하지 않는다.
- 붙여넣기 Button은 Clipboard의 Text를 Input에 넣고 동일한 유효성 검사를 실행한다.
- 붙여넣기 Button에는 `클립보드에서 붙여넣기` 접근성 Label을 제공한다.
- `메인 메뉴`를 선택하면 참가 화면을 닫고 기존 Main Menu로 돌아간다.
- 참가 요청을 시작한 뒤에는 승인된 `Loading Indicator / Inline Join` 상태로 전환한다.
- 실패 시 `JoinRoomResult.Failure`에 맞는 승인된 `Join / Error` 상태로 전환한다. 입력값 보존과 같은 코드 재시도 여부는 `PreserveRoomCode`, `CanRetry`를 그대로 따른다.

## 검토 기준

- 기존 Main Menu의 배경과 GETOUT Logo를 유지하면서 참가 작업이 분명하게 분리되는가
- Panel이 왼쪽 기존 메뉴 영역만 사용하고 저택의 핵심 시야를 가리지 않는가
- 첫 진입 Focus와 현재 입력 위치를 Yellow Ring으로 즉시 인지할 수 있는가
- 붙여넣기 아이콘이 Input의 보조 행동으로 읽히는가
- 빈 입력에서 `참가`가 실행 불가능한 상태로 명확히 보이는가
- 설명·Label·Placeholder·Helper Text가 중복되거나 과도하지 않은가
