# GetOut In-game Menu / Default Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-03
- 승인일: 2026-09-03
- 기준 해상도: 1920×1080, 16:9
- 기준 화면: `GetOut_CommonHUD_Base_StyleFrame_v1.png`
- 기준 문서: `UI_UX_TONE_AND_MANNER.md` 8.30 In-game Menu

## 1. 목적

온라인 경기 중 `Esc`로 여는 게임 메뉴의 기본 상태를 검증한다. 메뉴가 열려도 경기가 계속된다는 사실을 먼저 알리고, Gameplay 시야를 과도하게 덮지 않는 오른쪽 Side Panel 안에서 안전한 Action과 이탈 Action을 구분한다.

## 2. 화면 구성

- Gameplay 화면과 왼쪽·상단 HUD는 그대로 유지한다.
- 기존 오른쪽 상단 `Esc 메뉴` Hint는 메뉴가 열린 동안 숨긴다.
- Panel 밖 Gameplay에는 Ink Navy `20%` Dim만 적용하며 Blur를 사용하지 않는다.
- 오른쪽 Safe Area에 명목 너비 `440px`의 Warm Ivory Side Panel을 배치한다.
- Panel 순서는 `게임 메뉴` → 경기 진행 Warning → Action 목록 → `ESC 닫기`다.
- Action은 `계속하기`, `설정`, `경기 나가기`, `게임 종료` 순서로 배치한다.
- `계속하기`만 Primary이자 초기 Keyboard Focus로 표시한다.
- `설정`과 `경기 나가기` 사이에 더 큰 Group Gap을 두어 일반 기능과 이탈 행동을 분리한다.
- `경기 나가기`와 `게임 종료`는 기본 상태에서 Red Danger Fill을 사용하지 않는다.

## 3. 확정 문구

| 위치 | 한국어 |
| --- | --- |
| 제목 | `게임 메뉴` |
| Warning | `메뉴를 열어도 경기는 계속됩니다.` |
| Action 1 | `계속하기` |
| Action 2 | `설정` |
| Action 3 | `경기 나가기` |
| Action 4 | `게임 종료` |
| 하단 Hint | `ESC 닫기` |

## 4. 동작 기준

- 메뉴가 열려도 Time Scale과 Network Gameplay는 멈추지 않는다.
- `계속하기` 또는 최상위 상태의 `Esc`는 Panel을 닫고 최신 Gameplay Snapshot으로 복귀한다.
- `설정`은 진입점만 표시하며 설정 화면 자체는 사용자 결정에 따라 보류한다.
- `경기 나가기`와 `게임 종료`는 즉시 실행하지 않고 별도 Danger Confirmation을 연다.
- 메뉴가 열린 동안 Panel과 겹치는 오른쪽 HUD는 중복 표시하지 않는다.

## 5. 이번 시안에서 제외한 상태

- Settings Panel
- Leave Match Confirmation
- Quit Game Confirmation
- Host·Participant별 이탈 결과 문구
- Open·Close Motion과 Reduce Motion 비교

## 6. 최종 생성 프롬프트

```text
Use case: ui-mockup
Asset type: 1920×1080 game UI style frame, In-game Menu / Default
Input images: Image 1 is the edit target and approved GetOut Common HUD visual reference.
Primary request: Keep Image 1's first-person mansion gameplay scene, weapon, perspective, lighting, and all existing left/top HUD elements unchanged. Remove only the small top-right "Esc 메뉴" hint because the menu is now open. Add an open in-game menu as a fixed right-side panel.
Composition/framing: preserve the exact 16:9 gameplay framing. Apply a subtle Ink Navy 20% dim over the gameplay area outside the panel, with no blur. Place a 440px-wide panel flush to the right safe area, almost full height with restrained top/bottom margins. Do not center the panel and do not cover more gameplay than necessary.
Style/medium: polished shippable game UI mockup matching the approved GetOut UI—clean competitive heist-comedy tone, Warm Ivory paper-like surface, Ink Navy outlines and text, restrained Playful Yellow accents, slight paper texture, modest 8–12px corner radii, crisp practical spacing. No thick cartoon outlines, no glossy mobile UI.
Panel hierarchy: title at top; warning card below; then four full-width action buttons in a single vertical column. Add a larger group gap between the second and third buttons. First button is clearly selected/primary with Ink Navy fill and Warm Ivory text plus a small restrained Playful Yellow selection marker. Second, third and fourth buttons are neutral secondary buttons. Do not color the leave or quit buttons red in this default state.
Text (verbatim, Korean, render exactly once each, no extra characters): "게임 메뉴"; "메뉴를 열어도 경기는 계속됩니다."; "계속하기"; "설정"; "경기 나가기"; "게임 종료"; "ESC 닫기".
Typography: highly legible Korean sans-serif, bold title around 32px, body around 16px, button labels around 20px. The warning uses a warning triangle icon plus text and fits in at most two lines.
Interaction cues: initial keyboard focus is on "계속하기". Put the compact "ESC 닫기" hint at the bottom of the panel.
Constraints: preserve gameplay visibility and all non-right-side HUD content; gameplay continues visually behind the overlay; no settings content, no confirmation dialog, no pause icon, no word "일시정지", no additional menu items, no decorative clutter, no logo, no watermark, no motion blur, no background blur, no red danger fill, no duplicated text.
```
