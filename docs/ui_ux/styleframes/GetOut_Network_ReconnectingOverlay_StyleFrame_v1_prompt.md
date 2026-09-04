# GetOut Network Reconnecting Overlay Style Frame v1

생성 방식: Codex 내장 ImageGen 2단계 편집 생성. `GetOut_NetworkWarning_Collapsed_StyleFrame_v1.png`에서 실제 연결 끊김 후 자동 복구 상태로 전환하고 Card 크기와 Backdrop 균일도를 보정했다.

## 기준 이미지

- 1차 편집 대상: `GetOut_NetworkWarning_Collapsed_StyleFrame_v1.png`
- 결과물: `GetOut_Network_ReconnectingOverlay_StyleFrame_v1.png`

## 확정 의도

- Host가 최종 연결 해제로 판정하기 전 자동 복구를 시도하는 차단 상태다.
- 마지막 Gameplay 화면과 HUD를 유지한 채 전체에 Ink Navy `60%` Dim을 적용하고 Background Blur를 사용하지 않는다.
- 중앙 `560px` Warm Ivory Card에 Network 아이콘, 제목, 본문, Spinner와 현재 상태만 표시한다.
- Gameplay 입력을 차단하며 `X`, `Esc` 안내, Button, 수동 재시도와 Countdown을 제공하지 않는다.
- Error Red, 실패 문구와 결과 정보를 사용하지 않아 최종 연결 종료 상태와 구분한다.

## 1차 생성 프롬프트

```text
Use case: ui-mockup
Asset type: 1920×1080 GetOut game reconnecting overlay style frame
Primary request: Edit the supplied collapsed network-warning gameplay state into the blocking automatic reconnect state after the connection is actually lost.
Input image: GetOut_NetworkWarning_Collapsed_StyleFrame_v1.png is the edit target and visual source of truth.
Scene/backdrop: preserve the last rendered first-person Gameplay scene and all HUD in place, but remove the small collapsed Network Warning icon beside the timer.
Backdrop: apply a uniform full-screen Ink Navy #1B2230 overlay at approximately 60% opacity. Keep the house scene and HUD recognizable beneath it. No background blur, no black replacement, no vignette.
Centered card: create one bright Warm Ivory modal card, exactly about 560 px wide, moderate content-driven height around 300 px, Ink Navy 2 px border, 16 px corner radius, restrained soft shadow, 32 px internal padding. Keep the card clean and aligned, not collage-like.
Card content from top to bottom, centered:
1. simple 48 px network-connection outline icon in Ink Navy with one restrained Warning Yellow accent;
2. exact Korean title "연결을 확인하고 있습니다" in bold Ink Navy, about 28 px;
3. exact Korean body "게임에 다시 연결하는 중입니다." in regular Ink Navy, about 18 px;
4. a 24 px indeterminate circular spinner beside exact status text "서버 응답을 기다리는 중…" in smaller neutral text.
Hierarchy and meaning: this is a temporary automatic recovery state, not a final error and not a result screen. Gameplay input is blocked.
Interaction: no close X, no Esc hint, no button, no retry action, no countdown, no error code.
Text (verbatim): "연결을 확인하고 있습니다", "게임에 다시 연결하는 중입니다.", "서버 응답을 기다리는 중…".
Constraints: preserve the underlying scene composition and HUD exactly apart from removing the collapsed warning icon and adding the Dim plus centered card. No red error fill, no failure wording, no trophy, no character illustration, no extra panels, no watermark.
```

## 크기·Backdrop 보정 프롬프트

```text
Use case: ui-mockup
Asset type: correction to the 1920×1080 GetOut reconnecting overlay
Primary request: preserve the supplied reconnecting overlay design and exact Korean content, but correct only its geometry and backdrop uniformity.
Precise card correction: resize the centered Warm Ivory card to exactly about 560 px wide at 1920×1080, with a compact content-driven height around 300 px. Keep it centered. Retain 32 px padding, 16 px corner radius, Ink Navy 2 px border, soft restrained shadow. Scale and reflow the existing icon, title, body, spinner, and status text proportionally so all content remains comfortably inside without clipping.
Backdrop correction: use a uniform full-screen Ink Navy #1B2230 overlay at approximately 60% opacity. Remove any darker edge vignette or spotlight effect. Keep the underlying house and HUD recognizable, with no blur.
Text must remain verbatim: "연결을 확인하고 있습니다", "게임에 다시 연결하는 중입니다.", "서버 응답을 기다리는 중…".
Constraints: change only card size/layout refinement and uniform Dim. Preserve the underlying scene, HUD, colors, icon, content hierarchy, and lack of actions. No close X, no buttons, no new text, no watermark.
```

## 검토 기준

- 마지막 Gameplay 맥락은 보이지만 Card 밖 입력이 차단된 상태로 읽힌다.
- 자동 복구 중임을 제목과 본문으로 이해할 수 있어 Spinner Motion에만 의존하지 않는다.
- 최종 연결 종료·결과·수동 재시도로 오인할 Action이나 문구가 없다.
- 1920×1080에서 Card가 화면을 과도하게 덮지 않고 모든 문구가 잘리지 않는다.
