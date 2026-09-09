# GetOut Key Binding v1

- Task: S15P21E101-267 / Story: S15P21E101-266
- 날짜: 2026-09-09
- 상태: 시안 제작·정적 QA 완료, 2026-09-09 사용자 디자인 승인으로 v1 확정
- [Figma 컴포넌트](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=990-8529)
- [시안 개요](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=989-8510)
- 기준: [톤앤매너 §8.17](../UI_UX_TONE_AND_MANNER.md), [제작 계획](GetOut_KeyBinding_v1_plan.md)

## 용도와 범위

조작 설정에서 현재 키를 보여주고, 같은 Setting Row 안에서 새 입력을 기다리는 컨트롤이다. HUD용 Key Hint와 용도가 달라 별도 컴포넌트로 제작했다. 기본 조작값을 확정하거나 게임 로직을 수정하지 않는다.

## 시각 명세

| 항목 | 값 |
| --- | --- |
| 컴포넌트 | GetOut / Key Binding v1, 990:8529 |
| State | Default / Focus / Rebinding, 3개 |
| 키캡 | 높이·최소 너비 40px, 너비는 내용에 맞춰 확장 |
| Hit Area | 최소 48×48px, 키캡 사방 4px 확장 |
| 좌우 Padding | 키캡 내부 각 12px |
| 글자 | GetOut/Caption/S, Noto Sans KR Regular 16/22 |
| 기본 배경 | Warm Ivory #F4EFE3 |
| 테두리·글자 | Ink Navy #1B2230, 테두리 2px 안쪽 |
| Radius | 키캡 8px / 외곽 Focus 12px |
| Focus | Hit Area 안쪽 2px Navy 링. 키캡과 링 사이 2px 간격 |
| Rebinding | Yellow 18% 배경 + 기존 Keyboard 24px + 대기 문구, 아이콘 간격 8px |
| 대기 Focus | 입력 대기 중인 컨트롤에 외곽 링 유지 |

대기 배경은 밝은 설정 Surface 위에 사용한다. 투명한 Yellow를 임의의 어두운 게임 배경에 직접 얹는 용도가 아니다. 범위 밖 Hover·Disabled 상태를 임의로 추가하지 않았다.

## Figma 편집 속성

| 속성 | 종류 | 연결 |
| --- | --- | --- |
| State | VARIANT | Default / Focus / Rebinding |
| Key Label#990:0 | TEXT | Default·Focus의 키 이름 |
| Waiting Label#990:4 | TEXT | Rebinding의 대기 문구 |
| Waiting Icon#990:8 | INSTANCE_SWAP | 기존 Keyboard 977:8190 |

1. 원하는 상태의 인스턴스를 배치한다. 키 이름을 바꾸면 너비가 자동으로 늘어난다.
2. Setting Row의 `Control#949:35`를 해당 Key Binding 상태로 교체한다. 원본을 분리하거나 수정하지 않는다.
3. 한글 대기 문구는 `키 입력 대기…`, 영어는 `Press a key…`를 사용한다.
4. 런타임의 기존 Binding은 Figma 표시 텍스트와 별도로 보관한다. 표시 상태 변경을 저장 완료로 간주하지 않는다.
5. 너비를 강제로 줄이거나 Scale하지 않는다. 긴 이름이 열을 넘으면 사전에 정의한 짧은 Localization 이름과 전체 이름 Tooltip을 사용한다. 임의 말줄임·원시 입력 코드는 금지한다.

## 배치와 원본 재사용

- `Setting Row / Base v1` 949:7756의 Horizontal 800px, Vertical 544px 인스턴스를 사용했다.
- 라벨·설명 영역과 Control 열이 분리되어, 키캡 너비 변경이 Action Label의 위치를 이동시키지 않는다.
- 오류는 기존 `Inline Message / Feedback v1`, Tone=Error / Emphasis=Helper 인스턴스를 Row 아래 8px에 배치했다. 오류 아이콘과 원인 문구를 함께 표시한다.
- 예시의 W, Left Shift, 왼쪽 Shift, Left Mouse Button, 마우스 왼쪽 버튼은 검토용 표시 이름이다. 실제 기본 Binding 표로 사용하지 않는다.
- 02_Components의 기존 설정 컴포넌트 묶음을 확장했다. 페이지를 새로 만들거나 기존 공통 자산을 재구성하지 않았다.

## 구현 인계 — 기존 정책 유지

| 사건 | 처리 |
| --- | --- |
| Click / Focus 중 Enter·Space | 해당 Row에서 대기 시작. 시작 입력 자체가 후보로 중복 등록되지 않게 검증 |
| 유효 Keyboard / Mouse 입력 | 후보 검증 후 반영. 그 전까지 기존 Binding 보존 |
| Esc | 항상 취소 우선. 기존 키·Binding·Focus 복원 |
| 다른 Keycap 선택 | 이전 대기 취소 후 새 Row 대기, 동시에 하나만 허용 |
| 예약 키 | 저장하지 않고 원인 Inline Error, 대기 유지 |
| 앱 Focus 상실·복귀 | 캡처 일시 정지 후 같은 대기 상태 복원. 임의 키 등록 금지 |
| 대기 진입·종료 | 100ms 색상 Fade만, Reduce Motion은 즉시 전환 |

자동 Timeout, 점멸·반복 Pulse·움직이는 Ellipsis는 없다. MVP 후보는 단일 키 또는 마우스 버튼이며 조합 입력은 지원하지 않는다. Shift·Ctrl·Alt는 독립 키로 처리한다. 미지정 상태로 비우는 기능은 없고 Delete·Backspace를 해제 명령으로 사용하지 않는다.

키 충돌이면 기존 정책대로 확인 Modal에서 두 Binding을 원자적으로 교환하거나 모두 유지한다. 교환 저장 실패 시 두 값 모두 복구한다. 해당 Modal 시안, 실제 입력 캡처·충돌·저장·Focus·Tooltip·접근성 연결은 S267에서 구현하거나 실행 검증하지 않았다.

## 토큰과 산출물

- 새 의미 Collection `GetOut Key Binding v1` 988:8511, Default 모드 1개, 별칭 변수 15개.
- GetOut Primitives에 Dimension/48 한 개만 추가했다. 기존 색상·수치는 변경하지 않았다.
- 변수 Scope와 WEB 전달 구문을 지정했다. WEB 구문은 Figma 인계용 이름이며 실제 Unity/CSS 구현이 아니다. 대응 런타임 코드가 없어 Code Connect는 만들지 않았다.
- [개요 PNG](GetOut_KeyBinding_v1_overview.png), [한글 PNG](GetOut_KeyBinding_v1_ko.png), [영문 PNG](GetOut_KeyBinding_v1_en.png), [좁은 폭 PNG](GetOut_KeyBinding_v1_qa.png)
- [정적 QA](GetOut_KeyBinding_v1_QA.md), [검증 데이터](GetOut_KeyBinding_v1_validation.json), [Figma 상태 기록](GetOut_KeyBinding_v1_state.json)

## 변경 기록

- 2026-09-09: 사용자 범위 승인 후 v1 시안 3개 상태와 보드 4개 제작. 한영 정적 QA 완료.
- 기존 Setting Row·Inline Message·Keyboard·Key Hint·Settings Scrollbar 원본 5개가 변경되지 않았음을 제작 전후 지문으로 확인했다.
- 2026-09-09: 시안 검토 후 사용자 `이어나가자` 요청을 디자인 승인으로 반영해 v1을 확정했다. 시각 요소와 PNG는 변경하지 않았다.
- 2026-09-09: 사용자 커밋·병합·승격 승인을 받았다. 이 문서는 커밋 전 검증 기록이며 실제 병합 결과는 S267 Jira와 연결 MR에서 추적한다. 실제 입력·저장 구현은 후속 범위다.
