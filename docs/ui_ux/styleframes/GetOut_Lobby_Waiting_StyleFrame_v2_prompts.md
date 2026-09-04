# GetOut Lobby / Waiting Style Frame v2 — 생성 프롬프트

## 참조 이미지 역할

- `GetOut_Lobby_Waiting_StyleFrame_v1.png`: 수정 대상과 시각 기준
- 사용자 제공 Radial Menu 이미지 2종: `G Hold + Mouse Direction Selection` 동작 원리 참고 자료
- Radial Menu 참고 이미지의 게임 Asset·색·Typography·구체 Layout은 복제하지 않음

## 1. Default State

```text
Use case: ui-mockup
Asset type: GetOut game lobby UI style frame, default state
Input image: Image 1 is the edit target and approved visual base.

Primary request:
Revise only the UI layout of Image 1 to make the first-person gameplay view feel open and unobstructed. Keep the same sunset mansion, yard, first-person launcher, four practicing characters, camera angle, lighting, palette, and premium stylized 3D rendering.

Remove completely:
- the large left player-list panel
- the large right practice-rules panel
- the always-visible bottom-right trap inventory panel
- the large bottom action bar
- all large opaque status windows

Replace with:
1. World-space player markers floating immediately above each visible character's head. Each marker is compact and readable:
   - Player1: small amber house/key role icon + "집주인" + "대기 중"
   - Player3: small teal money-bag icon + "도둑" + green check + "준비"
   - Player4: teal money-bag icon + "도둑" + "대기 중"
   - Player5: teal money-bag icon + "도둑" + green check + "준비"
   Use icon + short text, never color alone. Markers should have a subtle dark translucent backing only behind the label, scale with distance, and not overlap character heads.
2. Top-left: a very small, lightly translucent room identity cluster only: "GETOUT", "앞마당 연습방", "5/5".
3. Top-center: a slim low-opacity objective strip: "준비를 마치면 방장이 경기를 시작합니다."
4. Top-right: compact controls only: "방 코드 A7K9Q", copy icon, gear icon, exit icon. No large background block.
5. Bottom-left: reduce the weapon HUD to a small weapon icon plus "1 / 6". No paragraph.
6. Bottom-center: two compact controls with minimal translucent backing:
   - "희망 역할  집주인" with amber house icon
   - primary yellow button "준비"
   Include a tiny secondary action "역할 전환" without a large container.
7. Bottom-right: replace the trap list with only a compact keyboard hint: keycap "G" + "함정 선택". Add a tiny LEGO-brick trap icon and count "4" beside it.
8. Keep a small crosshair at the exact center.

Visual rules:
- Preserve Ink Navy #1B2230, Warm Ivory #F4EFE3, Playful Yellow #F1D66A, Homeowner Amber #E89B3C, Thief Teal #36B7B0.
- UI backing should be 45–60% translucent, only as large as the content needs.
- At least 70% of the gameplay scene must remain visually unobstructed.
- Use crisp, production-quality Korean UI typography.
- Playful tape/doodle accent only once, on the selected/primary action.
- No always-visible roster, no trap list, no rules card, no large slabs, no neon, no glass blur, no horror, no extra characters, no extra UI.
- Render every stated Korean label exactly and do not add unrelated text.
- This is the normal state before G is pressed, so do not show a radial wheel.

Constraints:
Change only the UI and player markers. Keep the environment, characters, camera, weapon, lighting, and 16:9 composition unchanged.
```

## 2. G Hold State

```text
Use case: ui-mockup
Asset type: GetOut game lobby UI style frame, G-key held trap radial selection state
Input images:
- Image 1: edit target. Preserve its scene, camera, characters, world-space markers, compact HUD, palette, and composition.
- Images 2 and 3: interaction references only for the radial selection principle. Do not copy their game assets, weapons, typefaces, colors, or exact designs.

Primary request:
Show the exact same GetOut lobby while the player is holding the G key to select a trap with the mouse.

State changes from Image 1:
- Add a subtle uniform Ink Navy dim over the 3D world, approximately 30% opacity. No blur and no time-stop effect.
- Fade nonessential HUD and world-space player markers to about 25% opacity, but keep them faintly visible for spatial context.
- Hide the crosshair while the radial menu is open.
- Place a compact 4-segment radial trap selector at the exact screen center, about 420 px outer diameter, with a 150 px clear center dead zone.
- Top segment is the only confirmed MVP trap and is currently selected:
  - playful LEGO-brick trap icon
  - text "레고 함정"
  - count "4"
  - Playful Yellow selection fill/outline plus shape emphasis
- The other three segments are clearly empty future slots: restrained dashed outlines and a small neutral dash only. Do not invent trap types or names.
- Show a small mouse-direction pointer extending from the center into the selected top segment.
- Center label: "레고 함정" on the first line and "보유 4" on the second line.
- Under the wheel, show concise help:
  - keycap "G" + "키를 놓아 선택"
  - "중앙으로 이동해 취소"
- Bottom-right normal-state "G 함정 선택" hint should be hidden while the wheel is open.

Visual rules:
- Wheel material matches GetOut UI: translucent Ink Navy #1B2230, Warm Ivory #F4EFE3 lines and text, selected wedge Playful Yellow #F1D66A.
- The wheel must feel clean, modern, slightly playful, and immediately understandable.
- Use icon, outline, position, and text together; not color alone.
- No large opaque center disk, no weapon icons, no fantasy runes, no sci-fi glow, no blur, no slow-motion visual effect, no new traps, no clutter, no full-screen inventory.
- Korean text must be crisp and rendered exactly.
- The online game world remains active; the dim is only a UI focus treatment.

Constraints:
Change only the UI state needed for the G-hold radial selector. Preserve the background, camera, characters, launcher, lighting, and 16:9 composition from Image 1.
```

## 생성 방식

- OpenAI 내장 ImageGen 사용
- 기존 Style Frame 수정 + 사용자 Radial Menu 레퍼런스를 사용한 guided generation
- 생성본은 UI 구조·톤앤매너 검증용이며 최종 Unity UI Asset이 아님
