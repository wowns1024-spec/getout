# GetOut Switch v1 제작 계획

- Task: S15P21E101-251 / Story: S15P21E101-250
- 작성일: 2026-09-08
- 상태: 2026-09-08 사용자 최종 디자인 승인 완료, Git 통합 대기
- 작업공간: `C:/w251`
- 브랜치: `design/S15P21E101-251-settings-switch`
- 기준 커밋: `671c7f71d`
- Figma: https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z

## 1. 조사 결과 — P0.a~P0.c

| 대상 | 확인 결과 | 처리 |
| --- | --- | --- |
| 코드 | `LobbyUiTokens.cs`에 공통 색상·타이포그래피가 있음 | 재사용 근거 |
| 문서 | `UI_UX_TONE_AND_MANNER.md` 8.10에 Switch 크기·값·Focus·Disabled·Motion 규칙이 있음 | 제작 기준 |
| Figma | `02_Components` 페이지 `219:23`에서 Switch·Toggle 컴포넌트 없음 | Switch 신규 제작 |
| Figma 기반 | 기존 GetOut Primitives·Panel·Button 토큰과 Noto Sans KR 스타일 있음 | 기존 값·스타일 보존 |
| 외부 라이브러리 | Material 3 Switch·Simple Design System Switch Field 후보 검색됨 | 외부 디자인을 가져오지 않고 승인된 GetOut 규격의 로컬 컴포넌트 제작 제안 |
| 코드 연동 | UI 디렉터리에 설정 Switch 구현 파일 없음, 저장소에서 Code Connect 파일 검색 결과 없음 | Unity 구현·Code Connect 매핑 제외 |

공통 Navy `#1B2230`, Ivory `#F4EFE3`, Yellow `#F1D66A`, Disabled Surface `#D2CEC5`, Border `#85868A`, Label `#454B55`는 코드·문서·Figma에서 일치한다.
사용할 Label/L(22/28), Body/M(18/28), Caption/S(16/22)도 코드·Figma에서 일치한다.
Figma에만 있는 다른 스타일이나 일부 기존 변수의 ALL_SCOPES·코드 표기 누락은 이번 Task에서 수정하지 않는다.

## 2. 컴포넌트 범위 — P0.d

- 신규 컴포넌트: `Switch / Base v1` 하나.
- 값 축: `Value=Off|On`.
- 상태 축: `State=Default|Hover|Pressed|Focus|HoverFocus|PressedFocus|Disabled`.
- 조합 수: 2×7=14개. DisabledFocus 등 동작 불가능한 조합은 만들지 않는다.
- 텍스트 속성: `Label`, `On Label`, `Off Label`. 켬/끔 상태 문구는 항상 표시한다.
- Track 52×28px, Knob 20×20px, Label 포함 클릭 Row 최소 높이 48px.
- Label은 왼쪽, 값 문구와 Switch는 오른쪽에 둔다. 긴 Label은 줄바꿈에 따라 Row 높이를 늘린다.
- Focus Ring: Row 전체 바깥 Navy 2px, Row와 2px 간격. 주변 레이아웃에서 잘리지 않게 여유 공간을 확보한다.
- 이 Switch Row의 48px는 후속 Setting Row의 외부 최소 높이 72px와 구분한다.
- 설정 화면 전체나 다른 컴포넌트는 만들지 않는다.

## 3. 승인된 시각 보완안 — P0.e

기존 문서에서 수치로 지정하지 않은 Hover·Pressed는 아래 안으로 제작하고 2026-09-08 최종 디자인 승인을 받았다. `UI_UX_TONE_AND_MANNER.md` 8.10에 Switch 전용 규칙으로 반영했으며, Checkbox 등 다른 컴포넌트로 확대 적용하지 않는다.

- Hover: Row 배경에 Navy 4% Overlay.
- Pressed: Row 배경에 Navy 8% Overlay.
- Focus 조합에서는 같은 Overlay와 기존 Navy Focus Ring을 함께 표시.
- 이동·확대·Knob Bounce 없음. 누르고 있는 시각 상태와 저장된 On/Off 값을 분리.
- Disabled는 Hover·Pressed·Focus·전환 Motion 없이 현재 값과 Knob 위치 유지.

## 4. 토큰·스타일 계획 — P0.d~P0.e

기존 공통 토큰을 수정하지 않고 `GetOut Switch v1` 단일 Default 모드 컬렉션에 17개를 추가했다.

| 신규 토큰 | 값 또는 기존 변수 참조 |
| --- | --- |
| Color/Track On | Yellow `VariableID:218:27` |
| Color/Track Off | Ivory `VariableID:218:26` |
| Color/Knob | Navy `VariableID:218:25` |
| Color/Text | Navy `VariableID:218:25` |
| Color/Border | Navy `VariableID:218:25` |
| Color/Focus | Navy `VariableID:218:25` |
| Color/Disabled Surface | `VariableID:229:65` |
| Color/Disabled Border | `VariableID:229:66` |
| Color/Disabled Foreground | `VariableID:229:67` |
| Size/Track Width | 52 |
| Size/Track Height | 28 |
| Size/Knob | 20 |
| Size/Row Minimum | 48 |
| Radius/Track | 14 |
| Gap/Focus | 2 |
| Opacity/Hover | Figma 변수값 4(%) → 실제 노드 opacity 0.04 |
| Opacity/Pressed | Figma 변수값 8(%) → 실제 노드 opacity 0.08 |

색상 9개는 기존 Primitive 참조로 만들고, 수치 8개는 문서 규격 또는 위 보완안에 근거한다. 각 변수에 용도별 Scope와 Dev Mode 표기용 WEB 코드 표기를 설정한다. WEB 표기는 디자인 문서용 이름이며 실제 Unity API나 CSS 구현이 있다는 뜻이 아니다.

- 기존 간격 12px: `VariableID:218:2169` 재사용.
- 기존 Focus Stroke 2px: `VariableID:218:2174` 재사용.
- 기존 작은 Row Radius 8px: `VariableID:231:66` 재사용.
- 기존 Label/L, Body/M, Caption/S, Heading/M·Heading/S 텍스트 스타일 재사용. 새 폰트·스타일·그림자 없음.
- 기존 `02_Components`에 명확히 분리된 Switch 전용 검토 영역을 추가했다. 전체 페이지 구조 재편 없음.

## 5. 산출물과 검증 — P0.f

- Review: 14개 상태 비교, On/Off 및 Focus와 Disabled 구분.
- Usage: 한국어·영어 예시. 예시 옵션은 기능 구현 완료·기본값·알파 범위 확정을 뜻하지 않음.
- QA: 긴 라벨, 최소 클릭 영역, Focus 여백, 상태 문구 대비, 인스턴스 속성 변경, 토큰 바인딩 확인.
- 명세와 실제 검증을 구분: 120ms Knob 이동, Reduce Motion의 즉시 위치 전환·80ms 색상 Fade, Space·포인터 입력은 가능한 Figma 시연과 후속 Unity 검증 범위를 명시한다.
- 제작 완료 후 검토 이미지·명세·QA 기록을 남겼으며 사용자 최종 승인을 받았다.
- 승인 전 다음 컴포넌트 진행, 커밋·push·MR 생성, Unity·Scene·Prefab·설정 저장소 변경 없음.

## 6. 현재 상태

- P0.a~P0.c: 조사 완료.
- P0.d~P0.f: 사용자 제작 승인 완료.
- P1.a~P1.c: 기존 토큰·스타일 재사용, 컬렉션 1개/Default 1모드/변수 17개 추가 및 연결 검증 완료.
- P2.a~P2.b: 기존 `02_Components` 내부에 설명·상태 검토 영역 구성 완료. 기존 페이지 구조 보존.
- P3.a~P3.d: 기본 구조, 14개 상태, 텍스트 속성 3개, 한영 인스턴스 6개 제작 완료.
- P4.a~P4.c: 구조·대비·시각 QA와 PNG/명세 기록 완료. 실제 입력·저장·모션 검증 제외.
- Figma: 컴포넌트 세트 `906:7280`, 설명 `903:7280`, 상태표 `903:7287`, 한영 QA `914:7280`.
- 사용자 작업공간 확인 후 Jira S251은 진행 중으로 전환했다.
- 2026-09-08 사용자 요청 `확정 단계로 이어가자`로 최종 디자인 승인 완료.
- 2026-09-08 사용자의 `진행하자`로 커밋·push 및 UX/UI/dev 대상 MR 생성을 승인받았다. 실제 커밋·MR과 병합 상태는 Jira S251 및 GitLab에서 추적한다. 다음 컴포넌트는 아직 진행하지 않았다.
- Jira S251은 모듈 통합 전까지 진행 중 유지. Unity 구현은 이 디자인 Task의 완료 조건이 아니다.
- 상세 결과: `GetOut_Switch_v1_spec.md`, `GetOut_Switch_v1_qa.md`.
