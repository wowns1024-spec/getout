# GetOut Setting Section / Base v1

- Task: S15P21E101-258 / Story: S15P21E101-250
- 날짜: 2026-09-08
- 상태: 제작·Figma 정적 QA 완료, 2026-09-09 사용자 최종 디자인 확정
- 원본: https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=965-7891
- 근거: [톤앤매너 8.14](../UI_UX_TONE_AND_MANNER.md), [Setting Row 명세](GetOut_SettingRow_v1_spec.md)

## 목적과 구성

관련 설정을 제목과 여백으로 그룹화한다. 모든 Section은 펼쳐져 있으며 제목은 버튼이나 접기 Control이 아니다. 배경·외곽선·그림자·굵은 밑줄은 추가하지 않는다. 검토 보드의 Ivory 배경은 화면 대비 확인용이며 Section 자체의 배경이 아니다.

| 항목 | 규격 |
| --- | --- |
| 생산용 기본형 | Setting Section / Base v1, 단일 Component, 별도 Variant 축 없음 |
| 제목 | Title#965:0, TEXT. 기본 문구는 일반 설정 |
| 내용 | Content#965:1, INSTANCE_SWAP. 기본값은 기존 Horizontal/Default Row 949:7683 |
| 제목 스타일 | 기존 GetOut/Heading/S, Noto Sans KR Bold 700, 22/28, Ink Navy |
| 장식 Marker | 기존 Playful Yellow, 4×24, 제목 첫 줄 위쪽 정렬 |
| Marker–제목 | 12 |
| 위 여백 | 32, 첫 Section에도 동일 적용 |
| 제목–내용 | 12 |
| 좌우·아래 여백 | 0 |
| 높이 | 내용에 맞춰 증가. 긴 제목은 생략하지 않고 자동 줄바꿈 |
| 연속 Section의 부모 간격 | 0. 각 Section의 위 32를 중복해서 더하지 않음 |
| 행 구분선 | Row 사이에만 1px Navy 24%. 첫 행 위·마지막 행 아래에는 없음 |
| 검토 폭 | Wide 800 / Narrow 544. 실제 화면 분기점 확정 또는 자동 반응형 구현이 아님 |

## 재사용과 내부 예시

- 생산용 Section 1개: 965:7891.
- 내부 조합 예시 Wide 965:7909: 기존 Horizontal Row 인스턴스 3개 + 행 사이 구분선 2개, 800×240.
- 내부 조합 예시 Narrow 965:7951: 기존 Vertical Row 인스턴스 3개 + 구분선 2개, 544×428.
- 두 내부 Component는 Content 교체를 보여주는 예시다. 새로운 게임 설정 목록이나 상태 규칙을 확정하지 않는다.
- Switch, Slider, Checkbox, Select의 상태와 아이콘은 기존 Row 및 입력 인스턴스를 재사용한다. 원본을 분리하거나 재제작하지 않는다.
- 일반/비활성 입력은 Row의 Control/Disabled Control 계약을 그대로 따른다.

## Figma 사용법

1. 기본형 인스턴스를 배치하고 Title을 수정한다.
2. 한 행이면 Content에 해당 Row를 지정한다. 여러 행이면 Row 인스턴스로 만든 묶음 Component를 지정한다.
3. Content의 높이는 Hug로 유지한다. 교체 뒤 이전 한 행의 높이 78이 남지 않는지 확인한다.
4. 좁은 조합에서는 Section 인스턴스의 Preview Width 연결을 해제하고 폭을 544로 설정한다. Content에는 Narrow 묶음 또는 Vertical Row를 지정하고, 부모에 Fill·높이 Hug를 유지한다. 폭만 줄인다고 내부 Row의 Layout이 자동 전환되지는 않는다.
5. 부모 묶음의 세로 간격은 0으로 설정한다. Section이 위 여백 32를 담당한다.
6. 드롭다운은 오버레이이므로 목록 전체를 Row 높이에 더하지 않는다. 화면 조립 시 잘림, 화면 경계, 다른 Section 위로 펼쳐지는 순서와 위/아래 방향을 검증한다.
7. 제목의 언어별 길이는 자동 높이로 수용하며, 장식 Marker를 긴 문단 전체의 중앙으로 옮기지 않는다.

## 토큰과 구현 전달

- 신규 의미 토큰 10개, 컬렉션 GetOut Setting Section v1, Default 1모드.
- 기존 원시 토큰에 모두 별칭 연결. 새 원시 값·글꼴·효과 스타일 없음.
- 실제 ID와 용도 및 code syntax는 [토큰 기록](GetOut_SettingSection_v1_tokens.json)에 있다.
- WEB code syntax는 일관된 디자인 전달용 이름이며 실제 CSS/Unity 상수 구현을 뜻하지 않는다.
- Unity에 대응 Section 구현이 없어 Code Connect를 만들지 않았다.
- Section 제목과 Marker는 추가 Tab 정지점이 아니다. Marker만으로 그룹 의미를 전달하지 않으며 제목 텍스트를 함께 사용한다.
- 실제 접근성 그룹/제목 전달, 입력 이름·설명 연결, 키보드·게임패드 동작은 구현에서 검증한다.

## 검증 범위와 제외

이번 검증은 Figma의 구조·한영 렌더·간격·토큰 연결·원본 보존이다. Unity 동작, 실제 입력, 저장·복구, 설정 값 적용, 스크린 리더는 미검증이다. Category 탐색, 전체 설정 화면, 접기, 스크롤바, 키 바인딩, Scene/Prefab/코드 변경은 포함하지 않는다.

## 산출물

- [설명 보드](GetOut_SettingSection_v1_overview.png)
- [한국어 넓은 조합](GetOut_SettingSection_v1_ko.png)
- [영어 좁은 조합](GetOut_SettingSection_v1_en.png)
- [긴 제목·Disabled·펼침 QA](GetOut_SettingSection_v1_qa.png)
- [QA 결과](GetOut_SettingSection_v1_QA.md)
- [최종 구조 검사](GetOut_SettingSection_v1_final_check.json)
- [생성·변경 노드 기록](GetOut_SettingSection_v1_nodes.json)
