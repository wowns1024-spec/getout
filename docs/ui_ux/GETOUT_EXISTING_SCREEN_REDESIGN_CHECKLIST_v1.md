# GetOut 기존 화면 재설계 체크리스트 v1

- 상태: 기존 화면 재설계 완료
- 작성일: 2026-09-03
- 기준: `UI_UX_STRATEGY.md`, `UI_UX_TONE_AND_MANNER.md`, 승인된 Style Frame과 사용자 최신 결정

## 1. 완료된 핵심 화면

| 구간 | 완료 범위 | 상태 |
| --- | --- | --- |
| Main Menu | 기본 메뉴, 게임 종료 확인 | 사용자 승인 |
| Create Room | 생성 중, 서비스 수용량 초과, 네트워크 오류 | 사용자 승인 |
| Join Room | 기본, Inline Loading, 잘못된 코드, 방 없음, 방 가득 참, 경기 진행 중, 네트워크 오류, 서비스 수용량 초과 | 사용자 승인 |
| Party Lobby | Waiting, Ready, Countdown, World-space 플레이어 상태 Marker, 함정 선택 | 사용자 승인 |
| Role Intro | Homeowner, Thief | 사용자 승인 |
| Lobby Exit | Host Left, Network Error, SelfLeft 복귀 규칙 | 사용자 승인 |
| Lobby Request Rejection | Kind별 위치, Reason별 문구, Focus·반복 처리 | 사용자 승인 |
| Core Transition | Menu→Create·Join→Lobby→Countdown·Role Intro 연결과 입력 잠금 | 사용자 승인 |

## 2. 완료된 인게임 화면·상태

| 구간 | 현재 산출물 |
| --- | --- |
| Common HUD | Base Shell |
| Homeowner HUD | Base, 함정 선택·설치·작동 준비·회수와 예외 상태 |
| Thief HUD | Base, 돈보따리, 팀 상태, 속박·구조, 결과 상태, 관전 |
| Personal Status | 수면, 테이저, 기절, 속박 |
| Network Feedback | 불안정, 축소 경고, 재연결, 복구, 최종 종료 |

## 3. 보류된 화면

| 화면 | 보류 이유 | 재개 조건 |
| --- | --- | --- |
| Settings | 사용자 요청으로 후순위 전환 | 사용자가 설정 작업 재개를 요청할 때 |
| Match Result | 기존 Personal Result Waiting UX 폐기, 6분 종료 판정과 역할별 재화·행동 기록을 반영한 전면 재설계 필요 | 경기 기록 데이터 계약 확정 뒤 |

먼저 탈출한 도둑은 남은 동료 도둑을 관전하므로 과거 `Personal Result Waiting Card`는 재사용하지 않는다. 6분 전 체포 상태를 만들지 않으며, 한 명 이상 탈출한 뒤 남은 도둑 전원이 속박된 경우에는 관전을 생략하고 경기를 종료하는 최신 규칙을 따른다.

## 4. 마지막 확정 화면

### In-game Menu / Default — 사용자 승인

- `GetOut_InGameMenu_Default_StyleFrame_v1.png`을 제작했다.
- 온라인 경기는 메뉴가 열려도 계속 진행된다.
- 오른쪽 `440px` Side Panel과 Gameplay 영역 `20%` Dim을 사용한다.
- `계속하기`, `설정`, `경기 나가기`, `게임 종료` 순서로 배치한다.
- 설정 Action은 진입점만 표시하고 설정 화면 자체는 이번 범위에서 만들지 않는다.
- `경기 나가기`와 `게임 종료`의 Danger Confirmation은 기본 메뉴 승인 뒤 별도 Variant로 검토한다.

### In-game Menu / Danger Confirmation — 사용자 승인

- 방장용 `경기 나가기 확인`과 `게임 종료 확인` Style Frame v1을 제작했다.
- 열린 메뉴 전체에 `60%` Backdrop을 적용하고 중앙 `640px` Dialog를 사용한다.
- `취소`를 초기 Focus로 두고 실제 실행 Action만 Error Coral Danger로 표시한다.
- 세션 종료와 결과 미확정 시 전원의 재화·랭킹 보상이 지급되지 않을 가능성을 명시한다.
- 일반 참가자 문구는 시스템 Metadata 매핑을 확정한 뒤 같은 Layout에 적용한다.

### In-game Exit Confirmation Mapping — 사용자 승인

- Host 확인창 2종과 일반 참가자 도둑의 개인 결과 미확정 상태 문구를 정리했다.
- Host가 아닌 집주인의 자발적 이탈은 즉시 경기 종료·역할 미승계로 확정했다.
- 집주인 이탈 경기는 `경기 중단`·전원 보상 미지급으로 처리하고 남은 플레이어는 기존 파티 로비로 복귀한다.
- 이탈한 집주인은 Action에 따라 Main Menu로 이동하거나 애플리케이션을 종료한다.
- 탈출 뒤 관전 중인 도둑의 결과·보상 보존 문구는 Match Result 데이터 계약과 함께 확정한다.

## 5. 기존 화면 재설계 완료 판정

- Main Menu, Create Room, Join Room, Party Lobby, Countdown, Role Intro, Common·Role HUD, Network Feedback와 In-game Menu의 승인 시안·상태 매핑이 준비됐다.
- Settings는 사용자 요청에 따라 보류 범위로 분리했다.
- Match Result는 기존 Personal Result Waiting Card를 폐기하고 경기 기록 데이터 계약 확정 뒤 전면 재설계하는 범위로 분리했다.
- 관전 중 이탈 결과·보상은 Match Result에 종속되므로 현재 재설계 완료 판정을 막지 않는다.
- 따라서 보류 범위를 제외한 기존 화면 재설계 단계는 2026-09-03 완료로 판정한다.

## 6. 디자인 이후 구현 단계

- Unity uGUI Prefab과 공통 Component 연결
- Network Payload·Focus·입력 잠금 연동
- 한국어·영어 장문, 16:9·21:9, Keyboard·Pointer 접근성 QA
- 연타, 늦은 이벤트, Scene 전환 직전 Flash와 Countdown 입력 우회 통합 QA
