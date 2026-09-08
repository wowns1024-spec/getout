# GetOut Lobby Ready·Countdown Style Frame v1 — 생성 프롬프트

> 구현 정합성 메모: 이 문서의 Countdown 화면은 입력 잠금·HUD 약화·배경 Dim을 정한 기반 시안이다. 이후 승인된 Role Intro가 같은 5초의 실제 전면 콘텐츠이므로, 아래의 큰 중앙 숫자·최종 역할·입력 잠금 묶음을 Role Intro와 동시에 표시하지 않는다. 구현 기준은 `../GETOUT_CORE_SCREEN_TRANSITION_AUDIT_v1.md`를 따른다.

## 참조 이미지 역할

- `GetOut_Lobby_Waiting_StyleFrame_v2_Default.png`: 승인된 로비 기본 상태와 수정 기준
- Figma `Lobby / Ready` node `1:27`: 준비 완료 동작·정보 참고
- Figma `Lobby / Countdown` node `1:29`: 5초 Countdown 규칙·정보 참고
- Figma의 큰 불투명 Panel은 복제하지 않고 승인된 Minimal HUD 구조로 재해석

## 1. Ready State

```text
Use case: ui-mockup
Asset type: GetOut Lobby / Ready high-fidelity style frame
Input images:
- Image 1: edit target and approved Lobby v2 visual standard.
- Image 2: Figma state-reference only. Use its Ready-state behavior, not its large opaque panel layout.

Primary request:
Show the exact same 16:9 sunset front-yard lobby from Image 1 immediately after the local player presses Ready. Keep the gameplay view open and preserve the approved minimal HUD and world-space marker approach.

Change only the UI state:
- Keep the same mansion, yard, four visible characters, first-person launcher, camera, lighting, and composition.
- Top-center objective changes to: "준비 완료 · 방장을 기다리는 중…"
- The local player's bottom-center status becomes a compact Ready state:
  - amber house icon + "희망 역할  집주인"
  - small lock icon showing the role cannot be changed while Ready
  - replace the yellow "준비" button with a restrained Warm Ivory secondary button "준비 해제"
  - remove or visibly disable "역할 전환" without creating a large disabled slab
- Add one small green check Status Chip beside the local role: "준비 완료".
- Other players' world-space markers remain compact:
  - Player1 homeowner, "대기 중"
  - Player3 thief, check icon + "준비"
  - Player4 thief, "대기 중"
  - Player5 thief, check icon + "준비"
- Keep top-left room identity, top-right room code/settings/leave controls, bottom-left compact weapon count, bottom-right "G 함정 선택" and trap count exactly in the minimal approved style.
- Gameplay remains fully active: crosshair remains visible; do not dim the world; do not show countdown; do not lock weapon or movement.
- Add only a brief, subtle readiness confirmation near the bottom-center controls, not a modal or banner.

Visual rules:
- Preserve the approved palette and translucent compact UI from Image 1.
- Ready must be recognizable through check icon + text + state change, not green color alone.
- Keep at least 70% of the scene unobstructed.
- No large player list, no large action bar, no rules panel, no central overlay, no radial wheel, no blur, no extra characters, no new traps.
- Render Korean labels exactly; no unrelated text.

Constraints:
Change only UI state and labels. Preserve the approved environment, player placement, world-space markers, camera, lighting, and 16:9 composition.
```

## 2. Countdown State

```text
Use case: ui-mockup
Asset type: GetOut Lobby / 5-second Countdown high-fidelity style frame
Input images:
- Image 1: edit target and approved compact Lobby Ready visual.
- Image 2: Figma countdown-state reference only. Preserve its rules and information, but do not copy its large opaque modal.

Primary request:
Show the same 16:9 sunset front-yard lobby at the instant the 5-second match countdown begins. Communicate urgency and final role clearly while keeping the 3D scene visible.

Countdown behavior and UI:
- All players are now ready.
- All lobby gameplay input is locked: movement, shooting, trap placement, role change, Ready cancel, and game-start controls.
- Hide the crosshair.
- Hide all bottom interactive controls, weapon HUD, and trap-selection hint rather than showing large disabled buttons.
- Fade the top-left room cluster, top-right room controls, and world-space player markers to about 25% opacity so they remain context only.
- Apply a uniform Ink Navy dim over the full 3D scene at about 28% opacity. No background blur.
- Do not use a large opaque card.

Central countdown:
- At exact screen center, show small heading "경기 시작까지".
- Show a very large Warm Ivory number "5", approximately 180 px high.
- Surround the number with a thin circular progress ring; most of the ring Warm Ivory at low opacity and the active segment Playful Yellow.
- Add one restrained playful tape tick or hand-drawn accent on the active ring segment.
- Below the number, show a compact role confirmation:
  teal money-bag icon + "최종 역할  도둑"
- Below that, show a lock icon + "모든 조작이 잠겼습니다".
- Final small line: "5초 후 자동으로 시작합니다."
- The central group must use transparency and negative space, not a filled modal slab.

World-space marker state:
- Player1 is the final homeowner: amber homeowner icon.
- The other three visible players are final thieves: teal money-bag icons.
- Remove Waiting/Ready labels during countdown; final role icons only, faded as context.

Visual rules:
- Same approved GetOut palette, typography, and compact material treatment.
- Countdown number is the strongest visual element, final role second, locked-input message third.
- Countdown must feel short, competitive, and playful, not dramatic, scary, military, or cinematic.
- Use number, ring depletion, role icon, text, and lock icon together; do not rely on color alone.
- No player list, no action bar, no rules panel, no radial wheel, no large rectangle, no blur, no red warning wash, no extra characters, no new traps, no unrelated text.
- Render every Korean phrase exactly.

Constraints:
Change only the UI state. Preserve the environment, camera, player placement, first-person launcher, lighting, and 16:9 composition from Image 1.
```

## 생성 방식

- OpenAI 내장 ImageGen 사용
- 승인된 Lobby v2를 edit target으로 사용하고 Figma Ready·Countdown 상태를 규칙 참고 자료로 사용
- 생성본은 UI 구조·톤앤매너 검증용이며 최종 Unity UI Asset이 아님
