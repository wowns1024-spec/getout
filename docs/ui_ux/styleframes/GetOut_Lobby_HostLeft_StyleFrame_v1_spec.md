# GetOut Lobby Exit Notice / Host Left Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02
- Variant: `LobbyExitReason=HostLeft`

## 제작 방식

- 제작 방식: Codex 내장 ImageGen 편집 생성
- 편집 대상: 승인된 `GetOut_Lobby_Waiting_StyleFrame_v2_Default.png`
- 구조 참고: `GetOut_MainMenu_ExitConfirm_StyleFrame_v1.png`, `GetOut_Network_ConnectionEnded_Participant_StyleFrame_v1.png`
- 정적 검토본: `GetOut_Lobby_HostLeft_StyleFrame_v1.png`

## 목적

방장이 나가 Host Migration 없이 로비가 종료된 사실을 명확히 알리고, 더 이상 유효하지 않은 로비 조작을 막은 채 Main Menu 복귀 행동 하나만 제공한다. 사용자의 확인을 묻는 화면이 아니라 이미 확정된 종료 결과를 전달하는 필수 Notice다.

## 화면 구성과 문구

- 배경: 승인된 Lobby Waiting v2를 마지막 상태 그대로 유지
- Backdrop: 화면 전체 Ink Navy `60%` Dim, Background Blur 없음
- Card: 중앙 `560px` Warm Ivory Surface, Ink Navy `2px` Border, `12px` Radius, 절제된 Shadow, Padding `32px`
- 상태 아이콘: Ink Navy 선형 House/Room과 작은 Error Coral 원형 X Accent, `48px`
- 제목: `방이 종료되었습니다.`
- 본문: `방장이 나가 로비가 종료되었습니다.`
- Primary Action: `메인 메뉴로`, Playful Yellow Fill, `184×56px`
- 초기 Focus: `메인 메뉴로`의 승인된 Focus Ring
- 닫기·취소·재시도·게임 종료·Countdown·기술 오류 정보 없음

## 공용 컴포넌트 재사용

- Card와 Backdrop은 공용 Modal의 Surface·Border·Dim 규칙을 재사용한다.
- 정보 계층은 승인된 Final Connection Ended Card의 `아이콘 → 제목 → 본문 → Action`을 사용하되, 로비 종료에는 불필요한 `게임 종료` Secondary를 제거한다.
- Button은 승인된 Primary Button과 Focus Variant를 그대로 사용한다.
- 화면 전용 Error Card·Toast·Banner·Illustration을 추가하지 않는다.

## 상태·상호작용 규칙

- `LobbyExited(LobbyExitReason.HostLeft)`를 받으면 즉시 로비 Gameplay·HUD·Pointer·Keyboard 입력을 모두 차단하고 Notice를 한 번만 연다.
- Host가 나간 뒤에는 Host Migration과 같은 방 재참가를 지원하지 않으므로 `다시 연결`, `재시도`와 닫기 Action을 제공하지 않는다.
- `Esc`와 Backdrop Click은 Notice를 닫지 않고 입력만 소비한다. 닫을 수 없는 이유는 본문의 `로비가 종료되었습니다`로 직접 설명한다.
- `Tab` Focus Scope에는 `메인 메뉴로` 하나만 포함한다. `Enter`, `Space`와 Pointer 선택은 모두 같은 Main Menu 복귀 요청을 실행한다.
- 복귀 요청은 한 번만 수락하고 전환이 시작되면 Button을 Loading-disabled로 바꿔 연속 입력을 차단한다.
- Main Menu Scene과 UI Root가 준비될 때까지 Notice와 입력 잠금을 유지한다.
- Main Menu 적용 뒤 Session의 로비 상태와 이전 생성 실패를 초기화하고 Main Menu 기본 Focus를 복원한다.
- `LobbyExitReason.SelfLeft`는 이 Notice를 표시하지 않고 Main Menu로 직접 복귀한다.
- `LobbyExitReason.NetworkError`는 같은 Layout을 재사용하되 원인·다음 행동이 다른 후속 Variant로 분리한다.

## Motion

- Notice는 공용 Modal Motion인 `160ms` Fade In과 `96→100%` Scale을 사용한다.
- Main Menu 전환 시작 시 `120ms` Fade Out을 사용하고 아래 로비 입력은 끝까지 복원하지 않는다.
- Reduce Motion에서는 Scale을 제거하고 `100ms` Fade만 사용한다.
- 같은 이벤트가 반복돼도 Modal Motion과 Scene 전환을 Queue하지 않는다.

## 접근성

- 제목·본문을 하나의 필수 상태 안내로 전달한 뒤 `메인 메뉴로`에 Focus를 둔다.
- Error 의미는 Coral 색상만이 아니라 X 아이콘과 종료 문구를 함께 사용한다.
- Focus는 이미 비활성화된 Lobby HUD로 이동하지 않는다.
- `메인 메뉴로`의 접근성 이름은 화면 Text와 동일하게 유지한다.
- 736px 이하에서는 Card가 화면 폭의 `90%`를 넘지 않게 축소하고 Button 높이·Text 크기는 유지한다.

## 검토 기준

- 방장이 나가 이미 로비가 종료된 결과로 즉시 이해되는가
- 확인·취소 Modal이 아니라 반드시 Main Menu로 이동해야 하는 Notice로 읽히는가
- 기존 Lobby 맥락이 남지만 모든 조작이 비활성 상태로 보이는가
- `메인 메뉴로`가 유일하고 명확한 다음 행동인가
- Error Coral이 작은 상태 Accent로만 사용되고 화면이 위협적으로 보이지 않는가
- 닫기·재시도·게임 종료·자동 이동처럼 계약에 없는 행동이 추가되지 않았는가

## 최종 생성 프롬프트

```text
Use case: ui-mockup
Asset type: 1920×1080 GetOut game Lobby Exit Notice / Host Left high-fidelity style frame
Input images:
- Image 1 is the edit target and source of truth for the approved Lobby Waiting v2 scene, player placement, first-person weapon, HUD, lighting, camera, and 16:9 composition.
- Image 2 is reference only for the approved Warm Ivory modal surface, border, restrained shadow, button, and focus styling. Do not use its Main Menu background or danger action.
- Image 3 is reference only for the approved final-notice information hierarchy: simple semantic icon, direct title, short body, and clear Primary action. Do not use its gameplay background or two-button arrangement.
Primary request: Edit Image 1 into the state immediately after LobbyExited(HostLeft). The room is definitively closed because the host left. Keep the player in the lobby context but block all interaction with a final centered notice.
Backdrop: uniform Ink Navy 60% dim, no blur and no red wash.
Centered notice: compact 560px Warm Ivory card, Ink Navy 2px border, 12px radius, restrained shadow, 32px padding. Use a 48px Ink Navy house/room outline with one small Error Coral circular X badge.
Text (verbatim): "방이 종료되었습니다.", "방장이 나가 로비가 종료되었습니다.", "메인 메뉴로".
Action: one Playful Yellow Primary button only, exact text "메인 메뉴로", with the approved initial focus ring.
Interaction meaning: final blocking notice, no close X, Cancel, Retry, Game Exit, automatic countdown, Esc dismiss or backdrop dismiss.
Constraints: preserve the approved lobby, camera, characters and HUD. No technical error code, network term, full-card red fill, extra panel, extra text or watermark.
```

## 승인 기록

- 사용자가 `Lobby Exit Notice / Host Left` 화면을 승인했다.
- 확정 종료 Notice, 방장 이탈 직설 문구, `메인 메뉴로` 단일 Action과 닫기·재시도 없음 구조를 v1 기준으로 확정한다.
