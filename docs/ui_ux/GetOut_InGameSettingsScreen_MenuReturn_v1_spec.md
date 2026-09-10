# GetOut In-game Settings / 게임 메뉴 복귀 v1

- Task: S15P21E101-291 / Story: S15P21E101-290
- 제작일: 2026-09-10
- 상태: 한영 4개 정적 시안 제작·검증 및 사용자 승인 완료
- 승인일: 2026-09-10 (게임 메뉴 복귀 전후 한영 4개 정적 시안에 한정)
- 기준: `../UI_UX_TONE_AND_MANNER.md` §8.30, 기존 `styleframes/GetOut_InGameMenu_Default_StyleFrame_v1_spec.md`
- Figma: `wVisIs5Xb5BGX0bP80dK7Z` / `1044:15075`

## 시안 목록

| 상태 | 한국어 | 영어 |
| --- | --- | --- |
| 복귀 직전: Back Focus | `1092:17621` / `GetOut_InGameSettingsScreen_MenuReturn_v1_before_ko.png` | `1092:17781` / `GetOut_InGameSettingsScreen_MenuReturn_v1_before_en.png` |
| 복귀 완료: Settings Focus | `1092:17941` / `GetOut_InGameSettingsScreen_MenuReturn_v1_after_ko.png` | `1092:18001` / `GetOut_InGameSettingsScreen_MenuReturn_v1_after_en.png` |

## 구성과 재사용

- 1920×1080 기준 복귀 전 패널은 `(1008,40,880,1000)`, 복귀 후는 `(1448,40,440,1000)`이다. 오른쪽 끝 x=1888과 오른쪽 Safe Area 32px를 유지한다.
- 기존 게임 메뉴 이미지의 구성과 §8.30 수치 규격을 공통 컴포넌트 인스턴스로 조립했다. 기존 이미지를 수정하거나 새로운 공용 컴포넌트를 만들지 않았다.
- 복귀 전은 승인된 오디오 초기화 취소 복귀 시안을 복제하고 Back만 Focus로 전환했다. Reset은 Default이며 수량·슬라이더 값은 그대로다.
- 복귀 후는 제목 → 경기 진행 Warning → 계속하기 → 설정 → 경기 나가기 → 게임 종료 → 하단 Esc 닫기 순서다.
- Button / Primary v1, Button / Secondary v1, Status Banner / HUD v1, Key Hint / Base v1 및 기존 색상·간격 토큰을 재사용했다. 공용 원본은 변경하지 않았다.
- 패널 Padding 32px, 버튼 376×56px, 일반 버튼 간격 12px, 설정과 경기 나가기 사이 24px다.
- 계속하기는 Primary Default, 설정은 Secondary Focus, 나가기·종료는 중립 Secondary Default다. 복귀 시 계속하기로 Focus가 이동하지 않는다.
- 제목은 Black Han Sans 32px, 다른 문구는 Noto Sans KR다. Warning은 76px 높이, 아이콘 24px, 본문 16px/26px 두 줄로 조립했다.
- 새 4개 시안은 Gameplay Dim 레이어의 실제 opacity를 0.2로 설정했다. 중립 배경도 같은 Navy여서 이미지에서는 어둡기 차이를 평가할 수 없다. 실제 경기 배경 대비 검증은 별도다.
- Back의 Focus Ring 잘림을 막기 위해 새 복귀 직전 시안의 Settings Header만 `clipsContent=false`로 보정했다. 패널 및 Content Viewport의 잘림 경계는 유지한다.

## 동작 계약 — 정적 시안과 구분

- 설정 최상위 Back/Esc는 Gameplay로 직접 돌아가지 않고 440px 게임 메뉴로 이동한다. 복귀 완료 후 설정 버튼에 Focus를 복원한다.
- 게임 메뉴의 계속하기/Esc는 메뉴를 닫고 Gameplay로 돌아간다. 메뉴를 열어도 경기 시간과 네트워크 Simulation은 계속 진행된다.
- 확인창 또는 키 재지정 입력이 진행 중이면 그 Scope의 Esc 처리를 우선하며, 같은 입력으로 게임 메뉴까지 연속 복귀하지 않는다.
- 같은 게임 메뉴 세션에서 설정을 다시 열면 Category·Scroll·마지막 Focus를 복원한다. 완전히 메뉴를 닫은 뒤 재진입하면 기존 기본 Category·첫 활성 항목으로 초기화한다. 이번 오디오 예시는 기본 Category를 새로 확정하지 않는다.
- 일반 항목 저장 실패는 게임 메뉴 복귀를 일괄 차단하지 않는다. 저장 실패 해결이나 성공을 이 복귀 화면이 임의로 판정하지 않는다.
- 전환은 §8.30의 역순 규칙을 따른다: 설정 Content Fade Out → 오른쪽 Anchor 유지 패널 축소 → 게임 메뉴 Content 표시. 전환 중 두 화면의 조작 요소를 동시에 활성화하지 않는다.
- Reduce Motion은 너비를 즉시 전환하고 Content에 100ms Fade만 적용한다.
- 경기 나가기/게임 종료는 기존 확인창을 거친다. 이번 시안에서 해당 행동이나 종료를 실행하지 않았다.

## 검증과 제한

- 한영 4개 PNG의 1920×1080 크기, 문구, 버튼 순서, 880→440px 오른쪽 정렬을 확인했다.
- Back/Settings Focus Ring의 상위 Clip 경계 침범은 0건이며 PNG에서 완전한 테두리를 확인했다.
- 실제 패널 전환 Motion, 입력 Scope, Focus 복원, 기억 상태, 경기 지속·저장·종료 동작은 구현하거나 실행 검증하지 않았다.
- 기존 시안의 경고·스크롤바·Focus 경계 보정과 Dim 실제 투명도 전수 점검은 [QA 기록](GetOut_InGameSettingsScreen_QA_v1_spec.md)에 완료로 정리했다. 메뉴 복귀 4개는 이미 규격을 만족해 이번 QA에서 변경하지 않았다. 보정본 승인·실제 경기 배경 대비·전체 S291 디자인 승인은 아직 대기다.
