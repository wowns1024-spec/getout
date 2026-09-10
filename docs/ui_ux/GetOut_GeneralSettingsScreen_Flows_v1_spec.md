# 일반 설정 v1 — 확인창 맥락·좁은 폭 최종 정적 QA

- Task: S15P21E101-282 / Story: S15P21E101-281
- 날짜: 2026-09-09
- 상태: 확인창 한영 6개와 좁은 폭 QA 3개 제작·정적 검증 완료. 2026-09-10 사용자 ‘다음 단계로 넘어가자’ 요청으로 전체 디자인 검토 종료·Git 인계 준비. 커밋·MR 미실행.
- 전체 산출물: 오디오 4개 + 카테고리/스크롤 8개 + 이번 9개 = 21개 Figma 프레임·PNG.
- [전체 계획](GetOut_GeneralSettingsScreen_v1_plan.md) / [작업 상태](GetOut_GeneralSettingsScreen_v1_state.json) / [이번 검증](GetOut_GeneralSettingsScreen_Flows_v1_validation.json)
- 기존 공통 컴포넌트로 조립한 정적 화면이다. 클릭 가능한 Prototype, Unity 구현, 저장·타이머·키 입력 동작은 포함하지 않았다. 커밋·MR 미진행.

## 1. 검토 화면

| 맥락 | Figma | PNG |
| --- | --- | --- |
| 오디오 기본값 복원 KO | [1034:1947](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1034-1947) | [보기](GetOut_GeneralSettingsScreen_ResetConfirm_v1_ko.png) |
| 오디오 기본값 복원 EN | [1034:2128](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1034-2128) | [보기](GetOut_GeneralSettingsScreen_ResetConfirm_v1_en.png) |
| 화면 변경 유지 KO | [1034:2294](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1034-2294) | [보기](GetOut_GeneralSettingsScreen_DisplayConfirm_v1_ko.png) |
| 화면 변경 유지 EN | [1034:2524](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1034-2524) | [보기](GetOut_GeneralSettingsScreen_DisplayConfirm_v1_en.png) |
| 점프·상호작용 키 교환 KO | [1034:3080](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1034-3080) | [보기](GetOut_GeneralSettingsScreen_KeyConflict_v1_ko.png) |
| 점프·상호작용 키 교환 EN | [1034:3381](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1034-3381) | [보기](GetOut_GeneralSettingsScreen_KeyConflict_v1_en.png) |
| 544px 세로 행 KO / 탐색 Focus | [1035:3108](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1035-3108) | [보기](GetOut_GeneralSettingsScreen_Narrow_v1_ko.png) |
| 544px 세로 행 EN / Retry Focus | [1037:3332](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1037-3332) | [보기](GetOut_GeneralSettingsScreen_Narrow_v1_en.png) |
| 544px 세로 행 EN / 하단 Slider Focus | [1039:3415](https://www.figma.com/design/wVisIs5Xb5BGX0bP80dK7Z?node-id=1039-3415) | [보기](GetOut_GeneralSettingsScreen_Narrow_v1_bottom_en.png) |

## 2. 확인창 조립 원칙

- 승인된 기본 화면을 복제해 그 위에 최상위 Modal Layer를 배치했다. 기본 화면 자체와 공통 원본은 바꾸지 않았다.
- 기존 Backdrop 색상 변수(VariableID:287:877)와 60% 차광 정책을 사용한다. 확인창 본체와 버튼은 차광하지 않는다.
- 확인창은 1920×1080 화면 중앙. 배경 설정을 새 줄로 밀어내지 않는 겹침 배치다.
- 기본값 복원은 640×264, 화면 변경 유지는 640×338, 키 충돌은 640×484. 한영 동일 크기를 확인했다.
- 복원·키 교환의 초기 Focus는 취소, 화면 변경의 초기 Focus는 되돌리기다. 실제 Focus Trap을 구현한 것은 아니다.
- 키 비교는 배경에 있는 점프 Space / 상호작용 E와 일치시켰다. 점프에서 E를 입력한 유효 후보가 충돌했다는 QA 가정이며, 교환 후 점프 E / 상호작용 Space가 된다. 재지정 허용 목록이나 기본 Binding을 새로 확정하지 않는다.
- 비교 키캡은 읽기 전용 정보다. 배경이나 비교 키캡이 실제 입력을 받는다는 의미로 해석하지 않는다.
- 새 전역 토큰·원본 Variant·독립 Header를 추가하지 않았다.

## 3. 구현 인계용 전환 규칙

아래는 기존 확정 정책의 연결 명세이며, Figma에서 실행을 검증한 동작이 아니다.

| 사건 | 이후 화면·처리 | Focus / 주의 |
| --- | --- | --- |
| 현재 Category 기본값 복원 클릭 | Category 이름이 들어간 S273 확인창 | 취소에 초기 Focus |
| 복원 취소·Esc·닫기 요청 | 값 유지, 확인창만 닫고 같은 Category | 호출 Header 컨트롤로 복귀 |
| 복원 확인 | 해당 Category만 적용·저장 | 전체 성공·일부 실패를 구분. 전체 성공 때 Header 안내, 실패 행은 Inline Error 유지 |
| 그래픽 Category 복원에 위험 화면 항목 포함 | S271의 15초 확인 흐름으로 순서대로 연결 | 복구·만료·실패를 전체 복원 성공으로 표시하지 않음 |
| 해상도·화면 모드 변경 | 임시 적용 후 S271 확인창 | UI가 실제 보인 때 15초 시작, 초기 Focus는 되돌리기 |
| 변경 유지 | 실제 유지·저장 결과 처리 후 원래 Category | 호출 행으로 복귀 |
| 되돌리기·Esc·시간 만료 | 이전 설정 복구, 완료 후 기존 복구 Toast | 실제 복구 성공 전 성공 안내 금지 |
| 앱 Focus 상실·복귀 | 남은 시간과 바 함께 정지·재개 | 본 화면은 15초 정적 상태만 배치 |
| 유효 후보 키 충돌 | 두 기존 값을 보존한 상태로 S269 확인창 | 취소에 초기 Focus. 키 비교 정보는 탭 순서 제외 |
| 키 교환 | 두 Binding을 함께 교환·저장 | 실제 저장 실패 시 두 값 복구 후 원래 행 오류 |
| 키 교환 취소·Esc·Close | 두 값 유지, 확인창 닫기 | 원래 Rebinding 행의 기존 Keycap·Focus 복원 |
| 설정 저장 중 화면 닫기 요청 | 저장 결과 처리 후 닫기 | 위험 확인창 해결이 설정 화면 닫기보다 우선 |

일반적인 안전 설정에는 하단 적용/취소 또는 성공 Toast를 추가하지 않는다. 키 예약·금지 등 유효하지 않은 후보는 충돌 확인창이 아니라 기존 행 오류·입력 대기 정책을 따른다.

복원 완료 Header·일부 실패·이미 기본값 상태는 [S273 원본 명세](GetOut_CategoryResetConfirm_v1_spec.md)와 기존 검토 보드를 이어 사용한다. 이번에 새 완료 상태 정책을 추가하거나 전체 설정 초기화로 바꾸지 않았다. 화면 변경의 8초·1초·앱 Focus 상실 및 확인창 자체 512px 세로 버튼 QA는 [S271](GetOut_DisplaySettingsConfirm_v1_spec.md), 키 충돌 확인창 자체 512px QA는 [S269](GetOut_KeyConflictModal_v1_spec.md)의 기존 결과를 참조한다.

## 4. 544px 세로 행·긴 문구 QA

| 영역 | 최종 검토값 |
| --- | --- |
| 바깥 기준 화면 | 1920×1080 |
| 검토용 좁은 패널 | 928×864 |
| Navigation / 본문 간격 | 기존 240 / 32px |
| 오른쪽 내용 폭 | 592px |
| Row / Viewport | Row 544px, Viewport 560×656px |
| 좌우 안전 여백 | Viewport 안쪽 각 8px |
| Scrollbar 사이 간격 / Gutter | 기존 12 / 20px |
| KO 전체 목록 | 654px, Overflow false |
| EN 전체 목록 | 664px, Overflow true |
| EN 손잡이 / 하단 offset | 648px / 목록 -8px, 손잡이 y=8px |

폭 계산은 32 + 240 + 32 + 592 + 32 = 928px, 오른쪽은 (8 + 544 + 8) + 12 + 20 = 592px다. 이 수치는 **QA용 비교 배치**로, 런타임 Breakpoint나 별도 인게임 880px 패널을 확정하지 않는다.

긴 행 제목·설명은 줄바꿈과 자동 높이로 수용하고 글자·키캡 크기는 줄이지 않았다. 설명에 명시된 긴 효과음 문구는 줄바꿈 스트레스 샘플이며 실제 배포 문구 또는 신규 설정 항목이 아니다.

KO는 Audio Selected 상태에서 Controls에 Focus가 있어 선택과 탐색을 분리한다. EN은 음악 행 Retry Focus를 보여주며, 성공은 전체 음량 행에만, 오류는 음악 행에만 표시해 동시에 같은 행에 두 상태가 생기지 않게 했다. 하단 EN 사례는 Retry Focus를 끄고 마지막 Slider에 Focus를 둔다.

재시도 버튼의 외곽 Focus 도형은 버튼보다 사방 6px 넓다. 첫 4px 여백으로는 오른쪽이 2px 잘릴 수 있어 각 8px로 보정했다. 최종 도형의 Viewport 기준 x=386~558, y=380~448이 560×656 내부에 들어온다. 마지막 Slider Focus 도형도 x=4~444, y=576~648로 온전히 수용한다.

## 5. 검증 결과와 남은 단계

- [x] 이번 9개 프레임 모두 1920×1080 PNG
- [x] 표시 Text 전체 Noto Sans KR, 직접 부모 경계 넘침 0
- [x] 확인창 6개 모두 중앙 배치·60% 차광·안전한 초기 Focus 확인
- [x] 키 충돌 두 동작·네 키 표시와 배경의 현재 키 일치
- [x] 좁은 폭 긴 문구·성공/오류 분리·탐색 Selected/Focus 분리
- [x] 초과할 때만 스크롤 표시, 하단 Slider 및 Retry Focus 도형 경계 검사
- [x] 잔여 작업 중 placeholder 없음
- [x] 기존 12개 화면 + 공통 확인창 3개·Save Feedback 원본 1개 해시 일치
- [x] 전체 S282 시안 검토 종료·사용자 다음 단계 진행 확인 (2026-09-10)
- [ ] 커밋·작업 MR·UI 모듈 승격

실제 키보드·Focus Trap·저장·재시도·롤백·키 교환·타이머·언어 전환·스크롤은 후속 Unity 구현 검증 대상이다. 실제 기본값·범위·재지정 가능 목록·알파 제공 여부는 앞선 카테고리 명세의 미확정 경계를 유지한다. 정적 시안 완료를 해당 기능 구현 완료 또는 Jira Task 완료로 기록하지 않는다.
