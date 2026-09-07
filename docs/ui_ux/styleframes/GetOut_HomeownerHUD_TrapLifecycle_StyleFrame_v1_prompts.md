# GetOut Homeowner HUD Trap Lifecycle Style Frame v1 — ImageGen Prompts

생성 방식: Codex 내장 ImageGen. 승인된 Homeowner HUD 설치 상태를 기준 이미지로 사용한 비파괴 편집 생성.

## Trap Arming

```text
Use case: ui-mockup
Asset type: GetOut production gameplay UI style frame, 16:9
Input images: Image 1 is the approved trap placement-progress screen and the exact edit target.
Primary request: transform only the placement interaction into the instant AFTER the server has confirmed installation, during the trap's mandatory 1-second arming delay.
Scene/backdrop: preserve the same warm sunset mansion, downward first-person camera, furniture, lighting, launcher, and composition.
Subject: replace the translucent placement ghost with one small solid chunky amber LEGO trap on the wooden floor at the same position. It is visible but not active yet.
UI changes:
- Remove the large detection-radius preview ring, placement checkmark, E keycap, 60% progress, and cancel instruction.
- Show a restrained arming effect attached directly to the trap: two short pale-amber pulse brackets and a small segmented circular countdown ring, clearly a temporary state rather than a location marker.
- Near the trap, show a compact world-space label "작동 준비" with "1초" beneath it. Keep it small and only readable while the player is looking at the trap.
- Add a slim transient notification below the top-center timer: "함정 설치 완료" and smaller text "1초 후 활성화됩니다".
- In the bottom-right homeowner utility strip, change LEGO count from "4" to "3". Preserve cable-tie count "4", "G 함정 선택", and the role label "집주인".
- Preserve all common HUD elements exactly: objective, phase timer, Esc menu, health 75/100, ammo 6/6.
Color palette: warm amber for homeowner and arming, pale cream text, low-opacity ink-black micro-surfaces.
Constraints: no sound icon, no global map marker, no direction arrow, no large modal, no full-width bar, no blueprint or neon styling, no invented game mechanics, no presentation annotations. World view remains dominant. Korean text must be clean and minimal.
```

## Trap Recovery Available

```text
Use case: ui-mockup
Asset type: GetOut production gameplay UI style frame, 16:9
Input images: Image 1 is the exact edit target showing a newly installed trap arming.
Primary request: change it to the NORMAL ACTIVE TRAP, RECOVERY AVAILABLE state after the 1-second arming delay has finished.
Preserve exactly: warm mansion scene, downward first-person camera, solid LEGO trap position and scale, weapon, objective, timer, Esc menu, health, ammo, bottom-right homeowner strip with LEGO count 3 and cable-tie count 4.
Change only these elements:
- Remove the top-center "함정 설치 완료" notification.
- Remove the "작동 준비", "1초", countdown ring, pulse brackets, glow, and every arming effect.
- The active LEGO trap should look like a normal physical amber toy object in the world, with no detection-range ring, no direction arrow, no global marker, no glow and no floating state icon.
- Put the normal small crosshair directly on the trap.
- Because the homeowner is aiming at their own untriggered trap and has inventory space, show one compact contextual prompt directly below the crosshair: a keycap "E", text "함정 회수", and smaller text "1초 동안 유지".
- Keep the prompt under about 180x60 px, with no large background card; use only a subtle low-opacity ink-black backing if needed for contrast.
- Bottom-right count remains 3 until recovery is server-confirmed.
Constraints: no large modal, no persistent trap location marker, no detection-radius visualization in active state, no sound icon, no blueprint/neon style, no invented mechanics, no presentation annotations. Korean text must be clean and exact.
```

## Trap Recovery Progress

```text
Use case: ui-mockup
Asset type: GetOut production gameplay UI style frame, 16:9
Input images: Image 1 is the exact edit target showing an active LEGO trap with recovery available.
Primary request: change only the contextual recovery prompt into the RECOVERY IN PROGRESS state at 60% of the required 1-second hold.
Preserve exactly: mansion scene, camera, active physical LEGO trap, crosshair position, weapon, all common HUD, bottom-right homeowner strip, LEGO count 3, cable-tie count 4, colors, typography and composition.
UI changes:
- Keep the trap as a normal solid world object with no glow, no detection range and no global marker.
- Replace the available prompt with one compact micro-feedback cluster directly below the crosshair: keycap "E", a small circular progress arc at 60%, main text "회수 중 60%", and smaller text "키를 놓으면 취소".
- Keep the whole prompt under roughly 190x70 px. Use only a subtle low-opacity ink-black backing for contrast.
- Do not change LEGO count yet; it remains 3 until Host confirms the completed recovery.
Constraints: no large center card, no full-width progress bar, no extra notification, no blueprint/neon style, no sound icon, no invented mechanics, no presentation annotations. Korean text must be clean and exact.
```

## Trap Recovery Blocked — Inventory Full

```text
Use case: ui-mockup
Asset type: GetOut production gameplay UI style frame, 16:9
Input images: Image 1 is the exact approved recovery-available edit target.
Primary request: change only the HUD into the RECOVERY BLOCKED state because the separate LEGO trap inventory is full at 4/4.
Preserve exactly: warm mansion, camera, physical active LEGO trap, weapon, crosshair aimed at trap, all common HUD elements, layout, typography and lighting.
UI changes:
- In the bottom-right homeowner strip, change LEGO trap count from "3" to "4" to clearly show the inventory is full. Keep cable-tie count "4" unchanged.
- Replace the active recovery prompt with a compact non-interactive prompt below the crosshair.
- Show a muted/disabled "E" keycap, a small amber warning triangle combined with a box-full shape, headline "회수 불가", and one-line cause "함정 슬롯이 가득 찼습니다".
- Do not show a hold duration or progress indicator because recovery cannot start.
- Keep the prompt under roughly 220x70 px with only a subtle low-opacity ink-black backing.
- Keep the active trap as an ordinary physical object: no glow, no detection range, no global marker.
Color language: amber warning for capacity/action limitation, pale cream text, disabled gray keycap. Do not use coral red, because this is not danger or invalid geometry.
Constraints: no large modal, no toast duplication, no invented mechanics, no sound icon, no blueprint/neon style, no presentation annotations. Render Korean text cleanly and verbatim.
```

## Trap Recovery Complete

```text
Use case: ui-mockup
Asset type: GetOut production gameplay UI style frame, 16:9
Input images: Image 1 is the exact approved recovery-in-progress edit target.
Primary request: transform only the interaction into the instant AFTER Host has confirmed successful LEGO trap recovery.
Preserve exactly: warm mansion scene, downward camera, weapon, all common HUD elements, safe-area layout, typography, lighting, and homeowner utility-strip design.
UI changes:
- Remove the LEGO trap world object completely, leaving the wooden floor naturally empty with correct texture and lighting.
- Remove the crosshair-adjacent E keycap, progress arc, "회수 중 60%" and cancel instruction. Restore only the normal small crosshair.
- In the bottom-right homeowner strip, change LEGO trap count from "3" to "4". Keep cable-tie count "4", "G 함정 선택", and "집주인".
- Add one slim transient success notification directly below the top-center timer: a pale-mint check icon, headline "함정 회수 완료", and smaller text "보유 수량 4 / 4".
- Keep the notification compact and lower in visual priority than the timer. It should feel like a brief confirmation, not a modal.
- Do not leave any floor glow, marker, detection ring, particle cloud, or direction indicator where the trap was.
Color language: pale mint for confirmed success, pale cream text, low-opacity ink-black backing; homeowner strip remains amber.
Constraints: no large modal, no full-width banner, no invented rewards, no sound icon, no blueprint/neon style, no presentation annotation. Korean text must render cleanly and verbatim.
```
