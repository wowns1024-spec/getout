# GetOut Personal Status Effect Style Frame v1 — ImageGen Prompts

생성 방식: Codex 내장 ImageGen. 승인된 `GetOut_ThiefHUD_Base_StyleFrame_v1.png`와 기존 `GetOut_ThiefHUD_SelfBound_StyleFrame_v1.png`를 편집 기준으로 사용했다. 상태 판정·지속 시간·행동 제한·우선순위는 `GAME_RULES.md`를 따랐다.

## Sleep Entry

```text
Edit the supplied 1920x1080 GetOut thief first-person HUD into the first 1.1-second Entry Alert frame for being hit by the homeowner's tranquilizer gun. Preserve the exact house scene, camera, HUD geometry, timer, teammate rail, bottom-left combat panel, bottom-right inventory, typography, and modern clean playful tone.

This is ONLY the entry phase:
- add one expanded 56 px-tall status card in the lower-left Status Tray directly above the existing health/combat panel
- the card uses translucent navy about 85%, a closed-eye plus small Z icon at 32 px, main Korean label exactly "수면", and a secondary cause line exactly "마취총 피격"
- no compact persistent pill at the same time, no top-center banner, no toast
- visually lower/disable the taser and show it as unavailable without adding an unrelated alert
- apply the required personal sleep effect: dark navy translucent overlay plus soft environmental blur so characters, objects, and precise location become difficult to identify, while HUD text remains crisp; shape the darkening like soft upper and lower eyelids
- place only two or three tiny Z doodles near the outer edges, never over the crosshair
- no flash, no screen shake, no horror, no full black screen.

Keep team status rows unchanged; this is the affected player's personal screen. All Korean text must be crisp and legible. Output a polished production-facing style frame, 16:9, 1920x1080.
```

## Sleep Persistent

```text
Edit the supplied GetOut sleep Entry Alert style frame into the stable Persistent Indicator phase during the same 5-second tranquilizer sleep. Preserve the blurred and darkened warm house scene, soft upper/lower navy eyelid vignette, two or three tiny edge Z doodles, crosshair, timer, teammate rail, combat HUD, inventory, typography, and all other layout.

Change only the lower-left status presentation:
- remove the expanded Entry Alert card and its cause line "마취총 피격"
- replace it in the same Status Tray directly above the combat panel with a compact 40 px-high translucent navy pill
- use a 24 px closed-eye + Z icon, text exactly "수면", and exact remaining-time sample "3.4초"
- the pill must use icon plus text plus timer, never color-only
- there must be no expanded card, no top-center notice, no toast, and no duplicate sleep indicator.

Keep the sleep visual effect strong enough that people, objects, and precise location cannot be clearly identified while all HUD text remains sharp. No full blackout, flash, shake, horror, or central warning. Output a polished production-facing style frame, 16:9, 1920x1080.
```

## Taser Persistent

```text
Edit the supplied 1920x1080 GetOut thief first-person HUD into the stable Persistent Indicator phase of a 3-second taser action-disable effect. Preserve the exact house, camera, crosshair, top timer, teammate rail, health, inventory, typography, layout, and clean modern playful tone.

Required personal status presentation:
- add one compact 40 px-high translucent navy pill in the lower-left Status Tray directly above the health/combat panel
- use a 24 px lightning-wrapped hand icon, main text exactly "행동 불가", and remaining-time sample exactly "1.8초"
- use a small restrained electric-yellow accent on icon/timer only; information must remain icon plus text, never color-only
- add a few thin angular electric doodles only along the left and right outer screen edges
- keep the center and crosshair perfectly clear; no blur, no RGB split, no glitch, no full-screen flash, no camera shake
- show the taser weapon still present but visibly disabled/muted in the player's hand; movement/attack/equipment/interaction are unavailable while camera rotation remains possible
- do not change teammate status rows because taser action-disable is not shown in the thief team status UI
- no Entry Alert card, no cause line, no top-center banner, no toast, and no duplicate indicator.

All Korean text must be crisp and legible. Output a polished production-facing style frame, 16:9, 1920x1080.
```

## Knockdown Persistent

```text
Edit the supplied 1920x1080 GetOut thief first-person HUD into the stable Persistent Indicator phase of the player's 15-second health-depletion knockdown. Preserve the same warm house, UI design system, timer, teammate rail, objective, inventory, typography, and clean playful competitive tone.

Required knockdown state:
- lower the first-person camera close to floor level with a modest natural tilt from collapse, but never rotate the whole screen dramatically
- hide/lower the taser weapon because attack and equipment use are unavailable
- bottom-left health must read exactly "체력 0 / 100"; show the taser retained but muted/disabled
- add one compact 40 px-high translucent navy pill in the lower-left Status Tray directly above the combat panel
- use a 24 px dizzy-head-with-stars icon, text exactly "기절", and exact remaining-time sample "12.8초"
- add a restrained desaturated vignette only around the outer edges and two or three small cartoon stars near the edges
- keep the crosshair and central gameplay area readable; no central blur, no camera shake, no full blackout, no horror, no full-screen red damage wash
- no Entry Alert card, no top-center banner, no recovery toast, no duplicate status indicator
- do not add an early-rescue prompt: ordinary health-depletion knockdown has no teammate early rescue.

All Korean text must be crisp and legible. Output a polished production-facing style frame, 16:9, 1920x1080.
```

## Bound Persistent — Corrected

```text
Correct the supplied GetOut self-bound first-person HUD into the stable Persistent Indicator phase for cable-tie binding. Preserve the exact warm house, camera, tied first-person wrists, bottom-edge cable-tie bands, timer, teammate rail, health 0/100, retained-but-disabled taser and scissors, typography, and modern clean playful style.

Fix the status hierarchy:
- completely remove the top-center "딱 묶였네!" Entry Alert and its action-restriction subtitle
- remove the existing oversized/expanded lower-left "속박" card
- add exactly one compact 40 px-high translucent navy status pill in the lower-left Status Tray directly above the combat panel
- use a 24 px tied-wrists icon and text exactly "속박"
- show no timer because cable-tie binding has no scheduled personal expiry
- replace the duplicated top-left current-state copy with an objective card labeled "현재 목표" and text exactly "동료의 구조를 기다리세요"
- keep the cable-tie bands as subtle static lower-edge VFX; no repeated tightening motion in this persistent frame
- no Entry Alert, no toast, no top-center banner, no duplicate status label, no escape prompt, and no self-release option
- keep the center clear; player may rotate camera but cannot move, attack, use equipment, or interact.

All Korean text must be crisp and legible. This corrected persistent frame supersedes the earlier mixed Entry/Persistent draft. Output 16:9, 1920x1080.
```
