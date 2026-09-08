# GetOut Network Connection Ended / Participant Style Frame v1

생성 방식: Codex 내장 ImageGen 편집 생성. `GetOut_Network_ReconnectingOverlay_StyleFrame_v1.png`의 Card 구조와 Dim을 유지하고 일반 참가자의 최종 연결 종료 상태로 전환했다.

## 기준 이미지

- 편집 대상: `GetOut_Network_ReconnectingOverlay_StyleFrame_v1.png`
- 결과물: `GetOut_Network_ConnectionEnded_Participant_StyleFrame_v1.png`

## 확정 의도

- Host가 자동 복구 실패와 최종 연결 해제를 확정한 일반 참가자 상태다.
- 같은 진행 중 경기에는 다시 참가할 수 없음을 명확히 전달한다.
- 재연결 Overlay의 `560px` Warm Ivory Card와 Navy `60%` Dim을 유지해 상태 전환 시 Layout이 튀지 않게 한다.
- Spinner와 진행 상태를 제거하고 연결 종료 아이콘, 제목, 본문과 두 Action으로 교체한다.
- `게임 종료`는 Secondary, `메인 메뉴로`는 Primary이며 초기 Keyboard Focus는 `메인 메뉴로`에 둔다.
- `다시 연결`, 닫기, `Esc` 이탈과 자동 Countdown을 제공하지 않는다.

## 최종 생성 프롬프트

```text
Use case: ui-mockup
Asset type: 1920×1080 GetOut game final connection-ended dialog style frame
Primary request: Edit the supplied reconnecting overlay into the final connection-ended state for a regular non-host participant after automatic recovery has definitively failed.
Input image: GetOut_Network_ReconnectingOverlay_StyleFrame_v1.png is the edit target and visual source of truth.
Invariants: preserve the entire dimmed Gameplay scene, uniform Ink Navy 60% backdrop, centered 560 px Warm Ivory card, border, corner radius, shadow, and overall alignment exactly.
Card content changes:
- Replace the progress network icon with a simple 48 px disconnected-network outline icon in Ink Navy using a restrained Error Coral/Red accent mark. Do not fill the card red.
- Replace the title with exact Korean text "연결이 종료되었습니다".
- Replace the body with exact Korean text "현재 경기에는 다시 참가할 수 없습니다."
- Remove the spinner and "서버 응답을 기다리는 중…" status completely.
- Add a bottom action row with 16 px gap and two equal-height 52 px buttons: left neutral outlined Secondary button exact text "게임 종료"; right Highlight Yellow filled Primary button exact text "메인 메뉴로". Ink Navy button text. The Primary button is the initial keyboard-focus target, shown with the approved clear focus outline without hover animation.
- Increase only the card height as needed, around 360 px, keeping 32 px padding.
Meaning: this is a final unrecoverable connection-ended notice, not a temporary state. There is no same-match rejoin.
Interaction: no close X, no Esc hint, no Backdrop close, no "다시 연결" button, no automatic countdown.
Text (verbatim): "연결이 종료되었습니다", "현재 경기에는 다시 참가할 수 없습니다.", "게임 종료", "메인 메뉴로".
Constraints: preserve all underlying HUD and scene pixels. No retry action, no error code, no technical network values, no full-card red fill, no trophy, no extra panel, no watermark.
```

## 검토 기준

- 자동 복구 중 상태와 동일한 Card에서 내용만 전환된 것으로 보인다.
- 일반 참가자가 같은 경기에 재참가할 수 없음을 오해 없이 이해한다.
- `메인 메뉴로`가 명확한 기본 행동이고 `게임 종료`는 보조 행동으로 읽힌다.
- Error 의미를 아이콘과 Text로 전달하되 Card 전체를 붉게 만들지 않는다.
