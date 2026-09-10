# GetOut UI Style Frame 산출물 인덱스

| 항목 | 내용 |
| --- | --- |
| 정리 기준일 | 2026-09-04 |
| 관련 Jira | `S15P21E101-44` |
| 기준 해상도 | 1920×1080, 별도 명시가 있는 소형 컴포넌트 제외 |
| 구현 기준 | `GAME_RULES.md` → 데이터 계약 → `UI_UX_TONE_AND_MANNER.md` → 본 폴더 시안 순서 |

## 사용 원칙

- PNG는 화면의 정보 위계, 배치, 대비와 분위기를 검토하기 위한 Style Frame이다. 이미지 안의 문구를 런타임 문자열로 복사하지 않고 Localization 원문을 사용한다.
- `*_spec.md`, `*_prompt.md`, `*_prompts.md`는 재현·검토 근거이다. 게임 규칙이나 데이터 계약을 대체하지 않는다.
- 수량, 입력 키, 남은 시간과 목록 길이는 시안 숫자를 하드코딩하지 않고 런타임 Metadata를 표시한다.
- 같은 화면의 최신 승인 버전이 있으면 구버전은 탐색 기록으로만 사용한다.
- 결과 화면은 이 폴더의 구현 기준에 포함하지 않는다. 정책과 데이터 의미만 확정됐으며 화면은 별도 재설계한다.

## 상태 구분

| 상태 | 의미 |
| --- | --- |
| 구현 기준 | 사용자 승인 또는 진행 승인까지 끝난 현재 시각 기준 |
| 조건부 기준 | 기본 구조는 유효하지만 확정 데이터나 후속 Task 반영이 필요함 |
| 탐색 기록 | 더 최신 승인안으로 대체됐거나 현재 정책과 맞지 않아 그대로 구현하지 않음 |
| 보류 | 정책 또는 데이터 계약 확정 뒤 별도 재설계 |

## 화면군별 판정

| 화면군 | 대표 파일 | 판정 | 구현 시 주의사항 |
| --- | --- | --- | --- |
| Main Menu | `GetOut_MainMenu_StyleFrame_v1.png` | 구현 기준 | 임시 배경 이미지는 최종 게임 배경 에셋으로 교체 |
| Main Menu 종료 확인 | `GetOut_MainMenu_ExitConfirm_StyleFrame_v1.png` | 구현 기준 | 공통 확인 Modal과 Focus 규칙 재사용 |
| 방 만들기 | `GetOut_CreateRoom_*_StyleFrame_v1.png` | 구현 기준 | Loading·용량 초과·Network Error를 계약 결과와 매핑 |
| 방 참가 | `GetOut_Join_*_StyleFrame_v1.png` | 구현 기준 | 입력값 유지, 오류별 재시도 가능 여부와 Focus 복원 준수 |
| Loading Indicator | `GetOut_LoadingIndicator_*_StyleFrame_v1.png` | 구현 기준 | Inline과 Fullscreen 사용 조건을 혼용하지 않음 |
| Lobby Waiting v2 | `GetOut_Lobby_Waiting_StyleFrame_v2_*.png` | 조건부 기준 | `S15P21E101-200`에서 Lego·Banana·Slime 목록 기반 선택으로 갱신 |
| Lobby Waiting v1 | `GetOut_Lobby_Waiting_StyleFrame_v1.png` | 탐색 기록 | 큰 상태 Panel과 상시 함정 목록을 구현하지 않음 |
| Lobby Ready·Countdown | `GetOut_Lobby_Ready_StyleFrame_v1.png`, `GetOut_Lobby_Countdown_StyleFrame_v1.png` | 구현 기준 | Ready는 연습 지속, Countdown은 입력 잠금 |
| Lobby 종료 안내 | `GetOut_Lobby_HostLeft_StyleFrame_v1.png`, `GetOut_Lobby_NetworkError_StyleFrame_v1.png` | 구현 기준 | 자동 복구 종료 뒤 닫기·재시도 없는 단일 이동 Action |
| Role Intro | `GetOut_RoleIntro_*_StyleFrame_v1.png` | 구현 기준 | 집주인·도둑 공통 Layout과 5초 입력 잠금 사용 |
| Common HUD Base | `GetOut_CommonHUD_Base_StyleFrame_v1.png` | 조건부 기준 | Shell은 유효하나 단계·타이머 조합은 Escape Phase v2가 최신 기준 |
| Escape Phase HUD | `GetOut_CommonHUD_EscapePhase_StyleFrame_v2.png`, 역할별 Escape Phase 파일 | 구현 기준 | 국면·타이머 Snapshot을 그대로 표시하고 UI에서 재계산하지 않음 |
| Homeowner HUD·Trap | `GetOut_HomeownerHUD_*_StyleFrame_v1.png` | 조건부 기준 | Layout은 유효하나 단일 Lego·고정 `4/4` 가정은 `S15P21E101-200`에서 교정 |
| Thief HUD | `GetOut_ThiefHUD_*_StyleFrame_v1.png` | 구현 기준 | 위치·거리·벽 너머 정보 없이 Compact Rail 사용 |
| Teammate Outcomes | `GetOut_ThiefHUD_TeammateOutcomes_StyleFrame_v1.png` | 조건부 기준 | 경기 중 `체포됨` 표시는 사용하지 않고 경기 종료 결과 화면에서 표시 |
| Spectating | `GetOut_ThiefHUD_Spectating_StyleFrame_v1.png` | 구현 기준 | 탈출한 도둑만 자유로운 동료 도둑 시점을 관전하며 기존 개인 HUD 제거 |
| Rescue Flow | `GetOut_ThiefHUD_Rescue*_StyleFrame_v1.png`, `GetOut_ThiefHUD_AfterRescue50_StyleFrame_v1.png` | 구현 기준 | Host가 확정한 단일 진행률과 구조 결과만 표시 |
| Personal Status Effect | `GetOut_StatusEffect_*_StyleFrame_v1.png` | 구현 기준 | Entry/Persistent 구조, 우선 VFX 1개, 색상 외 아이콘·텍스트 병행 |
| In-game Menu | `GetOut_InGameMenu_*_StyleFrame_v1.png` | 구현 기준 | 메뉴를 열어도 경기와 시간이 계속됨 |
| Network Feedback | `GetOut_NetworkWarning_*`, `GetOut_Network_ReconnectingOverlay_*`, `GetOut_Network_ConnectionEnded_*` | 구현 기준 | 불안정 Banner와 연결 끊김 Overlay 단계를 구분 |
| Match Result | 해당 없음 | 보류 | 경기 기록 Snapshot 계약을 확정한 뒤 완전히 재설계 |

## 함께 추적하는 설계 문서

- `../GETOUT_CORE_SCREEN_TRANSITION_AUDIT_v1.md`
- `../GETOUT_EXISTING_SCREEN_REDESIGN_CHECKLIST_v1.md`
- `../GETOUT_INGAME_EXIT_CONFIRMATION_MAPPING_v1.md`
- `../GETOUT_LOBBY_REQUEST_REJECTION_MAPPING_v1.md`
- `../../UI_UX_TONE_AND_MANNER.md`
- `../../UI_HUD_DESIGN_HANDOFF.md`

## 남은 전달 작업

- `S15P21E101-200`: Lobby·Homeowner HUD의 3종 함정과 동적 목록 표시 반영
- `S15P21E101-201`: Core 결과 enum 이동이 병합된 뒤 `GetOut.UI`의 Core 참조 추가
- 본게임 HUD uGUI 구현: 실제 Gameplay Capture에서 대비·Safe Area·긴 한영 문자열 검증
- Match Result: 통계 필드와 Snapshot 계약 확정 뒤 별도 재설계
