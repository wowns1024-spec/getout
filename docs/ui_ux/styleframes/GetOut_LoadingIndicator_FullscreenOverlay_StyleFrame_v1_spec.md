# GetOut Loading Indicator / Full-screen Overlay Style Frame v1

- 상태: 사용자 승인
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 Main Menu Style Frame과 Spinner v1을 조합한 결정형 UI 시안
- 검증 문맥: 방 참가 성공 후 로비 Scene 연결
- 정적 검토본: `GetOut_LoadingIndicator_FullscreenOverlay_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-fullscreen-loading-overlay-v1.html`

## 목적

Scene 전환이나 초기 접속처럼 현재 화면을 안전하게 조작할 수 없는 대기 상태를 전달한다. 기존 화면을 유지한 채 전체 입력을 차단하고 중앙의 작은 Spinner와 현재 작업 Text만 표시한다.

## 구성

- 배경: 전환 직전 화면 유지
- Overlay: Ink Navy `60%` Dim, Background Blur 없음
- 중앙 Stack: `24×24px` Warm Ivory Spinner, `12px` Gap, 상태 Text
- 기본 문구: `로비에 연결하는 중…`
- 장기 대기 문구: `평소보다 오래 걸리고 있어요.`
- Card·Illustration·Progress Bar·Button 없음

## 상태 규칙

- 요청 접수 즉시 아래 화면의 Pointer·Keyboard 입력을 모두 차단한다.
- Loading이 `200ms` 이상 지속될 때만 Overlay와 Indicator를 표시한다.
- 한 번 표시된 Indicator는 최소 `400ms` 동안 유지한다.
- Spinner는 `800ms` Linear Rotation을 사용한다.
- `5초` 이상 지속되면 실패나 남은 시간을 추측하지 않고 장기 대기 문구를 추가한다.
- Reduce Motion에서는 회전을 제거하고 정적인 Ring과 상태 Text를 유지한다.
- 진행률을 계산할 수 있는 Scene Loading은 이 Component 대신 Determinate Progress Bar Variant를 사용한다.
- 작업별 Metadata가 취소 가능을 명시하지 않는 한 취소 Button과 `Esc` 동작을 제공하지 않는다.
- 완료 시 최신 화면 상태 적용을 끝낸 뒤 Overlay를 제거하고 입력을 복원한다.

## 검토 기준

- Navy `60%` Dim이 아래 화면을 읽을 수 있게 남기면서 비활성 상태를 충분히 전달하는가
- 중앙 Stack이 별도 Card 없이도 배경에서 명확하게 읽히는가
- Spinner와 Text가 화면 중심을 과도하게 점유하지 않는가
- 메뉴 선택 상태가 남아 있어도 조작 가능한 화면으로 오해되지 않는가
- 장기 대기와 Reduce Motion 상태에서도 대기 중임을 Text로 판단할 수 있는가
