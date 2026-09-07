# GetOut Network Warning Banner Style Frame v1

생성 방식: Codex 내장 ImageGen 편집 생성. 승인된 `GetOut_CommonHUD_Base_StyleFrame_v1.png`의 상단 Banner Rail을 편집 기준으로 사용했다.

## 기준 이미지

- 편집 대상: `GetOut_CommonHUD_Base_StyleFrame_v1.png`
- 결과물: `GetOut_NetworkWarning_Banner_StyleFrame_v1.png`

## 확정 의도

- Gameplay 입력을 유지하는 일시적인 연결 불안정 상태다.
- 기존 상단 중앙 Banner Rail의 내용을 교체하며 Banner를 추가로 쌓지 않는다.
- Network Warning은 탈출 안내와 관전 바보다 높은 표시 우선순위를 사용한다.
- Ping, 패킷 손실률, 오류 코드 같은 기술 수치를 노출하지 않고 플레이어가 체감할 영향만 설명한다.
- Pointer Lock Gameplay에서는 `X`, Button과 Pointer Interaction을 제공하지 않는다.
- 전체 화면 Dim, Loading Spinner와 Error Red 전체 Fill을 사용하지 않는다.

## 최종 생성 프롬프트

```text
Use case: ui-mockup
Asset type: 1920×1080 GetOut game network warning HUD style frame
Primary request: Edit the supplied approved common gameplay HUD into the temporary "unstable connection" warning state.
Input image: the supplied GetOut_CommonHUD_Base_StyleFrame_v1.png is the edit target and visual source of truth.
Composition: preserve the entire first-person house scene, timer, objective, menu, health, weapon, crosshair, lighting, camera, and every existing HUD placement exactly.
Replace only the existing top-center informational banner under the match timer ("안내 / 탈출 경로 활성화 / 위치는 직접 찾아야 합니다.") with one compact network warning banner in the same reserved banner rail. Do not add a second banner.
Warning banner content: at left, a simple broken-network or signal-with-exclamation outline icon in Warning Yellow; at right, exact Korean title "연결이 불안정합니다" and exact supporting text "입력이 늦게 반영될 수 있습니다."
Visual style: Ink Navy translucent surface matching the approved GetOut HUD, Warm Ivory text, Warning Yellow top accent and icon, subtle 1 px warm-gray outline, 12 px corner radius, soft shadow. Keep width around 520 px and height around 84 px.
Hierarchy: the warning title is clear but subordinate to the match timer. Supporting text is smaller and calm. The banner must not cover the timer, objective, menu, crosshair, or weapon.
Interaction state: gameplay continues. No close X, no button, no cursor interaction, no loading spinner, no dim overlay.
Text (verbatim): "연결이 불안정합니다", "입력이 늦게 반영될 수 있습니다."
Constraints: change only the banner content and warning accent; preserve all other pixels and existing Korean text as faithfully as possible. No ping value, no packet-loss percentage, no error code, no red danger fill, no flashing effect, no extra panels, no watermark.
```

## 검토 기준

- 1920×1080에서 타이머·목표·메뉴·조준점과 겹치지 않는다.
- Network 아이콘, 제목과 영향 설명을 함께 사용해 색상만으로 경고하지 않는다.
- Gameplay 입력이 유지되는 비차단 상태로 보이며 Modal이나 연결 끊김으로 오인되지 않는다.
- 같은 Banner Rail의 다른 정보와 동시에 표시되지 않는다.
