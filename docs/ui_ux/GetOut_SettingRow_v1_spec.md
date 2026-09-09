# GetOut Setting Row / Base v1

- Task: S15P21E101-257 / Story: S15P21E101-250
- 상태: 시안 제작·정적 QA 완료, 2026-09-08 사용자 최종 디자인 확정
- Figma 원본: https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=949-7756

## 구성과 속성

| 항목 | 규격 |
| --- | --- |
| Layout | Horizontal / Vertical |
| State | Default / Disabled |
| 총 Variant | 4 |
| Label | TEXT: Label#949:20 |
| Description | TEXT: Description#949:25 |
| 설명 표시 | BOOLEAN: Show Description#949:30 |
| 일반 입력 | INSTANCE_SWAP: Control#949:35 |
| 비활성 입력 | INSTANCE_SWAP: Disabled Control#957:0 |
| 기본 예시 폭 | 800 = Label 열 336 + Gap 32 + Control 열 432 |
| 좁은 폭 예시 | 544, Vertical 사용. 자동 반응형 전환 구현 아님 |
| 높이 | 최소 72, 상하 Padding 12, 내용에 맞춰 증가 |
| 글꼴 | 기존 Label/L 22/28, Caption/S 16/22 |
| 설명 간격 | 4 |
| Vertical 입력 간격 | 12 |
| 구분선 | 인접 Row 사이 1px, 기존 Navy 24%; 첫 위·마지막 아래 생략 |

Row에 카드 배경이나 추가 포커스 테두리를 두지 않는다. 실제 입력 컴포넌트의 포커스만 표시한다. Dropdown의 두 겹 포커스는 원본의 Accent·Support 조합이며 Row 포커스 중복이 아니다.

## 재사용 입력

| 입력 | Figma 세트 | 상태 수 | 치수 |
| --- | --- | --- | --- |
| Switch / ControlOnly v1 | 948:7676 | 14 | 한국어 기본 105×48, 영어 상태 문구에 따라 폭 증가 |
| Slider / ControlOnly v1 | 948:7866 | 21 | 432×64, 입력 348 + Gap 12 + 값 72 |
| Checkbox / ControlOnly v1 | 948:7952 | 14 | 52×48, Control 28 + 좌우 12 |
| __Select / Setting Row Adapter v1 | 955:7901 | 6 | Standard 320×56, 원본 Select 중첩 |

Switch·Slider·Checkbox의 상태·색상·아이콘은 기존 Base를 기준으로 만들었다. 별도 세트이므로 원본 구조의 향후 변경을 자동 상속하는 것은 아니다. 공통 토큰과 체크 아이콘 인스턴스는 연결되어 있다. 향후 원본 입력 규격 변경 시 ControlOnly도 함께 대조한다.

Select 어댑터는 원본 Select / Dropdown v1(555:4081)의 Standard 인스턴스를 유지한다. Default, Hover, Focus, OpenBelow, OpenAbove, Disabled를 제공한다. Wide 400 조합은 이번 검증 범위가 아니다.

## Figma 사용법

1. Row 인스턴스를 배치하고 Layout과 State를 선택한다.
2. Label·Description을 편집하고 설명이 없으면 Show Description을 끈다.
3. Default에서는 Control, Disabled에서는 Disabled Control을 교체한다. 비활성 입력은 해당 Control의 Disabled Variant를 사용한다. 상태 전환 전 두 슬롯에 같은 설정 종류·값을 지정한다.
4. Slider의 Position은 Min/Mid/Max 정적 표본이다. 숫자는 중첩 Slider의 Value Label을 편집한다. 숫자와 손잡이 위치는 자동 연동되지 않는다.
5. Switch의 On Label/Off Label은 중첩 Switch에서 번역한다. Checkbox는 기존 체크 모양을 그대로 쓴다.
6. Dropdown은 내부 어댑터를 선택하고 그 안의 Select Value를 편집한다. 목록은 오버레이이므로 Row 높이에 목록 전체 높이를 더하지 않으며, 상위 Content의 잘림·겹침 순서는 화면 조립 시 검증한다.

## 구현 전달 및 제외 범위

- 런타임에서는 하나의 설정 데이터가 이름·설명·현재 값·활성 여부를 일관되게 공급해야 한다. Figma 두 슬롯을 실제 게임의 별도 설정 값으로 해석하지 않는다.
- Row 자체는 추가 Tab 정지점이 아니다. 입력의 접근성 이름·설명 연결, 클릭 영역, 키보드 조작, 비활성 입력 차단은 Unity 구현에서 검증한다.
- Switch·Checkbox의 외부 Label 클릭 동작도 입력 동작에 연결한다. Slider·Select의 외부 Label은 입력과 명확히 연결한다.
- Row 높이는 72px 고정이 아니다. 설명 없는 Checkbox 72, 설명 있는 Switch 78, Slider 88, Select 80, 긴 한국어 예시 150px를 검증했다.
- 저장·복구·오류·실제 값 적용, Section, 전체 설정 화면, Unity Scene/Prefab/코드, Code Connect는 이번 작업에 없다.
- 변수의 WEB code syntax는 디자인 전달용 이름이다. 실제 CSS 또는 Unity 상수가 구현됐다는 뜻이 아니다.

## 산출물

- [한국어 조합](GetOut_SettingRow_v1_ko.png)
- [영어·좁은 폭 조합](GetOut_SettingRow_v1_en.png)
- [긴 문구·펼침 QA](GetOut_SettingRow_v1_qa.png)
- [Row 상태](GetOut_SettingRow_v1_states.png)
- [QA 기록](GetOut_SettingRow_v1_QA.md)
