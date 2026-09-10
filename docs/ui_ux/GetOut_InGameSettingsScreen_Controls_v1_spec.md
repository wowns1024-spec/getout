# 인게임 설정 / 조작 v1 — 한영 시안 검토

- Task: S15P21E101-291 / Story: S15P21E101-290
- 날짜: 2026-09-10
- 상태: 기본·스크롤 하단 한영 4개 시안 제작 및 정적 검증 완료, 2026-09-10 사용자 승인. 전체 Task 완료나 Unity 구현 승인을 뜻하지 않는다.
- 기준: 톤앤매너 8.30, 승인된 인게임 880px 패널, 일반 설정 S282 조작 카테고리.

## 검토 화면

| 화면 | Figma | PNG |
| --- | --- | --- |
| 한국어 위 | [1075:1478](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1075-1478) | [보기](GetOut_InGameSettingsScreen_Controls_v1_ko.png) |
| 영어 위 | [1076:1619](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1076-1619) | [보기](GetOut_InGameSettingsScreen_Controls_v1_en.png) |
| 한국어 아래·포커스 | [1076:1795](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1076-1795) | [보기](GetOut_InGameSettingsScreen_Controls_v1_bottom_ko.png) |
| 영어 아래·포커스 | [1076:1969](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1076-1969) | [보기](GetOut_InGameSettingsScreen_Controls_v1_bottom_en.png) |

## 구성과 재사용

- 1920×1080 프레임, 오른쪽 880×1000 패널과 240px 내비게이션을 유지한다. 제목·경고·카테고리·기본값 복원은 고정이다.
- 마우스 감도 다음에 앞으로·뒤로·왼쪽·오른쪽 이동, 달리기, 점프, 상호작용을 배치했다.
- 기존 Setting Section, S291의 496px private Row Adapter, Slider ControlOnly, Key Binding, Navigation, Secondary Button, Scrollbar 인스턴스를 재사용했다. 공통 원본·private 어댑터 원본·새 토큰은 변경 또는 생성하지 않았다.
- Row는 라벨 아래 입력을 두는 세로형이다. 키 행은 설명을 숨기되 기존 어댑터의 행 높이 158px를 유지한다. 항목 간 여유가 큰 배치이므로 이번 사용자 검토에서 정보 밀도를 확인한다.
- 감도 Slider 432×64, 일반 키 영역 48×48, Left Shift 99×48, Space 77×48을 유지했다. 키 라벨을 잘라내거나 입력 크기를 축소하지 않았다.
- 전체 목록 1408px + 위아래 여백 16px, Viewport 512×676px. 맨 아래 위치의 스크롤 이동량은 748px다.
- 스크롤바 Gutter 20px, Track 높이 676px, Thumb 높이 321px. 맨 위 Thumb y=0, 맨 아래 y=355다.
- 최초 제작에서는 조작 화면 4개에 한해 경고 본문의 52px 한 줄 높이와 자동 높이 계산을 사용해 중앙 정렬했다. 후속 [QA](GetOut_InGameSettingsScreen_QA_v1_spec.md)에서 기존 오디오·그래픽에도 적용했다. 공통 Banner 원본은 변경하지 않았으며 모든 임의의 긴 두 줄 경고를 검증했다는 뜻은 아니다.

## 표시값과 동작 경계

- 0.1, W/S/A/D, Left Shift, Space, E는 S282 조작 시안의 예시를 그대로 사용했다. 실제 저장값·기본값·재지정 가능 키 목록을 새로 확정하지 않았다.
- 현재 입력 계약 전체를 보여주는 완성된 Action 카탈로그가 아니다. 보조 입력·게임패드·고정 키·금지 키는 별도 대조가 필요하다.
- 감도 0.1과 Slider의 Mid 위치는 배율·정밀도·수치 매핑 구현을 뜻하지 않는다.
- 설정 최상위 Back/Esc는 게임 메뉴로 돌아가며 Gameplay로 바로 복귀하지 않는다. 재지정 대기·키 충돌 확인창에서는 먼저 해당 하위 상태만 취소한다. 후속 [키 재지정 흐름 시안](GetOut_InGameSettingsScreen_KeyFlow_v1_spec.md)은 한영 6개 제작·정적 검증 및 사용자 승인 완료다 (2026-09-10).
- 하단 화면은 정적인 스크롤 위치 예시다. 휠·드래그·Tab 자동 스크롤·키 재지정·저장·게임 입력 차단은 구현하거나 실행 검증하지 않았다.

## 검증

[측정 기록](GetOut_InGameSettingsScreen_Controls_v1_validation.json)

- 4개 모두 1920×1080, 해당 Category는 Controls만 선택 상태다.
- 텍스트 글꼴은 Noto Sans KR, 목록 Text의 Viewport 가로 경계 초과 0건.
- 전체 한영 문구 및 키 예시를 확인했다. 스크롤 바깥 항목의 세로 가림은 의도된 목록 클리핑이다.
- 맨 아래 E 키는 Focus 상태이며 렌더링 경계까지 Viewport 안에 들어온다.
- 경고가 한영 모두 한 줄로 들어가고 아이콘과 정렬되는 것을 시각 확인했다.
- 배경은 여전히 중립 배경이다. 실제 경기 배경 대비, 입력·스크롤·저장 런타임 검증은 남아 있다.

## 다음 단계

1. [완료·사용자 승인] 조작 카테고리 한영·목록 밀도·하단 포커스 검토.
2. 게임플레이 카테고리 기본 한영 시안.
3. [완료] 키 재지정·표시 설정 확인·메뉴 복귀 시안 승인 및 기존 화면 정적 QA. 세부 결과는 각 흐름 명세와 QA 기록을 참조한다.
4. 기존 카테고리 경고 정렬 보정은 완료했다. 보정본 승인과 실제 경기 배경 대비 검토는 남아 있다.
