# GetOut Network Warning Collapsed Style Frame v1

생성 방식: Codex 내장 ImageGen 2단계 편집 생성. `GetOut_NetworkWarning_Banner_StyleFrame_v1.png`에서 전체 Banner를 제거하고 축소 상태 아이콘으로 전환한 뒤 크기를 보정했다.

## 기준 이미지

- 1차 편집 대상: `GetOut_NetworkWarning_Banner_StyleFrame_v1.png`
- 결과물: `GetOut_NetworkWarning_Collapsed_StyleFrame_v1.png`

## 확정 의도

- 연결 불안정 Banner가 5초 동안 표시된 뒤 같은 상태가 계속될 때 사용하는 읽기 전용 축소 상태다.
- 전체 Banner를 제거하고 타이머 오른쪽 `12px` 간격의 `40×40px` 예약 영역에 `28px` Network Warning 아이콘만 남긴다.
- Pointer Lock Gameplay에서는 Label, Tooltip, `X`, Button, Hover와 Focus를 제공하지 않는다.
- 반복 Pulse·점멸·회전 Animation을 사용하지 않는다.
- Pointer UI Context가 열렸을 때의 Tooltip과 Banner 재확장은 후속 Interaction 상태에서 검증한다.

## 1차 생성 프롬프트

```text
Use case: ui-mockup
Asset type: 1920×1080 GetOut game collapsed network warning HUD style frame
Primary request: Edit the supplied approved network warning banner state into its compact auto-collapsed state after five seconds.
Input image: GetOut_NetworkWarning_Banner_StyleFrame_v1.png is the edit target and source of truth.
Composition: preserve the entire first-person scene, match timer, objective, menu, health, weapon, crosshair, lighting, camera, and all other HUD pixels exactly.
Remove the full top-center network warning banner completely, including its surface, title, supporting text, icon, border, and shadow. Restore the unobstructed house background beneath it naturally.
Add one small read-only Network Warning status indicator immediately to the right of the top-center match timer group, separated by about 12 px. Reserve a 40×40 px compact Ink Navy translucent rounded-square backing with a centered 28 px signal/Wi-Fi-with-exclamation outline icon in Warning Yellow. Use the exact same icon language as the expanded warning banner.
Hierarchy: this is a quiet persistent status, subordinate to the match timer. It must be visible without drawing attention away from the crosshair and scene.
Interaction state: pointer-lock gameplay. No text label, no tooltip, no close X, no button, no cursor, no pulse, no flash, no rotation.
Constraints: change only removal of the expanded banner and addition of the one compact status icon. Do not move or resize the match timer. Do not add ping, packet-loss value, error code, notification badge, additional panels, or watermark. Preserve all existing Korean HUD text exactly.
```

## 크기 보정 프롬프트

```text
Use case: ui-mockup
Asset type: correction to the 1920×1080 collapsed network warning HUD
Primary request: Keep the entire supplied image exactly unchanged except reduce the compact Network Warning indicator beside the top-center timer to the specified final size.
Precise edit: shrink the Ink Navy rounded-square backing from its current oversized appearance to exactly 40×40 px at 1920×1080. Center a 28 px Warning Yellow signal-with-exclamation icon inside it. Keep approximately 12 px horizontal space from the timer group and vertically align it with the timer number.
Constraints: change only the size and position refinement of this one status indicator. Preserve the timer, all scene pixels, all other HUD, lighting, Korean text, icon design, colors, and opacity. No banner, no label, no tooltip, no new elements, no watermark.
```

## 검토 기준

- 상태 아이콘이 타이머보다 강하게 보이지 않는다.
- 전체 Banner가 사라져 Gameplay 안내나 관전 바가 같은 Rail을 다시 사용할 수 있다.
- Warning Yellow와 이상 형태를 함께 사용하고 Animation 없이도 연결 불안정을 암시한다.
- 1920×1080에서 타이머·메뉴·조준점과 겹치지 않는다.
