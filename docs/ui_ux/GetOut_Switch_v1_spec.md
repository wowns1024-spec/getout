# GetOut Switch / Base v1 명세

- Task: S15P21E101-251 / Story: S15P21E101-250
- 제작일: 2026-09-08
- 상태: 시안 제작·정적 QA 및 사용자 최종 승인 완료, Git 통합 대기
- 승인일: 2026-09-08 (`확정 단계로 이어가자`)
- 근거: `docs/UI_UX_TONE_AND_MANNER.md` 8.10, 승인된 `GetOut_Switch_v1_plan.md`
- 작업공간/기준: `C:/w251`, `design/S15P21E101-251-settings-switch`, `671c7f71d`

## 1. Figma 산출물

기존 파일의 `02_Components` 안에 추가했다. 다른 컴포넌트와 페이지는 변경하지 않았다.

| 산출물 | Figma |
| --- | --- |
| Switch / Base v1 (14개 Variant) | [컴포넌트](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=906-7280) |
| 상태 비교 | [States](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=903-7287) |
| 한영 사용 예시 | [KO EN QA](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=914-7280) |
| 사용 규칙 | [Guide](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=903-7280) |

검토 PNG: `GetOut_Switch_v1_states.png`, `GetOut_Switch_v1_ko_en.png`, `GetOut_Switch_v1_guide.png`.
객체 ID·검증 기록: `GetOut_Switch_v1_state.json`.

## 2. 속성과 상태

| 속성 | 값 |
| --- | --- |
| Value | Off, On |
| State | Default, Hover, Pressed, Focus, HoverFocus, PressedFocus, Disabled |
| Label | 설정 이름. 기본 예시 `화면 흔들림` |
| On Label | 한국어 `켬`, 영어 `On` |
| Off Label | 한국어 `끔`, 영어 `Off` |

현재 값에 해당하는 상태 문구 하나만 표시한다. Disabled에서도 상태 문구와 손잡이 위치를 유지한다. DisabledFocus 같은 조합은 제공하지 않는다.

## 3. 형태와 배치

- 트랙 52×28px / 손잡이 20×20px / 트랙 모서리 14px.
- 트랙 안 손잡이의 왼쪽 위치: Off 4px, On 28px. 위쪽 4px.
- 행 최소 높이 48px. 라벨까지 포함한 행 전체를 클릭 대상으로 구현한다.
- 기본 시안 폭 440px. 왼쪽 라벨은 남은 폭을 채우고 줄바꿈하며, 오른쪽 값 문구와 트랙은 내용에 맞는 폭을 유지한다.
- 좌우 Padding 12px, 상하 Padding 8px, 라벨과 값 영역 사이 및 값 문구와 트랙 사이 간격 12px.
- 짧은 문구에서 최소 높이와 수직 중앙 정렬로 48px를 확보한다. 긴 문구는 72px·100px 등으로 자동 확장된다.
- 행 모서리 8px. Focus는 행 바깥 간격 2px + 선 2px. 기본 외곽 크기 448×56px이며 클릭 영역 크기에는 포함하지 않는다.
- Row 및 주변 컨테이너에서 포커스 잘림을 방지한다. 인접 행과 포커스 외곽이 겹치지 않게 최소 외곽 여유를 확보한다.
- 후속 Setting Row의 최소 72px 규칙과 이 Switch 자체의 최소 48px를 혼동하지 않는다.

## 4. 시각 규칙과 토큰

- On: Playful Yellow 트랙, Ink Navy 손잡이·테두리·글자.
- Off: Warm Ivory 트랙, Ink Navy 손잡이·테두리·글자.
- Hover: 행 배경 Navy 4%. Pressed: 행 배경 Navy 8%. 트랙과 글자에는 일괄 불투명도를 적용하지 않는다.
- Focus 조합은 같은 상태 배경에 Navy 외곽 링을 더한다. 위치 이동·확대·Bounce 없음.
- Disabled: Surface `#D2CEC5`, Border `#85868A`, Foreground `#454B55`. 행 전체 투명도를 낮추지 않는다.
- 역할색과 Success Green은 사용하지 않는다.
- 기존 `GetOut/Label/L` 22/28, `GetOut/Body/M` 18/28을 재사용한다. 설명 보드는 기존 Heading 및 Body/S 스타일을 사용한다. 새 텍스트·효과 스타일 없음.

`GetOut Switch v1` 컬렉션에 Default 1모드, 색상 별칭 9개와 수치 8개를 추가했다. 색상은 모두 기존 변수 참조이며, Scope와 WEB 표기를 설정했다.

Figma의 OPACITY 변수 바인딩은 퍼센트 단위를 사용한다. 따라서 변수값은 4와 8이고 실제 노드 opacity는 0.04와 0.08이다. 승인된 시각 강도를 바꾼 것이 아니다. WEB `var(--getout-switch-...)` 표기는 디자인 인계용 이름이며 실제 CSS 또는 Unity 구현을 의미하지 않는다. Unity로 인계할 때 4/8을 0~1 opacity로 그대로 전달하지 않는다.

Focus 간격 토큰은 외곽 기하 계산의 근거다. Figma 위치 좌표 자체가 자동 바인딩된 것은 아니므로 간격·트랙 치수를 바꾸면 손잡이 위치 및 Focus 외곽도 함께 재검증해야 한다.

## 5. 구현 인계 규칙 — 이번에 실행 검증하지 않음

- 독립 Boolean 설정은 변경 즉시 적용하는 Switch로 표현한다. 복수 선택/동의는 후속 Checkbox로 구분한다.
- Label 포함 행 클릭 및 Space로 한 번 전환, Tab으로 다음 설정 이동.
- Focus와 Hover는 현재 Value와 별도 상태로 관리한다. Pressed만으로 저장값이 미리 바뀌었다고 해석하지 않는다.
- 손잡이 이동 120ms. 연속 전환 시 현재 보간 위치에서 새 목표로 전환한다.
- Reduce Motion: 위치는 즉시 전환, 색상만 80ms Fade.
- Disabled는 Focus·Hover·Space·전환 Motion을 차단한다. 이유가 불명확하면 외부 인접 안내 영역에 이유를 제공한다.
- 예시 설정 이름과 예시 값은 한영 문구 QA용이며 기능 범위·기본값 확정이 아니다.

Figma에는 정적 상태와 속성 편집용 인스턴스를 만들었다. 클릭 전환 프로토타입은 연결하지 않았다. 실제 키보드·포인터·연속 입력·저장·모션·Unity 해상도 검증은 후속 구현 Task의 범위다.

## 6. 승인 경계

2026-09-08 사용자 최종 승인을 받아 Switch / Base v1의 디자인을 확정했다. Hover·Pressed 수치를 `UI_UX_TONE_AND_MANNER.md` 8.10에 Switch 전용 규칙으로 반영했다. 승인된 이미지와 Figma 형태는 변경하지 않았다.

Slider·Checkbox·설정 화면 전체, Unity 코드, Scene·Prefab·패키지·설정 저장소는 변경하지 않았다. 디자인 확정과 Git 통합/런타임 구현 완료를 구분한다. 2026-09-08 사용자에게 커밋·push·MR 생성 승인을 받았으며, 실제 통합 상태는 Jira S251과 GitLab에서 추적한다. S251은 기능 브랜치 → UX/UI/dev → UX/UI/main 병합 및 디자인 QA 완료 전까지 진행 중으로 유지한다.
