# GetOut Setting Section v1 제작 제안

- Task: S15P21E101-258 / Story: S15P21E101-250
- 날짜: 2026-09-08
- 상태: 2026-09-08 사용자 제작 승인 → 제작·정적 QA 완료 → 2026-09-09 사용자 최종 디자인 확정
- 작업공간: C:/w258
- 브랜치: design/S15P21E101-258-setting-section
- 기준 커밋: d242fea0e1d4dee0e894c76d3a10d4f3673d8ae3
- 기준: [톤앤매너 8.14](../UI_UX_TONE_AND_MANNER.md), [Row 명세](GetOut_SettingRow_v1_spec.md)

## P0.a–c 조사

| 대상 | 사실 | 적용 |
| --- | --- | --- |
| 코드 | LobbyUiTokens.cs: Navy #1B2230, Yellow #F1D66A. UI C# 검색에서 SettingSection/SettingRow/SectionHeader 구현 없음 | 색상 재사용, 런타임 구현 완료로 표시하지 않음 |
| Figma | 02_Components(219:23)에 Component Set 51개. Setting Section 이름의 컴포넌트 없음 | 기존 설정 계열 옆 새 영역에 제작 |
| Row | Setting Row / Base v1(949:7756), 4종·Label/Description·일반/비활성 Control 교체 속성 존재 | 원본 수정 없이 인스턴스 재사용 |
| 제목 | GetOut/Heading/S, Noto Sans KR Bold 700, 22/28 존재 | 문서 22px/700과 일치. Row Label/L 500을 제목에 사용하지 않음 |
| 라이브러리 | 구독 8개, 추가 가능 목록/다음 페이지 없음. Simple Design System의 settings section heading form group 검색 결과 없음 | 로컬 GetOut 패턴 우선, 외부 컴포넌트 가져오기 없음 |

## P0.d 제작 범위 제안

- `Setting Section / Base v1` 단일 컴포넌트. 별도 상태 축은 만들지 않는다. 제목은 비상호작용 정보이며 Focus/Hover/Disabled는 내부 입력의 상태다.
- 속성: Title(TEXT), Content(INSTANCE_SWAP). Content 기본값은 기존 Row 인스턴스, 복수 Row는 행 목록 컴포넌트로 묶어 교체한다. Row 개수를 고정된 게임 기능 수로 해석하지 않는다.
- 검토 예시용 내부 Content 2종(Wide/Narrow)은 기존 Row 인스턴스와 행 사이 Divider로 구성한다. 이를 독립 게임 설정 기능이나 새로운 Row 디자인으로 취급하지 않는다.
- 제목 왼쪽 Yellow Marker 4×24, 간격 12. 제목 Ink Navy, 기존 Heading/S 22/28 Bold 700. 긴 제목은 줄바꿈/자동 높이, Marker는 제목 상단 기준으로 유지하는 안을 제안한다.
- Section 위 Padding 32(첫 Section 포함), 제목–Content Gap 12, 좌우·아래 Padding 0. 연속 Section의 부모 간격은 0으로 두어 32가 중복되지 않게 한다.
- 기본 폭 800, 좁은 폭 544 예시. 폭 자체는 화면 확정값이나 자동 전환 임계값이 아니다. 좁은 입력은 승인된 Row Vertical을 사용한다.
- 배경 카드·외곽선·그림자·굵은 밑줄·접기 버튼 없음. Row Divider는 각 목록 안 인접 행 사이에만 표시한다.
- 기존 페이지를 유지하고 현재 오른쪽 끝 155144보다 오른쪽에 독립 영역을 배치한다. 기존 노드를 이동하지 않는다.

## 토큰 계획 — 10개, 모두 기존 값 별칭

컬렉션 `GetOut Setting Section v1`, Default 1모드. 원시 변수와 기존 변수 scope는 변경하지 않는다. 새 변수에 용도별 scope·디자인 전달용 code syntax를 명시한다.

| 새 의미 토큰 | 기존 원시 변수 | 값 |
| --- | --- | --- |
| Color/Title | VariableID:218:25 | Ink Navy |
| Color/Marker | VariableID:218:27 | Playful Yellow |
| Size/Marker Width | VariableID:353:1314 | 4 |
| Size/Marker Height | VariableID:661:4875 | 24 |
| Gap/Marker Title | VariableID:434:2550 | 12 |
| Gap/Content | VariableID:434:2550 | 12 |
| Padding/Top | VariableID:451:26 | 32 |
| Padding/Horizontal | VariableID:647:6915 | 0 |
| Padding/Bottom | VariableID:647:6915 | 0 |
| Size/Preview Width | VariableID:434:2555 | 800 |

새 Text Style 0, Effect Style 0, 원시 변수 0. 예시 배경/Divider는 기존 Ivory와 Navy 24%를 그대로 사용한다.

## P0.e–f 차이와 검증 계획

- 코드와 Figma 기본 색상은 일치한다. Heading/S는 Figma에만 있고 LobbyUiTokens에는 없다. 문서에서 요구하는 22/700과 Figma가 일치하므로 이번 디자인에 재사용하고 런타임 매핑은 후속으로 남긴다. 기존 Label/L과 이름/용도가 다르므로 그 토큰을 변경하지 않는다.
- Row의 기존 state.json은 통합 전 기록이다. 실제 통합 상태는 !217 작업 병합·!218 모듈 승격 및 Jira S257 완료를 우선한다. 이 Task에서 과거 기록을 소급 수정하지 않는다.
- 한국어/영어, 짧은/긴 제목, 첫 Section/연속 Section, Wide/Narrow, 혼합 입력·Disabled/Focus, Dropdown 펼침 조합을 정적 QA한다.
- 제목과 Marker 잘림, Section 간격 중복, Content 교체 시 이전 폭/높이 잔존, 설명 확장, 포커스 및 Dropdown 클리핑을 검사한다.
- Row 원본 4종은 기준 지문·속성 정의와 대조한다. 내부 입력 기본형도 변경하지 않는다.
- 실제 키보드·마우스·스크린 리더·저장/복구·게임 적용·Unity QA는 제외한다. Section 제목은 후속 구현에서 제목 의미로 연결하고 별도 Tab 정지점을 추가하지 않는다.

## 승인 후 순서

- P0.d: 사용자 제작 범위 승인 후 P1 시작.
- P1: 위 10개 별칭 토큰 구성과 검증.
- P2: 기존 02_Components에 제작 안내/검토 영역 구성.
- P3: 단일 Section, 재사용 Content 예시, 한영 조합 제작 및 확인.
- P4: 정적 QA·PNG·명세·객체 ID 기록 후 사용자 최종 디자인 승인 요청.
- 전체 설정 화면·Accordion·Category Navigation·Scrollbar·Key Binding·Unity/Scene/Prefab/패키지·Code Connect는 제외. 커밋/MR은 별도 승인 후 진행.
