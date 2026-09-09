# GetOut Network Connection Ended / Host Style Frame v1

생성 방식: Codex 내장 ImageGen 2단계 편집 생성. 일반 참가자용 `GetOut_Network_ConnectionEnded_Participant_StyleFrame_v1.png`에서 Host 본문 Variant로 교체하고 누락된 Background HUD를 복원했다.

## 기준 이미지

- 1차 편집 대상: `GetOut_Network_ConnectionEnded_Participant_StyleFrame_v1.png`
- Background HUD 복원 기준: 같은 일반 참가자 Style Frame
- 결과물: `GetOut_Network_ConnectionEnded_Host_StyleFrame_v1.png`

## 확정 의도

- Room Host의 최종 연결 해제로 세션이 종료되고 정상 경기 결과와 보상을 확정할 수 없는 상태다.
- 일반 참가자 Variant와 Component, 아이콘, Action, Focus, Card 크기와 Backdrop을 모두 공유한다.
- 본문만 `세션이 종료되어 경기 결과와 보상이 확정되지 않았습니다.`로 변경한다.
- 긴 문장은 글자 크기와 Card 너비를 바꾸지 않고 중앙 정렬 2줄로 표시한다.
- `게임 종료` Secondary와 `메인 메뉴로` Primary를 유지하며 재연결 Action은 제공하지 않는다.

## Host Variant 생성 프롬프트

```text
Use case: ui-mockup
Asset type: 1920×1080 GetOut game final connection-ended host variant style frame
Primary request: Create the Room Host variant of the supplied final connection-ended dialog.
Input image: GetOut_Network_ConnectionEnded_Participant_StyleFrame_v1.png is the edit target and visual source of truth.
Invariants: preserve every pixel of the dimmed Gameplay scene, uniform Ink Navy backdrop, 560 px Warm Ivory card, disconnected icon, title, button row, button styling, Primary focus outline, border, spacing, and alignment exactly.
Change only the explanatory body text.
Keep title verbatim: "연결이 종료되었습니다".
Replace participant body with exact Host body: "세션이 종료되어 경기 결과와 보상이 확정되지 않았습니다."
Keep buttons verbatim: left Secondary "게임 종료", right focused Primary "메인 메뉴로".
Typography: keep the body at the same approved size and weight. If the longer Korean sentence does not fit one line inside the existing content width, wrap it naturally into two centered lines without shrinking the font or widening the card.
Meaning: the Room Host connection ended the session, so the match result and rewards were not finalized.
Interaction: no Host badge, no retry, no reconnect button, no close X, no Esc hint, no countdown, no error code.
Constraints: change only the body copy and necessary line wrapping. Do not move, resize, recolor, or regenerate any other element. No watermark.
```

## Background HUD 복원 프롬프트

```text
Use case: compositing
Asset type: correction to the 1920×1080 GetOut Host connection-ended variant
Input images: Image 1 is the edit target containing the correct Host card and Host body copy. Image 2 is the supporting source of truth for the complete dimmed Gameplay Snapshot and all background HUD.
Primary request: restore only the top background HUD elements that disappeared from Image 1, using Image 2 as the exact placement and appearance reference.
Restore beneath the Dim: top-left objective panel with its exact Korean text, top-center match timer group "본게임 / 05:42" with yellow accents, and top-right "Esc / 메뉴" control. Match Image 2's positions, scale, opacity under the Navy Dim, and styling exactly.
Preserve Image 1's centered Host Card completely unchanged, including disconnected icon, exact title "연결이 종료되었습니다", exact two-line body "세션이 종료되어 경기 결과와 보상이 확정되지 않았습니다.", buttons "게임 종료" and focused "메인 메뉴로", card size, spacing, border, and shadow.
Also preserve the entire room, weapon, bottom-left health HUD, uniform Dim, and all other pixels.
Constraints: restore only the missing top HUD from Image 2. Do not alter or regenerate the Host card, Host text, buttons, room geometry, lighting, or bottom HUD. No new elements, no watermark.
```

## 검토 기준

- 일반 참가자 Variant와 비교했을 때 본문 외 Layout 차이가 없다.
- Host가 결과와 보상을 확정할 수 없다는 사실을 기술 용어 없이 이해한다.
- 긴 본문이 두 줄로 자연스럽게 줄바꿈되고 Button 영역을 밀거나 Card 폭을 바꾸지 않는다.
- 마지막 Gameplay Snapshot의 목표·타이머·메뉴·Health HUD가 모두 Dim 아래 유지된다.
