# GetOut Network Recovered Success Toast Style Frame v1

## 제작 방식

- 생성 도구: OpenAI 내장 ImageGen
- 작업 방식: 승인된 `GetOut_CommonHUD_Base_StyleFrame_v1.png`를 기준 이미지로 사용한 편집
- 출력 크기: ImageGen 생성본 1672×941을 고품질 Bicubic으로 기준 규격 1920×1080에 정규화

## 목적

자동 재연결과 최신 Host Snapshot 동기화가 끝난 뒤 Gameplay 입력이 복원된 상태를 검증한다. 전체 화면 Overlay나 추가 Banner 없이 기존 우측 상단 Notification Rail에 짧은 성공 Toast만 표시한다.

## 최종 생성 프롬프트

```text
Edit the supplied 1920x1080 GetOut gameplay HUD style frame. Preserve the entire underlying image, environment, weapon, crosshair, timer, objective, existing top-center informational Banner, Esc menu hint, health, ammo, and all existing HUD exactly as they are.

Add exactly one compact Korean success Toast to the upper-right Notification Rail. Place it below the existing Esc menu hint so it does not overlap any current HUD. Keep 32 px right safe margin. Toast width about 360 px, height about 64 px. Use the established GetOut UI language: opaque Ink Navy dark card, subtle restrained shadow, no glass blur, no glow, modest 8 px corner radius. Add a 4 px vertical Pale Mint / Success accent line along the left edge. Inside, use a clear 24 px network-signal-with-check icon in Pale Mint and one exact Korean message in warm ivory: "연결이 복구되었습니다". Use clean Noto Sans KR-like typography, approximately 18 px semibold, vertically centered. No title, no second line, no button, no close icon, no spinner, no countdown, no overlay, no dimming, no extra network banners, no duplicate toast.

This frame represents the steady visible state immediately after reconnection: gameplay is fully restored and readable. The Toast must remain subordinate to the match timer and must not obscure the play space or central crosshair. Maintain the original 1920x1080 aspect ratio and make the Korean text perfectly legible and spelled exactly.
```

## 검토 기준

- 문구는 `연결이 복구되었습니다` 한 줄만 사용한다.
- Toast는 우측·상단 32px Safe Margin을 따르는 Notification Rail에 두되 기존 `Esc 메뉴`와 겹치지 않게 그 아래에 배치한다.
- Ink Navy Surface와 Warm Ivory Label을 유지하고 Success Color는 왼쪽 Accent와 상태 아이콘에만 사용한다.
- 네트워크 맥락을 유지하기 위해 신호와 Check가 결합된 24px 아이콘을 사용한다.
- Button, 닫기 아이콘, Spinner, Countdown, Dim, Overlay를 추가하지 않는다.
- 기존 상단 중앙 Banner와 중앙 Crosshair를 가리지 않는다.
- Success Toast는 3초 뒤 오른쪽 Slide+Fade 120ms로 자동 퇴장한다. Reduce Motion에서는 100ms Fade만 사용한다.
