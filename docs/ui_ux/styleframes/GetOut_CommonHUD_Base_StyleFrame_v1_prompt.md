# GetOut Common HUD / Base Style Frame v1 — 생성 프롬프트

## 참조 이미지 역할

- `GetOut_Lobby_Waiting_StyleFrame_v2_Default.png`: 승인된 GetOut 시각 Identity·Compact HUD Material 참고
- Figma `Common HUD / Base` node `104:256`: Safe Area·정보 위계·Anchor 참고
- 역할 장비와 Context Interaction은 Common Base에서 분리해 별도 상태로 검증

## 프롬프트

```text
Use case: ui-mockup
Asset type: GetOut Common In-game HUD / Base high-fidelity style frame
Input images:
- Image 1: approved GetOut visual identity and compact HUD material reference. Use its palette, typography, icon weight, translucent surfaces, and stylized 3D quality.
- Image 2: Figma information-architecture reference. Preserve its safe-area logic and information hierarchy, but do not copy the large opaque component sizes.

Scene:
- First-person gameplay inside the same large mansion at sunset.
- A warm, stylized 3D ground-floor hallway opening into a living room, with wood, stone, rugs, furniture, doors, stairs, and warm window light.
- Comic competitive party-game atmosphere, not horror.
- The player holds the same toy-like improvised launcher at lower right.
- Clear central sightline through the hallway; enough bright and dark background variation to validate HUD contrast.
- No visible enemies, no dramatic combat, no damage effect.

Common persistent HUD only:
1. Top-center compact phase/timer cluster, no large card:
   small label "본게임"
   large tabular time "05:42"
   thin Playful Yellow progress tick above or below.
2. Top-left compact objective cluster:
   small label "현재 목표"
   primary line "역할 목표를 수행하세요"
   use only a narrow translucent Ink Navy backing fitted to the text.
3. Top-right minimal keyboard hint:
   keycap "Esc" + "메뉴"
4. Exact center: small clean Warm Ivory crosshair with subtle dark outline.
5. Bottom-left compact combat status without a large panel:
   "체력 75 / 100" above a slim health bar
   small launcher icon + "6 / 6"
   fit content tightly with a 45–55% translucent backing.
6. Under the top-center timer, show one temporary slim system notice:
   icon + label "안내"
   primary line "탈출 경로 활성화"
   secondary line "위치는 직접 찾아야 합니다."
   narrow translucent backing, clearly temporary, visually lighter than timer.
7. Leave bottom-center and bottom-right empty in this Base state. Do not show an interaction prompt, role equipment, trap list, team roster, or inventory until the relevant context occurs.

Visual system:
- Ink Navy #1B2230, Warm Ivory #F4EFE3, Playful Yellow #F1D66A.
- Common HUD must not use Homeowner Amber or Thief Teal except when role-specific content is later added.
- Backings are 45–60% translucent, no blur, no large rectangles.
- Keep at least 80% of the gameplay scene unobstructed.
- Crisp Korean typography, concise labels, tabular numerals.
- Use icons and text together where meaning matters.
- Maintain a clean, modern, planned-mischief tone with almost no decorative doodles during gameplay.
- No oversized panels, no centered modal, no radial wheel, no player nameplates, no minimap, no quest marker, no distance/direction marker, no red damage vignette, no sci-fi neon, no military styling, no horror.
- Render all Korean text exactly and add no unrelated labels.

Output intent:
A production-quality UI/UX validation frame showing the common persistent HUD shell before role-specific equipment and contextual interaction UI are added. 16:9 landscape.
```

## 생성 방식

- OpenAI 내장 ImageGen 사용
- 승인된 Lobby v2를 Style Reference, Figma Common HUD를 Information Architecture Reference로 사용
- 생성본은 UI 구조·톤앤매너 검증용이며 최종 Unity UI Asset이 아님
