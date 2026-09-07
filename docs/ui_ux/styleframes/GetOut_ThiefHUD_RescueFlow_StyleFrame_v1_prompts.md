# GetOut Thief HUD Rescue Flow Style Frame v1 — ImageGen Prompts

생성 방식: Codex 내장 ImageGen. 승인된 Thief HUD Base와 보완 검토 중인 Bound Rescue 화면을 편집 기준으로 사용했다. Figma `Interaction / 진행 중`, `Interaction / 실패` 노드는 Hold Progress와 조건 부족 표현의 정보 범위 참고 자료로 직접 확인했다.

## Self Bound

```text
Use case: precise-object-edit
Asset type: 16:9 PC game HUD style frame, GetOut thief personal bound state
Input images: Image 1 is the approved Thief HUD Base edit target.
Primary request: Change the current player into the persistent CABLE-TIE BOUND state while preserving the exact house scene, first-person camera, warm sunset lighting, 1920×1080 composition, timer, Esc menu, compact translucent Ink Navy HUD shell, teammate rail positions, typography, and crosshair.
World/player changes:
- Remove the raised taser weapon.
- Show the current player's gloved wrists tied together low in the first-person foreground, below the crosshair and not blocking the center sightline.
- Add thin stylized cable-tie bands entering only from the lower-left and lower-right screen edges as a static status VFX. Do not narrow, blur, distort, shake, or mask the center view.
HUD changes:
- Top-left panel label exactly "현재 상태".
- Main text exactly "속박됨 · 혼자 풀 수 없습니다".
- Add one slim mixed-tone entry notice under the timer: playful headline exactly "딱 묶였네!" and clear body exactly "이동·공격·장비·상호작용 불가".
- Above the bottom-left combat panel, add a compact 40px-high persistent status pill with a bound-wrists icon and text exactly "속박". Use Critical #BF3655 only as icon/edge accent, plus Ink Navy 85% surface and Warm Ivory text. Do not show a timer.
- Bottom-left health becomes exactly "0 / 100". Taser row remains visible but disabled with circle-slash, label "테이저건", ammo "3 / 3", and text "사용 불가".
- Teammate rows remain Player 2, Player 3, Player 4 and all "정상"; do not mark a teammate as bound because this is the current player's private state.
- Bottom-right Money Bag slot remains "돈보따리 없음".
- Bottom-right equipment slot shows scissors retained in inventory with scissors icon, label exactly "가위 보유", plus a small disabled line exactly "사용 불가".
Style/medium: realistic production-ready Unity gameplay HUD mockup, clean modern, restrained playful tension.
Constraints: no self-release button, no rescue progress, no countdown or estimated release time, no keycap prompt in the persistent frame; the player may only rotate the camera, but do not add camera-control help; no teammate position/direction/distance/map/wall outline; no full-screen red tint; no extra panels; no watermark; render Korean text verbatim and legibly.
Avoid: horror restraint imagery, painful close-up, opaque white UI, oversized alert, weapon still in hand, central obstruction, invented recovery action.
```

## Rescue Blocked — No Scissors

```text
Use case: precise-object-edit
Asset type: 16:9 PC game HUD style frame, GetOut thief rescue blocked state
Input images: Image 1 is the approved Thief HUD Base edit target.
Primary request: Show the current free thief aiming at a nearby teammate who is cable-tie bound, while the current thief has no scissors and therefore cannot start rescue. Preserve the exact house, camera, lighting, 1920×1080 framing, compact Ink Navy HUD shell, timer, Esc menu, health, taser, and Thief Teal role styling.
World changes:
- Add one stylized masked thief teammate sitting or kneeling on the floor in the visible room ahead, hands visibly secured with a cable tie. The character must be clearly inside direct line of sight, not marked through a wall.
- Keep the approved compact teal-and-black taser low in the first-person right foreground and keep the center crosshair aimed at the teammate.
HUD changes:
- Top-left label exactly "현재 목표"; objective exactly "가위를 찾아 동료를 구조하세요".
- In the compact teammate rail, Player 2 uses Critical #BF3655 bound-wrists icon and status exactly "속박 · 구조 필요". Player 3 and Player 4 remain "정상".
- Bottom-right equipment slot remains exactly "장비 없음"; Money Bag slot remains "돈보따리 없음".
- Add one compact disabled Interaction Prompt centered 96px below the crosshair, Ink Navy 85% surface, Warm Ivory text and disabled keycap. Exact text: keycap "E"; action line exactly "구조 불가 · 가위 필요". Use Error/Critical only on a small icon or edge, not the whole panel.
- The "E" keycap is a sample visualization of the runtime Input System binding value, not a fixed contract; add no other control hints.
- Do not show a progress bar because rescue cannot begin.
Style/medium: realistic production-ready Unity gameplay HUD mockup, clean modern, playful but clear.
Constraints: no toast or modal; no teammate location, direction, distance, floor, room, minimap, wall outline, rescue timer or progress; no automatic route to scissors; no full-screen warning; no opaque white panel; no watermark; render Korean text verbatim and legibly.
Avoid: giant character, teammate blocking the crosshair, celebratory styling, invented self-release, large red overlay, additional inventory items.
```

## Rescue Progress

```text
Use case: precise-object-edit
Asset type: 16:9 PC game HUD style frame, GetOut thief rescue hold-progress state
Input images: Image 1 is the edit target with the visible bound teammate. Image 2 is the approved scissors-equipped HUD reference only.
Primary request: Change Image 1 from "no scissors / rescue blocked" into an active rescue interaction at 62% progress. Preserve the exact house, bound teammate pose and position, camera, lighting, 1920×1080 framing, timer, Esc, compact teammate rail, health, crosshair, and unobstructed central view.
World/player changes:
- Replace the raised taser in the current player's right foreground with a gloved hand using a small pair of scissors toward the visible cable tie, low enough not to cover the bound teammate or crosshair.
HUD changes:
- Top-left label remains exactly "현재 목표"; objective becomes exactly "속박된 동료를 구조하세요".
- Player 2 remains exactly "속박 · 구조 필요"; Player 3 and Player 4 remain "정상".
- Bottom-right Money Bag slot remains "돈보따리 없음".
- Bottom-right equipment slot changes to the scissors icon and exact label "가위 보유".
- Replace the disabled prompt with one compact Hold Interaction Prompt centered 96px below the crosshair. Ink Navy 85% surface, Warm Ivory text, Thief Teal progress accent. Exact text:
  keycap "E"
  main line "길게 누르기 · 동료 구조"
  helper line "3초 동안 유지"
  progress label "구조 중"
  numeric progress "62%"
- Add one straight linear progress bar, 240px wide and 12px high, filled exactly 62%. No circular ring, no easing trail.
- The "E" keycap is a sample visualization of the runtime Input System binding metadata, not a hardcoded implementation contract.
- Do not add a notice, toast, modal or success state while progress is incomplete.
Style/medium: realistic production-ready Unity gameplay HUD mockup, clean modern, restrained playful tension.
Constraints: no teammate location/direction/distance/floor/room/map/wall outline; no multiple rescuers; no shortened duration; no self-release; no full-screen effect; no opaque white panel; no watermark; render Korean text verbatim and legibly.
Avoid: large interaction card, weapon firing, red failure styling, completed checkmark, confetti, progress over 62%, extra control hints.
```

## Rescue Cancelled

```text
Edit the supplied 1920x1080 GetOut thief first-person HUD style frame into the immediate rescue-cancel feedback state. Preserve the exact warm sunset house environment, camera, bound teammate position, scissors in the player's right hand, crosshair, top timer, left teammate rail, bottom-left health and taser HUD, bottom-right thief inventory, typography family, spacing, colors, and clean modern playful UI style.

Only change the interaction card below the crosshair. It must depict the neutral 400 ms cancellation frame after the hold was interrupted:
- keep the sample E keycap and main action label "동료 구조"
- show the status text exactly "중단됨"
- freeze the linear progress at exactly "62%" with the bar still visually at 62%
- add a small helper line exactly "구조 진행도가 초기화됩니다"
- use neutral warm-ivory/gray emphasis, not red and not an error style
- remove "구조 중" and "3초 동안 유지" from this cancellation frame
- do not add any toast, modal, banner, warning icon, confetti, or extra HUD.

All Korean text must be crisp and legible. Keep the center gameplay view open and uncluttered. Output a polished production-facing game UI style frame, 16:9, 1920x1080.
```

## Rescue Complete

```text
Edit the supplied 1920x1080 GetOut thief first-person HUD style frame into the exact moment a cable-tie teammate rescue has completed. Preserve the warm sunset house, first-person camera, crosshair, top timer, clean modern playful visual language, translucent navy HUD surfaces, typography, margins, bottom-left health/taser HUD, and bottom-right thief inventory.

Required gameplay changes:
- the teammate in the center is now freed: remove all cable ties, place them in a natural rising or just-standing pose, hands free
- in the left teammate rail, change Player 2 from the red "속박 · 구조 필요" state to the teal normal state with text exactly "정상"
- the scissors remain visible in the player’s right hand and bottom-right inventory remains exactly "가위 보유"; scissors are reusable and are not consumed
- change the top-left objective to exactly "금고를 열고 돈보따리를 탈취하세요"
- replace the progress interaction card below the crosshair with a compact 400 ms completion confirmation: a teal success check icon and text exactly "구조 완료"
- no progress bar in this post-transition frame, no percentage, no keycap, no duplicate toast, no banner, no modal, no confetti
- do not show invulnerability, shield, glow, or healing aura on the rescued teammate.

All Korean text must be crisp and legible. Keep the center gameplay view open. Output a polished production-facing game UI style frame, 16:9, 1920x1080.
```

## After Rescue — 50 Percent Health

```text
Edit the supplied 1920x1080 GetOut first-person thief HUD from self-bound state into the stable gameplay state immediately after a teammate has cut the cable ties. Preserve the exact warm sunset house environment, camera direction, crosshair, top timer, left teammate rail, clean modern playful UI system, translucent navy surfaces, typography, spacing, and bottom HUD placements.

Required state changes:
- remove the bound wrists, cable ties, and all cable-tie edge bands/VFX
- remove both the top-center "딱 묶였네!" notice and the lower-left "속박" status indicator; there is no status-effect message remaining
- restore the normal first-person taser weapon view in the player's hands
- bottom-left health must read exactly "체력 50 / 100"
- taser is usable and reads exactly "테이저건 3 / 3"; remove all disabled symbols and "사용 불가"
- keep the scissors retained in the bottom-right inventory as exactly "가위 보유", usable and not consumed
- keep "돈보따리 없음"
- top-left objective reads exactly "금고를 열고 돈보따리를 탈취하세요"
- do not add a recovery toast, success banner, shield, invulnerability icon, glow, healing aura, or immunity effect
- player has no post-rescue invulnerability.

All Korean text must be crisp and legible. Keep the gameplay view open and calm. Output a polished production-facing game UI style frame, 16:9, 1920x1080.
```
