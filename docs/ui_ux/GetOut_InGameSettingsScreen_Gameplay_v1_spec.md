# 인게임 설정 / 게임플레이 v1 — 한영 시안 검토

- Task: S15P21E101-291 / Story: S15P21E101-290
- 날짜: 2026-09-10
- 상태: 기본·스크롤 하단 한영 4개 시안 제작 및 정적 검증 완료, 사용자 승인 완료 (2026-09-10).
- 승인 범위: 게임플레이 정적 시안 4개. 전체 S291 디자인 완료, 실제 기능 구현 또는 공통 컴포넌트 원본 변경 승인은 포함하지 않는다.
- 기준: 톤앤매너 8.30, 승인된 인게임 패널·조작 시안, 일반 설정 S282 게임플레이 카테고리.

## 검토 화면

| 화면 | Figma | PNG |
| --- | --- | --- |
| 한국어 위 | [1078:5528](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1078-5528) | [보기](GetOut_InGameSettingsScreen_Gameplay_v1_ko.png) |
| 영어 위 | [1078:5724](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1078-5724) | [보기](GetOut_InGameSettingsScreen_Gameplay_v1_en.png) |
| 한국어 아래·포커스 | [1080:2320](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1080-2320) | [보기](GetOut_InGameSettingsScreen_Gameplay_v1_bottom_ko.png) |
| 영어 아래·포커스 | [1080:2495](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1080-2495) | [보기](GetOut_InGameSettingsScreen_Gameplay_v1_bottom_en.png) |

## 화면 구성

- 1920×1080 프레임과 오른쪽 880×1000 패널, 좌우 패딩 32px, 내비게이션 240px, 콘텐츠 544px를 유지한다.
- 인터페이스: 언어 선택 → 조준점 표시 → 자막. 카메라: 시야각(FOV) → 카메라 흔들림 강도.
- 기존 Section, S291 private Row Adapter, Select, Switch, Slider, Navigation, Secondary Button, Scrollbar 인스턴스를 조립했다. 새로운 공통 컴포넌트·토큰을 만들거나 원본을 수정하지 않았다.
- 단순 켜기·끄기는 기존 Switch를 사용한다. Checkbox로 바꾸지 않았다.
- Row 폭 496px, Select 320×56, Switch KO 105×48 / EN 113×48, Slider 432×64를 유지한다.
- 전체 목록은 934px이며 위아래 여백 16px를 포함하면 950px다. Viewport 512×676px, 맨 아래 이동량 274px.
- Scrollbar는 기존 20px Gutter와 8px 시각 폭을 유지한다. Thumb 높이 481px, 위쪽 y=0 / 아래쪽 y=195다.
- 제목·경기 진행 경고·내비게이션·기본값 복원은 고정하고 오른쪽 목록만 스크롤한다.
- 최초 제작에서는 조작 시안의 한 줄 Warning 정렬을 재사용했다. 후속 [QA](GetOut_InGameSettingsScreen_QA_v1_spec.md)에서 기존 오디오·그래픽에도 정렬을 적용했으며 공통 Warning 원본은 변경하지 않았다.

## 표시값과 기능 구현의 구분

- 한국어/English, 켬/On, FOV 90°, 흔들림 50%는 S282 시안의 예시다. 실제 현재값·기본값·범위·지원 목록·알파 기능 제공을 새로 확정하지 않는다.
- FOV Slider의 Mid 위치는 실제 범위와 수치 매핑의 구현을 뜻하지 않는다.
- 현재 다섯 항목은 승인된 일반 설정의 화면 구성을 재사용한 것이다. 자막 등 각 기능의 실제 구현 여부를 디자인 제작으로 완료 처리하지 않는다.
- Back/Esc는 440px 게임 메뉴로 돌아가 설정 버튼의 Focus를 복원해야 한다. 실제 입력·Focus 복원·언어 전환·자동 저장·드롭다운 열기·마우스 휠/드래그는 구현 또는 실행 검증하지 않았다.
- 하단 화면은 스크롤 위치와 마지막 Slider Focus를 보여주는 정적 시안이다.
- 배경은 패널 배치 검토용 중립 배경이다. 실제 경기 장면과 HUD 위의 대비는 후속 검토 대상이다.

## 정적 검증

[측정 기록](GetOut_InGameSettingsScreen_Gameplay_v1_validation.json)

- 4개 PNG 모두 1920×1080이며 각각 직접 시각 확인했다.
- 모든 Text의 글꼴은 Noto Sans KR, Gameplay만 선택 상태다.
- 목록 Text의 가로 경계 초과 0건. 한영 설명·언어 선택창 테두리·화살표·스위치 문구를 확인했다.
- 맨 아래 시안의 흔들림 Slider는 Focus 상태이며 렌더링 외곽까지 Viewport 안에 들어온다.
- 맨 위에서 FOV 일부가 하단 경계에 가려지고, 맨 아래에서는 조준점 항목 윗부분이 가려지는 것은 의도된 스크롤 클리핑이다. 개별 Row의 텍스트 잘림으로 판정하지 않는다.

## 다음 단계

1. [완료·사용자 승인] 게임플레이 기본·스크롤 하단 한영 시안 사용자 검토 (2026-09-10).
2. 키 재지정·키 충돌, 화면 설정 15초 확인창, 카테고리 초기화 확인과 게임 메뉴 복귀 시안.
3. 기존 오디오·그래픽 Warning 정렬 및 44개 화면 정적 QA는 완료했다. 보정본 승인·실제 경기 배경 대비 검토와 전체 디자인 승인은 남아 있다.
4. 전체 디자인 승인 후 핸드오프. Unity 구현 및 실제 입력·저장은 별도 검증한다.
