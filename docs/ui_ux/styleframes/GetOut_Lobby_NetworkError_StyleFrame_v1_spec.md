# GetOut Lobby Exit Notice / Network Error Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-03
- Variant: `LobbyExitReason=NetworkError`

## 제작 방식

- 제작 방식: Codex 내장 ImageGen 편집 생성
- 편집 대상: 사용자 승인 `GetOut_Lobby_HostLeft_StyleFrame_v1.png`
- 정적 검토본: `GetOut_Lobby_NetworkError_StyleFrame_v1.png`

## 목적

일시적인 연결 확인과 자동 복구가 아니라 `LobbyExited(NetworkError)`로 로비 세션이 최종 종료된 상태를 전달한다. Host Left와 같은 공용 Exit Notice 구조를 사용하고, 네트워크 연결 확인 뒤 Main Menu로 복귀하는 행동 하나만 제공한다.

## 화면 구성과 문구

- 배경·Backdrop·Card·간격: 승인된 `Lobby Exit Notice / Host Left`와 동일
- 상태 아이콘: Ink Navy 선형 Disconnected Network/Wi-Fi와 작은 Error Coral 원형 X Accent, `48px`
- 제목: `로비 연결이 종료되었습니다.`
- 본문: `네트워크 연결을 확인한 뒤 메인 메뉴로 돌아가 주세요.`
- Primary Action: `메인 메뉴로`, Host Left와 동일한 Playful Yellow Fill·크기·Focus Ring
- 닫기·취소·재시도·다시 연결·게임 종료·Countdown·기술 오류 정보 없음

## Host Left Variant와의 공통·차이

| 항목 | Host Left | Network Error |
| --- | --- | --- |
| Card·Backdrop | 공통 | 공통 |
| 종료 원인 | 방장 이탈 | 최종 네트워크 오류 |
| 아이콘 | House/Room + X | Disconnected Network + X |
| 제목 | `방이 종료되었습니다.` | `로비 연결이 종료되었습니다.` |
| 본문 | 방장 이탈 설명 | 네트워크 확인 안내 |
| Action | `메인 메뉴로` | `메인 메뉴로` |

## 상태·상호작용 규칙

- 이 Variant는 Network가 자동 복구 가능성을 종료하고 `LobbyExited(LobbyExitReason.NetworkError)`를 전달한 뒤에만 표시한다.
- 일시적인 연결 불안정에는 Network Warning Banner, 자동 복구 중에는 Reconnecting Overlay를 사용하며 이 최종 Notice를 먼저 표시하지 않는다.
- 이벤트 수신 즉시 로비 Gameplay·HUD·Pointer·Keyboard 입력을 모두 차단하고 Notice를 한 번만 연다.
- `Esc`와 Backdrop Click은 Notice를 닫지 않고 입력만 소비한다.
- `메인 메뉴로`가 유일한 Focus 대상이며 Enter·Space·Pointer 선택은 같은 복귀 요청을 실행한다.
- 복귀 요청은 한 번만 수락하고 Main Menu 적용 전까지 Notice와 입력 잠금을 유지한다.
- 계약에 재접속 가능 여부가 제공되지 않으므로 `다시 연결`·`재시도`를 UI가 임의로 추가하지 않는다.
- 기술 오류 코드, Ping, 서버 이름, Timeout 시간과 내부 Network 상태를 표시하지 않는다.

## Motion과 접근성

- Host Left와 같은 `160ms` Fade+Scale In, `120ms` Fade Out을 사용한다.
- Reduce Motion에서는 Scale을 제거하고 `100ms` Fade만 유지한다.
- 제목·본문을 하나의 필수 상태 안내로 전달한 뒤 `메인 메뉴로`에 Focus를 둔다.
- Error 의미는 색상만이 아니라 Disconnected Network 아이콘과 종료 문구를 함께 사용한다.
- 736px 이하에서는 Card를 화면 폭의 `90%` 이내로 축소하되 Button 높이와 Text 크기는 유지한다.

## 검토 기준

- 일시적인 재연결 중이 아니라 로비 연결이 최종 종료된 상태로 이해되는가
- Host Left와 같은 공용 Exit Notice로 보이면서 종료 원인은 분명히 구분되는가
- 네트워크를 확인한 뒤 Main Menu로 이동하라는 다음 행동이 명확한가
- 복구 가능성을 모르는 UI가 `다시 연결`을 임의로 제공하지 않는가
- Error Coral이 작은 Accent로만 사용되고 기술적이거나 위협적인 화면이 되지 않는가

## 최종 생성 프롬프트

```text
Use case: ui-mockup
Asset type: GetOut Lobby Exit Notice / Network Error high-fidelity style-frame variant
Input image: Image 1 is the edit target and approved source of truth for the complete Host Left notice.
Primary request: Create the LobbyExited(NetworkError) variant by changing only the semantic icon, title, and body inside the existing centered card. Preserve every other pixel, layout property, size, spacing, backdrop, lobby HUD, characters, camera, and button exactly.
Exact changes:
- Replace the house/room with X icon with a simple 48px disconnected-network or Wi-Fi-off outline icon in Ink Navy, plus one restrained Error Coral circular X accent.
- Replace the title with exact Korean text: "로비 연결이 종료되었습니다."
- Replace the body with exact Korean text: "네트워크 연결을 확인한 뒤 메인 메뉴로 돌아가 주세요."
- Keep the single Primary button exact text: "메인 메뉴로"
Meaning: this appears only after LobbyExited(NetworkError) has definitively ended the lobby session. It is not the temporary automatic-recovery overlay.
Constraints: no Retry, Reconnect, Cancel, Close X, Game Exit, error code, technical value, countdown, helper text, extra panel, red wash, blur, decoration, watermark, or other text.
```

## 승인 기록

- 사용자가 `Lobby Exit Notice / Network Error` 화면의 다음 진행을 승인했다.
- 최종 로비 연결 종료 문구, Disconnected Network+X 아이콘, `메인 메뉴로` 단일 Action과 다시 연결·닫기 없음 구조를 v1 기준으로 확정한다.
