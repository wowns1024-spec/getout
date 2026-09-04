# GetOut Homeowner HUD Style Frame v1 — ImageGen Prompts

생성 방식: Codex 내장 ImageGen, 승인된 `GetOut_CommonHUD_Base_StyleFrame_v1.png`를 기준 이미지로 사용한 편집 생성.

## Base

```text
Edit the supplied approved GetOut Common HUD style frame into a HOMEOWNER ROLE BASE HUD style frame. Preserve the exact 16:9 first-person stylized warm sunset mansion scene, camera, toy-like launcher, existing HUD placement, black translucent panel language, rounded corners, amber accent, Korean typography, and all existing common HUD content.

Design intent: "계획된 소동 / 함정을 계획하는 장난꾸러기". The gameplay view must remain spacious and unobstructed. Do NOT add a large equipment panel or permanent trap inventory window.

Make only these role-specific UI additions:
- At bottom-right, add one compact horizontal homeowner utility strip, roughly 300 px wide and 70 px tall at 1920x1080, aligned within safe area. Use a low-opacity near-black background.
- In the strip, show an amber LEGO trap icon, the Korean label "레고 함정", count "4", and a compact keycap "G" followed by "함정 선택".
- Add a small cable-tie icon and count "4" as secondary information, visually quieter than the LEGO trap.
- Add a tiny warm-amber role tag "집주인" above or integrated into the strip.
- Keep the role strip subordinate to health, objective, and timer.
- Use the approved color language: warm amber for homeowner/interaction; pale cream text; black translucent surfaces. No neon green, no blueprint aesthetic, no strong blue UI.
- Retain center crosshair and current objective/timer/menu/health/ammo exactly.
- Text must be clean Korean UI text, not decorative lettering.

This is a polished production game UI style frame, not a wireframe, no annotations, no presentation labels, no borders around the whole screen.
```

## G Hold

```text
Edit the supplied approved GetOut Homeowner HUD Base style frame into the G-KEY HELD TRAP SELECTION state. Preserve the same 16:9 mansion scene, camera, weapon, all common HUD elements, typography, and bottom-right homeowner strip.

Interaction: the player is holding G and choosing a trap with the mouse. The game continues in real time; do not imply pause or time freeze.
- Dim the 3D world with a uniform translucent black overlay around 28-32%, no blur.
- Fade nonessential HUD to about 45% opacity, but keep top-center phase timer readable.
- Hide the normal crosshair.
- Place a compact radial trap wheel centered on screen, about 420 px diameter at 1920x1080. It has 4 clearly separated rounded wedge slots, not a giant weapon wheel.
- Only the upper-left wedge is active for the current MVP. It contains a chunky amber LEGO trap icon and count "4"; the wedge is selected with an amber outline and slight warm glow.
- The other three wedges are neutral dark empty future slots with subtle dash marks, no invented trap types, no lock icons.
- A small white mouse pointer rests over the active LEGO wedge.
- Center hub text: "함정 선택". Below it, small text "G 떼기 선택" and a quieter "중앙으로 취소".
- Add a small amber triangular selection indicator and preserve the project's planned-chaos visual language.
- Color distinction must use icon, shape and outline, not color alone.
- Bottom-right homeowner strip stays visible but subdued so the radial wheel is primary.
- No blueprint styling, no neon green, no large cards, no tutorial paragraph, no presentation annotations.

This is a polished production game UI screenshot. Korean text should be clean and minimal.
```

## Placement In Progress

```text
Edit the supplied GetOut Homeowner HUD Base style frame into the LEGO TRAP PLACEMENT IN PROGRESS state. Preserve the same 16:9 warm stylized mansion art direction, first-person camera identity, weapon style, approved HUD shell, Korean typography, amber role accent, and bottom-right homeowner strip.

Change the player's view slightly downward toward a clear wooden floor area in the mansion while retaining spatial context and warm sunset light. Show a translucent chunky LEGO trap ghost preview placed on the floor about 3 meters ahead.
- The preview is valid: use a restrained pale mint outline plus a clear checkmark badge, never color alone.
- Show the actual detection area as a thin pale-mint circular ground ring around the trap, subtle and readable, not a glowing sci-fi hologram.
- Near the center crosshair, place a very compact installation feedback cluster only: a small circular hold-progress arc at 60%, label "설치 중 60%", and a tiny keycap "E". Keep the whole cluster under roughly 180x70 px.
- Below it, in quiet small text: "키를 놓으면 취소".
- Do not use the old large center card, no full-width progress bar, no dark modal box.
- The bottom-right strip remains compact and shows LEGO count "4" until the server-confirmed completion; lightly emphasize the LEGO slot with amber.
- Keep top-left objective, top-center timer, top-right Esc, bottom-left health/ammo readable and unchanged. Remove the transient escape-route toast if needed to reduce simultaneous information.
- World view must dominate. Use black translucent micro-surfaces only behind text if contrast requires.
- No blueprint aesthetic, no neon, no large inventory panel, no presentation annotations.
- This is a polished production gameplay UI screenshot. All Korean UI text should be clean and minimal.
```

## Placement Blocked

```text
Create the INVALID / BLOCKED variant of this exact GetOut LEGO trap placement screen. Keep the 16:9 mansion scene, downward camera, weapon, common HUD, bottom-right homeowner strip, object size, detection ring position, and overall layout unchanged.

Change only the placement-state feedback:
- Move the translucent LEGO trap ghost slightly so it overlaps the wooden side table leg/obstructed edge on the left, clearly illustrating an invalid placement caused by collision.
- Replace the pale-mint valid outline with a restrained coral-red outline.
- Replace the checkmark with a bold circle-and-slash blocked badge, so status is not communicated by color alone.
- Replace the 60% progress UI with a compact label near the crosshair: "설치 불가".
- Under it, show one short cause: "물체와 겹쳐 있습니다".
- Show a tiny keycap "E" in a disabled visual state; no progress arc and no progress percentage.
- LEGO count remains "4".
- Keep feedback compact, transparent, and away from the most important world geometry; absolutely no large center card or modal.
- No neon, no blueprint aesthetic, no extra invented rule, no presentation labels.
- Clean Korean production game UI.
```
