# GetOut Checkbox v1 제작 계획

- Task: S15P21E101-256 / Story: S15P21E101-250
- 작성일: 2026-09-08
- 상태: 2026-09-08 시안 제작·정적 QA 및 사용자 최종 디자인 승인 완료, Git 통합 대기
- 작업공간: C:/w256
- 브랜치: design/S15P21E101-256-settings-checkbox
- 기준 커밋: d894aed08
- Figma: https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z
- 기준: [톤앤매너 8.10](../UI_UX_TONE_AND_MANNER.md), [Switch 명세](GetOut_Switch_v1_spec.md)
- 조사 기록: [상태 파일](GetOut_Checkbox_v1_state.json)

## 1. 조사와 차이 — P0.a, P0.b, P0.c, P0.e, P0.f

| 대상 | 확인 결과 | 처리 |
| --- | --- | --- |
| 코드 | UI/LobbyUiTokens.cs 공통 색상·글꼴 존재. UI C#에서 Checkbox·Toggle 구현 검색 결과 없음 | 공통 토큰 재사용. 이번에는 디자인만 제작 |
| 문서 | 8.10에 크기·색상·Focus·Disabled·Motion 규칙 존재 | 확정 기준 유지 |
| Figma | 02_Components(219:23)에 Checkbox Set 없음. Switch 14종·Slider 21종 존재 | Checkbox / Base v1 신규 제안 |
| Figma 아이콘 | __Icon / Select Check v1(551:3960), 20×20px, Navy 체크 경로 존재 | 중첩 인스턴스로 재사용. 원본 변경·분리하지 않음 |
| 외부 라이브러리 | Material 3 Checkboxes와 Simple Design System Checkbox Field 검색됨 | 자체 토큰·규격의 로컬 컴포넌트 제안. 외부 원형을 GetOut 디자인으로 채택하지 않음 |
| 대응 차이 | 공통 6색과 Label/L·Body/M·Caption/S·Heading/M이 코드·Figma에서 일치 | 변경 없음 |
| 미정 | Checkbox Hover·Pressed, Control 모서리, 기본 Row 폭이 문서에 수치로 없음 | 아래 제안을 승인받고 제작 |
| 구현 격차 | Switch·Slider는 Figma/디자인 문서에 존재하나 설정 런타임 구현은 후속 | UI 구현·실제 입력 검증 완료로 표시하지 않음 |

Figma 조사 시 37개 컬렉션, 496개 변수, 텍스트 스타일 17개를 확인했다.
기존 변수의 ALL_SCOPES·코드 표기 누락, 폐기된 다른 컴포넌트는 이번 범위에서 정리하지 않는다.

## 2. 제작 범위 제안 — P0.d

- 컴포넌트: Checkbox / Base v1 하나.
- Value: Unchecked, Checked.
- State: Default, Hover, Pressed, Focus, HoverFocus, PressedFocus, Disabled.
- 2×7=14개 Variant. DisabledFocus, 부분 선택(Indeterminate), 부모/자식 일괄 선택은 제외.
- 편집 가능한 Label 텍스트 속성 하나. 선택/미선택 상태 문구는 추가하지 않으며 Check 형태로 구분.
- 왼쪽 28×28px Control, 오른쪽 Label, 간격 12px. Check는 기존 20×20px 인스턴스.
- 기본 Row 440px 폭, 최소 높이 48px, 좌우 Padding 12px, 상하 8px.
- 긴 Label은 줄바꿈하고 Row 높이만 확장. Control 크기는 유지, 수직 중심 정렬.
- Control 모서리 4px, 테두리 2px; Row 모서리 8px를 제안.
- Label까지 Row 전체 클릭. Focus는 Row 외부 2px 간격 + Navy 2px 선.
- Row 자체 최소 48px는 후속 외부 Setting Row 최소 72px와 구분한다.
- 기존 02_Components의 설정 계열 옆 독립 영역을 사용한다. 조사 당시 우측 끝 x=147000이며 제작 직전 다시 확인한다.

## 3. 시각 보완안 — 제작 범위 및 최종 디자인 승인 완료

- Checked: Yellow Fill + Navy Check·테두리.
- Unchecked: Ivory Fill + Navy 테두리.
- Hover: Row 배경에 Navy 4% Overlay.
- Pressed: Row 배경에 Navy 8% Overlay.
- Switch와 설정 계열의 피드백을 일관되게 하기 위한 별도 제안이다. Switch의 승인 값을 Checkbox에 자동 적용한 것이 아니다.
- Focus 조합은 해당 Overlay와 외곽 Ring을 함께 표시한다. Row 이동·확대·Stamp·Bounce 없음.
- Disabled: Surface #D2CEC5, Border #85868A, Label 및 Check #454B55. 선택값 유지, Row 일괄 투명도 저하 없음.
- 비활성 이유가 필요하면 외부 인접 안내로 설명한다. 이번에 새 Inline Message를 제작하지 않는다.

## 4. 토큰 계획 — P0.d, P0.e

GetOut Checkbox v1 컬렉션, Default 1모드, 24개 변수 제안.
색상은 기존 값의 별칭으로 만들고 기존 공통 변수는 수정하지 않는다.

| 토큰 | 값/참조 |
| --- | --- |
| Color/Checked Fill | Yellow VariableID:218:27 |
| Color/Unchecked Fill | Ivory VariableID:218:26 |
| Color/Border | Navy VariableID:218:25 |
| Color/Check | Navy VariableID:218:25 |
| Color/Label | Navy VariableID:218:25 |
| Color/Focus | Navy VariableID:218:25 |
| Color/Interaction Overlay | Navy VariableID:218:25 |
| Color/Disabled Surface | VariableID:229:65 |
| Color/Disabled Border | VariableID:229:66 |
| Color/Disabled Foreground | VariableID:229:67 |
| Size/Control | 28 |
| Size/Check | 20 |
| Size/Row Minimum | 48 |
| Size/Row Width | 440 |
| Radius/Control | 4 / Dimension/4 VariableID:353:1314 별칭 |
| Radius/Row | 8 / Radius/8 VariableID:231:66 별칭 |
| Gap/Label | 12 / Spacing/12 VariableID:218:2169 별칭 |
| Padding/X | 12 / Spacing/12 VariableID:218:2169 별칭 |
| Padding/Y | 8 / Spacing/8 VariableID:218:2168 별칭 |
| Stroke/Control | 2 / Stroke/2 VariableID:218:2174 별칭 |
| Stroke/Focus | 2 / Stroke/2 VariableID:218:2174 별칭 |
| Gap/Focus | 2 |
| Opacity/Hover | Figma OPACITY 4(%) → 실제 노드 opacity 0.04 |
| Opacity/Pressed | Figma OPACITY 8(%) → 실제 노드 opacity 0.08 |

새 변수는 실제 사용에 맞는 Scope와 WEB var(--getout-checkbox-...) 표기를 설정한다.
WEB 표기는 디자인 인계용 이름이며 실제 CSS나 Unity 구현 존재를 뜻하지 않는다.
기존 Label/L 22/28, Body/M 18/28, Caption/S 16/22, Heading/M 32/40을 재사용한다. 새 텍스트·효과 스타일과 테마 모드는 추가하지 않는다.

## 5. 산출물과 QA — P0.d, P0.f

- 사용 규칙 Guide, 14종 상태 비교 States, 한영 사용 예시 KO EN QA.
- 예시: 목록 포함 선택과 확인 문구. 실제 게임 설정 기능·기본값 확정과 구분해 QA용으로 표시.
- 긴 한영 Label, Check 형태, 28px Control 유지, Focus 외곽 잘림·행간 겹침, 텍스트·아이콘 대비를 검증.
- Disabled의 값 보존, 선택 상태와 Focus 의미 분리, 원본 체크 아이콘 비변경 확인.
- 명세·PNG·객체 ID·정적 QA 근거 정리 후 사용자 디자인 승인.
- 클릭/Space/Tab·저장·실행 Motion·해상도 대응 실측은 Unity 후속 Task. Figma에는 정적 상태만 제작하며 클릭 전환 프로토타입을 구현한 것으로 보고하지 않음.
- Check 100ms Fade, Reduce Motion 80ms Fade, 연속 변경 시 현재 상태에서 새 목표로 전환하는 규칙은 구현 인계 명세에 기록.

## 6. 다음 단계

P0.d 제작 범위 승인 후 P1 토큰 → P2 사용 규칙 보드 → P3 컴포넌트 → P4 정적 QA를 완료했다.
제작 결과는 [명세](GetOut_Checkbox_v1_spec.md), [QA](GetOut_Checkbox_v1_qa.md)에 기록했다. 이 계획의 제안 표현은 제작 전 판단 기록이다. 2026-09-08 사용자 최종 승인 후 톤앤매너 8.10에 승인된 배치·시각 규칙과 산출물 링크를 반영했다.
Unity·전체 설정 화면·Setting Row/Section 독립 컴포넌트, Scene·Prefab·패키지 변경은 제외한다.
