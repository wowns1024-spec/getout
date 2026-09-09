# GetOut Slider v1 제작 계획

- Task: S15P21E101-253 / Story: S15P21E101-250
- 날짜: 2026-09-08
- 작업공간: C:/w253
- 브랜치: design/S15P21E101-253-settings-slider
- 기준 커밋: 0087034d8
- 상태: 2026-09-08 시안 제작·정적 QA 및 사용자 최종 디자인 승인 완료 (`승인할게`). Git 통합 대기.

## P0.a–c 조사

`docs/UI_UX_TONE_AND_MANNER.md` 8.11을 기준으로 한다. `LobbyUiTokens.cs`의 Navy #1B2230, Ivory #F4EFE3, Yellow #F1D66A 및 Disabled 세 색상은 Figma와 일치한다. Label/L 22/28, Body/M 18/28, Caption/S 16/22도 재사용한다.

Figma 파일 wVisIs5Xb5BGX0bP80dK7Z에는 36개 컬렉션, 474개 변수, 17개 텍스트 스타일이 있다. `02_Components`(219:23)의 컴포넌트 및 이름 검색에 Slider는 없었다. UI 스크립트 디렉터리에서도 Slider 검색 결과가 없었다. 이는 저장소 전체의 모든 에셋에 Slider가 없다는 뜻이 아니다.

라이브러리 조회 후 Simple Design System 범위에서 Slider Field·Sliders 후보를 찾았다. 상세 호환성 검증이나 가져오기는 하지 않았다. 확정된 GetOut 규격과 편집권을 유지하기 위해 로컬 신규 제작을 제안한다. 기존 Progress Bar는 읽기 전용 진행 표시이므로 입력 Slider로 변경하지 않는다.

## P0.d 제작 범위 제안

- 컴포넌트: Slider / Base v1 하나. 기존 02_Components 페이지에 구분된 검토 영역으로 추가한다.
- State: Default, Hover, Drag, Focus, HoverFocus, DragFocus, Disabled.
- Position: Min, Mid, Max. 3×7=21개 정적 Variant. 실제 연속값을 3단계로 제한하는 정책이 아니다.
- TEXT 속성: Label, Value Label. 값 문구만 교체하면 핸들이 자동 연동되는 구현으로 설명하지 않는다.
- 기본 Row 640×64px 제안. 왼쪽 Label 192px, 간격 16px, 입력 영역 348px(양끝 여유 각 14px + Track 320px), 간격 12px, 값 영역 72px.
- Track 320×8px, Handle 24px; Hover·Drag 28px. 입력 영역 높이 최소 40px.
- 긴 Label은 줄바꿈하고 Row 높이만 필요한 만큼 확장하는 안을 제안한다. Track·Handle 크기는 줄이지 않는다. 64px 고정 규칙의 예외로 사용자 승인 후 명세한다.
- Focus는 Row 바깥 Navy 2px, 간격 2px. 확대 Handle과 Focus가 끝점에서 잘리지 않게 한다.
- 중립 Track은 기존 Navy 24% 토큰을 사용하고 Yellow 진행 구간·Navy Handle·현재 숫자로 값을 구분하는 안을 제안한다. 정적 대비 QA에서 검증한다.
- Disabled는 중립 Track/진행 구간/Handle·Label을 사용하되 현재 위치와 값은 유지한다. 입력·Focus·Hover·Motion은 허용하지 않는 것으로 명세한다.
- 한영 예시 6개 이상: 음량 최소·중간·최대, 감도 소수점, 긴 한영 Label, 비활성 이유. 예시값은 기본값 확정이 아니다.

## P0.d–e 토큰 계획

새 `GetOut Slider v1` 컬렉션 1개, Default 모드 1개, 전용 변수 22개를 제안한다. 기존 변수·스타일은 수정하지 않는다.

| 변수 | 값 / 재사용 원본 |
| --- | --- |
| Color/Track | Navy 24%, VariableID:464:23 |
| Color/Progress | Yellow, VariableID:218:27 |
| Color/Handle | Navy, VariableID:218:25 |
| Color/Text | Navy, VariableID:218:25 |
| Color/Focus | Navy, VariableID:218:25 |
| Color/Disabled Track | Disabled Surface, VariableID:229:65 |
| Color/Disabled Progress | Disabled Border, VariableID:229:66 |
| Color/Disabled Foreground | Disabled Label, VariableID:229:67 |
| Size/Row Width | 640, VariableID:363:1469 |
| Size/Row Minimum | 64, VariableID:627:24 |
| Size/Label Width | 192 (신규 수치) |
| Size/Track Width | 320, VariableID:353:1315 |
| Size/Track Height | 8, VariableID:451:27 |
| Size/Handle | 24, VariableID:661:4875 |
| Size/Handle Active | 28 (신규 수치) |
| Size/Hit Height | 40, VariableID:632:23 |
| Size/Value Width | 72 (신규 수치) |
| Gap/Label Control | 16, VariableID:434:2551 |
| Gap/Control Value | 12, VariableID:434:2550 |
| Gap/Endpoint | 14 (신규 수치) |
| Gap/Focus | 2 (신규 수치) |
| Stroke/Focus | 2 (신규 수치) |

색상·기존 수치는 alias로 연결하고 새 변수에 명시적인 Scope와 코드 표기를 제공한다. Unity 구현이 없는 신규 표기는 구현된 식별자가 아니라 인계용 제안으로 구분한다. 원형 Handle·Track 반원 끝의 고정 기하는 예외로 명세한다. 새 폰트·효과 스타일·테마는 만들지 않는다.

## P0.f 차이와 제외 범위

- 문서에 Slider 규칙은 있으나 조회한 Figma 공통 컴포넌트 영역 및 UI 스크립트에는 해당 구현이 없다. Figma 디자인부터 제작한다.
- Figma 전용 변수·다른 컴포넌트의 기존 ALL_SCOPES 및 모드 이름은 이번 범위에서 정리하지 않는다.
- 사용 예정 공통 색상·타이포그래피에는 충돌이 없다. 중립 Track 선택, Row 폭·긴 Label 확장은 신규 제작 제안이다.
- 방향키 음량 5%/감도 0.1, Shift 10%/0.5, Home/End·Clamp·Metadata 및 120ms 확대는 문서에 명세한다. 실제 키 입력·드래그·저장·Motion 재생 검증은 Unity 후속이다.
- 감도 Min/Max·기본값, Reduce Motion 세부 동작을 임의 확정하지 않는다.
- 전체 설정 화면, Checkbox, Unity 코드, Scene·Prefab·패키지, Code Connect는 제외한다.

## 다음 단계

P0 범위 승인 → P1 토큰 → P2 기존 페이지 내 문서·검토 영역 → P3 컴포넌트 → P4 정적·한영 QA → 사용자 최종 디자인 승인을 완료했다. 제작 결과와 승인 후에도 유지되는 대비 제한은 `GetOut_Slider_v1_spec.md`, `GetOut_Slider_v1_qa.md`를 참고한다. 커밋·push·MR은 별도 요청 후 진행한다.

위 P0 제안 문구는 제작 전 합의 기록으로 보존한다. 생성 ID의 최신 원장은 `GetOut_Slider_v1_created.json`이며, `GetOut_Slider_v1_state.json`은 제작 전 조사 스냅샷이다.
