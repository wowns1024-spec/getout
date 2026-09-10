# 인게임 설정 / 키 재지정 흐름 v1 — 한영 시안 검토

- Task: S15P21E101-291 / Story: S15P21E101-290
- 날짜: 2026-09-10
- 상태: 한영 6개 정적 시안 제작·검증 완료, 사용자 승인 완료 (2026-09-10).
- 승인 범위: 키 입력 대기·충돌 확인·취소 후 포커스 복귀 정적 시안 6개. 전체 S291 완료나 실제 입력·교환·저장 구현 승인을 뜻하지 않는다.
- 근거: 톤앤매너 §8.17·8.30, 승인된 Key Binding S267·Key Conflict Modal S269, 일반 설정 S282 및 인게임 조작 기본·하단 시안.

## 검토 화면

| 상태 | 한국어 | 영어 |
| --- | --- | --- |
| 점프 키 입력 대기 | [PNG](GetOut_InGameSettingsScreen_KeyFlow_v1_rebinding_ko.png) · [Figma](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1082-2770) | [PNG](GetOut_InGameSettingsScreen_KeyFlow_v1_rebinding_en.png) · [Figma](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1082-2965) |
| E 후보 충돌 확인 | [PNG](GetOut_InGameSettingsScreen_KeyFlow_v1_conflict_ko.png) · [Figma](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1082-3151) | [PNG](GetOut_InGameSettingsScreen_KeyFlow_v1_conflict_en.png) · [Figma](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1082-3335) |
| 취소 후 기존 키·포커스 복귀 | [PNG](GetOut_InGameSettingsScreen_KeyFlow_v1_cancel_return_ko.png) · [Figma](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1082-3519) | [PNG](GetOut_InGameSettingsScreen_KeyFlow_v1_cancel_return_en.png) · [Figma](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1082-3703) |

## 구성과 재사용

- 승인된 1920×1080 화면, 오른쪽 880×1000 설정 패널, 고정 Header·Warning·Category Navigation을 그대로 재사용했다.
- 조작 목록 1408px와 스크롤 하단 이동량 748px를 6개 화면에서 동일하게 유지했다. 대기 키캡의 너비가 늘어나도 Row 높이와 다른 항목의 위치는 변하지 않는다.
- 입력 대기는 기존 Key Binding `State=Rebinding`을 사용한다. 한국어 `키 입력 대기…`, 영어 `Press a key…`, 기존 Keyboard 아이콘과 Focus 외곽선을 유지한다. 대기 영역은 KO 161×48px / EN 163×48px다.
- 충돌은 기존 `Key Conflict Modal v1`의 Horizontal / Focus=Cancel 인스턴스와 S282 한영 비교 내용을 재사용했다. 새 공통 컴포넌트·변수·스타일을 만들거나 원본을 수정하지 않았다. 대응 Code Connect 구현은 없다.
- Modal은 640×484px이며 화면 좌표 (1128, 404)에 배치했다. 기본값을 바꾸거나 크기를 축소하지 않았다.
- 인게임 배치안: 설정 본문 영역 (1008, 252), 880×788px에만 기존 Modal Navy 60% Dim을 적용하고 그 안에 중앙 정렬한다. 설정 Header와 경기 진행 Warning은 가리지 않는다. 패널 밖 Gameplay의 기존 Navy 20% Dim·Blur 없음은 유지한다.
- Dim의 시각 범위와 입력 차단 범위는 다르다. Modal이 열리면 밝게 남은 Back 버튼도 입력 불가이며 Category·Reset·Scroll·하위 키캡 역시 조작하지 못한다. Focus는 Modal 버튼 안에 제한해야 한다. 이번 PNG는 그 런타임 차단을 구현한 것이 아니다.
- Modal의 X는 기존 취소 행동이다. 설정 Header에 별도의 X를 추가한 것이 아니다.

## 예시와 동작 요구사항

시안 예시는 점프의 기존 Space를 E로 바꾸려 하지만 상호작용이 E를 사용 중인 경우다. Space·E 및 두 동작은 흐름 설명용이며 실제 기본 Binding 확정이 아니다.

| 사건 | 기대 처리 |
| --- | --- |
| 점프 키캡 선택 | 같은 Row에서 입력 대기. 기존 Binding 보존, 한 번에 하나만 대기 |
| 유효한 E 후보와 충돌 | 두 기존 값을 유지한 채 비교 Modal. 점프 Space→E, 상호작용 E→Space를 함께 표시 |
| Modal 초기 진입 | 취소에 Focus. Enter는 현재 Focus 버튼만 실행 |
| 대기 중 Esc | 재지정만 취소. 점프 Space 키캡으로 Focus 복귀 |
| Modal 취소·Esc·X | 두 값 모두 유지. Modal 닫기, 점프 Space 키캡 Focus와 스크롤 위치 복원 |
| 키 교환 | 두 Binding을 원자적으로 교환·저장. 실패하면 둘 다 복구하고 원래 Row의 Inline Error·재시도로 안내 |
| 하위 상태 종료 후 설정 최상위 Back/Esc | 그때에만 440px 게임 메뉴로 돌아가 설정 버튼 Focus 복원 |

- 한 번의 Esc 입력이 취소와 게임 메뉴 복귀를 연속 실행하지 않도록 입력을 해당 계층에서 소비해야 한다.
- 예약 키는 충돌 Modal이 아닌 기존 Row 오류·대기 유지 정책을 적용한다. 자동 Timeout이나 점멸은 추가하지 않는다.
- 메뉴·입력 대기·Modal 동안에도 경기 시간과 다른 플레이어의 Gameplay는 계속된다. 입력 캡처가 플레이 행동으로 함께 전달되지 않도록 UI 입력 범위를 분리해야 한다.

## 정적 검증과 제외 범위

- [검증 데이터](GetOut_InGameSettingsScreen_KeyFlow_v1_validation.json)
- 한영 6개 PNG를 각각 1920×1080으로 내보내 시각 확인했다. 영문 Modal과 한국어 대기 컨트롤은 별도 확대 확인했다.
- Text 글꼴은 모두 Noto Sans KR이며 가로 경계 초과 0건이다. Modal 설명·비교 키·취소 Focus 외곽선의 잘림이 없다.
- 모든 상태의 점프 컨트롤은 렌더링 외곽까지 Viewport 안에 있고, Modal도 설정 패널 안에 있다. Warning을 덮지 않으며 한영 비교 내용과 복귀 값이 일치한다.
- 상태별 정적 프레임이지 실행 가능한 키 교환 프로토타입이 아니다. 입력 캡처, Focus Trap·복원, Esc 소비, 실제 교환·자동 저장·롤백, 앱 Focus 처리 및 접근성은 구현·실행 검증하지 않았다.
- 교환 성공·저장 실패 전용 인게임 화면은 이번 6개에 포함하지 않는다. 기존 공통 정책을 인계 요구로 유지한다.
- 배경은 중립 배경이다. 실제 경기 배경·HUD 대비와 전체 S291 디자인 승인은 별도로 남아 있다.

## 다음 단계

1. [완료·사용자 승인] 키 재지정 흐름 한영 6개 시안 사용자 검토 (2026-09-10).
2. 화면 설정 15초 확인창, 카테고리 초기화 확인창, 게임 메뉴 복귀 시안.
3. 오디오·그래픽 경고 정렬을 포함한 [44개 화면 정적 QA](GetOut_InGameSettingsScreen_QA_v1_spec.md)는 완료했다. 보정본 승인·실제 경기 배경 대비·전체 디자인 승인 후 최종 인계한다.
