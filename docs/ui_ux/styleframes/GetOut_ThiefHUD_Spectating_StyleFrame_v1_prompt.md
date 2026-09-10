# GetOut Thief HUD / Spectating Style Frame v1

생성 방식: Codex 내장 ImageGen 편집 생성. 승인된 `GetOut_ThiefHUD_Base_StyleFrame_v1.png`를 편집 기준으로 사용했다.

## 기준 이미지

- 편집 대상: `GetOut_ThiefHUD_Base_StyleFrame_v1.png`
- 결과물: `GetOut_ThiefHUD_Spectating_StyleFrame_v1.png`

## 확정 의도

- 자동차 또는 하수구로 먼저 탈출한 도둑이 아직 탈출하지 않은 동료 도둑의 1인칭 시점을 관전하는 상태다.
- 개인 결과 대기 Card, 승패, 보상, Trophy, Spinner와 전체 화면 Dim을 사용하지 않는다.
- 기존 도둑 HUD와 Gameplay 시야를 유지하고 상단 중앙 타이머 아래에 얕은 관전 바 하나만 추가한다.
- 관전 바에는 `이전`, Eye 아이콘, `관전 중`, 대상 닉네임, `다음`만 표시한다.
- 실제 입력 Keycap은 Runtime Input Metadata가 확정되기 전까지 시안에 고정하지 않는다.
- 집주인 시점, 자유 카메라, 숨겨진 하수구나 Money Bag 위치 같은 추가 정보는 제공하지 않는다.

## 최종 생성 프롬프트

```text
Use case: ui-mockup
Asset type: 1920×1080 GetOut game spectator HUD style frame
Primary request: Edit the supplied approved thief HUD screenshot into the state seen by a thief who already escaped and is now spectating a remaining thief teammate.
Input image: the supplied GetOut_ThiefHUD_Base_StyleFrame_v1.png is the edit target and visual source of truth.
Composition: preserve the full 1920×1080 first-person house scene, observed teammate's existing thief HUD, objective, teammate rail, match timer, menu, health, weapon, equipment, crosshair, lighting, camera, and all existing placements exactly.
Add only one compact persistent spectator control bar centered below the existing top-center match timer, in the reserved banner rail area. The bar must be shallow and approximately 500×52 px, never a large card or modal.
Spectator bar structure from left to right: small left chevron with text "이전", a thin divider, a simple eye icon with exact text "관전 중", observed nickname exact text "Player 3" in stronger weight, another thin divider, text "다음" with small right chevron.
Visual style: Ink Navy translucent surface about 78%, Warm Ivory text, one restrained Thief Teal accent on the eye icon or nickname, subtle 1 px warm-gray outline, 12 px corner radius, very soft shadow. Match the approved GetOut HUD typography, materials, spacing, and clean competitive-comic tone.
Hierarchy: "관전 중" and "Player 3" must read clearly but remain subordinate to the 00:42 match timer. The bar must not cover the timer, objective, teammate list, crosshair, or menu.
State meaning: no personal win result, no reward, no trophy, no waiting spinner, no dim overlay, no result card.
Text (verbatim): "이전", "관전 중", "Player 3", "다음".
Constraints: change only the new spectator bar; preserve every other pixel and all existing Korean HUD text as faithfully as possible. No free-camera label, no homeowner information, no map, no extra hidden information, no large panels, no decorative illustration, no watermark.
```

## 검토 기준

- 1920×1080에서 타이머, 목표, 팀 상태, 메뉴와 겹치지 않는다.
- 관전 대상의 기존 HUD를 가리지 않고 중앙 조준 시야를 보존한다.
- 대상 전환 가능성과 현재 관전 대상을 Text와 방향 아이콘으로 함께 전달한다.
- 탈출 결과를 조기에 축하하거나 최종 보상을 노출하는 요소가 없다.
