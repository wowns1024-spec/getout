# GetOut Key Conflict Modal v1

- Task: S15P21E101-269 / Story: S15P21E101-268
- 날짜: 2026-09-09
- 상태: 제작·정적 QA 완료, **2026-09-09 사용자 디자인 승인으로 v1 확정**
- [Figma 컴포넌트](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=995-9061)
- [한국어 검토 보드](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=995-8659)
- 근거: [톤앤매너 §8.17](../UI_UX_TONE_AND_MANNER.md), [제작 계획](GetOut_KeyConflictModal_v1_plan.md)

## 용도

Row에서 새 입력을 받은 뒤, 유효한 후보 키가 다른 동작에 이미 지정되어 있을 때만 표시한다. 입력 대기 시작용 Modal이 아니다. 예시의 상호작용·장비 사용·E·F 등은 레이아웃 검토용이며 게임 기본 Binding 확정이 아니다.

기존 Confirmation Dialog는 비교 영역을 삽입할 슬롯이 없어 원본 Component를 복제한 파생 컴포넌트를 만들었다. 원본은 유지했고, 버튼·키캡·닫기 아이콘은 공용 인스턴스로 재사용했다. 교환 버튼은 Danger가 아닌 Primary이다.

## 시각 명세

| 항목 | 값 |
| --- | --- |
| 컴포넌트 | GetOut / Key Conflict Modal v1, 995:9061 |
| 변형 | Layout Horizontal/Vertical × Focus Cancel/None/Confirm = 6종 |
| 기본 너비 | 640px, 기존 Dialog Width 변수 |
| 기본 높이 | 가로형 484px / 세로형 644px, 내용에 따라 자동 확장 |
| 좁은 폭 QA | Modal 512px, 영문 긴 예시 높이 672px |
| 표면·테두리 | Warm Ivory #F4EFE3 / Ink Navy #1B2230, 2px |
| 모서리 | 기존 Panel Radius 12px |
| 외곽 Padding·영역 간격 | 32px |
| Header 내부 간격 | 16px |
| 두 비교 행 간격 | 24px |
| 제목 | GetOut/Heading/M, Noto Sans KR Bold 32/40 |
| 설명 | GetOut/Body/M, Noto Sans KR Regular 18/28 |
| 동작명 | GetOut/Heading/S, Noto Sans KR Bold 22/28 |
| 현재·교환 후 | GetOut/Caption/S, Regular 16/22 |
| 키 표시 | 기존 Key Binding Default, 키캡 40px·외부 영역 최소 48px |
| 실행 버튼 | Primary / 취소 Secondary, 높이 56px |
| Close | Button / Icon Neutral + 기존 Icon/Close, 48×48px |

비교 행의 키캡은 읽기 전용이다. 기존 컨트롤의 외형을 재사용하지만 Modal 내부에서 다시 입력을 받거나 탭으로 선택하지 않는다. 비교 행은 가로·세로 전용 하위 Component를 사용하며 새 전역 변수·스타일은 없다.

## Figma 편집

| 속성·위치 | 설정 |
| --- | --- |
| Layout, Focus | 세트의 변형 속성 |
| Title#995:1 | 확인창 제목 |
| Description#995:8 | 새 키와 기존 사용 동작이 포함된 설명 |
| Requested Action | 변경하려던 동작의 비교 행 |
| Existing Action | 후보 키를 이미 사용하는 동작의 비교 행 |
| Action#995:0 | 비교 행의 동작명 |
| Before Caption#996:0 / After Caption#996:1 | 현재·교환 후 번역 |
| Before Key / After Key → Key Label#990:0 | 기존 Key Binding의 표시 키 |
| Cancel / Confirm → Label#235:1 | 취소·키 교환 번역 |

키 이름만 바꾸면 설명이 자동으로 바뀌는 데이터 연동은 없다. 시안 편집 시 설명·두 동작·네 키 표시를 함께 갱신한다. 런타임에는 같은 충돌 데이터 한 벌에서 모든 문구를 생성해야 한다.

가로형은 짧은 동작 이름의 비교 행과 수평 버튼을 사용한다. 좁은 폭·긴 이름에는 세로형을 선택한다. 글자를 줄이거나 키캡을 Scale하지 않는다. 실제 표시 이름이 허용 폭을 넘으면 §8.17의 사전 정의된 짧은 Localization 이름·전체 이름 Tooltip 정책을 따른다.

## 구현 인계

| 사건 | 처리 |
| --- | --- |
| 유효 후보가 다른 동작과 충돌 | 기존 두 값을 보존한 채 Modal 표시 |
| 처음 열림 | 취소에 Focus |
| Tab / Shift+Tab | Modal 안의 조작 가능한 버튼 사이에서만 이동; 비교 키캡 제외 |
| Enter | 현재 Focus된 버튼만 실행, 교환 자동 실행 금지 |
| 키 교환 | 두 Binding을 원자적으로 맞바꾸고 함께 저장 |
| 취소·Esc·Close | 두 값 유지, 원래 Rebinding Row의 기존 Keycap·Focus 복원 |
| 저장 실패 | 두 값 모두 복구 → Modal 닫기 → 원래 Row Inline Error와 재시도 |
| 예약 키 후보 | 이 Modal이 아니라 기존 Row 오류 및 입력 대기 유지 정책 적용 |

실제 입력 캡처·저장·롤백·Focus Trap·접근성 이벤트·Localization·Tooltip·화면 전환은 Unity 후속 구현이다. 이번 시안은 실행 가능한 교환 프로토타입이나 런타임 검증 결과가 아니다. 대응 구현이 없어 Code Connect도 만들지 않았다.

## 산출물

- [개요](GetOut_KeyConflictModal_v1_overview.png), [한국어](GetOut_KeyConflictModal_v1_ko.png), [영문](GetOut_KeyConflictModal_v1_en.png)
- [긴 이름·좁은 폭 QA](GetOut_KeyConflictModal_v1_qa.png), [6종 상태](GetOut_KeyConflictModal_v1_variants.png)
- [정적 QA](GetOut_KeyConflictModal_v1_QA.md), [검증 데이터](GetOut_KeyConflictModal_v1_validation.json), [상태 기록](GetOut_KeyConflictModal_v1_state.json)

## 변경 기록

- 2026-09-09: 사용자 제작 승인 후 기존 02_Components에 보드 4개, 비교 행 2개, Modal 변형 6개 제작.
- 제작 중 비교 행의 자동 높이와 세로 배치를 보정했다. 한영·긴 이름 정적 QA 및 전체 6종 시각 검토 완료.
- 기존 Confirmation Dialog·Primary·Secondary·Key Binding 원본 4개를 동일 방식의 제작 전후 지문으로 비교하여 보존 확인.
- 2026-09-09: 사용자 디자인 승인으로 v1 확정. 시각 요소와 PNG는 변경하지 않았다.
- 2026-09-09: 사용자 요청으로 커밋·Task MR 병합·UX/UI/main 승격까지 별도 리뷰어 없이 진행한다. 이 문서는 커밋 전 기록이며 실제 병합 결과는 S269 Jira와 MR에서 추적한다. 전체 main 통합은 이번 요청 범위 밖이다.
