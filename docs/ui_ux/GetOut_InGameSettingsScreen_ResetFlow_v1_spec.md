# 인게임 설정 / 카테고리 기본값 복원 흐름 v1

- Task: S15P21E101-291 / Story: S15P21E101-290
- 날짜: 2026-09-10
- 상태: 한영 8개 정적 시안 제작·검증 및 사용자 승인 완료 (2026-09-10). 전체 Task 승인이 아니다.
- 기준: UI_UX_TONE_AND_MANNER.md §8.15·§8.30, GetOut_CategoryResetConfirm_v1_spec.md, 승인된 S291 오디오 패널·저장 피드백·화면 설정 확인 흐름.
- Figma: 08_InGame Settings · S291 / 1044:15075

## 시안

| 상태 / 언어 | Figma | PNG |
| --- | --- | --- |
| confirm / ko | [1088:18556](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1088-18556) | [보기](GetOut_InGameSettingsScreen_ResetFlow_v1_confirm_ko.png) |
| confirm / en | [1088:18704](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1088-18704) | [보기](GetOut_InGameSettingsScreen_ResetFlow_v1_confirm_en.png) |
| cancel_return / ko | [1088:18852](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1088-18852) | [보기](GetOut_InGameSettingsScreen_ResetFlow_v1_cancel_return_ko.png) |
| cancel_return / en | [1088:19000](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1088-19000) | [보기](GetOut_InGameSettingsScreen_ResetFlow_v1_cancel_return_en.png) |
| restored / ko | [1088:19148](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1088-19148) | [보기](GetOut_InGameSettingsScreen_ResetFlow_v1_restored_ko.png) |
| restored / en | [1088:19296](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1088-19296) | [보기](GetOut_InGameSettingsScreen_ResetFlow_v1_restored_en.png) |
| partial_failure / ko | [1088:19444](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1088-19444) | [보기](GetOut_InGameSettingsScreen_ResetFlow_v1_partial_failure_ko.png) |
| partial_failure / en | [1088:19608](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1088-19608) | [보기](GetOut_InGameSettingsScreen_ResetFlow_v1_partial_failure_en.png) |

## 재사용과 배치

- 기존 1920×1080 캔버스, (1008,40)의 880×1000 인게임 설정 패널을 유지했다.
- 기존 Category Reset Confirm v1 Horizontal / Focus=Cancel 인스턴스를 재사용했다. 확인창 640×264는 설정 본문 영역 중앙에 배치했다.
- 확인창 뒤 설정 본문만 Navy 60% Dim 처리하고 경기 진행 Warning은 가리지 않는다. 게임 영역은 기존 Navy 20% Dim·무블러 규칙을 유지한다.
- 확인창이 열려 있을 때 Back·카테고리·설정 항목 입력은 차단해야 한다. 밝게 남은 Back 버튼을 활성 입력으로 해석하지 않는다.
- 기존 Primary·Secondary Button, Warning Banner, Slider, Save Feedback Row 어댑터, Inline Message와 Scrollbar를 사용했다. 공통 원본·이전 승인 프레임은 변경하지 않았다.
- 복제 화면의 Warning 본문 세로 정렬을 맞췄다. Header 버튼 Focus 테두리가 잘리지 않도록 Settings Body와 Content의 불필요한 Clip만 해제했다. Panel 및 목록 Viewport의 Clip은 유지한다.
- 전체 성공 시 Header 56px 아래 8px 간격과 22px Inline Message를 두어 Header 그룹 86px, 목록 Viewport 646px로 배치했다.
- 일부 실패에서는 목록 높이 686px가 Viewport 676px를 넘으므로 Scrollbar를 표시한다. 상단 Thumb은 약 666.15px, 실제 Scroll 범위는 10px다.

## 동작 기준과 시안 해석

1. 현재 선택된 오디오 카테고리만 복원한다. 확인창에 카테고리 이름과 다른 카테고리가 유지된다는 설명을 명시한다.
2. 처음에는 취소 / Cancel에 포커스를 둔다. Enter는 현재 선택한 버튼만 실행하며 X 버튼은 새로 추가하지 않는다.
3. 취소·Esc·닫기 요청은 값을 바꾸지 않고 확인창만 닫는다. 복원 버튼으로 포커스를 돌린다. Back/Esc로 게임 메뉴까지 연속 이탈시키지 않는다.
4. 전체 성공: 모든 대상 항목의 적용·저장이 성공한 후에만 Header의 ‘기본값으로 복원됨’을 표시하고 복원 버튼을 Disabled로 전환한다. 성공 Toast를 새로 만들지 않는다.
5. Disabled가 된 호출 버튼에 포커스를 남기지 않고 첫 활성 음량 Slider로 옮기는 안을 이번 인게임 화면의 디자인 범위로 승인했다 (2026-09-10). 공통 컴포넌트 원본의 소급 변경이나 실제 입력 검증 완료를 뜻하지 않는다. 취소·일부 실패의 활성 호출 버튼은 그대로 포커스를 복원한다.
6. 성공 화면은 완료 메시지와 Disabled 이유 ‘이미 기본값입니다’를 함께 보여준다. 짧은 완료 피드백이 끝난 뒤에도 Disabled 이유를 제공해야 한다. Header 완료 표시 시간을 임의로 1.5초로 확정하지 않는다.
7. 일부 실패: 전체 음량 저장 실패를 해당 Row의 Inline Error·재시도로 표시하고, 음악·효과음 행에는 ‘기본값 저장됨 / Defaults saved’를 구분해 표시한다. Header 전체 성공 표시나 Disabled 전환은 하지 않는다. 성공 행 표시 수명은 기존 Row 저장 피드백 정책을 따른다.
8. 실제 적용·저장 결과에 따라 표시 값을 읽어야 한다. 실패 예시의 전체 음량 100%는 이전에 확인된 값이 유지되는 경우를 보여주는 것이며, 모든 저장 실패에서 자동 롤백하도록 새로 정한 규칙이 아니다.

## 그래픽 초기화 연결

- 해상도·화면 모드·출력 Display가 복원 대상에 포함되면 초기화 확인 후 [승인된 15초 화면 설정 확인 흐름](GetOut_InGameSettingsScreen_DisplayFlow_v1_spec.md)으로 이어진다.
- 15초 확인 중에는 Category 전체 완료·Disabled를 먼저 표시하지 않는다. 유지·복구·만료 후 실제 최종 적용·저장 결과를 읽어 갱신한다.
- 일부 일반 항목만 성공하고 위험 화면 설정이 되돌려졌다면 전체 성공으로 표시하지 않는다.
- 이번 시안은 오디오를 대표 사례로 제작했다. 그래픽 초기화 전용 중간 화면·실제 전환 구현을 완료했다고 간주하지 않는다.

## 예시값과 미구현 범위

- 전체 음량 100% → 50%, 음악·효과음 50%는 상태 차이를 설명하는 예시다. 실제 기본 음량이나 저장값을 확정하지 않는다.
- 취소 화면은 전체 음량 100%를 유지하며, 복원 성공은 세 항목 모두 예시 기본값 50%다.
- 정적 Figma/PNG 시안이다. 실제 초기화·저장·재시도·포커스 이동·Esc·입력 차단·스크롤·알림 수명은 구현하거나 실행 검증하지 않았다.
- 중립 배경으로 패널 배치를 검토했으며 실제 경기 배경 대비는 후속 검토 대상이다.

## 검증과 다음 단계

- 한영 8개 PNG를 확인했다. 글꼴은 Noto Sans KR, 보이는 텍스트의 가로 경계 초과 0건.
- 확인창 2개는 패널 안에 들어가며 경기 진행 Warning과 겹치지 않는다.
- 취소·일부 실패 화면 4개의 Header Focus 테두리 전체가 보이고 Panel 내부에 들어간다.
- 성공 화면 2개의 Slider Focus는 Viewport 내부이며 복원 버튼은 Disabled다.
- 일부 실패 화면에는 실패 1개·성공 2개의 Row 피드백이 있고 Header 전체 성공은 없다.
- 이번 한영 8개와 게임 메뉴 복귀 한영 4개 시안은 사용자 승인을 받았다. 기존 화면 경고·스크롤바·Header Focus 경계·Dim 보정과 44개 화면 정적 검사는 [QA 기록](GetOut_InGameSettingsScreen_QA_v1_spec.md)에 정리했다. 보정본 승인·실제 경기 배경 대비·전체 디자인 승인은 별도다.
