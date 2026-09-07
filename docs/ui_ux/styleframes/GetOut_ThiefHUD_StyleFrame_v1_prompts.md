# GetOut Thief HUD Style Frame v1 — ImageGen Prompts

생성 방식: Codex 내장 ImageGen. 승인된 Common HUD를 기준 이미지로 사용한 편집 생성. 기존 Figma Thief HUD의 Base, Money Bag Carrying, Teammate State 노드를 정보 범위 참고 자료로 사용했다.

## Base

```text
Use case: ui-mockup
Asset type: GetOut production gameplay HUD style frame, 16:9
Input images: Image 1 is the approved Common HUD edit target.
Primary request: convert it into the THIEF ROLE BASE HUD while preserving the exact spacious Common HUD shell and warm sunset mansion art direction.
Preserve: first-person camera, scene composition, top-center phase/time, top-right Esc, center crosshair, small translucent ink-navy surfaces, rounded geometry, practical Korean game UI, unobstructed sightline.
World/weapon change:
- Replace the homeowner launcher with a compact stylized toy-like taser gun suitable for a playful stealth thief.
HUD changes:
- Top-left objective text becomes "금고를 열고 돈보따리를 탈취하세요".
- Bottom-left remains compact and shows "체력 75 / 100", a taser icon, "테이저건", and ammo "3 / 3".
- Remove the transient escape-route notice from the base state.
- Add a compact teammate status rail below the top-left objective, about 220 px wide, with three slim 38 px rows: "Player 2  정상", "Player 3  정상", "Player 4  정상". Each row has a small circular thief silhouette and teal status dot. Use low-opacity ink-navy backing. Do not show health bars, arrows, distance, direction, outlines, map markers, or world location.
- At bottom-right, add a compact utility strip matching the approved homeowner strip's size and structure. Role tag "도둑" uses Thief Teal #36B7B0.
- The strip has a Money Bag objective slot with a filled money-bag silhouette, label "돈보따리 없음", visually empty/outlined; and one quiet general-equipment slot labeled "장비 없음".
- Keep the Money Bag as a separate objective slot, not part of the two-slot general inventory.
Color palette: Ink Navy #1B2230, Warm Ivory #F4EFE3, Thief Teal #36B7B0 used only for role identity. Normal state is neutral and calm.
Constraints: no large white team panel, no large equipment panel, no teammate position information, no blueprint UI, no neon, no invented item, no presentation annotations, no full-screen border. Render Korean text cleanly and verbatim.
```

## Money Bag Carrying

```text
Use case: ui-mockup
Asset type: GetOut production gameplay HUD style frame, 16:9
Input images: Image 1 is the exact approved Thief HUD Base edit target.
Primary request: change it into the MONEY BAG CARRYING state immediately after the thief picked up the single objective Money Bag.
Preserve exactly: mansion scene, camera, objective/team rail placement, timer, Esc, crosshair, health, overall compact HUD shell, Ink Navy/Warm Ivory surfaces, Thief Teal role identity.
World/weapon change:
- The taser cannot be used while carrying. Replace the raised taser in the player's hand with a chunky tied canvas money bag carried low in the first-person foreground. Keep the center sightline open.
HUD changes:
- Top-left objective becomes "돈보따리를 가지고 탈출 지점으로 이동하세요".
- Add one slim transient notification below the timer: playful headline "한탕 성공!" and clear body "돈보따리 운반 중".
- Bottom-left health remains 75/100. Keep the taser icon and ammo 3/3 but visibly disable the weapon row with lower opacity and a clear circle-slash icon; label "사용 불가".
- Bottom-right thief utility strip remains the same size. Activate the Money Bag objective slot with a filled Money Bag silhouette, Thief Teal outline and label "돈보따리 보유".
- Replace the quiet empty-equipment slot content with two compact restriction indicators: a walking icon with "-10%" and a weapon/equipment circle-slash icon with "공격·장비 불가". Use icon plus text, never color alone.
- Keep the three teammate rows unchanged and do not provide teammate positions.
- Do not invent or display a drop key because the current binding is not specified.
Color: Thief Teal #36B7B0 only for role/target ownership; Warning #F4B942 may accent the temporary restriction notice; text Warm Ivory.
Constraints: no large banner, no large equipment panel, no full-screen tint, no teammate location/direction/distance, no blueprint/neon style, no invented rules or rewards, no presentation annotations. Korean text clean and verbatim.
```

## Team Crisis — Initial Pass

```text
Use case: ui-mockup
Asset type: GetOut production gameplay HUD style frame, 16:9
Input images: Image 1 is the exact approved Thief HUD Base edit target.
Primary request: change only the teammate status rail into a mixed TEAM CRISIS state that communicates teammate conditions without revealing location.
Preserve exactly: mansion scene, taser, objective, timer, Esc, crosshair, health 75/100, taser 3/3, bottom-right thief strip, compact layout, role colors and all world geometry.
Team rail changes:
- "Player 2" status becomes "수면" with a clear Zz icon inside a cool neutral badge. Do not show a timer.
- "Player 3" status becomes "기절" with a clear knocked-down/exclamation silhouette in a Critical #BF3655 filled badge with Warm Ivory foreground. Give this row a slightly stronger left edge and a very subtle one-time emphasis state, not a repeating pulse.
- "Player 4" remains "정상" with the teal dot.
- Keep each teammate row slim and the entire rail under about 220x132 px. Show only player name, icon and short state label.
- Do not show health bars, exact coordinates, arrows, distance, direction, floor, room name, map marker, wall outline, silhouette through walls, or teammate portraits that imply appearance/location.
- Do not add "테이저건 행동 불가" to the team rail; that state is intentionally private.
Notification:
- Add a small transient notice below the timer with a Critical icon and text "동료가 쓰러졌습니다". No location or direction.
- Keep it narrower and less opaque than a modal; world view must remain dominant.
Constraints: no large team panel, no bright full-screen warning, no repeated flashing, no blueprint/neon styling, no invented rule, no presentation annotations. Korean text clean and verbatim.
```

## Team Crisis — Text Correction Pass

```text
Use case: precise-object-edit
Input images: Image 1 is the exact UI screenshot edit target.
Primary request: fix ONLY the compact teammate status rail at upper-left. Preserve every other pixel, scene element, HUD element, notification, weapon, color, size and position unchanged.
The rail must contain exactly three rows and no extra words:
1. Zz icon, "Player 2", state label "수면"
2. knocked-down/exclamation icon, "Player 3", state label "기절"
3. thief silhouette with teal dot, "Player 4", state label "정상"
Layout: icon left, player name centered-left, state label right. All three names must be visible. Use the existing compact row height and width.
Keep Player 2 as cool neutral sleep styling, Player 3 as Critical #BF3655 with Warm Ivory foreground, Player 4 neutral with teal status dot.
Constraints: do not change anything outside these three rows; no timers, numbers, directions, distances, room labels, map data, additional status text or new UI. Render the literal text exactly.
```
