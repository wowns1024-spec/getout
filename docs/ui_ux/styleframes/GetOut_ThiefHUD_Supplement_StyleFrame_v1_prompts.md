# GetOut Thief HUD Supplement Style Frame v1 — ImageGen Prompts

생성 방식: Codex 내장 ImageGen. 승인된 Thief HUD Base·Money Bag Carrying Style Frame을 편집 대상으로 사용했다. Figma의 `속박·구조 필요`, `탈출·체포·이탈`, `돈보따리 떨어뜨림` 노드는 정보 범위와 문구 참고 자료로 직접 확인했다.

## Bound and Rescue Needed — Initial Pass

```text
Use case: precise-object-edit
Asset type: 16:9 PC game HUD style frame, GetOut thief role supplement state
Input images: Image 1 is the edit target and approved visual/layout baseline.
Primary request: Change only the thief teammate state rail and the current objective/short event notice to show that Player 2 is bound and needs rescue. Keep the same gameplay scene, first-person taser weapon, camera, lighting, 1920×1080 framing, compact translucent Ink Navy HUD clusters, typography, crosshair, health, timer, Esc menu, and bottom-right thief utility strip.
Required HUD content:
- Top-left objective panel label exactly "현재 목표"
- Objective text exactly "가위로 속박된 동료를 구조하세요"
- Teammate rail stays compact with exactly three rows.
- Player 2 row uses Critical #BF3655 accent, a clear cable-tie/bound icon, name "Player 2", status exactly "속박 · 구조 필요".
- Player 3 and Player 4 remain normal with Thief Teal #36B7B0 dot and status "정상".
- Add one slim transient notice near top center below the timer, not a large modal: headline exactly "동료가 묶였습니다" and supporting line exactly "가위가 있어야 구조할 수 있습니다."
- Bottom-right equipment slot must visibly show scissors equipped, label exactly "가위 보유", without adding a key binding.
- Money Bag target slot remains "돈보따리 없음".
Style/medium: realistic production-ready Unity game HUD mockup, not concept art; clean modern interface with restrained playful accents.
Composition/framing: preserve every element position and scale from Image 1; do not enlarge the teammate rail or block gameplay view.
Constraints: show name, icon, and short status only for teammates; no teammate health, location, direction, distance, floor, room, map marker, or wall outline; no rescue progress bar because the player is not yet interacting; no invented keycap or control hint; no extra HUD panels; no watermark; render all Korean text verbatim and legibly.
Avoid: white opaque panels, oversized alerts, horror styling, clutter, English replacement text, duplicated labels.
```

## Bound and Rescue Needed — Icon Correction Pass

```text
Use case: precise-object-edit
Asset type: correction pass for approved-layout GetOut thief HUD style frame
Input images: Image 1 is the edit target.
Primary request: Change only the small red status icon inside Player 2's teammate row. Replace the scissors icon there with a clearly recognizable cable-tie/bound-wrists icon that communicates "bound". Keep the separate scissors equipment icon and label "가위 보유" in the bottom-right unchanged.
Constraints: preserve every other pixel-level composition, gameplay scene, HUD position, size, color, typography, all Korean text, Player states, objective, notice, weapon, and equipment; no new elements; no watermark.
```

## Teammate Outcomes

```text
Use case: precise-object-edit
Asset type: 16:9 PC game HUD style frame, GetOut thief role supplement state
Input images: Image 1 is the edit target and approved visual/layout baseline.
Primary request: Change only the thief teammate state rail and the top-left objective to demonstrate three Host-confirmed teammate outcomes: escaped, captured, and disconnected. Keep the same gameplay scene, first-person taser weapon, camera, lighting, 1920×1080 framing, compact translucent Ink Navy HUD clusters, typography, crosshair, health, timer, Esc menu, and bottom-right thief utility strip.
Required HUD content:
- Top-left objective panel label exactly "현재 목표"
- Objective text exactly "남은 탈출 경로를 이용하세요"
- Teammate rail stays compact with exactly three rows:
  1) name "Player 2", a simple exit-door/check icon, status exactly "탈출함"; use a calm cool accent, not a victory celebration.
  2) name "Player 3", a handcuff/captured icon, status exactly "체포됨"; use Critical #BF3655.
  3) name "Player 4", a disconnected-link icon, status exactly "이탈"; use muted neutral gray.
- Do not add a transient notice or large alert; these are stable aggregate states.
- Bottom-right slots remain "돈보따리 없음" and "장비 없음".
Style/medium: realistic production-ready Unity game HUD mockup, not concept art; clean modern interface with restrained playful accents.
Composition/framing: preserve every element position and scale from Image 1; the teammate rail remains only three slim rows and must not block the game view.
Constraints: state labels are Host-confirmed display only; do not imply that "탈출함" is a win; no teammate health, location, direction, distance, floor, room, map marker, or wall outline; no invented score/reward; no extra panels; no watermark; render Korean text verbatim and legibly.
Avoid: white opaque panels, celebratory confetti, oversized alerts, horror styling, clutter, English replacement text, duplicated labels.
```

## Money Bag Dropped — Initial Pass

```text
Use case: precise-object-edit
Asset type: 16:9 PC game HUD style frame, GetOut thief role Money Bag dropped state
Input images: Image 1 is the edit target and approved Money Bag carrying baseline.
Primary request: Show the immediate state after this thief loses the Money Bag because of a taser hit. Change only the first-person held object, objective/notice, personal weapon state, and bottom-right target slot. Preserve the same house scene, camera, lighting, 1920×1080 framing, compact translucent Ink Navy HUD clusters, teammate rail, timer, Esc menu, crosshair, health, and overall visual language.
Required HUD content:
- Remove the large carried Money Bag from the player's hands.
- Restore the same compact teal-and-black taser gun in first-person view as the approved base screen.
- Bottom-left taser returns to available, text exactly "테이저건" and "3 / 3"; remove the disabled symbol.
- Top-left label exactly "현재 목표"
- Objective text exactly "돈보따리를 다시 확보하세요"
- Replace the acquisition notice with one slim Critical transient notice under the timer:
  headline exactly "돈보따리를 떨어뜨렸습니다"
  supporting line exactly "테이저건 피격으로 소유권을 잃었습니다."
- Bottom-right Money Bag target slot changes to an inactive outlined state with label exactly "돈보따리 없음".
- Remove "-10%" and remove "공격·장비 불가".
- General equipment slot remains "장비 없음".
- Place the dropped Money Bag naturally on the floor in the visible corridor ahead, small enough to belong to the 3D world and without a floating map marker, direction arrow, distance label, glow column, or wall outline.
Style/medium: realistic production-ready Unity game HUD mockup, not concept art; clean modern interface with restrained playful accents.
Composition/framing: preserve all approved HUD positions and scale; keep the gameplay view open and readable.
Constraints: do not add a drop-key binding; do not show a global Money Bag tracker; the notice communicates event cause while the objective communicates next action; no extra panels; no watermark; render Korean text verbatim and legibly.
Avoid: oversized red warning overlay, horror styling, opaque white panels, loot compass, minimap, distance marker, English replacement text, duplicated labels.
```

## Money Bag Dropped — Weapon Correction Pass

```text
Use case: precise-object-edit
Asset type: correction pass for GetOut thief HUD Money Bag dropped style frame
Input images: Image 1 is the edit target. Image 2 is the approved weapon-shape reference only.
Primary request: In Image 1, change only the first-person taser weapon model and the tiny weapon thumbnail in the bottom-left so they exactly match the compact rounded teal-and-black taser gun silhouette, proportions, yellow lightning emblem, and hand pose shown in Image 2.
Constraints: keep Image 1's dropped Money Bag on the floor, Korean objective, Critical notice, teammate rows, timer, crosshair, health, "테이저건 3 / 3", bottom-right "돈보따리 없음" and "장비 없음", all layout, scene, lighting, colors, and text unchanged; do not move or resize any HUD cluster; no new elements; no watermark.
```
