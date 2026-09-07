# GetOut In-game Menu Danger Confirmation Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-03
- 승인일: 2026-09-03
- 기준 해상도: 1920×1080, 16:9
- 기준 화면: `GetOut_InGameMenu_Default_StyleFrame_v1.png`
- 기준 Component: 승인된 Danger Confirmation Modal
- 검증 대상: Host의 경기 나가기·게임 종료

## 1. 목적

방장이 온라인 경기 중 `경기 나가기` 또는 `게임 종료`를 선택했을 때 세션 종료와 미확정 보상 위험을 실행 전에 명확히 전달한다. 최초 진입 Button은 중립 상태로 유지하고, 실제 손실을 실행하는 최종 Action만 Danger로 표현한다.

## 2. 공통 Layout

- 열린 In-game Menu 전체 위에 Ink Navy `60%` Backdrop을 추가한다.
- Background Blur는 사용하지 않는다.
- 중앙에 너비 `640px` Warm Ivory Dialog를 배치한다.
- 정보 순서는 Warning 아이콘 → 제목 → 세션·보상 설명 → Action Button이다.
- 왼쪽 `취소`는 Secondary이자 초기 Keyboard Focus다.
- 오른쪽 최종 실행 Button만 Error Coral `#E66050` Fill을 사용한다.
- Danger Button에는 Playful Yellow 화살표, 흔들림, Pulse와 자동 점멸을 사용하지 않는다.
- Modal 진입 입력과 확인 입력을 분리해 Enter·Space 연타로 즉시 실행되지 않게 한다.

## 3. 경기 나가기 / Host

| 위치 | 문구 |
| --- | --- |
| 제목 | `경기에서 나갈까요?` |
| 본문 1 | `방장이 나가면 현재 세션이 종료됩니다.` |
| 본문 2 | `결과가 확정되지 않으면 모든 플레이어의 재화와 랭킹 보상이 지급되지 않을 수 있습니다.` |
| 안전 Action | `취소` |
| Danger Action | `경기 나가기` |

## 4. 게임 종료 / Host

| 위치 | 문구 |
| --- | --- |
| 제목 | `게임을 종료할까요?` |
| 본문 1 | `방장이 게임을 종료하면 현재 세션도 종료됩니다.` |
| 본문 2 | `결과가 확정되지 않으면 모든 플레이어의 재화와 랭킹 보상이 지급되지 않을 수 있습니다.` |
| 안전 Action | `취소` |
| Danger Action | `게임 종료` |

## 5. 이번 시안에서 제외한 상태

- 일반 참가자용 이탈 결과 문구
- 실제 세션 종료·Application 종료 Loading
- 결과 확정 완료 뒤의 안전한 이탈 문구
- Settings Panel

일반 참가자용 본문과 Action 가능 여부는 게임 시스템이 전달하는 Metadata를 기준으로 별도 매핑한다.

## 6. 최종 생성 프롬프트

두 시안 모두 내장 이미지 생성 도구로 제작했으며 Image 1을 편집 대상, Image 2를 Confirmation 시각 참고로 사용했다.

### Leave Match Confirmation / Host

```text
Use case: ui-mockup
Asset type: 1920×1080 game UI style frame, In-game Menu / Leave Match Confirmation / Host
Input images: Image 1 is the exact edit target and approved open In-game Menu. Image 2 is only the approved visual reference for the centered Danger Confirmation component.
Primary request: Preserve Image 1's gameplay scene, HUD, right-side game menu panel, lighting, framing, and all existing Korean text exactly. Show the state immediately after a room host selects "경기 나가기" by adding a centered confirmation modal. Change only the confirmation state; do not redesign the menu or background.
Composition/framing: keep exact 16:9 framing. Add a uniform Ink Navy 60% modal backdrop over the entire existing screen, including the right menu panel. Center one 640px-wide Warm Ivory dialog above it. No blur. The underlying right-side panel remains recognizable but inactive.
Style/medium: polished shippable GetOut game UI, matching Image 2's restrained Warm Ivory card, Ink Navy typography and border, modest 8–12px radius, subtle paper texture, no thick cartoon outline, no glossy mobile UI.
Dialog hierarchy: small restrained exit-door warning icon; bold title; two-line risk explanation; horizontal button row at the bottom. Left button is safe Secondary and has the initial keyboard focus with a clear Ink Navy focus ring plus a thin restrained Playful Yellow outer accent. Right button is final Danger with Error coral #E66050 fill and Ink Navy label. No yellow hand-drawn arrow on the Danger button.
Text (verbatim Korean, render exactly once each, no extra text): "경기에서 나갈까요?"; "방장이 나가면 현재 세션이 종료됩니다."; "결과가 확정되지 않으면 모든 플레이어의 재화와 랭킹 보상이 지급되지 않을 수 있습니다."; "취소"; "경기 나가기".
Typography: highly legible Korean sans-serif; title about 30px, body 17px with comfortable line spacing, buttons 20–22px. Keep all copy fully inside the card and easy to read.
Interaction meaning: initial focus is "취소". Enter or Space must not instantly activate the Danger action when the modal first opens.
Constraints: preserve Image 1 behind the modal; no close X; no countdown; no checkbox; no settings content; no result summary; no pause icon; no word "일시정지"; no additional buttons; no watermark; no clipped corners; no cropped dialog; no duplicated or garbled Korean text.
```

### Quit Game Confirmation / Host

```text
Use case: ui-mockup
Asset type: 1920×1080 game UI style frame, In-game Menu / Quit Game Confirmation / Host
Input images: Image 1 is the exact edit target and approved open In-game Menu. Image 2 is only the approved visual reference for the centered Danger Confirmation component.
Primary request: Preserve Image 1's gameplay scene, HUD, right-side game menu panel, lighting, framing, and all existing Korean text exactly. Show the state immediately after a room host selects "게임 종료" by adding a centered confirmation modal. Change only the confirmation state; do not redesign the menu or background.
Composition/framing: keep exact 16:9 framing. Add a uniform Ink Navy 60% modal backdrop over the entire existing screen, including the right menu panel. Center one 640px-wide Warm Ivory dialog above it. No blur. The underlying right-side panel remains recognizable but inactive.
Style/medium: polished shippable GetOut game UI, matching Image 2's restrained Warm Ivory card, Ink Navy typography and border, modest 8–12px radius, subtle paper texture, no thick cartoon outline, no glossy mobile UI.
Dialog hierarchy: small restrained power/exit warning icon; bold title; two-line risk explanation; horizontal button row at the bottom. Left button is safe Secondary and has the initial keyboard focus with a clear Ink Navy focus ring plus a thin restrained Playful Yellow outer accent. Right button is final Danger with Error coral #E66050 fill and Ink Navy label. No yellow hand-drawn arrow on the Danger button.
Text (verbatim Korean, render exactly once each, no extra text): "게임을 종료할까요?"; "방장이 게임을 종료하면 현재 세션도 종료됩니다."; "결과가 확정되지 않으면 모든 플레이어의 재화와 랭킹 보상이 지급되지 않을 수 있습니다."; "취소"; "게임 종료".
Typography: highly legible Korean sans-serif; title about 30px, body 17px with comfortable line spacing, buttons 20–22px. Keep all copy fully inside the card and easy to read.
Interaction meaning: initial focus is "취소". Enter or Space must not instantly activate the Danger action when the modal first opens.
Constraints: preserve Image 1 behind the modal; no close X; no countdown; no checkbox; no settings content; no result summary; no pause icon; no word "일시정지"; no additional buttons; no watermark; no clipped corners; no cropped dialog; no duplicated or garbled Korean text.
```

### Quit Game Confirmation 아이콘 보정

```text
Use case: precise-object-edit
Asset type: corrected 1920×1080 game UI style frame, In-game Menu / Quit Game Confirmation / Host
Input images: Image 1 is the exact edit target.
Primary request: Add only one small restrained warning triangle icon immediately to the left of the dialog title "게임을 종료할까요?", matching the icon size, yellow color, and spacing used in the approved Leave Match confirmation variant. Keep the title and icon together as one centered heading group.
Constraints: change only this missing icon. Preserve every pixel-level aspect of the gameplay background, 60% dim, right-side game menu, central Warm Ivory dialog, all Korean text, line breaks, button sizes, focus ring, colors, positions, and spacing. Keep the exact text "게임을 종료할까요?", "방장이 게임을 종료하면 현재 세션도 종료됩니다.", "결과가 확정되지 않으면 모든 플레이어의 재화와 랭킹 보상이 지급되지 않을 수 있습니다.", "취소", and "게임 종료" unchanged. No new text, no additional icons, no watermark, no blur, no crop, no clipped elements.
```
