# GetOut 인게임 설정 화면 v1 인계

- Task: S15P21E101-291 / Story: S15P21E101-290
- 승인일: 2026-09-10
- 승인 범위: 한영 44개 정적 시안, 40개 시안 보정 및 디자인 인계. 사용자 요청으로 커밋·Task 병합·리뷰어 없는 UX/UI/main 승격 진행. 전체 main 통합은 이번 범위가 아니다.
- Figma: [08_InGame Settings · S291](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1044-15075)
- 산출물 목록·프레임 ID·승인 상태: [state JSON](GetOut_InGameSettingsScreen_v1_state.json)
- 최종 검사 근거: [QA 명세](GetOut_InGameSettingsScreen_QA_v1_spec.md), [측정 기록](GetOut_InGameSettingsScreen_QA_v1_validation.json)

## 화면과 상세 명세

| 묶음 | 한영 PNG 수 | 상세 명세 |
| --- | ---: | --- |
| 오디오 기본·저장 성공·실패·포커스 | 8 | [Audio](GetOut_InGameSettingsScreen_Audio_v1_spec.md) |
| 그래픽 기본 | 2 | [Graphics](GetOut_InGameSettingsScreen_Graphics_v1_spec.md) |
| 조작 기본·하단 | 4 | [Controls](GetOut_InGameSettingsScreen_Controls_v1_spec.md) |
| 게임플레이 기본·하단 | 4 | [Gameplay](GetOut_InGameSettingsScreen_Gameplay_v1_spec.md) |
| 키 재지정·충돌·취소 복귀 | 6 | [KeyFlow](GetOut_InGameSettingsScreen_KeyFlow_v1_spec.md) |
| 화면 설정 15초·1초·유지·복원 | 8 | [DisplayFlow](GetOut_InGameSettingsScreen_DisplayFlow_v1_spec.md) |
| 카테고리 초기화 확인·취소·복원·부분 실패 | 8 | [ResetFlow](GetOut_InGameSettingsScreen_ResetFlow_v1_spec.md) |
| 게임 메뉴 복귀 전후 | 4 | [MenuReturn](GetOut_InGameSettingsScreen_MenuReturn_v1_spec.md) |

## 구현 인계의 고정 기준

- 1920×1080 기준 설정 패널 880px, 게임 메뉴 440px. 오른쪽 끝 x=1888을 유지한다. 설정은 탐색 240px·간격 32px·본문 544px로 구성한다.
- 경기 지속 경고, Dim 20%, Blur 없음, Back/Esc로 게임 메뉴 복귀를 유지한다. 설정을 닫는 별도 X를 추가하지 않는다.
- 복귀 후 게임 메뉴의 설정 버튼에 포커스를 돌리고, 다시 열 때 카테고리·스크롤·포커스를 복원한다. 상세 예외는 각 흐름 명세를 따른다.
- 기존 공통 컴포넌트를 재사용한다. 좁은 설정 행은 S291 전용 어댑터를 사용하며 공통 원본을 소급 변경하지 않는다.
- 즉시 적용·자동 저장, 행 단위 실패 및 재시도, 기존 확인창과 15초 화면 설정 복원 정책을 유지한다. 입력 우선순위·Motion·Reduce Motion은 각 명세의 인계 내용을 따른다.
- 50% 등 시안 값은 실제 기본값 확정이 아니다. Unity 코드·Scene·Prefab·패키지 변경은 포함하지 않았다.

## 검증과 후속 범위

- 정적 검사: 44개 화면의 경고 정렬·Dim·오른쪽 기준선·폰트·보이는 가로 텍스트와 Focus 경계 검사. 해당 기준 위반 0건. 40개 PNG 재출력, 전체 44개 PNG 1920×1080 규격 확인.
- 시각 검토: 대표 상태를 직접 검토했다. 모든 상태의 실제 상호작용을 실행한 것은 아니다. 목록의 의도적 세로 스크롤 잘림은 정상 표현이다.
- 미검증: 실제 빌드의 밝은·어두운 경기 배경, HUD 겹침, Unity 입력·저장·스크롤·포커스·전환·경기 지속. 실제 플레이 캡처 확보 및 구현 단계에서 검증한다.
- 개별 명세의 이전 승인 대기 문구는 제작 이력이다. 최종 승인과 보정 상태는 이 인계 문서, QA 기록, state JSON을 우선한다.
