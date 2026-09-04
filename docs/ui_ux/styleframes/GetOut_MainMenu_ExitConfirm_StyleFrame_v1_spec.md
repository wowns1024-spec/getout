# GetOut Main Menu / Exit Confirm Style Frame v1

- 상태: 사용자 승인
- 제작일: 2026-09-02
- 승인일: 2026-09-02

## 제작 방식

- 제작 방식: 승인된 Main Menu와 Confirmation Dialog·Secondary Button·Danger Button을 조합한 결정형 UI 시안
- 검증 문맥: Main Menu에서 `게임 종료`를 선택한 직후의 안전 확인 단계
- 정적 검토본: `GetOut_MainMenu_ExitConfirm_StyleFrame_v1.png`
- 대화형 검토본: `C:/Users/SSAFY/.codex/visualizations/2026/08/31/01a055be-be77-7a20-a476-ddc458eab113/getout-main-menu-exit-confirm-v1.html`

## 목적

Main Menu의 `게임 종료`를 즉시 실행하지 않고 한 번 더 확인한다. Modal이 열린 동안 배경 메뉴와 언어 선택을 잠그고, 최초 Focus와 `Esc`를 안전한 취소 경로에 연결해 연속 입력이나 실수로 게임이 닫히는 상황을 막는다.

## 구성

- 배경: 승인된 Main Menu 유지, 마지막 선택 항목은 `게임 종료`
- Backdrop: 화면 전체 Ink Navy `60%` Dim, Background Blur 없음
- Dialog: 화면 중앙, 너비 `640px`, Warm Ivory Surface, Ink Navy `2px` Border, `12px` Radius, Padding `32px`
- 제목: `게임을 종료할까요?`, Black Han Sans `32px`
- 본문: `GetOut을 종료합니다.`, Noto Sans KR `18px`
- Action 영역: 우측 정렬, 본문과 `32px` 간격, Button 사이 `16px`
- 안전 Action: `취소`, Secondary `160×56px`, 왼쪽 배치, 최초 Yellow Focus Ring
- 최종 Action: `게임 종료`, Error `#E66050` Fill, Ink Navy Label, 오른쪽 배치
- 닫기 아이콘: 생략. 명시적인 `취소`와 `Esc`가 같은 안전 경로를 제공함

## 상태·상호작용 규칙

- Modal이 열리면 배경 Main Menu의 Pointer·Keyboard 입력을 모두 차단한다.
- 최초 Keyboard Focus는 `취소`에 둔다.
- `Tab`과 `Shift+Tab`은 `취소`와 `게임 종료` 사이에서만 순환한다.
- `Enter`와 `Space`는 현재 Focus된 Button만 실행하며 Modal 진입 입력이 곧바로 `게임 종료`를 실행하지 않게 한다.
- `취소`와 `Esc`는 같은 안전한 취소 결과로 처리한다.
- Backdrop Click은 입력을 소비하지만 Modal을 닫지 않는다.
- `게임 종료`만 최종 Danger Action이며 최초 Main Menu 항목 자체에는 Error 색상을 사용하지 않는다.
- Danger Button에는 손그림 Arrow·Shake·Pulse·Flash를 사용하지 않는다.
- Dialog 등장은 `160ms` Opacity+Scale `96→100%`, 퇴장은 `120ms` Opacity+Scale `100→98%`를 사용한다.
- Reduce Motion에서는 Scale을 제거하고 즉시 상태를 전환한다.
- 좁은 화면에서 가로 Button 묶음이 들어가지 않으면 `취소` 위, `게임 종료` 아래의 세로 배열로 전환한다.

## 검토 기준

- Main Menu 맥락과 `게임 종료` 선택 상태가 Backdrop 아래에서 인지되는가
- Backdrop이 저택 맥락을 남기면서 배경 입력이 잠겼음을 전달하는가
- Dialog가 단순 확인에 필요한 크기만 차지하고 화면을 과도하게 가리지 않는가
- `취소`의 최초 Focus가 Danger보다 먼저 읽히는가
- Error Fill이 최종 `게임 종료` Action에만 제한되는가
- `취소`·`Esc`·Backdrop Click이 서로 다른 결과를 만들지 않는가
