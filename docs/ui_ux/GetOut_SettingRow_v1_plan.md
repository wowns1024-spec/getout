# GetOut Setting Row v1 제작 제안

- Task: S15P21E101-257 / Story: S15P21E101-250
- 작성일: 2026-09-08
- 상태: 2026-09-08 시안·정적 QA 완료 및 사용자 최종 디자인 확정.
- 작업공간: C:/w257
- 브랜치: design/S15P21E101-257-setting-row
- 기준 커밋: ea9c65f54
- Figma: https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z
- 기준: [톤앤매너 8.14](../UI_UX_TONE_AND_MANNER.md), [Switch](GetOut_Switch_v1_spec.md), [Slider](GetOut_Slider_v1_spec.md), [Checkbox](GetOut_Checkbox_v1_spec.md)

## Phase 0 Summary — P0.a–f

문서·코드·Figma 구조와 라이브러리를 조사했다. 이번 단계에서 Figma 디자인 노드·변수·스타일은 생성하거나 수정하지 않았다.

| 조사 대상 | 확인 결과 | 제안 |
| --- | --- | --- |
| 문서 8.14 | 2열, 최소 높이 72, 상하 패딩 12, 열 간격 32, 자동 높이, 행 사이 1px 중립 구분선 | 유지 |
| UI 코드 | LobbyUiTokens.cs의 공통 색상·타이포그래피 존재. UI C# 검색에서 SettingRow 구현 확인되지 않음 | 디자인만 제작. 런타임 구현 완료로 표시하지 않음 |
| Figma 02_Components | 컴포넌트 세트 46개. Setting Row 세트 없음 | 설정 계열 옆 독립 영역에 제작 |
| Switch 906:7280 | 14종, 440×48 기본 행, 라벨·상태 문구·트랙·행 포커스 내장 | 기존 기본형을 유지하며 ControlOnly 조합 형태 추가 제안 |
| Slider 924:7517 | 21종, 640×64 기본 행, 라벨 192 + 간격 16 + 조작부·값 432 | 조작부·값 치수 유지, ControlOnly 추가 제안 |
| Checkbox 935:7567 | 14종, 440×48 기본 행, 28px 체크박스·라벨·행 포커스 내장 | 기존 체크 아이콘 유지, ControlOnly 추가 제안 |
| Select 555:4081 | 12종, Standard 320×56, 설정 항목 라벨 없이 현재 값만 표시 | 기존 인스턴스 재사용, API 변경 불필요 |
| 라이브러리 | 구독 8개, 추가 가능 목록 없음. Simple Design System에서 setting row/form label description control 검색 결과 없음 | GetOut 로컬 컴포넌트·토큰 우선. 외부 라이브러리 가져오기 없음 |

## 제작 범위 제안 — P0.d

- Setting Row / Base v1: Layout=Horizontal/Vertical × State=Default/Disabled, 총 4개 Variant 제안.
- Label·Description TEXT, Show Description BOOLEAN, Control INSTANCE_SWAP 속성 제안.
- Row는 레이아웃과 설명을 담당한다. 값·입력 상태는 중첩 Control이 담당한다. Row 전체에 포커스 테두리를 추가하지 않아 입력 컴포넌트 포커스와 중복되지 않게 한다.
- 예시 기본 폭 800: 왼쪽 336 + 열 간격 32 + 오른쪽 432. 오른쪽 열 시작 축을 통일하고 작은 Control은 왼쪽 정렬한다. 800은 화면 확정 폭이 아니라 이번 조합 검증용 제안이다.
- 최소 높이 72, 상하 패딩 12. Control이 56px이면 실제 Row는 최소 80px가 되는 등 내용에 맞춰 확장한다.
- 라벨은 기존 Label/L 22/28, 설명은 Caption/S 16/22, 라벨–설명 간격 4 제안. 새 글꼴·효과 스타일 없음.
- 구분선은 Row 내부 장식으로 반복하지 않고 조합 예시에서 인접 Row 사이에만 배치한다. 1px Navy 24% 제안, 첫 위·마지막 아래 생략. Row 패딩 안의 입력 포커스와 겹치지 않도록 검증한다.
- 한국어·영어, 긴 라벨·설명, 설명 생략, Disabled, Control Focus, Dropdown 펼침, 혼합 입력 정렬을 검증한다.
- Section, 전체 설정 화면, 저장·복구·오류 동작, Unity 구현과 Code Connect는 제외한다.

## 승인 필요한 변경 — P0.e

### A. 기존 입력 컴포넌트의 조합 형태 확장

기존 3종은 단순 Control이 아닌 라벨 포함 행이다. 그대로 오른쪽에 중첩하면 라벨과 넓은 포커스 영역이 중복된다.

- 승인된 ControlOnly 조합 형태는 별도 `Switch / ControlOnly v1`, `Slider / ControlOnly v1`, `Checkbox / ControlOnly v1` 세트에 둔다. 제작 시 확인한 기존 Switch 세트는 안내판 안에 중첩되어 있고, Slider에 Layout 축을 추가하면 42종으로 커진다. 원본 API·배치·인스턴스를 그대로 보존하고 조합용 14/21/14종만 독립 세트로 분리한다. 이는 승인된 조합 형태의 내부 구성 보완이며 입력 디자인 변경은 아니다.
- ControlOnly에서는 설정 이름 라벨을 제거하고 입력·현재 값 및 필요한 클릭 여백만 유지한다. 원래 입력 상태·색상·아이콘을 재사용하며 분리된 복제 그림으로 대체하지 않는다.
- 추가 Variant 예상: Switch 14 + Slider 21 + Checkbox 14 = 49. 기존 49종은 회귀 검증한다.
- ControlOnly 포커스는 해당 입력 영역만 감싼다. Slider의 값 72px와 입력 영역 348px는 유지한다.
- 외부 Label과 Control의 연결, 키보드 진입점, Disabled 상태 동기화는 명세에 적고 실제 동작은 후속 Unity 검증으로 남긴다.
- 기존 API 확장을 포함하므로 사용자가 승인하기 전 원본을 변경하지 않는다.

### B. 좁은 설정 폭에서 세로형 예외

현재 톤앤매너의 인게임 설정 Content 폭은 544px다. Slider의 조작부·값 432px + 열 간격 32px를 빼면 라벨은 80px밖에 남지 않는다. 기존 192px 라벨 기준을 함께 유지할 수 없다.

- 좁은 폭으로 2열 최소 폭을 충족하지 못하는 항목에도 Vertical을 허용하는 예외를 제안한다.
- 544px Slider 예시는 Label 위, Control 아래로 배치한다. Control 자체는 축소하지 않는다.
- 현재 8.14는 긴 설명·복수 조작 요소에만 세로형을 허용하므로 이 조건 확대는 별도 승인 대상이다. 승인 전 기준 문서를 개정하지 않는다.
- 모든 Row의 자동 전환 임계값이나 전체 설정 화면 레이아웃은 이번 단계에서 임의 확정하지 않는다.

## 토큰 계획

GetOut Setting Row v1, Default 1모드에 다음 14개 변수를 제안한다. 기존 변수는 변경하지 않는다.

| 이름 | 값 또는 기존 변수 |
| --- | --- |
| Color/Label | Ink Navy, VariableID:218:25 |
| Color/Description | Ink Navy, VariableID:218:25 |
| Color/Disabled Text | Disabled Label, VariableID:229:67 |
| Color/Divider | Ink Navy 24, VariableID:464:23 |
| Size/Preview Width | Dimension/800, VariableID:434:2555 |
| Size/Min Height | 72 |
| Size/Control Column | 432 |
| Padding/Vertical | Spacing/12, VariableID:434:2550 |
| Gap/Columns | Spacing/32, VariableID:451:26 |
| Gap/Description | Dimension/4, VariableID:353:1314 |
| Gap/Vertical Control | Spacing/12, VariableID:434:2550 |
| Stroke/Divider | 1 |
| Padding/Horizontal | Spacing/0, VariableID:647:6915 |
| Gap/Focus Clearance | Dimension/4, VariableID:353:1314 |

기존 입력의 ControlOnly에 별도 치수가 필요하면 제작 전 기존 토큰을 대조하고 계획에 추가한다.

## 승인과 다음 단계

- P0.a–c: 조사 완료.
- P0.d–f: A/B를 포함한 제작 범위를 사용자가 승인했다.
- P1–4: 토큰·ControlOnly·Setting Row·조합 예시 제작, 한영 QA, 기존 49종 회귀 확인, PNG·명세·상태 기록 정리 완료.
- 2026-09-08 사용자가 최종 디자인과 커밋·병합을 승인했다. 작업 브랜치 → UX/UI/dev 통합을 진행하며 모듈 승격은 별도로 기록한다. Unity 변경은 범위 밖이다.

## 제작 과정 보완 사항

- 기존 기본형 49종의 API·치수·색상·폰트는 보존했다. 조합형 49종은 별도 세트로 배치했다.
- 일반 Control과 Disabled Control의 INSTANCE_SWAP 속성을 분리해 기본 입력이 비활성 입력으로 함께 변경되는 문제를 방지했다. State에 맞는 입력 속성을 사용한다.
- 교체 시 이전 Control 치수가 남는 현상을 방지하기 위해 Slider 432px·Checkbox 52px 조합형 폭 변수를 각 입력 컬렉션에 추가했다. 기본 치수 52를 포함해 이번 추가 변수는 총 20개다(기본 치수 4, Row 14, 입력 조합형 2).
- 기존 Select를 분리하거나 변경하지 않고 320×56 크기를 보장하는 내부 어댑터 6종을 추가했다. Dropdown의 Value는 중첩 원본 Select에서 편집한다.
- 새 글꼴·효과 스타일 없음. 스크립트 오류·시각 QA에서 발견한 포커스 폭 및 설명 잘림은 수정 후 재검증했다.
- 최종 사용법은 [명세](GetOut_SettingRow_v1_spec.md), 검증 결과는 [QA](GetOut_SettingRow_v1_QA.md)를 따른다. 위 제안과 구현 차이는 이 절 및 최종 명세가 우선한다.
